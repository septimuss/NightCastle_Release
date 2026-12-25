using System;
using System.Collections;
using UnityEngine.EventSystems;
using TMPro;
using UI.Popups;
using UnityEngine;
using UnityEngine.UI;

public class LaboratoryManager : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private CanvasGroup canvas;
    [SerializeField] private CanvasGroup soulpanel;
    [SerializeField] private GameObject menuBox;
    [SerializeField] private GameObject enhanceUI;
    [SerializeField] private Button enhanceButton;
    [SerializeField] private Button talkButton;
    [SerializeField] private Button leaveButton;
    [SerializeField] private TMP_Text top;
    [SerializeField] private ShopNpcController shopNpcController;

    [Header("Enhancement UI")]
    [SerializeField] private LabBibleGridPanel gridPanel;
    [SerializeField] private LabBibleDetailPanel detailPanel;
    [SerializeField] private RectTransform portrait;
    [SerializeField] private TMP_Text currentSoulText;

    [Header("Dialog IDs")]
    [SerializeField] private float waitDuration;
    [SerializeField] private string dialogContextKey = "Rashid";
    [SerializeField] private int first;
    [SerializeField] private int helloDialogId;
    [SerializeField] private int talkDialogId;
    [SerializeField] private int byeDialogId;

    private static LaboratoryManager activeInstance;

    public static bool IsAnyEnhanceUIActive => activeInstance != null && activeInstance.IsEnhanceUIActive();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        activeInstance = null;
    }

    private int selectedBibleId, selectedIndex;
    private Item selectedBible;
    private bool isPopupActive, awaitingYes;
    private LabBiblePreviewBuilder.Preview quote;
    private Vector2 originalPosition;

    private void Awake()
    {
        activeInstance = this;
        originalPosition = portrait.anchoredPosition;
        SetupButtonTexts();
    }

    private void OnEnable()
    {
        activeInstance = this;
        Parser.OnLanguageChanged += LanguageChanged;
    }

    private void OnDisable()
    {
        Parser.OnLanguageChanged -= LanguageChanged;
        if (activeInstance == this) activeInstance = null;
    }

    private void LanguageChanged(int language)
    {
        SetupButtonTexts();
        RefreshDetails();
    }

    private void ShowEnhanceUI()
    {
        if (isPopupActive || IsEnhanceUIActive()) return;
        menuBox.SetActive(false);
        portrait.anchoredPosition = originalPosition + new Vector2(-1030, -150);
        enhanceUI.SetActive(true);
        Rebuild(true);
    }

    private void Rebuild(bool focus)
    {
        var items = LabBibleGridPanel.Owned(Parser.Instance.items, DataBase.Instance.inventoryItems);
        var slot = gridPanel.Populate(items, selectedBibleId, selectedIndex, OnSlotSelected, OnSlotClicked);
        UpdateSoulDisplay();
        if (slot == null)
        {
            selectedBible = null;
            selectedBibleId = selectedIndex = 0;
            if (focus && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            RefreshDetails();
            return;
        }
        SelectSlot(slot);
        if (focus) slot.Button.Select();
    }

    private void SelectSlot(MenuItemSlotView slot)
    {
        selectedBible = slot.BoundItem;
        selectedBibleId = slot.BoundItemId;
        selectedIndex = gridPanel.Reveal(slot);
        RefreshDetails();
    }

    private void OnSlotSelected(MenuItemSlotView slot)
    {
        if (!isPopupActive && IsEnhanceUIActive()) SelectSlot(slot);
    }

    private static LabBiblePreviewBuilder.Preview Read(int id)
    {
        var db = DataBase.Instance;
        return LabBiblePreviewBuilder.Build(id, db.GetBibleLevel(id), db.playerStats.level,
            db.currentSoul, db.enhanceCostBible, Parser.Instance.magicsDict);
    }

    public void RefreshDetails()
    {
        if (IsEnhanceUIActive())
            detailPanel.Render(selectedBible, selectedBible == null ? default : Read(selectedBibleId));
    }

    private void OnSlotClicked(MenuItemSlotView slot)
    {
        if (isPopupActive || !IsEnhanceUIActive() || !slot.IsOwned) return;
        if (!DataBase.Instance.inventoryItems.ContainsKey(slot.BoundItemId)) { Rebuild(true); return; }
        slot.Button.Select();
        SelectSlot(slot);
        quote = Read(slot.BoundItemId);
        isPopupActive = true;
        gridPanel.Lock(true);
        canvas.interactable = false;
        var popup = PopupUI.Instance;
        BibleAbilityTextFormatter.ApplyStyle(popup.messagePopup);
        BibleAbilityTextFormatter.ApplyStyle(popup.selectPopup);
        if (!quote.CanUpgrade) { Result(quote.Reason); return; }

        string question = string.Format(Parser.Instance.FindStringByEnum("TXT_LAB_LEVEL_QUESTION"), quote.Cost.ToString("N0"));
        string extra = BibleAbilityTextFormatter.UnlockLine(quote.Id, quote.Level);
        awaitingYes = true;
        popup.SetCanvas(canvas).PopupType(PopupType.select)
            .SetMessage(extra.Length == 0 ? question : question + "\n" + extra)
            .OnYes(ConfirmEnhancement).OnNo(FinishPopup).Show();
    }

    private void ConfirmEnhancement()
    {
        if (!awaitingYes || !isPopupActive) return;
        awaitingYes = false;
        var db = DataBase.Instance;
        var live = Read(quote.Id);
        if (selectedBibleId != quote.Id || !db.inventoryItems.ContainsKey(quote.Id) ||
            !LabBiblePreviewBuilder.CanConfirm(quote, live))
        {
            Rebuild(false);
            Result(live.Reason ?? "LAB_CHANGED");
            return;
        }
        db.CalculateSoul(-quote.Cost);
        db.UpgradeBibleLevel(quote.Id);
        Rebuild(false);
        Result("TXT_LAB_RESULT_SUCCESS");
    }

    private void Result(string key)
    {
        PopupUI.Instance.SetCanvas(canvas).PopupType(PopupType.message)
            .SetMessage(Parser.Instance.FindStringByEnum(key)).OnClose(FinishPopup).Show();
    }

    private void FinishPopup()
    {
        awaitingYes = false;
        PopupUI.Instance.ResetPopup();
        StartCoroutine(RestoreFocus());
    }

    private IEnumerator RestoreFocus()
    {
        // Wait until PopupUI has completed RestoreUIState and submit has been released for this frame.
        yield return null;
        canvas.interactable = true;
        gridPanel.Lock(false);
        isPopupActive = false;
        if (IsEnhanceUIActive()) Rebuild(true);
    }


    private void Start()
    {
        DataBase.Instance.staminaManager.SwitchStaminaRegen(false);
        menuBox.SetActive(false);
        UpdateSoulDisplay();
        var interaction = DataBase.Instance.interactions.Find(x => x.id == first);
        if (interaction != null)
        {
            StartCoroutine(WaitForDialog(waitDuration, helloDialogId, InitializeLaboratory));
        }
        else
        {
            if (DataBase.Instance.IsShopOpened("lab"))
            {
                interaction = new Interaction();
                interaction.id = first;
                interaction.active = false;
                interaction.loop = false;
                if (DataBase.Instance.interactions.Find(x => x.id == first) == null)
                {
                    DataBase.Instance.interactions.Add(interaction);
                }
                StartCoroutine(WaitForDialog(waitDuration, first, InitializeLaboratory));
            }
        }
    }
    // enhanceUI 상태 확인 메서드
    public bool IsEnhanceUIActive()
    {
        return enhanceUI != null && enhanceUI.activeInHierarchy;
    }

    // 팝업 상태 확인 메서드
    public bool IsPopupActive()
    {
        return isPopupActive;
    }

    // enhanceUI 닫기 메서드
    public void CloseEnhanceUI()
    {
        if (!isPopupActive) ShowMainMenu();
    }
    private void SetupButtonTexts()
    {
        // 버튼 텍스트 설정 (Parser에서 가져오거나 직접 설정)
        enhanceButton.GetComponentInChildren<TMP_Text>().text = Parser.Instance.FindStringByEnum("BTN_LAB_ENHANCE");
        talkButton.GetComponentInChildren<TMP_Text>().text = Parser.Instance.FindStringByEnum("BTN_TALK");
        leaveButton.GetComponentInChildren<TMP_Text>().text = Parser.Instance.FindStringByEnum("BTN_LEAVE");
        top.text = Parser.Instance.FindStringByEnum("TXT_LAB_TOP");
    }

    private void InitializeLaboratory()
    {
        menuBox.SetActive(false);
        enhanceUI.SetActive(false);
        SoulPanelDisplay(true);
        ShowMainMenu();
        //StartCoroutine(WaitForDialog(1f, helloDialogId, ShowMainMenu));
    }

    private IEnumerator WaitForDialog(float wait, int dialogId, Action action)
    {
        yield return new WaitForSecondsRealtime(wait);
        shopNpcController.SetTalking(true);
        SoulPanelDisplay(false);
        NPCDialogManager.ShowUIDialog(dialogId, false, action, dialogContextKey);
    }

    private void ShowMainMenu()
    {
        portrait.anchoredPosition = originalPosition;
        canvas.interactable = true;
        menuBox.SetActive(true);
        SoulPanelDisplay(true);
        enhanceUI.SetActive(false);
        enhanceButton.Select();
        shopNpcController.ResetExpression();
    }

    public void OnEnhanceButtonClicked()
    {
        ShowEnhanceUI();
    }

    public void OnTalkButtonClicked()
    {
        canvas.interactable = false;
        menuBox.SetActive(false);
        SoulPanelDisplay(false);
        StartCoroutine(WaitForDialog(1f, talkDialogId, ShowMainMenu));
    }

    public void OnLeaveButtonClicked()
    {
        canvas.interactable = false;
        menuBox.SetActive(false);
        SoulPanelDisplay(false);
        shopNpcController.SetSmiling(true);
        StartCoroutine(WaitForDialog(1f, byeDialogId, LeaveToGame));
    }

    private void SoulPanelDisplay(bool visible)
    {
        if (visible)
        {
            soulpanel.alpha = 1f;
        }
        else
        {
            soulpanel.alpha = 0f;
        }
    }
    private void UpdateSoulDisplay()
    {
        if (currentSoulText != null)
        {
            currentSoulText.text = $"{DataBase.Instance.currentSoul}";
        }
    }

    private void LeaveToGame()
    {
        shopNpcController.SetTalking(false);
        LoadingSceneController.Instance.LoadScene("Chapel", OnLeaveComplete);
    }

    private void OnLeaveComplete()
    {
        Vector2 playerPos = Parser.Instance.labsPos;
        DataBase.Instance.CreatePlayerCharacter(playerPos);
        WorldTime.WorldTime.Instance.StartWorldTime();
        InGameUIManager.Instance.UISetActive(true);
        DataBase.Instance.staminaManager.SwitchStaminaRegen(true);
        InputManager.Instance.LoadCurrentActionMap();
    }
}
