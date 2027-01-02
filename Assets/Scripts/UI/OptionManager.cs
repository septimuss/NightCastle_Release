using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UI.Popups;
using WorldTime;
using UnityEngine.EventSystems;

public class OptionManager : MonoBehaviour
{
    private const string DefaultLanguagePopupResourcePath = "Prefabs/UI/LanguageSelectPopup";
    private const float MinVolume = 0.01f;
    private const float VolumeChangeThreshold = 0.0001f;

    [Header("Optional")]
    [SerializeField] private TitleMenu titleMenu;
    [SerializeField] private SystemMenu systemMenu;

    [Header("UI")]
    [SerializeField] private CanvasGroup optionCavas;
    [SerializeField] private Button languageButton;
    [SerializeField] private TMP_Text languageValueText;
    [SerializeField] private LanguageSelectPopup languagePopupPrefab;
    [SerializeField] private GameObject configBox;
    [SerializeField] private TMP_Text currentLan;

    [Header("SOUND")]
    [SerializeField] private Slider mBGMSoundSlider;
    [SerializeField] private Slider mSFXSoundSlider;

    [Header("Labels")]
    [SerializeField] private TMP_Text languageLabel;
    [SerializeField] private TMP_Text BGMLabel;
    [SerializeField] private TMP_Text SFXLabel;
    [SerializeField] private TMP_Text CloseLabel;

    [Header("Focus Indicator")]
    [SerializeField] private GameObject bgmFocusIndicator;
    [SerializeField] private GameObject sfxFocusIndicator;

    private readonly List<LanguageEntry> availableLanguagesBuffer = new List<LanguageEntry>();

    private LanguageSelectPopup activeLanguagePopup;
    private Selectable lastFocusedBeforePopup;
    private CanvasGroup menuCanvas;
    private Button startBtn;

    private float lastAppliedBGMVolume = -1f;
    private float lastAppliedSFXVolume = -1f;
    private bool isLoadingVolumeSettings;
    private bool languageButtonBound;

    public bool IsLanguagePopupOpen => activeLanguagePopup != null && activeLanguagePopup.IsOpen;
    public Button LanguageButton => languageButton;
    public TMP_Text LanguageValueText => languageValueText;

    private void Awake()
    {
        EnsureLanguageButtonBinding();
    }

    private void OnDestroy()
    {
        if (languageButton != null)
        {
            languageButton.onClick.RemoveListener(OnClickLanguageButton);
        }
    }

    public void Initialize(CanvasGroup _menuCanvas, Button _startBtn)
    {
        menuCanvas = _menuCanvas;
        startBtn = _startBtn;
        EnsureLanguageButtonBinding();
        LabelTextSetting();
        CurrentLanguageDisplay();
        RefreshLanguageButtonText();
        LoadVolumeSettings();
        SetFocusIndicators(false, false);
    }

    private void Update()
    {
        UpdateFocusIndicator();
        WatchVolumeSliderChanges();
    }

    private void EnsureLanguageButtonBinding()
    {
        if (languageButtonBound || languageButton == null)
        {
            return;
        }

        languageButton.onClick.RemoveListener(OnClickLanguageButton);
        languageButton.onClick.AddListener(OnClickLanguageButton);
        languageButtonBound = true;
    }

    private void WatchVolumeSliderChanges()
    {
        if (isLoadingVolumeSettings)
        {
            return;
        }

        if (configBox == null || !configBox.activeInHierarchy)
        {
            return;
        }

        if (mBGMSoundSlider == null || mSFXSoundSlider == null)
        {
            return;
        }

        float bgmVolume = GetSafeVolume(mBGMSoundSlider.value);
        float sfxVolume = GetSafeVolume(mSFXSoundSlider.value);

        bool changed = false;

        if (IsVolumeChanged(bgmVolume, lastAppliedBGMVolume))
        {
            ApplyBGMVolume(bgmVolume);
            changed = true;
        }

        if (IsVolumeChanged(sfxVolume, lastAppliedSFXVolume))
        {
            ApplySFXVolume(sfxVolume);
            changed = true;
        }

        if (changed)
        {
            SaveVolumeSettings();
        }
    }

