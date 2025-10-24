using System.Collections;
using UnityEngine;

public class HealingSpot : MonoBehaviour
{
    [SerializeField] private InteractionManager interactionManager;
    [Header("시간 설정")]
    [SerializeField] private int enableHour = 7;     // 활성화 시간
    [SerializeField] private int disableHour = 7;   // 비활성화 시간

    [Header("피드백")]
    [SerializeField] private string fxPrepabName; // 힐링 이펙트 (옵션)
    [SerializeField] private Transform fxNode; // fx붙일 노드
    [SerializeField] private GameObject activeIndicator; // 활성화 표시 오브젝트 (옵션)
    [SerializeField] private string sound;

    private bool wasUsedToday = false;

    private void Awake()
    {
        TryGetComponent(out interactionManager);
    }

    private void Start()
    {
        // 초기 상태 설정
        CheckTimeAndSetState();

        // InteractionManager 이벤트 구독
        if (interactionManager != null)
        {
            interactionManager.OnInteractionTriggered += OnInteractionTriggered;
        }

        // 시간 변화 이벤트 구독
        if (WorldTime.WorldTime.Instance != null)
        {
            WorldTime.WorldTime.Instance.WorldTimeHourChanged += OnHourChanged;
            WorldTime.WorldTime.Instance.WorldTimeDayChanged += OnDayChanged;
        }
    }

    private void OnDestroy()
    {
        // InteractionManager 이벤트 구독 해제
        if (interactionManager != null)
        {
            interactionManager.OnInteractionTriggered -= OnInteractionTriggered;
        }

        if (WorldTime.WorldTime.Instance != null)
        {
            WorldTime.WorldTime.Instance.WorldTimeHourChanged -= OnHourChanged;
            WorldTime.WorldTime.Instance.WorldTimeDayChanged -= OnDayChanged;
        }
    }

    private void OnInteractionTriggered()
    {
        if (!wasUsedToday)
        {
            ExecuteHealing();
        }
    }

    private void OnHourChanged(object sender, System.TimeSpan newTime)
    {
        CheckTimeAndSetState();
    }

    private void OnDayChanged(object sender, System.TimeSpan newTime)
    {
        // 새로운 날이 되면 사용 가능 상태로 초기화
        wasUsedToday = false;
        CheckTimeAndSetState();
    }

    private void CheckTimeAndSetState()
    {
        if (wasUsedToday)
        {
            SetInteractionEnabled(false);
            return;
        }

        int currentHour = WorldTime.WorldTime.Instance.currentTime.timeSpan.Hours;
        bool shouldBeActive = IsTimeInRange(currentHour);

        SetInteractionEnabled(shouldBeActive);
    }

    private bool IsTimeInRange(int currentHour)
    {
        if (enableHour < disableHour)
        {
            // 같은 날 내에서의 시간 범위 (예: 6시~22시)
            return currentHour >= enableHour && currentHour < disableHour;
        }
        else
        {
            // 날짜를 넘나드는 시간 범위 (예: 20시~6시)
            return currentHour >= enableHour || currentHour < disableHour;
        }
    }

    private void SetInteractionEnabled(bool enabled)
    {
        interactionManager.triggercollider.enabled = enabled;

        // 시각적 피드백
        if (activeIndicator != null)
        {
            activeIndicator.SetActive(enabled);
        }
    }

    private void ExecuteHealing()
    {
        // HP를 최대치까지 회복
        DataBase.Instance.FullHeal();

        // 오늘 사용했음을 표시
        wasUsedToday = true;

        // 인터렉션 비활성화
        SetInteractionEnabled(false);

        // 힐링 이펙트 재생
        if (fxPrepabName != null)
        {
            ObjectPoolManager.instance.GetGo(fxPrepabName, fxNode.position);
        }

        // 사운드 재생 (옵션)
        SoundManager.Instance.PlaySound2D(sound, 0f, false, SoundType.SFX);
    }
}