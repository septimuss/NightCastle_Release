using UnityEngine;
using UnityEngine.UI;

public class HUDGaugeExpand : MonoBehaviour
{
    [Header("게이지 타입")]
    [SerializeField] private bool isHpGauge;
    [SerializeField] private bool isSpGauge;

    [Header("3분할 이미지")]
    [SerializeField] private Image leftImage;    // 왼쪽 끝
    [SerializeField] private Image middleImage;  // 가운데 (확장되는 부분)
    [SerializeField] private Image rightImage;   // 오른쪽 끝

    [Header("게이지 채우기")]
    [SerializeField] private Image fillGauge;    // 실제 체력/SP 표시
    [SerializeField] private Image slowGauge;    // 서서히 감소하는 게이지

    [Header("설정")]
    [SerializeField] private float baseWidth = 200f;     // (선택) 기본 너비
    [SerializeField] private float expandPerItem = 20f;  // 아이템 당 확장 너비
    [SerializeField] private float lerpSpeed = 0.05f;

    private int currentBodyItemCount = -1; // 초기 비교 회피 위해 -1
    private float currentValue;
    private float maxValue;

    // === 캐시: '초기 기준값' ===
    private float middleBaseWidth;
    private float rightBaseX;
    private float fillBaseWidth;
    private float slowBaseWidth;

    private void Awake()
    {
        if (middleImage != null)
            middleBaseWidth = middleImage.rectTransform.sizeDelta.x;

        if (rightImage != null)
            rightBaseX = rightImage.rectTransform.anchoredPosition.x;

        if (fillGauge != null)
            fillBaseWidth = fillGauge.rectTransform.sizeDelta.x;

        if (slowGauge != null)
            slowBaseWidth = slowGauge.rectTransform.sizeDelta.x;

        // 원한다면 baseWidth를 강제 기준으로 사용:
        // if (baseWidth > 0f && middleImage != null) middleBaseWidth = baseWidth;
        // if (baseWidth > 0f && fillGauge   != null) fillBaseWidth   = baseWidth;
        // if (baseWidth > 0f && slowGauge   != null) slowBaseWidth   = baseWidth;
    }

    void Update()
    {
        if (DataBase.Instance.playerController == null) return;

        // 현재 값 업데이트
        if (isHpGauge)
        {
            currentValue = DataBase.Instance.statsManager.stats.currentHp;
            maxValue = DataBase.Instance.statsManager.stats.maxHp;
            UpdateGaugeSize(GetHpBodyItemCount());
        }
        else if (isSpGauge)
        {
            currentValue = DataBase.Instance.statsManager.stats.currentSp;
            maxValue = DataBase.Instance.statsManager.stats.maxSp;
            UpdateGaugeSize(GetSpBodyItemCount());
        }

        // 게이지 채우기 업데이트
        if (fillGauge != null && maxValue > 0f)
        {
            fillGauge.fillAmount = currentValue / maxValue;
        }

        // 슬로우 게이지 업데이트 (프레임 의존 완화하려면 Time.deltaTime 반영 고려)
        if (slowGauge != null && fillGauge != null)
        {
            if (!Mathf.Approximately(slowGauge.fillAmount, fillGauge.fillAmount))
            {
                slowGauge.fillAmount = Mathf.Lerp(
                    slowGauge.fillAmount,
                    fillGauge.fillAmount,
                    lerpSpeed
                );
            }
        }
    }

    private void UpdateGaugeSize(int bodyItemCount)
    {
        bodyItemCount = Mathf.Max(0, bodyItemCount);
        if (currentBodyItemCount == bodyItemCount) return;
        currentBodyItemCount = bodyItemCount;

        float expandWidth = expandPerItem * bodyItemCount;

        // 가운데 이미지: 절대값으로 설정
        if (middleImage != null)
        {
            var rt = middleImage.rectTransform;
            var sd = rt.sizeDelta;
            rt.sizeDelta = new Vector2(middleBaseWidth + expandWidth, sd.y);
        }

        // 오른쪽 이미지: 기준 X에서 절대 오프셋
        if (rightImage != null)
        {
            var rt = rightImage.rectTransform;
            var pos = rt.anchoredPosition;
            rt.anchoredPosition = new Vector2(rightBaseX + expandWidth, pos.y);
        }

        // 게이지 폭: 절대값으로 설정
        if (fillGauge != null)
        {
            var rt = fillGauge.rectTransform;
            var sd = rt.sizeDelta;
            rt.sizeDelta = new Vector2(fillBaseWidth + expandWidth, sd.y);
        }

        if (slowGauge != null)
        {
            var rt = slowGauge.rectTransform;
            var sd = rt.sizeDelta;
            rt.sizeDelta = new Vector2(slowBaseWidth + expandWidth, sd.y);
        }
    }

    private int GetHpBodyItemCount()
    {
        DataBase.Instance.bodyItemCounts.TryGetValue(20, out int count);
        return count;
    }

    private int GetSpBodyItemCount()
    {
        DataBase.Instance.bodyItemCounts.TryGetValue(21, out int count);
        return count;
    }
}
