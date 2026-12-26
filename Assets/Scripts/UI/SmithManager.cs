using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UI.Popups;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class SmithManager : MonoBehaviour
{
    private const int MaxWeaponLevel = 30;

    [Header("UI Components")]
    [SerializeField] private CanvasGroup canvas;
    [SerializeField] private CanvasGroup soulpanel;
    [SerializeField] private GameObject topBar;
    [SerializeField] private GameObject menuBox;
    [SerializeField] private GameObject enhanceUI;
    [SerializeField] private Button enhanceButton;
    [SerializeField] private Button talkButton;
    [SerializeField] private Button leaveButton;
    [SerializeField] private TMP_Text top;
    [SerializeField] private ShopNpcController shopNpcController;

    [Header("Enhancement UI")]
    [SerializeField] private Transform weaponContainer;
    [SerializeField] private GameObject weaponButtonPrefab;
    [SerializeField] private TMP_Text currentSoulText;

    [Header("Dialog IDs")]
    [SerializeField] private float waitDuration;
    [SerializeField] private string dialogContextKey = "Serene";
    [SerializeField] private int first;
    [SerializeField] private int helloDialogId;
    [SerializeField] private int talkDialogId;
    [SerializeField] private int byeDialogId;

    private static SmithManager activeInstance;

    public static bool IsAnyEnhanceUIActive => activeInstance != null && activeInstance.IsEnhanceUIActive();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        activeInstance = null;
    }

    private List<GameObject> weaponButtons = new List<GameObject>();
    private Item selectedWeapon;
    private int selectedWeaponIndex = -1;
    private bool isPopupActive = false;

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
        if (menuBox != null) menuBox.SetActive(false);
        if (topBar != null) topBar.SetActive(false);
        var interaction = DataBase.Instance.interactions.Find(x => x.id == first);
        if (interaction != null)
        {
            StartCoroutine(WaitForDialog(waitDuration, helloDialogId, InitializeSmith));
        }
        else
        {
            if (DataBase.Instance.IsShopOpened("smith"))
            {
                interaction = new Interaction();
                interaction.id = first;
                interaction.active = false;
                interaction.loop = false;
                if (DataBase.Instance.interactions.Find(x => x.id == first) == null)
                {
                    DataBase.Instance.interactions.Add(interaction);
                }
                StartCoroutine(WaitForDialog(waitDuration, first, InitializeSmith));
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
        enhanceButton.GetComponentInChildren<TMP_Text>().text = Parser.Instance.FindStringByEnum("BTN_SMITH_ENHANCE");
        talkButton.GetComponentInChildren<TMP_Text>().text = Parser.Instance.FindStringByEnum("BTN_TALK");
        leaveButton.GetComponentInChildren<TMP_Text>().text = Parser.Instance.FindStringByEnum("BTN_LEAVE");
        top.text = Parser.Instance.FindStringByEnum("TXT_SMITH_TOP");
    }

    private void InitializeSmith()
    {
        if (topBar != null) topBar.SetActive(false);
        if (menuBox != null) menuBox.SetActive(false);
        enhanceUI.SetActive(false);
        UpdateSoulDisplay();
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
        if (topBar != null) topBar.SetActive(true);
        if (menuBox != null) menuBox.SetActive(true);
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
        if (topBar != null) topBar.SetActive(false);
        if (menuBox != null) menuBox.SetActive(false);
        SoulPanelDisplay(false);
        StartCoroutine(WaitForDialog(1f, talkDialogId, ShowMainMenu));
    }

    public void OnLeaveButtonClicked()
    {
        canvas.interactable = false;
        if (topBar != null) topBar.SetActive(false);
        if (menuBox != null) menuBox.SetActive(false);
        SoulPanelDisplay(false);
        shopNpcController.SetSmiling(true);
        StartCoroutine(WaitForDialog(1f, byeDialogId, LeaveToGame));
    }

    private void ShowEnhanceUI()
    {
        if (topBar != null) topBar.SetActive(true);
        if (menuBox != null) menuBox.SetActive(false);
        enhanceUI.SetActive(true);
        CreateWeaponButtons();
        UpdateSoulDisplay();

        // 첫 번째 무기 버튼 선택
        if (weaponButtons.Count > 0)
        {
            weaponButtons[0].GetComponent<Button>().Select();
            selectedWeaponIndex = 0;
        }
    }

    private void CreateWeaponButtons()
    {
        // 기존 버튼들 제거
        ClearWeaponButtons();

        // 인벤토리에서 무기 아이템만 필터링
        var weaponItems = DataBase.Instance.inventoryItems.Values
            .Where(item => item.itemType == EItemType.weapon)
            .ToList();

        for (int i = 0; i < weaponItems.Count; i++)
        {
            CreateWeaponButton(weaponItems[i], i);
        }
    }

    private void CreateWeaponButton(Item weapon, int index)
    {
        GameObject buttonObj = Instantiate(weaponButtonPrefab, weaponContainer);
        Button button = buttonObj.GetComponent<Button>();

        // 내비게이션 설정
        Navigation nav = button.navigation;
        nav.mode = Navigation.Mode.Automatic; // 자동 내비게이션
        button.navigation = nav;

        // 무기 정보 설정
        SetupWeaponButton(buttonObj, weapon);

        // 버튼 이벤트 설정
        int capturedIndex = index;
        button.onClick.AddListener(() => SelectWeapon(weapon, capturedIndex));

        weaponButtons.Add(buttonObj);
    }

    private void SetupWeaponButton(GameObject buttonObj, Item weapon)
    {
        // 무기 아이콘 설정
        Image iconImage = buttonObj.transform.Find("Icon")?.GetComponent<Image>();
        if (iconImage != null)
        {
            iconImage.sprite = Parser.Instance.GetSprite(weapon.itemSprite, Parser.Instance.itemSprites);
        }

        // 무기 이름 설정
        TMP_Text nameText = buttonObj.transform.Find("Name")?.GetComponent<TMP_Text>();
        if (nameText != null)
        {
            nameText.text = Parser.Instance.FindStringByEnum(weapon.itemName.ToString());
        }

        // 현재 레벨 표시
        TMP_Text levelText = buttonObj.transform.Find("Level")?.GetComponent<TMP_Text>();
        if (levelText != null)
        {
            int currentLevel = DataBase.Instance.GetWeaponLevel(weapon.itemId);
            levelText.text = $"Lv:{currentLevel}";
        }

        // 강화 비용 표시
        TMP_Text costText = buttonObj.transform.Find("Cost")?.GetComponent<TMP_Text>();
        if (costText != null)
        {
            int enhanceCost = CalculateEnhanceCost(weapon);
            costText.text = $"{enhanceCost}";

            // 소울이 부족하면 빨간색으로 표시
            if (DataBase.Instance.currentSoul < enhanceCost)
            {
                costText.color = Color.red;
            }
            else
            {
                costText.color = Color.white;
            }
        }
    }

    private void SelectWeapon(Item weapon, int index)
    {
        selectedWeapon = weapon;
        selectedWeaponIndex = index;

        // 선택된 무기 하이라이트 처리
        UpdateWeaponButtonSelection();

        // 강화 확인 팝업 바로 호출
        ShowEnhanceConfirmPopup();
    }

    private void ShowEnhanceConfirmPopup()
    {
        if (selectedWeapon.itemId == 0) return;

        int currentWeaponLevel = DataBase.Instance.GetWeaponLevel(selectedWeapon.itemId);
        int playerLevel = DataBase.Instance.playerStats.level;

        // 무기 테이블 최대 레벨(30) 또는 에녹의 현재 레벨 상한 체크
        if (currentWeaponLevel >= MaxWeaponLevel || currentWeaponLevel >= playerLevel)
        {
            string levelLimitMessage = Parser.Instance.FindStringByEnum("TXT_SMITH_LEVEL_FAIL");

            canvas.interactable = false;
            isPopupActive = true;

            PopupUI.Instance.SetCanvas(canvas)
                .PopupType(PopupType.message)
                .SetMessage(levelLimitMessage)
                .OnClose(() => {
                    isPopupActive = false;
                    canvas.interactable = true;
                    PopupUI.Instance.ResetPopup();
                    FocusWeaponButton();
                })
                .Show();
            return;
        }

        int enhanceCost = CalculateEnhanceCost(selectedWeapon);
        string weaponNameText = Parser.Instance.FindStringByEnum(selectedWeapon.itemName.ToString());
        var template = Parser.Instance.FindStringByEnum("TXT_SMITH_LEVEL_QUESTION");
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

    private void UpdateWeaponButtonSelection()
    {
        for (int i = 0; i < weaponButtons.Count; i++)
        {
            Image background = weaponButtons[i].GetComponent<Image>();
            if (i == selectedWeaponIndex)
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
        int enhanceCost = CalculateEnhanceCost(selectedWeapon);

        if (DataBase.Instance.currentSoul >= enhanceCost)
        {
            // 소울 차감
            DataBase.Instance.CalculateSoul(-enhanceCost);

            // 무기 레벨 상승
            DataBase.Instance.IncreaseWeaponLevel(selectedWeapon.itemId);

            // 현재 장착중인 무기라면 다시 장착하여 스탯 갱신
            if (DataBase.Instance.equippedWeapon.itemId == selectedWeapon.itemId)
            {
                DataBase.Instance.EquipWeapon(DataBase.Instance.equippedWeapon);
            }

            // UI 업데이트
            UpdateSoulDisplay();
            RefreshWeaponButtons();

            string successMessage = Parser.Instance.FindStringByEnum("TXT_SMITH_RESULT_SUCCESS");
            PopupUI.Instance.SetCanvas(canvas)
                .PopupType(PopupType.message)
                .SetMessage(successMessage)
                .OnClose(ResetEnhanceUI)
                .Show();
        }
        else
        {
            string failMessage = Parser.Instance.FindStringByEnum("TXT_SMITH_RESULT_FAIL");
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
        FocusWeaponButton();
        UpdateWeaponButtonSelection();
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

    private void RefreshWeaponButtons()
    {
        // 기존 버튼들의 정보만 업데이트
        var weaponItems = DataBase.Instance.inventoryItems.Values
            .Where(item => item.itemType == EItemType.weapon)
            .ToList();

        for (int i = 0; i < weaponButtons.Count && i < weaponItems.Count; i++)
        {
            SetupWeaponButton(weaponButtons[i], weaponItems[i]);
        }
    }

    private void ClearWeaponButtons()
    {
        foreach (var button in weaponButtons)
        {
            if (button != null)
                Destroy(button);
        }
        weaponButtons.Clear();
        selectedWeapon = new Item();
        selectedWeaponIndex = -1;
    }

    private int CalculateEnhanceCost(Item weapon)
    {
        int currentLevel = DataBase.Instance.GetWeaponLevel(weapon.itemId);
        // 레벨별 강화 비용 계산 (예: 레벨 * 100)
        return currentLevel * DataBase.Instance.enhanceCostWeapon;
    }

    private void LeaveToGame()
    {
        shopNpcController.SetTalking(false);
        LoadingSceneController.Instance.LoadScene("Chapel", OnLeaveComplete);
    }

    private void OnLeaveComplete()
    {
        // 대장간 위치로 플레이어 이동 (Parser에서 위치 설정 필요)
        Vector2 playerPos = Parser.Instance.smithPos;
        DataBase.Instance.CreatePlayerCharacter(playerPos);
        WorldTime.WorldTime.Instance.StartWorldTime();
        InGameUIManager.Instance.UISetActive(true);
        DataBase.Instance.staminaManager.SwitchStaminaRegen(true);
        InputManager.Instance.LoadCurrentActionMap();
    }
    private void FocusWeaponButton(int index = -1)
    {
        if (weaponButtons == null || weaponButtons.Count == 0) return;

        int target = (index >= 0) ? index : selectedWeaponIndex;
        if (target < 0 || target >= weaponButtons.Count) target = 0;

        var btn = weaponButtons[target].GetComponent<Button>();
        if (btn != null) btn.Select();
    }
}