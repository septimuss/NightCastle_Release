using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class UIPulseWhenActive : MonoBehaviour
{
    [SerializeField] private float alphaMin = 0.6f;
    [SerializeField] private float alphaMax = 1f;
    [SerializeField] private float scaleMin = 0.95f;
    [SerializeField] private float scaleMax = 1.05f;
    [SerializeField] private float cycleSeconds = 1.2f; // 왕복 한 사이클

    private CanvasGroup cg;
    private RectTransform rt;
    private float t;

    private void Awake()
    {
        cg = GetComponent<CanvasGroup>();
        rt = GetComponent<RectTransform>();
    }

    private void OnEnable() => t = 0f;

    private void Update()
    {
        t += Time.unscaledDeltaTime; // UI 연출은 보통 unscaled 권장
        float phase = 0.5f * (1f + Mathf.Sin((t / cycleSeconds) * Mathf.PI * 2f));

        if (cg) cg.alpha = Mathf.Lerp(alphaMin, alphaMax, phase);
        if (rt) rt.localScale = Vector3.one * Mathf.Lerp(scaleMin, scaleMax, phase);
    }
}
