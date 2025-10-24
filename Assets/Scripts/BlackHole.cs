using UnityEngine;
using System.Collections;

public class BlackHole : MonoBehaviour
{
    private PlayerController playerController;
    private PointEffector2D pointEffector;
    public float forceMagnitude;

    void Awake()
    {
        pointEffector = GetComponent<PointEffector2D>();
    }
    public void SetOriginForceMagnithde(float force)
    {
        forceMagnitude = force;
    }

    // 블랙홀 힘 조절 (0~1 비율로)
    public void SetBlackHoleStrength(float strength)
    {
        if (pointEffector != null)
        {
            pointEffector.forceMagnitude = forceMagnitude * Mathf.Clamp01(strength);
        }
    }

    // 블랙홀 완전 켜기/끄기
    public void SetBlackHoleActive(bool active)
    {
        SetBlackHoleStrength(active ? 1f : 0f);
    }

    // 점진적 힘 변화 (코루틴)
    public void SetBlackHoleStrengthOverTime(float targetStrength, float duration)
    {
        StartCoroutine(ChangeStrengthCoroutine(targetStrength, duration));
    }

    private IEnumerator ChangeStrengthCoroutine(float targetStrength, float duration)
    {
        float startStrength = pointEffector.forceMagnitude / forceMagnitude;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float currentStrength = Mathf.Lerp(startStrength, targetStrength, t);
            SetBlackHoleStrength(currentStrength);
            yield return null;
        }

        SetBlackHoleStrength(targetStrength);
    }

    public bool IsActive => pointEffector != null && pointEffector.forceMagnitude > 0f;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("PlayerBody"))
        {
            if (other.TryGetComponent(out playerController))
            {
                playerController.groundFix = false;
            }
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("PlayerBody"))
        {
            if (playerController != null)
            {
                playerController.groundFix = true;
            }
        }
    }
}