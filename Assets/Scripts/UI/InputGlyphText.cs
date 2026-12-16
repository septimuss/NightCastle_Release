using System;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class InputGlyphText : MonoBehaviour
{
    [SerializeField] private TMP_Text targetText;
    [SerializeField] private string localizationKey;
    [SerializeField] private string rawTemplate;

    private bool useLocalizationKey;
    private bool hasContent;
    private InputGlyphManager subscribedManager;

    public TMP_Text TargetText => targetText;

    public static InputGlyphText AttachOrGet(TMP_Text target)
    {
        if (target == null)
        {
            return null;
        }

        InputGlyphText glyphText = target.GetComponent<InputGlyphText>();
        if (glyphText == null)
        {
            glyphText = target.gameObject.AddComponent<InputGlyphText>();
        }

        glyphText.targetText = target;
        return glyphText;
    }

    private void Awake()
    {
        if (targetText == null)
        {
            TryGetComponent(out targetText);
        }

        if (!hasContent)
        {
            if (!string.IsNullOrEmpty(localizationKey))
            {
                useLocalizationKey = true;
                hasContent = true;
            }
            else if (!string.IsNullOrEmpty(rawTemplate))
            {
                useLocalizationKey = false;
                hasContent = true;
            }
        }
    }

    private void OnEnable()
    {
        if (targetText == null)
        {
            TryGetComponent(out targetText);
        }

        SubscribeEvents();
        Refresh();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    public void SetLocalizationKey(string locKey, string fallbackTemplate = null)
    {
        if (string.IsNullOrEmpty(locKey))
        {
            SetTemplate(fallbackTemplate ?? string.Empty);
            return;
        }

        localizationKey = locKey;
        rawTemplate = fallbackTemplate ?? string.Empty;
        useLocalizationKey = true;
        hasContent = true;
        Refresh();
    }

    public void SetTemplate(string template)
    {
        localizationKey = null;
        rawTemplate = template ?? string.Empty;
        useLocalizationKey = false;
        hasContent = true;
        Refresh();
    }

    public void Clear()
    {
        localizationKey = null;
        rawTemplate = string.Empty;
        useLocalizationKey = false;
        hasContent = true;

        if (targetText == null)
        {
            TryGetComponent(out targetText);
        }

        if (targetText != null && targetText.text.Length > 0)
        {
            targetText.text = string.Empty;
        }
    }

    public void Refresh()
    {
        if (this == null || !hasContent)
        {
            return;
        }

        if (targetText == null)
        {
            TryGetComponent(out targetText);
            if (targetText == null)
            {
                return;
            }
        }

        string sourceTemplate = ResolveSourceTemplate();
        InputGlyphManager manager = EnsureSubscribedManager();

        if (targetText.spriteAsset == null && TMP_Settings.defaultSpriteAsset == null && manager != null)
        {
            TMP_SpriteAsset spriteAsset = manager.GetSpriteAsset();
            if (spriteAsset != null)
            {
                targetText.spriteAsset = spriteAsset;
            }
        }

        string formatted = manager != null
            ? manager.FormatTextWithGlyphs(sourceTemplate)
            : sourceTemplate;

        if (!string.Equals(targetText.text, formatted, StringComparison.Ordinal))
        {
            targetText.text = formatted;
        }
    }

    private string ResolveSourceTemplate()
    {
        if (!useLocalizationKey || string.IsNullOrEmpty(localizationKey))
        {
            return rawTemplate ?? string.Empty;
        }

        Parser parser = Parser.Instance;
        if (parser != null &&
            parser.strings != null &&
            parser.strings.Count > 0 &&
            Enum.TryParse(localizationKey, out EStringType enumValue))
        {
            StringText found = parser.strings.Find(x => x != null && x.stringType == enumValue);
            if (found != null && found.stringText != null)
            {
                return found.stringText;
            }
        }

        return rawTemplate ?? string.Empty;
    }

    private void SubscribeEvents()
    {
        Parser.OnLanguageChanged -= HandleLanguageChanged;
        Parser.OnLanguageChanged += HandleLanguageChanged;

        InputGlyphManager.OnManagerInitialized -= HandleManagerInitialized;
        InputGlyphManager.OnManagerInitialized += HandleManagerInitialized;

        EnsureSubscribedManager();
    }

    private void UnsubscribeEvents()
    {
        Parser.OnLanguageChanged -= HandleLanguageChanged;
        InputGlyphManager.OnManagerInitialized -= HandleManagerInitialized;

        if (subscribedManager != null)
        {
            subscribedManager.OnGlyphsChanged -= HandleGlyphsChanged;
            subscribedManager = null;
        }
    }

    private InputGlyphManager EnsureSubscribedManager()
    {
        if (subscribedManager != null)
        {
            return subscribedManager;
        }

        InputGlyphManager manager = InputGlyphManager.EnsureInstance();
        if (manager != null && isActiveAndEnabled)
        {
            subscribedManager = manager;
            subscribedManager.OnGlyphsChanged -= HandleGlyphsChanged;
            subscribedManager.OnGlyphsChanged += HandleGlyphsChanged;
        }

        return manager;
    }

    private void HandleManagerInitialized(InputGlyphManager manager)
    {
        if (this == null || !isActiveAndEnabled || manager == null)
        {
            return;
        }

        if (subscribedManager != manager)
        {
            if (subscribedManager != null)
            {
                subscribedManager.OnGlyphsChanged -= HandleGlyphsChanged;
            }

            subscribedManager = manager;
            subscribedManager.OnGlyphsChanged -= HandleGlyphsChanged;
            subscribedManager.OnGlyphsChanged += HandleGlyphsChanged;
        }

        Refresh();
    }

    private void HandleGlyphsChanged()
    {
        if (this == null || !isActiveAndEnabled)
        {
            return;
        }

        Refresh();
    }

    private void HandleLanguageChanged(int language)
    {
        if (this == null || !isActiveAndEnabled)
        {
            return;
        }

        Refresh();
    }
}
