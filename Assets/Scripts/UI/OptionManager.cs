using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UI.Popups;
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

    private int dropdownValue;
    private CanvasGroup menuCanvas;
    private Button startBtn;

    public void Initialize(CanvasGroup _menuCanvas, Button _startBtn)
    {
        menuCanvas = _menuCanvas;
        startBtn = _startBtn;
        LabelTextSetting();
        CurrentLanguageDisplay();
        LoadVolumeSettings();
        SetFocusIndicators(false, false);
    }
    private void Update()
    {
        UpdateFocusIndicator();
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
        if (currentLan == null)
        {
            return;
        }
        switch (Parser.Instance.currentLanguage)
        {
            case 0:
                currentLan.text = "English(EN)";
                break;
            case 1:
                currentLan.text = "Japanese(JP)";
                break;
            case 2:
                currentLan.text = "Korean(KR)";
                break;
            //case 3:
                //currentLan.text = "Traditional Chinese(CHT)";
                //break;
            //case 4:
                //currentLan.text = "Simplified Chinese(CHS)";
                //break;
        }
    }

    public void OnOption()
    {
        configBox.SetActive(true);
        SetFocusIndicators(false, false); // 추가 (초기엔 드롭다운 포커스)
        CurrentLanguageDisplay();
        LanguageDropdownSetting();
    }

    public void OnCloseOption()
    {
        if (dropdownValue != Parser.Instance.currentLanguage)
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
                        Parser.Instance.currentLanguage = dropdownValue;
                        Parser.Instance.SaveGameConfig(dropdownValue, mBGMSoundSlider.value, mSFXSoundSlider.value);
                        Parser.Instance.StringTextParser(dropdownValue);
                        CompleteOptionClose();
                    })
                    .OnNo(() => {
                        CompleteOptionClose();
                    })
                    .Show();
            }
            else
            {
                Parser.Instance.currentLanguage = dropdownValue;
                Parser.Instance.SaveGameConfig(dropdownValue, mBGMSoundSlider.value, mSFXSoundSlider.value);
                Parser.Instance.StringTextParser(dropdownValue);
                CompleteOptionClose();
            }
        }
        else
        {
            CompleteOptionClose();
        }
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
        }
        startBtn.Select();
        configBox.SetActive(false);
        if (Inventory.Instance != null)
        {
            Inventory.Instance.menu.StringParsing();
            Inventory.Instance.menu.inSystemMenu = false;
        }
    }

    public void LanguageDropdownSetting()
    {
        languageDropdown.ClearOptions();
        languageDropdown.options.Add(new TMP_Dropdown.OptionData("English(EN)"));
        languageDropdown.options.Add(new TMP_Dropdown.OptionData("Japanese(JP)"));
        languageDropdown.options.Add(new TMP_Dropdown.OptionData("Korean(KR)"));
        //languageDropdown.options.Add(new TMP_Dropdown.OptionData("Traditional Chinese(CHT)"));
        //languageDropdown.options.Add(new TMP_Dropdown.OptionData("Simplified Chinese(CHS)"));
        languageDropdown.value = Parser.Instance.currentLanguage;
        languageDropdown.RefreshShownValue();
        languageDropdown.Select();
    }

    public void OnDropdownEvent(int _index)
    {
        dropdownValue = languageDropdown.value;
    }

    public void BGMValueChanged()
    {
        float volume = mBGMSoundSlider.value <= 0.01f ? 0.01f : mBGMSoundSlider.value;
        SoundManager.Instance.SetVolume(SoundType.BGM, volume);
        SaveVolumeSettings(); // 추가
    }

    public void SFXValueChanged()
    {
        float volume = mSFXSoundSlider.value <= 0.01f ? 0.01f : mSFXSoundSlider.value;
        SoundManager.Instance.SetVolume(SoundType.SFX, volume);
        SaveVolumeSettings(); // 추가
    }

    private void SaveVolumeSettings()
    {
        float bgmVolume = mBGMSoundSlider.value <= 0.01f ? 0.01f : mBGMSoundSlider.value;
        float sfxVolume = mSFXSoundSlider.value <= 0.01f ? 0.01f : mSFXSoundSlider.value;
        Parser.Instance.SaveGameConfig(Parser.Instance.currentLanguage, bgmVolume, sfxVolume);
    }

    private void LoadVolumeSettings()
    {
        // 저장된 볼륨 값으로 슬라이더 설정
        Option option = Serializer.Load<Option>("option");
        if (option != null)
        {
            mBGMSoundSlider.value = option.bgmVolume;
            mSFXSoundSlider.value = option.sfxVolume;
        }
    }
}