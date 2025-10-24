using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ObjectMover))]
public class TimeControlledMover : MonoBehaviour
{
    [Header("Active Range (Hours)")]
    [Tooltip("At this hour (inclusive) the mover goes to Target.")]
    [SerializeField] private int enableHour = 18;
    [Tooltip("At this hour (inclusive) the mover goes to Original.")]
    [SerializeField] private int disableHour = 6;

    [Header("Behavior")]
    [SerializeField] private bool initializeOnStart = true;

    [Header("Initial Sync Delay")]
    [Tooltip("초기 동기화를 늦추는 시간(초). 이 시간이 지난 뒤 SyncNow를 실행하고 월드타임 이벤트를 구독합니다.")]
    [SerializeField, Min(0f)] private float initDelaySeconds = 0.1f;

    [Tooltip("초기 지연에 언스케일드 시간을 사용할지 여부 (WaitForSecondsRealtime).")]
    [SerializeField] private bool initDelayUseUnscaledTime = true;

    private ObjectMover mover;
    private Coroutine initRoutine;
    private bool eventsSubscribed;

    private void Awake()
    {
        mover = GetComponent<ObjectMover>();
    }

    private void OnEnable()
    {
        // 초기 동기화 + 구독 관리
        if (initializeOnStart)
        {
            if (initDelaySeconds > 0f)
            {
                // 지연 후 초기 Sync + 구독
                initRoutine = StartCoroutine(InitAfterDelay());
            }
            else
            {
                // 즉시 초기 Sync + 구독
                SubscribeEvents();
                if (WorldTime.WorldTime.Instance != null)
                {
                    SyncNow(WorldTime.WorldTime.Instance.currentTime.timeSpan);
                }
            }
        }
        else
        {
            // 초기 동기화는 하지 않고 이벤트만 구독
            SubscribeEvents();
        }
    }

    private void OnDisable()
    {
        if (initRoutine != null)
        {
            StopCoroutine(initRoutine);
            initRoutine = null;
        }
        UnsubscribeEvents();
    }

    private IEnumerator InitAfterDelay()
    {
        if (initDelayUseUnscaledTime)
        {
            yield return new WaitForSecondsRealtime(initDelaySeconds);
        }
        else
        {
            yield return new WaitForSeconds(initDelaySeconds);
        }

        // 지연이 끝난 뒤에만 이벤트 구독 + 초기 Sync
        SubscribeEvents();
        if (WorldTime.WorldTime.Instance != null)
        {
            SyncNow(WorldTime.WorldTime.Instance.currentTime.timeSpan);
        }
        initRoutine = null;
    }

    private void SubscribeEvents()
    {
        if (eventsSubscribed) return;
        if (WorldTime.WorldTime.Instance != null)
        {
            WorldTime.WorldTime.Instance.WorldTimeHourChanged += OnHourChanged;
            eventsSubscribed = true;
        }
    }

    private void UnsubscribeEvents()
    {
        if (!eventsSubscribed) return;
        if (WorldTime.WorldTime.Instance != null)
        {
            WorldTime.WorldTime.Instance.WorldTimeHourChanged -= OnHourChanged;
        }
        eventsSubscribed = false;
    }

    private void OnHourChanged(object sender, TimeSpan newTime)
    {
        SyncNow(newTime);
    }

    private void SyncNow(TimeSpan time)
    {
        int h = Mathf.Clamp(time.Hours, 0, 23);
        bool inRange = IsInActiveRange(h);
        if (inRange) mover.ForceMoveToTarget();
        else mover.ForceMoveToOriginal();
    }

    private bool IsInActiveRange(int hour)
    {
        // Range [enableHour, disableHour). If enable > disable, it wraps overnight.
        if (enableHour == disableHour) return true; // always active
        if (enableHour < disableHour) return (hour >= enableHour && hour < disableHour);
        return (hour >= enableHour || hour < disableHour);
    }

    // Optional helpers to tweak at runtime
    public void SetHours(int enable, int disable)
    {
        enableHour = Mathf.Clamp(enable, 0, 23);
        disableHour = Mathf.Clamp(disable, 0, 23);
        if (WorldTime.WorldTime.Instance != null)
            SyncNow(WorldTime.WorldTime.Instance.currentTime.timeSpan);
    }

    public void SetInitDelay(float seconds, bool useUnscaled = true)
    {
        initDelaySeconds = Mathf.Max(0f, seconds);
        initDelayUseUnscaledTime = useUnscaled;
    }
}
