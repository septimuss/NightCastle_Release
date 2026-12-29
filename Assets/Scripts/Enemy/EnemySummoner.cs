using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SummonData
{
    [Header("소환 설정")]
    public string prefabName;
    public int summonCount = 1;
    public bool disableDrop = false;
    public bool rotation = false;

    [Header("생명시간 설정")]
    public float lifetime = 0f; // 0이면 무제한, 0보다 크면 지정된 시간 후 자동 제거

    [Header("소환 위치 설정")]
    public Transform[] fixedTransforms; // 인스펙터에서 등록할 Transform 배열
    public Vector2[] fixedPositions; // 기존 Vector2 배열 (하위 호환성)
    public Vector2 randomRangeMin = new Vector2(-3f, 0f);
    public Vector2 randomRangeMax = new Vector2(3f, 0f);
}

public class EnemySummoner : MonoBehaviour
{
    [Header("소환 데이터")]
    [SerializeField] private SummonData[] summonDataArray;

    [Header("소환 효과")]
    [SerializeField] private string summonEffectName = "Fx_Summon";
    [SerializeField] private float summonDelay = 0.1f;

    // 소환된 적들을 추적하기 위한 리스트
    private readonly Dictionary<GameObject, EnemyController.DeadDelegate> deathHandlers = new();
    private List<GameObject> summonedEnemies = new List<GameObject>();

    private void OnDisable()
    {
        // 소환자가 비활성화될 때 모든 소환수 정리
        CleanupSummonedEnemies();
    }

    /// <summary>
    /// 인덱스로 소환 데이터를 선택하여 소환 실행
    /// </summary>
    /// <param name="dataIndex">summonDataArray의 인덱스</param>
    public void SummonEnemiesByIndex(int dataIndex)
    {
        if (dataIndex < 0 || dataIndex >= summonDataArray.Length)
        {
            Debug.LogWarning($"잘못된 소환 데이터 인덱스: {dataIndex}");
            return;
        }

        SummonEnemies(summonDataArray[dataIndex]);
    }

    /// <summary>
    /// 직접 소환 데이터를 전달하여 소환 실행
    /// </summary>
    /// <param name="summonData">소환할 데이터</param>
    public void SummonEnemies(SummonData summonData)
    {
        if (string.IsNullOrEmpty(summonData.prefabName))
        {
            Debug.LogWarning("소환할 프리팹 이름이 설정되지 않았습니다.");
            return;
        }

        StartCoroutine(SummonCoroutine(summonData));
    }

    /// <summary>
    /// 매개변수로 직접 소환 설정
    /// </summary>
    public void SummonEnemies(string prefabName, int count, Transform[] transforms = null,
        Vector2[] positions = null, Vector2? rangeMin = null, Vector2? rangeMax = null,
        bool disableDrop = false, bool rotation = false, bool forceFirstSprite = false, float lifetime = 0f)
    {
        SummonData customData = new SummonData
        {
            prefabName = prefabName,
            summonCount = count,
            fixedTransforms = transforms,
            fixedPositions = positions ?? new Vector2[0],
            randomRangeMin = rangeMin ?? new Vector2(-3f, -1f),
            randomRangeMax = rangeMax ?? new Vector2(3f, 1f),
            disableDrop = disableDrop,
            rotation = rotation,
            lifetime = lifetime
        };

        SummonEnemies(customData);
    }
    /// <summary>
    /// 기존 호환성을 위한 오버로딩 (Vector2만)
    /// </summary>
    public void SummonEnemies(string prefabName, int count, Vector2[] positions = null,
        Vector2? rangeMin = null, Vector2? rangeMax = null, bool disableDrop = false, bool rotation = false,
        bool forceFirstSprite = false, float lifetime = 0f)
    {
        SummonEnemies(prefabName, count, null, positions, rangeMin, rangeMax, disableDrop, rotation, forceFirstSprite, lifetime);
    }
    private IEnumerator SummonCoroutine(SummonData data)
    {
        List<Vector2> summonPositions = CalculateSummonPositions(data);

        for (int i = 0; i < data.summonCount; i++)
        {
            Vector2 spawnPos = summonPositions[i];

            // 소환 효과 먼저 재생
            global::NightCastle.CommonVFX.NCGate.Ticket ncGate = default;
            if (!string.IsNullOrEmpty(summonEffectName))
            {
                ncGate = global::NightCastle.CommonVFX.NCGate.BeforeSpawn(summonEffectName, spawnPos);
            }

            yield return new WaitForSeconds(summonDelay);

            // 적 소환
            GameObject summonedEnemy = ObjectPoolManager.instance.GetGo(data.prefabName, spawnPos);
            EnemyController.SetLineage(summonedEnemy, GetComponentInParent<EnemyController>());
            if (summonedEnemy != null)
            {

                ConfigureSummonedEnemy(summonedEnemy, data);
                summonedEnemies.Add(summonedEnemy);

                // 소환된 적이 죽을 때 리스트에서 제거하도록 이벤트 등록
                if (summonedEnemy.TryGetComponent<EnemyController>(out var enemyController))
                {
                    // 로테이션 적용
                    if (data.rotation)
                    {
                        enemyController.Rotation();
                    }
                    ncGate.Bind(enemyController);
                    Unsubscribe(summonedEnemy);
                    EnemyController.DeadDelegate handler = () => RemoveSummonedEnemy(summonedEnemy);
                    deathHandlers.Add(summonedEnemy, handler);
                    enemyController.OnDeadEvent += handler;
                }
            }

            yield return new WaitForSeconds(summonDelay);
        }
    }

