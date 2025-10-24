using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Asset.Scripts.Manager;
using UnityEngine.UI;

public class GameoverUI : MonoBehaviour
{
    bool inputable;
    public CanvasGroup canvas;
    public Button button;
    private void Awake()
    {
        if (TryGetComponent(out CanvasGroup _canvas))
        {
            canvas = _canvas;
            canvas.alpha = 0f;
        }
    }
    void Start()
    {
        inputable = false;
        StartCoroutine(CoFadeIn(2f, Inputable));
    }
    private void Inputable()
    {
        inputable = true;
        button.Select();
    }
    IEnumerator CoFadeIn(float fadeOutTime, System.Action nextEvent = null)
    {
        while (canvas.alpha < 1f)
        {
            canvas.alpha += Time.unscaledDeltaTime / fadeOutTime;
            if (canvas.alpha >= 1f) canvas.alpha = 1f;
            yield return null;
        }
        if (nextEvent != null) nextEvent();
    }
    IEnumerator CoFadeOut(float fadeOutTime, System.Action nextEvent = null)
    {
        while (canvas.alpha > 0f)
        {
            canvas.alpha -= Time.unscaledDeltaTime / fadeOutTime;
            if (canvas.alpha <= 0f) canvas.alpha = 0f;
            yield return null;
        }
        if (nextEvent != null) nextEvent();
        GameStateManager.Instance.activeState.SwitchState();
    }

    public void OutGameover()
    {
        if (inputable)
        {
            inputable = false;
            StartCoroutine(CoFadeOut(2f));
        }
    }
}
