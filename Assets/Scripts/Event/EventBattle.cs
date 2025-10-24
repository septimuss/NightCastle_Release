using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EventBattle : MonoBehaviour
{
    [SerializeField] private float summonDelay;
    [SerializeField] private string enemyName;
    [SerializeField] private Transform[] summonPos;
    private Dictionary<GameObject, EnemyController.DeadDelegate> spawnedEnemys = new Dictionary<GameObject, EnemyController.DeadDelegate>();
    private StartEvent eventTrigger;
    private Coroutine coroutine;
    private EventController eventController;
    private int summonCount;

    private void Awake()
    {
        if (TryGetComponent(out StartEvent _eventTrigger))
        {
            eventTrigger = _eventTrigger;
        }
        if (TryGetComponent(out EventController _eventController))
        {
            eventController = _eventController;
        }
    }
    public void BattleStart()
    {
        summonCount = 0;
        if (eventController != null)
        {
            eventController.CloseDoor();
        }
        if (coroutine != null)
        {
            StopCoroutine(coroutine);
        }
        coroutine = StartCoroutine(SummonEnemys());
    }

    private IEnumerator SummonEnemys()
    {
        float timer = 0f;
        while (summonCount < summonPos.Length)
        {
            if(timer < 0)
            {
                EnemyController controller;
                var enemy = ObjectPoolManager.instance.GetGo(enemyName, summonPos[summonCount].transform.position);
                enemy.transform.localScale = new Vector3(summonPos[summonCount].transform.localScale.x, 1f, 1f);
                enemy.TryGetComponent<EnemyController>(out controller);
                EnemyController.DeadDelegate onDeadHandler = () => DeathCheck(enemy);
                spawnedEnemys[enemy] = onDeadHandler;
                controller.OnDeadEvent += onDeadHandler;
                timer = summonDelay;
                summonCount++;
            }
            else
            {
                timer -= Time.deltaTime;
            }
            yield return null;
        }
    }
    private void DeathCheck(GameObject _enemy)
    {
        UnsubscribeEnemyDeath(_enemy);
        if(summonCount == summonPos.Length && spawnedEnemys.Count == 0)
        {
            if (eventTrigger != null)
            {
                eventTrigger.BattleEnd();
            }
            if (eventController != null)
            {
                eventController.BattleEnd();
            }
        }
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
}
