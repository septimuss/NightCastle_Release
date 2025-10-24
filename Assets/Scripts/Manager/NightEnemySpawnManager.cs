using System;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using Random = UnityEngine.Random;

namespace WorldTime
{
    public class NightEnemySpawnManager : MonoBehaviour
    {
        [Header("나이트 스판 타입 : 맵에 따라 다르게 할떄 사용. 기본값 1")]
        public int type;

        private List<Schedule> schedule;
        //private Dictionary<GameObject, EnemyController.DeadDelegate> spawnedEnemys = new Dictionary<GameObject, EnemyController.DeadDelegate>();

        // 나이트보스 소환 스위치
        public bool nightBossActive;

        private NightSpawn nightSpawn;


        private void Start()
        {
            // nightspawns에서 type이 같은 행렬을 모두 찾아서 Untildays값이 현재 날자보다 작거나 같은 것만 추린다.
            List<NightSpawn> _days = new List<NightSpawn>();
            List<NightSpawn> _types = Parser.Instance.nightSpawns.FindAll(x => x.nightSpawnType == type);
            foreach (var spawn in _types)
            {
                if(spawn.untilDays <= WorldTime.Instance.currentTime.days)
                {
                    _days.Add(spawn);
                }
            }
            // 그렇게 추려낸 _days 내에서 가장 day값이 높은 객체를 nightspawn에 대입.
            nightSpawn = _days.OrderByDescending(p => p.untilDays).First();
            nightBossActive = false;
            schedule = new List<Schedule>();
            WorldTime.Instance.WorldTimeChanged += CheckNight;
            WorldTime.Instance.WorldTimeChanged += CheckMorning;
            ScheduleStart();
        }

        private void OnDestroy()
        {
            if (WorldTime.Instance != null)
            {
                WorldTime.Instance.WorldTimeChanged -= CheckNight;
                WorldTime.Instance.WorldTimeChanged -= CheckMorning;
            }
            if (DataBase.Instance != null)
            {
                DataBase.Instance.nightBossActive = false;
            }
        }
        private void InitNightSpawn(ETimeZone _dummy)
        {
            nightBossActive = false;
            DataBase.Instance.nightBossActive = false;
        }

        public void CheckNight(object sender, TimeSpan newTime)
        {
            if (WorldTime.Instance.currentTime.timeZone == ETimeZone.midnight && WorldTime.Instance.currentTime.days > 1)
            {
                int result = Random.Range(nightSpawn.spawnRateMin, nightSpawn.spawnRateMax);
                if (result == 1)
                {
                    int count = 0;
                    foreach (Transform child in transform)
                    {
                        if (child.gameObject.activeInHierarchy)
                        {
                            count++;
                        }
                    }
                    if(count < 10)
                    {
                        CreateNightSpawn();
                    }
                }
            }
        }
        private void CheckMorning(object sender, TimeSpan newTime)
        {
            for (int i = 0; i < schedule.Count; ++i)
            {
                var test = schedule[i];
                if (test != null)
                {
                    if (test.Hour == newTime.Hours && test.Minute == newTime.Minutes)
                    {
                        test.Deleagate?.Invoke(test.TimeZone);
                    }
                }
            }
        }
        private void AddSchedule(int _hour, int _minute, ETimeZone _timezone, ScheduleDelegate _action)
        {
            Schedule _schedule = new Schedule(_hour, _minute, _timezone, _action);
            schedule.Add(_schedule);
        }
        private void ScheduleStart()
        {
            // 아침에 나이트스판을 초기화
            AddSchedule(WorldTimeConstants.MorningHour, 0, ETimeZone.revive, InitNightSpawn);
            // 이 스케쥴은 아침에 Night enemy가 사라지게 하는 역활
            AddSchedule(5, 59, ETimeZone.midnight, UnspawnEnemy);
        }
        public void CreateNightSpawn()
        {
            if (DataBase.Instance.playerController == null)
            {
                return;
            }
            Vector2 playerPos = DataBase.Instance.playerController.transform.position;
            float randomX = Random.Range(-nightSpawn.spawnRandomPosX, nightSpawn.spawnRandomPosX);
            float randomY = Random.Range(-nightSpawn.spawnRandomPosY, nightSpawn.spawnRandomPosY);
            Vector2 summonPos = new Vector2(playerPos.x + randomX, playerPos.y + randomY);
            string spawnName = "Baby_immotal";
            if (DataBase.Instance.activateImmotalKill)
            {
                spawnName = "Baby";
            }
            var enemy = ObjectPoolManager.instance.GetGo(spawnName, summonPos);
            enemy.transform.SetParent(transform, true);
        }

        public void CreateNightBoss()
        {
            if (DataBase.Instance.playerController == null)
            {
                return;
            }
            if (DataBase.Instance.defeatedBosses.ContainsKey("NightBoss"))
            {
                return;
            }
            Vector2 playerPos = DataBase.Instance.playerController.transform.position;
            Vector2 summonPos = new Vector2(playerPos.x, playerPos.y + 3f);
            string spawnName = "NightBoss_immotal";
            if (DataBase.Instance.activateImmotalKill)
            {
                spawnName = "NightBoss";
            }
            var enemy = ObjectPoolManager.instance.GetGo(spawnName, summonPos);
            enemy.transform.SetParent(transform, true);
            nightBossActive = true;
            DataBase.Instance.nightBossActive = true;
            DataBase.Instance.MeetNightKing();
        }

        public void UnspawnEnemy(ETimeZone _dummy)
        {
            EnemyController enemy;
            // 현재 GameObject의 자식 오브젝트들 순회
            foreach (Transform child in transform)
            {
                if (child.gameObject.activeInHierarchy)
                {
                    child.TryGetComponent(out enemy);
                    enemy.CleanUp();
                }
            }
        }
    }
}



