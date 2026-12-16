using System;
using UnityEngine.InputSystem;

public static class TutorialBindingFormatter
{
    public static readonly string[] MenuActionPaths = { "Player/Menu", "Player/OpenMenu" };
    public static readonly string[] BibleCastActionPaths = { "Player/Bible", "Player/UseMagic" };
    public static readonly string[] CancelActionPaths = { "UI/Cancle", "UI/Cancel" };
    public static readonly string[] ConfirmActionPaths = { "UI/Confirm", "UI/Submit" };

    public static readonly string[] DirectionUpActionPaths = { "Player/Interaction", "Player/Up" };
    public static readonly string[] DirectionRightActionPaths = { "Player/Right" };
    public static readonly string[] DirectionDownActionPaths = { "Player/Down" };
    public static readonly string[] DirectionLeftActionPaths = { "Player/Left" };

    private static readonly char[] GroupSeparators = { ';', ',', '|' };

    public static InputDeviceType ToGlyphDeviceType(TutorialDeviceKind device)
    {
        return device == TutorialDeviceKind.Gamepad
            ? InputDeviceType.Gamepad
            : InputDeviceType.Keyboard;
    }

    public static string GetMenuGlyphToken()
    {
        return BuildGlyphToken(MenuActionPaths, "Player/Menu");
    }

    public static string GetBibleCastGlyphToken()
    {
        return BuildGlyphToken(BibleCastActionPaths, "Player/Bible");
    }

    public static string GetCancelGlyphToken()
    {
        return BuildGlyphToken(CancelActionPaths, "UI/Cancle");
    }

    public static string GetConfirmGlyphToken()
    {
        return BuildGlyphToken(ConfirmActionPaths, "UI/Confirm");
    }

    public static string GetDirectionGlyphToken(int slotIndex)
    {
        string[] paths = GetDirectionActionPaths(slotIndex);
        if (paths == null || paths.Length == 0)
        {
            return string.Empty;
        }

        return BuildGlyphToken(paths, paths[0]);
    }

    public static string GetMenuGlyph(TutorialDeviceKind device, string fallbackLabel = "Menu")
    {
        return GetGlyphMarkup(MenuActionPaths, device, fallbackLabel);
    }

    public static string GetBibleCastGlyph(TutorialDeviceKind device, string fallbackLabel = "Bible")
    {
        return GetGlyphMarkup(BibleCastActionPaths, device, fallbackLabel);
    }

    public static string GetCancelGlyph(TutorialDeviceKind device, string fallbackLabel = "Cancel")
    {
        return GetGlyphMarkup(CancelActionPaths, device, fallbackLabel);
    }

    public static string GetConfirmGlyph(TutorialDeviceKind device, string fallbackLabel = "Confirm")
    {
        return GetGlyphMarkup(ConfirmActionPaths, device, fallbackLabel);
    }

    public static string GetDirectionGlyph(int slotIndex, TutorialDeviceKind device, string fallbackLabel = "")
    {
        string[] paths = GetDirectionActionPaths(slotIndex);
        if (paths == null)
        {
            return fallbackLabel ?? string.Empty;
        }

        return GetGlyphMarkup(paths, device, fallbackLabel);
    }

    public static string GetGlyphMarkup(
        string[] candidateActionPaths,
        TutorialDeviceKind device,
        string fallbackLabel)
    {
        InputGlyphManager glyphManager = InputGlyphManager.EnsureInstance();
        string resolvedPath = ResolveFirstExistingActionPath(candidateActionPaths);

        if (glyphManager != null && !string.IsNullOrEmpty(resolvedPath))
        {
            string markup = glyphManager.GetGlyphMarkup(resolvedPath, ToGlyphDeviceType(device));
            if (!string.IsNullOrEmpty(markup))
            {
                return markup;
            }
        }

        string display = GetDisplayString(candidateActionPaths, device, fallbackLabel);
        return string.IsNullOrEmpty(display) ? string.Empty : "<noparse>[" + display + "]</noparse>";
    }

    private static string BuildGlyphToken(string[] candidateActionPaths, string defaultPath)
    {
        string resolvedPath = ResolveFirstExistingActionPath(candidateActionPaths);
        string path = !string.IsNullOrEmpty(resolvedPath) ? resolvedPath : defaultPath;
        return string.IsNullOrEmpty(path) ? string.Empty : "{GLYPH:" + path + "}";
    }

    private static string ResolveFirstExistingActionPath(string[] candidateActionPaths)
    {
        if (candidateActionPaths == null || candidateActionPaths.Length == 0)
        {
            return null;
        }

        InputActionAsset actions = null;
        if (InputManager.HasInstance && InputManager.Instance != null && InputManager.Instance.playerInput != null)
        {
            actions = InputManager.Instance.playerInput.actions;
        }

        if (actions != null)
        {
            for (int i = 0; i < candidateActionPaths.Length; i++)
            {
                string path = candidateActionPaths[i];
                if (string.IsNullOrEmpty(path)) continue;

                if (actions.FindAction(path, throwIfNotFound: false) != null)
                {
                    return path;
                }
            }
        }

        return candidateActionPaths[0];
    }

    public static string GetMenuKey(TutorialDeviceKind device, string fallbackLabel = "Menu")
    {
        return GetDisplayString(MenuActionPaths, device, fallbackLabel);
    }

    public static string GetBibleCastKey(TutorialDeviceKind device, string fallbackLabel = "Bible")
    {
        return GetDisplayString(BibleCastActionPaths, device, fallbackLabel);
    }

    public static string GetCancelKey(TutorialDeviceKind device, string fallbackLabel = "Cancel")
    {
        return GetDisplayString(CancelActionPaths, device, fallbackLabel);
    }

