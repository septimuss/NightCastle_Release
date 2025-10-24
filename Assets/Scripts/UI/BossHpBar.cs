using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BossHpBar : MonoBehaviour
{
    public Image gauge;
    public Image slowGauge;
    public TextMeshProUGUI bossName;
    public CanvasGroup canvas;

    [HideInInspector] public float chp;
    [HideInInspector] public float mhp;

    private bool active;
    private float lerpSpeed = 0.05f;
    public void Start()
    {
        ToggleHpBar(false);
    }

    public void ToggleHpBar(bool _value)
    {
        if (_value)
        {
            canvas.alpha = 1f;
        }
        else
        {
            canvas.alpha = 0f;
        }
        active = _value;
    }

    private void Update()
    {
        if (active)
        {
            gauge.fillAmount = chp / mhp;
        }
        if (gauge.fillAmount != slowGauge.fillAmount)
        {
            slowGauge.fillAmount = Mathf.Lerp(slowGauge.fillAmount, gauge.fillAmount, lerpSpeed);
        }
    }
}
