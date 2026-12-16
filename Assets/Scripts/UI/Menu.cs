using System;
using TMPro;
using UI.Popups;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
public class Menu : MonoBehaviour
{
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
    [SerializeField] private TMP_Text topBarText;
    [SerializeField] private TMP_Text bibleHelpText;
    [SerializeField] private TMP_Text swordNameText;
    [SerializeField] private TMP_Text twohandsNameText;
    [SerializeField] private TMP_Text daggerNameText;
    [SerializeField] private TMP_Text bowNameText;
    [SerializeField] private TMP_Text spearNameText;
    [SerializeField] private TMP_Text uiKeyText;
    [SerializeField] private TMP_Text uiKeyIconText;

    [SerializeField] private GameObject[] menuButtons;
    [SerializeField] private GameObject[] subMenuWindows;
    [SerializeField] private GameObject uiObject;
    [SerializeField] private GameObject textBox;
    [SerializeField] private GameObject statsBox;
    public bool inSubMenu = false;
    public bool inMenu = false;
    public bool inSystemMenu = false;
    private int selectedButton;

    public event Action OnMenuOpened;
    public event Action<int> OnSubMenuEntered;
    public event Action OnSubMenuExited;
    public event Action OnMenuClosed;

    public RectTransform GetMenuButtonRect(int index)
    {
        if (menuButtons == null || index < 0 || index >= menuButtons.Length || menuButtons[index] == null)
        {
            return null;
        }
        return menuButtons[index].GetComponent<RectTransform>();
    }

    public GameObject GetMenuButton(int index)
    {
        if (menuButtons == null || index < 0 || index >= menuButtons.Length)
        {
            return null;
        }
        return menuButtons[index];
    }

    public GameObject GetSubMenuWindow(int index)
    {
        if (subMenuWindows == null || index < 0 || index >= subMenuWindows.Length)
        {
            return null;
        }
        return subMenuWindows[index];
    }

    private string enochName;
    private string level;
    private string hp;
    private string sp;
    private string atk;
    private string def;
    private string topEquip;
    private string topInventory;
    private string topBible;
    private string topSystem;
    private string bibleHelp;
    private string nameEquip;
    private string nameInventory;
    private string nameBible;
    private string nameSystem;
    private string descEquip;
    private string descInventory;
    private string descBible;
    private string descSystem;
    [HideInInspector] public string returnTitlePopup;

    private InputGlyphLabel uiKeyGlyphLabel;
    private InputGlyphLabel uiKeyIconGlyphLabel;
    private bool keyGuideInitialized;

    private void Awake()
    {
        EnsureKeyGuideLabels();
    }

    void Start()
    {
        EnsureKeyGuideLabels();
        StringParsing();
    }
    public void StringParsing()
    {
        enochName = Parser.Instance.FindStringByEnum("NAME_ENOCH");
        level = Parser.Instance.FindStringByEnum("LABEL_LEVEL");
        hp = Parser.Instance.FindStringByEnum("LABEL_HP");
        sp = Parser.Instance.FindStringByEnum("LABEL_SP");
        atk = Parser.Instance.FindStringByEnum("LABEL_ATK");
        def = Parser.Instance.FindStringByEnum("LABEL_DEF");
        topEquip = Parser.Instance.FindStringByEnum("TXT_MENU_NAME_EQUIP");
        topInventory = Parser.Instance.FindStringByEnum("TXT_MENU_NAME_INVENTOTRY");
        topBible = Parser.Instance.FindStringByEnum("TXT_MENU_NAME_BIBLE");
        topSystem = Parser.Instance.FindStringByEnum("TXT_MENU_NAME_SYSTEM");
        bibleHelp = Parser.Instance.FindStringByEnum("TXT_MENU_BIBLE_HELP");
        nameEquip = Parser.Instance.FindStringByEnum("TXT_MENU_NAME_EQUIP");
        nameInventory = Parser.Instance.FindStringByEnum("TXT_MENU_NAME_INVENTOTRY");
        nameBible = Parser.Instance.FindStringByEnum("TXT_MENU_NAME_BIBLE");
        nameSystem = Parser.Instance.FindStringByEnum("TXT_MENU_NAME_SYSTEM");
        descEquip = Parser.Instance.FindStringByEnum("TXT_MENU_DESC_EQUIP");
        descInventory = Parser.Instance.FindStringByEnum("TXT_MENU_DESC_INVENTOTRY");
        descBible = Parser.Instance.FindStringByEnum("TXT_MENU_DESC_BIBLE");
        descSystem = Parser.Instance.FindStringByEnum("TXT_MENU_DESC_SYSTEM");
        returnTitlePopup = Parser.Instance.FindStringByEnum("TXT_QUITGAME_QUESTION");
        swordNameText.text = Parser.Instance.FindStringByEnum("ITEM_NAME_13");
        twohandsNameText.text = Parser.Instance.FindStringByEnum("ITEM_NAME_15");
        daggerNameText.text = Parser.Instance.FindStringByEnum("ITEM_NAME_16");
        bowNameText.text = Parser.Instance.FindStringByEnum("ITEM_NAME_17");
        spearNameText.text = Parser.Instance.FindStringByEnum("ITEM_NAME_14");
        RefreshKeyGuideLabels();
        UpdateAllTextBox();
    }

