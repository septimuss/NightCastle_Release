using Asset.Scripts.Manager;
using Asset.Scripts.Scene;
using System.Collections;
using System.Collections.Generic;
using UI.Popups;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SystemMenu : MonoBehaviour
{
    [SerializeField] private Button systemBtn;
    [SerializeField] private Button configBtn;
    [SerializeField] private Button gamepadBtn;
    [SerializeField] private Button keyboardBtn;
    [SerializeField] private Button returnBtn;
    [SerializeField] private Menu menu;
    [SerializeField] private OptionManager optionManager;
    [SerializeField] private KeySettingManager keyboardManager;
    [SerializeField] private KeySettingManager gamepadManager;
    [SerializeField] private CanvasGroup menuCanvas; // 메뉴 캔버스 참조 추가

    private void OnEnable()
    {
        optionManager.Initialize(menuCanvas, configBtn);
        keyboardManager.Initialize(menuCanvas, configBtn);
        gamepadManager.Initialize(menuCanvas, configBtn);
        Inventory.Instance.TextBoxReset();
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
        OptionBtnToggle(true);
        configBtn.Select();
    }
    public void OnConfig()
    {
        menu.inSystemMenu = true;
        OptionBtnToggle(false);
        optionManager.OnOption();
    }
    public void OnKeyboardConfig()
    {
        menu.inSystemMenu = true;
        OptionBtnToggle(false);
        keyboardManager.Show();
    }
    public void OnGamepadConfig()
    {
        menu.inSystemMenu = true;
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
            .SetMessage(menu.returnTitlePopup)
            .OnYes(OnSelectYes)
            .OnNo(OnSelectNo)
            .Show();

    }

    private void OnSelectYes()
    {
        PopupUI.Instance.ResetPopup();
        menu.CloseMenu();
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
