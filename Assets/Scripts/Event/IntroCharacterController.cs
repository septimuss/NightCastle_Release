using UnityEngine;

public class IntroCharacterController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float runSpeed;

    private const float LegacyFixedStep = 0.02f;

    private void Awake()
    {
        if (TryGetComponent<Rigidbody2D>(out var rb))
        {
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
    }

    private void Start()
    {
        if (animator != null)
        {
            animator.SetBool("run", true);
        }
    }

    private void Update()
    {
        float unitsPerSec = runSpeed / LegacyFixedStep;
        transform.Translate(new Vector3(unitsPerSec * Time.deltaTime, 0f, 0f));
    }
}
