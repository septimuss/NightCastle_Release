using UnityEngine;
using UnityEngine.UI;

public class WaveTimerNeedleUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform trackRect;   // 바(트랙)
    [SerializeField] private RectTransform needle;      // 바늘

    [Header("Layout")]
    [SerializeField] private float leftPadding = 0f;
    [SerializeField] private float rightPadding = 0f;

    [Header("Motion")]
    [SerializeField] private bool smoothNeedle = true;
    [SerializeField] private float needleSmoothTime = 0.12f;

    [Header("Visibility (optional)")]
    [SerializeField] private CanvasGroup wholeBarCanvasGroup;

    // 내부 상태
    private WaveManager source;     // WaveManager를 외부에서 Bind
    private float currentT01;
    private float vel;
    private bool isVisible;         // 현재 UI 표시 상태

    #region Public API (WaveManager에서 호출)
    /// <summary>WaveManager를 연결하고, 바로 표시/초기화한다.</summary>
    public void Bind(WaveManager manager, bool snapToStart = true, bool show = true)
    {
        source = manager;
        if (show) Show(); else Hide();

        if (snapToStart)
        {
            currentT01 = 0f;
            if (needle != null && trackRect != null) PlaceNeedle(currentT01);
        }
        enabled = true; // Update 활성화
    }

    /// <summary>UI를 숨기고, 소스 연결을 끊는다.</summary>
    public void Unbind(bool hide = true)
    {
        if (hide) Hide();
        source = null;
        enabled = false; // Update 비활성화
    }

    /// <summary>UI 표시</summary>
    public void Show()
    {
        isVisible = true;
        if (wholeBarCanvasGroup != null)
        {
            wholeBarCanvasGroup.alpha = 1f;
            wholeBarCanvasGroup.blocksRaycasts = true;
            wholeBarCanvasGroup.interactable = true;
        }
        else gameObject.SetActive(true);
    }

    /// <summary>UI 숨김</summary>
    public void Hide()
    {
        isVisible = false;
        if (wholeBarCanvasGroup != null)
        {
            wholeBarCanvasGroup.alpha = 0f;
            wholeBarCanvasGroup.blocksRaycasts = false;
            wholeBarCanvasGroup.interactable = false;
        }
        else gameObject.SetActive(false);
    }

    /// <summary>바늘을 즉시 0 또는 1 위치로 스냅</summary>
    public void SnapTo(float t01)
    {
        currentT01 = Mathf.Clamp01(t01);
        if (needle != null && trackRect != null) PlaceNeedle(currentT01);
    }
    #endregion

    private void Reset()
    {
        if (trackRect == null) trackRect = GetComponent<RectTransform>();
    }

    private void Awake()
    {
        // 기본적으로 비활성화(소스 바인드 전엔 돌지 않도록)
        enabled = false;
        if (needle == null) Debug.LogWarning("[WaveTimerNeedleUI] needle 참조가 필요합니다.");
        if (trackRect == null) Debug.LogWarning("[WaveTimerNeedleUI] trackRect 참조가 필요합니다.");
    }

    private void Update()
    {
        if (!isVisible || source == null || needle == null || trackRect == null)
            return;

        float end = Mathf.Max(0.0001f, source.waveEndTime);
        float now = Mathf.Clamp(source.CurrentWaveTimer, 0f, end);
        float targetT01 = now / end;

        if (smoothNeedle)
            currentT01 = Mathf.SmoothDamp(currentT01, targetT01, ref vel, needleSmoothTime);
        else
            currentT01 = targetT01;

        PlaceNeedle(currentT01);

        // 웨이브가 끝났다면(타이머가 end에 도달) 자동으로 1.0에 스냅(선택)
        // if (Mathf.Approximately(now, end)) SnapTo(1f);
    }

    private void OnRectTransformDimensionsChange()
    {
        if (needle != null && trackRect != null)
            PlaceNeedle(currentT01);
    }

    private void PlaceNeedle(float t01)
    {
        t01 = Mathf.Clamp01(t01);

        float usableWidth = trackRect.rect.width - leftPadding - rightPadding;
        if (usableWidth < 0f) usableWidth = 0f;

        float leftX = -trackRect.rect.width * 0.5f + leftPadding;
        float x = leftX + usableWidth * t01;

        var pos = needle.anchoredPosition;
        pos.x = x;
        needle.anchoredPosition = pos;
    }
}
