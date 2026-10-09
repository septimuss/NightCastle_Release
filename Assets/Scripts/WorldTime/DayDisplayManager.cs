using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using TMPro;

public class DayDisplayManager : MonoBehaviour
{
    public TMP_Text dayText;
    public float fadeTime;
    public float displayTime;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color alertColor = Color.red;

    private CanvasGroup canvas;
    private Coroutine coroutine;

    private void Awake()
    {
        if (TryGetComponent(out CanvasGroup _canvas))
        {
            canvas = _canvas;
            canvas.alpha = 0f;
        }
    }

    public void CheckDayChange()
    {
        WorldTime.WorldTime.Instance.WorldTimeDayChanged += CheckSchedule;
    }
    private void CheckSchedule(object sender, TimeSpan newTime)
    {
        DayDisplay();
    }
    public void DayDisplay()
    {
        if (SceneManager.GetActiveScene().name == "Inn")
        {
            return;
        }

        int days = WorldTime.WorldTime.Instance.currentTime.days;
        // 5, 10, 15일에만 경고색
        bool isAlertDay = (days == 5 || days == 10 || days == 15 || days == 20 || days == 25);
        dayText.color = isAlertDay ? alertColor : normalColor;
        dayText.text = "DAY " + days.ToString();
        coroutine = StartCoroutine(DayTextFadeIn());
    }
    public void DisplayClear()
    {
        if (coroutine != null)
        {
            StopCoroutine(coroutine);
        }
        dayText.text = "";
    }

    private void OnDestroy()
    {
        DisplayClear();
        if(WorldTime.WorldTime.Instance != null)
        {
            WorldTime.WorldTime.Instance.WorldTimeDayChanged -= CheckSchedule;
        }
    }
    IEnumerator DayTextFadeIn()
    {
        while (canvas.alpha < 1f)
        {
            canvas.alpha += Time.unscaledDeltaTime / fadeTime;
            if (canvas.alpha >= 1f) canvas.alpha = 1f;
            yield return null;
        }
        yield return new WaitForSeconds(displayTime);
        StartCoroutine(DayTextFadeOut());
    }
    IEnumerator DayTextFadeOut()
    {
        while (canvas.alpha > 0f)
        {
            canvas.alpha -= Time.unscaledDeltaTime / fadeTime;
            if (canvas.alpha <= 0f) canvas.alpha = 0f;
            yield return null;
        }
    }
}

