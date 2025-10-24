using Asset.Scripts.Manager;
using Cinemachine;
using System.Collections;
using UnityEngine;

public class EndChapelEvent : MonoBehaviour
{
    [Header("객체 설정")]
    [SerializeField] private NpcController rebecca;
    [SerializeField] private NpcController venke;
    [SerializeField] private NpcController serene;
    [SerializeField] private NpcController rashid;
    [SerializeField] private GameObject lilith;
    [Header("위치 설정")]
    [SerializeField] private Transform enochFirstMovePos; // 처음에 말하러 들어올 때 좌표
    [SerializeField] private Transform enochEscapeMovePos; // 에녹이 독백 전까지 이동하는 좌표
    [SerializeField] private Transform enochReturnMovePos; // 에녹이 독백 전 되돌아가는 좌표
    [SerializeField] private Transform npcEscapePos; // npc들이 도주할 좌표
    [Header("대화 설정")]
    [SerializeField] private int endDialog; // npc들과 대화하는 그룹id
    [SerializeField] private int escapeDialog; // 성이 흔들리고 도망가기 전에 그룹id
    [SerializeField] private int enochDialog; // 에녹의 독백 그룹id
    [SerializeField] private int lilithDialog; // 마지막 릴리스 독백 그룹id
    [Header("타이밍 설정")]
    [SerializeField] private float enochFirstMoveTime = 3f; //에녹이 처음 걸어들어올때
    [SerializeField] private float shakeDelay = 2f;  // 성이 흔들리기 시작하고 escape 시작 전 딜레이
    [SerializeField] private float escapeDelay = 2f;  // 모두 탈출할때 잠시 에녹이 기다리는 딜레이
    [SerializeField] private float enochEscapeMoveTime = 8f; // 에녹이 탈출하러 이동하는 시간 (독백 전)
    [SerializeField] private float lilithFadeInTime = 4f; // 에녹이 탈출하고 릴리스가 등장할때까지 딜레이
    [SerializeField] private float dialogDelay = 1f;
    [Header("BGM 설정")]
    [SerializeField] private string eventMusic; // 이벤트 음악
    [SerializeField] private string escapeMusic; // 성이 흔들리기 시작하고 모두 탈출할때 음악

    [Header("카메라 쉐이크")]
    [SerializeField] private CinemachineImpulseSource impulseSource;
    [SerializeField] private float shakeForce = 1.2f;          // 기본 세기(스케일)
    [SerializeField] private float totalShakeSeconds = 1.6f;   // 총 지속 시간
    [SerializeField] private float baseInterval = 0.30f;       // 임펄스 간격 기준값(초)
    [SerializeField] private float intervalJitter = 0.08f;     // 간격 난수 보정(±초)
    [SerializeField] private bool useUnscaledTime = true;     // 타임스케일 무시 여부
                                                              // 시간에 따른 세기 변화(원하면 곡선 조절)
    [SerializeField]
    private AnimationCurve forceOverTime =
        AnimationCurve.EaseInOut(0f, 1f, 1f, 0f); // 시작 세고 → 끝 약하게
    private BoxCollider2D triggerCollider;

    private void Awake()
    {
        TryGetComponent(out triggerCollider);
        if (lilith != null)
        {
            lilith.SetActive(false);
        }
    }

