using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UI.Popups;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static System.Collections.Specialized.BitVector32;

public class LaboratoryManager : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private CanvasGroup canvas;
    [SerializeField] private CanvasGroup soulpanel;
    [SerializeField] private GameObject tobBar;
    [SerializeField] private GameObject menuBox;
    [SerializeField] private GameObject enhanceUI;
    [SerializeField] private Button enhanceButton;
    [SerializeField] private Button talkButton;
    [SerializeField] private Button leaveButton;
    [SerializeField] private TMP_Text top;
    [SerializeField] private ShopNpcController shopNpcController;

    [Header("Enhancement UI")]
    [SerializeField] private Transform bibleContainer;
    [SerializeField] private GameObject bibleButtonPrefab;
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

    private List<GameObject> bibleButtons = new List<GameObject>();
    private Item selectedBible;
    private int selectedBibleIndex = -1;
    private bool isPopupActive = false;
    private const int MaxBibleLevel = 10;

    private void Awake()
    {
        activeInstance = this;
        SetupButtonTexts();
    }

    private void OnEnable()
    {
        activeInstance = this;
    }

    private void OnDestroy()
    {
        if (activeInstance == this)
        {
            activeInstance = null;
        }
    }

    private void Start()
    {
        DataBase.Instance.staminaManager.SwitchStaminaRegen(false);
        menuBox.SetActive(false);
        tobBar.SetActive(false);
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
        ShowMainMenu();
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
        tobBar.SetActive(false);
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
        canvas.interactable = true;
        tobBar.SetActive(true);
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
        tobBar.SetActive(false);
        menuBox.SetActive(false);
        SoulPanelDisplay(false);
        StartCoroutine(WaitForDialog(1f, talkDialogId, ShowMainMenu));
    }

    public void OnLeaveButtonClicked()
    {
        canvas.interactable = false;
        tobBar.SetActive(false);
        menuBox.SetActive(false);
        SoulPanelDisplay(false);
        shopNpcController.SetSmiling(true);
        StartCoroutine(WaitForDialog(1f, byeDialogId, LeaveToGame));
    }

    private void ShowEnhanceUI()
    {
        tobBar.SetActive(true);
        menuBox.SetActive(false);
        enhanceUI.SetActive(true);
        CreateBibleButtons();
        UpdateSoulDisplay();

        // 첫 번째 바이블 버튼 선택
        if (bibleButtons.Count > 0)
        {
            bibleButtons[0].GetComponent<Button>().Select();
            selectedBibleIndex = 0;
        }
    }

    private void CreateBibleButtons()
    {
        // 기존 버튼들 제거
        ClearBibleButtons();

        // 인벤토리에서 바이블 아이템만 필터링
        var bibleItems = DataBase.Instance.inventoryItems.Values
            .Where(item => item.itemType == EItemType.bible)
            .ToList();

        for (int i = 0; i < bibleItems.Count; i++)
        {
            CreateBibleButton(bibleItems[i], i);
        }
    }

    private void CreateBibleButton(Item bible, int index)
    {
        GameObject buttonObj = Instantiate(bibleButtonPrefab, bibleContainer);
        Button button = buttonObj.GetComponent<Button>();

        // 네비게이션 설정
        Navigation nav = button.navigation;
        nav.mode = Navigation.Mode.Automatic; // 자동 네비게이션
        button.navigation = nav;

        // 바이블 정보 설정
        SetupBibleButton(buttonObj, bible);

        // 버튼 이벤트 설정
        int capturedIndex = index;
        button.onClick.AddListener(() => SelectBible(bible, capturedIndex));

        bibleButtons.Add(buttonObj);
    }

    private void SetupBibleButton(GameObject buttonObj, Item bible)
    {
        // 바이블 아이콘 설정
        Image iconImage = buttonObj.transform.Find("Icon")?.GetComponent<Image>();
        if (iconImage != null)
        {
            iconImage.sprite = Parser.Instance.GetSprite(bible.itemSprite, Parser.Instance.itemSprites);
        }

        // 바이블 이름 설정
        TMP_Text nameText = buttonObj.transform.Find("Name")?.GetComponent<TMP_Text>();
        if (nameText != null)
        {
            nameText.text = Parser.Instance.FindStringByEnum(bible.itemName.ToString());
        }

        // 현재 레벨 표시
        TMP_Text levelText = buttonObj.transform.Find("Level")?.GetComponent<TMP_Text>();
        if (levelText != null)
        {
            int currentLevel = DataBase.Instance.GetBibleLevel(bible.itemId);
            levelText.text = (currentLevel >= MaxBibleLevel) ? "Lv:MAX" : $"Lv:{currentLevel}";
        }

        // 강화 비용 표시
        TMP_Text costText = buttonObj.transform.Find("Cost")?.GetComponent<TMP_Text>();
        if (costText != null)
        {
            int currentLevel = DataBase.Instance.GetBibleLevel(bible.itemId);
            if (currentLevel >= MaxBibleLevel)
            {
                costText.text = "-";
                costText.color = Color.white;
            }
            else
            {
                int enhanceCost = CalculateEnhanceCost(bible);
                costText.text = $"{enhanceCost}";
                costText.color = (DataBase.Instance.currentSoul < enhanceCost) ? Color.red : Color.white;
            }
        }
    }

    private void SelectBible(Item bible, int index)
    {
        selectedBible = bible;
        selectedBibleIndex = index;

        // 선택된 바이블 하이라이트 처리
        UpdateBibleButtonSelection();

        // 강화 확인 팝업 바로 호출
        ShowEnhanceConfirmPopup();
    }
    private void ShowEnhanceConfirmPopup()
    {
        if (selectedBible.itemId == 0) return;

        int currentBibleLevel = DataBase.Instance.GetBibleLevel(selectedBible.itemId);
        int playerLevel = DataBase.Instance.playerStats.level;

        // 최대 레벨인지 체크
        if (currentBibleLevel >= MaxBibleLevel)
        {
            string maxLevelMessage = Parser.Instance.FindStringByEnum("TXT_LAB_MAX_LEVEL");
            if (string.IsNullOrEmpty(maxLevelMessage))
                maxLevelMessage = "최대 레벨에 도달해 더 이상 레벨업할 수 없습니다.";

            canvas.interactable = false;
            isPopupActive = true;

            PopupUI.Instance.SetCanvas(canvas)
                .PopupType(PopupType.message)
                .SetMessage(maxLevelMessage)
                .OnClose(() => {
                    isPopupActive = false;
                    canvas.interactable = true;
                    PopupUI.Instance.ResetPopup();
                    FocusBibleButton();
                })
                .Show();
            return;
        }


        // 에녹의 레벨을 넘는지 체크
        if (currentBibleLevel >= playerLevel)
        {
            string levelLimitMessage = Parser.Instance.FindStringByEnum("TXT_LAB_LEVEL_FAIL");

            canvas.interactable = false;
            isPopupActive = true;

            PopupUI.Instance.SetCanvas(canvas)
                .PopupType(PopupType.message)
                .SetMessage(levelLimitMessage)
                .OnClose(() => {
                    isPopupActive = false;
                    canvas.interactable = true;
                    PopupUI.Instance.ResetPopup();
                    FocusBibleButton();
                })
                .Show();
            return;
        }

        int enhanceCost = CalculateEnhanceCost(selectedBible);
        string bibleNameText = Parser.Instance.FindStringByEnum(selectedBible.itemName.ToString());
        var template = Parser.Instance.FindStringByEnum("TXT_LAB_LEVEL_QUESTION");
        var message = string.Format(template, enhanceCost.ToString("N0"));

        string confirmMessage = message;

        canvas.interactable = false;
        isPopupActive = true;

        PopupUI.Instance.SetCanvas(canvas)
            .PopupType(PopupType.select)
            .SetMessage(confirmMessage)
            .OnYes(ConfirmEnhancement)
            .OnNo(ResetEnhanceUI)
            .Show();
    }
    private void UpdateBibleButtonSelection()
    {
        for (int i = 0; i < bibleButtons.Count; i++)
        {
            Image background = bibleButtons[i].GetComponent<Image>();
            if (i == selectedBibleIndex)
            {
                background.color = Color.yellow; // 선택된 아이템 하이라이트
            }
            else
            {
                background.color = Color.white;
            }
        }
    }



    private void ConfirmEnhancement()
    {
        isPopupActive = true; // 팝업 활성화
        int enhanceCost = CalculateEnhanceCost(selectedBible);

        if (DataBase.Instance.currentSoul >= enhanceCost)
        {
            // 소울 차감
            DataBase.Instance.CalculateSoul(-enhanceCost);

            // 바이블 레벨 상승
            DataBase.Instance.UpgradeBibleLevel(selectedBible.itemId);

            // UI 업데이트
            UpdateSoulDisplay();
            RefreshBibleButtons();

            string successMessage = Parser.Instance.FindStringByEnum("TXT_LAB_RESULT_SUCCESS");
            PopupUI.Instance.SetCanvas(canvas)
                .PopupType(PopupType.message)
                .SetMessage(successMessage)
                .OnClose(ResetEnhanceUI)
                .Show();
        }
        else
        {
            string failMessage = Parser.Instance.FindStringByEnum("TXT_LAB_RESULT_FAIL");
            PopupUI.Instance.SetCanvas(canvas)
                .PopupType(PopupType.message)
                .SetMessage(failMessage)
                .OnClose(ResetEnhanceUI)
                .Show();
        }
    }

    private void ResetEnhanceUI()
    {
        isPopupActive = false; // 팝업 비활성화
        canvas.interactable = true;
        PopupUI.Instance.ResetPopup();
        FocusBibleButton();
        UpdateBibleButtonSelection();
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

    private void RefreshBibleButtons()
    {
        // 기존 버튼들의 정보만 업데이트
        var bibleItems = DataBase.Instance.inventoryItems.Values
            .Where(item => item.itemType == EItemType.bible)
            .ToList();

        for (int i = 0; i < bibleButtons.Count && i < bibleItems.Count; i++)
        {
            SetupBibleButton(bibleButtons[i], bibleItems[i]);
        }
    }

    private void ClearBibleButtons()
    {
        foreach (var button in bibleButtons)
        {
            if (button != null)
                Destroy(button);
        }
        bibleButtons.Clear();
        selectedBible = new Item();
        selectedBibleIndex = -1;
    }

    private int CalculateEnhanceCost(Item bible)
    {
        int currentLevel = DataBase.Instance.GetBibleLevel(bible.itemId);
        // 레벨별 강화 비용 계산 (예: 레벨 * 100)
        return currentLevel * DataBase.Instance.enhanceCostBible;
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
    private void FocusBibleButton(int index = -1)
    {
        if (bibleButtons == null || bibleButtons.Count == 0) return;

        int target = (index >= 0) ? index : selectedBibleIndex;
        if (target < 0 || target >= bibleButtons.Count) target = 0;

        var btn = bibleButtons[target].GetComponent<Button>();
        if (btn != null) btn.Select();
    }
}