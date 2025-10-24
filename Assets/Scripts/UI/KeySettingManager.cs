using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UI.Popups;

public class KeySettingManager : MonoBehaviour
{
    [Header("Optional")]
    [SerializeField] private TitleMenu titleMenu;
    [SerializeField] private SystemMenu systemMenu;
    [Header("UI")]
    [SerializeField] private GameObject keySettingBox;
    [SerializeField] private Button firstBtn;
    [SerializeField] private CanvasGroup canvasGroup;
    public RebindUI rebindUI;

    BindingButton[] _buttons;
    private CanvasGroup menuCanvas;
    private Button startBtn;

    void Awake()
    {
        if (!canvasGroup) canvasGroup = GetComponent<CanvasGroup>();
        _buttons = GetComponentsInChildren<BindingButton>(true);
    }

    public void Initialize(CanvasGroup _menuCanvas, Button _startBtn)
    {
        menuCanvas = _menuCanvas;
        startBtn = _startBtn;
    }
    public void Show()
    {
        rebindUI.RefreshAllUnder(rebindUI.autoRefreshRoot);
        keySettingBox.SetActive(true);
        firstBtn.Select();
        // 페이지가 보일 때 현재 값으로 라벨 전부 초기화
        RefreshAll();
    }

    public void Hide()
    {
        InputManager.Instance.SaveKeyConfig(rebindUI.actions);
        menuCanvas.interactable = true;
        menuCanvas.alpha = 1f;
        if (titleMenu != null)
        {
            titleMenu.MenuBtnToggle(true);
        }
        if (systemMenu != null)
        {
            systemMenu.OptionBtnToggle(true);
        }
        if (Inventory.Instance != null)
        {
            Inventory.Instance.menu.inSystemMenu = false;
        }
        string savedMsg = Parser.Instance.FindStringByEnum("TXT_KEY_SAVED");
        // 단순 메시지 팝업 호출
        PopupUI.Instance
            .PopupType(PopupType.message) // 확인만 있는 메시지 팝업
            .SetMessage(savedMsg)
            .OnClose(() => { OnClosePopup(); }) // 닫힘 후 상태 초기화
            .Show(); // 내부에서 InputManager.Instance.SwitchActionMap("UI") 호출됨
        keySettingBox.SetActive(false);
    }
    private void OnClosePopup()
    {
        PopupUI.Instance.ResetPopup();
        startBtn.Select();
    }
    public void ResetAllBinding()
    {
        rebindUI.ResetAllBindingsAndClearSaved(
        loadOption: () => Serializer.Load<Option>("option"),
        saveOption: opt => Serializer.Save("option", opt),
        refreshUI: true
        );
    }

    public void RefreshAll()
    {
        if (_buttons == null) return;
        foreach (var b in _buttons)
            if (b != null) b.RefreshLabel();
    }
}
