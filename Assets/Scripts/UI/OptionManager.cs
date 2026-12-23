using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UI.Popups;
using WorldTime;
using UnityEngine.EventSystems;

public class OptionManager : MonoBehaviour
{
    [Header("Optional")]
    [SerializeField] private TitleMenu titleMenu;
    [SerializeField] private SystemMenu systemMenu;
    [Header("UI")]
    [SerializeField] private CanvasGroup optionCavas;
    [SerializeField] private TMP_Dropdown languageDropdown;
    [SerializeField] private GameObject configBox;
    [SerializeField] private TMP_Text currentLan;
    [SerializeField] private bool languageChangePopup;
    [Header("SOUND")]
    [SerializeField] private Slider mBGMSoundSlider;
    [SerializeField] private Slider mSFXSoundSlider;
    [Header("Labels")]
    [SerializeField] private TMP_Text languageLabel;
    [SerializeField] private TMP_Text BGMLabel;
    [SerializeField] private TMP_Text SFXLabel;
    [SerializeField] private TMP_Text CloseLabel;
    [Header("Focus Indicator")] // 추가
    [SerializeField] private GameObject bgmFocusIndicator; // 추가
    [SerializeField] private GameObject sfxFocusIndicator; // 추가

    private const float MinVolume = 0.01f;
    private const float VolumeChangeThreshold = 0.0001f;

    private readonly List<LanguageDefinition> dropdownOptions = new List<LanguageDefinition>();
    private int selectedLanguageId;
    private CanvasGroup menuCanvas;
    private Button startBtn;

    private float lastAppliedBGMVolume = -1f;
    private float lastAppliedSFXVolume = -1f;
    private bool isLoadingVolumeSettings;

    public void Initialize(CanvasGroup _menuCanvas, Button _startBtn)
    {
        menuCanvas = _menuCanvas;
        startBtn = _startBtn;
        selectedLanguageId = Parser.Instance != null
            ? Parser.Instance.currentLanguage
            : LocalizationManager.DefaultLanguageId;
        LabelTextSetting();
        CurrentLanguageDisplay();
        LoadVolumeSettings();
        SetFocusIndicators(false, false);
    }

    private void Update()
    {
        UpdateFocusIndicator();
        WatchVolumeSliderChanges();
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
        SoundManager.Instance.SetVolume(SoundType.BGM, volume);
        lastAppliedBGMVolume = volume;
    }

