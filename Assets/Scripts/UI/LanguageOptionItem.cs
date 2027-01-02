using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public readonly struct LanguageEntry
{
    public readonly string Code;
    public readonly string NativeName;

    public LanguageEntry(string code, string nativeName)
    {
        Code = code ?? string.Empty;
        NativeName = nativeName ?? string.Empty;
    }
}

public class LanguageOptionItem : MonoBehaviour,
    ISelectHandler,
    IDeselectHandler,
    IPointerEnterHandler,
    IPointerClickHandler,
    ISubmitHandler,
    ICancelHandler
{
    private static readonly Color DefaultTextColor = Color.white;
    private static readonly Color FocusedTextColor = Color.white;
    private static readonly Color CurrentLanguageTextColor = new Color32(235, 198, 106, 255);

    [Header("References")]
    [SerializeField] private Button button;
    [SerializeField] private Image frameImage;
    [SerializeField] private GameObject cursorIcon;
    [SerializeField] private TMP_Text label;

    [Header("Visual States")]
    [SerializeField] private Sprite normalFrameSprite;
    [SerializeField] private Sprite focusedFrameSprite;
    [SerializeField] private Color normalFrameColor = Color.white;
    [SerializeField] private Color focusedFrameColor = Color.white;

    private string languageCode;
    private Action<string> onSubmitCallback;
    private Action<LanguageOptionItem> onFocusedCallback;
    private Action onCancelCallback;
    private bool isFocused;
    private bool isCurrentLanguage;

    public string LanguageCode => languageCode;
    public Button Button => button;
    public TMP_Text Label => label;
    public bool IsFocused => isFocused;
    public bool IsCurrentLanguage => isCurrentLanguage;

    private void Awake()
    {
        EnsureReferences();
    }

    public void Setup(
        string code,
        string nativeName,
        Action<string> onSubmit,
        Action<LanguageOptionItem> onFocused)
    {
        Setup(code, nativeName, onSubmit, onFocused, null);
    }

    public void Setup(
        string code,
        string nativeName,
        Action<string> onSubmit,
        Action<LanguageOptionItem> onFocused,
        Action onCancel)
    {
        EnsureReferences();

        languageCode = code ?? string.Empty;
        onSubmitCallback = onSubmit;
        onFocusedCallback = onFocused;
        onCancelCallback = onCancel;

        if (label != null)
        {
            label.text = nativeName ?? string.Empty;
            FontManager.ApplyFontTo(label, useLanguageNamesFont: true);
        }

        SetState(false, false);
    }

    public void SetState(bool focused, bool currentLanguage)
    {
        EnsureReferences();

        isFocused = focused;
        isCurrentLanguage = currentLanguage;

        if (frameImage != null)
        {
            if (focused && focusedFrameSprite != null)
            {
                frameImage.sprite = focusedFrameSprite;
                frameImage.color = focusedFrameColor;
            }
            else if (normalFrameSprite != null)
            {
                frameImage.sprite = normalFrameSprite;
                frameImage.color = normalFrameColor;
            }
            else
            {
                frameImage.color = focused ? focusedFrameColor : normalFrameColor;
            }
        }

        if (cursorIcon != null && cursorIcon.activeSelf != focused)
        {
            cursorIcon.SetActive(focused);
        }

        if (label != null)
        {
            if (focused)
            {
                label.color = FocusedTextColor;
            }
            else if (currentLanguage)
            {
                label.color = CurrentLanguageTextColor;
            }
            else
            {
                label.color = DefaultTextColor;
            }
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        onFocusedCallback?.Invoke(this);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        if (isFocused)
        {
            SetState(false, isCurrentLanguage);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && button.IsInteractable())
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != gameObject)
            {
                EventSystem.current.SetSelectedGameObject(gameObject);
            }
            else
            {
                onFocusedCallback?.Invoke(this);
            }
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        if (button != null && !button.IsInteractable())
        {
            return;
        }

        Submit();
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (button != null && !button.IsInteractable())
        {
            return;
        }

        Submit();
    }

    public void OnCancel(BaseEventData eventData)
    {
        onCancelCallback?.Invoke();
    }

    private void Submit()
    {
        onSubmitCallback?.Invoke(languageCode);
    }

    private void EnsureReferences()
    {
        if (button == null)
        {
            button = GetComponent<Button>();
        }

        if (frameImage == null)
        {
            Transform frameTr = transform.Find("Frame");
            if (frameTr != null)
            {
                frameImage = frameTr.GetComponent<Image>();
            }
            else
            {
                frameImage = GetComponent<Image>();
            }
        }

        if (normalFrameSprite == null && frameImage != null)
        {
            normalFrameSprite = frameImage.sprite;
        }

        if (cursorIcon == null)
        {
            Transform cursorTr = transform.Find("CursorIcon");
            if (cursorTr != null)
            {
                cursorIcon = cursorTr.gameObject;
            }
        }

        if (label == null)
        {
            Transform labelTr = transform.Find("Label");
            if (labelTr != null)
            {
                label = labelTr.GetComponent<TMP_Text>();
            }
            else
            {
                label = GetComponentInChildren<TMP_Text>(true);
            }
        }
    }
}
