public class TutorialInputGate
{
    public bool IsActive { get; private set; }
    public TutorialAllowedInput AllowedInputs { get; private set; }
    public int AllowedSubMenuIndex { get; private set; } = -1;
    public int AllowedBibleItemId { get; private set; } = -1;
    public bool BlockBibleUnequip { get; private set; }
    public bool AllowBibleEquipSlotClick { get; private set; }
    public bool AllowOutSubMenu { get; private set; } = true;
    public bool AllowCloseMenu { get; private set; } = true;

    public void SetGate(
        TutorialAllowedInput allowed,
        int allowedSubMenuIndex = -1,
        int allowedBibleItemId = -1,
        bool blockBibleUnequip = false,
        bool allowBibleEquipSlotClick = false,
        bool allowOutSubMenu = true,
        bool allowCloseMenu = true)
    {
        IsActive = true;
        AllowedInputs = allowed;
        AllowedSubMenuIndex = allowedSubMenuIndex;
        AllowedBibleItemId = allowedBibleItemId;
        BlockBibleUnequip = blockBibleUnequip;
        AllowBibleEquipSlotClick = allowBibleEquipSlotClick;
        AllowOutSubMenu = allowOutSubMenu;
        AllowCloseMenu = allowCloseMenu;
    }

    public void ClearGate()
    {
        IsActive = false;
        AllowedInputs = TutorialAllowedInput.None;
        AllowedSubMenuIndex = -1;
        AllowedBibleItemId = -1;
        BlockBibleUnequip = false;
        AllowBibleEquipSlotClick = false;
        AllowOutSubMenu = true;
        AllowCloseMenu = true;
    }

    public bool IsAllowed(TutorialAllowedInput input)
    {
        return !IsActive || (AllowedInputs & input) != 0;
    }

    public bool CanEnterSubMenu(int menuIndex)
    {
        if (!IsActive) return true;
        if (!IsAllowed(TutorialAllowedInput.UiConfirm)) return false;
        return AllowedSubMenuIndex < 0 || AllowedSubMenuIndex == menuIndex;
    }

    public bool CanClickBibleSlot(int itemId, bool isAlreadyEquipped)
    {
        if (!IsActive) return true;
        if (!IsAllowed(TutorialAllowedInput.UiConfirm)) return false;
        if (isAlreadyEquipped && BlockBibleUnequip) return false;
        if (AllowedBibleItemId >= 0) return itemId == AllowedBibleItemId;
        if (AllowBibleEquipSlotClick) return false;
        return true;
    }

    public bool CanClickBibleEquipSlot()
    {
        if (!IsActive) return true;
        return IsAllowed(TutorialAllowedInput.UiConfirm) && AllowBibleEquipSlotClick;
    }

    public bool CanOutSubMenu()
    {
        if (!IsActive) return true;
        return IsAllowed(TutorialAllowedInput.UiCancel) && AllowOutSubMenu;
    }

    public bool CanCloseMenu()
    {
        if (!IsActive) return true;
        return IsAllowed(TutorialAllowedInput.UiCancel) && AllowCloseMenu;
    }
}
