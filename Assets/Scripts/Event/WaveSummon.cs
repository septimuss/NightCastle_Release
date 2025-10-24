using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Wave
{
    public string enemyName;           // 소환할 적 이름
    public int enemyCount;             // 소환할 적 수량
    public float spawnInterval;        // 소환 간격
    public float delayBeforeNextWave;  // 다음 웨이브까지 대기 시간
    public Transform[] spawnPoints;    // 소환 위치들
}

[System.Serializable]
public class WaveSet
{
    public int roomId;                 // 적용할 방 ID
    public Wave[] waves;               // 웨이브 배열
    public bool autoStart = true;      // 방 진입 시 자동 시작 여부
}

public class WaveSummon : MonoBehaviour
{
    [SerializeField] private WaveSet[] waveSets;

    // 웨이브 완료 이벤트
    public static event System.Action<int> OnWaveCompleted;      // 웨이브 번호
    public static event System.Action<int> OnAllWavesCompleted; // 방 ID

    private Dictionary<GameObject, EnemyController.DeadDelegate> spawnedEnemies = new Dictionary<GameObject, EnemyController.DeadDelegate>();
    private WaveSet currentWaveSet;
    private int currentWaveIndex;
    private int currentRoomId;
    private bool isWaveActive;
    private Coroutine waveCoroutine;
    private List<Coroutine> activeCoroutines = new List<Coroutine>();

    private void Start()
    {
        // 방 변경 이벤트 구독
        if (RoomManager.Instance != null)
        {
            RoomManager.Instance.RoomChanged += OnRoomChanged;
        }
    }

    private void OnDestroy()
    {
        // 이벤트 구독 해제
        if (RoomManager.Instance != null)
        {
            RoomManager.Instance.RoomChanged -= OnRoomChanged;
        }

        // 활성화된 웨이브 정리
        CleanupCurrentWave();
    }

    private void OnRoomChanged(object sender, RoomManager.RoomArgs e)
    {
        int newRoomId = e.RoomId;

        // 이전 방 정리
        if (currentRoomId != 0)
        {
            CleanupCurrentWave();
        }

        currentRoomId = newRoomId;

        // 새 방에 해당하는 웨이브셋 찾기
        currentWaveSet = System.Array.Find(waveSets, ws => ws.roomId == newRoomId);

        if (currentWaveSet != null && currentWaveSet.autoStart)
        {
            StartWave();
        }
    }

    public void StartWave()
    {
        if (currentWaveSet == null || isWaveActive) return;

        isWaveActive = true;
        currentWaveIndex = 0;

        if (waveCoroutine != null)
        {
            StopCoroutine(waveCoroutine);
        }

        waveCoroutine = StartCoroutine(WaveRoutine());
    }

    public void StopWave()
    {
        if (waveCoroutine != null)
        {
            StopCoroutine(waveCoroutine);
            waveCoroutine = null;
        }

        CleanupCurrentWave();
    }

    private IEnumerator WaveRoutine()
    {
        while (currentWaveIndex < currentWaveSet.waves.Length && isWaveActive)
        {
            Wave currentWave = currentWaveSet.waves[currentWaveIndex];

            // 현재 웨이브의 적들 소환
            var spawnCoroutine = StartCoroutine(SpawnWaveEnemies(currentWave));
            activeCoroutines.Add(spawnCoroutine);
            yield return spawnCoroutine;
            activeCoroutines.Remove(spawnCoroutine);

            // 방이 변경되었으면 중단
            if (!isWaveActive) yield break;

            // 현재 웨이브의 모든 적이 처치될 때까지 대기
            yield return StartCoroutine(WaitForWaveComplete());

            // 방이 변경되었으면 중단
            if (!isWaveActive) yield break;

            // 웨이브 완료 이벤트 발생
            OnWaveCompleted?.Invoke(currentWaveIndex + 1);

            currentWaveIndex++;

            // 다음 웨이브까지 대기
            if (currentWaveIndex < currentWaveSet.waves.Length)
            {
                yield return new WaitForSeconds(currentWave.delayBeforeNextWave);
            }
        }
        // 모든 웨이브 완료 (정상 완료된 경우에만)
        if (isWaveActive)
        {
            // 안전하게 마지막 웨이브의 전멸 상태 재확인
            if (spawnedEnemies.Count > 0)
            {
                // 혹시라도 레이스 컨디션이 있으면 0이 될 때까지 잠깐 더 대기
                yield return StartCoroutine(WaitForWaveComplete());
            }

            // roomId가 현재 웨이브셋의 방과 일치하고, 실제 전멸이 확인된 경우에만 호출
            if (currentWaveSet != null
                && currentRoomId == currentWaveSet.roomId
                && spawnedEnemies.Count == 0)
            {
                OnAllWavesCompleted?.Invoke(currentRoomId);
            }

            isWaveActive = false;
        }
    }

