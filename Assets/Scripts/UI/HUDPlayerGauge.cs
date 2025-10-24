using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class HUDPlayerGauge : MonoBehaviour
{
    private Image gauge;
    public Image slowGauge;
    public GameObject soulMax;
    private float lerpSpeed = 0.05f;
    private float currentValue;
    private float maxValue;
    [SerializeField] public bool spGauge, hpGauge, soulGauge, staminaGauge;

    private void Awake()
    {
        if(TryGetComponent(out Image _image))
        {
            gauge = _image;
        }
    }

    void Update()
    {
        if(DataBase.Instance.playerController != null)
        {
            if (hpGauge)
            {
                currentValue = DataBase.Instance.statsManager.stats.currentHp;
                maxValue = DataBase.Instance.statsManager.stats.maxHp;
                gauge.fillAmount = currentValue / maxValue;
            }
            else if (spGauge)
            {
                currentValue = DataBase.Instance.statsManager.stats.currentSp;
                maxValue = DataBase.Instance.statsManager.stats.maxSp;
                gauge.fillAmount = currentValue / maxValue;
            }
            else if (soulGauge)
            {
                currentValue = DataBase.Instance.currentSoul;
                maxValue = DataBase.Instance.maxSoul;
                gauge.fillAmount = currentValue / maxValue;
                if(currentValue == maxValue && !soulMax.activeSelf)
                {
                    soulMax.SetActive(true);
                }
                else
                {
                    soulMax.SetActive(false);
                }
            }
            if(gauge.fillAmount != slowGauge.fillAmount)
            {
                slowGauge.fillAmount = Mathf.Lerp(slowGauge.fillAmount, gauge.fillAmount, lerpSpeed);
            }
        }
    }
}
