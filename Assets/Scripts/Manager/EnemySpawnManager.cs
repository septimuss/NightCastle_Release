using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using static UnityEngine.EventSystems.EventTrigger;

namespace WorldTime
{
    [Serializable]
    public class Spawn
    {
        [HideInInspector] public int roomid;
        [HideInInspector] public bool spawnStatus;

        public bool rotation;                 // 기존 좌우 반전용 (유지)
        public GameObject enemyPrefab;
        [HideInInspector] public string enemyPrefabName;
        public Transform enemyTransform;

        // NEW: 직관적인 각도 입력(2D면 보통 Z축만 쓰면 충분)
        public bool useEulerZ = true;
        [Range(-360f, 360f)]
        public float spawnRotationZ = 0f;

        // 필드값 변경 시 자동으로 name 동기화하는 메서드
        public void SyncPrefabName()
        {
            if (enemyPrefab != null && (string.IsNullOrEmpty(enemyPrefabName) || enemyPrefabName != enemyPrefab.name))
            {
                enemyPrefabName = enemyPrefab.name;
            }
        }
        // 스폰용 회전값 (없으면 null 반환)
        public Quaternion? GetSpawnRotationNullable()
        {
            return useEulerZ ? Quaternion.Euler(0f, 0f, spawnRotationZ) : (Quaternion?)null;
        }
    }

    [Serializable]
    public class TimeZoneSchedule
    {
        public ETimeZone timeZone;
        public int startHour;
        public int startMinute;
        public int endHour;
        public int endMinute;

        public TimeZoneSchedule(ETimeZone zone, int sHour, int sMin, int eHour, int eMin)
        {
            timeZone = zone;
            startHour = sHour;
            startMinute = sMin;
            endHour = eHour;
            endMinute = eMin;
        }
    }

    public class EnemySpawnManager : MonoBehaviour
    {
        private List<Spawn> allSpawns;
        private List<Schedule> schedule;
        private Dictionary<GameObject, EnemyController.DeadDelegate> spawnedEnemys = new Dictionary<GameObject, EnemyController.DeadDelegate>();
        private Dictionary<ETimeZone, TimeZoneSchedule> timeZoneSchedules = new Dictionary<ETimeZone, TimeZoneSchedule>();
        private CurrentTime currentTime;


        private void Awake()
        {
            allSpawns = new List<Spawn>();
            schedule = new List<Schedule>();
        }
        private void Start()
        {
            FindSpawns();
            ScheduleStart();
            currentTime = WorldTime.Instance.currentTime;
            WorldTime.Instance.WorldTimeChanged += CheckSchedule;
            RoomManager.Instance.RoomChanged += RespawnEnemyInRoom;
        }
        public void ReviveAllEnemys(ETimeZone _dummy)
        {
            foreach (Spawn spawn in allSpawns)
            {
                spawn.spawnStatus = true;
            }
        }
        public void FindSpawns()
        {
            var obj = FindObjectsByType<EnemySpawn>(FindObjectsSortMode.None);
            foreach (EnemySpawn respawnEnemy in obj)
            {
                foreach (Spawn spawn in respawnEnemy.spawnList)
                {
                    spawn.spawnStatus = true;
                    // enemyPrefabName이 비어있다면 GameObject에서 name 추출
                    if (string.IsNullOrEmpty(spawn.enemyPrefabName) && spawn.enemyPrefab != null)
                    {
                        spawn.enemyPrefabName = spawn.enemyPrefab.name;
                    }
                    allSpawns.Add(spawn);
                }
            }
        }

