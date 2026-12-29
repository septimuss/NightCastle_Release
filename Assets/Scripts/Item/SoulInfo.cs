using System.Collections;
using UnityEngine;

public class SoulInfo : PoolAble
{
    [Header("Soul Value")]
    [SerializeField] private int soulValue = 1;

    [Header("Soul Animation")]
    [SerializeField] private int dropForce = 250;
    [SerializeField] private float dropableTime = 0.35f; // 이 시간 이후부터 플레이어에게 끌림
    [SerializeField] private float moveSpeed = 12f;

    [Header("Visuals")]
    [SerializeField] private TrailRenderer trail; // <- 꼬리 초기화용

    private bool dropFinish;
    private bool canPickup;
    private Rigidbody2D itemRig;

    // 코루틴 분리 (드롭/트레일)
    private Coroutine dropCo;
    private Coroutine trailCo;

    private void Awake()
    {
        TryGetComponent(out itemRig);
        if (trail == null) TryGetComponent(out trail);
    }

    private void OnEnable()
    {
        // 상태 리셋
        canPickup = false;
        dropFinish = false;

        if (dropCo != null) StopCoroutine(dropCo);
        if (trailCo != null) StopCoroutine(trailCo);

        // 물리 초기화 (이전 사용 흔적 제거)
        if (itemRig != null)
        {
            itemRig.linearVelocity = Vector2.zero;   // 2022+에선 linearVelocity, 구버전이면 velocity 사용
            itemRig.angularVelocity = 0f;
        }

        // ---- Trail 초기화 포인트 ----
        if (trail != null)
        {
            trail.emitting = false;  // 먼저 끄고
            trail.Clear();           // 즉시 모든 세그먼트 삭제
        }
        // 한 번의 물리 프레임 이후 다시 켠다(스폰 텔레포트 잔상 방지)
        if (!global::NightCastle.CommonVFX.NCSoulLight.Begin(this, soulValue))
            trailCo = StartCoroutine(ReenableTrailNextFixedUpdate());

        // 드롭 애니메이션 시작
        dropCo = StartCoroutine(IDropAnimation());
    }

    private IEnumerator ReenableTrailNextFixedUpdate()
    {
        // 활성화 순간의 위치 변경이 꼬리로 그려지지 않도록 한 프레임 대기
        yield return new WaitForFixedUpdate();
        if (trail != null && gameObject.activeInHierarchy)
            trail.emitting = true;
    }

    private IEnumerator IDropAnimation()
    {
        if (itemRig != null)
        {
            // AddForce 전에 항상 속도는 0으로
            itemRig.linearVelocity = Vector2.zero;
            itemRig.angularVelocity = 0f;

            float randomForce = Random.Range(-100, 100);
            itemRig.AddForce(new Vector2(randomForce, dropForce));
        }

        yield return new WaitForSeconds(dropableTime);
        dropFinish = true; // 이제 플레이어에게 서서히 끌림
        canPickup = true; // 이제 집을 수 있음
    }

    private void FixedUpdate()
    {
        if (!dropFinish) return;
        if (DataBase.Instance.playerController == null || itemRig == null) return;

        Vector2 oldPos = transform.position;
        Vector2 playerPos = (Vector2)DataBase.Instance.playerController.transform.position + new Vector2(0f, 0.6f);
        Vector2 targetPos = Vector2.MoveTowards(oldPos, playerPos, moveSpeed * Time.fixedDeltaTime);
        itemRig.MovePosition(targetPos);
    }

    private void OnTriggerEnter2D(Collider2D other) => TryPickup(other);
    private void OnTriggerStay2D(Collider2D other) => TryPickup(other); // <- 겹친 상태에서 canPickup 전환 대비

    private void TryPickup(Collider2D other)
    {
        if (!canPickup) return;
        if (!other.CompareTag("PlayerBody")) return;
        canPickup = false; // NC Common VFX · one reward per lease

        // 획득 처리
        SoundManager.Instance.PlaySound2D("getSoul", 0f, false, SoundType.SFX);
        DataBase.Instance.CalculateSoul(Mathf.Max(1, soulValue));
        try { global::NightCastle.CommonVFX.NCSoulLight.Collected(this); }
        catch (System.Exception ex) { Debug.LogException(ex, this); }

        ReleaseObject(); // 풀 복귀
    }

    private void OnDisable()
    {
        // 코루틴 정리
        if (dropCo != null) StopCoroutine(dropCo);
        if (trailCo != null) StopCoroutine(trailCo);
        dropCo = trailCo = null;

        dropFinish = false;
        canPickup = false;

        if (itemRig != null)
        {
            itemRig.linearVelocity = Vector2.zero;
            itemRig.angularVelocity = 0f;
        }

        // 비활성화 시에도 트레일을 지워 다음 재사용 대비
        if (trail != null)
        {
            trail.emitting = false;
            trail.Clear();
        }
    }
}
