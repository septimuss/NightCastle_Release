using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UI.Popups;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SmithManager : MonoBehaviour
{
    private const int MaxWeaponLevel = 30;
    private const string ColorUp = "#4CFF4C";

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

    [Header("Enhancement Info UI")]
    [SerializeField] private GameObject weaponEnhanceInfo;
    [SerializeField] private TMP_Text soulLabelText;
    [SerializeField] private Image infoIconImage;
    [SerializeField] private TMP_Text infoNameText;
    [SerializeField] private TMP_Text levelLabelText;
    [SerializeField] private TMP_Text levelValueText;
    [SerializeField] private TMP_Text statLinesText;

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

    private readonly List<Item> weaponItems = new List<Item>();
    private readonly List<GameObject> weaponButtons = new List<GameObject>();
    private Item selectedWeapon;
    private int selectedWeaponIndex = -1;
    private bool isPopupActive = false;

    private sealed class WeaponButtonFocusHandler : MonoBehaviour, ISelectHandler
    {
        private Action onSelected;

        public void Initialize(Action callback)
        {
            onSelected = callback;
        }

        public void OnSelect(BaseEventData eventData)
        {
            onSelected?.Invoke();
        }
    }

    private void Awake()
    {
        activeInstance = this;
        SetEnhancePanelsActive(false);
        SetupButtonTexts();
    }

    private void OnEnable()
    {
        activeInstance = this;
        Parser.OnLanguageChanged -= HandleLanguageChanged;
        Parser.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        Parser.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void OnDestroy()
    {
        Parser.OnLanguageChanged -= HandleLanguageChanged;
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
        SetEnhancePanelsActive(false);
        UpdateSoulDisplay();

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

    public bool IsEnhanceUIActive()
    {
        return enhanceUI != null && enhanceUI.activeInHierarchy;
    }

    public bool IsPopupActive()
    {
        return isPopupActive;
    }

    public void CloseEnhanceUI()
    {
        ShowMainMenu();
    }

    private void SetEnhancePanelsActive(bool active)
    {
        if (enhanceUI != null)
        {
            enhanceUI.SetActive(active);
        }

        if (weaponEnhanceInfo != null)
        {
            weaponEnhanceInfo.SetActive(active);
        }
    }

    private void HandleLanguageChanged(int _)
    {
        SetupButtonTexts();

        if (IsEnhanceUIActive())
        {
            RefreshWeaponButtons();
            if (selectedWeapon != null && selectedWeapon.itemId != 0)
            {
                UpdateWeaponEnhanceInfo(selectedWeapon);
            }
        }
    }

    private void SetupButtonTexts()
    {
        if (enhanceButton != null)
        {
            TMP_Text txt = enhanceButton.GetComponentInChildren<TMP_Text>();
            if (txt != null) txt.text = Parser.Instance.FindStringByEnum("BTN_SMITH_ENHANCE");
        }

        if (talkButton != null)
        {
            TMP_Text txt = talkButton.GetComponentInChildren<TMP_Text>();
            if (txt != null) txt.text = Parser.Instance.FindStringByEnum("BTN_TALK");
        }

        if (leaveButton != null)
        {
            TMP_Text txt = leaveButton.GetComponentInChildren<TMP_Text>();
            if (txt != null) txt.text = Parser.Instance.FindStringByEnum("BTN_LEAVE");
        }

        if (top != null)
        {
            top.text = Parser.Instance.FindStringByEnum("TXT_SMITH_TOP");
        }

        if (soulLabelText != null)
        {
            soulLabelText.text = MenuDetailPanel.GetLocalized("LABEL_SOUL", "Soul");
        }

        if (levelLabelText != null)
        {
            levelLabelText.text = MenuDetailPanel.GetLocalized("LABEL_LEVEL", "Level");
        }
    }

    private void InitializeSmith()
    {
        if (topBar != null) topBar.SetActive(false);
        if (menuBox != null) menuBox.SetActive(false);
        SetEnhancePanelsActive(false);
        UpdateSoulDisplay();
        SoulPanelDisplay(true);
        ShowMainMenu();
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
        SetEnhancePanelsActive(false);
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
        SetEnhancePanelsActive(false);
        SoulPanelDisplay(false);
        StartCoroutine(WaitForDialog(1f, talkDialogId, ShowMainMenu));
    }

    public void OnLeaveButtonClicked()
    {
        canvas.interactable = false;
        if (topBar != null) topBar.SetActive(false);
        if (menuBox != null) menuBox.SetActive(false);
        SetEnhancePanelsActive(false);
        SoulPanelDisplay(false);
        shopNpcController.SetSmiling(true);
        StartCoroutine(WaitForDialog(1f, byeDialogId, LeaveToGame));
    }

    private void ShowEnhanceUI()
    {
        if (topBar != null) topBar.SetActive(true);
        if (menuBox != null) menuBox.SetActive(false);
        SetEnhancePanelsActive(true);
        SetupButtonTexts();
        CreateWeaponButtons();
        UpdateSoulDisplay();

        if (weaponButtons.Count > 0 && weaponItems.Count > 0)
        {
            OnWeaponFocused(weaponItems[0], 0);
            FocusWeaponButton(0);
        }
        else
        {
            UpdateWeaponEnhanceInfo(null);
        }
    }

    private void CreateWeaponButtons()
    {
        ClearWeaponButtons();
        weaponItems.Clear();

        if (DataBase.Instance != null && DataBase.Instance.inventoryItems != null)
        {
            foreach (Item item in DataBase.Instance.inventoryItems.Values)
            {
                if (item != null && item.itemType == EItemType.weapon)
                {
                    weaponItems.Add(item);
                }
            }
        }

        var createdButtons = new List<Button>(weaponItems.Count);

        for (int i = 0; i < weaponItems.Count; i++)
        {
            GameObject buttonObj = CreateWeaponButton(weaponItems[i], i);
            Button btn = buttonObj.GetComponent<Button>();
            if (btn != null)
            {
                createdButtons.Add(btn);
            }
        }

        // 목록 내 상하 명시적 네비게이션 연결 (좌우 차단)
        for (int i = 0; i < createdButtons.Count; i++)
        {
            Navigation nav = createdButtons[i].navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnUp = createdButtons.Count > 1
                ? createdButtons[(i - 1 + createdButtons.Count) % createdButtons.Count]
                : null;
            nav.selectOnDown = createdButtons.Count > 1
                ? createdButtons[(i + 1) % createdButtons.Count]
                : null;
            nav.selectOnLeft = null;
            nav.selectOnRight = null;
            createdButtons[i].navigation = nav;
        }
    }

    private GameObject CreateWeaponButton(Item weapon, int index)
    {
        GameObject buttonObj = Instantiate(weaponButtonPrefab, weaponContainer);
        Button button = buttonObj.GetComponent<Button>();

        SetupWeaponButton(buttonObj, weapon);

        int capturedIndex = index;
        Item capturedWeapon = weapon;

        if (button != null)
        {
            button.onClick.AddListener(() => SelectWeapon(capturedWeapon, capturedIndex));
        }

        WeaponButtonFocusHandler focusHandler = buttonObj.GetComponent<WeaponButtonFocusHandler>();
        if (focusHandler == null)
        {
            focusHandler = buttonObj.AddComponent<WeaponButtonFocusHandler>();
        }
        focusHandler.Initialize(() => OnWeaponFocused(capturedWeapon, capturedIndex));

        weaponButtons.Add(buttonObj);
        return buttonObj;
    }

    private void SetupWeaponButton(GameObject buttonObj, Item weapon)
    {
        if (buttonObj == null || weapon == null) return;

        Image iconImage = buttonObj.transform.Find("Icon")?.GetComponent<Image>();
        if (iconImage != null)
        {
            iconImage.sprite = Parser.Instance.GetSprite(weapon.itemSprite, Parser.Instance.itemSprites);
            iconImage.enabled = (iconImage.sprite != null);
        }

        TMP_Text nameText = buttonObj.transform.Find("Name")?.GetComponent<TMP_Text>();
        if (nameText != null)
        {
            nameText.text = Parser.Instance.FindStringByEnum(weapon.itemName.ToString());
        }

        // 현재 활성화된 우측 텍스트(Level 오브젝트)에 레벨 대신 강화 비용을 표시한다. (Cost 오브젝트는 비활성 유지)
        TMP_Text rightValueText = buttonObj.transform.Find("Level")?.GetComponent<TMP_Text>();
        if (rightValueText != null)
        {
            int currentLevel = DataBase.Instance.GetWeaponLevel(weapon.itemId);
            if (currentLevel >= MaxWeaponLevel)
            {
                rightValueText.text = "-";
                rightValueText.color = Color.white;
            }
            else
            {
                int enhanceCost = CalculateEnhanceCost(weapon);
                rightValueText.text = $"{enhanceCost}";
                rightValueText.color = (DataBase.Instance.currentSoul < enhanceCost) ? Color.red : Color.white;
            }
        }
    }

    private void OnWeaponFocused(Item weapon, int index)
    {
        selectedWeapon = weapon;
        selectedWeaponIndex = index;
        ResetWeaponButtonColors();
        UpdateWeaponEnhanceInfo(weapon);
    }

    private void SelectWeapon(Item weapon, int index)
    {
        selectedWeapon = weapon;
        selectedWeaponIndex = index;

        UpdateWeaponEnhanceInfo(weapon);
        UpdateWeaponButtonSelection();
        ShowEnhanceConfirmPopup();
    }

    private void UpdateWeaponEnhanceInfo(Item weapon)
    {
        if (weapon == null || weapon.itemId == 0)
        {
            if (infoIconImage != null)
            {
                infoIconImage.sprite = null;
                infoIconImage.enabled = false;
            }

            if (infoNameText != null) infoNameText.text = string.Empty;
            if (levelValueText != null) levelValueText.text = string.Empty;
            if (statLinesText != null) statLinesText.text = string.Empty;
            return;
        }

        int currentLevel = DataBase.Instance.GetWeaponLevel(weapon.itemId);
        bool isMax = currentLevel >= MaxWeaponLevel;
        int nextLevel = Mathf.Min(currentLevel + 1, MaxWeaponLevel);

        // 1. InfoTop (Icon, Name)
        if (infoIconImage != null)
        {
            infoIconImage.sprite = Parser.Instance.GetSprite(weapon.itemSprite, Parser.Instance.itemSprites);
            infoIconImage.enabled = (infoIconImage.sprite != null);
        }

        if (infoNameText != null)
        {
            infoNameText.text = Parser.Instance.FindStringByEnum(weapon.itemName.ToString());
        }

        // 2. LevelInfo
        if (levelLabelText != null)
        {
            levelLabelText.text = MenuDetailPanel.GetLocalized("LABEL_LEVEL", "Level");
        }

        if (levelValueText != null)
        {
            levelValueText.text = isMax
                ? "MAX"
                : $"{currentLevel} → <color={ColorUp}>{nextLevel}</color>";
        }

        // 3. StatLines (공격력 1종류만 표시)
        if (statLinesText != null)
        {
            Weapon curWeapon = LookupWeapon(weapon.itemId, currentLevel);
            Weapon nextWeapon = isMax ? curWeapon : (LookupWeapon(weapon.itemId, nextLevel) ?? curWeapon);

            if (curWeapon == null)
            {
                statLinesText.text = string.Empty;
            }
            else
            {
                string lblAtk = MenuDetailPanel.GetLocalized("LABEL_ATK", "ATK");
                if (!isMax && nextWeapon != null && nextWeapon.atkValue != curWeapon.atkValue)
                {
                    statLinesText.text = $"{lblAtk}: {curWeapon.atkValue}% → <color={ColorUp}>{nextWeapon.atkValue}%</color>";
                }
                else
                {
                    statLinesText.text = $"{lblAtk}: {curWeapon.atkValue}%";
                }
            }
        }
    }

    private Weapon LookupWeapon(int weaponId, int level)
    {
        if (Parser.Instance == null || Parser.Instance.weaponDict == null)
        {
            return null;
        }

        if (Parser.Instance.weaponDict.TryGetValue((weaponId, level), out Weapon weaponData))
        {
            return weaponData;
        }

        if (Parser.Instance.weaponDict.TryGetValue((weaponId, 1), out weaponData))
        {
            return weaponData;
        }

        return null;
    }

    private void ShowEnhanceConfirmPopup()
    {
        if (selectedWeapon == null || selectedWeapon.itemId == 0) return;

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
                    ResetWeaponButtonColors();
                    FocusWeaponButton();
                })
                .Show();
            return;
        }

        int enhanceCost = CalculateEnhanceCost(selectedWeapon);
        var template = Parser.Instance.FindStringByEnum("TXT_SMITH_LEVEL_QUESTION");
        string confirmMessage = string.Format(template, enhanceCost.ToString("N0"));

        canvas.interactable = false;
        isPopupActive = true;

        PopupUI.Instance.SetCanvas(canvas)
            .PopupType(PopupType.select)
            .SetMessage(confirmMessage)
            .OnYes(ConfirmEnhancement)
            .OnNo(ResetEnhanceUI)
            .Show();
    }

    private void ResetWeaponButtonColors()
    {
        for (int i = 0; i < weaponButtons.Count; i++)
        {
            if (weaponButtons[i] == null) continue;
            Image background = weaponButtons[i].GetComponent<Image>();
            if (background != null)
            {
                background.color = Color.white;
            }
        }
    }

    private void UpdateWeaponButtonSelection()
    {
        for (int i = 0; i < weaponButtons.Count; i++)
        {
            if (weaponButtons[i] == null) continue;
            Image background = weaponButtons[i].GetComponent<Image>();
            if (background != null)
            {
                background.color = (i == selectedWeaponIndex) ? Color.yellow : Color.white;
            }
        }
    }

    private void ConfirmEnhancement()
    {
        isPopupActive = true;
        int enhanceCost = CalculateEnhanceCost(selectedWeapon);

        if (DataBase.Instance.currentSoul >= enhanceCost)
        {
            DataBase.Instance.CalculateSoul(-enhanceCost);
            DataBase.Instance.IncreaseWeaponLevel(selectedWeapon.itemId);

            // 현재 장착중인 무기라면 다시 장착하여 스탯 갱신
            if (DataBase.Instance.equippedWeapon != null &&
                DataBase.Instance.equippedWeapon.itemId == selectedWeapon.itemId)
            {
                DataBase.Instance.EquipWeapon(DataBase.Instance.equippedWeapon);
            }

            // UI 즉시 동기화
            UpdateSoulDisplay();
            RefreshWeaponButtons();
            UpdateWeaponEnhanceInfo(selectedWeapon);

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
        isPopupActive = false;
        canvas.interactable = true;
        PopupUI.Instance.ResetPopup();
        ResetWeaponButtonColors();
        FocusWeaponButton();
        if (selectedWeapon != null && selectedWeapon.itemId != 0)
        {
            UpdateWeaponEnhanceInfo(selectedWeapon);
        }
    }

    private void SoulPanelDisplay(bool visible)
    {
        if (soulpanel != null)
        {
            soulpanel.alpha = visible ? 1f : 0f;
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
        selectedWeapon = null;
        selectedWeaponIndex = -1;
    }

    private int CalculateEnhanceCost(Item weapon)
    {
        int currentLevel = DataBase.Instance.GetWeaponLevel(weapon.itemId);
        return currentLevel * DataBase.Instance.enhanceCostWeapon;
    }

    private void LeaveToGame()
    {
        shopNpcController.SetTalking(false);
        LoadingSceneController.Instance.LoadGameplayScene("Chapel", OnLeaveComplete);
    }

    private void OnLeaveComplete()
    {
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
