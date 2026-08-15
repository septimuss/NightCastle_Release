using System;
using System.Collections;
using System.Collections.Generic;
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
    [Serializable]
    private class SlotView
    {
        public Button button;
        public TMP_Text levelText;
        public TMP_Text dateText;
        public TMP_Text timeText;
    }

    private const string ResourcePath = "Prefabs/UI/SaveSlotUI";

    [SerializeField] private CanvasGroup rootCanvasGroup;
    [SerializeField] private TMP_Text[] titleTexts;
    [SerializeField] private SlotView[] slotViews;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text closeButtonText;

    private readonly SaveSlotSummary[] summaries = new SaveSlotSummary[SaveSlotManager.SlotCount];
    private SaveSlotUIMode mode;
    private CanvasGroup backgroundCanvas;
    private bool backgroundInteractable;
    private bool backgroundBlocksRaycasts;
    private GameObject previousSelection;
    private Action<int> onSelected;
    private Action onCancelled;
    private bool initialized;

    public static SaveSlotUI GetOrCreate(MonoBehaviour owner)
    {
        if (owner == null)
        {
            Debug.LogError("SaveSlotUI requires a valid owner.");
            return null;
        }

        SaveSlotUI existing = owner.GetComponentInChildren<SaveSlotUI>(true);
        Canvas canvas = owner.GetComponentInParent<Canvas>();
        if (existing == null && canvas != null)
        {
            existing = canvas.GetComponentInChildren<SaveSlotUI>(true);
        }

        if (existing != null)
        {
            existing.Initialize();
            return existing;
        }

        SaveSlotUI prefab = Resources.Load<SaveSlotUI>(ResourcePath);
        if (prefab == null)
        {
            Debug.LogError($"SaveSlotUI prefab was not found at Resources/{ResourcePath}.prefab.", owner);
            return null;
        }

        Transform parent = canvas != null ? canvas.transform : owner.transform;
        SaveSlotUI created = Instantiate(prefab, parent, false);
        created.name = prefab.name;
        created.transform.SetAsLastSibling();
        created.gameObject.SetActive(false);
        created.Initialize();
        return created;
    }

    public void Open(
        SaveSlotUIMode openMode,
        CanvasGroup blockedCanvas,
        Action<int> selected,
        Action cancelled)
    {
        if (!Initialize())
        {
            cancelled?.Invoke();
            return;
        }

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

        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        rootCanvasGroup.alpha = 1f;
        rootCanvasGroup.interactable = true;
        rootCanvasGroup.blocksRaycasts = true;
        Refresh();
        InputManager.Instance.SwitchActionMap("UI");
        StartCoroutine(SelectInitialButtonNextFrame());
    }

    public void Refresh()
    {
        if (!ValidateReferences(true)) return;

        string title = GetModeTitle();
        for (int index = 0; index < titleTexts.Length; index++)
        {
            titleTexts[index].text = title;
        }

        closeButtonText.text = GetText("BTN_CLOSE", "Close");
        string emptyText = GetText("TXT_SAVE_SLOT_EMPTY", "Empty");
        string levelFormat = GetText("TXT_SAVE_SLOT_LEVEL", "LEVEL {0}");
        string loadFailedText = GetText("TXT_SAVE_LOAD_FAILED", "Failed to load the game.");

        for (int index = 0; index < slotViews.Length; index++)
        {
            int slot = index + 1;
            SaveSlotManager.TryGetSlotSummary(slot, out SaveSlotSummary summary);
            summaries[index] = summary;
            SlotView view = slotViews[index];

            if (!summary.Exists)
            {
                view.levelText.text = emptyText;
                view.dateText.text = string.Empty;
                view.timeText.text = string.Empty;
            }
            else if (!summary.IsValid)
            {
                view.levelText.text = loadFailedText;
                view.dateText.text = string.Empty;
                view.timeText.text = string.Empty;
            }
            else
            {
                view.levelText.text = string.Format(levelFormat, summary.Level);
                view.dateText.text = summary.LastWriteTime.ToString("yyyy/MM/dd");
                view.timeText.text = summary.LastWriteTime.ToString("HH:mm");
            }

            view.button.interactable = mode != SaveSlotUIMode.Continue ||
                (summary.Exists && summary.IsValid);
        }

        ConfigureNavigation();
    }

    private void Awake()
    {
        Initialize();
    }

    private void OnValidate()
    {
        ValidateReferences(true);
    }

    private bool Initialize()
    {
        if (initialized) return true;
        if (!ValidateReferences(true)) return false;

        for (int index = 0; index < slotViews.Length; index++)
        {
            int slot = index + 1;
            slotViews[index].button.onClick.AddListener(() => OnSlotClicked(slot));
        }

        closeButton.onClick.AddListener(Cancel);
        initialized = true;
        return true;
    }

    private bool ValidateReferences(bool logErrors)
    {
        bool valid = true;
        if (rootCanvasGroup == null) valid &= MissingReference(nameof(rootCanvasGroup), logErrors);
        if (titleTexts == null || titleTexts.Length == 0)
        {
            valid &= MissingReference(nameof(titleTexts), logErrors);
        }
        else
        {
            for (int index = 0; index < titleTexts.Length; index++)
            {
                if (titleTexts[index] == null)
                    valid &= MissingReference($"{nameof(titleTexts)}[{index}]", logErrors);
            }
        }

        if (slotViews == null || slotViews.Length != SaveSlotManager.SlotCount)
        {
            if (logErrors)
                Debug.LogError($"SaveSlotUI.{nameof(slotViews)} must contain exactly {SaveSlotManager.SlotCount} entries.", this);
            valid = false;
        }
        else
        {
            for (int index = 0; index < slotViews.Length; index++)
            {
                SlotView view = slotViews[index];
                if (view == null)
                {
                    valid &= MissingReference($"{nameof(slotViews)}[{index}]", logErrors);
                    continue;
                }

                if (view.button == null) valid &= MissingReference($"{nameof(slotViews)}[{index}].{nameof(view.button)}", logErrors);
                if (view.levelText == null) valid &= MissingReference($"{nameof(slotViews)}[{index}].{nameof(view.levelText)}", logErrors);
                if (view.dateText == null) valid &= MissingReference($"{nameof(slotViews)}[{index}].{nameof(view.dateText)}", logErrors);
                if (view.timeText == null) valid &= MissingReference($"{nameof(slotViews)}[{index}].{nameof(view.timeText)}", logErrors);
            }
        }

        if (closeButton == null) valid &= MissingReference(nameof(closeButton), logErrors);
        if (closeButtonText == null) valid &= MissingReference(nameof(closeButtonText), logErrors);
        return valid;
    }

    private bool MissingReference(string fieldName, bool logError)
    {
        if (logError)
            Debug.LogError($"SaveSlotUI prefab reference is missing: {fieldName}.", this);
        return false;
    }

    private void ConfigureNavigation()
    {
        var enabledButtons = new List<Button>(SaveSlotManager.SlotCount);
        for (int index = 0; index < slotViews.Length; index++)
        {
            Button button = slotViews[index].button;
            if (button.interactable) enabledButtons.Add(button);
            else
            {
                Navigation disabledNavigation = button.navigation;
                disabledNavigation.mode = Navigation.Mode.None;
                button.navigation = disabledNavigation;
            }
        }

        for (int index = 0; index < enabledButtons.Count; index++)
        {
            Navigation navigation = enabledButtons[index].navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = index == 0 ? closeButton : enabledButtons[index - 1];
            navigation.selectOnDown = index == enabledButtons.Count - 1 ? closeButton : enabledButtons[index + 1];
            navigation.selectOnLeft = null;
            navigation.selectOnRight = null;
            enabledButtons[index].navigation = navigation;
        }

        Navigation closeNavigation = closeButton.navigation;
        closeNavigation.mode = Navigation.Mode.Explicit;
        closeNavigation.selectOnUp = enabledButtons.Count > 0 ? enabledButtons[enabledButtons.Count - 1] : closeButton;
        closeNavigation.selectOnDown = enabledButtons.Count > 0 ? enabledButtons[0] : closeButton;
        closeNavigation.selectOnLeft = null;
        closeNavigation.selectOnRight = null;
        closeButton.navigation = closeNavigation;
    }

    private void OnSlotClicked(int slot)
    {
        SaveSlotSummary summary = summaries[slot - 1];
        if (mode == SaveSlotUIMode.Continue && (!summary.Exists || !summary.IsValid)) return;

        bool overwrite = summary.Exists &&
            (mode == SaveSlotUIMode.NewGame ||
             (mode == SaveSlotUIMode.Save && slot != SaveSlotManager.ActiveSlot));

        if (!overwrite)
        {
            Complete(slot);
            return;
        }

        rootCanvasGroup.interactable = false;
        string message = string.Format(
            GetText("TXT_SAVE_SLOT_OVERWRITE", "Overwrite slot {0}?"),
            slot);
        PopupUI.Instance.transform.SetAsLastSibling();
        PopupUI.Instance.selectPopup.transform.SetAsLastSibling();
        PopupUI.Instance.SetCanvas(rootCanvasGroup)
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
        rootCanvasGroup.interactable = true;
        slotViews[slot - 1].button.Select();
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
        if (gameObject.activeInHierarchy && rootCanvasGroup != null && rootCanvasGroup.interactable)
        {
            Cancel();
        }
    }

    private void Close()
    {
        rootCanvasGroup.interactable = false;
        rootCanvasGroup.blocksRaycasts = false;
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
        Button initialButton = GetInitialButton();
        initialButton.Select();
    }

    private Button GetInitialButton()
    {
        if (mode == SaveSlotUIMode.Save)
        {
            int activeSlot = SaveSlotManager.ActiveSlot;
            if (SaveSlotManager.IsValidSlot(activeSlot) && slotViews[activeSlot - 1].button.interactable)
                return slotViews[activeSlot - 1].button;
        }

        if (mode == SaveSlotUIMode.NewGame)
        {
            for (int index = 0; index < summaries.Length; index++)
            {
                if (!summaries[index].Exists) return slotViews[index].button;
            }
            return slotViews[0].button;
        }

        for (int index = 0; index < slotViews.Length; index++)
        {
            if (slotViews[index].button.interactable) return slotViews[index].button;
        }

        return closeButton;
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
}
