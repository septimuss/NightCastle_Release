using UnityEngine;

public class AttackCollider : MonoBehaviour
{
    public BibleSource bibleSource;
    public BibleAttack bibleAttack = BibleAttack.Contact;
    [Header("Preset/Layer")]
    [Tooltip("이 콜라이더가 속한 Animator Layer Index (Base=0, Sub=1...)")]
    public int layerID = 0;
    [SerializeField] public bool fromPlayer;
    [SerializeField] public bool isBodyCollider;
    [SerializeField] public float forcePowerX = 0f;
    [SerializeField] public float forcePowerY = 0f;
    [SerializeField] public float damageMultiplier = 1f;
    [HideInInspector] public Combat combat;
    [HideInInspector] public StatsManager ownerStats;
    public System.Action<AttackCollider> OnHitWithSource; // 소스까지 같이 넘기는 이벤트 (신규)

    void Awake()
    {
        // Combat 캐싱 전에라도, 부모에서 StatsManager를 찾아 기본 Owner를 잡아둔다.
        if (ownerStats == null)
            ownerStats = GetComponentInParent<StatsManager>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if(combat != null)
        {
            combat.ColliderDetected = collision; // 콜라이더에 들어온 충돌체를 combat 클래스의 ColliderDetected 변수에 캐싱
            combat.HitPosition = collision.transform.position;  // 추가: 위치 저장
            combat.activeForceX = forcePowerX;
            combat.activeForceY = forcePowerY;
            combat.isBodyCollider = isBodyCollider;
            combat.activeDamageMultiplier = Mathf.Max(0f, damageMultiplier);
            OnHitWithSource?.Invoke(this); // 누가 보냈는지 전달
        }
    }
}

