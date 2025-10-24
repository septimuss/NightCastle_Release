using System.Collections;
using UnityEngine;

public class StaminaManager : MonoBehaviour
{
    [Header("스테미너 시스템")]
    public int maxStaminaPoints = 0; // 최대 스테미너 포인트 개수
    public int currentStaminaGauge = 0; // 현재 스테미너 게이지 (포인트 * 100)
    public float staminaRegenInterval = 0.05f; // 스테미너 리젠 간격
    public float staminaIntervalRatio = 0.75f; // 성좌석으로 인한 리젠 단축 비율

    private Coroutine staminaRegenCoroutine;
    private float staminaRegenInit;

    // UI 업데이트 이벤트
    public System.Action OnStaminaChanged;

    private void Start()
    {
        // 스테미너 리젠 시작
        SwitchStaminaRegen(true);
        // 스테미너 리젠 초기값 (계산용)
        staminaRegenInit = staminaRegenInterval;
    }

    private void OnDestroy()
    {
        if (staminaRegenCoroutine != null)
        {
            StopCoroutine(staminaRegenCoroutine);
        }
    }

    public void SwitchStaminaRegen(bool _active)
    {
        if (_active)
        {
            if (staminaRegenCoroutine != null)
            {
                StopCoroutine(staminaRegenCoroutine);
            }
            staminaRegenCoroutine = StartCoroutine(IRegenerateStaminaLoop());
        }
        else
        {
            if (staminaRegenCoroutine != null)
            {
                StopCoroutine(staminaRegenCoroutine);
                staminaRegenCoroutine = null;
            }
        }
    }

    private IEnumerator IRegenerateStaminaLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(staminaRegenInterval);

            if (currentStaminaGauge < maxStaminaPoints * 100)
            {
                currentStaminaGauge++;
                // 최대값 제한
                if (currentStaminaGauge > maxStaminaPoints * 100)
                {
                    currentStaminaGauge = maxStaminaPoints * 100;
                }

                // UI 업데이트 알림
                OnStaminaChanged?.Invoke();
            }
        }
    }

    public void StaminaRegenSetting()
    {
        if (DataBase.Instance.activateStaminaInterval)
        {
            float regen = staminaRegenInit * staminaIntervalRatio;
            SwitchStaminaRegen(false);
            staminaRegenInterval = regen;
            SwitchStaminaRegen(true);
        }
        else
        {
            SwitchStaminaRegen(false);
            staminaRegenInterval = staminaRegenInit;
            SwitchStaminaRegen(true);
        }
    }

    public bool EnoughStamina()
    {
        return currentStaminaGauge >= 100; // 스테미너 포인트 1개 = 게이지 100
    }

    public void ConsumeStamina(int staminaPoints)
    {
        int cost = staminaPoints * 100;
        currentStaminaGauge -= cost;
        if (currentStaminaGauge < 0)
        {
            currentStaminaGauge = 0;
        }

        // UI 업데이트 알림
        OnStaminaChanged?.Invoke();
    }

    public void AddMaxStaminaPoints(int points)
    {
        maxStaminaPoints += points;
        if (maxStaminaPoints < 1)
        {
            maxStaminaPoints = 1;
        }

        // UI 업데이트 알림
        OnStaminaChanged?.Invoke();
    }

    public int GetCurrentStaminaPoints()
    {
        return currentStaminaGauge / 100;
    }

    public int GetCurrentStaminaGaugeInPoint()
    {
        return currentStaminaGauge % 100;
    }

    public void SetStaminaData(int maxPoints, int currentGauge)
    {
        maxStaminaPoints = maxPoints;
        currentStaminaGauge = currentGauge;
        OnStaminaChanged?.Invoke();
    }

    public void EnableStaminaIntervalBoost()
    {
        StaminaRegenSetting();
    }
}