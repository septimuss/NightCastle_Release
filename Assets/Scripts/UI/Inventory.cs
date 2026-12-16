using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class Inventory :MonoBehaviour
{
    #region Singleton
    private static Inventory instance;

    public static Inventory Instance
    {
        get
        {
            if (instance == null)
            {
                Inventory inventory = FindFirstObjectByType<Inventory>();
                if (inventory != null)
                {
                    instance = inventory;
                }
                else
                {
                    instance = Create();
                }
            }
            return instance;
        }
    }

    #endregion

    private static Inventory Create()
    {
        return Instantiate(Resources.Load<Inventory>("Prefabs/UI/Menu"));
    }

    private void Awake()
    {
        if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
    }

    public ItemSlot[] itemSlots;
    public WeaponSlot[] weaponSlots;
    public BibleSlot[] bibleSlots;
    public BibleEquipSlot[] bibleEquipSlots;
    [Header("디폴트 슬롯")]
    public GameObject inventoryDefaultSlotObj;
    public GameObject weaponDefaultSlotObj;
    public GameObject bibleDefaultSlotObj;
    public GameObject bibleEquipDefaultSlotObj;
    [Header("아이템 설명창")]
    public TextMeshProUGUI itemName;
    public TextMeshProUGUI itemDesc;
    public TextMeshProUGUI bibleCost;
    public TextMeshProUGUI bibleLevel;
    public TextMeshProUGUI weaponLevel; // 무기 레벨 표시용 추가
    public TextMeshProUGUI weaponStats; // 무기 스탯 표시용 추가
    [HideInInspector] public BibleSlot selectedBibleSlot;
    [HideInInspector] public Item selectedItem;
    public SpriteState sprState = new SpriteState();
    [Header("메뉴")]
    public Menu menu;

    public void ShowWeaponSlotItem()
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && (menu == null || !menu.inSubMenu))
        {
            return;
        }

        for(int i =0; i< weaponSlots.Length; i++)
        {
            if (DataBase.Instance.inventoryItems.TryGetValue(weaponSlots[i].weaponSlotIndex, out Item weapon))
            {
                weaponSlots[i].gameObject.SetActive(true);
                weaponSlots[i].weaponImage.sprite = Parser.Instance.GetSprite(weapon.itemSprite, Parser.Instance.itemSprites);
            }
            else
            {
                weaponSlots[i].gameObject.SetActive(false);
            }
        }
        RebuildWeaponNavigation();
    }
    public void ShowBibleSlotItem()
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && (menu == null || !menu.inSubMenu))
        {
            return;
        }

        for (int i = 0; i < bibleSlots.Length; i++)
        {
           if (DataBase.Instance.inventoryItems.TryGetValue(bibleSlots[i].bibleSlotIndex, out Item bible))
            {
                bibleSlots[i].gameObject.SetActive(true);
                bibleSlots[i].bibleImage.sprite = Parser.Instance.GetSprite(bible.itemSprite, Parser.Instance.itemSprites);
                for (int j = 0; j < DataBase.Instance.equippedBible.Length; j++)
                {
                    // 이미 해당 bible을 장비하고 있는 상태라면 비활성 컬러로 변경
                    if (DataBase.Instance.equippedBible[j].itemId == bible.itemId)
                    {
                        bibleSlots[i].bibleImage.color = new Color32(125, 125, 125, 255);
                    }
                    bibleSlots[i].bibleImage.gameObject.SetActive(true);
                }
            }
            else
            {
                bibleSlots[i].gameObject.SetActive(false);
            }
        }
        RebuildBibleNavigation();
    }
    public void ShowBibleEquipSlotItem()
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && (menu == null || !menu.inSubMenu))
        {
            return;
        }

        for (int i = 0; i < DataBase.Instance.equippedBible.Length; i++)
        {
            // 초기화 할떄 new item을 equippedBible에 넣기때문에, itemName값이 실재로 있는지를 체크해야한다.
            if (DataBase.Instance.equippedBible[i].itemType == EItemType.bible)
            {
                Item bible = DataBase.Instance.equippedBible[i];
                bibleEquipSlots[i].equipedbibleImage.sprite = Parser.Instance.GetSprite(bible.itemSprite, Parser.Instance.itemSprites);
                bibleEquipSlots[i].equipedbibleImage.gameObject.SetActive(true);
            }
            else
            {
                bibleEquipSlots[i].equipedbibleImage.gameObject.SetActive(false);
            }
        }
    }

    public void ShowInventoryItem()
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && (menu == null || !menu.inSubMenu))
        {
            return;
        }

        for (int i = 0; i < itemSlots.Length; i++)
        {
            // 인벤토리 슬롯에 넘버링한다. 각 슬롯에 들어갈 stone이 고정되어 있으므로, 데이터랑 매칭 시킴.
            itemSlots[i].itemSlotIndex = i + 1;
            if (DataBase.Instance.inventoryItems.TryGetValue(itemSlots[i].itemSlotIndex, out Item curItem))
            {
                itemSlots[i].itemImage.gameObject.SetActive(true);
                itemSlots[i].itemImage.sprite = Parser.Instance.GetSprite(curItem.itemSprite, Parser.Instance.itemSprites);
            }
            else
            {
                itemSlots[i].itemImage.gameObject.SetActive(false);
            }
        }
    }

    public void SetSelectDefaultSlot()  // 창 열때 커서를 초기 위치로 세팅
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && (menu == null || !menu.inSubMenu))
        {
            return;
        }

        // 메뉴 열때 선택된 오브젝트를 비운다.
        EventSystem.current.SetSelectedGameObject(null);
        // 만약 활성화된게 인벤토리라면 첫번째 스톤 슬롯 활성화, 장비창이라면 아슈칼론 슬롯 활성화
        if (weaponDefaultSlotObj.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(weaponDefaultSlotObj);
        }
        else if (inventoryDefaultSlotObj.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(inventoryDefaultSlotObj);
        }
        else if (bibleDefaultSlotObj.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(bibleDefaultSlotObj);
        }
    }

    public void SetSelectItem(Item _selectedItem)  // 텍스트 박스에 아이템 설명 출력하는 함수
    {
        selectedItem = _selectedItem;
        if (_selectedItem != null)
        {
            InputGlyphText.AttachOrGet(itemName).SetLocalizationKey(_selectedItem.itemName.ToString());
            InputGlyphText.AttachOrGet(itemDesc).SetLocalizationKey(_selectedItem.itemDesc.ToString());

            if (_selectedItem.itemType == EItemType.bible)
            {
                Magic bible = Parser.Instance.magics.Find(x => x.magicType.ToString() == _selectedItem.itemSubType.ToString());
                int currentLevel = DataBase.Instance.GetBibleLevel(_selectedItem.itemId);
                bibleCost.text = "Cost: " + bible.cost.ToString();
                bibleLevel.text = "Level: " + currentLevel.ToString();

                // 무기 관련 텍스트 숨기기
                weaponLevel.text = "";
                weaponStats.text = "";
            }
            else if (_selectedItem.itemType == EItemType.weapon)
            {
                int currentLevel = DataBase.Instance.GetWeaponLevel(_selectedItem.itemId);
                weaponLevel.text = "Level: " + currentLevel.ToString();

                if (Parser.Instance.weaponDict.TryGetValue((_selectedItem.itemId, currentLevel), out Weapon weaponData))
                {
                    // 레벨 반영값을 명시적으로 표기
                    weaponStats.text = $"ATK: {weaponData.atkValue} / DEF: {weaponData.defValue}";
                }

                // 바이블 관련 텍스트 숨기기
                bibleCost.text = "";
                bibleLevel.text = "";
            }
            else
            {
                // 다른 아이템의 경우 무기/바이블 관련 텍스트 숨기기
                bibleCost.text = "";
                bibleLevel.text = "";
                weaponLevel.text = "";
                weaponStats.text = "";
            }
        }
        else
        {
            TextBoxReset();
        }
    }
    public void TextBoxReset()
    {
        ClearGlyphOrText(itemName);
        ClearGlyphOrText(itemDesc);
        bibleCost.text = "";
        bibleLevel.text = "";
        weaponLevel.text = "";
        weaponStats.text = "";
    }

    private static void ClearGlyphOrText(TMP_Text target)
    {
        if (target == null)
        {
            return;
        }

        if (target.TryGetComponent(out InputGlyphText glyphText))
        {
            glyphText.Clear();
        }
        else
        {
            target.text = "";
        }
    }
    public void SetSelectSlot(GameObject _gameObject)  // 인벤토리로 커서 보낼때 초기 위치로 세팅
    {
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(_gameObject);
    }
    public void RebuildWeaponNavigation(bool wrap = true)
    {
        // 1) 활성 바이블 슬롯만 추리기 (보이는 것만)
        List<Selectable> actives = new();
        foreach (var slot in weaponSlots)
        {
            if (slot != null && slot.gameObject.activeInHierarchy)
            {
                var sel = slot.GetComponent<Selectable>();
                if (sel != null && sel.interactable) actives.Add(sel);
            }
        }

        // 2) 먼저 모든 슬롯의 네비게이션 끊기(섞임 방지)
        foreach (var slot in weaponSlots)
        {
            var sel = slot?.GetComponent<Selectable>();
            if (sel == null) continue;
            var nav = new Navigation { mode = Navigation.Mode.None };
            sel.navigation = nav;
        }

        // 3) 활성 슬롯들만 상/하로 재배선 (수직 전용)
        for (int i = 0; i < actives.Count; i++)
        {
            var upIndex = (i - 1 + actives.Count) % actives.Count;
            var downIndex = (i + 1) % actives.Count;

            var nav = new Navigation { mode = Navigation.Mode.Explicit };

            // 수평 이동 차단
            nav.selectOnLeft = null;
            nav.selectOnRight = null;

            // 수직 전용 연결
            nav.selectOnUp = wrap ? actives[upIndex] : (i > 0 ? actives[i - 1] : null);
            nav.selectOnDown = wrap ? actives[downIndex] : (i < actives.Count - 1 ? actives[i + 1] : null);

            actives[i].navigation = nav;
        }

        // 4) 진입 시 포커스 보정
        if (actives.Count > 0)
            SetSelectSlot(actives[0].gameObject); // Inventory에 이미 있는 헬퍼
    }
    public void RebuildBibleNavigation(bool wrap = true)
    {
        // 1) 활성 바이블 슬롯만 추리기 (보이는 것만)
        List<Selectable> actives = new();
        foreach (var slot in bibleSlots)
        {
            if (slot != null && slot.gameObject.activeInHierarchy)
            {
                var sel = slot.GetComponent<Selectable>();
                if (sel != null && sel.interactable) actives.Add(sel);
            }
        }

        // 2) 먼저 모든 슬롯의 네비게이션 끊기(섞임 방지)
        foreach (var slot in bibleSlots)
        {
            var sel = slot?.GetComponent<Selectable>();
            if (sel == null) continue;
            var nav = new Navigation { mode = Navigation.Mode.None };
            sel.navigation = nav;
        }

        // 3) 활성 슬롯들만 좌/우로 재배선 (수평 전용)
        for (int i = 0; i < actives.Count; i++)
        {
            var leftIndex = (i - 1 + actives.Count) % actives.Count;
            var rightIndex = (i + 1) % actives.Count;

            var nav = new Navigation { mode = Navigation.Mode.Explicit };
            nav.selectOnLeft = wrap ? actives[leftIndex] : (i > 0 ? actives[i - 1] : null);
            nav.selectOnRight = wrap ? actives[rightIndex] : (i < actives.Count - 1 ? actives[i + 1] : null);
            nav.selectOnUp = null;   // 수직 이동 차단
            nav.selectOnDown = null;

            actives[i].navigation = nav;
        }

        // 4) 진입 시 포커스 보정
        if (actives.Count > 0)
            SetSelectSlot(actives[0].gameObject); // Inventory에 이미 있는 헬퍼
    }

}
