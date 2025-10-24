using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SaintPowerBar : MonoBehaviour
{
    public Image gauge;
    public float current;
    public float max;

    private void OnEnable()
    {
        current = DataBase.Instance.currentSoul;
        max = DataBase.Instance.maxSoul;
        gauge.fillAmount = current / max;
    }
}
