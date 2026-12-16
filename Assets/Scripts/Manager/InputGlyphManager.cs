using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public enum InputDeviceType
{
    Keyboard = 0,
    Gamepad = 1
}

public class InputGlyphManager : MonoBehaviour
{
    private const float AxisSwitchThreshold = 0.5f;
    private const float Vector2SwitchThresholdSqr = 0.25f;
    private const string DefaultSpriteAssetResourcePath = "Sprite Assets/font_image";
    public const string StandardArrowCompositeSpriteName = "key_dir";
    public const string StandardArrowCompositeAuditKey = "keyboard/2dvector_arrows";

    private static readonly char[] GroupSplitSeparators = { ';' };

    private static readonly Dictionary<string, string[]> NormalizedPathToSpriteCandidates =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            // Letters (a-z)
            { "keyboard/a", new[] { "key_a" } },
            { "keyboard/b", new[] { "key_b" } },
            { "keyboard/c", new[] { "key_c" } },
            { "keyboard/d", new[] { "key_d" } },
            { "keyboard/e", new[] { "key_e" } },
            { "keyboard/f", new[] { "key_f" } },
            { "keyboard/g", new[] { "key_g" } },
            { "keyboard/h", new[] { "key_h" } },
            { "keyboard/i", new[] { "key_i" } },
            { "keyboard/j", new[] { "key_j" } },
            { "keyboard/k", new[] { "key_k" } },
            { "keyboard/l", new[] { "key_l" } },
            { "keyboard/m", new[] { "key_m" } },
            { "keyboard/n", new[] { "key_n" } },
            { "keyboard/o", new[] { "key_o" } },
            { "keyboard/p", new[] { "key_p" } },
            { "keyboard/q", new[] { "key_q" } },
            { "keyboard/r", new[] { "key_r" } },
            { "keyboard/s", new[] { "key_s" } },
            { "keyboard/t", new[] { "key_t" } },
            { "keyboard/u", new[] { "key_u" } },
            { "keyboard/v", new[] { "key_v" } },
            { "keyboard/w", new[] { "key_w" } },
            { "keyboard/x", new[] { "key_x" } },
            { "keyboard/y", new[] { "key_y" } },
            { "keyboard/z", new[] { "key_z" } },

            // Digits (0-9)
            { "keyboard/0", new[] { "key_0" } },
            { "keyboard/1", new[] { "key_1" } },
            { "keyboard/2", new[] { "key_2" } },
            { "keyboard/3", new[] { "key_3" } },
            { "keyboard/4", new[] { "key_4" } },
            { "keyboard/5", new[] { "key_5" } },
            { "keyboard/6", new[] { "key_6" } },
            { "keyboard/7", new[] { "key_7" } },
            { "keyboard/8", new[] { "key_8" } },
            { "keyboard/9", new[] { "key_9" } },
            { "keyboard/digit0", new[] { "key_0" } },
            { "keyboard/digit1", new[] { "key_1" } },
            { "keyboard/digit2", new[] { "key_2" } },
            { "keyboard/digit3", new[] { "key_3" } },
            { "keyboard/digit4", new[] { "key_4" } },
            { "keyboard/digit5", new[] { "key_5" } },
            { "keyboard/digit6", new[] { "key_6" } },
            { "keyboard/digit7", new[] { "key_7" } },
            { "keyboard/digit8", new[] { "key_8" } },
            { "keyboard/digit9", new[] { "key_9" } },

            // Keyboard special / navigation / punctuation
            { "keyboard/space", new[] { "key_spc" } },
            { "keyboard/uparrow", new[] { "key_up" } },
            { "keyboard/downarrow", new[] { "key_down" } },
            { "keyboard/leftarrow", new[] { "key_left" } },
            { "keyboard/rightarrow", new[] { "key_right" } },
            { "keyboard/minus", new[] { "key_minus", "key_-" } },
            { "keyboard/equals", new[] { "key_equals", "key_+" } },
            { "keyboard/enter", new[] { "key_enter" } },
            { "keyboard/numpadenter", new[] { "key_enter" } },
            { "keyboard/escape", new[] { "key_esc" } },
            { "keyboard/tab", new[] { "key_tab" } },
            { "keyboard/backspace", new[] { "key_backspace" } },
            { "keyboard/leftshift", new[] { "key_lshift" } },
            { "keyboard/rightshift", new[] { "key_rshift" } },
            { "keyboard/leftctrl", new[] { "key_lctrl" } },
            { "keyboard/rightctrl", new[] { "key_rctrl" } },
            { "keyboard/leftalt", new[] { "key_lalt" } },
            { "keyboard/rightalt", new[] { "key_ralt" } },
            { "keyboard/comma", new[] { "key_comma" } },
            { "keyboard/period", new[] { "key_period" } },
            { "keyboard/slash", new[] { "key_slash" } },
            { "keyboard/semicolon", new[] { "key_semicolon" } },
            { "keyboard/quote", new[] { "key_quote" } },
            { "keyboard/leftbracket", new[] { "key_lbracket" } },
            { "keyboard/rightbracket", new[] { "key_rbracket" } },
            { "keyboard/backslash", new[] { "key_backslash" } },
            { "keyboard/backquote", new[] { "key_backquote" } },
            { "keyboard/insert", new[] { "key_ins" } },
            { "keyboard/delete", new[] { "key_del" } },
            { "keyboard/home", new[] { "key_home" } },
            { "keyboard/end", new[] { "key_end" } },
            { "keyboard/pageup", new[] { "key_pgup" } },
            { "keyboard/pagedown", new[] { "key_pgdn" } },
            { "keyboard/numpad0", new[] { "key_num0" } },
            { "keyboard/numpad1", new[] { "key_num1" } },
            { "keyboard/numpad2", new[] { "key_num2" } },
            { "keyboard/numpad3", new[] { "key_num3" } },
            { "keyboard/numpad4", new[] { "key_num4" } },
            { "keyboard/numpad5", new[] { "key_num5" } },
            { "keyboard/numpad6", new[] { "key_num6" } },
            { "keyboard/numpad7", new[] { "key_num7" } },
            { "keyboard/numpad8", new[] { "key_num8" } },
            { "keyboard/numpad9", new[] { "key_num9" } },
            { "keyboard/numpadplus", new[] { "key_numplus" } },
            { "keyboard/numpadminus", new[] { "key_numminus" } },
            { "keyboard/f1", new[] { "key_f1" } },
            { "keyboard/f2", new[] { "key_f2" } },
            { "keyboard/f3", new[] { "key_f3" } },
            { "keyboard/f4", new[] { "key_f4" } },
            { "keyboard/f5", new[] { "key_f5" } },
            { "keyboard/f6", new[] { "key_f6" } },
            { "keyboard/f7", new[] { "key_f7" } },
            { "keyboard/f8", new[] { "key_f8" } },
            { "keyboard/f9", new[] { "key_f9" } },
            { "keyboard/f10", new[] { "key_f10" } },
            { "keyboard/f11", new[] { "key_f11" } },
            { "keyboard/f12", new[] { "key_f12" } },

