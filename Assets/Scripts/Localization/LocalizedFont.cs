using TMPro;
using UnityEngine;

/// <summary>
/// TMP_Text와 동일 오브젝트에 부착되어 현재 활성 언어 폰트(또는 드롭다운 전용 Silver_LangNames)를 자동 동기화한다.
/// 비활성 메뉴 재오픈·씬 전환·동적 생성 프리팹·TMP_Dropdown 런타임 항목 복제 시 OnEnable에서 즉시 반영된다.
/// </summary>
[DisallowMultipleComponent]
public sealed class LocalizedFont : MonoBehaviour, ILocalizedFontReceiver
{
    [SerializeField] private bool useLanguageNamesFont = false;

    private TMP_Text targetText;

    public bool UseLanguageNamesFont => useLanguageNamesFont;

    public void SetUseLanguageNamesFont(bool value)
    {
        if (useLanguageNamesFont == value)
        {
            return;
        }

        useLanguageNamesFont = value;
        if (isActiveAndEnabled)
        {
            RefreshFont();
        }
    }

    private void OnEnable()
    {
        FontManager.Register(this);
        RefreshFont();
    }

    private void OnDisable()
    {
        FontManager.Unregister(this);
    }

    private void OnDestroy()
    {
        FontManager.Unregister(this);
    }

    public void RefreshFont()
    {
        TMP_Text text = EnsureTargetText();
        if (text == null)
        {
            return;
        }

        FontManager.ApplyFontTo(text, useLanguageNamesFont);
    }

    private TMP_Text EnsureTargetText()
    {
        if (targetText == null)
        {
            targetText = GetComponent<TMP_Text>();
        }

        return targetText;
    }
}
