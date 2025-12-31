using System.Collections;
using UnityEngine;
using Asset.Scripts.Manager;

public class StartSceneBootstrapper : MonoBehaviour
{
    [SerializeField] private StartEvent startEvent;

    [Header("Stabilization")]
    [SerializeField] private int fixedStepsBeforeEnablePhysics = 2; // 1~2 권장
    [SerializeField] private int fixedStepsAfterEnablePhysics = 1;

    [Header("Cinematic Walk")]
    [SerializeField] private float reachEpsilon = 0.11f;  // PlayerMoveToPosition 기준(0.1)과 맞춰줌 :contentReference[oaicite:1]{index=1}
    [SerializeField] private float maxWaitSeconds = 10f;   // 무한 대기 방지

    private Coroutine _co;

    public void BeginNewGameIntro()
    {
        if (_co != null) StopCoroutine(_co);
        _co = StartCoroutine(CoBegin());
    }

    private IEnumerator CoBegin()
    {
        // 0) 입력 잠금: 플레이어 개입 방지
        InputManager.Instance.SwitchActionMap("UI");

        // 1) StartEvent 확보 + 트리거 충돌은 잠시 막기(조기 발동 방지)
        if (startEvent == null) startEvent = FindFirstObjectByType<StartEvent>();
        var startTrig = startEvent ? startEvent.GetComponent<Collider2D>() : null;
        if (startTrig) startTrig.enabled = false;

        // 2) 플레이어 생성 (기존과 동일)
        DataBase.Instance.CreatePlayerCharacter(Parser.Instance.introPos); // :contentReference[oaicite:2]{index=2}
        yield return null; // playerController 캐싱 한 박자

        var pc = DataBase.Instance.playerController; // CreatePlayerCharacter에서 캐싱됨 :contentReference[oaicite:3]{index=3}
        if (pc == null)
        {
            Debug.LogError("[StartSceneBootstrapper] playerController is null after spawn.");
            yield break;
        }

        var rb = pc.GetComponent<Rigidbody2D>();
        var cols = pc.GetComponents<Collider2D>();

        // 3) 스폰 직후 물리/콜라이더 OFF (초기 타일맵/콤포지트 경합 차단)
        if (rb) { rb.linearVelocity = Vector2.zero; rb.angularVelocity = 0f; rb.simulated = false; }
        foreach (var c in cols) if (c) c.enabled = false;
        pc.inputmove = 0f;

        Physics2D.SyncTransforms();

        // 4) FixedUpdate 몇 번 보장 (너가 적용한 A가 있어도, 플레이어 쪽에서 한 번 더 잠금)
        for (int i = 0; i < Mathf.Max(1, fixedStepsBeforeEnablePhysics); i++)
            yield return new WaitForFixedUpdate();

        Physics2D.SyncTransforms();

        // 5) 물리/콜라이더 ON
        foreach (var c in cols) if (c) c.enabled = true;
        if (rb) { rb.simulated = true; rb.linearVelocity = Vector2.zero; rb.angularVelocity = 0f; }
        Physics2D.SyncTransforms();

        for (int i = 0; i < Mathf.Max(0, fixedStepsAfterEnablePhysics); i++)
            yield return new WaitForFixedUpdate();

        // 6) 연출 보행: "기존 PlayerMoveToPosition" 그대로 사용
        if (startEvent != null)
        {
            DataBase.Instance.PlayerMoveToPosition(startEvent.transform); // :contentReference[oaicite:4]{index=4}

            // 7) 도착 대기(0.1 기준) + 타임아웃
            float t = 0f;
            while (Vector2.Distance(pc.transform.position, startEvent.transform.position) > reachEpsilon
                   && t < maxWaitSeconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            // 8) 트리거 의존 없이 명시적으로 인트로 시작
            startEvent.Begin(pc.transform);

            // 트리거는 이제 필요 없으니 계속 비활성 유지(중복 방지)
            // 필요하면 여기서 startTrig.enabled = true; 로 되돌릴 수도 있음.
        }
        else
        {
            Debug.LogWarning("[StartSceneBootstrapper] StartEvent not found.");
        }
    }
}
