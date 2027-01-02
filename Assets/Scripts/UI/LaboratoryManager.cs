using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using TMPro;
using UI.Popups;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class LaboratoryManager : MonoBehaviour
{
    private const int MaxBibleLevel = 10;
    private const int ItemsPerPage = 5;
    private const float PageSwitchCooldown = 0.18f;
    private const float HorizontalInputThreshold = 0.5f;

    private const string ColorUp = "#4CFF4C";
    private const string ColorDown = "#FF6B6B";
    private static readonly Color AbilityLockedTextColor = new Color(0.604f, 0.604f, 0.604f, 1f); // #9A9A9A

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
    [SerializeField] private Transform bibleContainer;
    [SerializeField] private GameObject bibleButtonPrefab;
    [SerializeField] private TMP_Text currentSoulText;

    [Header("Enhancement Info UI")]
    [SerializeField] private GameObject bibleEnhanceInfo;
    [SerializeField] private TMP_Text pageNaviText;
    [SerializeField] private TMP_Text soulLabelText;
    [SerializeField] private Image infoIconImage;
    [SerializeField] private TMP_Text infoNameText;
    [SerializeField] private TMP_Text levelLabelText;
    [SerializeField] private TMP_Text levelValueText;
    [SerializeField] private TMP_Text spLabelText;
    [SerializeField] private TMP_Text spValueText;
    [SerializeField] private TMP_Text statLinesText;
    [SerializeField] private Image abilitySlotLv5Image;
    [SerializeField] private TMP_Text abilitySlotLv5Text;
    [SerializeField] private Image abilitySlotLv10Image;
    [SerializeField] private TMP_Text abilitySlotLv10Text;
    [SerializeField] private Sprite abilityUnlockedSprite;
    [SerializeField] private Sprite abilityLockedSprite;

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

    private readonly List<Item> allBibleItems = new List<Item>();
    private readonly List<GameObject> bibleButtons = new List<GameObject>();
    private readonly StringBuilder statSb = new StringBuilder(256);

    private Item selectedBible;
    private int selectedBibleIndex = -1;
    private int currentPage = 0;
    private int totalPages = 0;
    private int focusedLocalIndex = 0;
    private bool isPopupActive = false;

    private int lastHorizontalDir = 0;
    private float nextPageInputTime = 0f;

    private sealed class BibleButtonFocusHandler : MonoBehaviour, ISelectHandler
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

    private void Update()
    {
        if (!IsEnhanceUIActive() || isPopupActive || allBibleItems.Count <= ItemsPerPage || totalPages <= 1)
        {
            lastHorizontalDir = 0;
            return;
        }

        int dir = ReadHorizontalNavigationDirection();
        if (dir == 0)
        {
            lastHorizontalDir = 0;
            return;
        }

        float now = Time.unscaledTime;
        if (dir != lastHorizontalDir || now >= nextPageInputTime)
        {
            ChangePage(dir);
            lastHorizontalDir = dir;
            nextPageInputTime = now + PageSwitchCooldown;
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

        if (bibleEnhanceInfo != null)
        {
            bibleEnhanceInfo.SetActive(active);
        }

        if (!active && pageNaviText != null)
        {
            pageNaviText.gameObject.SetActive(false);
        }
    }

    private void HandleLanguageChanged(int _)
    {
        SetupButtonTexts();

        if (IsEnhanceUIActive())
        {
            RefreshCurrentPageButtons();
            UpdatePageNaviUI();
            if (selectedBible != null && selectedBible.itemId != 0)
            {
                UpdateBibleEnhanceInfo(selectedBible);
            }
        }
    }

    private void SetupButtonTexts()
    {
        if (enhanceButton != null)
        {
            TMP_Text txt = enhanceButton.GetComponentInChildren<TMP_Text>();
            if (txt != null) txt.text = Parser.Instance.FindStringByEnum("BTN_LAB_ENHANCE");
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
            top.text = Parser.Instance.FindStringByEnum("TXT_LAB_TOP");
        }

        if (soulLabelText != null)
        {
            soulLabelText.text = MenuDetailPanel.GetLocalized("LABEL_SOUL", "Soul");
        }

        if (levelLabelText != null)
        {
            levelLabelText.text = MenuDetailPanel.GetLocalized("LABEL_LEVEL", "Level");
        }

        if (spLabelText != null)
        {
            spLabelText.text = MenuDetailPanel.GetLocalized("LABEL_COST", "SP Cost");
        }
    }

    private void InitializeLaboratory()
    {
        if (topBar != null) topBar.SetActive(false);
        if (menuBox != null) menuBox.SetActive(false);
        SetEnhancePanelsActive(false);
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
        UpdateSoulDisplay();

        lastHorizontalDir = 0;
        currentPage = 0;
        focusedLocalIndex = 0;

        CacheAllBibleItems();
        BuildCurrentPageButtons(targetLocalIndex: 0);
        UpdatePageNaviUI();
    }

    private void CacheAllBibleItems()
    {
        allBibleItems.Clear();
        if (DataBase.Instance == null || DataBase.Instance.inventoryItems == null)
        {
            totalPages = 0;
            return;
        }

        foreach (Item item in DataBase.Instance.inventoryItems.Values)
        {
            if (item != null && item.itemType == EItemType.bible)
            {
                allBibleItems.Add(item);
            }
        }

        totalPages = Mathf.CeilToInt(allBibleItems.Count / (float)ItemsPerPage);
        if (totalPages > 0)
        {
            currentPage = Mathf.Clamp(currentPage, 0, totalPages - 1);
        }
        else
        {
            currentPage = 0;
        }
    }

    private void BuildCurrentPageButtons(int targetLocalIndex)
    {
        ClearBibleButtons();

        if (allBibleItems.Count == 0)
        {
            UpdateBibleEnhanceInfo(null);
            return;
        }

        int startIndex = currentPage * ItemsPerPage;
        int count = Mathf.Min(ItemsPerPage, allBibleItems.Count - startIndex);

        var createdButtons = new List<Button>(count);

        for (int localIndex = 0; localIndex < count; localIndex++)
        {
            Item bible = allBibleItems[startIndex + localIndex];
            GameObject buttonObj = CreateBibleButton(bible, localIndex);
            Button btn = buttonObj.GetComponent<Button>();
            if (btn != null)
            {
                createdButtons.Add(btn);
            }
        }

        // 페이지 내 상하 명시적 네비게이션 연결 (좌우는 페이지 전환 전용으로 차단)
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

        int clampedIndex = Mathf.Clamp(targetLocalIndex, 0, bibleButtons.Count - 1);
        Item focusedItem = allBibleItems[startIndex + clampedIndex];

        OnBibleFocused(focusedItem, clampedIndex);
        FocusBibleButton(clampedIndex);
    }

    private GameObject CreateBibleButton(Item bible, int localIndex)
    {
        GameObject buttonObj = Instantiate(bibleButtonPrefab, bibleContainer);
        Button button = buttonObj.GetComponent<Button>();

        SetupBibleButton(buttonObj, bible);

        int capturedLocalIndex = localIndex;
        Item capturedBible = bible;

        if (button != null)
        {
            button.onClick.AddListener(() => SelectBible(capturedBible, capturedLocalIndex));
        }

        BibleButtonFocusHandler focusHandler = buttonObj.GetComponent<BibleButtonFocusHandler>();
        if (focusHandler == null)
        {
            focusHandler = buttonObj.AddComponent<BibleButtonFocusHandler>();
        }
        focusHandler.Initialize(() => OnBibleFocused(capturedBible, capturedLocalIndex));

        bibleButtons.Add(buttonObj);
        return buttonObj;
    }

    private void SetupBibleButton(GameObject buttonObj, Item bible)
    {
        if (buttonObj == null || bible == null) return;

        Image iconImage = buttonObj.transform.Find("Icon")?.GetComponent<Image>();
        if (iconImage != null)
        {
            iconImage.sprite = Parser.Instance.GetSprite(bible.itemSprite, Parser.Instance.itemSprites);
            iconImage.enabled = (iconImage.sprite != null);
        }

        TMP_Text nameText = buttonObj.transform.Find("Name")?.GetComponent<TMP_Text>();
        if (nameText != null)
        {
            nameText.text = Parser.Instance.FindStringByEnum(bible.itemName.ToString());
        }

        // 현재 활성화된 우측 텍스트(Level 오브젝트)에 레벨 대신 강화 비용을 표시한다. (Cost 오브젝트는 비활성 유지)
        TMP_Text rightValueText = buttonObj.transform.Find("Level")?.GetComponent<TMP_Text>();
        if (rightValueText != null)
        {
            int currentLevel = DataBase.Instance.GetBibleLevel(bible.itemId);
            if (currentLevel >= MaxBibleLevel)
            {
                rightValueText.text = "-";
                rightValueText.color = Color.white;
            }
            else
            {
                int enhanceCost = CalculateEnhanceCost(bible);
                rightValueText.text = $"{enhanceCost}";
                rightValueText.color = (DataBase.Instance.currentSoul < enhanceCost) ? Color.red : Color.white;
            }
        }
    }

    private void UpdatePageNaviUI()
    {
        if (pageNaviText == null) return;

        if (allBibleItems.Count <= ItemsPerPage || totalPages <= 1)
        {
            pageNaviText.gameObject.SetActive(false);
            return;
        }

        pageNaviText.gameObject.SetActive(true);
        string pageLabel = MenuDetailPanel.GetLocalized("LABEL_PAGE", "Page");
        pageNaviText.text = $"<sprite name=\"key_left\"> {pageLabel} {currentPage + 1}/{totalPages} <sprite name=\"key_right\">";
    }

    private void ChangePage(int delta)
    {
        if (totalPages <= 1) return;

        currentPage = (currentPage + delta + totalPages) % totalPages;
        BuildCurrentPageButtons(focusedLocalIndex);
        UpdatePageNaviUI();
    }

    private int ReadHorizontalNavigationDirection()
    {
        Vector2 input = Vector2.zero;

        if (InputManager.HasInstance && InputManager.Instance.playerInput != null &&
            InputManager.Instance.playerInput.actions != null)
        {
            InputAction navAction = InputManager.Instance.playerInput.actions.FindAction("UI/Navigate", false);
            if (navAction != null)
            {
                input = navAction.ReadValue<Vector2>();
            }
        }

        if (Mathf.Abs(input.x) < HorizontalInputThreshold && Keyboard.current != null)
        {
            bool left = Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed;
            bool right = Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed;
            if (left && !right) input.x = -1f;
            else if (right && !left) input.x = 1f;
        }

        if (Mathf.Abs(input.x) < HorizontalInputThreshold && Gamepad.current != null)
        {
            Vector2 dpad = Gamepad.current.dpad.ReadValue();
            Vector2 stick = Gamepad.current.leftStick.ReadValue();
            Vector2 pad = Mathf.Abs(dpad.x) >= Mathf.Abs(stick.x) ? dpad : stick;
            if (Mathf.Abs(pad.x) >= HorizontalInputThreshold && Mathf.Abs(pad.x) >= Mathf.Abs(pad.y))
            {
                input = pad;
            }
        }

        if (Mathf.Abs(input.x) >= HorizontalInputThreshold && Mathf.Abs(input.x) >= Mathf.Abs(input.y))
        {
            return input.x < 0f ? -1 : 1;
        }

        return 0;
    }

    private void OnBibleFocused(Item bible, int localIndex)
    {
        selectedBible = bible;
        selectedBibleIndex = localIndex;
        focusedLocalIndex = localIndex;
        ResetBibleButtonColors();
        UpdateBibleEnhanceInfo(bible);
    }

    private void SelectBible(Item bible, int localIndex)
    {
        selectedBible = bible;
        selectedBibleIndex = localIndex;
        focusedLocalIndex = localIndex;

        UpdateBibleEnhanceInfo(bible);
        UpdateBibleButtonSelection();
        ShowEnhanceConfirmPopup();
    }

    private void UpdateBibleEnhanceInfo(Item bible)
    {
        if (bible == null || bible.itemId == 0)
        {
            if (infoIconImage != null)
            {
                infoIconImage.sprite = null;
                infoIconImage.enabled = false;
            }

            if (infoNameText != null) infoNameText.text = string.Empty;
            if (levelValueText != null) levelValueText.text = string.Empty;
            if (spValueText != null) spValueText.text = string.Empty;
            if (statLinesText != null) statLinesText.text = string.Empty;

            ApplyAbilitySlot(abilitySlotLv5Image, abilitySlotLv5Text, null);
            ApplyAbilitySlot(abilitySlotLv10Image, abilitySlotLv10Text, null);
            return;
        }

        int currentLevel = DataBase.Instance.GetBibleLevel(bible.itemId);
        bool isMax = currentLevel >= MaxBibleLevel;
        int nextLevel = Mathf.Min(currentLevel + 1, MaxBibleLevel);

        // 1. InfoTop (Icon, Name)
        if (infoIconImage != null)
        {
            infoIconImage.sprite = Parser.Instance.GetSprite(bible.itemSprite, Parser.Instance.itemSprites);
            infoIconImage.enabled = (infoIconImage.sprite != null);
        }

        if (infoNameText != null)
        {
            infoNameText.text = Parser.Instance.FindStringByEnum(bible.itemName.ToString());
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

        // 3. SPInfo & 4. StatLines
        Magic curMagic = LookupMagic(bible.itemId, currentLevel);
        Magic nextMagic = isMax ? curMagic : (LookupMagic(bible.itemId, nextLevel) ?? curMagic);

        if (spLabelText != null)
        {
            spLabelText.text = MenuDetailPanel.GetLocalized("LABEL_COST", "SP Cost");
        }

        if (spValueText != null)
        {
            if (curMagic == null)
            {
                spValueText.text = "-";
            }
            else if (isMax || nextMagic == null || curMagic.cost == nextMagic.cost)
            {
                spValueText.text = curMagic.cost.ToString(CultureInfo.InvariantCulture);
            }
            else if (nextMagic.cost < curMagic.cost)
            {
                spValueText.text = $"{curMagic.cost} → <color={ColorUp}>{nextMagic.cost}</color>";
            }
            else
            {
                spValueText.text = $"{curMagic.cost} → <color={ColorDown}>{nextMagic.cost}</color>";
            }
        }

        if (statLinesText != null)
        {
            statLinesText.text = BuildStatLines(bible.itemId, currentLevel, nextLevel, isMax, curMagic, nextMagic);
        }

        // 5. AbilitySlotLV5 / AbilitySlotLV10
        IReadOnlyList<BibleAbilityMilestone> milestones = BibleAbilityResolver.GetMilestones(bible.itemId, currentLevel);
        BibleAbilityMilestone lv5Milestone = null;
        BibleAbilityMilestone lv10Milestone = null;

        if (milestones != null)
        {
            for (int i = 0; i < milestones.Count; i++)
            {
                BibleAbilityMilestone m = milestones[i];
                if (m == null) continue;
                if (m.UnlockLevel == BibleAbilityLoader.UnlockLevelFirst)
                {
                    lv5Milestone = m;
                }
                else if (m.UnlockLevel == BibleAbilityLoader.UnlockLevelSecond)
                {
                    lv10Milestone = m;
                }
            }
        }

        ApplyAbilitySlot(abilitySlotLv5Image, abilitySlotLv5Text, lv5Milestone);
        ApplyAbilitySlot(abilitySlotLv10Image, abilitySlotLv10Text, lv10Milestone);
    }

    private Magic LookupMagic(int magicId, int level)
    {
        if (Parser.Instance == null || Parser.Instance.magicsDict == null)
        {
            return null;
        }

        if (Parser.Instance.magicsDict.TryGetValue((magicId, level), out Magic magic))
        {
            return magic;
        }

        if (Parser.Instance.magicsDict.TryGetValue((magicId, 1), out magic))
        {
            return magic;
        }

        return null;
    }

    private string BuildStatLines(int magicId, int currentLevel, int nextLevel, bool isMax, Magic curMagic, Magic nextMagic)
    {
        if (curMagic == null)
        {
            return string.Empty;
        }

        if (nextMagic == null)
        {
            nextMagic = curMagic;
        }

        BibleAbilityResolution curRes = BibleAbilityResolver.Resolve(magicId, currentLevel);
        BibleAbilityResolution nextRes = isMax ? curRes : BibleAbilityResolver.Resolve(magicId, nextLevel);

        float curDefRatio = ResolveEffectiveDefRatio(curMagic, curRes);
        float nextDefRatio = ResolveEffectiveDefRatio(nextMagic, nextRes);
        float curDuration = ResolveEffectiveDuration(curMagic, curRes);
        float nextDuration = ResolveEffectiveDuration(nextMagic, nextRes);

        string lblDamage = MenuDetailPanel.GetLocalized("LABEL_DAMAGE_RATIO", "Damage");
        string lblAtk = MenuDetailPanel.GetLocalized("LABEL_ATK", "ATK");
        string lblDef = MenuDetailPanel.GetLocalized("LABEL_DEF", "DEF");
        string lblHpRec = MenuDetailPanel.GetLocalized("LABEL_HP_RECOVERY", "HP Heal");
        string lblSpRec = MenuDetailPanel.GetLocalized("LABEL_SP_RECOVERY", "SP Heal");
        string lblDuration = MenuDetailPanel.GetLocalized("LABEL_DURATION", "Duration");
        string lblTick = MenuDetailPanel.GetLocalized("LABEL_TICK", "Interval");

        statSb.Clear();

        // Damage Ratio
        if (curMagic.damageRatio > 0f || nextMagic.damageRatio > 0f)
        {
            AppendStatComparison(
                lblDamage,
                FormatPercent(curMagic.damageRatio),
                FormatPercent(nextMagic.damageRatio),
                !isMax && !Mathf.Approximately(curMagic.damageRatio, nextMagic.damageRatio),
                nextMagic.damageRatio > curMagic.damageRatio ? ColorUp : ColorDown);
        }

        // ATK Ratio
        if (!Mathf.Approximately(curMagic.atkRatio, 0f) || !Mathf.Approximately(nextMagic.atkRatio, 0f))
        {
            AppendStatComparison(
                lblAtk,
                FormatSignedPercent(curMagic.atkRatio, isPenalty: curMagic.atkRatio < 0f),
                FormatSignedPercent(nextMagic.atkRatio, isPenalty: nextMagic.atkRatio < 0f),
                !isMax && !Mathf.Approximately(curMagic.atkRatio, nextMagic.atkRatio),
                nextMagic.atkRatio > curMagic.atkRatio ? ColorUp : ColorDown);
        }

        // DEF Ratio (enhance 타입은 DEF 감소 패널티)
        if (!Mathf.Approximately(curDefRatio, 0f) || !Mathf.Approximately(nextDefRatio, 0f))
        {
            bool curPenalty = curMagic.magicType == EMagicType.enhance || curDefRatio < 0f;
            bool nextPenalty = nextMagic.magicType == EMagicType.enhance || nextDefRatio < 0f;
            bool improved = curPenalty
                ? Mathf.Abs(nextDefRatio) < Mathf.Abs(curDefRatio)
                : nextDefRatio > curDefRatio;

            AppendStatComparison(
                lblDef,
                FormatSignedPercent(curDefRatio, curPenalty),
                FormatSignedPercent(nextDefRatio, nextPenalty),
                !isMax && !Mathf.Approximately(curDefRatio, nextDefRatio),
                improved ? ColorUp : ColorDown);
        }

        // HP Recovery
        if (curMagic.hpRecovery > 0 || nextMagic.hpRecovery > 0)
        {
            AppendStatComparison(
                lblHpRec,
                $"+{curMagic.hpRecovery}%",
                $"+{nextMagic.hpRecovery}%",
                !isMax && curMagic.hpRecovery != nextMagic.hpRecovery,
                nextMagic.hpRecovery > curMagic.hpRecovery ? ColorUp : ColorDown);
        }

        // SP Recovery
        if (curMagic.spRecovery > 0 || nextMagic.spRecovery > 0)
        {
            AppendStatComparison(
                lblSpRec,
                $"+{curMagic.spRecovery}",
                $"+{nextMagic.spRecovery}",
                !isMax && curMagic.spRecovery != nextMagic.spRecovery,
                nextMagic.spRecovery > curMagic.spRecovery ? ColorUp : ColorDown);
        }

        // Duration (heal은 짧아질수록 빠른 회복 = 개선, 그 외는 길어질수록 개선)
        if (curDuration > 0f || nextDuration > 0f)
        {
            bool improved = curMagic.magicType == EMagicType.heal
                ? nextDuration < curDuration
                : nextDuration > curDuration;

            AppendStatComparison(
                lblDuration,
                FormatSeconds(curDuration),
                FormatSeconds(nextDuration),
                !isMax && !Mathf.Approximately(curDuration, nextDuration),
                improved ? ColorUp : ColorDown);
        }

        // Tick (짧아질수록 빠른 발동 주기 = 개선)
        if (curMagic.tick > 0f || nextMagic.tick > 0f)
        {
            AppendStatComparison(
                lblTick,
                FormatSeconds(curMagic.tick),
                FormatSeconds(nextMagic.tick),
                !isMax && !Mathf.Approximately(curMagic.tick, nextMagic.tick),
                nextMagic.tick < curMagic.tick ? ColorUp : ColorDown);
        }

        return statSb.ToString();
    }

    private static float ResolveEffectiveDefRatio(Magic magic, BibleAbilityResolution resolution)
    {
        if (magic == null) return 0f;
        float defRatio = magic.defRatio;
        if (magic.magicType == EMagicType.enhance &&
            defRatio > 0f &&
            resolution != null &&
            resolution.TryGetValue(BibleAbilityEffectKey.RiskDefLossCap, out float defLossCap))
        {
            defRatio = Mathf.Min(defRatio, defLossCap);
        }
        return defRatio;
    }

    private static float ResolveEffectiveDuration(Magic magic, BibleAbilityResolution resolution)
    {
        if (magic == null) return 0f;
        float duration = magic.duration;
        if (resolution != null &&
            resolution.TryGetValue(BibleAbilityEffectKey.RiskDurationBonus, out float bonusSeconds))
        {
            duration += bonusSeconds;
        }
        return duration;
    }

    private void AppendStatComparison(string label, string curText, string nextText, bool changed, string nextColor)
    {
        if (statSb.Length > 0)
        {
            statSb.Append('\n');
        }

        statSb.Append(label).Append(": ").Append(curText);
        if (changed)
        {
            statSb.Append(" → <color=").Append(nextColor).Append('>').Append(nextText).Append("</color>");
        }
    }

    private static string FormatPercent(float ratio)
    {
        return (ratio * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%";
    }

    private static string FormatSignedPercent(float ratio, bool isPenalty)
    {
        string sign = isPenalty ? "-" : "+";
        return sign + FormatPercent(Mathf.Abs(ratio));
    }

    private static string FormatSeconds(float seconds)
    {
        return seconds.ToString("0.#", CultureInfo.InvariantCulture) + "s";
    }

    private void ApplyAbilitySlot(Image slotImage, TMP_Text slotText, BibleAbilityMilestone milestone)
    {
        if (slotImage != null) slotImage.enabled = milestone != null;
        if (milestone == null)
        {
            if (slotImage != null && abilityLockedSprite != null)
            {
                slotImage.sprite = abilityLockedSprite;
            }

            if (slotText != null)
            {
                slotText.text = string.Empty;
                slotText.color = AbilityLockedTextColor;
            }
            return;
        }

        bool unlocked = !milestone.IsLocked;
        if (slotImage != null)
        {
            Sprite targetSprite = unlocked ? abilityUnlockedSprite : abilityLockedSprite;
            if (targetSprite != null)
            {
                slotImage.sprite = targetSprite;
            }
        }

        if (slotText != null)
        {
            slotText.text = BibleAbilityFormatter.FormatMilestoneLine(milestone);
            slotText.color = unlocked ? Color.white : AbilityLockedTextColor;
        }
    }

    private void ShowEnhanceConfirmPopup()
    {
        if (selectedBible == null || selectedBible.itemId == 0) return;

        int currentBibleLevel = DataBase.Instance.GetBibleLevel(selectedBible.itemId);
        int playerLevel = DataBase.Instance.playerStats.level;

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
        var template = Parser.Instance.FindStringByEnum("TXT_LAB_LEVEL_QUESTION");
        string confirmMessage = string.Format(template, enhanceCost.ToString("N0"));

        // Lv.4 -> Lv.5 또는 Lv.9 -> Lv.10 강화 시 추가 능력 해금 예고 한 줄 추가
        if (currentBibleLevel == 4 || currentBibleLevel == 9)
        {
            int nextUnlockLevel = currentBibleLevel + 1;
            if (Parser.Instance != null &&
                Parser.Instance.TryGetBibleAbility(selectedBible.itemId, nextUnlockLevel, out BibleAbilityDefinition nextAbility))
            {
                string previewLine = BibleAbilityFormatter.FormatUnlockPreviewLine(nextAbility);
                if (!string.IsNullOrEmpty(previewLine))
                {
                    confirmMessage = $"{confirmMessage}\n{previewLine}";
                }
            }
        }

        canvas.interactable = false;
        isPopupActive = true;

        PopupUI.Instance.SetCanvas(canvas)
            .PopupType(PopupType.select)
            .SetMessage(confirmMessage)
            .OnYes(ConfirmEnhancement)
            .OnNo(ResetEnhanceUI)
            .Show();
    }

    private void ResetBibleButtonColors()
    {
        for (int i = 0; i < bibleButtons.Count; i++)
        {
            if (bibleButtons[i] == null) continue;
            Image background = bibleButtons[i].GetComponent<Image>();
            if (background != null)
            {
                background.color = Color.white;
            }
        }
    }

    private void UpdateBibleButtonSelection()
    {
        for (int i = 0; i < bibleButtons.Count; i++)
        {
            if (bibleButtons[i] == null) continue;
            Image background = bibleButtons[i].GetComponent<Image>();
            if (background != null)
            {
                background.color = (i == selectedBibleIndex) ? Color.yellow : Color.white;
            }
        }
    }

    private void ConfirmEnhancement()
    {
        isPopupActive = true;
        int enhanceCost = CalculateEnhanceCost(selectedBible);

        if (DataBase.Instance.currentSoul >= enhanceCost)
        {
            DataBase.Instance.CalculateSoul(-enhanceCost);
            DataBase.Instance.UpgradeBibleLevel(selectedBible.itemId);

            // 현재 페이지 및 포커스 인덱스를 유지한 채 즉시 재갱신
            UpdateSoulDisplay();
            RefreshCurrentPageButtons();
            UpdateBibleEnhanceInfo(selectedBible);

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
        isPopupActive = false;
        canvas.interactable = true;
        PopupUI.Instance.ResetPopup();
        ResetBibleButtonColors();
        FocusBibleButton(focusedLocalIndex);
        if (selectedBible != null && selectedBible.itemId != 0)
        {
            UpdateBibleEnhanceInfo(selectedBible);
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

    private void RefreshCurrentPageButtons()
    {
        int startIndex = currentPage * ItemsPerPage;
        for (int i = 0; i < bibleButtons.Count; i++)
        {
            int itemIndex = startIndex + i;
            if (itemIndex >= allBibleItems.Count) break;
            SetupBibleButton(bibleButtons[i], allBibleItems[itemIndex]);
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
        selectedBible = null;
        selectedBibleIndex = -1;
    }

    private int CalculateEnhanceCost(Item bible)
    {
        int currentLevel = DataBase.Instance.GetBibleLevel(bible.itemId);
        return currentLevel * DataBase.Instance.enhanceCostBible;
    }

    private void LeaveToGame()
    {
        shopNpcController.SetTalking(false);
        LoadingSceneController.Instance.LoadGameplayScene("Chapel", OnLeaveComplete);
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

        int target = (index >= 0) ? index : focusedLocalIndex;
        if (target < 0 || target >= bibleButtons.Count) target = 0;

        var btn = bibleButtons[target].GetComponent<Button>();
        if (btn != null) btn.Select();
    }
}
