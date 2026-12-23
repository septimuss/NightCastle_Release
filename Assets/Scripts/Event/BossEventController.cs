using System.Collections;
using UnityEngine;

public class BossEventController : MonoBehaviour
{
    [Header("보스 설정")]
    [SerializeField] private string bossId; // 고유 보스 ID (씬 이름과 동일하게 설정 권장)
    [SerializeField] private string talkActorPrefabName; // 대화용 캐릭터 프리팹 이름
    [SerializeField] private string bossPrefabName; // 실제 보스 프리팹 이름
    [SerializeField] private GameObject dropWeaponItem; // 드랍할 무기
    [SerializeField] private SoundController soundController;
    [SerializeField] private string bgmName = "boss";
    [SerializeField] private bool lastBoss;

    [Header("위치 설정")]
    [SerializeField] private Transform playerTargetPos; // 플레이어가 이동할 위치
    [SerializeField] private Transform bossSpawnPos; // 보스 스폰 위치
    [SerializeField] private ObjectMover doorToOpen; // 열릴 문 오브젝트

    [Header("대화 설정")]
    [SerializeField] private int preBattleDialogGroupId; // 전투 전 대화 그룹 ID

    [Header("타이밍 설정")]
    [SerializeField] private float playerMoveTime = 2f;
    [SerializeField] private float dialogDelay = 1f;
    [SerializeField] private float transformDelay = 1f;
    [SerializeField] private float bossDeadSlow = 3f;

    private GameObject currentTalkActor;
    private GameObject currentBoss;
    private BoxCollider2D triggerCollider;
    private bool eventStarted = false;

    private void Awake()
    {
        triggerCollider = GetComponent<BoxCollider2D>();

        // 이미 처치된 보스라면 이벤트 비활성화
        if (DataBase.Instance.IsBossDefeated(bossId))
        {
            DisableEvent();
            return;
        }

        // 대화 데이터 준비
        if (preBattleDialogGroupId > 0)
        {
            // 대화용 캐릭터 스폰
            SpawnTalkActor();
            DialogUI.Instance.DialogDataGenerete(preBattleDialogGroupId, false, StartBossTransformation);
        }
    }

    private void Start()
    {
        InGameUIManager.Instance.gameObject.SetActive(true);
        SoundManager.Instance.FadeCurrentBGM(0f);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("PlayerBody") && !eventStarted)
        {
            StartBossEvent();
            triggerCollider.enabled = false;
        }
    }

    private void StartBossEvent()
    {
        eventStarted = true;
        WorldTime.WorldTime.Instance.TimeStop();
        InputManager.Instance.SwitchActionMap("UI");
        InGameUIManager.Instance.ToggleBox(true, false);
        StartCoroutine(BossEventSequence());
    }

    private IEnumerator BossEventSequence()
    {
        // 플레이어 이동
        yield return new WaitForSeconds(dialogDelay);
        if (playerTargetPos != null)
        {
            DataBase.Instance.PlayerMoveToPosition(playerTargetPos);
            yield return new WaitForSeconds(playerMoveTime);
        }

        // 대화 시작
        InGameUIManager.Instance.ToggleBox(false, true);
        yield return new WaitForSeconds(dialogDelay);

        if (preBattleDialogGroupId > 0)
        {
            DialogUI.Instance.ShowDialog();
        }
        else
        {
            StartBossTransformation();
        }
    }

    private void SpawnTalkActor()
    {
        if (!string.IsNullOrEmpty(talkActorPrefabName))
        {
            GameObject prefab = Resources.Load<GameObject>($"Prefabs/Boss/{talkActorPrefabName}");
            if (prefab != null)
            {
                currentTalkActor = Instantiate(prefab, bossSpawnPos.position, Quaternion.identity);

            }
        }
    }

    private void StartBossTransformation()
    {
        soundController.PlayBGM(bgmName);
        StartCoroutine(TransformToBoss());
    }

    private IEnumerator TransformToBoss()
    {
        // 변신 이펙트 등 추가 가능
        if (currentTalkActor != null)
        {
            FXManager fx = currentTalkActor.GetComponentInChildren<FXManager>();
            fx.FlashMaterial(0f, 0f, transformDelay, false);
        }
        yield return new WaitForSeconds(transformDelay);
        Destroy(currentTalkActor);
        // 실제 보스 스폰
        SpawnBoss();

        // 전투 시작
        InputManager.Instance.SwitchActionMap("Player");
    }

    private void SpawnBoss()
    {
        if (!string.IsNullOrEmpty(bossPrefabName))
        {
            GameObject prefab = Resources.Load<GameObject>($"Prefabs/Boss/{bossPrefabName}");
            if (prefab != null)
            {
                currentBoss = Instantiate(prefab, bossSpawnPos.position, Quaternion.identity);

                // 보스 사망 이벤트 연결
                if (currentBoss.TryGetComponent<EnemyController>(out var enemyController))
                {
                    enemyController.OnDeadEvent += OnBossDefeated;
                }
            }
        }
    }

    private void OnBossDefeated()
    {
        var enemy = currentBoss.GetComponent<EnemyController>();
        enemy.OnDeadEvent -= OnBossDefeated;
        StartCoroutine(BossDefeatedSequence(enemy.DeathResult));
    }

    private IEnumerator BossDefeatedSequence(DeathCompletion result)
    {
        // 보스 처치 기록
        DataBase.Instance.SetBossDefeated(bossId);
        Time.timeScale = 0.5f;
        yield return new WaitForSeconds(bossDeadSlow);
        Time.timeScale = 1f;
        // 보상 지급
        if (dropWeaponItem != null)
        {
            dropWeaponItem.SetActive(true);
        }

        yield return new WaitForSeconds(1f);


        while (result != null && !result.Done) yield return null;
        if (!gameObject.scene.isLoaded) yield break;
        result?.Log("boss follow-up");
        if (lastBoss)
        {
            EndingSceneLoad();
        }

        // 문 열기
        OpenDoor();

        // 이벤트 비활성화
        DisableEvent();
    }


    private void OpenDoor()
    {
        if (doorToOpen != null)
        {
            doorToOpen.MoveToTarget();
        }
    }

    private void DisableEvent()
    {
        // 이미 처치된 보스의 경우 문 열어두기
        if (doorToOpen != null && DataBase.Instance.IsBossDefeated(bossId))
        {
            doorToOpen.gameObject.SetActive(false);
        }
        WorldTime.WorldTime.Instance.StartWorldTime();
        gameObject.SetActive(false);
    }
    private void EndingSceneLoad()
    {
        DataBase.Instance.SaveToDataBase();
        LoadingSceneController.Instance.LoadScene("EndingChapel", MoveToStartPoint);
    }
    private void MoveToStartPoint()
    {
        Vector2 startPos = new Vector2(17f, 3f);
        DataBase.Instance.CreatePlayerCharacter(startPos);
        DataBase.Instance.LoadFromDataBase();
        InputManager.Instance.LoadCurrentActionMap();
    }
    private void OnDestroy()
    {
        // 이벤트 정리
        if (currentBoss != null && currentBoss.TryGetComponent<EnemyController>(out var enemyController))
        {
            enemyController.OnDeadEvent -= OnBossDefeated;
        }
    }
}