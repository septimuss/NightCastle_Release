using System;
using System.Collections;
using TMPro;
using UI.Popups;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum SaveSlotUIMode
{
    NewGame,
    Continue,
    Save,
}

public class SaveSlotUI : MonoBehaviour, ICancelHandler
{
    private readonly Button[] slotButtons = new Button[SaveSlotManager.SlotCount];
    private readonly TMP_Text[] slotLabels = new TMP_Text[SaveSlotManager.SlotCount];

    private CanvasGroup canvasGroup;
    private TMP_Text titleText;
    private Button cancelButton;
    private SaveSlotUIMode mode;
    private CanvasGroup backgroundCanvas;
    private bool backgroundInteractable;
    private bool backgroundBlocksRaycasts;
    private GameObject previousSelection;
    private Action<int> onSelected;
    private Action onCancelled;

    public static SaveSlotUI GetOrCreate(MonoBehaviour owner)
    {
        SaveSlotUI existing = owner.GetComponentInChildren<SaveSlotUI>(true);
        if (existing != null)
        {
            existing.EnsureBuilt();
            return existing;
        }

        Canvas canvas = owner.GetComponentInParent<Canvas>();
        Transform parent = canvas != null ? canvas.transform : owner.transform;
        GameObject root = new GameObject("SaveSlotUI", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        root.transform.SetParent(parent, false);
        SaveSlotUI created = root.AddComponent<SaveSlotUI>();
        created.EnsureBuilt();
        return created;
    }

    public void Open(
        SaveSlotUIMode openMode,
        CanvasGroup blockedCanvas,
        Action<int> selected,
        Action cancelled)
    {
        EnsureBuilt();
        mode = openMode;
        backgroundCanvas = blockedCanvas;
        onSelected = selected;
        onCancelled = cancelled;
        previousSelection = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject
            : null;

        if (backgroundCanvas != null)
        {
            backgroundInteractable = backgroundCanvas.interactable;
            backgroundBlocksRaycasts = backgroundCanvas.blocksRaycasts;
            backgroundCanvas.interactable = false;
            backgroundCanvas.blocksRaycasts = false;
        }

        Refresh();
        gameObject.SetActive(true);
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
        InputManager.Instance.SwitchActionMap("UI");
        StartCoroutine(SelectInitialButtonNextFrame());
    }

    public void Refresh()
    {
        titleText.text = GetModeTitle();
        for (int index = 0; index < SaveSlotManager.SlotCount; index++)
        {
            int slot = index + 1;
            bool occupied = SaveSlotManager.SlotExists(slot);
            string state = occupied
                ? GetText("TXT_SAVE_SLOT_OCCUPIED", "Occupied")
                : GetText("TXT_SAVE_SLOT_EMPTY", "Empty");
            slotLabels[index].text = string.Format(
                GetText("TXT_SAVE_SLOT", "Slot {0}: {1}"),
                slot,
                state);
            slotButtons[index].interactable = mode != SaveSlotUIMode.Continue || occupied;
        }
    }

    private void EnsureBuilt()
    {
        if (canvasGroup != null) return;

        RectTransform rootRect = GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        rootRect.SetAsLastSibling();

        canvasGroup = GetComponent<CanvasGroup>();
        Image blocker = GetComponent<Image>();
        blocker.color = new Color(0f, 0f, 0f, 0.8f);
        blocker.raycastTarget = true;

        GameObject panel = CreateUIObject("Panel", transform);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(720f, 520f);
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.08f, 0.08f, 0.1f, 0.98f);

        titleText = CreateLabel("Title", panel.transform, 34, FontStyles.Bold);
        SetRect(titleText.rectTransform, new Vector2(0f, 190f), new Vector2(650f, 60f));

        for (int index = 0; index < SaveSlotManager.SlotCount; index++)
        {
            int slot = index + 1;
            Button button = CreateButton("Slot" + slot, panel.transform, out TMP_Text label);
            SetRect(button.GetComponent<RectTransform>(), new Vector2(0f, 90f - index * 85f), new Vector2(580f, 64f));
            button.onClick.AddListener(() => OnSlotClicked(slot));
            slotButtons[index] = button;
            slotLabels[index] = label;
        }

        cancelButton = CreateButton("Cancel", panel.transform, out TMP_Text cancelLabel);
        cancelLabel.text = GetText("BTN_CANCEL", "Cancel");
        SetRect(cancelButton.GetComponent<RectTransform>(), new Vector2(0f, -185f), new Vector2(260f, 58f));
        cancelButton.onClick.AddListener(Cancel);
        ConfigureNavigation();

        gameObject.SetActive(false);
    }

