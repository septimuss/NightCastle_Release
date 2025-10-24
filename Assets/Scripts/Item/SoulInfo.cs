using System.Collections;
using UnityEngine;

public class SoulInfo : PoolAble
{
    [Header("Soul Animation")]
    [SerializeField] private int dropForce = 250;
    [SerializeField] private float dropableTime = 0.35f; // 이 시간 이후부터 플레이어에게 끌림
    [SerializeField] private float moveSpeed = 12f;

    private bool dropFinish;
    private bool canPickup;
    private Rigidbody2D itemRig;
    private Coroutine coroutine;

    private void Awake()
    {
        TryGetComponent(out itemRig);
    }

    private void OnEnable()
    {
        canPickup = false;
        dropFinish = false;
        if (coroutine != null) StopCoroutine(coroutine);
        coroutine = StartCoroutine(IDropAnimation());
    }

    private IEnumerator IDropAnimation()
    {
        if (itemRig != null)
        {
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

        // 획득 처리
        SoundManager.Instance.PlaySound2D("getSoul", 0f, false, SoundType.SFX);
        DataBase.Instance.CalculateSoul(1);

        ReleaseObject(); // 풀 복귀
    }

    private void OnDisable()
    {
        dropFinish = false;
        canPickup = false;
        if (itemRig != null) itemRig.linearVelocity = Vector2.zero;
        if (coroutine != null) StopCoroutine(coroutine);
    }
}