    private IEnumerator SpawnWaveEnemies(Wave wave)
    {
        int targetRoomId = currentRoomId; // 소환 시작할 때의 방 ID 저장

        for (int i = 0; i < wave.enemyCount; i++)
        {
            // 방이 변경되었거나 웨이브가 비활성화되면 중단
            if (currentRoomId != targetRoomId || !isWaveActive)
            {
                yield break;
            }

            // 랜덤 스폰 포인트 선택
            Transform spawnPoint = wave.spawnPoints[UnityEngine.Random.Range(0, wave.spawnPoints.Length)];

            // 적 소환
            var enemy = ObjectPoolManager.instance.GetGo(wave.enemyName, spawnPoint.position);

            if (enemy != null && enemy.TryGetComponent(out EnemyController controller))
            {
                // 적 사망 이벤트 구독
                EnemyController.DeadDelegate onDeadHandler = () => RemoveSpawnedEnemy(enemy);
                spawnedEnemies[enemy] = onDeadHandler;
                controller.OnDeadEvent += onDeadHandler;
                controller.originTransform = spawnPoint;
            }

            // 다음 소환까지 대기
            if (i < wave.enemyCount - 1)
            {
                yield return new WaitForSeconds(wave.spawnInterval);
            }
        }
    }

    private IEnumerator WaitForWaveComplete()
    {
        // 소환된 적들이 모두 사라질 때까지 대기
        while (spawnedEnemies.Count > 0 && isWaveActive)
        {

            yield return new WaitForSeconds(0.1f);
        }
    }

    private void RemoveSpawnedEnemy(GameObject enemy)
    {
        if (spawnedEnemies.TryGetValue(enemy, out var onDeadHandler))
        {
            if (enemy.TryGetComponent(out EnemyController controller))
            {
                controller.OnDeadEvent -= onDeadHandler;
            }
            spawnedEnemies.Remove(enemy);
        }
    }

    private void CleanupCurrentWave()
    {
        // 상태를 먼저 비활성화해서 실행 중인 코루틴들이 중단되도록 함
        isWaveActive = false;

        // 메인 웨이브 코루틴 중단
        if (waveCoroutine != null)
        {
            StopCoroutine(waveCoroutine);
            waveCoroutine = null;
        }

        // 모든 활성 코루틴 중단
        foreach (var coroutine in activeCoroutines)
        {
            if (coroutine != null)
            {
                StopCoroutine(coroutine);
            }
        }
        activeCoroutines.Clear();

        // 소환된 모든 적 제거
        foreach (var kvp in spawnedEnemies)
        {
            GameObject enemy = kvp.Key;
            EnemyController.DeadDelegate deadDelegate = kvp.Value;

            if (enemy != null && enemy.TryGetComponent(out EnemyController controller))
            {
                // 이벤트 구독 해제
                controller.OnDeadEvent -= deadDelegate;

                // 적이 활성화되어 있으면 오브젝트 풀로 반환
                if (enemy.activeInHierarchy)
                {
                    controller.CleanUp();
                }
            }
        }

        // 딕셔너리 초기화
        spawnedEnemies.Clear();

        // 상태 초기화
        currentWaveIndex = 0;
        currentWaveSet = null;
    }

    // 외부에서 웨이브 상태 확인용
    public bool IsWaveActive => isWaveActive;
    public int CurrentWaveIndex => currentWaveIndex + 1;
    public int TotalWaves => currentWaveSet?.waves.Length ?? 0;
    public int AliveEnemyCount => spawnedEnemies.Count;
}