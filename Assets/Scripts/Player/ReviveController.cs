using System;
using System.Collections;
using UnityEngine;

public class ReviveController : MonoBehaviour
{
    [SerializeField] private int grantHour = 6; // 부활 효과를 부여할 시간 (기본 6시)
    private int currentHour;
    private bool reviveEventSubscribed;

    void Start()
    {
        if (DataBase.Instance.activateRevive)
        {
            ReviveStart();
        }
    }

    public void ReviveStart()
    {
        // 게임 시작 시 현재 시간이 부활 효과 부여 시간 이후이고,
        // 아직 오늘 부활 효과를 받지 않았다면 부여
        bool shouldGrantRevive = TimeCheck();
        if (shouldGrantRevive)
        {
            DataBase.Instance.GrantReviveEffect();
        }
        else if (DataBase.Instance.effectManager != null && DataBase.Instance.effectManager.HasEffect(EffectType.Revive))
        {
            // 이미 부활 효과가 있다면 UI 표시
            StartCoroutine(ShowReviveIconDelayed());
        }

        SubscribeWorldTimeEvents();
    }

    private void SubscribeWorldTimeEvents()
    {
        if (reviveEventSubscribed || WorldTime.WorldTime.Instance == null)
        {
            return;
        }

        WorldTime.WorldTime.Instance.WorldTimeHourChanged += CheckWorldTimeHour;
        WorldTime.WorldTime.Instance.WorldTimeDayChanged += CheckWorldTimeDay;
        reviveEventSubscribed = true;
    }

    private IEnumerator ShowReviveIconDelayed()
    {
        yield return new WaitUntil(() => InGameUIManager.Instance != null);
        InGameUIManager.Instance.ShowReviveIcon(true);
    }

    private void OnDestroy()
    {
        if (reviveEventSubscribed && WorldTime.WorldTime.Instance != null)
        {
            WorldTime.WorldTime.Instance.WorldTimeHourChanged -= CheckWorldTimeHour;
            WorldTime.WorldTime.Instance.WorldTimeDayChanged -= CheckWorldTimeDay;
            reviveEventSubscribed = false;
        }
    }

    private bool TimeCheck()
    {
        currentHour = WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours;
        int currentDay = WorldTime.WorldTime.Instance.currentTime.days;

        // 현재 시간이 부여 시간 이후이고, 오늘 아직 부활 효과를 받지 않았다면 true
        return currentHour >= grantHour &&
               !DataBase.Instance.hasReviveToday &&
               DataBase.Instance.lastReviveDay != currentDay;
    }

    private void CheckWorldTimeHour(object sender, TimeSpan newTime)
    {
        if (!DataBase.Instance.activateRevive || WorldTime.WorldTime.Instance == null)
        {
            return;
        }

        // 시간 변경 이벤트는 날짜 증가 전에 먼저 호출될 수 있으므로, 정각 부여만 처리한다.
        // 날짜 증가 후의 재부여는 CheckWorldTimeDay에서 별도로 처리한다.
        if (WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours == grantHour)
        {
            DataBase.Instance.GrantReviveEffect();
        }
    }

    private void CheckWorldTimeDay(object sender, TimeSpan newTime)
    {
        if (!DataBase.Instance.activateRevive || WorldTime.WorldTime.Instance == null)
        {
            return;
        }

        // 날짜 변경 이벤트는 currentTime.days 증가 후 호출되므로,
        // 자연 시간 경과와 NextMorning 계열 모두 여기서 하루 1회 재지급을 보장한다.
        if (WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours >= grantHour)
        {
            DataBase.Instance.GrantReviveEffect();
        }
    }
}
