using System.Collections;
using UnityEngine;
using TMPro;

public class NarrationController : MonoBehaviour
{
    public TMP_Text narrationText;
    public int firstStringId;
    public int maxValue;
    public float fadeTime;
    public float endDelay;
    public string moveSceneName;

    private string[] narrations;
    private CanvasGroup canvas;
    private int count = 0;

    private void Awake()
    {
        if (TryGetComponent(out CanvasGroup _canvas))
        {
            canvas = _canvas;
            canvas.alpha = 0f;
        }
    }

    private void Start()
    {
        narrations = new string[maxValue];
        GenerateNarrationID();
        StartNarration();
    }

    private void GenerateNarrationID()
    {
        for (int i = 0; i < maxValue; i++)
        {
            GetNarrationText(i);
        }
    }

    private void GetNarrationText(int _add)
    {
        foreach (var n in Parser.Instance.strings)
        {
            if (n.stringId == firstStringId + _add)
            {
                narrations[_add] = n.stringText;
            }
        }
    }

    private void StartNarration()
    {
        if (narrations == null || narrations.Length == 0)
        {
            StartCoroutine(CoMoveSceneAfterDelay());
            return;
        }

        narrationText.text = narrations[count];
        StartCoroutine(CoFadeIn(fadeTime));
    }

    private IEnumerator CoFadeIn(float duration)
    {
        while (canvas.alpha < 1f)
        {
            canvas.alpha += Time.deltaTime / duration;
            if (canvas.alpha >= 1f) canvas.alpha = 1f;
            yield return null;
        }

        StartCoroutine(CoFadeOut(duration));
    }

    private IEnumerator CoFadeOut(float duration)
    {
        while (canvas.alpha > 0f)
        {
            canvas.alpha -= Time.deltaTime / duration;
            if (canvas.alpha <= 0f) canvas.alpha = 0f;
            yield return null;
        }

        count++;
        if (count < maxValue)
        {
            narrationText.text = narrations[count];
            StartCoroutine(CoFadeIn(duration));
        }
        else
        {
            yield return StartCoroutine(CoMoveSceneAfterDelay());
        }
    }

    private IEnumerator CoMoveSceneAfterDelay()
    {
        yield return new WaitForSeconds(endDelay);
        LoadingSceneController.Instance.LoadScene(moveSceneName);
    }
}
