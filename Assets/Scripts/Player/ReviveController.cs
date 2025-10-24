using System;
using System.Collections;
using UnityEngine;

public class ReviveController : MonoBehaviour
{
    [SerializeField] private int grantHour = 6; // 부활 효과를 부여할 시간 (기본 6시)
    private int currentHour;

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
        else if (DataBase.Instance.effectManager.HasEffect(EffectType.Revive))
        {
            // 이미 부활 효과가 있다면 UI 표시
            StartCoroutine(ShowReviveIconDelayed());
        }

        WorldTime.WorldTime.Instance.WorldTimeHourChanged += CheckWorldTime;
    }

    private IEnumerator ShowReviveIconDelayed()
    {
        yield return new WaitUntil(() => InGameUIManager.Instance != null);
        InGameUIManager.Instance.ShowReviveIcon(true);
    }
    private void OnDestroy()
    {
        if (WorldTime.WorldTime.Instance != null)
        {
            WorldTime.WorldTime.Instance.WorldTimeHourChanged -= CheckWorldTime;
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

    private void CheckWorldTime(object sender, TimeSpan newTime)
    {
        // 부활 효과 부여 시간이 되면 효과 부여
        if (WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours == grantHour)
        {
            DataBase.Instance.GrantReviveEffect();
        }
    }
}