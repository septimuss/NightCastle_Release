using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public interface ILocalizedFontReceiver
{
    bool UseLanguageNamesFont { get; }
    void RefreshFont();
}

/// <summary>
/// 언어별 분할 폰트(Resources/Localization/Fonts/{FontKey}) 로드·적용·언로드를 관리하는 경량 런타임 서비스.
/// - TextMeshPro/Bitmap 아틀라스 텍스처 불일치 방지를 위해 TMP_Text.font와 fontSharedMaterial을 함께 교체한다.
/// - TMP_Text.spriteAsset은 절대 건드리지 않아 font_image / {GLYPH:...} 렌더링을 보존한다.
/// </summary>
public static class FontManager
{
    public const string FontResourceRoot = "Localization/Fonts";
    public const string LanguageNamesFontKey = "Silver_LangNames";

    private static string currentFontKey;
    private static TMP_FontAsset currentFontAsset;
    private static TMP_FontAsset languageNamesFontAsset;
    private static bool languageNamesLoadAttempted;

    private static readonly List<ILocalizedFontReceiver> registeredReceivers = new List<ILocalizedFontReceiver>();
    private static readonly HashSet<ILocalizedFontReceiver> registeredReceiverSet = new HashSet<ILocalizedFontReceiver>();
    private static readonly HashSet<string> loggedWarnings = new HashSet<string>(StringComparer.Ordinal);

    private static Func<string, TMP_FontAsset> customFontLoader;
    private static Action customUnloadUnusedAssetsAction;
    private static Action<TMP_Text, TMP_FontAsset, Material> customApplyCallback;

    public static string CurrentFontKey => currentFontKey;
    public static TMP_FontAsset CurrentFontAsset => currentFontAsset;
    public static TMP_FontAsset LanguageNamesFontAsset => languageNamesFontAsset;
    public static int RegisteredCount => registeredReceivers.Count;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnSubsystemRegistration()
    {
        Reset();
    }

    public static void Reset()
    {
        currentFontKey = null;
        currentFontAsset = null;
        languageNamesFontAsset = null;
        languageNamesLoadAttempted = false;
        registeredReceivers.Clear();
        registeredReceiverSet.Clear();
        loggedWarnings.Clear();
        customFontLoader = null;
        customUnloadUnusedAssetsAction = null;
        customApplyCallback = null;
    }

    public static void SetTestHooks(
        Func<string, TMP_FontAsset> fontLoader,
        Action unloadUnusedAssetsAction = null,
        Action<TMP_Text, TMP_FontAsset, Material> applyCallback = null)
    {
        Reset();
        customFontLoader = fontLoader;
        customUnloadUnusedAssetsAction = unloadUnusedAssetsAction;
        customApplyCallback = applyCallback;
    }

    public static string GetFontResourcePath(string fontKey)
    {
        return FontResourceRoot + "/" + fontKey;
    }

    public static void Register(ILocalizedFontReceiver receiver)
    {
        if (receiver == null)
        {
            return;
        }

        if (registeredReceiverSet.Add(receiver))
        {
            registeredReceivers.Add(receiver);
        }
    }

    public static void Unregister(ILocalizedFontReceiver receiver)
    {
        if (receiver == null)
        {
            return;
        }

        if (registeredReceiverSet.Remove(receiver))
        {
            registeredReceivers.Remove(receiver);
        }
    }

    /// <summary>
    /// 언어 전환 전 스테이징 로드.
    /// 에셋이 없으면 false를 반환하며 CurrentFontKey / CurrentFontAsset은 변경하지 않는다.
    /// </summary>
    public static bool TryLoadFont(string fontKey, out TMP_FontAsset fontAsset)
    {
        fontAsset = null;
        if (string.IsNullOrWhiteSpace(fontKey))
        {
            return false;
        }

        string trimmedKey = fontKey.Trim();
        if (string.Equals(trimmedKey, currentFontKey, StringComparison.Ordinal) && currentFontAsset != null)
        {
            fontAsset = currentFontAsset;
            return true;
        }

        if (string.Equals(trimmedKey, LanguageNamesFontKey, StringComparison.Ordinal) && languageNamesFontAsset != null)
        {
            fontAsset = languageNamesFontAsset;
            return true;
        }

        fontAsset = LoadFontAssetInternal(trimmedKey);
        return fontAsset != null;
    }

    /// <summary>
    /// 드롭다운 전용 경량 폰트(Silver_LangNames)를 지연 로드한다.
    /// </summary>
    public static TMP_FontAsset EnsureLanguageNamesFontLoaded()
    {
        if (languageNamesFontAsset != null)
        {
            return languageNamesFontAsset;
        }

        if (languageNamesLoadAttempted)
        {
            return null;
        }

        languageNamesLoadAttempted = true;
        if (TryLoadFont(LanguageNamesFontKey, out TMP_FontAsset loaded) && loaded != null)
        {
            languageNamesFontAsset = loaded;
            return languageNamesFontAsset;
        }

        LogWarningOnce(
            "MissingFont:" + LanguageNamesFontKey,
            $"[FontManager] 드롭다운 전용 폰트 'Resources/{GetFontResourcePath(LanguageNamesFontKey)}.asset'을(를) 찾을 수 없습니다. " +
            $"기존 컴포넌트 폰트를 유지합니다.");
        return null;
    }

