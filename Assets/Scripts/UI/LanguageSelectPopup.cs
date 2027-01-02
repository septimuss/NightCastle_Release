using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class LanguageSelectPopup : MonoBehaviour, ICancelHandler
{
    public const int TwoColumnMaxCount = 10;
    public const int TwoColumnCount = 2;
    public const int ThreeColumnCount = 3;

    public static readonly Vector2 TwoColumnCellSize = new Vector2(468f, 90f);
    public static readonly Vector2 TwoColumnSpacing = new Vector2(24f, 18f);
    public static readonly Vector2 ThreeColumnCellSize = new Vector2(312f, 90f);
    public static readonly Vector2 ThreeColumnSpacing = new Vector2(18f, 18f);

    private static readonly HashSet<LanguageSelectPopup> ActivePopups = new HashSet<LanguageSelectPopup>();

    public static bool IsAnyPopupOpen => ActivePopups.Count > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        ActivePopups.Clear();
    }

    [Header("Root")]
    [SerializeField] private CanvasGroup rootCanvasGroup;
    [SerializeField] private TMP_Text headerText;

    [Header("Grid")]
    [SerializeField] private GridLayoutGroup languageGrid;
    [SerializeField] private LanguageOptionItem itemTemplate;

    [Header("Close Button")]
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text closeButtonLabel;

    [Header("Key Guide")]
    [SerializeField] private Image confirmKeyIcon;
    [SerializeField] private TMP_Text confirmGuideLabel;
    [SerializeField] private Image cancelKeyIcon;
    [SerializeField] private TMP_Text cancelGuideLabel;
    [SerializeField] private Sprite keyboardConfirmSprite;
    [SerializeField] private Sprite keyboardCancelSprite;
    [SerializeField] private Sprite gamepadConfirmSprite;
    [SerializeField] private Sprite gamepadCancelSprite;

    private readonly List<LanguageOptionItem> spawnedItems = new List<LanguageOptionItem>();

    private string currentLanguageCode = string.Empty;
    private Action<string> onSelectedCallback;
    private Action onClosedCallback;
    private bool isOpen;
    private int openedFrame = -1;
    private int activeColumnCount = TwoColumnCount;
    private int lastFocusedColumn;
    private bool closeListenersBound;
    private InputGlyphManager subscribedGlyphManager;

    public bool IsOpen => isOpen;
    public int ActiveColumnCount => activeColumnCount;
    public IReadOnlyList<LanguageOptionItem> SpawnedItems => spawnedItems;
    public GridLayoutGroup LanguageGrid => languageGrid;
    public Button CloseButton => closeButton;

    private void Awake()
    {
        EnsureBindings();
        if (itemTemplate != null && itemTemplate.gameObject.activeSelf)
        {
            itemTemplate.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        SubscribeGlyphEvents();
        RefreshKeyGuideIcons();
    }

    private void OnDisable()
    {
        isOpen = false;
        ActivePopups.Remove(this);
        UnsubscribeGlyphEvents();
    }

    private void OnDestroy()
    {
        ActivePopups.Remove(this);
        UnsubscribeGlyphEvents();
    }

    private void Update()
    {
        if (!isOpen)
        {
            return;
        }

        if (Time.frameCount <= openedFrame)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            CancelAndClose();
            return;
        }

        // 마우스 배경 클릭 등으로 선택이 풀렸을 때 키보드/패드 네비게이션이 막히지 않도록 복구한다.
        EventSystem es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject == null && spawnedItems.Count > 0)
        {
            FocusInitialItem();
        }
    }

    public void Open(
        IReadOnlyList<LanguageEntry> languages,
        string currentCode,
        Action<string> onSelected,
        Action onClosed)
    {
        EnsureBindings();

        currentLanguageCode = currentCode ?? string.Empty;
        onSelectedCallback = onSelected;
        onClosedCallback = onClosed;
        lastFocusedColumn = 0;

        ConfigureGridLayout(languages != null ? languages.Count : 0);
        RebuildLanguageItems(languages);
        ConfigureNavigation();
        RefreshLocalizedTexts();
        RefreshKeyGuideIcons();

        if (rootCanvasGroup != null)
        {
            rootCanvasGroup.ignoreParentGroups = true;
            rootCanvasGroup.alpha = 1f;
            rootCanvasGroup.interactable = true;
            rootCanvasGroup.blocksRaycasts = true;
        }

        Canvas ownCanvas = GetComponent<Canvas>();
        if (ownCanvas != null)
        {
            ownCanvas.overrideSorting = true;
            ownCanvas.sortingOrder = 100;
        }

        transform.SetAsLastSibling();
        isOpen = true;
        openedFrame = Time.frameCount;
        ActivePopups.Add(this);

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        if (Application.isPlaying && InputManager.HasInstance && InputManager.Instance != null)
        {
            InputManager.Instance.SwitchActionMap("UI");
        }
        FocusInitialItem();
    }

    public void Close()
    {
        if (!isOpen && !gameObject.activeSelf)
        {
            ActivePopups.Remove(this);
            return;
        }

        isOpen = false;
        ActivePopups.Remove(this);

        if (rootCanvasGroup != null)
        {
            rootCanvasGroup.interactable = false;
            rootCanvasGroup.blocksRaycasts = false;
        }

        onSelectedCallback = null;
        onClosedCallback = null;

        if (EventSystem.current != null)
        {
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(transform))
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        gameObject.SetActive(false);
    }

    public void OnCancel(BaseEventData eventData)
    {
        HandleCancelRequested();
    }

    private void EnsureBindings()
    {
        if (rootCanvasGroup == null)
        {
            rootCanvasGroup = GetComponent<CanvasGroup>();
        }

        if (closeListenersBound || closeButton == null)
        {
            return;
        }

        closeButton.onClick.RemoveListener(HandleCloseButtonClicked);
        closeButton.onClick.AddListener(HandleCloseButtonClicked);

        EventTrigger trigger = closeButton.GetComponent<EventTrigger>();
        if (trigger == null)
        {
            trigger = closeButton.gameObject.AddComponent<EventTrigger>();
        }

        var cancelEntry = new EventTrigger.Entry { eventID = EventTriggerType.Cancel };
        cancelEntry.callback.AddListener(_ => HandleCancelRequested());
        trigger.triggers.Add(cancelEntry);

        var selectEntry = new EventTrigger.Entry { eventID = EventTriggerType.Select };
        selectEntry.callback.AddListener(_ => HandleCloseButtonFocused());
        trigger.triggers.Add(selectEntry);

        var pointerEnterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        pointerEnterEntry.callback.AddListener(_ =>
        {
            if (isOpen && closeButton != null && closeButton.IsInteractable() && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
            }
        });
        trigger.triggers.Add(pointerEnterEntry);

        closeListenersBound = true;
    }

    private void ConfigureGridLayout(int languageCount)
    {
        bool useThreeColumns = languageCount > TwoColumnMaxCount;
        activeColumnCount = useThreeColumns ? ThreeColumnCount : TwoColumnCount;

        if (languageGrid == null)
        {
            return;
        }

        languageGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        languageGrid.constraintCount = activeColumnCount;
        languageGrid.cellSize = useThreeColumns ? ThreeColumnCellSize : TwoColumnCellSize;
        languageGrid.spacing = useThreeColumns ? ThreeColumnSpacing : TwoColumnSpacing;
    }

    private void RebuildLanguageItems(IReadOnlyList<LanguageEntry> languages)
    {
        for (int i = 0; i < spawnedItems.Count; i++)
        {
            if (spawnedItems[i] != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(spawnedItems[i].gameObject);
                }
                else
                {
                    DestroyImmediate(spawnedItems[i].gameObject);
                }
            }
        }

        spawnedItems.Clear();

        if (languages == null || languages.Count == 0 || itemTemplate == null || languageGrid == null)
        {
            return;
        }

        itemTemplate.gameObject.SetActive(false);

        for (int i = 0; i < languages.Count; i++)
        {
            LanguageEntry entry = languages[i];
            LanguageOptionItem item = Instantiate(itemTemplate, languageGrid.transform, false);
            item.name = $"LanguageOptionItem_{entry.Code}";
            item.transform.localScale = Vector3.one;
            item.gameObject.SetActive(true);
            item.Setup(
                entry.Code,
                entry.NativeName,
                HandleItemSubmitted,
                HandleItemFocused,
                HandleCancelRequested);
            item.SetState(false, IsCurrentLanguageCode(entry.Code));
            spawnedItems.Add(item);
        }
    }

    private void ConfigureNavigation()
    {
        int count = spawnedItems.Count;
        int cols = Mathf.Max(1, activeColumnCount);

        for (int i = 0; i < count; i++)
        {
            Button btn = spawnedItems[i].Button;
            if (btn == null)
            {
                continue;
            }

            int row = i / cols;
            int col = i % cols;

            Selectable up = row > 0 ? spawnedItems[i - cols].Button : null;

            int downIndex = i + cols;
            Selectable down = downIndex < count
                ? spawnedItems[downIndex].Button
                : (Selectable)closeButton;

            Selectable left = null;
            if (col > 0)
            {
                left = spawnedItems[i - 1].Button;
            }

            Selectable right = null;
            if (col < cols - 1 && i + 1 < count)
            {
                right = spawnedItems[i + 1].Button;
            }

            btn.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = up,
                selectOnDown = down,
                selectOnLeft = left,
                selectOnRight = right
            };
        }

        UpdateCloseButtonUpNavigation();
    }

    private void UpdateCloseButtonUpNavigation()
    {
        if (closeButton == null)
        {
            return;
        }

        Selectable upTarget = FindBottomItemInColumn(lastFocusedColumn);
        closeButton.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = upTarget,
            selectOnDown = null,
            selectOnLeft = null,
            selectOnRight = null
        };
    }

    private Selectable FindBottomItemInColumn(int column)
    {
        int count = spawnedItems.Count;
        if (count == 0)
        {
            return null;
        }

        int cols = Mathf.Max(1, activeColumnCount);
        int clampedCol = Mathf.Clamp(column, 0, cols - 1);

        int candidate = -1;
        for (int i = clampedCol; i < count; i += cols)
        {
            candidate = i;
        }

        if (candidate < 0)
        {
            candidate = count - 1;
        }

        return spawnedItems[candidate].Button;
    }

    private void FocusInitialItem()
    {
        if (spawnedItems.Count == 0)
        {
            if (closeButton != null)
            {
                SelectObject(closeButton.gameObject);
            }
            return;
        }

        int targetIndex = 0;
        for (int i = 0; i < spawnedItems.Count; i++)
        {
            if (IsCurrentLanguageCode(spawnedItems[i].LanguageCode))
            {
                targetIndex = i;
                break;
            }
        }

        LanguageOptionItem target = spawnedItems[targetIndex];
        lastFocusedColumn = targetIndex % Mathf.Max(1, activeColumnCount);
        UpdateCloseButtonUpNavigation();
        UpdateItemVisualStates(target);
        SelectObject(target.gameObject);
    }

    private void SelectObject(GameObject target)
    {
        if (target == null || EventSystem.current == null)
        {
            return;
        }

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(target);
    }

    private void HandleItemFocused(LanguageOptionItem focusedItem)
    {
        if (!isOpen || focusedItem == null)
        {
            return;
        }

        int idx = spawnedItems.IndexOf(focusedItem);
        if (idx >= 0)
        {
            lastFocusedColumn = idx % Mathf.Max(1, activeColumnCount);
            UpdateCloseButtonUpNavigation();
        }

        UpdateItemVisualStates(focusedItem);
    }

    private void HandleCloseButtonFocused()
    {
        if (!isOpen)
        {
            return;
        }

        UpdateItemVisualStates(null);
        UpdateCloseButtonUpNavigation();
    }

    private void UpdateItemVisualStates(LanguageOptionItem focusedItem)
    {
        for (int i = 0; i < spawnedItems.Count; i++)
        {
            LanguageOptionItem item = spawnedItems[i];
            if (item == null)
            {
                continue;
            }

            bool focused = item == focusedItem;
            bool isCurrent = IsCurrentLanguageCode(item.LanguageCode);
            item.SetState(focused, isCurrent);
        }
    }

    private void HandleItemSubmitted(string selectedCode)
    {
        if (!isOpen)
        {
            return;
        }

        if (Application.isPlaying && Time.frameCount <= openedFrame)
        {
            return;
        }

        PlaySfx("confirm");
        Action<string> callback = onSelectedCallback;
        Close();
        callback?.Invoke(selectedCode);
    }

    private void HandleCloseButtonClicked()
    {
        if (!isOpen)
        {
            return;
        }

        if (Application.isPlaying && Time.frameCount <= openedFrame)
        {
            return;
        }

        CancelAndClose();
    }

    private void HandleCancelRequested()
    {
        if (!isOpen)
        {
            return;
        }

        if (Application.isPlaying && Time.frameCount <= openedFrame)
        {
            return;
        }

        CancelAndClose();
    }

    private void CancelAndClose()
    {
        PlaySfx("cancel");
        Action callback = onClosedCallback;
        Close();
        callback?.Invoke();
    }

    private void RefreshLocalizedTexts()
    {
        if (headerText != null)
        {
            headerText.text = "LANGUAGE";
        }

        if (closeButtonLabel != null)
        {
            closeButtonLabel.text = ResolveLocalizedText("MAP_CLOSE", "Close");
            FontManager.ApplyFontTo(closeButtonLabel, useLanguageNamesFont: false);
        }

        if (confirmGuideLabel != null)
        {
            confirmGuideLabel.text = ResolveLocalizedText("KEY_CONFIRM", "Confirm");
            FontManager.ApplyFontTo(confirmGuideLabel, useLanguageNamesFont: false);
        }

        if (cancelGuideLabel != null)
        {
            cancelGuideLabel.text = ResolveLocalizedText("KEY_CANCEL", "Cancel");
            FontManager.ApplyFontTo(cancelGuideLabel, useLanguageNamesFont: false);
        }
    }

    private static string ResolveLocalizedText(string enumKey, string fallback)
    {
        if (!Application.isPlaying)
        {
            return fallback;
        }

        return MenuDetailPanel.GetLocalized(enumKey, fallback);
    }

    private void SubscribeGlyphEvents()
    {
        InputGlyphManager manager = InputGlyphManager.HasInstance
            ? InputGlyphManager.Instance
            : null;
        if (manager == null)
        {
            return;
        }

        if (subscribedGlyphManager != null && subscribedGlyphManager != manager)
        {
            subscribedGlyphManager.OnGlyphsChanged -= RefreshKeyGuideIcons;
        }

        subscribedGlyphManager = manager;
        subscribedGlyphManager.OnGlyphsChanged -= RefreshKeyGuideIcons;
        subscribedGlyphManager.OnGlyphsChanged += RefreshKeyGuideIcons;
    }

    private void UnsubscribeGlyphEvents()
    {
        if (subscribedGlyphManager != null)
        {
            subscribedGlyphManager.OnGlyphsChanged -= RefreshKeyGuideIcons;
            subscribedGlyphManager = null;
        }
    }

    private void RefreshKeyGuideIcons()
    {
        bool useGamepad = InputGlyphManager.HasInstance &&
                          InputGlyphManager.Instance != null &&
                          InputGlyphManager.Instance.GetCurrentDeviceType() == InputDeviceType.Gamepad;

        if (confirmKeyIcon != null)
        {
            Sprite target = useGamepad && gamepadConfirmSprite != null
                ? gamepadConfirmSprite
                : keyboardConfirmSprite;
            if (target != null)
            {
                confirmKeyIcon.sprite = target;
            }
        }

        if (cancelKeyIcon != null)
        {
            Sprite target = useGamepad && gamepadCancelSprite != null
                ? gamepadCancelSprite
                : keyboardCancelSprite;
            if (target != null)
            {
                cancelKeyIcon.sprite = target;
            }
        }
    }

    private bool IsCurrentLanguageCode(string code)
    {
        return string.Equals(code, currentLanguageCode, StringComparison.OrdinalIgnoreCase);
    }

    private static void PlaySfx(string soundName)
    {
        if (!Application.isPlaying)
        {
            return;
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySound2D(soundName, 0f, false, SoundType.SFX);
        }
    }
}
