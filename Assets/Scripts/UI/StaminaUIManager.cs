using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StaminaUIManager : MonoBehaviour
{
    [SerializeField] private GameObject staminaGaugePrefab;
    [SerializeField] private Transform gaugeParent;
    [SerializeField] private float gaugeSpacing = 10f;

    private List<StaminaGaugeUI> staminaGauges = new List<StaminaGaugeUI>();
    private int currentMaxStaminaPoints = 0;

    private void Start()
    {
        // 스테미너 매니저가 생성될 때까지 대기
        StartCoroutine(WaitForStaminaManager());
    }
    private IEnumerator WaitForStaminaManager()
    {
        yield return new WaitUntil(() => DataBase.Instance.staminaManager != null);

        // 초기 스테미너 포인트에 맞춰 UI 생성
        UpdateMaxStaminaPoints(DataBase.Instance.staminaManager.maxStaminaPoints);
        UpdateStaminaDisplay();

        // 이벤트 구독
        DataBase.Instance.staminaManager.OnStaminaChanged += UpdateStaminaDisplay;
    }
    private void OnDestroy()
    {
        // 이벤트 구독 해제
        if (DataBase.Instance != null && DataBase.Instance.staminaManager != null)
        {
            DataBase.Instance.staminaManager.OnStaminaChanged -= UpdateStaminaDisplay;
        }
    }
    private void Update()
    {
        // 최대 스테미너 포인트 변화 체크
        if (DataBase.Instance.staminaManager != null &&
            DataBase.Instance.staminaManager.maxStaminaPoints != currentMaxStaminaPoints)
        {
            UpdateMaxStaminaPoints(DataBase.Instance.staminaManager.maxStaminaPoints);
        }
    }

    private void UpdateMaxStaminaPoints(int newMaxPoints)
    {
        currentMaxStaminaPoints = newMaxPoints;

        // 필요한 만큼 게이지 생성
        while (staminaGauges.Count < newMaxPoints)
        {
            CreateStaminaGauge();
        }

        // 초과하는 게이지 제거
        while (staminaGauges.Count > newMaxPoints)
        {
            RemoveStaminaGauge();
        }

        // 위치 재정렬
        ArrangeGauges();
    }

    private void CreateStaminaGauge()
    {
        GameObject newGauge = Instantiate(staminaGaugePrefab, gaugeParent);
        StaminaGaugeUI gaugeUI = newGauge.GetComponent<StaminaGaugeUI>();
        staminaGauges.Add(gaugeUI);
    }

    private void RemoveStaminaGauge()
    {
        if (staminaGauges.Count > 0)
        {
            int lastIndex = staminaGauges.Count - 1;
            StaminaGaugeUI lastGauge = staminaGauges[lastIndex];
            staminaGauges.RemoveAt(lastIndex);
            Destroy(lastGauge.gameObject);
        }
    }

    private void ArrangeGauges()
    {
        for (int i = 0; i < staminaGauges.Count; i++)
        {
            RectTransform rectTransform = staminaGauges[i].GetComponent<RectTransform>();
            rectTransform.anchoredPosition = new Vector2(i * gaugeSpacing, 0);
        }
    }

    private void UpdateStaminaDisplay()
    {
        if (DataBase.Instance.staminaManager == null) return;

        int currentGauge = DataBase.Instance.staminaManager.currentStaminaGauge;

        for (int i = 0; i < staminaGauges.Count; i++)
        {
            int gaugeForThisPoint = Mathf.Max(0, currentGauge - (i * 100));
            float fillAmount = Mathf.Clamp01(gaugeForThisPoint / 100f);

            staminaGauges[i].SetFillAmount(fillAmount);
        }
    }
}