    private void ConfigureNavigation()
    {
        for (int index = 0; index < slotButtons.Length; index++)
        {
            Navigation navigation = slotButtons[index].navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = index == 0 ? cancelButton : slotButtons[index - 1];
            navigation.selectOnDown = index == slotButtons.Length - 1 ? cancelButton : slotButtons[index + 1];
            slotButtons[index].navigation = navigation;
        }

        Navigation cancelNavigation = cancelButton.navigation;
        cancelNavigation.mode = Navigation.Mode.Explicit;
        cancelNavigation.selectOnUp = slotButtons[slotButtons.Length - 1];
        cancelNavigation.selectOnDown = slotButtons[0];
        cancelButton.navigation = cancelNavigation;
    }

    private void OnSlotClicked(int slot)
    {
        bool occupied = SaveSlotManager.SlotExists(slot);
        if (mode == SaveSlotUIMode.Continue && !occupied) return;

        bool overwrite = occupied &&
            (mode == SaveSlotUIMode.NewGame ||
             (mode == SaveSlotUIMode.Save && slot != SaveSlotManager.ActiveSlot));

        if (!overwrite)
        {
            Complete(slot);
            return;
        }

        canvasGroup.interactable = false;
        string message = string.Format(
            GetText("TXT_SAVE_SLOT_OVERWRITE", "Overwrite slot {0}?"),
            slot);
        PopupUI.Instance.transform.SetAsLastSibling();
        PopupUI.Instance.selectPopup.transform.SetAsLastSibling();
        PopupUI.Instance.SetCanvas(canvasGroup)
            .PopupType(PopupType.select)
            .SetMessage(message)
            .OnYes(() => OnOverwriteConfirmed(slot))
            .OnNo(() => OnOverwriteCancelled(slot))
            .Show();
    }

    private void OnOverwriteConfirmed(int slot)
    {
        PopupUI.Instance.ResetPopup();
        Complete(slot);
    }

    private void OnOverwriteCancelled(int slot)
    {
        PopupUI.Instance.ResetPopup();
        canvasGroup.interactable = true;
        slotButtons[slot - 1].Select();
    }

    private void Complete(int slot)
    {
        Action<int> callback = onSelected;
        Close();
        callback?.Invoke(slot);
    }

    private void Cancel()
    {
        Action callback = onCancelled;
        Close();
        callback?.Invoke();
    }

    public void OnCancel(BaseEventData eventData)
    {
        if (gameObject.activeInHierarchy && canvasGroup != null && canvasGroup.interactable)
        {
            Cancel();
        }
    }

    private void Close()
    {
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        gameObject.SetActive(false);

        if (backgroundCanvas != null)
        {
            backgroundCanvas.interactable = backgroundInteractable;
            backgroundCanvas.blocksRaycasts = backgroundBlocksRaycasts;
        }

        if (EventSystem.current != null && previousSelection != null && previousSelection.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(previousSelection);
        }

        backgroundCanvas = null;
        onSelected = null;
        onCancelled = null;
    }

    private IEnumerator SelectInitialButtonNextFrame()
    {
        yield return null;
        int initialSlot = GetInitialSlot();
        slotButtons[initialSlot - 1].Select();
    }

    private int GetInitialSlot()
    {
        if (mode == SaveSlotUIMode.Save) return SaveSlotManager.ActiveSlot;

        for (int slot = 1; slot <= SaveSlotManager.SlotCount; slot++)
        {
            bool occupied = SaveSlotManager.SlotExists(slot);
            if ((mode == SaveSlotUIMode.Continue && occupied) ||
                (mode == SaveSlotUIMode.NewGame && !occupied))
            {
                return slot;
            }
        }

        return 1;
    }

    private string GetModeTitle()
    {
        switch (mode)
        {
            case SaveSlotUIMode.NewGame:
                return GetText("TXT_SAVE_SLOT_NEW_GAME", "Select New Game Slot");
            case SaveSlotUIMode.Continue:
                return GetText("TXT_SAVE_SLOT_CONTINUE", "Select Continue Slot");
            default:
                return GetText("TXT_SAVE_SLOT_SAVE", "Select Save Slot");
        }
    }

    private string GetText(string key, string fallback)
    {
        try
        {
            string value = Parser.Instance.FindStringByEnum(key);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
        catch
        {
            return fallback;
        }
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static TMP_Text CreateLabel(string name, Transform parent, int fontSize, FontStyles style)
    {
        GameObject labelObject = CreateUIObject(name, parent);
        TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private static Button CreateButton(string name, Transform parent, out TMP_Text label)
    {
        GameObject buttonObject = CreateUIObject(name, parent);
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.2f, 0.2f, 0.24f, 1f);
        Button button = buttonObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.42f, 0.36f, 0.18f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.55f, 0.45f, 0.18f, 1f);
        colors.disabledColor = new Color(0.12f, 0.12f, 0.14f, 0.65f);
        button.colors = colors;

        label = CreateLabel("Label", buttonObject.transform, 26, FontStyles.Normal);
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(12f, 4f);
        labelRect.offsetMax = new Vector2(-12f, -4f);
        return button;
    }

    private static void SetRect(RectTransform rect, Vector2 anchoredPosition, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }
}
