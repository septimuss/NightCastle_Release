using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering; // used to access the volume component
using UnityEngine.Events;
using System;

namespace WorldTime
{
    public class WorldVolume : MonoBehaviour
    {
        public Volume ppv; // Post Processing Volume 객체
        [SerializeField] public int weightAdjustment = 1; // weight값 변화 속도. 클수록 느리게 변함.
        [SerializeField] public float changeDelay = 0.5f; // 코루틴에서 대기시간

        private Dictionary<int, UnityEvent> hourlyActions = new Dictionary<int, UnityEvent>();

        private void Awake()
        {
            if(ppv == null)
            {
                if(TryGetComponent(out Volume _volume))
                {
                    ppv = _volume;
                }
            }
        }

        private void Start()
        {
            // 씬이 처음 로드될때 weight를 조정
            SetCurrentVolume();

            AddHourlyAction(WorldTimeConstants.MorningHour, new UnityEvent());
            hourlyActions[WorldTimeConstants.MorningHour].AddListener(() => ChangeVolume(WorldTimeConstants.MorningWeight, true));

            AddHourlyAction(WorldTimeConstants.DaybreakHour, new UnityEvent());
            hourlyActions[WorldTimeConstants.DaybreakHour].AddListener(() => ChangeVolume(WorldTimeConstants.DaybreakWeight, true));

            AddHourlyAction(WorldTimeConstants.NoonHour, new UnityEvent());
            hourlyActions[WorldTimeConstants.NoonHour].AddListener(() => ChangeVolume(WorldTimeConstants.NoonWeight, true));

            AddHourlyAction(WorldTimeConstants.AfternoonHour, new UnityEvent());
            hourlyActions[WorldTimeConstants.AfternoonHour].AddListener(() => ChangeVolume(WorldTimeConstants.AfternoonWeight, false));

            AddHourlyAction(WorldTimeConstants.EveningHour, new UnityEvent());
            hourlyActions[WorldTimeConstants.EveningHour].AddListener(() => ChangeVolume(WorldTimeConstants.EveningWeight, false));

            AddHourlyAction(WorldTimeConstants.NightHour, new UnityEvent());
            hourlyActions[WorldTimeConstants.NightHour].AddListener(() => ChangeVolume(WorldTimeConstants.NightWeight, false));

            AddHourlyAction(WorldTimeConstants.MidnightHour, new UnityEvent());
            hourlyActions[WorldTimeConstants.MidnightHour].AddListener(() => ChangeVolume(WorldTimeConstants.MidnightWeight, false));

            WorldTime.Instance.WorldTimeHourChanged += CheckSchedule;
        }
        private void OnDestroy()
        {
            // 구독 해제 (메모리 누수 방지)
            if (WorldTime.Instance != null)
            {
                WorldTime.Instance.WorldTimeHourChanged -= CheckSchedule;
            }
        }

        // 시간을 강제로 변경하는 경우, 해당 함수로 현재 시간을 참조해서 weight를 조정한다.
        private void SetCurrentVolume()
        {
            float _weight;
            switch (WorldTime.Instance.currentTime.timeZone)
            {
                case ETimeZone.morning:
                    _weight = WorldTimeConstants.MorningWeight;
                    ppv.weight = _weight;
                    break;
                case ETimeZone.daybreak:
                    _weight = WorldTimeConstants.DaybreakWeight;
                    ppv.weight = _weight;
                    break;
                case ETimeZone.noon:
                    _weight = WorldTimeConstants.NoonWeight;
                    ppv.weight = _weight;
                    break;
                case ETimeZone.afternoon:
                    _weight = WorldTimeConstants.AfternoonWeight;
                    ppv.weight = _weight;
                    break;
                case ETimeZone.evening:
                    _weight = WorldTimeConstants.EveningWeight;
                    ppv.weight = _weight;
                    break;
                case ETimeZone.night:
                    _weight = WorldTimeConstants.NightWeight;
                    ppv.weight = _weight;
                    break;
                default:
                    _weight = WorldTimeConstants.MidnightWeight;
                    ppv.weight = _weight;
                    break;
            }
            DaynightManager.Instance.SaveWorldVolume(_weight);
        }

        private void CheckSchedule(object sender, TimeSpan newTime)
        {
            // 새 시간의 Hour가 딕셔너리에 있는지 확인
            if (hourlyActions.ContainsKey(newTime.Hours))
            {
                // 해당 시간의 액션을 실행
                hourlyActions[newTime.Hours]?.Invoke();
            }
        }

        // 시간별 액션을 추가하는 메서드
        public void AddHourlyAction(int hour, UnityEvent action)
        {
            if (!hourlyActions.ContainsKey(hour))
            {
                hourlyActions.Add(hour, action);
            }
        }

        // decrease = true면 weight를 감소시키고, decrease = false면 weight를 증가시킨다.
        public void ChangeVolume(float targetWeight, bool decrease)
        {
            StartCoroutine(ChangeWeight(targetWeight, decrease));
        }

        IEnumerator ChangeWeight(float _target, bool _decrease)
        {
            float _weight;
            _weight = ppv.weight;
            if (_decrease)
            {
                while (true)
                {
                    _weight -= Time.deltaTime / weightAdjustment;
                    ppv.weight = _weight;
                    DaynightManager.Instance.SaveWorldVolume(_weight);
                    yield return new WaitForSeconds(changeDelay);
                    if (_weight <= _target)
                    {
                        break;
                    }
                    yield return null;
                }
            }
            else
            {
                while (true)
                {
                    _weight += Time.deltaTime / weightAdjustment;
                    ppv.weight = _weight;
                    DaynightManager.Instance.SaveWorldVolume(_weight);
                    yield return new WaitForSeconds(changeDelay);
                    if (_weight >= _target)
                    {
                        break;
                    }
                    yield return null;
                }
            }
        }
    }
}


