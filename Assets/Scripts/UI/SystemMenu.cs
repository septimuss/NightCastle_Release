using Asset.Scripts.Manager;
using Asset.Scripts.Scene;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UI.Popups;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class SystemMenu : MonoBehaviour
{
    [SerializeField] private Button systemBtn;
    [SerializeField] private Button configBtn;
    [SerializeField] private Button gamepadBtn;
    [SerializeField] private Button keyboardBtn;
    [SerializeField] private Button returnBtn;
    [SerializeField] private OptionManager optionManager;
    [SerializeField] private KeySettingManager keyboardManager;
    [SerializeField] private KeySettingManager gamepadManager;
    [SerializeField] private CanvasGroup menuCanvas; // 메뉴 캔버스 참조 추가

    private IMenuController MenuCtrl => MenuService.Current;

    [Header("Labels")]
    [SerializeField] private TMP_Text gameConfig;
    [SerializeField] private TMP_Text keySetting;
    [SerializeField] private TMP_Text padSetting;
    [SerializeField] private TMP_Text returnTitle;

    private void OnEnable()
    {
        optionManager.Initialize(menuCanvas, configBtn);
        keyboardManager.Initialize(menuCanvas, configBtn);
        gamepadManager.Initialize(menuCanvas, configBtn);
        MenuCtrl?.ClearDetailPanel();
    }
    public void LabelTextSetting()
    {
        string config = Parser.Instance.FindStringByEnum("SYS_GAME_CONFIG");
        string key = Parser.Instance.FindStringByEnum("SYS_KEYBOARD_SETTING");
        string pad = Parser.Instance.FindStringByEnum("SYS_GAMEPAD_SETTING");
        string title = Parser.Instance.FindStringByEnum("SYS_RETURN_TITLE");
        if (gameConfig != null) gameConfig.text = config;
        if (keySetting != null) keySetting.text = key;
        if (padSetting != null) padSetting.text = pad;
        if (returnTitle != null) returnTitle.text = title;
    }
    public void OptionBtnToggle(bool toggle)
    {
        configBtn.gameObject.SetActive(toggle);
        keyboardBtn.gameObject.SetActive(toggle);
        gamepadBtn.gameObject.SetActive(toggle);
        returnBtn.gameObject.SetActive(toggle);
    }
    public void OnSystemOpen()
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && (MenuCtrl == null || !MenuCtrl.IsInSubMenu))
        {
            return;
        }

        OptionBtnToggle(true);
        LabelTextSetting();
        configBtn.Select();
    }
    public void OnConfig()
    {
        if (MenuCtrl != null) MenuCtrl.IsInSystemSubMenu = true;
        OptionBtnToggle(false);
        optionManager.OnOption();
    }
    public void OnKeyboardConfig()
    {
        if (MenuCtrl != null) MenuCtrl.IsInSystemSubMenu = true;
        OptionBtnToggle(false);
        keyboardManager.Show();
    }
    public void OnGamepadConfig()
    {
        if (MenuCtrl != null) MenuCtrl.IsInSystemSubMenu = true;
        OptionBtnToggle(false);
        gamepadManager.Show();
    }
    public void OnReturnToTitle()
    {
        // 메뉴 캔버스가 있다면 상호작용 비활성화
        if (menuCanvas != null)
        {
            menuCanvas.interactable = false;
        }

        PopupUI.Instance.SetCanvas(menuCanvas) // 캔버스 전달
            .PopupType(PopupType.select)
            .SetMessage(Parser.Instance.FindStringByEnum("TXT_QUITGAME_QUESTION"))
            .OnYes(OnSelectYes)
            .OnNo(OnSelectNo)
            .Show();

    }

    private void OnSelectYes()
    {
        PopupUI.Instance.ResetPopup();
        MenuCtrl?.CloseMenu();
        GameStateManager.Instance.activeState.SwitchState();
    }

    private void OnSelectNo()
    {
        if (menuCanvas != null)
        {
            menuCanvas.interactable = true; // 캔버스 상호작용 복원
        }
        PopupUI.Instance.ResetPopup();
        returnBtn.Select();
        // quitBtn은 PopupUI가 자동으로 복원 (lastSelectedObject를 통해)
    }
}