    public static string GetConfirmKey(TutorialDeviceKind device, string fallbackLabel = "Confirm")
    {
        return GetDisplayString(ConfirmActionPaths, device, fallbackLabel);
    }

    public static string GetDirectionKey(int slotIndex, TutorialDeviceKind device, string fallbackLabel = "")
    {
        string[] paths = GetDirectionActionPaths(slotIndex);
        if (paths == null)
        {
            return fallbackLabel ?? string.Empty;
        }

        return GetDisplayString(paths, device, fallbackLabel);
    }

    public static string[] GetDirectionActionPaths(int slotIndex)
    {
        switch (slotIndex)
        {
            case 0: return DirectionUpActionPaths;
            case 1: return DirectionRightActionPaths;
            case 2: return DirectionDownActionPaths;
            case 3: return DirectionLeftActionPaths;
            default: return null;
        }
    }

    public static string GetDisplayString(
        string[] candidateActionPaths,
        TutorialDeviceKind device,
        string fallbackLabel)
    {
        InputActionAsset actions = null;
        InputManager inputManager = InputManager.Instance;
        if (inputManager != null && inputManager.playerInput != null)
        {
            actions = inputManager.playerInput.actions;
        }

        return GetDisplayString(actions, candidateActionPaths, device, fallbackLabel);
    }

    public static string GetDisplayString(
        InputActionAsset actions,
        string[] candidateActionPaths,
        TutorialDeviceKind device,
        string fallbackLabel)
    {
        string safeFallback = fallbackLabel ?? string.Empty;
        if (actions == null || candidateActionPaths == null || candidateActionPaths.Length == 0)
        {
            return safeFallback;
        }

        InputAction action = FindFirstExistingAction(actions, candidateActionPaths);
        if (action == null)
        {
            return safeFallback;
        }

        int bindingIndex = FindBindingIndexForDevice(action, device);
        if (bindingIndex < 0)
        {
            return safeFallback;
        }

        string display = action.GetBindingDisplayString(
            bindingIndex,
            InputBinding.DisplayStringOptions.DontIncludeInteractions);

        return string.IsNullOrWhiteSpace(display) ? safeFallback : display.Trim();
    }

    private static InputAction FindFirstExistingAction(InputActionAsset actions, string[] candidateActionPaths)
    {
        for (int i = 0; i < candidateActionPaths.Length; i++)
        {
            string path = candidateActionPaths[i];
            if (string.IsNullOrEmpty(path)) continue;

            InputAction action = actions.FindAction(path, throwIfNotFound: false);
            if (action != null)
            {
                return action;
            }
        }

        return null;
    }

    private static int FindBindingIndexForDevice(InputAction action, TutorialDeviceKind device)
    {
        var bindings = action.bindings;

        // Pass 1: Match by effectivePath device token (handles overrides and assets without device groups)
        for (int i = 0; i < bindings.Count; i++)
        {
            InputBinding binding = bindings[i];
            if (binding.isComposite || binding.isPartOfComposite) continue;

            string effectivePath = binding.effectivePath;
            if (string.IsNullOrEmpty(effectivePath)) continue;

            if (MatchesDevicePath(effectivePath, device))
            {
                return i;
            }
        }

        // Pass 2: Match by binding group name (handles custom device layouts tagged in groups)
        for (int i = 0; i < bindings.Count; i++)
        {
            InputBinding binding = bindings[i];
            if (binding.isComposite || binding.isPartOfComposite) continue;

            if (string.IsNullOrEmpty(binding.effectivePath)) continue;

            if (MatchesDeviceGroup(binding.groups, device))
            {
                return i;
            }
        }

        return -1;
    }

    private static bool MatchesDevicePath(string path, TutorialDeviceKind device)
    {
        string deviceToken = ExtractDeviceToken(path);
        if (string.IsNullOrEmpty(deviceToken)) return false;

        switch (device)
        {
            case TutorialDeviceKind.Keyboard:
                return deviceToken.IndexOf("keyboard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       deviceToken.IndexOf("mouse", StringComparison.OrdinalIgnoreCase) >= 0;

            case TutorialDeviceKind.Gamepad:
                return deviceToken.IndexOf("gamepad", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       deviceToken.IndexOf("controller", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       deviceToken.IndexOf("dualshock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       deviceToken.IndexOf("dualsense", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       deviceToken.IndexOf("xinput", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       deviceToken.IndexOf("switchpro", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       deviceToken.IndexOf("joystick", StringComparison.OrdinalIgnoreCase) >= 0;

            default:
                return false;
        }
    }

    private static string ExtractDeviceToken(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;

        int lt = path.IndexOf('<');
        if (lt >= 0)
        {
            int gt = path.IndexOf('>', lt + 1);
            if (gt > lt + 1)
            {
                return path.Substring(lt + 1, gt - lt - 1);
            }
        }

        if (path[0] == '/')
        {
            int nextSlash = path.IndexOf('/', 1);
            if (nextSlash > 1)
            {
                return path.Substring(1, nextSlash - 1);
            }
        }

        return null;
    }

    private static bool MatchesDeviceGroup(string groups, TutorialDeviceKind device)
    {
        if (string.IsNullOrEmpty(groups)) return false;

        string[] tokens = groups.Split(GroupSeparators, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < tokens.Length; i++)
        {
            string normalized = tokens[i].Replace(" ", string.Empty).Replace("&", string.Empty);
            switch (device)
            {
                case TutorialDeviceKind.Keyboard:
                    if (normalized.IndexOf("keyboard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        normalized.IndexOf("mouse", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                    break;

                case TutorialDeviceKind.Gamepad:
                    if (normalized.IndexOf("gamepad", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        normalized.IndexOf("controller", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                    break;
            }
        }

        return false;
    }
}