    private bool IsVolumeChanged(float current, float previous)
    {
        return previous < 0f || Mathf.Abs(current - previous) > VolumeChangeThreshold;
    }

    private float GetSafeVolume(float value)
    {
        return value <= MinVolume ? MinVolume : value;
    }

    private void ApplyBGMVolume(float volume)
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetVolume(SoundType.BGM, volume);
        }
        lastAppliedBGMVolume = volume;
    }

    private void ApplySFXVolume(float volume)
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetVolume(SoundType.SFX, volume);
        }
        lastAppliedSFXVolume = volume;
    }

    private void ApplyCurrentVolumeSettings(bool save)
    {
        if (mBGMSoundSlider == null || mSFXSoundSlider == null)
        {
            return;
        }

        float bgmVolume = GetSafeVolume(mBGMSoundSlider.value);
        float sfxVolume = GetSafeVolume(mSFXSoundSlider.value);

        ApplyBGMVolume(bgmVolume);
        ApplySFXVolume(sfxVolume);

        if (save)
        {
            SaveVolumeSettings();
        }
    }

    private void UpdateFocusIndicator()
    {
        if (configBox == null || !configBox.activeInHierarchy || IsLanguagePopupOpen)
        {
            SetFocusIndicators(false, false);
            return;
        }

        EventSystem es = EventSystem.current;
        if (es == null)
        {
            SetFocusIndicators(false, false);
            return;
        }

        GameObject selected = es.currentSelectedGameObject;

        bool bgmFocused = IsSelectedWithinSlider(selected, mBGMSoundSlider);
        bool sfxFocused = IsSelectedWithinSlider(selected, mSFXSoundSlider);

        SetFocusIndicators(bgmFocused, sfxFocused);
    }

    private bool IsSelectedWithinSlider(GameObject selected, Slider slider)
    {
        if (selected == null || slider == null) return false;

        Transform t = selected.transform;

        if (t == slider.transform) return true;
        if (t.IsChildOf(slider.transform)) return true;
        if (slider.handleRect != null && t.IsChildOf(slider.handleRect)) return true;

        return false;
    }

    private void SetFocusIndicators(bool bgm, bool sfx)
    {
        if (bgmFocusIndicator != null && bgmFocusIndicator.gameObject.activeSelf != bgm)
            bgmFocusIndicator.gameObject.SetActive(bgm);

        if (sfxFocusIndicator != null && sfxFocusIndicator.gameObject.activeSelf != sfx)
            sfxFocusIndicator.gameObject.SetActive(sfx);
    }

    private void LabelTextSetting()
    {
        if (Parser.Instance == null)
        {
            return;
        }

        if (languageLabel != null) languageLabel.text = Parser.Instance.FindStringByEnum("CONFIG_LANGUAGE");
        if (BGMLabel != null) BGMLabel.text = Parser.Instance.FindStringByEnum("CONFIG_BGM");
        if (SFXLabel != null) SFXLabel.text = Parser.Instance.FindStringByEnum("CONFIG_SFX");
        if (CloseLabel != null) CloseLabel.text = Parser.Instance.FindStringByEnum("MAP_CLOSE");
    }

    private void CurrentLanguageDisplay()
    {
        if (currentLan == null)
        {
            return;
        }

        currentLan.text = GetCurrentLanguageDisplayName();
    }

    private void RefreshLanguageButtonText()
    {
        if (languageValueText == null)
        {
            return;
        }

        languageValueText.text = GetCurrentLanguageDisplayName();
        FontManager.ApplyFontTo(languageValueText, useLanguageNamesFont: true);
    }

    private string GetCurrentLanguageDisplayName()
    {
        LanguageDefinition current = GetCurrentLanguageDefinition();
        return current != null ? current.DisplayName : string.Empty;
    }

    private string GetCurrentLanguageCode()
    {
        LanguageDefinition current = GetCurrentLanguageDefinition();
        return current != null ? current.Code : LocalizationManager.DefaultLanguageCode;
    }

    private LanguageDefinition GetCurrentLanguageDefinition()
    {
        int currentId = Parser.Instance != null
            ? Parser.Instance.currentLanguage
            : LocalizationManager.DefaultLanguageId;

        if (LocalizationManager.TryGetById(currentId, out LanguageDefinition def) && def != null)
        {
            return def;
        }

        return LocalizationManager.GetDefaultLanguage();
    }

    public void OnOption()
    {
        EnsureLanguageButtonBinding();
        if (configBox != null)
        {
            configBox.SetActive(true);
        }

        SetFocusIndicators(false, false);
        LabelTextSetting();
        CurrentLanguageDisplay();
        RefreshLanguageButtonText();
        ApplyCurrentVolumeSettings(false);
        SelectLanguageButton();
    }

    public void OnClickLanguageButton()
    {
        if (IsLanguagePopupOpen)
        {
            return;
        }

        LanguageSelectPopup popup = GetOrCreateLanguagePopup();
        if (popup == null)
        {
            Debug.LogError("[OptionManager] LanguageSelectPopup 인스턴스를 생성할 수 없습니다.", this);
            return;
        }

        lastFocusedBeforePopup = languageButton;

        availableLanguagesBuffer.Clear();
        IReadOnlyList<LanguageDefinition> enabledLanguages = LocalizationManager.GetEnabledLanguages();
        for (int i = 0; i < enabledLanguages.Count; i++)
        {
            LanguageDefinition def = enabledLanguages[i];
            availableLanguagesBuffer.Add(new LanguageEntry(def.Code, def.DisplayName));
        }

        SetFocusIndicators(false, false);
        popup.Open(
            availableLanguagesBuffer,
            GetCurrentLanguageCode(),
            OnLanguageSelected,
            RestoreFocusToLanguageButton);
    }

    private void OnLanguageSelected(string newCode)
    {
        if (LocalizationManager.TryGetByCode(newCode, out LanguageDefinition targetDef) && targetDef != null)
        {
            ApplyLanguageChange(targetDef.ID);
        }

        RestoreFocusToLanguageButton();
    }

    private void ApplyLanguageChange(int targetLanguageId)
    {
        bool changed = Parser.Instance != null && Parser.Instance.TrySetLanguage(targetLanguageId);
        int effectiveLanguageId = Parser.Instance != null
            ? Parser.Instance.currentLanguage
            : targetLanguageId;

        if (Parser.Instance != null)
        {
            if (mBGMSoundSlider != null && mSFXSoundSlider != null)
            {
                Parser.Instance.SaveGameConfig(
                    effectiveLanguageId,
                    GetSafeVolume(mBGMSoundSlider.value),
                    GetSafeVolume(mSFXSoundSlider.value));
            }
            else
            {
                Option existing = Serializer.Load<Option>("option");
                float bgm = existing != null ? GetSafeVolume(existing.bgmVolume) : 1.0f;
                float sfx = existing != null ? GetSafeVolume(existing.sfxVolume) : 1.0f;
                Parser.Instance.SaveGameConfig(effectiveLanguageId, bgm, sfx);
            }
        }

        ApplyCurrentVolumeSettings(false);
        LabelTextSetting();
        CurrentLanguageDisplay();
        RefreshLanguageButtonText();

        if (titleMenu != null)
        {
            titleMenu.RefreshLocalization();
        }

        if (systemMenu != null)
        {
            systemMenu.LabelTextSetting();
        }

        if (MenuService.Current != null)
        {
            MenuService.Current.RefreshLocalization();
        }

        if (changed)
        {
            RefreshWorldTimeDisplayLanguage();
        }
    }

    private void RestoreFocusToLanguageButton()
    {
        Selectable target = lastFocusedBeforePopup != null ? lastFocusedBeforePopup : languageButton;
        lastFocusedBeforePopup = null;

        if (target == null || !target.gameObject.activeInHierarchy || !target.IsInteractable())
        {
            return;
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }
        else
        {
            target.Select();
        }
    }

    private void SelectLanguageButton()
    {
        if (languageButton == null || !languageButton.gameObject.activeInHierarchy)
        {
            return;
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(languageButton.gameObject);
        }
        else
        {
            languageButton.Select();
        }
    }

    private LanguageSelectPopup GetOrCreateLanguagePopup()
    {
        if (activeLanguagePopup != null)
        {
            return activeLanguagePopup;
        }

        Canvas targetCanvas = ResolveTopCanvas();
        if (targetCanvas != null)
        {
            LanguageSelectPopup existing = targetCanvas.GetComponentInChildren<LanguageSelectPopup>(true);
            if (existing != null)
            {
                activeLanguagePopup = existing;
                return activeLanguagePopup;
            }
        }

        LanguageSelectPopup prefab = languagePopupPrefab;
        if (prefab == null)
        {
            prefab = Resources.Load<LanguageSelectPopup>(DefaultLanguagePopupResourcePath);
        }

        if (prefab == null)
        {
            Debug.LogError($"[OptionManager] LanguageSelectPopup 프리팹을 찾을 수 없습니다: Resources/{DefaultLanguagePopupResourcePath}", this);
            return null;
        }

        Transform parent = targetCanvas != null ? targetCanvas.transform : transform;
        activeLanguagePopup = Instantiate(prefab, parent, false);
        activeLanguagePopup.name = prefab.name;
        activeLanguagePopup.transform.SetAsLastSibling();
        activeLanguagePopup.gameObject.SetActive(false);
        return activeLanguagePopup;
    }

    private Canvas ResolveTopCanvas()
    {
        Canvas canvas = GetComponentInParent<Canvas>(true);
        if (canvas != null)
        {
            return canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
        }

        return GetComponentInChildren<Canvas>(true);
    }

    public void OnCloseOption()
    {
        if (IsLanguagePopupOpen)
        {
            return;
        }

        ApplyCurrentVolumeSettings(true);
        CompleteOptionClose();
    }

    private void CompleteOptionClose()
    {
        if (activeLanguagePopup != null && activeLanguagePopup.IsOpen)
        {
            activeLanguagePopup.Close();
        }

        SetFocusIndicators(false, false);
        LabelTextSetting();
        CurrentLanguageDisplay();
        RefreshLanguageButtonText();

        if (menuCanvas != null)
        {
            menuCanvas.interactable = true;
            menuCanvas.alpha = 1f;
        }

        if (PopupUI.HasInstance && PopupUI.Instance != null)
        {
            PopupUI.Instance.ResetPopup();
        }

        if (titleMenu != null)
        {
            titleMenu.MenuBtnToggle(true);
        }

        if (systemMenu != null)
        {
            systemMenu.OptionBtnToggle(true);
            systemMenu.LabelTextSetting();
        }

        if (startBtn != null)
        {
            startBtn.Select();
        }

        if (configBox != null)
        {
            configBox.SetActive(false);
        }

        if (MenuService.Current != null)
        {
            MenuService.Current.RefreshLocalization();
            MenuService.Current.IsInSystemSubMenu = false;
        }
    }

    public void BGMValueChanged()
    {
        ApplyCurrentVolumeSettings(true);
    }

    public void SFXValueChanged()
    {
        ApplyCurrentVolumeSettings(true);
    }

    private void SaveVolumeSettings()
    {
        if (mBGMSoundSlider == null || mSFXSoundSlider == null || Parser.Instance == null)
        {
            return;
        }

        float bgmVolume = GetSafeVolume(mBGMSoundSlider.value);
        float sfxVolume = GetSafeVolume(mSFXSoundSlider.value);
        Parser.Instance.SaveGameConfig(Parser.Instance.currentLanguage, bgmVolume, sfxVolume);
    }

    private void LoadVolumeSettings()
    {
        isLoadingVolumeSettings = true;

        Option option = Serializer.Load<Option>("option");
        if (option != null)
        {
            float bgmVolume = GetSafeVolume(option.bgmVolume);
            float sfxVolume = GetSafeVolume(option.sfxVolume);

            if (mBGMSoundSlider != null)
            {
                mBGMSoundSlider.SetValueWithoutNotify(bgmVolume);
            }

            if (mSFXSoundSlider != null)
            {
                mSFXSoundSlider.SetValueWithoutNotify(sfxVolume);
            }
        }

        isLoadingVolumeSettings = false;
        ApplyCurrentVolumeSettings(false);
    }

    private void RefreshWorldTimeDisplayLanguage()
    {
        WorldTimeDisplay worldTimeDisplay = FindFirstObjectByType<WorldTimeDisplay>();
        if (worldTimeDisplay != null)
        {
            worldTimeDisplay.RefreshTimeLabels();
        }
    }
}
