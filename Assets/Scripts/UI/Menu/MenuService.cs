using UnityEngine;

public static class MenuService
{
    public static IMenuController Current { get; private set; }
    public static IBibleTutorialMenuBridge BibleTutorialBridge { get; private set; }
    public static bool HasActiveMenu => Current != null && Current.IsAnyMenuActive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        Current = null;
        BibleTutorialBridge = null;
    }

    public static void Register(IMenuController controller, IBibleTutorialMenuBridge bibleBridge = null)
    {
        if (controller == null)
        {
            return;
        }

        Current = controller;
        BibleTutorialBridge = bibleBridge;
    }

    public static void Unregister(IMenuController controller)
    {
        if (controller == null || Current != controller)
        {
            return;
        }

        Current = null;
        BibleTutorialBridge = null;
    }
}