    private void Start()
    {
        WorldTime.WorldTime.Instance.TimeStop();
        if (endDialog > 0)
        {
            DialogUI.Instance.DialogDataGenerete(endDialog, false, CollapseCastle);
        }
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("PlayerBody"))
        {
            ReadyToStartEvent();
            triggerCollider.enabled = false;
        }
    }
    private void ReadyToStartEvent()
    {
        WorldTime.WorldTime.Instance.TimeStop();
        InputManager.Instance.SwitchActionMap("UI");
        SoundManager.Instance.TransitionBGM(eventMusic, 2f);
        InGameUIManager.Instance.ToggleBox(true, false);
        StartCoroutine(EventStartSequence());
    }
    private IEnumerator EventStartSequence()
    {
        // 플레이어 이동
        yield return new WaitForSeconds(dialogDelay);
        if (enochFirstMovePos != null)
        {
            DataBase.Instance.PlayerMoveToPosition(enochFirstMovePos);
            yield return new WaitForSeconds(enochFirstMoveTime);
        }
        venke.Rotation();
        rebecca.NPCAnimatorSetBool("pray", false);
        // 대화 시작
        InGameUIManager.Instance.ToggleBox(false, false);
        yield return new WaitForSeconds(dialogDelay);
        DialogUI.Instance.ShowDialog();
    }
    private void CollapseCastle()
    {
        StartCoroutine(ShakeCamera());
    }
    private IEnumerator DoCameraShakeTimed()
    {
        if (impulseSource == null || totalShakeSeconds <= 0f)
            yield break;

        float t = 0f;

        while (t < totalShakeSeconds)
        {
            // 0~1 정규화된 진행도
            float norm = Mathf.Clamp01(t / totalShakeSeconds);

            // 시간 경과에 따른 세기 곡선 적용
            float force = shakeForce * Mathf.Max(0f, forceOverTime.Evaluate(norm));

            // 약간의 랜덤 방향/세기
            Vector3 velocity = Random.insideUnitSphere * force;
            impulseSource.GenerateImpulse(velocity);

            // 다음 임펄스까지 대기(간격 + 지터)
            float interval = Mathf.Max(0.01f, baseInterval + Random.Range(-intervalJitter, intervalJitter));

            // 스케일/언스케일 시간에 맞춰 프레임별로 누적
            float waited = 0f;
            while (waited < interval && t < totalShakeSeconds)
            {
                float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                waited += dt;
                t += dt;
                yield return null;
            }
        }
    }
    private IEnumerator ShakeCamera()
    {
        InGameUIManager.Instance.ToggleBox(true, false);
        SoundManager.Instance.TransitionBGM(escapeMusic, 2f);
        // 카메라 흔들림 코드 추가
        StartCoroutine(DoCameraShakeTimed());
        yield return new WaitForSeconds(shakeDelay);
        if (escapeDialog > 0)
        {
            DialogUI.Instance.DialogDataGenerete(escapeDialog, false, Escape);
        }
        venke.Rotation();
        rashid.Rotation();
        yield return new WaitForSeconds(1f);
        serene.Rotation();
        rebecca.Rotation();
        rashid.Rotation();
        yield return new WaitForSeconds(1f);
        rashid.Rotation();
        yield return new WaitForSeconds(1f);
        venke.Rotation();
        serene.Rotation();
        yield return new WaitForSeconds(1f);
        rebecca.Rotation();
        rashid.Rotation();
        InGameUIManager.Instance.ToggleBox(false, false);
        yield return new WaitForSeconds(dialogDelay);
        DataBase.Instance.PauseGame(true);
        DialogUI.Instance.ShowDialog();
    }
    private void Escape()
    {
        DataBase.Instance.PauseGame(false);
        InGameUIManager.Instance.ToggleBox(true, false);
        StartCoroutine(EscapeStart());
    }
    private IEnumerator EscapeStart()
    {
        if (npcEscapePos != null)
        {
            Debug.Log("moveNPC");
            StartCoroutine(NpcMove(venke, npcEscapePos));
            StartCoroutine(NpcMove(rebecca, npcEscapePos));
            StartCoroutine(NpcMove(serene, npcEscapePos));
            StartCoroutine(NpcMove(rashid, npcEscapePos));
            yield return new WaitForSeconds(escapeDelay);
        }
        if (escapeDialog > 0)
        {
            DialogUI.Instance.DialogDataGenerete(enochDialog, false, EventEnd);
        }
        if (enochEscapeMovePos != null)
        {
            DataBase.Instance.PlayerMoveToPosition(enochEscapeMovePos);
            yield return new WaitForSeconds(enochEscapeMoveTime);
        }
        if (enochReturnMovePos != null)
        {
            DataBase.Instance.PlayerMoveToPosition(enochReturnMovePos);
            yield return new WaitForSeconds(2f);
        }
        // 독백 시작
        InGameUIManager.Instance.ToggleBox(false, false);
        yield return new WaitForSeconds(dialogDelay);
        DataBase.Instance.PauseGame(true);
        DialogUI.Instance.ShowDialog();
    }
    private void EventEnd()
    {
        DataBase.Instance.PauseGame(false);
        InGameUIManager.Instance.ToggleBox(true, false);
        StartCoroutine(EventEndSequence());
    }
    private IEnumerator EventEndSequence()
    {
        if (npcEscapePos != null)
        {
            DataBase.Instance.PlayerMoveToPosition(npcEscapePos);
            yield return new WaitForSeconds(2f);
        }
        if (lilithDialog > 0)
        {
            DialogUI.Instance.DialogDataGenerete(lilithDialog, false, LoadEnding);
        }
        if (lilith != null)
        {
            lilith.SetActive(true);
            FXManager fx = lilith.GetComponentInChildren<FXManager>();
            fx.FlashMaterial(0f, 0f, 3f, true);
            yield return new WaitForSeconds(lilithFadeInTime);
        }
        InGameUIManager.Instance.ToggleBox(false, false);
        yield return new WaitForSeconds(dialogDelay);
        DataBase.Instance.PauseGame(true);
        DialogUI.Instance.ShowDialog();
    }
    private void LoadEnding()
    {
        GameStateManager.Instance.activeEnding = true;
        LoadingSceneController.Instance.LoadScene("Ending");
        DataBase.Instance.PauseGame(false);
    }
    private IEnumerator NpcMove(NpcController npc, Transform pos)
    {
        float dir = Mathf.Sign(pos.position.x - npc.transform.position.x);
        Debug.Log(dir);
        if (!Mathf.Approximately(dir, npc.transform.localScale.x))
        {
            npc.Rotation();
        }
        while (Vector2.Distance(npc.transform.position, pos.position) >= 0.1f)
        {
            npc.Move();
            yield return null;
        }
        npc.StopMove();
    }
}