    private List<Vector2> CalculateSummonPositions(SummonData data)
    {
        List<Vector2> positions = new List<Vector2>();
        List<Vector2> usedPositions = new List<Vector2>();

        // Transform 배열에서 위치 추가 (우선순위: Transform > Vector2)
        if (data.fixedTransforms != null)
        {
            foreach (var transform in data.fixedTransforms)
            {
                if (transform != null && positions.Count < data.summonCount)
                {
                    Vector2 pos = transform.position;
                    positions.Add(pos);
                    usedPositions.Add(pos);
                }
            }
        }
        // 기존 Vector2 배열에서 추가 (Transform으로 부족한 경우)
        if (data.fixedPositions != null && positions.Count < data.summonCount)
        {
            foreach (var pos in data.fixedPositions)
            {
                if (positions.Count < data.summonCount)
                {
                    positions.Add(pos);
                    usedPositions.Add(pos);
                }
            }
        }
        // 부족한 만큼 랜덤 위치로 채우기
        while (positions.Count < data.summonCount)
        {
            Vector2 randomPos = GetRandomPosition(data, usedPositions);
            positions.Add(randomPos);
            usedPositions.Add(randomPos);
        }

        return positions;
    }

    private Vector2 GetRandomPosition(SummonData data, List<Vector2> usedPositions)
    {
        Vector2 basePos = transform.position;
        Vector2 newPos;
        int attempts = 0;
        const int maxAttempts = 10;
        const float minDistance = 1.5f; // 최소 거리

        do
        {
            float randomX = Random.Range(data.randomRangeMin.x, data.randomRangeMax.x);
            float randomY = Random.Range(data.randomRangeMin.y, data.randomRangeMax.y);
            newPos = basePos + new Vector2(randomX, randomY);
            attempts++;
        }
        while (attempts < maxAttempts && IsPositionTooClose(newPos, usedPositions, minDistance));

        return newPos;
    }

    private bool IsPositionTooClose(Vector2 newPos, List<Vector2> usedPositions, float minDistance)
    {
        foreach (var usedPos in usedPositions)
        {
            if (Vector2.Distance(newPos, usedPos) < minDistance)
            {
                return true;
            }
        }
        return false;
    }
    private void ConfigureSummonedEnemy(GameObject enemy, SummonData data)
    {
        if (enemy.TryGetComponent<EnemyController>(out var controller))
        {
            // 드롭 설정 변경
            controller.disableDropOnDeath = data.disableDrop;

            // lifetime 설정
            if (data.lifetime > 0f)
            {
                StartCoroutine(LifetimeCoroutine(enemy, data.lifetime, controller.SpawnGeneration));
            }
        }
    }
    /// <summary>
    /// 소환된 적의 생명시간 관리 코루틴
    /// </summary>
    private IEnumerator LifetimeCoroutine(GameObject enemy, float lifetime, int generation)
    {
        yield return new WaitForSeconds(lifetime);

        // 적이 아직 활성화되어 있고 리스트에 있다면 제거
        if (enemy != null && enemy.activeInHierarchy && summonedEnemies.Contains(enemy) &&
            enemy.GetComponent<EnemyController>().SpawnGeneration == generation)
        {
            if (enemy.TryGetComponent<EnemyController>(out var controller))
            {
                // 사망 연출 없이 바로 정리
                global::NightCastle.CommonVFX.NCGate.Exit(controller);
                controller.CleanUp();
            }
            RemoveSummonedEnemy(enemy);
        }
    }
    private void RemoveSummonedEnemy(GameObject enemy)
    {
        Unsubscribe(enemy);
        summonedEnemies.Remove(enemy);
    }

    private void Unsubscribe(GameObject enemy)
    {
        if (deathHandlers.Remove(enemy, out var handler) && enemy &&
            enemy.TryGetComponent<EnemyController>(out var controller))
            controller.OnDeadEvent -= handler;
    }

    /// <summary>
    /// 소환된 모든 적들을 정리
    /// </summary>
    public void CleanupSummonedEnemies()
    {
        foreach (var enemy in summonedEnemies)
        {
            Unsubscribe(enemy);
            if (enemy != null && enemy.activeInHierarchy)
            {
                if (enemy.TryGetComponent<EnemyController>(out var controller))
                {
                    controller.CleanUp();
                }
            }
        }
        summonedEnemies.Clear();
    }

    /// <summary>
    /// 현재 소환된 적의 수 반환
    /// </summary>
    public int GetSummonedEnemyCount()
    {
        // null이거나 비활성화된 객체 제거
        for (int i = summonedEnemies.Count - 1; i >= 0; i--)
        {
            var enemy = summonedEnemies[i];
            if (enemy && enemy.activeInHierarchy) continue;
            Unsubscribe(enemy);
            summonedEnemies.RemoveAt(i);
        }
        return summonedEnemies.Count;
    }

    /// <summary>
    /// 특정 개수만큼만 소환되도록 제한하는 소환 메서드
    /// </summary>
    public void SummonEnemiesWithLimit(int dataIndex, int maxTotal)
    {
        int currentCount = GetSummonedEnemyCount();
        if (currentCount >= maxTotal)
        {
            return;
        }

        if (dataIndex < 0 || dataIndex >= summonDataArray.Length)
        {
            return;
        }

        var data = summonDataArray[dataIndex];
        int summonCount = Mathf.Min(data.summonCount, maxTotal - currentCount);

        if (summonCount > 0)
        {
            var limitedData = new SummonData
            {
                prefabName = data.prefabName,
                summonCount = summonCount,
                fixedTransforms = data.fixedTransforms,
                fixedPositions = data.fixedPositions,
                randomRangeMin = data.randomRangeMin,
                randomRangeMax = data.randomRangeMax,
                disableDrop = data.disableDrop,
                rotation = data.rotation,
                lifetime = data.lifetime
            };

            SummonEnemies(limitedData);
        }
    }
}