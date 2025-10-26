using UnityEngine;

[System.Serializable]
public sealed class PlatformRef2D
{
    public Rigidbody2D rb;
    public PlatformVelocityProvider2D provider; // (키네틱용) 속도 계산 컴포넌트

    // 인스펙터에 유용한 읽기 전용 표시
    public bool HasAny => (provider != null) || (rb != null);

    public float GetVy()
    {
        if (provider != null) return provider.Velocity.y;
        if (rb != null) return rb.linearVelocity.y; // Unity 6 기준
        return 0f;
    }

    public void BindFromCollider(Collider2D col)
    {
        // 자식 콜라이더/부모 RB 케이스 모두 커버
        rb = col.attachedRigidbody ? col.attachedRigidbody : col.GetComponentInParent<Rigidbody2D>();
        provider = col.GetComponentInParent<PlatformVelocityProvider2D>();
    }

    public void Clear()
    {
        rb = null;
        provider = null;
    }
}
