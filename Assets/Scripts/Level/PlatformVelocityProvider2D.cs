using UnityEngine;

public class PlatformVelocityProvider2D : MonoBehaviour
{
    public Vector2 Velocity { get; private set; }

    Rigidbody2D rb;
    Vector3 lastPos;

    void Awake()
    {
        TryGetComponent(out rb);
        lastPos = transform.position;
    }

    void FixedUpdate()
    {
        if (rb != null && rb.bodyType != RigidbodyType2D.Static)
        {
            // 있더라도 키네틱이면 거의 0일 수 있으니 transform 델타로 보정
            var vByRb = (Vector2)rb.linearVelocity;
            var vByTf = (Vector2)((transform.position - lastPos) / Time.fixedDeltaTime);
            // 어느 쪽이든 0만 나오지 않도록 둘 중 큰 쪽 채택
            Velocity = (vByRb.sqrMagnitude > 0.0001f) ? vByRb : vByTf;
        }
        else
        {
            Velocity = (transform.position - lastPos) / Time.fixedDeltaTime;
        }
        lastPos = transform.position;
    }
}
