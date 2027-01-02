using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WorldTime
{
    public class Schedule
    {
        public int Hour;
        public int Minute;
        public ETimeZone TimeZone;
        public ScheduleDelegate Deleagate;

        public Schedule(int hour, int minute, ETimeZone timeZone, ScheduleDelegate deleagate)
        {
            this.Hour = hour;
            this.Minute = minute;
            this.TimeZone = timeZone;
            this.Deleagate = deleagate;
        }
    }
    public delegate void ScheduleDelegate(ETimeZone timeZone);
    public class WorldTime : Singleton<WorldTime>
    {
        public event EventHandler<TimeSpan> WorldTimeChanged;
        public event EventHandler<TimeSpan> WorldTimeHourChanged;
        public event EventHandler<TimeSpan> WorldTimeDayChanged;

        [SerializeField] private float dayLength; // 게임 내 하루 길이를 몇초로 정할 것인가? 
        [SerializeField] private int startHour; // 게임 시작 시간 
        [SerializeField] private int lastDay; // 게임 마지막 날자
        [SerializeField] private int demoDay; // 데모에서 플레이가능한 마지막 날자
        public CurrentTime currentTime = new CurrentTime();
        private bool timeStop; // 이 값이 true이면 addmin 루프가 종료된다.
        private bool timeCheck; // addmin 루프가 진행중인지를 체크한다.
        private Coroutine coroutine;

        private float minuteLength => dayLength / WorldTimeConstants.MinutesInDay;

        public void initWorldTIme()
        {
            // 월드타임 초기화
            currentTime = new CurrentTime();
            timeCheck = false;
            timeStop = true;
        }
        public void StartWorldTime()
        {
            // 월드타임을 시작하려면 이 함수를 외부에서 실행해야한다.

            timeStop = false;
            if (!timeCheck)
            {
                coroutine = StartCoroutine(AddMinute());
            }
        }
        public void TimeStop()
        {
            // 현재 실행 중인 시간 루프와 실행 상태를 함께 정지한다.
            timeStop = true;
            if (coroutine != null)
            {
                StopCoroutine(coroutine);
                coroutine = null;
            }
            timeCheck = false;
        }
        public bool TimeCheck()
        {
            return timeCheck;
        }
        public void NextMorning()
        {
            // [변경됨] 1. 날짜를 먼저 증가시킵니다.
            currentTime.days++;

            // [변경됨] 2. 증가된 날짜(currentTime.days)를 기준으로 업적 달성 여부를 체크합니다.
            if (SteamAchievementManager.I != null)
            {
                // 메서드 이름을 위에서 변경한 이름(CheckDoomsdayAchievement)으로 호출
                SteamAchievementManager.I.CheckDoomsdayAchievement(currentTime.days);
            }

            currentTime.timeSpan = TimeSpan.FromHours(startHour);
            currentTime.cumulateMins = 0;
            TimezoneSetting();
            WorldTimeDayChanged?.Invoke(this, currentTime.timeSpan);
        }
        public bool LastdayCheck()
        {
            if (currentTime.days == lastDay)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
        // 자연 시간 경과와 숙박이 같은 제한일 및 데모 우선순위를 사용한다.
        public bool TryEndExpiredPeriod(bool skipFieldSequence = false)
        {
            if (currentTime.days > demoDay && DataBase.Instance.demo)
            {
                DataBase.Instance.DemoEnd(skipFieldSequence);
                return true;
            }
            if (currentTime.days > lastDay)
            {
                DataBase.Instance.LastDay(skipFieldSequence);
                return true;
            }
            return false;
        }

        public void TimezoneSetting()
        {
            if (currentTime.timeSpan.Hours >= WorldTimeConstants.MorningHour && currentTime.timeSpan.Hours < WorldTimeConstants.DaybreakHour)
            {
                currentTime.timeZone = ETimeZone.morning;
            }
            else if (currentTime.timeSpan.Hours >= WorldTimeConstants.DaybreakHour && currentTime.timeSpan.Hours < WorldTimeConstants.NoonHour)
            {
                currentTime.timeZone = ETimeZone.daybreak;
            }
            else if (currentTime.timeSpan.Hours >= WorldTimeConstants.NoonHour && currentTime.timeSpan.Hours < WorldTimeConstants.AfternoonHour)
            {
                currentTime.timeZone = ETimeZone.noon;
            }
            else if (currentTime.timeSpan.Hours >= WorldTimeConstants.AfternoonHour && currentTime.timeSpan.Hours < WorldTimeConstants.EveningHour)
            {
                currentTime.timeZone = ETimeZone.afternoon;
            }
            else if (currentTime.timeSpan.Hours >= WorldTimeConstants.EveningHour && currentTime.timeSpan.Hours < WorldTimeConstants.NightHour)
            {
                currentTime.timeZone = ETimeZone.evening;
            }
            else if (currentTime.timeSpan.Hours >= WorldTimeConstants.NightHour && currentTime.timeSpan.Hours < 24)
            {
                currentTime.timeZone = ETimeZone.night;
            }
            else
            {
                currentTime.timeZone = ETimeZone.midnight;
            }
        }

        private IEnumerator AddMinute()
        {
            timeCheck = true;
            while (LoadingSceneController.ProtectArrival) yield return null;
            int _oldHour = currentTime.timeSpan.Hours;
            ETimeZone _oldTimezone = currentTime.timeZone;
            currentTime.timeSpan += TimeSpan.FromMinutes(1);
            TimezoneSetting();
            if (currentTime.timeSpan.Hours != _oldHour)
            {
                WorldTimeHourChanged?.Invoke(this, currentTime.timeSpan);
            }
            WorldTimeChanged?.Invoke(this, currentTime.timeSpan);
            yield return new WaitForSeconds(minuteLength);
            while (LoadingSceneController.ProtectArrival) yield return null;
            currentTime.cumulateMins++;
            if (_oldTimezone != currentTime.timeZone && currentTime.timeZone == ETimeZone.morning)
            {
                currentTime.days++;
                currentTime.cumulateMins = 0;
                WorldTimeDayChanged?.Invoke(this, currentTime.timeSpan);
            }
            if (TryEndExpiredPeriod())
            {
                yield break;
            }
            if (!timeStop)
            {
                coroutine = StartCoroutine(AddMinute());
            }
            else
            {
                timeCheck = false;
            }
        }
    }
}
