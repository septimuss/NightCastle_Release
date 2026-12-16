using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ItemDisplay : MonoBehaviour
{
    public Image itemIcon;
    public TMP_Text itemName;
    public TMP_Text itemDesc;
    public Button closeBtn;
    [SerializeField] private float canvasFadeDuration = 0.2f;

    private CanvasGroup canvasGroup;
    private Coroutine fadeRoutine;
    private Coroutine closeEnableRoutine;

    private bool isOpen;
    private bool isClosing;

    Action mItemGetEndAction;

    private void Awake()
    {
        TryGetComponent(out canvasGroup);

        if (canvasGroup == null)
        {
            Debug.LogError("[ItemDisplay] CanvasGroup is missing.");
            enabled = false;
            return;
        }

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        closeBtn.gameObject.SetActive(false);
        closeBtn.onClick.RemoveListener(OnClose);
        closeBtn.onClick.AddListener(OnClose);
    }

    private void ResetItem()
    {
        itemIcon.sprite = null;
        itemName.text = "";
        if (itemDesc != null)
        {
            if (itemDesc.TryGetComponent(out InputGlyphText glyphText))
            {
                glyphText.Clear();
            }
            else
            {
                itemDesc.text = "";
            }
        }
    }

    public void ItemDisplaySetting(Sprite icon, string name, string desc, Action action = null)
    {
        StopRunningCoroutines();

        isOpen = true;
        isClosing = false;
        mItemGetEndAction = action;

        DataBase.Instance.PauseGame(true);
        InputManager.Instance.SwitchActionMap("UI");
        InGameUIManager.Instance.ToggleBox(true, true, 0f, 1f);

        itemIcon.sprite = icon;
        itemName.text = name;
        if (itemDesc != null)
        {
            InputGlyphText.AttachOrGet(itemDesc).SetTemplate(desc);
        }

        closeBtn.gameObject.SetActive(false);
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = true;

        fadeRoutine = StartCoroutine(CanvasFadeRoutine(true));
    }

    public void OnClose()
    {
        if (!isOpen || isClosing)
            return;

        isClosing = true;
        StopRunningCoroutines();

        canvasGroup.interactable = false;
        fadeRoutine = StartCoroutine(CanvasFadeRoutine(false));
    }

    private IEnumerator CloseButtonActiveRoutine()
    {
        yield return new WaitForSecondsRealtime(2f);

        if (!isOpen || isClosing)
            yield break;

        closeBtn.gameObject.SetActive(true);

        yield return new WaitForSecondsRealtime(0.5f);

        if (!isOpen || isClosing)
            yield break;

        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
        closeBtn.Select();
    }

    private IEnumerator CanvasFadeRoutine(bool enable)
    {
        float start = canvasGroup.alpha;
        float end = enable ? 1f : 0f;
        float t = 0f;

        while (t < canvasFadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / canvasFadeDuration);
            canvasGroup.alpha = Mathf.Lerp(start, end, p);
            yield return null;
        }

        canvasGroup.alpha = end;

        if (enable)
        {
            SoundManager.Instance.PlaySound2D("getUnique", 0f, false, SoundType.SFX);
            closeEnableRoutine = StartCoroutine(CloseButtonActiveRoutine());
        }
        else
        {
            isOpen = false;
            isClosing = false;

            ResetItem();
            closeBtn.gameObject.SetActive(false);
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            InGameUIManager.Instance.ToggleBox(false, true, 0f, 1f);
            InputManager.Instance.SwitchActionMap("Player");
            DataBase.Instance.PauseGame(false);

            Action endAction = mItemGetEndAction;
            mItemGetEndAction = null;
            endAction?.Invoke();
        }
    }

    private void StopRunningCoroutines()
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        if (closeEnableRoutine != null)
        {
            StopCoroutine(closeEnableRoutine);
            closeEnableRoutine = null;
        }
    }
}
