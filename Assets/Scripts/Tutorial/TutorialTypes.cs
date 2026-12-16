using System;

public enum TutorialSessionType
{
    None = 0,
    BiblePractice = 1,
    VideoDemo = 2
}

public enum BibleTutorialStep
{
    None = 0,
    OpenMenu = 1,
    OpenBibleSubMenu = 2,
    SelectHolyRay = 3,
    EquipDirection = 4,
    ExitSubMenu = 5,
    CloseMenu = 6,
    HoldCast = 7,
    CastDirection = 8,
    Completed = 9
}

[Flags]
public enum TutorialAllowedInput
{
    None = 0,
    OpenMenu = 1 << 0,
    UiNavigate = 1 << 1,
    UiConfirm = 1 << 2,
    UiCancel = 1 << 3,
    BibleCastHold = 1 << 4,
    BibleDirectionUp = 1 << 5,
    BibleDirectionRight = 1 << 6,
    BibleDirectionDown = 1 << 7,
    BibleDirectionLeft = 1 << 8,
    AllBibleDirections = BibleDirectionUp | BibleDirectionRight | BibleDirectionDown | BibleDirectionLeft
}

public enum TutorialDeviceKind
{
    Keyboard = 0,
    Gamepad = 1
}

public enum TutorialArrowDirection
{
    Up = 0,
    Down = 1,
    Left = 2,
    Right = 3
}
