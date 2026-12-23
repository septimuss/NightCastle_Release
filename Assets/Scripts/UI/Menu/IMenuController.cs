using System;

public interface IMenuController
{
    bool IsMenuOpen { get; }
    bool IsInSubMenu { get; }
    bool IsInSystemSubMenu { get; set; }
    bool IsAnyMenuActive { get; }

    event Action OnMenuOpened;
    event Action<int> OnSubMenuEntered;
    event Action OnSubMenuExited;
    event Action OnMenuClosed;

    void OpenMenu();
    void CloseMenu();
    void ExitSubMenu();
    void RefreshLocalization();
    void ClearDetailPanel();
}
