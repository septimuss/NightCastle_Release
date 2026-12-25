using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuUnifiedContentPanel : MonoBehaviour
{
    public const int TabWeapon = 0;
    public const int TabStone = 1;
    public const int TabBible = 2;

    private const float GridSideMargin = 24f;
    private const float GridTopMargin = 24f;
    private const int GridPadding = 24;

    private const float WeaponGridHeight = 330f;
    private const int WeaponColumns = 5;
    private static readonly Vector2 WeaponCellSize = new Vector2(144f, 144f);
    private static readonly Vector2 WeaponSpacing = new Vector2(36f, 24f);

    private const float BibleGridHeight = 350f;
    private const int BibleColumns = 5;
    private static readonly Vector2 BibleCellSize = new Vector2(144f, 144f);
    private static readonly Vector2 BibleSpacing = new Vector2(36f, 24f);

    private const float StoneGridHeight = 896f;
    private const int StoneColumns = 4;
    private static readonly Vector2 StoneCellSize = new Vector2(144f, 144f);
    private static readonly Vector2 StoneSpacing = new Vector2(54f, 54f);

    [Header("Shared Grid")]
    [SerializeField] private GridLayoutGroup gridLayout;
    [SerializeField] private RectTransform gridContainerRect;
    [SerializeField] private List<MenuItemSlotView> slotPool = new List<MenuItemSlotView>();

    [Header("Equip Badge Sprites")]
    [SerializeField] private Sprite weaponMainBadgeSprite;
    [SerializeField] private Sprite weaponSubBadgeSprite;
    [SerializeField] private Sprite bibleUpBadgeSprite;
    [SerializeField] private Sprite bibleRightBadgeSprite;
    [SerializeField] private Sprite bibleDownBadgeSprite;
    [SerializeField] private Sprite bibleLeftBadgeSprite;

    [Header("Tab Bottom Modules")]
    [SerializeField] private WeaponLoadoutStrip weaponLoadoutStrip;
    [SerializeField] private BibleEquipPanel bibleEquipPanel;

    [Header("Detail Panel")]
    [SerializeField] private MenuDetailPanel detailPanel;

    private readonly List<Item> cachedTabItems = new List<Item>(16);
    private readonly List<Selectable> activeSelectables = new List<Selectable>(16);
    private readonly Dictionary<int, MenuItemSlotView> bibleSlotsByItemId = new Dictionary<int, MenuItemSlotView>(12);

    private int currentTab = -1;
    private Item hoveredItem;

    private Item pendingWeaponForEquip;
    private MenuItemSlotView pendingWeaponSlotView;
    private bool isSelectingWeaponEquipSlot;

    private Item pendingBibleForEquip;
    private MenuItemSlotView pendingBibleSlotView;

    private bool weaponPanelInitialized;
    private bool biblePanelInitialized;

    public int SelectedBibleItemIdForEquip =>
        pendingBibleForEquip != null ? pendingBibleForEquip.itemId : 0;

    public bool IsSelectingWeaponEquipSlot => isSelectingWeaponEquipSlot;

    public event Action<int> OnBibleSlotSelectedForEquip;
    public event Action<int, int> OnBibleEquipped;

    private void Awake()
    {
        EnsureSlotPoolDiscovered();
        EnsureWeaponPanelInitialized();
        EnsureBiblePanelInitialized();
    }

    public void OpenTab(int tabIndex)
    {
        EnsureSlotPoolDiscovered();
        EnsureWeaponPanelInitialized();
        EnsureBiblePanelInitialized();

        currentTab = tabIndex;
        if (currentTab == TabBible) bibleEquipPanel?.Preview(null, false);
        hoveredItem = null;
        ClearPendingWeaponState();
        pendingBibleForEquip = null;
        pendingBibleSlotView = null;

        gameObject.SetActive(true);

        if (weaponLoadoutStrip != null)
        {
            weaponLoadoutStrip.gameObject.SetActive(tabIndex == TabWeapon);
            weaponLoadoutStrip.SetSlotSelectionMode(false);
        }

        if (bibleEquipPanel != null)
        {
            bibleEquipPanel.gameObject.SetActive(tabIndex == TabBible);
        }

        ApplyTabGridLayout(tabIndex);

        switch (tabIndex)
        {
            case TabWeapon:
                PopulateWeaponTab();
                break;

            case TabStone:
                PopulateStoneTab();
                break;

            case TabBible:
                PopulateBibleTab();
                break;

            default:
                HideAllSlots();
                detailPanel?.Clear();
                break;
        }

        SelectInitialSlot();
    }

    public void Close()
    {
        currentTab = -1;
        hoveredItem = null;
        ClearPendingWeaponState();
        pendingBibleForEquip = null;
        pendingBibleSlotView = null;
        bibleSlotsByItemId.Clear();

        if (weaponLoadoutStrip != null)
        {
            weaponLoadoutStrip.SetSlotSelectionMode(false);
            weaponLoadoutStrip.gameObject.SetActive(false);
        }

        if (bibleEquipPanel != null)
        {
            bibleEquipPanel.gameObject.SetActive(false);
        }

        gameObject.SetActive(false);
    }

    public bool TryCancelWeaponEquipSelection()
    {
        if (!isSelectingWeaponEquipSlot && pendingWeaponForEquip == null)
        {
            return false;
        }

        MenuItemSlotView returnSlot = pendingWeaponSlotView;
        ClearPendingWeaponState();
        weaponLoadoutStrip?.SetSlotSelectionMode(false);

        RefreshWeaponGridDisplay();

        if (returnSlot != null && returnSlot.gameObject.activeInHierarchy)
        {
            SetEventSystemSelection(returnSlot.gameObject);
            if (returnSlot.BoundItem != null)
            {
                hoveredItem = returnSlot.BoundItem;
                detailPanel?.ShowItem(returnSlot.BoundItem);
                weaponLoadoutStrip?.Refresh(returnSlot.BoundItem);
            }
        }
        else
        {
            SelectInitialSlot();
        }

        return true;
    }

    public bool TryCancelBibleEquipSelection()
    {
        if (pendingBibleForEquip == null)
        {
            return false;
        }

        MenuItemSlotView returnSlot = pendingBibleSlotView;
        pendingBibleForEquip = null;
        pendingBibleSlotView = null;

        RefreshBibleGridDisplay();

        if (returnSlot != null && returnSlot.gameObject.activeInHierarchy)
        {
            SetEventSystemSelection(returnSlot.gameObject);
            if (returnSlot.BoundItem != null)
            {
                hoveredItem = returnSlot.BoundItem;
                detailPanel?.ShowItem(returnSlot.BoundItem);
            }
        }
        else
        {
            SelectInitialSlot();
        }

        return true;
    }

    public void RefreshLocalization()
    {
        if (!gameObject.activeInHierarchy)
        {
            return;
        }

        if (currentTab == TabWeapon && weaponLoadoutStrip != null)
        {
            weaponLoadoutStrip.Refresh(hoveredItem);
        }
        else if (currentTab == TabBible && bibleEquipPanel != null)
        {
            bibleEquipPanel.RefreshDisplay();
            if (currentTab == TabBible) bibleEquipPanel?.Preview(hoveredItem, pendingBibleForEquip != null);
        }
    }

    public RectTransform GetBibleSlotRect(int bibleItemId)
    {
        GameObject slotObj = GetBibleSlotObject(bibleItemId);
        return slotObj != null ? slotObj.GetComponent<RectTransform>() : null;
    }

    public GameObject GetBibleSlotObject(int bibleItemId)
    {
        if (bibleSlotsByItemId.TryGetValue(bibleItemId, out MenuItemSlotView view) &&
            view != null &&
            view.gameObject.activeInHierarchy)
        {
            return view.gameObject;
        }

        return null;
    }

    public void CollectBibleEquipSlotRects(List<RectTransform> buffer)
    {
        if (bibleEquipPanel != null)
        {
            bibleEquipPanel.CollectSlotRects(buffer);
        }
        else
        {
            buffer?.Clear();
        }
    }

    public GameObject GetDefaultBibleEquipSlotObject()
    {
        return bibleEquipPanel != null ? bibleEquipPanel.GetDefaultSlotObject() : null;
    }

    public void RefreshBibleEquipSlots()
    {
        bibleEquipPanel?.RefreshDisplay();
        if (currentTab == TabBible) bibleEquipPanel?.Preview(hoveredItem, pendingBibleForEquip != null);
        if (currentTab == TabBible && gameObject.activeInHierarchy)
        {
            RefreshBibleGridDisplay();
        }
    }

    private void ApplyTabGridLayout(int tabIndex)
    {
        RectTransform rect = ResolveGridContainerRect();
        float targetHeight;
        int columns;
        Vector2 cellSize;
        Vector2 spacing;

        switch (tabIndex)
        {
            case TabWeapon:
                targetHeight = WeaponGridHeight;
                columns = WeaponColumns;
                cellSize = WeaponCellSize;
                spacing = WeaponSpacing;
                break;

            case TabBible:
                targetHeight = BibleGridHeight;
                columns = BibleColumns;
                cellSize = BibleCellSize;
                spacing = BibleSpacing;
                break;

            case TabStone:
            default:
                targetHeight = StoneGridHeight;
                columns = StoneColumns;
                cellSize = StoneCellSize;
                spacing = StoneSpacing;
                break;
        }

        if (rect != null)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(GridSideMargin, rect.offsetMin.y);
            rect.offsetMax = new Vector2(-GridSideMargin, rect.offsetMax.y);
            rect.anchoredPosition = new Vector2(0f, -GridTopMargin);
            rect.sizeDelta = new Vector2(-(GridSideMargin * 2f), targetHeight);
        }

        if (gridLayout != null)
        {
            gridLayout.padding = new RectOffset(GridPadding, GridPadding, GridPadding, GridPadding);
            gridLayout.startCorner = GridLayoutGroup.Corner.UpperLeft;
            gridLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
            gridLayout.childAlignment = TextAnchor.MiddleCenter;
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = columns;
            gridLayout.cellSize = cellSize;
            gridLayout.spacing = spacing;
        }

        if (rect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        }
    }

    private void PopulateWeaponTab()
    {
        CollectItemsByType(EItemType.weapon, cachedTabItems);
        EnsureSlotCount(cachedTabItems.Count);
        activeSelectables.Clear();

        DataBase db = DataBase.Instance;
        Parser parser = Parser.Instance;

        int mainId = db != null && db.equippedWeapon != null ? db.equippedWeapon.itemId : 0;
        int subId = db != null && db.subEquippedWeapon != null ? db.subEquippedWeapon.itemId : 0;

        for (int i = 0; i < slotPool.Count; i++)
        {
            MenuItemSlotView slot = slotPool[i];
            if (slot == null) continue;

            if (i < cachedTabItems.Count)
            {
                Item item = cachedTabItems[i];
                bool isOwned = IsItemOwned(db, item.itemId);
                slot.gameObject.SetActive(isOwned);

                if (isOwned)
                {
                    Sprite icon = MenuItemSlotView.GetItemSprite(parser, item);
                    Sprite badge = GetWeaponBadgeSprite(item.itemId, mainId, subId);
                    bool isDimmed = pendingWeaponForEquip != null && pendingWeaponForEquip.itemId == item.itemId;
                    slot.Bind(item, icon, true, badge, isDimmed, HandleSlotSelected, HandleWeaponSlotClicked);
                    if (slot.Button != null)
                    {
                        slot.Button.interactable = true;
                        activeSelectables.Add(slot.Button);
                    }
                }
            }
            else
            {
                slot.gameObject.SetActive(false);
            }
        }

        GridSlotNavigator.BuildNavigation(activeSelectables, WeaponColumns, wrapHorizontal: true, wrapVertical: false);
        weaponLoadoutStrip?.Refresh(db != null ? db.equippedWeapon : null);
        ForceRebuildGrid();
    }

    private void PopulateStoneTab()
    {
        CollectItemsByType(EItemType.stone, cachedTabItems);
        int totalSlots = Mathf.Max(12, cachedTabItems.Count);
        EnsureSlotCount(totalSlots);
        activeSelectables.Clear();

        DataBase db = DataBase.Instance;
        Parser parser = Parser.Instance;

        for (int i = 0; i < slotPool.Count; i++)
        {
            MenuItemSlotView slot = slotPool[i];
            if (slot == null) continue;

            if (i < totalSlots)
            {
                Item item = i < cachedTabItems.Count ? cachedTabItems[i] : null;
                bool isOwned = item != null && IsItemOwned(db, item.itemId);
                Sprite icon = isOwned ? MenuItemSlotView.GetItemSprite(parser, item) : null;

                slot.gameObject.SetActive(true);
                slot.Bind(isOwned ? item : null, icon, isOwned, null, false, HandleSlotSelected, null);
                if (slot.Button != null)
                {
                    slot.Button.interactable = true;
                    activeSelectables.Add(slot.Button);
                }
            }
            else
            {
                slot.gameObject.SetActive(false);
            }
        }

        GridSlotNavigator.BuildNavigation(activeSelectables, StoneColumns, wrapHorizontal: true, wrapVertical: true);
        ForceRebuildGrid();
    }

    private void PopulateBibleTab()
    {
        CollectItemsByType(EItemType.bible, cachedTabItems);
        EnsureSlotCount(cachedTabItems.Count);
        activeSelectables.Clear();
        bibleSlotsByItemId.Clear();

        DataBase db = DataBase.Instance;
        Parser parser = Parser.Instance;

        for (int i = 0; i < slotPool.Count; i++)
        {
            MenuItemSlotView slot = slotPool[i];
            if (slot == null) continue;

            if (i < cachedTabItems.Count)
            {
                Item item = cachedTabItems[i];
                bool isOwned = IsItemOwned(db, item.itemId);
                slot.gameObject.SetActive(isOwned);

                if (isOwned)
                {
                    Sprite icon = MenuItemSlotView.GetItemSprite(parser, item);
                    int equippedDir = FindEquippedBibleSlotIndex(db, item.itemId);
                    bool isEquipped = equippedDir >= 0;
                    Sprite badge = GetBibleBadgeSprite(equippedDir);
                    bool isPending = pendingBibleForEquip != null && pendingBibleForEquip.itemId == item.itemId;

                    slot.Bind(item, icon, true, badge, isEquipped || isPending, HandleSlotSelected, HandleBibleSlotClicked);
                    bibleSlotsByItemId[item.itemId] = slot;

                    if (slot.Button != null)
                    {
                        slot.Button.interactable = true;
                        activeSelectables.Add(slot.Button);
                    }
                }
            }
            else
            {
                slot.gameObject.SetActive(false);
            }
        }

        GridSlotNavigator.BuildNavigation(activeSelectables, BibleColumns, wrapHorizontal: true, wrapVertical: true);
        bibleEquipPanel?.RefreshDisplay();
        if (currentTab == TabBible) bibleEquipPanel?.Preview(hoveredItem, pendingBibleForEquip != null);
        ForceRebuildGrid();
    }

    private void RefreshWeaponGridDisplay()
    {
        DataBase db = DataBase.Instance;
        Parser parser = Parser.Instance;
        int mainId = db != null && db.equippedWeapon != null ? db.equippedWeapon.itemId : 0;
        int subId = db != null && db.subEquippedWeapon != null ? db.subEquippedWeapon.itemId : 0;

        for (int i = 0; i < slotPool.Count; i++)
        {
            MenuItemSlotView slot = slotPool[i];
            if (slot == null || !slot.gameObject.activeSelf || slot.BoundItem == null)
            {
                continue;
            }

            Item item = slot.BoundItem;
            Sprite icon = MenuItemSlotView.GetItemSprite(parser, item);
            Sprite badge = GetWeaponBadgeSprite(item.itemId, mainId, subId);
            bool isDimmed = pendingWeaponForEquip != null && pendingWeaponForEquip.itemId == item.itemId;
            slot.Bind(item, icon, true, badge, isDimmed, HandleSlotSelected, HandleWeaponSlotClicked);
        }

        weaponLoadoutStrip?.Refresh(hoveredItem);
        if (hoveredItem != null)
        {
            detailPanel?.ShowItem(hoveredItem);
        }
    }

    private void RefreshBibleGridDisplay()
    {
        DataBase db = DataBase.Instance;
        Parser parser = Parser.Instance;

        for (int i = 0; i < slotPool.Count; i++)
        {
            MenuItemSlotView slot = slotPool[i];
            if (slot == null || !slot.gameObject.activeSelf || slot.BoundItem == null)
            {
                continue;
            }

            Item item = slot.BoundItem;
            Sprite icon = MenuItemSlotView.GetItemSprite(parser, item);
            int equippedDir = FindEquippedBibleSlotIndex(db, item.itemId);
            bool isEquipped = equippedDir >= 0;
            Sprite badge = GetBibleBadgeSprite(equippedDir);
            bool isPending = pendingBibleForEquip != null && pendingBibleForEquip.itemId == item.itemId;

            slot.Bind(item, icon, true, badge, isEquipped || isPending, HandleSlotSelected, HandleBibleSlotClicked);
        }

        bibleEquipPanel?.RefreshDisplay();
        if (currentTab == TabBible) bibleEquipPanel?.Preview(hoveredItem, pendingBibleForEquip != null);
    }

    private void HandleSlotSelected(MenuItemSlotView slot)
    {
        if (slot == null)
        {
            return;
        }

        hoveredItem = slot.IsOwned ? slot.BoundItem : null;
        if (currentTab == TabBible) bibleEquipPanel?.Preview(hoveredItem, pendingBibleForEquip != null);

        if (hoveredItem != null)
        {
            detailPanel?.ShowItem(hoveredItem);
        }
        else
        {
            detailPanel?.Clear();
        }

        if (currentTab == TabWeapon && !isSelectingWeaponEquipSlot)
        {
            weaponLoadoutStrip?.Refresh(hoveredItem);
        }
    }

    private void HandleWeaponSlotClicked(MenuItemSlotView slot)
    {
        if (slot == null || !slot.IsOwned || slot.BoundItem == null)
        {
            return;
        }

        DataBase db = DataBase.Instance;
        if (db == null)
        {
            return;
        }

        Item clickedWeapon = slot.BoundItem;
        int mainId = db.equippedWeapon != null ? db.equippedWeapon.itemId : 0;
        int subId = db.subEquippedWeapon != null ? db.subEquippedWeapon.itemId : 0;

        // 이미 보조무기(SUB)에 장착된 무기 클릭 → 즉시 보조무기 해제
        if (subId != 0 && clickedWeapon.itemId == subId)
        {
            db.ClearSubWeapon();
            SoundManager.Instance?.PlaySound2D("confirm", 0f, false, SoundType.SFX);

            hoveredItem = clickedWeapon;
            RefreshWeaponGridDisplay();
            detailPanel?.ShowItem(clickedWeapon);
            SetEventSystemSelection(slot.gameObject);
            return;
        }

        // 이미 주무기(MAIN)에 장착된 무기 클릭 → 주무기는 비울 수 없음
        if (mainId != 0 && clickedWeapon.itemId == mainId)
        {
            SoundManager.Instance?.PlaySound2D("cancel", 0f, false, SoundType.SFX);
            SetEventSystemSelection(slot.gameObject);
            return;
        }

        // 미장착 무기 클릭 → 하단 [주무기]/[보조무기] 슬롯 선택 모드로 진입
        hoveredItem = clickedWeapon;
        pendingWeaponForEquip = clickedWeapon;
        pendingWeaponSlotView = slot;
        isSelectingWeaponEquipSlot = true;
        slot.SetDimmed(true);

        SoundManager.Instance?.PlaySound2D("confirm", 0f, false, SoundType.SFX);

        if (weaponLoadoutStrip != null)
        {
            weaponLoadoutStrip.SetSlotSelectionMode(true);
            GameObject defaultEquipSlot = weaponLoadoutStrip.GetDefaultSlotObject();
            if (defaultEquipSlot != null)
            {
                SetEventSystemSelection(defaultEquipSlot);
            }
        }

        HandleWeaponEquipSlotHovered(0);
    }

    private void HandleWeaponEquipSlotHovered(int slotIndex)
    {
        if (!isSelectingWeaponEquipSlot || pendingWeaponForEquip == null)
        {
            return;
        }

        if (slotIndex == 0)
        {
            detailPanel?.ShowWeaponPreview(pendingWeaponForEquip, previewAsMain: true);
            weaponLoadoutStrip?.Refresh(pendingWeaponForEquip);
        }
        else
        {
            detailPanel?.ShowWeaponPreview(pendingWeaponForEquip, previewAsMain: false);
            weaponLoadoutStrip?.Refresh(null);
        }
    }

    private void HandleWeaponEquipSlotClicked(int slotIndex)
    {
        if (!isSelectingWeaponEquipSlot || pendingWeaponForEquip == null)
        {
            return;
        }

        DataBase db = DataBase.Instance;
        if (db == null)
        {
            return;
        }

        Item itemToEquip = pendingWeaponForEquip;
        MenuItemSlotView returnSlot = pendingWeaponSlotView;
        ClearPendingWeaponState();
        weaponLoadoutStrip?.SetSlotSelectionMode(false);

        db.EquipWeaponToSlot(itemToEquip, slotIndex);
        SoundManager.Instance?.PlaySound2D("confirm", 0f, false, SoundType.SFX);

        hoveredItem = itemToEquip;
        RefreshWeaponGridDisplay();

        if (returnSlot != null && returnSlot.gameObject.activeInHierarchy)
        {
            SetEventSystemSelection(returnSlot.gameObject);
        }

        detailPanel?.ShowItem(itemToEquip);
        weaponLoadoutStrip?.Refresh(itemToEquip);
    }

    private void HandleBibleSlotClicked(MenuItemSlotView slot)
    {
        if (slot == null || !slot.IsOwned || slot.BoundItem == null)
        {
            return;
        }

        DataBase db = DataBase.Instance;
        if (db == null || db.equippedBible == null)
        {
            return;
        }

        Item clickedBible = slot.BoundItem;
        int bibleItemId = clickedBible.itemId;
        TutorialInputGate gate = TutorialManager.ActiveInputGate;

        int equippedDir = FindEquippedBibleSlotIndex(db, bibleItemId);
        if (equippedDir >= 0)
        {
            if (gate != null && gate.IsActive &&
                (gate.BlockBibleUnequip || !gate.CanClickBibleSlot(bibleItemId, true)))
            {
                return;
            }

            db.UnEquipBible(equippedDir);
            SoundManager.Instance?.PlaySound2D("confirm", 0f, false, SoundType.SFX);

            hoveredItem = clickedBible;
            RefreshBibleGridDisplay();
            detailPanel?.ShowItem(clickedBible);
            SetEventSystemSelection(slot.gameObject);
            return;
        }

        if (gate != null && gate.IsActive && !gate.CanClickBibleSlot(bibleItemId, false))
        {
            return;
        }

        hoveredItem = clickedBible;
        detailPanel?.ShowItem(clickedBible);

        pendingBibleForEquip = clickedBible;
        pendingBibleSlotView = slot;
        bibleEquipPanel?.Preview(clickedBible, true);
        slot.SetDimmed(true);

        SoundManager.Instance?.PlaySound2D("confirm", 0f, false, SoundType.SFX);

        GameObject defaultEquipSlot = GetDefaultBibleEquipSlotObject();
        if (defaultEquipSlot != null)
        {
            SetEventSystemSelection(defaultEquipSlot);
        }

        OnBibleSlotSelectedForEquip?.Invoke(bibleItemId);
    }

    private void HandleBibleEquipDirectionClicked(int slotIndex)
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        if (gate != null && gate.IsActive && !gate.CanClickBibleEquipSlot())
        {
            return;
        }

        DataBase db = DataBase.Instance;
        if (db == null || db.equippedBible == null || slotIndex < 0 || slotIndex >= db.equippedBible.Length)
        {
            return;
        }

        if (pendingBibleForEquip == null || pendingBibleForEquip.itemId == 0)
        {
            return;
        }

        if (db.equippedBible[slotIndex] != null && db.equippedBible[slotIndex].itemType == EItemType.bible)
        {
            db.UnEquipBible(slotIndex);
        }

        Item itemToEquip = pendingBibleForEquip;
        MenuItemSlotView returnSlot = pendingBibleSlotView;
        pendingBibleForEquip = null;
        pendingBibleSlotView = null;

        db.EquipBible(itemToEquip, slotIndex);
        SoundManager.Instance?.PlaySound2D("confirm", 0f, false, SoundType.SFX);

        RefreshBibleGridDisplay();

        if (returnSlot != null && returnSlot.gameObject.activeInHierarchy)
        {
            SetEventSystemSelection(returnSlot.gameObject);
        }

        hoveredItem = itemToEquip;
        detailPanel?.ShowItem(itemToEquip);
        bibleEquipPanel?.Preview(itemToEquip, false);
        OnBibleEquipped?.Invoke(slotIndex, itemToEquip.itemId);
    }

    private void ClearPendingWeaponState()
    {
        pendingWeaponForEquip = null;
        pendingWeaponSlotView = null;
        isSelectingWeaponEquipSlot = false;
    }

    private Sprite GetWeaponBadgeSprite(int itemId, int mainId, int subId)
    {
        if (itemId == 0)
        {
            return null;
        }

        if (itemId == mainId)
        {
            return weaponMainBadgeSprite;
        }

        if (itemId == subId)
        {
            return weaponSubBadgeSprite;
        }

        return null;
    }

    private Sprite GetBibleBadgeSprite(int directionIndex)
    {
        switch (directionIndex)
        {
            case 0: return bibleUpBadgeSprite;
            case 1: return bibleRightBadgeSprite;
            case 2: return bibleDownBadgeSprite;
            case 3: return bibleLeftBadgeSprite;
            default: return null;
        }
    }

    private void SelectInitialSlot()
    {
        MenuItemSlotView firstSlot = null;
        for (int i = 0; i < slotPool.Count; i++)
        {
            MenuItemSlotView candidate = slotPool[i];
            if (candidate != null && candidate.gameObject.activeInHierarchy && candidate.Button != null && candidate.Button.interactable)
            {
                firstSlot = candidate;
                break;
            }
        }

        if (firstSlot != null)
        {
            SetEventSystemSelection(firstSlot.gameObject);
            HandleSlotSelected(firstSlot);
        }
        else
        {
            detailPanel?.Clear();
            if (currentTab == TabWeapon)
            {
                weaponLoadoutStrip?.Refresh(null);
            }
        }
    }

    private void HideAllSlots()
    {
        for (int i = 0; i < slotPool.Count; i++)
        {
            if (slotPool[i] != null)
            {
                slotPool[i].gameObject.SetActive(false);
            }
        }
    }

    private void EnsureSlotPoolDiscovered()
    {
        if (slotPool == null)
        {
            slotPool = new List<MenuItemSlotView>();
        }

        slotPool.RemoveAll(s => s == null);

        if (slotPool.Count == 0 && gridLayout != null)
        {
            gridLayout.GetComponentsInChildren(true, slotPool);
        }
    }

    private void EnsureSlotCount(int requiredCount)
    {
        if (slotPool.Count >= requiredCount || slotPool.Count == 0)
        {
            return;
        }

        Transform parent = gridLayout != null ? gridLayout.transform : slotPool[0].transform.parent;
        MenuItemSlotView template = slotPool[0];
        while (slotPool.Count < requiredCount)
        {
            MenuItemSlotView clone = Instantiate(template, parent);
            clone.name = $"MenuItemSlot_{slotPool.Count + 1:00}";
            clone.gameObject.SetActive(false);
            slotPool.Add(clone);
        }
    }

    private void EnsureWeaponPanelInitialized()
    {
        if (weaponPanelInitialized || weaponLoadoutStrip == null)
        {
            return;
        }

        weaponLoadoutStrip.Initialize(HandleWeaponEquipSlotHovered, HandleWeaponEquipSlotClicked);
        weaponPanelInitialized = true;
    }

    private void EnsureBiblePanelInitialized()
    {
        if (biblePanelInitialized || bibleEquipPanel == null)
        {
            return;
        }

        bibleEquipPanel.Initialize(HandleBibleEquipDirectionClicked);
        biblePanelInitialized = true;
    }

    private RectTransform ResolveGridContainerRect()
    {
        if (gridContainerRect != null)
        {
            return gridContainerRect;
        }

        if (gridLayout != null)
        {
            gridContainerRect = gridLayout.GetComponent<RectTransform>();
        }

        return gridContainerRect;
    }

    private void ForceRebuildGrid()
    {
        RectTransform rect = ResolveGridContainerRect();
        if (rect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        }
    }

    private static void CollectItemsByType(EItemType itemType, List<Item> buffer)
    {
        buffer.Clear();
        Parser parser = Parser.Instance;
        if (parser == null || parser.items == null)
        {
            return;
        }

        for (int i = 0; i < parser.items.Count; i++)
        {
            Item item = parser.items[i];
            if (item != null && item.itemType == itemType)
            {
                buffer.Add(item);
            }
        }

        buffer.Sort((a, b) => a.itemId.CompareTo(b.itemId));
    }

    private static bool IsItemOwned(DataBase db, int itemId)
    {
        if (db == null || db.inventoryItems == null || itemId == 0)
        {
            return false;
        }

        return db.inventoryItems.ContainsKey(itemId);
    }

    private static int FindEquippedBibleSlotIndex(DataBase db, int bibleItemId)
    {
        if (db == null || db.equippedBible == null || bibleItemId == 0)
        {
            return -1;
        }

        for (int i = 0; i < db.equippedBible.Length; i++)
        {
            Item equipped = db.equippedBible[i];
            if (equipped != null && equipped.itemId == bibleItemId && equipped.itemType == EItemType.bible)
            {
                return i;
            }
        }

        return -1;
    }

    private static void SetEventSystemSelection(GameObject target)
    {
        if (EventSystem.current == null || target == null)
        {
            return;
        }

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(target);
    }
}