    /// <summary>
    /// 스테이징 완료된 언어 폰트를 활성 폰트로 교체하고 등록된 모든 활성 LocalizedFont에 즉시 반영한다.
    /// 이전 언어 폰트와 FontKey가 다르면 이전 폰트 참조를 해제하고 UnloadUnusedAssets를 트리거한다.
    /// </summary>
    public static bool ApplyLoadedFont(string fontKey, TMP_FontAsset fontAsset)
    {
        if (string.IsNullOrWhiteSpace(fontKey) || fontAsset == null)
        {
            LogWarningOnce(
                "InvalidApplyFont:" + (fontKey ?? "<null>"),
                $"[FontManager] 유효하지 않은 폰트 적용 요청(fontKey='{fontKey}') — 기존 폰트('{currentFontKey ?? "None"}')를 유지합니다.");
            return false;
        }

        string trimmedKey = fontKey.Trim();
        string previousFontKey = currentFontKey;
        TMP_FontAsset previousFontAsset = currentFontAsset;

        currentFontKey = trimmedKey;
        currentFontAsset = fontAsset;

        // 등록된 모든 활성 LocalizedFont에 즉시 반영 (OnLanguageChanged 발행 전 선행 실행 보장)
        RefreshAllRegisteredFonts();

        bool shouldUnloadPrevious =
            previousFontAsset != null &&
            previousFontAsset != fontAsset &&
            previousFontAsset != languageNamesFontAsset &&
            !string.Equals(previousFontKey, trimmedKey, StringComparison.Ordinal);

        if (shouldUnloadPrevious)
        {
            previousFontAsset = null;
            TriggerUnloadUnusedAssets();
        }

        return true;
    }

    /// <summary>
    /// 대상 TMP_Text에 현재 활성 언어 폰트(또는 Silver_LangNames)를 적용한다.
    /// TextMeshPro/Bitmap 아틀라스 텍스처 불일치 방지를 위해 font와 fontSharedMaterial을 명시적으로 함께 교체하며,
    /// spriteAsset은 변경하지 않는다.
    /// </summary>
    public static bool ApplyFontTo(TMP_Text target, bool useLanguageNamesFont = false)
    {
        if (target == null)
        {
            return false;
        }

        TMP_FontAsset desiredAsset = useLanguageNamesFont
            ? EnsureLanguageNamesFontLoaded()
            : currentFontAsset;

        if (desiredAsset == null)
        {
            // 파일럿 단계에서 대상 폰트가 아직 없을 때는 기존 폰트(Silver.asset)를 안전하게 유지
            return false;
        }

        Material desiredMaterial = desiredAsset.material;
        if (customApplyCallback != null)
        {
            customApplyCallback(target, desiredAsset, desiredMaterial);
            return true;
        }

        bool fontMatches = target.font == desiredAsset;
        bool materialMatches = desiredMaterial == null || target.fontSharedMaterial == desiredMaterial;
        if (fontMatches && materialMatches)
        {
            return true;
        }

        target.font = desiredAsset;
        if (desiredMaterial != null)
        {
            target.fontSharedMaterial = desiredMaterial;
        }

        return true;
    }

    public static void RefreshAllRegisteredFonts()
    {
        if (registeredReceivers.Count == 0)
        {
            return;
        }

        // 콜백 도중 등록/해제가 발생해도 안전하도록 스냅샷 순회
        List<ILocalizedFontReceiver> snapshot = new List<ILocalizedFontReceiver>(registeredReceivers);
        for (int i = 0; i < snapshot.Count; i++)
        {
            ILocalizedFontReceiver receiver = snapshot[i];
            if (receiver == null || (receiver is UnityEngine.Object unityObj && unityObj == null))
            {
                Unregister(receiver);
                continue;
            }

            receiver.RefreshFont();
        }
    }

    private static TMP_FontAsset LoadFontAssetInternal(string fontKey)
    {
        if (customFontLoader != null)
        {
            return customFontLoader(fontKey);
        }

        return Resources.Load<TMP_FontAsset>(GetFontResourcePath(fontKey));
    }

    private static void TriggerUnloadUnusedAssets()
    {
        if (customUnloadUnusedAssetsAction != null)
        {
            customUnloadUnusedAssetsAction();
            return;
        }

        if (Application.isPlaying)
        {
            Resources.UnloadUnusedAssets();
        }
    }

    private static void LogWarningOnce(string deduplicationKey, string message)
    {
        if (loggedWarnings.Add(deduplicationKey))
        {
            Debug.LogWarning(message);
        }
    }
}
