using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DifficultySelectionUI : MonoBehaviour, ICancelHandler
{
    [SerializeField] private CanvasGroup rootCanvasGroup;
    [SerializeField] private TMP_Text[] titleTexts;
    [SerializeField] private Button[] difficultyButtons;
    [SerializeField] private TMP_Text[] difficultyTexts;
    [SerializeField] private TMP_Text currentText;
    [SerializeField] private TMP_Text saveNoticeText;
    [SerializeField] private Button cancelButton;
    [SerializeField] private TMP_Text cancelText;

    private CanvasGroup background;
    private bool backgroundInteractable;
    private bool backgroundRaycasts;
    private Action<GameDifficulty> onSelected;
    private Action onCancelled;
    private bool initialized;
    private bool isOpen;

    public static DifficultySelectionUI GetOrCreate(Component owner)
    {
        Canvas canvas = owner.GetComponentInParent<Canvas>();
        if (canvas == null) canvas = owner.GetComponentInChildren<Canvas>(true);
        if (canvas == null)
        {
            Debug.LogError("Difficulty selection requires a UI canvas.", owner);
            return null;
        }
        var existing = canvas.GetComponentInChildren<DifficultySelectionUI>(true);
        if (existing != null) return existing;
        var prefab = Resources.Load<DifficultySelectionUI>("Prefabs/UI/DifficultySelectionUI");
        if (prefab == null)
        {
            Debug.LogError("DifficultySelectionUI prefab is missing.", owner);
            return null;
        }
        var created = Instantiate(prefab, canvas.transform, false);
        created.name = prefab.name;
        created.gameObject.SetActive(false);
        return created;
    }

    public void Open(GameDifficulty current, CanvasGroup blockedCanvas,
        Action<GameDifficulty> selected, Action cancelled, bool showSaveNotice)
    {
        if (isOpen) return;
        Initialize();
        current = DifficultySettings.Normalize(current);
        onSelected = selected;
        onCancelled = cancelled;
        background = blockedCanvas;
        if (background != null)
        {
            backgroundInteractable = background.interactable;
            backgroundRaycasts = background.blocksRaycasts;
            background.interactable = false;
            background.blocksRaycasts = false;
        }
        foreach (TMP_Text title in titleTexts)
            title.text = Parser.Instance.FindStringByEnum("TXT_DIFFICULTY_SELECT");
        for (int i = 0; i < difficultyTexts.Length; i++)
            difficultyTexts[i].text = Parser.Instance.FindStringByEnum(
                DifficultySettings.NameKey(DifficultySettings.FromSelectionIndex(i)));
        currentText.text = string.Format(Parser.Instance.FindStringByEnum("TXT_DIFFICULTY_CURRENT"),
            Parser.Instance.FindStringByEnum(DifficultySettings.NameKey(current)));
        saveNoticeText.text = Parser.Instance.FindStringByEnum("TXT_DIFFICULTY_SAVE_NOTICE");
        saveNoticeText.gameObject.SetActive(showSaveNotice);
        cancelText.text = Parser.Instance.FindStringByEnum("BTN_CANCEL");
        rootCanvasGroup.ignoreParentGroups = true;
        rootCanvasGroup.alpha = 1f;
        rootCanvasGroup.interactable = true;
        rootCanvasGroup.blocksRaycasts = true;
        isOpen = true;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        InputManager.Instance.SwitchActionMap("UI");
        // Wait a frame to avoid consuming the submit that opened this screen.
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        StartCoroutine(SelectNextFrame(DifficultySettings.ToSelectionIndex(current)));
    }

    private IEnumerator SelectNextFrame(int index)
    {
        yield return null;
        if (isOpen) difficultyButtons[index].Select();
    }

    private void Initialize()
    {
        if (initialized) return;
        for (int i = 0; i < difficultyButtons.Length; i++)
        {
            int index = i;
            difficultyButtons[i].onClick.AddListener(() => SelectDifficulty(index));
            ConfigureButton(difficultyButtons[i], i == 0 ? cancelButton : difficultyButtons[i - 1],
                i == difficultyButtons.Length - 1 ? cancelButton : difficultyButtons[i + 1]);
        }
        cancelButton.onClick.AddListener(Cancel);
        ConfigureButton(cancelButton, difficultyButtons[difficultyButtons.Length - 1], difficultyButtons[0]);
        initialized = true;
    }

    private void ConfigureButton(Button button, Button up, Button down)
    {
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = up,
            selectOnDown = down,
        };
        // InputSystemUIInputModule sends Cancel to the selected object, not its parent.
        EventTrigger trigger = button.GetComponent<EventTrigger>();
        if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();
        var entry = new EventTrigger.Entry { eventID = EventTriggerType.Cancel };
        entry.callback.AddListener(OnCancel);
        trigger.triggers.Add(entry);
    }

    private void SelectDifficulty(int index)
    {
        if (!isOpen) return;
        var callback = onSelected;
        Close();
        callback?.Invoke(DifficultySettings.FromSelectionIndex(index));
    }

    public void OnCancel(BaseEventData eventData) => Cancel();

    private void Cancel()
    {
        if (!isOpen) return;
        var callback = onCancelled;
        Close();
        callback?.Invoke();
    }

    private void Close()
    {
        isOpen = false;
        StopAllCoroutines();
        rootCanvasGroup.interactable = false;
        rootCanvasGroup.blocksRaycasts = false;
        if (background != null)
        {
            background.interactable = backgroundInteractable;
            background.blocksRaycasts = backgroundRaycasts;
        }
        background = null;
        onSelected = null;
        onCancelled = null;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        gameObject.SetActive(false);
    }
}