    private void ApplySFXVolume(float volume)
    {
        SoundManager.Instance.SetVolume(SoundType.SFX, volume);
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

    private void UpdateFocusIndicator() // 추가
    {
        // 옵션창이 닫혀있으면 표시 끄기
        if (configBox == null || !configBox.activeInHierarchy)
        {
            SetFocusIndicators(false, false);
            return;
        }

        var es = EventSystem.current;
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

    private bool IsSelectedWithinSlider(GameObject selected, Slider slider) // 추가
    {
        if (selected == null || slider == null) return false;

        Transform t = selected.transform;

        // 슬라이더 자체가 선택되거나,
        if (t == slider.transform) return true;

        // 슬라이더 자식(Handle 포함)이 선택되거나,
        if (t.IsChildOf(slider.transform)) return true;

        // handleRect가 별도로 참조되는 케이스도 방어
        if (slider.handleRect != null && t.IsChildOf(slider.handleRect)) return true;

        return false;
    }

    private void SetFocusIndicators(bool bgm, bool sfx) // 추가
    {
        if (bgmFocusIndicator != null && bgmFocusIndicator.gameObject.activeSelf != bgm)
            bgmFocusIndicator.gameObject.SetActive(bgm);

        if (sfxFocusIndicator != null && sfxFocusIndicator.gameObject.activeSelf != sfx)
            sfxFocusIndicator.gameObject.SetActive(sfx);
    }

    private void LabelTextSetting()
    {
        string language = Parser.Instance.FindStringByEnum("CONFIG_LANGUAGE");
        string bgm = Parser.Instance.FindStringByEnum("CONFIG_BGM");
        string sfx = Parser.Instance.FindStringByEnum("CONFIG_SFX");
        string close = Parser.Instance.FindStringByEnum("MAP_CLOSE");
        languageLabel.text = language;
        BGMLabel.text = bgm;
        SFXLabel.text = sfx;
        CloseLabel.text = close;
    }

    private void CurrentLanguageDisplay()
    {
        if (currentLan == null || Parser.Instance == null)
        {
            return;
        }

        if (LocalizationManager.TryGetById(Parser.Instance.currentLanguage, out LanguageDefinition def) && def != null)
        {
            currentLan.text = def.DisplayName;
            return;
        }

        LanguageDefinition fallback = LocalizationManager.GetDefaultLanguage();
        currentLan.text = fallback != null ? fallback.DisplayName : string.Empty;
    }

    public void OnOption()
    {
        configBox.SetActive(true);
        SetFocusIndicators(false, false); // 추가 (초기엔 드롭다운 포커스)
        CurrentLanguageDisplay();
        LanguageDropdownSetting();
        ApplyCurrentVolumeSettings(false);
    }

    public void OnCloseOption()
    {
        ApplyCurrentVolumeSettings(true);

        if (selectedLanguageId != Parser.Instance.currentLanguage)
        {
            if (languageChangePopup)
            {
                // 언어 변경 확인 팝업 표시
                string confirmMessage = Parser.Instance.FindStringByEnum("TXT_OPTION_QUESTION");
                menuCanvas.interactable = false;
                PopupUI.Instance.SetCanvas(menuCanvas)
                    .PopupType(PopupType.select)
                    .SetMessage(confirmMessage)
                    .OnYes(() => {
                        ApplyLanguageChangeAndClose(selectedLanguageId);
                    })
                    .OnNo(() => {
                        Parser.Instance.SaveGameConfig(Parser.Instance.currentLanguage, GetSafeVolume(mBGMSoundSlider.value), GetSafeVolume(mSFXSoundSlider.value));
                        CompleteOptionClose();
                    })
                    .Show();
            }
            else
            {
                ApplyLanguageChangeAndClose(selectedLanguageId);
            }
        }
        else
        {
            CompleteOptionClose();
        }
    }

    private void ApplyLanguageChangeAndClose(int targetLanguageId)
    {
        bool changed = Parser.Instance.TrySetLanguage(targetLanguageId);
        int effectiveLanguageId = Parser.Instance.currentLanguage;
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

        ApplyCurrentVolumeSettings(false);
        if (changed)
        {
            RefreshWorldTimeDisplayLanguage();
        }
        CompleteOptionClose();
    }

    private void CompleteOptionClose()
    {
        SetFocusIndicators(false, false); // 추가
        LabelTextSetting();
        CurrentLanguageDisplay();
        menuCanvas.interactable = true;
        menuCanvas.alpha = 1f;
        PopupUI.Instance.ResetPopup();
        if (titleMenu != null)
        {
            titleMenu.MenuBtnToggle(true);
        }
        if (systemMenu != null)
        {
            systemMenu.OptionBtnToggle(true);
            systemMenu.LabelTextSetting();
        }
        startBtn.Select();
        configBox.SetActive(false);
        if (MenuService.Current != null)
        {
            MenuService.Current.RefreshLocalization();
            MenuService.Current.IsInSystemSubMenu = false;
        }
    }

    public void LanguageDropdownSetting()
    {
        if (languageDropdown == null)
        {
            return;
        }

        dropdownOptions.Clear();
        languageDropdown.ClearOptions();

        IReadOnlyList<LanguageDefinition> enabledLanguages = LocalizationManager.GetEnabledLanguages();
        for (int i = 0; i < enabledLanguages.Count; i++)
        {
            LanguageDefinition def = enabledLanguages[i];
            dropdownOptions.Add(def);
            languageDropdown.options.Add(new TMP_Dropdown.OptionData(def.DisplayName));
        }

        int currentLanguageId = Parser.Instance != null
            ? Parser.Instance.currentLanguage
            : LocalizationManager.DefaultLanguageId;

        int selectedIndex = FindDropdownIndexByLanguageId(currentLanguageId);
        if (selectedIndex < 0)
        {
            selectedIndex = FindDropdownIndexByLanguageId(LocalizationManager.DefaultLanguageId);
        }
        if (selectedIndex < 0)
        {
            selectedIndex = 0;
        }

        selectedLanguageId = selectedIndex < dropdownOptions.Count
            ? dropdownOptions[selectedIndex].ID
            : LocalizationManager.DefaultLanguageId;

        languageDropdown.SetValueWithoutNotify(selectedIndex);
        languageDropdown.RefreshShownValue();
        languageDropdown.Select();
    }

    public void OnDropdownEvent(int _index)
    {
        // 주의: Option.prefab / Menu.prefab의 onValueChanged가 정적 int(0) 모드로 바인딩되어 있으므로
        // 실제 선택 순번은 languageDropdown.value에서 읽어 영구 언어 ID로 매핑한다.
        int dropdownIndex = languageDropdown != null ? languageDropdown.value : _index;
        if (dropdownIndex >= 0 && dropdownIndex < dropdownOptions.Count)
        {
            selectedLanguageId = dropdownOptions[dropdownIndex].ID;
        }
    }

    private int FindDropdownIndexByLanguageId(int languageId)
    {
        for (int i = 0; i < dropdownOptions.Count; i++)
        {
            if (dropdownOptions[i].ID == languageId)
            {
                return i;
            }
        }

        return -1;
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
        if (mBGMSoundSlider == null || mSFXSoundSlider == null)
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

        // 저장된 볼륨 값으로 슬라이더 설정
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