            // Mouse buttons (RebindUI Keyboard filter allows <Mouse>/*)
            { "mouse/leftbutton", new[] { "mouse_left" } },
            { "mouse/rightbutton", new[] { "mouse_right" } },
            { "mouse/middlebutton", new[] { "mouse_middle" } },
            { "mouse/forwardbutton", new[] { "mouse_forward" } },
            { "mouse/backbutton", new[] { "mouse_back" } },

            // Gamepad buttons / shoulders / triggers / sticks / dpad (strict exact match)
            { "gamepad/buttonsouth", new[] { "pad_a" } },
            { "gamepad/buttoneast", new[] { "pad_b" } },
            { "gamepad/buttonwest", new[] { "pad_x" } },
            { "gamepad/buttonnorth", new[] { "pad_y" } },
            { "gamepad/leftshoulder", new[] { "pad_lb" } },
            { "gamepad/rightshoulder", new[] { "pad_rb" } },
            { "gamepad/lefttrigger", new[] { "pad_lt" } },
            { "gamepad/righttrigger", new[] { "pad_rt" } },
            { "gamepad/leftstickpress", new[] { "pad_l3" } },
            { "gamepad/rightstickpress", new[] { "pad_r3" } },
            { "gamepad/dpad", new[] { "pad_dir" } },
            { "gamepad/dpad/up", new[] { "pad_up", "pad_dpad_up" } },
            { "gamepad/dpad/down", new[] { "pad_down", "pad_dpad_down" } },
            { "gamepad/dpad/left", new[] { "pad_left", "pad_dpad_left" } },
            { "gamepad/dpad/right", new[] { "pad_right", "pad_dpad_right" } },
            { "gamepad/leftstick", new[] { "pad_lstick" } },
            { "gamepad/leftstick/up", new[] { "pad_lstick_up" } },
            { "gamepad/leftstick/down", new[] { "pad_lstick_down" } },
            { "gamepad/leftstick/left", new[] { "pad_lstick_left" } },
            { "gamepad/leftstick/right", new[] { "pad_lstick_right" } },
            { "gamepad/rightstick", new[] { "pad_rstick" } },
            { "gamepad/rightstick/up", new[] { "pad_rstick_up" } },
            { "gamepad/rightstick/down", new[] { "pad_rstick_down" } },
            { "gamepad/rightstick/left", new[] { "pad_rstick_left" } },
            { "gamepad/rightstick/right", new[] { "pad_rstick_right" } },
            { "gamepad/start", new[] { "pad_start" } },
            { "gamepad/select", new[] { "pad_select" } },
        };

    private static readonly Dictionary<string, string> LayoutSymbolAliases =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "-", "minus" },
            { "=", "equals" },
            { "[", "leftbracket" },
            { "]", "rightbracket" },
            { "/", "slash" },
            { "\\", "backslash" },
            { ",", "comma" },
            { ".", "period" },
            { ";", "semicolon" },
            { "'", "quote" },
            { "`", "backquote" },
        };

    private static readonly Dictionary<string, string> FallbackReadableNames =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "keyboard/space", "Space" },
            { "keyboard/uparrow", "Up" },
            { "keyboard/downarrow", "Down" },
            { "keyboard/leftarrow", "Left" },
            { "keyboard/rightarrow", "Right" },
            { "keyboard/minus", "-" },
            { "keyboard/equals", "=" },
            { "keyboard/leftshift", "LShift" },
            { "keyboard/rightshift", "RShift" },
            { "keyboard/leftctrl", "LCtrl" },
            { "keyboard/rightctrl", "RCtrl" },
            { "keyboard/leftalt", "LAlt" },
            { "keyboard/rightalt", "RAlt" },
            { "keyboard/escape", "Esc" },
            { "keyboard/backspace", "Backspace" },
            { "gamepad/buttonsouth", "A" },
            { "gamepad/buttoneast", "B" },
            { "gamepad/buttonwest", "X" },
            { "gamepad/buttonnorth", "Y" },
            { "gamepad/leftshoulder", "LB" },
            { "gamepad/rightshoulder", "RB" },
            { "gamepad/lefttrigger", "LT" },
            { "gamepad/righttrigger", "RT" },
            { "gamepad/leftstickpress", "L3" },
            { "gamepad/rightstickpress", "R3" },
            { "gamepad/dpad", "D-Pad" },
            { "gamepad/dpad/up", "D-Pad Up" },
            { "gamepad/dpad/down", "D-Pad Down" },
            { "gamepad/dpad/left", "D-Pad Left" },
            { "gamepad/dpad/right", "D-Pad Right" },
            { "gamepad/leftstick", "LStick" },
            { "gamepad/leftstick/up", "LStick Up" },
            { "gamepad/leftstick/down", "LStick Down" },
            { "gamepad/leftstick/left", "LStick Left" },
            { "gamepad/leftstick/right", "LStick Right" },
            { "gamepad/rightstick", "RStick" },
            { "gamepad/rightstick/up", "RStick Up" },
            { "gamepad/rightstick/down", "RStick Down" },
            { "gamepad/rightstick/left", "RStick Left" },
            { "gamepad/rightstick/right", "RStick Right" },
            { "gamepad/start", "Start" },
            { "gamepad/select", "Select" },
        };

    public static InputGlyphManager Instance { get; private set; }
    public static bool HasInstance => Instance != null;
    public static event Action<InputGlyphManager> OnManagerInitialized;

    public static IReadOnlyDictionary<string, string[]> SpriteMappingTable => NormalizedPathToSpriteCandidates;

    public event Action OnGlyphsChanged;

    private InputManager inputManager;
    private PlayerInput playerInput;
    private TMP_SpriteAsset cachedSpriteAsset;

    private InputDeviceType currentDeviceType = InputDeviceType.Keyboard;
    private Gamepad lastActiveGamepad;
    private bool hasReceivedUserInput;
    private bool isDirty;

    private readonly HashSet<RebindUI> activeRebinders = new HashSet<RebindUI>();
    private int anonymousRebindCount;
    private int suppressDeviceSwitchUntilFrame = -1;
    private int suppressControlsChangedUntilFrame = -1;

    private readonly HashSet<string> warnedMissingGlyphs = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> warnedMissingActions = new HashSet<string>(StringComparer.Ordinal);

    private readonly HashSet<string> keyboardSchemeGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> gamepadSchemeGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private InputActionAsset cachedSchemeAsset;

    public bool IsRebinding => activeRebinders.Count > 0 || anonymousRebindCount > 0;

    public static InputGlyphManager EnsureInstance()
    {
        if (Instance != null)
        {
            return Instance;
        }

        if (InputManager.HasInstance && InputManager.Instance != null)
        {
            InputManager owner = InputManager.Instance;
            InputGlyphManager mgr = owner.GetComponent<InputGlyphManager>() ?? owner.gameObject.AddComponent<InputGlyphManager>();
            mgr.Initialize(owner);
            return mgr;
        }

        InputGlyphManager existing = FindFirstObjectByType<InputGlyphManager>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        return null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        TryGetComponent(out inputManager);
        TryGetComponent(out playerInput);
        AdoptInitialDeviceFromControlScheme();
        ResolveSpriteAsset();
    }

    private void OnEnable()
    {
        if (Instance == this)
        {
            SubscribeEvents();
        }
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        activeRebinders.Clear();
        anonymousRebindCount = 0;

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void LateUpdate()
    {
        if (!isDirty)
        {
            return;
        }

        isDirty = false;
        OnGlyphsChanged?.Invoke();
    }

    public void Initialize(InputManager owner)
    {
        if (owner != null)
        {
            inputManager = owner;
            if (owner.playerInput != null)
            {
                if (playerInput != null && playerInput != owner.playerInput)
                {
                    playerInput.onControlsChanged -= HandleControlsChanged;
                }
                playerInput = owner.playerInput;
            }
        }

        if (isActiveAndEnabled && Instance == this)
        {
            SubscribeEvents();
        }

        if (!hasReceivedUserInput)
        {
            AdoptInitialDeviceFromControlScheme();
        }

        ResolveSpriteAsset();
        OnManagerInitialized?.Invoke(this);
        NotifyBindingsChanged();
    }

    public InputDeviceType GetCurrentDeviceType()
    {
        return currentDeviceType;
    }

    public void NotifyBindingsChanged()
    {
        isDirty = true;
    }

    public void SetRebindingActive(RebindUI source, bool isActive)
    {
        bool wasRebinding = IsRebinding;

        if (source != null)
        {
            if (isActive)
            {
                activeRebinders.Add(source);
            }
            else
            {
                activeRebinders.Remove(source);
            }
        }
        else
        {
            if (isActive)
            {
                anonymousRebindCount++;
            }
            else if (anonymousRebindCount > 0)
            {
                anonymousRebindCount--;
            }
        }

        if (wasRebinding && !IsRebinding)
        {
            // Prevent the key/button that completed or canceled rebinding from switching the active device on this frame.
            suppressDeviceSwitchUntilFrame = Time.frameCount + 1;
        }
    }

    public TMP_SpriteAsset GetSpriteAsset()
    {
        return ResolveSpriteAsset();
    }

    public string GetGlyphMarkup(string actionPath)
    {
        return GetGlyphMarkup(actionPath, currentDeviceType);
    }

    public string GetGlyphMarkup(string actionPath, string partName)
    {
        return GetGlyphMarkup(actionPath, partName, currentDeviceType);
    }

    public string GetGlyphMarkup(string actionPath, InputDeviceType deviceType)
    {
        if (string.IsNullOrWhiteSpace(actionPath))
        {
            return string.Empty;
        }

        InputActionAsset asset = ResolveActionAsset();
        if (asset == null)
        {
            return BuildMissingActionFallback(actionPath, null);
        }

        InputAction action = asset.FindAction(actionPath, throwIfNotFound: false);
        if (action == null)
        {
            WarnMissingActionOnce(actionPath);
            return BuildMissingActionFallback(actionPath, null);
        }

        TMP_SpriteAsset spriteAsset = ResolveSpriteAsset();
        EnsureSchemeGroupCache(asset);
        HashSet<string> targetGroups = deviceType == InputDeviceType.Gamepad ? gamepadSchemeGroups : keyboardSchemeGroups;

        // Pass 1: Explicit scheme group match via Split(';') exact match.
        string markup = ResolveActionMarkupForPass(action, deviceType, targetGroups, spriteAsset, matchByExplicitGroups: true);
        if (!string.IsNullOrEmpty(markup))
        {
            return markup;
        }

        // Pass 2: Fallback for bindings with empty groups (e.g. Map/ZoomIn, Map/ZoomOut) matched by effectivePath device.
        markup = ResolveActionMarkupForPass(action, deviceType, targetGroups, spriteAsset, matchByExplicitGroups: false);
        if (!string.IsNullOrEmpty(markup))
        {
            return markup;
        }

        return "<noparse>[Unbound]</noparse>";
    }

    public string GetGlyphMarkup(string actionPath, string partName, InputDeviceType deviceType)
    {
        if (string.IsNullOrWhiteSpace(partName))
        {
            return GetGlyphMarkup(actionPath, deviceType);
        }

        if (string.IsNullOrWhiteSpace(actionPath))
        {
            return string.Empty;
        }

        string normalizedPart = partName.Trim().ToLowerInvariant();
        if (!IsSupportedDirectionPart(normalizedPart))
        {
            WarnMissingActionOnce(actionPath + ":" + normalizedPart);
            return BuildMissingActionFallback(actionPath, normalizedPart);
        }

        InputActionAsset asset = ResolveActionAsset();
        if (asset == null)
        {
            return BuildMissingActionFallback(actionPath, normalizedPart);
        }

        InputAction action = asset.FindAction(actionPath, throwIfNotFound: false);
        if (action == null)
        {
            WarnMissingActionOnce(actionPath);
            return BuildMissingActionFallback(actionPath, normalizedPart);
        }

        TMP_SpriteAsset spriteAsset = ResolveSpriteAsset();
        EnsureSchemeGroupCache(asset);
        HashSet<string> targetGroups = deviceType == InputDeviceType.Gamepad ? gamepadSchemeGroups : keyboardSchemeGroups;

        // Pass 1: Explicit scheme group match.
        string markup = ResolveActionPartMarkupForPass(action, normalizedPart, deviceType, targetGroups, spriteAsset, matchByExplicitGroups: true);
        if (!string.IsNullOrEmpty(markup))
        {
            return markup;
        }

        // Pass 2: Fallback for bindings with empty groups matched by effectivePath device.
        markup = ResolveActionPartMarkupForPass(action, normalizedPart, deviceType, targetGroups, spriteAsset, matchByExplicitGroups: false);
        if (!string.IsNullOrEmpty(markup))
        {
            return markup;
        }

        WarnMissingActionOnce(actionPath + ":" + normalizedPart);
        return BuildMissingActionFallback(actionPath, normalizedPart);
    }

    public string FormatTextWithGlyphs(string rawText)
    {
        return FormatTextWithGlyphs(rawText, currentDeviceType);
    }

    public string FormatTextWithGlyphs(string rawText, InputDeviceType deviceType)
    {
        if (string.IsNullOrEmpty(rawText))
        {
            return rawText;
        }

        const string TokenPrefix = "{GLYPH:";
        int firstToken = rawText.IndexOf(TokenPrefix, StringComparison.Ordinal);
        if (firstToken < 0)
        {
            return rawText;
        }

        StringBuilder sb = new StringBuilder(rawText.Length + 32);
        int cursor = 0;

        while (cursor < rawText.Length)
        {
            int tokenStart = rawText.IndexOf(TokenPrefix, cursor, StringComparison.Ordinal);
            if (tokenStart < 0)
            {
                sb.Append(rawText, cursor, rawText.Length - cursor);
                break;
            }

            if (tokenStart > cursor)
            {
                sb.Append(rawText, cursor, tokenStart - cursor);
            }

            int contentStart = tokenStart + TokenPrefix.Length;
            int tokenEnd = rawText.IndexOf('}', contentStart);
            if (tokenEnd < 0)
            {
                // Unclosed token: preserve original text safely without throwing.
                sb.Append(rawText, tokenStart, rawText.Length - tokenStart);
                break;
            }

            string tokenContent = rawText.Substring(contentStart, tokenEnd - contentStart);
            if (TryParseGlyphToken(tokenContent, out string actionPath, out string partName))
            {
                string replacement = string.IsNullOrEmpty(partName)
                    ? GetGlyphMarkup(actionPath, deviceType)
                    : GetGlyphMarkup(actionPath, partName, deviceType);
                sb.Append(replacement);
            }
            else
            {
                WarnMissingActionOnce(tokenContent);
                sb.Append("<noparse>[").Append(tokenContent.Trim()).Append("]</noparse>");
            }

            cursor = tokenEnd + 1;
        }

        return sb.ToString();
    }

    public static bool TryParseGlyphToken(string tokenContent, out string actionPath, out string partName)
    {
        actionPath = null;
        partName = null;

        if (string.IsNullOrWhiteSpace(tokenContent))
        {
            return false;
        }

        string trimmed = tokenContent.Trim();
        int firstColon = trimmed.IndexOf(':');
        if (firstColon < 0)
        {
            actionPath = trimmed;
            return actionPath.Length > 0;
        }

        // Reject tokens with more than one ':' separator.
        if (trimmed.IndexOf(':', firstColon + 1) >= 0)
        {
            return false;
        }

        actionPath = trimmed.Substring(0, firstColon).Trim();
        partName = trimmed.Substring(firstColon + 1).Trim().ToLowerInvariant();
        return actionPath.Length > 0 && partName.Length > 0;
    }

    public static bool IsSupportedDirectionPart(string partName)
    {
        if (string.IsNullOrEmpty(partName))
        {
            return false;
        }

        return string.Equals(partName, "up", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(partName, "down", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(partName, "left", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(partName, "right", StringComparison.OrdinalIgnoreCase);
    }

    public static string NormalizeBindingPath(string rawPath)
    {
        if (string.IsNullOrWhiteSpace(rawPath))
        {
            return string.Empty;
        }

        string trimmed = rawPath.Trim();
        string deviceToken = null;
        string controlPart = null;

        if (trimmed[0] == '<')
        {
            int gt = trimmed.IndexOf('>');
            if (gt > 1 && gt + 1 < trimmed.Length && trimmed[gt + 1] == '/')
            {
                deviceToken = trimmed.Substring(1, gt - 1);
                controlPart = trimmed.Substring(gt + 2);
            }
        }
        else if (trimmed[0] == '/')
        {
            int nextSlash = trimmed.IndexOf('/', 1);
            if (nextSlash > 1 && nextSlash + 1 < trimmed.Length)
            {
                deviceToken = trimmed.Substring(1, nextSlash - 1);
                controlPart = trimmed.Substring(nextSlash + 1);
            }
        }

        if (string.IsNullOrEmpty(deviceToken) || string.IsNullOrEmpty(controlPart))
        {
            return trimmed.ToLowerInvariant();
        }

        string normalizedDevice = NormalizeDeviceToken(deviceToken);
        string normalizedControl = NormalizeControlPath(controlPart);
        return normalizedDevice + "/" + normalizedControl;
    }

    public static bool TryGetExpectedSpriteCandidates(string normalizedPath, out string[] candidates)
    {
        if (string.IsNullOrEmpty(normalizedPath))
        {
            candidates = null;
            return false;
        }

        return NormalizedPathToSpriteCandidates.TryGetValue(normalizedPath, out candidates);
    }

    public static bool IsPathForDevice(string normalizedPath, InputDeviceType deviceType)
    {
        if (string.IsNullOrEmpty(normalizedPath))
        {
            return false;
        }

        if (deviceType == InputDeviceType.Gamepad)
        {
            return normalizedPath.StartsWith("gamepad/", StringComparison.OrdinalIgnoreCase);
        }

        return normalizedPath.StartsWith("keyboard/", StringComparison.OrdinalIgnoreCase) ||
               normalizedPath.StartsWith("mouse/", StringComparison.OrdinalIgnoreCase);
    }

    public static bool MatchesSchemeGroups(string bindingGroups, HashSet<string> schemeGroups)
    {
        if (string.IsNullOrWhiteSpace(bindingGroups) || schemeGroups == null || schemeGroups.Count == 0)
        {
            return false;
        }

        string[] tokens = bindingGroups.Split(GroupSplitSeparators, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < tokens.Length; i++)
        {
            string token = tokens[i].Trim();
            if (token.Length > 0 && schemeGroups.Contains(token))
            {
                return true;
            }
        }

        return false;
    }

    private void SubscribeEvents()
    {
        InputSystem.onActionChange -= HandleActionChange;
        InputSystem.onActionChange += HandleActionChange;

        InputSystem.onDeviceChange -= HandleDeviceChange;
        InputSystem.onDeviceChange += HandleDeviceChange;

        RebindUI.OnAnyBindingChanged -= HandleRebindBindingChanged;
        RebindUI.OnAnyBindingChanged += HandleRebindBindingChanged;

        RebindUI.OnAnyRebindStateChanged -= HandleRebindStateChanged;
        RebindUI.OnAnyRebindStateChanged += HandleRebindStateChanged;

        if (playerInput == null && inputManager != null)
        {
            playerInput = inputManager.playerInput;
        }

        if (playerInput != null)
        {
            playerInput.onControlsChanged -= HandleControlsChanged;
            playerInput.onControlsChanged += HandleControlsChanged;
        }
    }

    private void UnsubscribeEvents()
    {
        InputSystem.onActionChange -= HandleActionChange;
        InputSystem.onDeviceChange -= HandleDeviceChange;
        RebindUI.OnAnyBindingChanged -= HandleRebindBindingChanged;
        RebindUI.OnAnyRebindStateChanged -= HandleRebindStateChanged;

        if (playerInput != null)
        {
            playerInput.onControlsChanged -= HandleControlsChanged;
        }
    }

    private void AdoptInitialDeviceFromControlScheme()
    {
        if (playerInput == null && inputManager != null)
        {
            playerInput = inputManager.playerInput;
        }

        if (playerInput != null && TryResolveDeviceFromSchemeName(playerInput.currentControlScheme, out InputDeviceType initialType))
        {
            currentDeviceType = initialType;
        }
        else
        {
            currentDeviceType = InputDeviceType.Keyboard;
        }
    }

    private void HandleRebindBindingChanged(RebindUI source, string changedActionPath)
    {
        NotifyBindingsChanged();
    }

    private void HandleRebindStateChanged(RebindUI source, bool isActive)
    {
        SetRebindingActive(source, isActive);
    }

    private void HandleActionChange(object obj, InputActionChange change)
    {
        if (change != InputActionChange.ActionPerformed)
        {
            return;
        }

        if (IsRebinding || Time.frameCount <= suppressDeviceSwitchUntilFrame)
        {
            return;
        }

        if (!(obj is InputAction action) || action.phase == InputActionPhase.Canceled)
        {
            return;
        }

        InputControl control = action.activeControl;
        if (control == null || control.device == null)
        {
            return;
        }

        if (!IsControlActuatedForDeviceSwitch(action, control))
        {
            return;
        }

        InputDevice device = control.device;
        if (device is Gamepad pad)
        {
            hasReceivedUserInput = true;
            lastActiveGamepad = pad;
            SetDeviceType(InputDeviceType.Gamepad);
        }
        else if (device is Keyboard || device is Mouse)
        {
            hasReceivedUserInput = true;
            SetDeviceType(InputDeviceType.Keyboard);
        }
    }

    private void HandleControlsChanged(PlayerInput input)
    {
        if (input == null)
        {
            return;
        }

        if (IsRebinding ||
            Time.frameCount <= suppressDeviceSwitchUntilFrame ||
            Time.frameCount <= suppressControlsChangedUntilFrame)
        {
            return;
        }

        if (!TryResolveDeviceFromSchemeName(input.currentControlScheme, out InputDeviceType targetDevice))
        {
            return;
        }

        if (targetDevice == currentDeviceType)
        {
            return;
        }

        // Verify actual intentional actuation so plug-in, stick drift, or mouse movement cannot cause flicker.
        if (targetDevice == InputDeviceType.Gamepad)
        {
            Gamepad actuatedPad = FindActuatedGamepad();
            if (actuatedPad == null)
            {
                return;
            }

            hasReceivedUserInput = true;
            lastActiveGamepad = actuatedPad;
            SetDeviceType(InputDeviceType.Gamepad);
        }
        else
        {
            if (!HasActuatedKeyboardOrMouseButton())
            {
                return;
            }

            hasReceivedUserInput = true;
            SetDeviceType(InputDeviceType.Keyboard);
        }
    }

    private void HandleDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (!(device is Gamepad pad))
        {
            return;
        }

        if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected)
        {
            // Ignore gamepad plug-in / reconnection itself so active glyph device does not flip unexpectedly.
            suppressControlsChangedUntilFrame = Time.frameCount + 1;
            return;
        }

        if (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected)
        {
            bool wasActivePad = lastActiveGamepad == pad;
            if (wasActivePad)
            {
                lastActiveGamepad = null;
            }

            if (currentDeviceType == InputDeviceType.Gamepad && !IsRebinding)
            {
                Gamepad replacement = FindOtherUsableGamepad(pad);
                if (replacement != null)
                {
                    if (lastActiveGamepad == null)
                    {
                        lastActiveGamepad = replacement;
                    }
                }
                else
                {
                    SetDeviceType(InputDeviceType.Keyboard);
                }
            }
        }
    }

    private void SetDeviceType(InputDeviceType newDevice)
    {
        if (currentDeviceType == newDevice)
        {
            return;
        }

        currentDeviceType = newDevice;
        isDirty = true;
    }

    private static bool IsControlActuatedForDeviceSwitch(InputAction action, InputControl control)
    {
        InputDevice device = control.device;

        // Rule 3: Ignore mouse cursor motion (delta, position, scroll) and any non-button pointer inputs.
        if (device is Pointer)
        {
            if (!(control is ButtonControl))
            {
                return false;
            }

            if (IsIgnoredPointerControlName(control.name) ||
                (control.parent != null && IsIgnoredPointerControlName(control.parent.name)))
            {
                return false;
            }
        }

        // Rule 1 & Rule 2: Ignore releases (0 / Vector2.zero) and analog drift (< 0.5 / sqrMagnitude < 0.25).
        if (control is Vector2Control vec2Ctrl)
        {
            Vector2 v = vec2Ctrl.ReadValue();
            if (v.sqrMagnitude < Vector2SwitchThresholdSqr)
            {
                return false;
            }
        }
        else if (control is ButtonControl btnCtrl)
        {
            float val = btnCtrl.ReadValue();
            if (Mathf.Abs(val) < AxisSwitchThreshold)
            {
                return false;
            }

            if (control.parent is Vector2Control parentVec &&
                parentVec.ReadValue().sqrMagnitude < Vector2SwitchThresholdSqr)
            {
                return false;
            }
        }
        else if (control is AxisControl axisCtrl)
        {
            float val = axisCtrl.ReadValue();
            if (Mathf.Abs(val) < AxisSwitchThreshold)
            {
                return false;
            }

            if (control.parent is Vector2Control parentVec &&
                parentVec.ReadValue().sqrMagnitude < Vector2SwitchThresholdSqr)
            {
                return false;
            }
        }
        else
        {
            float mag = control.EvaluateMagnitude();
            if (mag < AxisSwitchThreshold)
            {
                return false;
            }
        }

        // Extra PassThrough Vector2 guard: releasing a directional input fires ActionPerformed with Vector2.zero.
        if (action.activeValueType == typeof(Vector2))
        {
            Vector2 actionVec = action.ReadValue<Vector2>();
            if (actionVec.sqrMagnitude < Vector2SwitchThresholdSqr)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsIgnoredPointerControlName(string controlName)
    {
        if (string.IsNullOrEmpty(controlName))
        {
            return false;
        }

        return string.Equals(controlName, "delta", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(controlName, "position", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(controlName, "scroll", StringComparison.OrdinalIgnoreCase);
    }

    private static Gamepad FindActuatedGamepad()
    {
        var pads = Gamepad.all;
        for (int i = 0; i < pads.Count; i++)
        {
            Gamepad pad = pads[i];
            if (pad == null || !pad.added || !pad.enabled)
            {
                continue;
            }

            if (pad.leftStick.ReadValue().sqrMagnitude >= Vector2SwitchThresholdSqr ||
                pad.rightStick.ReadValue().sqrMagnitude >= Vector2SwitchThresholdSqr ||
                pad.dpad.ReadValue().sqrMagnitude >= Vector2SwitchThresholdSqr ||
                pad.leftTrigger.ReadValue() >= AxisSwitchThreshold ||
                pad.rightTrigger.ReadValue() >= AxisSwitchThreshold ||
                pad.buttonSouth.isPressed ||
                pad.buttonEast.isPressed ||
                pad.buttonWest.isPressed ||
                pad.buttonNorth.isPressed ||
                pad.leftShoulder.isPressed ||
                pad.rightShoulder.isPressed ||
                pad.leftStickButton.isPressed ||
                pad.rightStickButton.isPressed ||
                pad.startButton.isPressed ||
                pad.selectButton.isPressed)
            {
                return pad;
            }
        }

        return null;
    }

    private static bool HasActuatedKeyboardOrMouseButton()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.enabled && kb.anyKey.isPressed)
        {
            return true;
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.enabled)
        {
            if (mouse.leftButton.isPressed ||
                mouse.rightButton.isPressed ||
                mouse.middleButton.isPressed ||
                mouse.forwardButton.isPressed ||
                mouse.backButton.isPressed)
            {
                return true;
            }
        }

        return false;
    }

    private static Gamepad FindOtherUsableGamepad(Gamepad excludedPad)
    {
        var pads = Gamepad.all;
        for (int i = 0; i < pads.Count; i++)
        {
            Gamepad pad = pads[i];
            if (pad != null && pad != excludedPad && pad.added && pad.enabled)
            {
                return pad;
            }
        }

        return null;
    }

    private bool TryResolveDeviceFromSchemeName(string schemeName, out InputDeviceType deviceType)
    {
        if (string.IsNullOrWhiteSpace(schemeName))
        {
            deviceType = InputDeviceType.Keyboard;
            return false;
        }

        InputActionAsset asset = ResolveActionAsset();
        if (asset != null)
        {
            EnsureSchemeGroupCache(asset);
            string trimmed = schemeName.Trim();
            if (gamepadSchemeGroups.Contains(trimmed))
            {
                deviceType = InputDeviceType.Gamepad;
                return true;
            }
            if (keyboardSchemeGroups.Contains(trimmed))
            {
                deviceType = InputDeviceType.Keyboard;
                return true;
            }
        }

        if (schemeName.IndexOf("gamepad", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            deviceType = InputDeviceType.Gamepad;
            return true;
        }

        if (schemeName.IndexOf("keyboard", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            deviceType = InputDeviceType.Keyboard;
            return true;
        }

        deviceType = InputDeviceType.Keyboard;
        return false;
    }

    private InputActionAsset ResolveActionAsset()
    {
        if (playerInput == null)
        {
            if (inputManager == null && InputManager.HasInstance)
            {
                inputManager = InputManager.Instance;
            }

            if (inputManager != null)
            {
                playerInput = inputManager.playerInput;
            }
        }

        return playerInput != null ? playerInput.actions : null;
    }

    private TMP_SpriteAsset ResolveSpriteAsset()
    {
        if (cachedSpriteAsset != null)
        {
            return cachedSpriteAsset;
        }

        if (TMP_Settings.defaultSpriteAsset != null)
        {
            cachedSpriteAsset = TMP_Settings.defaultSpriteAsset;
            return cachedSpriteAsset;
        }

        cachedSpriteAsset = Resources.Load<TMP_SpriteAsset>(DefaultSpriteAssetResourcePath);
        return cachedSpriteAsset;
    }

    private void EnsureSchemeGroupCache(InputActionAsset asset)
    {
        if (asset == null || cachedSchemeAsset == asset)
        {
            return;
        }

        cachedSchemeAsset = asset;
        keyboardSchemeGroups.Clear();
        gamepadSchemeGroups.Clear();

        var schemes = asset.controlSchemes;
        for (int i = 0; i < schemes.Count; i++)
        {
            InputControlScheme scheme = schemes[i];
            string groupName = string.IsNullOrWhiteSpace(scheme.bindingGroup) ? scheme.name : scheme.bindingGroup;
            if (string.IsNullOrWhiteSpace(groupName))
            {
                continue;
            }

            bool isGamepadScheme = false;
            bool isKeyboardScheme = false;

            var reqs = scheme.deviceRequirements;
            for (int r = 0; r < reqs.Count; r++)
            {
                string reqPath = reqs[r].controlPath;
                if (string.IsNullOrEmpty(reqPath))
                {
                    continue;
                }

                if (reqPath.IndexOf("gamepad", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    reqPath.IndexOf("controller", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    isGamepadScheme = true;
                }
                else if (reqPath.IndexOf("keyboard", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    isKeyboardScheme = true;
                }
            }

            if (isGamepadScheme)
            {
                gamepadSchemeGroups.Add(groupName.Trim());
            }
            else if (isKeyboardScheme)
            {
                keyboardSchemeGroups.Add(groupName.Trim());
            }
        }

        if (keyboardSchemeGroups.Count == 0)
        {
            keyboardSchemeGroups.Add("KeyBoard");
            keyboardSchemeGroups.Add("Keyboard");
            keyboardSchemeGroups.Add("Keyboard&Mouse");
        }

        if (gamepadSchemeGroups.Count == 0)
        {
            gamepadSchemeGroups.Add("GamePad");
            gamepadSchemeGroups.Add("Gamepad");
        }
    }

    private string ResolveActionMarkupForPass(
        InputAction action,
        InputDeviceType deviceType,
        HashSet<string> targetGroups,
        TMP_SpriteAsset spriteAsset,
        bool matchByExplicitGroups)
    {
        var bindings = action.bindings;
        List<(string rawPath, string normalizedPath)> gamepadSimpleCandidates =
            deviceType == InputDeviceType.Gamepad ? new List<(string, string)>() : null;

        string firstKeyboardFallback = null;

        for (int i = 0; i < bindings.Count; i++)
        {
            InputBinding binding = bindings[i];

            if (binding.isComposite)
            {
                int partEnd = i;
                List<InputBinding> validParts = new List<InputBinding>(4);
                bool compositeBelongsToDevice = false;

                for (int j = i + 1; j < bindings.Count && bindings[j].isPartOfComposite; j++)
                {
                    partEnd = j;
                    InputBinding part = bindings[j];
                    if (string.IsNullOrEmpty(part.effectivePath))
                    {
                        continue;
                    }

                    bool partMatches = matchByExplicitGroups
                        ? MatchesSchemeGroups(part.groups, targetGroups)
                        : string.IsNullOrWhiteSpace(part.groups) && IsPathForDevice(NormalizeBindingPath(part.effectivePath), deviceType);

                    if (partMatches)
                    {
                        compositeBelongsToDevice = true;
                        validParts.Add(part);
                    }
                }

                i = partEnd;

                if (compositeBelongsToDevice && validParts.Count > 0)
                {
                    string compositeMarkup = BuildCompositeMarkup(validParts, deviceType, spriteAsset);
                    if (!string.IsNullOrEmpty(compositeMarkup))
                    {
                        if (deviceType == InputDeviceType.Keyboard)
                        {
                            return compositeMarkup;
                        }

                        if (firstKeyboardFallback == null)
                        {
                            firstKeyboardFallback = compositeMarkup;
                        }
                    }
                }

                continue;
            }

            if (binding.isPartOfComposite)
            {
                continue;
            }

            string effectivePath = binding.effectivePath;
            if (string.IsNullOrEmpty(effectivePath))
            {
                continue;
            }

            string normalized = NormalizeBindingPath(effectivePath);
            bool matches = matchByExplicitGroups
                ? MatchesSchemeGroups(binding.groups, targetGroups)
                : string.IsNullOrWhiteSpace(binding.groups) && IsPathForDevice(normalized, deviceType);

            if (!matches)
            {
                continue;
            }

            if (deviceType == InputDeviceType.Gamepad)
            {
                gamepadSimpleCandidates.Add((effectivePath, normalized));
            }
            else
            {
                return ResolveSinglePathMarkup(effectivePath, normalized, spriteAsset);
            }
        }

        if (deviceType == InputDeviceType.Gamepad && gamepadSimpleCandidates != null && gamepadSimpleCandidates.Count > 0)
        {
            // Priority rule: dpad (or dpad/*) takes priority over leftStick (or leftStick/*) without duplicates.
            for (int i = 0; i < gamepadSimpleCandidates.Count; i++)
            {
                string norm = gamepadSimpleCandidates[i].normalizedPath;
                if (string.Equals(norm, "gamepad/dpad", StringComparison.OrdinalIgnoreCase) ||
                    norm.StartsWith("gamepad/dpad/", StringComparison.OrdinalIgnoreCase))
                {
                    return ResolveSinglePathMarkup(gamepadSimpleCandidates[i].rawPath, norm, spriteAsset);
                }
            }

            for (int i = 0; i < gamepadSimpleCandidates.Count; i++)
            {
                string norm = gamepadSimpleCandidates[i].normalizedPath;
                if (string.Equals(norm, "gamepad/leftstick", StringComparison.OrdinalIgnoreCase) ||
                    norm.StartsWith("gamepad/leftstick/", StringComparison.OrdinalIgnoreCase))
                {
                    return ResolveSinglePathMarkup(gamepadSimpleCandidates[i].rawPath, norm, spriteAsset);
                }
            }

            return ResolveSinglePathMarkup(gamepadSimpleCandidates[0].rawPath, gamepadSimpleCandidates[0].normalizedPath, spriteAsset);
        }

        return firstKeyboardFallback;
    }

    private string ResolveActionPartMarkupForPass(
        InputAction action,
        string normalizedPart,
        InputDeviceType deviceType,
        HashSet<string> targetGroups,
        TMP_SpriteAsset spriteAsset,
        bool matchByExplicitGroups)
    {
        var bindings = action.bindings;
        string dpadMatchRaw = null;
        string dpadMatchNorm = null;
        string leftStickMatchRaw = null;
        string leftStickMatchNorm = null;
        string otherGamepadMatchRaw = null;
        string otherGamepadMatchNorm = null;

        for (int i = 0; i < bindings.Count; i++)
        {
            InputBinding binding = bindings[i];

            if (binding.isComposite)
            {
                int partEnd = i;
                for (int j = i + 1; j < bindings.Count && bindings[j].isPartOfComposite; j++)
                {
                    partEnd = j;
                    InputBinding part = bindings[j];
                    if (string.IsNullOrEmpty(part.effectivePath))
                    {
                        continue;
                    }

                    string partBindingName = part.name != null ? part.name.Trim() : string.Empty;
                    if (!string.Equals(partBindingName, normalizedPart, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string normPartPath = NormalizeBindingPath(part.effectivePath);
                    bool partMatches = matchByExplicitGroups
                        ? MatchesSchemeGroups(part.groups, targetGroups)
                        : string.IsNullOrWhiteSpace(part.groups) && IsPathForDevice(normPartPath, deviceType);

                    if (partMatches)
                    {
                        return ResolveSinglePathMarkup(part.effectivePath, normPartPath, spriteAsset);
                    }
                }

                i = partEnd;
                continue;
            }

            if (binding.isPartOfComposite || string.IsNullOrEmpty(binding.effectivePath))
            {
                continue;
            }

            if (deviceType != InputDeviceType.Gamepad)
            {
                continue;
            }

            string effectivePath = binding.effectivePath;
            string normalized = NormalizeBindingPath(effectivePath);
            bool matches = matchByExplicitGroups
                ? MatchesSchemeGroups(binding.groups, targetGroups)
                : string.IsNullOrWhiteSpace(binding.groups) && IsPathForDevice(normalized, deviceType);

            if (!matches)
            {
                continue;
            }

            string dpadDirPath = "gamepad/dpad/" + normalizedPart;
            string leftStickDirPath = "gamepad/leftstick/" + normalizedPart;
            string rightStickDirPath = "gamepad/rightstick/" + normalizedPart;

            if (string.Equals(normalized, "gamepad/dpad", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(normalized, dpadDirPath, StringComparison.OrdinalIgnoreCase))
            {
                if (dpadMatchNorm == null)
                {
                    dpadMatchRaw = effectivePath.EndsWith("/" + normalizedPart, StringComparison.OrdinalIgnoreCase)
                        ? effectivePath
                        : effectivePath + "/" + normalizedPart;
                    dpadMatchNorm = dpadDirPath;
                }
            }
            else if (string.Equals(normalized, "gamepad/leftstick", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(normalized, leftStickDirPath, StringComparison.OrdinalIgnoreCase))
            {
                if (leftStickMatchNorm == null)
                {
                    leftStickMatchRaw = effectivePath.EndsWith("/" + normalizedPart, StringComparison.OrdinalIgnoreCase)
                        ? effectivePath
                        : effectivePath + "/" + normalizedPart;
                    leftStickMatchNorm = leftStickDirPath;
                }
            }
            else if (string.Equals(normalized, "gamepad/rightstick", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(normalized, rightStickDirPath, StringComparison.OrdinalIgnoreCase))
            {
                if (otherGamepadMatchNorm == null)
                {
                    otherGamepadMatchRaw = effectivePath.EndsWith("/" + normalizedPart, StringComparison.OrdinalIgnoreCase)
                        ? effectivePath
                        : effectivePath + "/" + normalizedPart;
                    otherGamepadMatchNorm = rightStickDirPath;
                }
            }
        }

        if (dpadMatchNorm != null)
        {
            return ResolveSinglePathMarkup(dpadMatchRaw, dpadMatchNorm, spriteAsset);
        }

        if (leftStickMatchNorm != null)
        {
            return ResolveSinglePathMarkup(leftStickMatchRaw, leftStickMatchNorm, spriteAsset);
        }

        if (otherGamepadMatchNorm != null)
        {
            return ResolveSinglePathMarkup(otherGamepadMatchRaw, otherGamepadMatchNorm, spriteAsset);
        }

        return null;
    }

    private void WarnMissingActionOnce(string actionKey)
    {
        if (string.IsNullOrEmpty(actionKey))
        {
            return;
        }

        if (warnedMissingActions.Add(actionKey))
        {
            Debug.LogWarning($"[InputGlyphManager] Action or part not found in InputActionAsset: '{actionKey}'");
        }
    }

    private static string BuildMissingActionFallback(string actionPath, string partName)
    {
        string shortName = actionPath != null ? actionPath.Trim() : string.Empty;
        int slash = shortName.LastIndexOf('/');
        if (slash >= 0 && slash + 1 < shortName.Length)
        {
            shortName = shortName.Substring(slash + 1);
        }

        if (!string.IsNullOrEmpty(partName))
        {
            shortName = shortName + ":" + partName;
        }

        if (string.IsNullOrEmpty(shortName))
        {
            shortName = "?";
        }

        return "<noparse>[" + shortName + "]</noparse>";
    }

    private string BuildCompositeMarkup(List<InputBinding> parts, InputDeviceType deviceType, TMP_SpriteAsset spriteAsset)
    {
        InputBinding? up = null;
        InputBinding? down = null;
        InputBinding? left = null;
        InputBinding? right = null;
        List<InputBinding> others = null;

        for (int i = 0; i < parts.Count; i++)
        {
            InputBinding part = parts[i];
            string partName = part.name != null ? part.name.Trim() : string.Empty;
            if (string.Equals(partName, "up", StringComparison.OrdinalIgnoreCase))
            {
                up = part;
            }
            else if (string.Equals(partName, "down", StringComparison.OrdinalIgnoreCase))
            {
                down = part;
            }
            else if (string.Equals(partName, "left", StringComparison.OrdinalIgnoreCase))
            {
                left = part;
            }
            else if (string.Equals(partName, "right", StringComparison.OrdinalIgnoreCase))
            {
                right = part;
            }
            else
            {
                if (others == null) others = new List<InputBinding>();
                others.Add(part);
            }
        }

        string upNorm = up.HasValue ? NormalizeBindingPath(up.Value.effectivePath) : null;
        string downNorm = down.HasValue ? NormalizeBindingPath(down.Value.effectivePath) : null;
        string leftNorm = left.HasValue ? NormalizeBindingPath(left.Value.effectivePath) : null;
        string rightNorm = right.HasValue ? NormalizeBindingPath(right.Value.effectivePath) : null;

        // Only return key_dir when all 4 directions are bound to exact standard arrow keys.
        if (deviceType == InputDeviceType.Keyboard &&
            others == null &&
            string.Equals(upNorm, "keyboard/uparrow", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(downNorm, "keyboard/downarrow", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(leftNorm, "keyboard/leftarrow", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(rightNorm, "keyboard/rightarrow", StringComparison.OrdinalIgnoreCase))
        {
            if (IsSpriteRegistered(spriteAsset, StandardArrowCompositeSpriteName))
            {
                return BuildSpriteTag(StandardArrowCompositeSpriteName);
            }

            WarnMissingGlyphOnce(StandardArrowCompositeAuditKey, StandardArrowCompositeSpriteName);
            return "<noparse>[Arrows]</noparse>";
        }

        // Non-standard directional rebinding (e.g. WASD or partially rebound): render individual bound keys.
        bool isWasd =
            string.Equals(upNorm, "keyboard/w", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(leftNorm, "keyboard/a", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(downNorm, "keyboard/s", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(rightNorm, "keyboard/d", StringComparison.OrdinalIgnoreCase);

        List<InputBinding> ordered = new List<InputBinding>(parts.Count);
        if (isWasd)
        {
            if (up.HasValue) ordered.Add(up.Value);
            if (left.HasValue) ordered.Add(left.Value);
            if (down.HasValue) ordered.Add(down.Value);
            if (right.HasValue) ordered.Add(right.Value);
        }
        else
        {
            if (up.HasValue) ordered.Add(up.Value);
            if (down.HasValue) ordered.Add(down.Value);
            if (left.HasValue) ordered.Add(left.Value);
            if (right.HasValue) ordered.Add(right.Value);
        }

        if (others != null)
        {
            ordered.AddRange(others);
        }

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < ordered.Count; i++)
        {
            string rawPath = ordered[i].effectivePath;
            string normPath = NormalizeBindingPath(rawPath);
            string token = ResolveSinglePathMarkup(rawPath, normPath, spriteAsset);
            if (string.IsNullOrEmpty(token))
            {
                continue;
            }

            if (sb.Length > 0)
            {
                sb.Append('/');
            }
            sb.Append(token);
        }

        return sb.ToString();
    }

    private string ResolveSinglePathMarkup(string rawPath, string normalizedPath, TMP_SpriteAsset spriteAsset)
    {
        if (TryGetExpectedSpriteCandidates(normalizedPath, out string[] candidates) &&
            candidates != null &&
            candidates.Length > 0)
        {
            for (int i = 0; i < candidates.Length; i++)
            {
                if (IsSpriteRegistered(spriteAsset, candidates[i]))
                {
                    return BuildSpriteTag(candidates[i]);
                }
            }

            WarnMissingGlyphOnce(normalizedPath, candidates[0]);
        }
        else
        {
            WarnMissingGlyphOnce(normalizedPath, "(unmapped)");
        }

        string readableName = FormatFallbackKeyName(rawPath, normalizedPath);
        return "<noparse>[" + readableName + "]</noparse>";
    }

    private static bool IsSpriteRegistered(TMP_SpriteAsset spriteAsset, string spriteName)
    {
        if (spriteAsset == null || string.IsNullOrEmpty(spriteName))
        {
            return false;
        }

        return spriteAsset.GetSpriteIndexFromName(spriteName) >= 0;
    }

    private static string BuildSpriteTag(string spriteName)
    {
        return "<sprite name=\"" + spriteName + "\">";
    }

    private void WarnMissingGlyphOnce(string normalizedPath, string expectedSpriteName)
    {
        string key = normalizedPath + "->" + expectedSpriteName;
        if (warnedMissingGlyphs.Add(key))
        {
            Debug.LogWarning($"[InputGlyphManager] Missing glyph in font_image.asset: '{normalizedPath}' -> expected '{expectedSpriteName}'. Using <noparse> fallback.");
        }
    }

    private static string FormatFallbackKeyName(string rawPath, string normalizedPath)
    {
        if (!string.IsNullOrEmpty(normalizedPath) &&
            FallbackReadableNames.TryGetValue(normalizedPath, out string friendly))
        {
            return friendly;
        }

        if (!string.IsNullOrEmpty(rawPath))
        {
            try
            {
                string human = InputControlPath.ToHumanReadableString(
                    rawPath,
                    InputControlPath.HumanReadableStringOptions.OmitDevice |
                    InputControlPath.HumanReadableStringOptions.UseShortNames);
                if (!string.IsNullOrWhiteSpace(human))
                {
                    return human.Trim();
                }
            }
            catch
            {
                // Fall back to normalized path tail below.
            }
        }

        if (!string.IsNullOrEmpty(normalizedPath))
        {
            int slash = normalizedPath.IndexOf('/');
            string tail = slash >= 0 && slash + 1 < normalizedPath.Length
                ? normalizedPath.Substring(slash + 1)
                : normalizedPath;
            return tail.ToUpperInvariant();
        }

        return "?";
    }

    private static string NormalizeDeviceToken(string deviceToken)
    {
        string token = deviceToken.Trim();
        int braceIndex = token.IndexOf('{');
        if (braceIndex > 0)
        {
            token = token.Substring(0, braceIndex);
        }

        string lower = token.ToLowerInvariant();
        if (lower == "keyboard" || lower.Contains("keyboard"))
        {
            return "keyboard";
        }

        if (lower == "mouse" || lower.Contains("mouse"))
        {
            return "mouse";
        }

        if (lower == "gamepad" ||
            lower.Contains("gamepad") ||
            lower.Contains("xinput") ||
            lower.Contains("dualshock") ||
            lower.Contains("dualsense") ||
            lower.Contains("switchpro") ||
            lower.Contains("controller") ||
            lower.Contains("joystick"))
        {
            return "gamepad";
        }

        return lower;
    }

    private static string NormalizeControlPath(string controlPart)
    {
        string trimmed = controlPart.Trim();

        // Unwrap layout-independent syntax like "#(z)" or "#(-)" while preserving nested paths if any.
        if (trimmed.StartsWith("#(", StringComparison.Ordinal) && trimmed.EndsWith(")", StringComparison.Ordinal) && trimmed.Length > 3)
        {
            string inner = trimmed.Substring(2, trimmed.Length - 3).Trim();
            if (LayoutSymbolAliases.TryGetValue(inner, out string alias))
            {
                return alias;
            }
            return inner.ToLowerInvariant();
        }

        return trimmed.ToLowerInvariant();
    }
}