    private void EnsureKeyGuideLabels()
    {
        if (keyGuideInitialized || uiKeyText == null)
        {
            return;
        }

        if (uiKeyIconText == null && uiKeyText.transform.parent != null)
        {
            Transform iconTransform = uiKeyText.transform.parent.Find("MenuKeyIcon");
            if (iconTransform != null)
            {
                iconTransform.TryGetComponent(out uiKeyIconText);
            }
        }

        if (uiKeyIconText != null)
        {
            uiKeyIconGlyphLabel = InputGlyphLabel.AttachOrGet(uiKeyIconText);
            uiKeyIconGlyphLabel.SetEntries(new[]
            {
                InputGlyphLabel.GlyphEntry.ForAction("UI/Confirm"),
                InputGlyphLabel.GlyphEntry.ForAction("UI/Cancle")
            }, "\n", refreshNow: false);

            uiKeyGlyphLabel = InputGlyphLabel.AttachOrGet(uiKeyText);
            uiKeyGlyphLabel.SetEntries(new[]
            {
                InputGlyphLabel.GlyphEntry.ForTextOnly("KEY_CONFIRM", "Confirm"),
                InputGlyphLabel.GlyphEntry.ForTextOnly("KEY_CANCEL", "Cancel")
            }, "\n", refreshNow: false);
        }
        else
        {
            uiKeyGlyphLabel = InputGlyphLabel.AttachOrGet(uiKeyText);
            uiKeyGlyphLabel.SetEntries(new[]
            {
                InputGlyphLabel.GlyphEntry.ForAction("UI/Confirm", "KEY_CONFIRM", "Confirm"),
                InputGlyphLabel.GlyphEntry.ForAction("UI/Cancle", "KEY_CANCEL", "Cancel")
            }, "\n", refreshNow: false);
        }

        keyGuideInitialized = true;
    }

    public void RefreshKeyGuideLabels()
    {
        EnsureKeyGuideLabels();
        uiKeyIconGlyphLabel?.Refresh();
        uiKeyGlyphLabel?.Refresh();
    }
    private void UpdateAllTextBox()
    {
        UpdateTextBox(0);
        UpdateTextBox(1);
        UpdateTextBox(2);
        UpdateTextBox(3);
    }
    private void UpdateTextBox(int index)
    {
        if (index < 0 || index >= menuButtons.Length)
        {
            Debug.LogWarning($"인덱스 {index}가 menuButtons 배열 범위를 벗어났습니다.");
            return;
        }

        GameObject buttonObj = menuButtons[index];
        if (buttonObj == null)
        {
            Debug.LogWarning($"menuButtons[{index}]가 null입니다.");
            return;
        }

        if (buttonObj.TryGetComponent(out MenuButtonSlot slot))
        {
            switch (index)
            {
                case 0:
                    slot.nameText = nameEquip;
                    slot.descText = descEquip;
                    break;
                case 1:
                    slot.nameText = nameInventory;
                    slot.descText = descInventory;
                    break;
                case 2:
                    slot.nameText = nameBible;
                    slot.descText = descBible;
                    break;
                case 3:
                    slot.nameText = nameSystem;
                    slot.descText = descSystem;
                    break;
            }
        }
    }
    public void DisplayInfo() // 메인 화면의 정보 표시용
    {
        DataBase.Instance.ForwardFromStats();
        float currentSoul = DataBase.Instance.currentSoul;
        float maxSoul = DataBase.Instance.maxSoul;
        string currentSoulText = currentSoul.ToString();
        string maxSoulText = maxSoul.ToString();
        float soul = Mathf.Clamp01(currentSoul / maxSoul);
        characterName.text = enochName;
        levelText.text = level;
        hpText.text = hp;
        spText.text = sp;
        atkText.text = atk;
        defText.text = def;
        levelValueText.text = DataBase.Instance.playerStats.level.ToString();
        soulValueText.text = currentSoulText + "/" + maxSoulText;
        soulFillImage.fillAmount = soul;
        string chp = DataBase.Instance.playerStats.currentHp.ToString();
        string mhp = DataBase.Instance.playerStats.maxHp.ToString();
        hpValueText.text = chp + "/" + mhp;
        string csp = DataBase.Instance.playerStats.currentSp.ToString();
        string msp = DataBase.Instance.playerStats.maxSp.ToString();
        spValueText.text = csp + "/" + msp;
        atkValueText.text = DataBase.Instance.playerStats.atk.ToString();
        defValueText.text = DataBase.Instance.playerStats.def.ToString();
    }

