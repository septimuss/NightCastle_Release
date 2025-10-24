using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MagicCastingGauge : MonoBehaviour
{
    public Image gauge;
    public float current;
    public float max;

    [SerializeField] public PlayerController controller;
    [SerializeField] public RectTransform canvas;

    private void OnEnable()
    {
        if (controller != null)
        {
            if (controller.transform.localScale.x == -1f)
            {
                canvas.localScale = new Vector3(-1f, 1f, 1f);
            }
            else
            {
                canvas.localScale = new Vector3(1f, 1f, 1f);
            }
            current = controller.currentCastTime;
            max = controller.castTime;
            gauge.fillAmount = current / max;
        }
    }

    private void FixedUpdate()
    {
        if (this.gameObject.activeInHierarchy)
        {
            current = controller.currentCastTime;
            gauge.fillAmount = current / max;
        }
    }
}
