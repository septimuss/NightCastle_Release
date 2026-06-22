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
            TryGrantReviveEffect();
        }
        else if (DataBase.Instance.effectManager != null && DataBase.Instance.effectManager.HasEffect(EffectType.Revive))
        {
            // 이미 부활 효과가 있다면 UI 표시
            StartCoroutine(ShowReviveIconDelayed());
        }
        else
        {
            // 기존 세이브에서 hasReviveToday만 true로 남고 런타임 Effect가 사라진 경우를 복구한다.
            RestoreSavedReviveEffectIfNeeded();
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
        if (!CanCheckReviveGrant())
        {
            return;
        }

        // 시간 변경 이벤트는 날짜 증가 전에 먼저 호출될 수 있으므로, 정각 부여만 처리한다.
        // 날짜 증가 후의 재부여는 CheckWorldTimeDay에서 별도로 처리한다.
        if (WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours == grantHour)
        {
            TryGrantReviveEffect();
        }
    }

    private void CheckWorldTimeDay(object sender, TimeSpan newTime)
    {
        if (!CanCheckReviveGrant())
        {
            return;
        }

        // 날짜 변경 이벤트는 currentTime.days 증가 후 호출되므로,
        // 자연 시간 경과와 NextMorning 계열 모두 여기서 하루 1회 재지급을 보장한다.
        if (WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours >= grantHour)
        {
            TryGrantReviveEffect();
        }
    }

    private bool CanCheckReviveGrant()
    {
        return DataBase.Instance != null &&
               DataBase.Instance.activateRevive &&
               WorldTime.WorldTime.Instance != null;
    }

    private void TryGrantReviveEffect()
    {
        NormalizeSavedReviveStateBeforeGrant();
        DataBase.Instance.GrantReviveEffect();
    }

    private void NormalizeSavedReviveStateBeforeGrant()
    {
        if (DataBase.Instance == null || WorldTime.WorldTime.Instance == null)
        {
            return;
        }

        int currentDay = WorldTime.WorldTime.Instance.currentTime.days;
        bool hasRuntimeRevive = DataBase.Instance.effectManager != null &&
                                DataBase.Instance.effectManager.HasEffect(EffectType.Revive);

        if (DataBase.Instance.lastReviveDay != currentDay)
        {
            // 날짜가 바뀌었는데 세이브 값의 hasReviveToday가 true로 남아 있으면
            // GrantReviveEffect의 !hasReviveToday 조건을 계속 막으므로 새 날 지급 전 초기화한다.
            if (hasRuntimeRevive)
            {
                DataBase.Instance.effectManager.RemoveEffect(EffectType.Revive);
            }
            else
            {
                DataBase.Instance.hasReviveToday = false;
            }
        }
    }

    private void RestoreSavedReviveEffectIfNeeded()
    {
        if (DataBase.Instance == null || WorldTime.WorldTime.Instance == null || DataBase.Instance.effectManager == null)
        {
            return;
        }

        int currentDay = WorldTime.WorldTime.Instance.currentTime.days;
        bool hasRuntimeRevive = DataBase.Instance.effectManager.HasEffect(EffectType.Revive);

        // 세이브 데이터에는 오늘 부활 효과를 보유한 것으로 남아 있지만,
        // EffectManager의 런타임 리스트는 저장되지 않으므로 로드 후 비어 있을 수 있다.
        // 이 경우에만 같은 날 효과를 복구한다. 이미 사용한 경우는 hasReviveToday가 false라서 복구하지 않는다.
        if (DataBase.Instance.hasReviveToday &&
            DataBase.Instance.lastReviveDay == currentDay &&
            !hasRuntimeRevive)
        {
            DataBase.Instance.hasReviveToday = false;
            DataBase.Instance.lastReviveDay = -1;
            DataBase.Instance.GrantReviveEffect();
        }
    }
}
