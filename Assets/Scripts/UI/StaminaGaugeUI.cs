using UnityEngine;
using UnityEngine.UI;

public class StaminaGaugeUI : MonoBehaviour
{
    [SerializeField] private Image fillImage;
    [SerializeField] private Image backgroundImage;

    private float targetFillAmount = 0f;
    private float currentFillAmount = 0f;
    [SerializeField] private float lerpSpeed = 5f;

    private void Awake()
    {
        if (fillImage == null)
            fillImage = GetComponent<Image>();
    }

    private void Update()
    {
        // 부드러운 애니메이션으로 게이지 채움
        if (Mathf.Abs(currentFillAmount - targetFillAmount) > 0.01f)
        {
            currentFillAmount = Mathf.Lerp(currentFillAmount, targetFillAmount, lerpSpeed * Time.deltaTime);
            fillImage.fillAmount = currentFillAmount;
        }
        else
        {
            currentFillAmount = targetFillAmount;
            fillImage.fillAmount = currentFillAmount;
        }
    }

    public void SetFillAmount(float amount)
    {
        targetFillAmount = Mathf.Clamp01(amount); // 0~1 범위로 제한
    }

    public void SetFillAmountImmediate(float amount)
    {
        targetFillAmount = Mathf.Clamp01(amount);
        currentFillAmount = targetFillAmount;
        fillImage.fillAmount = currentFillAmount;
    }
}