        public void SpawnEnemy(ETimeZone _timezone)
        {
            var enemySpawns = FindObjectsByType<EnemySpawn>(FindObjectsSortMode.None);

            foreach (EnemySpawn enemySpawn in enemySpawns)
            {
                // 그룹의 timeZone과 일치하는지 확인
                if (enemySpawn.timeZone != _timezone) continue;

                foreach (Spawn spawn in enemySpawn.spawnList)
                {
                    if (spawn.spawnStatus && spawn.roomid == RoomManager.Instance.currentRoom)
                    {
                        string name = spawn.enemyPrefabName;
                        EnemyController controller;
                        var enemy = ObjectPoolManager.instance.GetGo(
                        name,
                        spawn.enemyTransform.position,
                        spawn.GetSpawnRotationNullable()   // NEW: 오일러 Z 회전(선택적)
                        );
                        if (spawn.rotation)
                        {
                            var ls = enemy.transform.localScale;
                            ls.x = -Mathf.Abs(ls.x);
                            enemy.transform.localScale = ls;
                        }
                        enemy.TryGetComponent<EnemyController>(out controller);
                        EnemyController.DeadDelegate onDeadHandler = () => SpawnStatusChange(spawn, enemy, false);
                        spawnedEnemys[enemy] = onDeadHandler;
                        controller.OnDeadEvent += onDeadHandler;
                        controller.originTransform = spawn.enemyTransform;
                    }
                }
            }
        }
        // UnspawnEnemy에서 ETimeZone은 사실상 필요없지만 ScheduleDelegate에서 정의한 인자가 ETimeZone이라서 그냥 넣어둔 것.
        public void UnspawnEnemy(ETimeZone _dummy)
        {
            foreach (KeyValuePair<GameObject, EnemyController.DeadDelegate> kvp in spawnedEnemys)
            {
                EnemyController.DeadDelegate deadDelegate = kvp.Value;
                GameObject enemy = kvp.Key;
                if (enemy != null)
                {
                    EnemyController controller;
                    enemy.TryGetComponent<EnemyController>(out controller);
                    if (enemy.activeInHierarchy)
                    {

                        global::NightCastle.CommonVFX.NCGate.Exit(controller);
                        controller.OnDeadEvent -= deadDelegate;
                        controller.CleanUp();
                    }
                }
            }
        }
        // 방바뀔때 사라지는건 연출이 안들어가서 따로 만듬
        public void UnspawnRoomEnemy(ETimeZone _dummy)
        {
            foreach (KeyValuePair<GameObject, EnemyController.DeadDelegate> kvp in spawnedEnemys)
            {
                EnemyController.DeadDelegate deadDelegate = kvp.Value;
                GameObject enemy = kvp.Key;
                if (enemy != null)
                {
                    EnemyController controller;
                    enemy.TryGetComponent<EnemyController>(out controller);
                    if (enemy.activeInHierarchy)
                    {
                        controller.OnDeadEvent -= deadDelegate;
                        controller.CleanUp();
                    }
                }
            }
        }
        public void SpawnStatusChange(Spawn _obj, GameObject _enemy, bool _status)
        {
            _obj.spawnStatus = _status;
            UnsubscribeEnemyDeath(_enemy);
        }
        public void UnsubscribeEnemyDeath(GameObject enemy)
        {
            if (spawnedEnemys.TryGetValue(enemy, out var onDeadHandler))
            {
                EnemyController controller;
                if (enemy.TryGetComponent<EnemyController>(out controller))
                {
                    controller.OnDeadEvent -= onDeadHandler;
                }
                spawnedEnemys.Remove(enemy);
            }
        }
        private void OnDestroy()
        {
            // 구독 해제 (메모리 누수 방지)
            if (WorldTime.Instance != null)
            {
                WorldTime.Instance.WorldTimeChanged -= CheckSchedule;
            }
            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.RoomChanged -= RespawnEnemyInRoom;
            }
        }
        public void RemoveScadule()
        {
            schedule.Clear();
        }
        private void AddSchedule(int _hour, int _minute, ETimeZone _timezone, ScheduleDelegate _action)
        {
            Schedule _schedule = new Schedule(_hour, _minute, _timezone, _action);
            schedule.Add(_schedule);
        }

        private void CheckSchedule(object sender, TimeSpan newTime)
        {
            for(int i = 0; i < schedule.Count; ++i)
            {
                var test = schedule[i];
                if(test != null)
                {
                    if (test.Hour == newTime.Hours && test.Minute == newTime.Minutes)
                    {
                        test.Deleagate?.Invoke(test.TimeZone);
                    }
                }
            }
        }
        // ScheduleStart 메서드를 다음과 같이 수정

        private void ScheduleStart()
        {
            // TimeZone별 스케쥴 정보 설정
            timeZoneSchedules[ETimeZone.daybreak] = new TimeZoneSchedule(
                ETimeZone.daybreak,
                7, 0,  // 7시 0분 시작
                17, 50  // 17시 50분 종료
            );

            timeZoneSchedules[ETimeZone.evening] = new TimeZoneSchedule(
                ETimeZone.evening,
                18, 0,   // 18시 0분 시작
                0, 0  // 0시 0분 종료 (다음날)
            );

            timeZoneSchedules[ETimeZone.midnight] = new TimeZoneSchedule(
                ETimeZone.midnight,
                0, 10,  // 0시 10분 시작
                5, 0    // 5시 0분 종료
            );

            // 기존 스케쥴 등록
            AddSchedule(WorldTimeConstants.MorningHour, 0, ETimeZone.revive, ReviveAllEnemys);

            // TimeZone 스케쥴 기반으로 등록
            foreach (var schedule in timeZoneSchedules.Values)
            {
                AddSchedule(schedule.startHour, schedule.startMinute, schedule.timeZone, SpawnEnemy);
                AddSchedule(schedule.endHour, schedule.endMinute, schedule.timeZone, UnspawnEnemy);
            }
        }

        private bool IsTimeInRange(int startHour, int startMin, int endHour, int endMin)
        {
            var currentTime = WorldTime.Instance.currentTime.timeSpan;
            int currentTotalMinutes = currentTime.Hours * 60 + currentTime.Minutes;
            int startTotalMinutes = startHour * 60 + startMin;
            int endTotalMinutes = endHour * 60 + endMin;

            // 자정을 넘어가는 경우 (예: 18:00 ~ 0:00)
            if (endTotalMinutes < startTotalMinutes)
            {
                return currentTotalMinutes >= startTotalMinutes || currentTotalMinutes < endTotalMinutes;
            }

            // 일반적인 경우
            return currentTotalMinutes >= startTotalMinutes && currentTotalMinutes < endTotalMinutes;
        }

        // 특정 timeZone의 스폰이 활성화되어야 하는지 체크
        private bool ShouldSpawnTimeZone(ETimeZone targetTimeZone)
        {
            if (!timeZoneSchedules.ContainsKey(targetTimeZone))
                return false;

            var schedule = timeZoneSchedules[targetTimeZone];
            return IsTimeInRange(schedule.startHour, schedule.startMinute,
                                schedule.endHour, schedule.endMinute);
        }

        private void RespawnEnemyInRoom(object sender, RoomManager.RoomArgs e)
        {
            UnspawnRoomEnemy(ETimeZone.revive);
            spawnedEnemys.Clear();

            // 각 TimeZone별로 스폰 조건 체크
            foreach (var timeZone in timeZoneSchedules.Keys)
            {
                if (ShouldSpawnTimeZone(timeZone))
                {
                    SpawnEnemy(timeZone);
                }
            }
        }
    }
}