    public void EnterSubMenu(int _menuIndex)
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && !gate.CanEnterSubMenu(_menuIndex))
        {
            return;
        }

        SoundManager.Instance.PlaySound2D("cancel", 0f, false, SoundType.SFX);
        statsBox.SetActive(false);
        inSubMenu = true;
        inMenu = false;
        // 진입한 서브 메뉴의 버튼을 기억하고 있어야함.
        selectedButton = _menuIndex;
        if(selectedButton == 0)
        {
            topBarText.text = topEquip;
        }
        else if(selectedButton == 1)
        {
            topBarText.text = topInventory;
        }
        else if (selectedButton == 2)
        {
            topBarText.text = topBible;
            bibleHelpText.text = bibleHelp;
        }
        else
        {
            topBarText.text = topSystem;
        }

        for (int i = 0; i < subMenuWindows.Length; i++)
        {
            if (selectedButton == i)
            {
                subMenuWindows[i].SetActive(true);
            }
            else
            {
                subMenuWindows[i].SetActive(false);
            }
        }
        OnSubMenuEntered?.Invoke(_menuIndex);
    }
    public void OutSubMenu()
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && !gate.CanOutSubMenu())
        {
            return;
        }

        if(PopupUI.Instance.messagePopup.activeInHierarchy || PopupUI.Instance.selectPopup.activeInHierarchy)
        {
            return;
        }
        if (selectedButton == 3)
        {
            if (inSystemMenu)
            {
                return;
            }
        }
        SoundManager.Instance.PlaySound2D("confirm", 0f, false, SoundType.SFX);
        Inventory.Instance.TextBoxReset();
        inSubMenu = false;
        inMenu = true;
        // 플레이어 정보 갱신 (장비 효과 재계산)
        DisplayInfo();
        topBarText.text = "MENU";
        // 일단 선택되어 있던 것은 비워줘야함. (왜 그런지는 잘 모르겠음. 안비우면 작동안함)
        EventSystem.current.SetSelectedGameObject(null);
        // 들어갈때 변수에 저장했던 서브 버튼이 선택되도록 한다. 
        EventSystem.current.SetSelectedGameObject(menuButtons[selectedButton]);
        for (int i = 0; i < subMenuWindows.Length; i++)
        {
            subMenuWindows[i].SetActive(false);
        }
        statsBox.SetActive(true);
        OnSubMenuExited?.Invoke();
    }

    public void OpenMenu()
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && !gate.IsAllowed(TutorialAllowedInput.OpenMenu))
        {
            return;
        }

        SoundManager.Instance.PlaySound2D("menu", 0f, false, SoundType.SFX);
        uiObject.SetActive(true);
        RefreshKeyGuideLabels();
        statsBox.SetActive(true);
        Inventory.Instance.TextBoxReset();
        inMenu = true;
        InputManager.Instance.SwitchActionMap("UI");
        DataBase.Instance.PauseGame(true);
        // 플레이어 정보 갱신 (장비 효과 재계산)
        DisplayInfo();
        // 메뉴 열때 선택된 버튼을 비운다.
        EventSystem.current.SetSelectedGameObject(null);
        // 항상 첫번째인 Equip버튼이 선택되도록 설정 (기본값)
        EventSystem.current.SetSelectedGameObject(menuButtons[0]);
        OnMenuOpened?.Invoke();
    }
    public void CloseMenu()
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && !gate.CanCloseMenu())
        {
            return;
        }

        SoundManager.Instance.PlaySound2D("menu", 0f, false, SoundType.SFX);
        uiObject.SetActive(false);
        inMenu = false;
        EventSystem.current.SetSelectedGameObject(null);
        InputManager.Instance.SwitchActionMap("Player");
        DataBase.Instance.PauseGame(false);
        OnMenuClosed?.Invoke();
    }
}
