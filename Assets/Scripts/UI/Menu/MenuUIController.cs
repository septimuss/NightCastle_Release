using System;
using System.Collections.Generic;
using TMPro;
using UI.Popups;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuUIController : MonoBehaviour, IMenuController, IBibleTutorialMenuBridge
{
    private const string MenuPrefabResourcePath = "Prefabs/UI/Menu";

    private static readonly string[] TabNameKeys =
    {
        "TXT_MENU_NAME_EQUIP",
        "TXT_MENU_NAME_INVENTOTRY",
        "TXT_MENU_NAME_BIBLE",
        "TXT_MENU_NAME_SYSTEM"
    };

    private static readonly string[] TabDescKeys =
    {
        "TXT_MENU_DESC_EQUIP",
        "TXT_MENU_DESC_INVENTOTRY",
        "TXT_MENU_DESC_BIBLE",
        "TXT_MENU_DESC_SYSTEM"
    };

    private static MenuUIController instance;
    private static bool isApplicationQuit;

    public static bool HasInstance => instance != null;

    public static MenuUIController Instance
    {
        get
        {
            if (isApplicationQuit)
            {
                return null;
            }

            if (instance == null)
            {
                MenuUIController existing = FindFirstObjectByType<MenuUIController>();
                if (existing != null)
                {
                    instance = existing;
                }
                else
                {
                    instance = Create();
                }
            }

            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        instance = null;
        isApplicationQuit = false;
    }

    private static MenuUIController Create()
    {
        MenuUIController prefab = Resources.Load<MenuUIController>(MenuPrefabResourcePath);
        if (prefab == null)
        {
            Debug.LogError($"[MenuUIController] Failed to load prefab at Resources/{MenuPrefabResourcePath}.");
            return null;
        }

        return Instantiate(prefab);
    }

    [Header("Shell")]
    [SerializeField] private GameObject uiObject;
    [SerializeField] private TMP_Text topBarText;
    [SerializeField] private GameObject statsBox;
    [SerializeField] private Button[] tabButtons = new Button[4];

    [Header("Panels")]
    [SerializeField] private MenuUnifiedContentPanel unifiedContentPanel;
    [SerializeField] private GameObject systemPanel;
    [SerializeField] private SystemMenu systemMenu;
    [SerializeField] private MenuDetailPanel detailPanel;

    [Header("Player Stats Display")]
    [SerializeField] private TMP_Text characterName;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text levelValueText;
    [SerializeField] private TMP_Text soulValueText;
    [SerializeField] private Image soulFillImage;
    [SerializeField] private TMP_Text atkText;
    [SerializeField] private TMP_Text atkValueText;
    [SerializeField] private TMP_Text defText;
    [SerializeField] private TMP_Text defValueText;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private TMP_Text hpValueText;
    [SerializeField] private TMP_Text spText;
    [SerializeField] private TMP_Text spValueText;
    [SerializeField] private Image hpFillImage;
    [SerializeField] private Image spFillImage;
    [SerializeField] private TMP_Text holyPowerText;
    [SerializeField] private TMP_Text holyPowerValueText;

    private bool inMenu;
    private bool inSubMenu;
    private bool inSystemMenu;
    private int selectedTabIndex;

    public bool IsMenuOpen => inMenu;
    public bool IsInSubMenu => inSubMenu;
    public bool IsInSystemSubMenu
    {
        get => inSystemMenu;
        set => inSystemMenu = value;
    }
    public bool IsAnyMenuActive => inMenu || inSubMenu;

    public int SelectedBibleItemIdForEquip =>
        unifiedContentPanel != null ? unifiedContentPanel.SelectedBibleItemIdForEquip : 0;

    public event Action OnMenuOpened;
    public event Action<int> OnSubMenuEntered;
    public event Action OnSubMenuExited;
    public event Action OnMenuClosed;
    public event Action<int> OnBibleSlotSelectedForEquip;
    public event Action<int, int> OnBibleEquipped;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        MenuService.Register(this, this);

        BindTabButtons();
        detailPanel?.EnsureKeyGuides();
    }

    private void Start()
    {
        RefreshLocalization();
    }

    private void OnEnable()
    {
        if (unifiedContentPanel != null)
        {
            unifiedContentPanel.OnBibleSlotSelectedForEquip -= ForwardBibleSlotSelectedForEquip;
            unifiedContentPanel.OnBibleSlotSelectedForEquip += ForwardBibleSlotSelectedForEquip;
            unifiedContentPanel.OnBibleEquipped -= ForwardBibleEquipped;
            unifiedContentPanel.OnBibleEquipped += ForwardBibleEquipped;
        }
    }

    private void OnDisable()
    {
        if (unifiedContentPanel != null)
        {
            unifiedContentPanel.OnBibleSlotSelectedForEquip -= ForwardBibleSlotSelectedForEquip;
            unifiedContentPanel.OnBibleEquipped -= ForwardBibleEquipped;
        }
    }

    private void OnApplicationQuit()
    {
        isApplicationQuit = true;
    }

    private void OnDestroy()
    {
        if (unifiedContentPanel != null)
        {
            unifiedContentPanel.OnBibleSlotSelectedForEquip -= ForwardBibleSlotSelectedForEquip;
            unifiedContentPanel.OnBibleEquipped -= ForwardBibleEquipped;
        }

        MenuService.Unregister(this);
        if (instance == this)
        {
            instance = null;
        }
    }

    private void BindTabButtons()
    {
        if (tabButtons == null)
        {
            return;
        }

        for (int i = 0; i < tabButtons.Length; i++)
        {
            int capturedIndex = i;
            Button btn = tabButtons[i];
            if (btn == null)
            {
                continue;
            }

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => EnterSubMenu(capturedIndex));

            MenuTabButtonView tabView = btn.GetComponent<MenuTabButtonView>();
            if (tabView == null)
            {
                tabView = btn.gameObject.AddComponent<MenuTabButtonView>();
            }
            tabView.Configure(capturedIndex, HandleTabButtonSelected);
        }
    }

    private void HandleTabButtonSelected(int tabIndex)
    {
        if (!inMenu || inSubMenu)
        {
            return;
        }

        if (tabIndex < 0 || tabIndex >= TabNameKeys.Length)
        {
            return;
        }

        detailPanel?.ShowTabPreview(TabNameKeys[tabIndex], TabDescKeys[tabIndex]);
    }

    public void OpenMenu()
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && !gate.IsAllowed(TutorialAllowedInput.OpenMenu))
        {
            return;
        }

        SoundManager.Instance?.PlaySound2D("menu", 0f, false, SoundType.SFX);

        if (uiObject != null) uiObject.SetActive(true);
        if (unifiedContentPanel != null) unifiedContentPanel.Close();
        if (systemPanel != null) systemPanel.SetActive(false);
        if (statsBox != null) statsBox.SetActive(true);

        inMenu = true;
        inSubMenu = false;
        inSystemMenu = false;
        selectedTabIndex = 0;

        SetTopBarMainTitle();
        detailPanel?.RefreshKeyGuides();
        detailPanel?.Clear();

        InputManager.Instance?.SwitchActionMap("UI");
        DataBase.Instance?.PauseGame(true);
        DisplayPlayerStats();

        SelectTabButton(0);
        OnMenuOpened?.Invoke();
    }

    public void EnterSubMenu(int tabIndex)
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && !gate.CanEnterSubMenu(tabIndex))
        {
            return;
        }

        if (tabIndex < 0 || tabIndex >= TabNameKeys.Length)
        {
            return;
        }

        SoundManager.Instance?.PlaySound2D("cancel", 0f, false, SoundType.SFX);

        if (statsBox != null) statsBox.SetActive(false);
        inSubMenu = true;
        inMenu = false;
        selectedTabIndex = tabIndex;

        if (topBarText != null)
        {
            topBarText.text = MenuDetailPanel.GetLocalized(TabNameKeys[tabIndex], TabNameKeys[tabIndex]);
        }

        if (tabIndex == 3)
        {
            if (unifiedContentPanel != null) unifiedContentPanel.Close();
            if (systemPanel != null) systemPanel.SetActive(true);
            detailPanel?.Clear();
            systemMenu?.OnSystemOpen();
        }
        else
        {
            if (systemPanel != null) systemPanel.SetActive(false);
            if (unifiedContentPanel != null)
            {
                unifiedContentPanel.gameObject.SetActive(true);
                unifiedContentPanel.OpenTab(tabIndex);
            }
        }

        OnSubMenuEntered?.Invoke(tabIndex);
    }

    public void ExitSubMenu()
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && !gate.CanOutSubMenu())
        {
            return;
        }

        if (LanguageSelectPopup.IsAnyPopupOpen)
        {
            return;
        }

        if (PopupUI.HasInstance && PopupUI.Instance.IsAnyPopupActive)
        {
            return;
        }

        if (selectedTabIndex == 3 && inSystemMenu)
        {
            return;
        }

        if (selectedTabIndex == MenuUnifiedContentPanel.TabWeapon &&
            unifiedContentPanel != null &&
            unifiedContentPanel.TryCancelWeaponEquipSelection())
        {
            SoundManager.Instance?.PlaySound2D("cancel", 0f, false, SoundType.SFX);
            return;
        }

        if (selectedTabIndex == MenuUnifiedContentPanel.TabBible &&
            unifiedContentPanel != null &&
            unifiedContentPanel.TryCancelBibleEquipSelection())
        {
            SoundManager.Instance?.PlaySound2D("cancel", 0f, false, SoundType.SFX);
            return;
        }

        SoundManager.Instance?.PlaySound2D("confirm", 0f, false, SoundType.SFX);

        if (unifiedContentPanel != null) unifiedContentPanel.Close();
        if (systemPanel != null) systemPanel.SetActive(false);

        inSubMenu = false;
        inMenu = true;

        DisplayPlayerStats();
        SetTopBarMainTitle();
        detailPanel?.Clear();

        if (statsBox != null) statsBox.SetActive(true);
        SelectTabButton(selectedTabIndex);

        OnSubMenuExited?.Invoke();
    }

    public void CloseMenu()
    {
        if (LanguageSelectPopup.IsAnyPopupOpen)
        {
            return;
        }

        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && !gate.CanCloseMenu())
        {
            return;
        }

        SoundManager.Instance?.PlaySound2D("menu", 0f, false, SoundType.SFX);

        if (unifiedContentPanel != null) unifiedContentPanel.Close();
        if (systemPanel != null) systemPanel.SetActive(false);
        if (uiObject != null) uiObject.SetActive(false);

        inMenu = false;
        inSubMenu = false;
        inSystemMenu = false;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        InputManager.Instance?.SwitchActionMap("Player");
        DataBase.Instance?.PauseGame(false);
        OnMenuClosed?.Invoke();
    }

    public void RefreshLocalization()
    {
        if (inSubMenu && selectedTabIndex >= 0 && selectedTabIndex < TabNameKeys.Length)
        {
            if (topBarText != null)
            {
                topBarText.text = MenuDetailPanel.GetLocalized(TabNameKeys[selectedTabIndex], TabNameKeys[selectedTabIndex]);
            }
        }
        else
        {
            SetTopBarMainTitle();
        }

        RefreshStatsLabels();
        detailPanel?.RefreshLocalization();
        unifiedContentPanel?.RefreshLocalization();
    }

    public void ClearDetailPanel()
    {
        detailPanel?.Clear();
    }

    public RectTransform GetMenuTabButtonRect(int tabIndex)
    {
        GameObject btn = GetMenuTabButton(tabIndex);
        return btn != null ? btn.GetComponent<RectTransform>() : null;
    }

    public GameObject GetMenuTabButton(int tabIndex)
    {
        if (tabButtons == null || tabIndex < 0 || tabIndex >= tabButtons.Length || tabButtons[tabIndex] == null)
        {
            return null;
        }

        return tabButtons[tabIndex].gameObject;
    }

    public RectTransform GetBibleSlotRect(int bibleItemId)
    {
        return unifiedContentPanel != null ? unifiedContentPanel.GetBibleSlotRect(bibleItemId) : null;
    }

    public GameObject GetBibleSlotObject(int bibleItemId)
    {
        return unifiedContentPanel != null ? unifiedContentPanel.GetBibleSlotObject(bibleItemId) : null;
    }

    public void CollectBibleEquipSlotRects(List<RectTransform> buffer)
    {
        if (unifiedContentPanel != null)
        {
            unifiedContentPanel.CollectBibleEquipSlotRects(buffer);
        }
        else
        {
            buffer?.Clear();
        }
    }

    public GameObject GetDefaultBibleEquipSlotObject()
    {
        return unifiedContentPanel != null ? unifiedContentPanel.GetDefaultBibleEquipSlotObject() : null;
    }

    public void RefreshBibleEquipSlots()
    {
        unifiedContentPanel?.RefreshBibleEquipSlots();
    }

    private void SetTopBarMainTitle()
    {
        if (topBarText != null)
        {
            topBarText.text = MenuDetailPanel.GetLocalized("LABEL_MENU_TITLE", "MENU");
        }
    }

    private void RefreshStatsLabels()
    {
        if (characterName != null) characterName.text = MenuDetailPanel.GetLocalized("NAME_ENOCH_FULL", "Enoch Lestard");
        if (levelText != null) levelText.text = MenuDetailPanel.GetLocalized("LABEL_LEVEL", "Level");
        if (hpText != null) hpText.text = MenuDetailPanel.GetLocalized("LABEL_MENU_HP", "HP");
        if (spText != null) spText.text = MenuDetailPanel.GetLocalized("LABEL_MENU_SP", "SP");
        if (atkText != null) atkText.text = MenuDetailPanel.GetLocalized("LABEL_MENU_ATK", "ATK");
        if (holyPowerText != null) holyPowerText.text = MenuDetailPanel.GetLocalized("LABEL_HOLY_POWER", "Holy Power");
        if (defText != null) defText.text = MenuDetailPanel.GetLocalized("LABEL_DEF", "DEF");
    }

    private void DisplayPlayerStats()
    {
        RefreshStatsLabels();

        DataBase db = DataBase.Instance;
        if (db == null)
        {
            return;
        }

        if (db.statsManager != null)
        {
            db.ForwardFromStats();
        }

        float soulRatio = GetResourceRatio(db.currentSoul, db.maxSoul);

        if (levelValueText != null) levelValueText.text = db.playerStats.level.ToString();
        if (soulValueText != null) soulValueText.text = $"{db.currentSoul}/{db.maxSoul}";
        if (soulFillImage != null) soulFillImage.fillAmount = soulRatio;
        if (hpValueText != null) hpValueText.text = $"{db.playerStats.currentHp}/{db.playerStats.maxHp}";
        if (spValueText != null) spValueText.text = $"{db.playerStats.currentSp}/{db.playerStats.maxSp}";
        if (hpFillImage != null) hpFillImage.fillAmount = GetResourceRatio(db.playerStats.currentHp, db.playerStats.maxHp);
        if (spFillImage != null) spFillImage.fillAmount = GetResourceRatio(db.playerStats.currentSp, db.playerStats.maxSp);
        if (holyPowerValueText != null) holyPowerValueText.text = db.playerStats.mp.ToString();
        if (atkValueText != null) atkValueText.text = db.playerStats.atk.ToString();
        if (defValueText != null) defValueText.text = db.playerStats.def.ToString();
    }

    private static float GetResourceRatio(float current, float maximum)
    {
        return maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
    }

    private void SelectTabButton(int tabIndex)
    {
        if (tabButtons == null || tabButtons.Length == 0)
        {
            return;
        }

        int clampedIndex = Mathf.Clamp(tabIndex, 0, tabButtons.Length - 1);
        Button target = tabButtons[clampedIndex];
        if (target == null)
        {
            return;
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        HandleTabButtonSelected(clampedIndex);
    }

    private void ForwardBibleSlotSelectedForEquip(int bibleItemId)
    {
        OnBibleSlotSelectedForEquip?.Invoke(bibleItemId);
    }

    private void ForwardBibleEquipped(int slotIndex, int bibleItemId)
    {
        OnBibleEquipped?.Invoke(slotIndex, bibleItemId);
    }
}
