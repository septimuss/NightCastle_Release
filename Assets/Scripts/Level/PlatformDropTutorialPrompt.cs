using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 원웨이 플랫폼 위에 에녹(플레이어)이 일정 시간 이상 서 있을 때
/// [방향키 하단] + [점프 키] 조합을 Silver 스프라이트 글리프로 표시하고,
/// 접지가 해제되면 점진적으로 사라지게 하는 튜토리얼 프롬프트 컨트롤러.
/// </summary>
[DisallowMultipleComponent]
public class PlatformDropTutorialPrompt : MonoBehaviour
{
    public enum PromptState
    {
        Hidden = 0,
        WaitingDelay = 1,
        FadingIn = 2,
        Floating = 3,
        FadingOut = 4
    }

    public const float PixelsPerUnit = 16f;
    public const string DefaultDownActionPath = "Player/Down";
    public const string DefaultJumpActionPath = "Player/Jump";
    public const string DefaultJoinSeparator = " <size=114>+</size> ";
    public const string DefaultFallbackMarkup = "<sprite name=\"key_down\"> <size=114>+</size> <sprite name=\"key_spc\">";

    [Header("References")]
    [SerializeField] private Transform promptRoot;
    [SerializeField] private CanvasGroup promptCanvasGroup;
    [SerializeField] private TMP_Text promptText;

    [Header("Timing")]
    [Tooltip("에녹이 플랫폼 위에 접지한 뒤 표시가 시작되기까지의 대기 시간(초)")]
    [SerializeField, Min(0f)] private float showDelay = 2.0f;

    [Tooltip("투명도 0 -> 1 페이드 인 소요 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeInDuration = 0.5f;

    [Tooltip("투명도 현재값 -> 0 페이드 아웃 소요 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeOutDuration = 0.35f;

    [Header("Floating Animation")]
    [Tooltip("플로팅 상하 진폭 (PPU=16 기준 0.125 = 2도트, 0.1875 = 3도트)")]
    [SerializeField, Min(0f)] private float floatAmplitude = 0.125f;

    [Tooltip("플로팅 애니메이션 속도 (라디안/초)")]
    [SerializeField, Min(0f)] private float floatSpeed = 3.0f;

    [Tooltip("키 표시 오브젝트의 기본 로컬 위치 오프셋 (플랫폼 상단 중앙 기준)")]
    [SerializeField] private Vector3 promptLocalOffset = new Vector3(0f, 1.875f, 0f);

    [Tooltip("플로팅 이동 시 1/16 단위 픽셀 스냅 적용 여부")]
    [SerializeField] private bool pixelSnapFloating = true;

    [Header("Prompt Glyphs")]
    [SerializeField] private string downActionPath = DefaultDownActionPath;
    [SerializeField] private string jumpActionPath = DefaultJumpActionPath;
    [SerializeField] private string joinSeparator = DefaultJoinSeparator;
    [SerializeField] private string fallbackMarkup = DefaultFallbackMarkup;

    [Header("Grounding Filter")]
    [SerializeField] private string playerTag = "PlayerBody";
    [SerializeField, Min(0f)] private float topSurfaceTolerance = 0.16f;
    [SerializeField, Range(0f, 1f)] private float minContactNormalY = 0.5f;

    private Collider2D platformCollider;
    private readonly HashSet<Collider2D> touchingPlayerColliders = new HashSet<Collider2D>();
    private readonly List<Collider2D> staleColliderBuffer = new List<Collider2D>(4);
    private readonly ContactPoint2D[] contactBuffer = new ContactPoint2D[8];

    private PlayerGroundCheck trackedGroundCheck;
    private Rigidbody2D trackedBody;
    private InputGlyphManager subscribedGlyphManager;

    private PromptState state = PromptState.Hidden;
    private float delayTimer;
    private float regroundDelayTimer;
    private float floatTimer;
    private float currentAlpha;
    private float currentFloatOffsetY;

    public PromptState CurrentState => state;
    public float CurrentAlpha => currentAlpha;
    public float DelayTimer => delayTimer;
    public float ShowDelay
    {
        get => showDelay;
        set => showDelay = Mathf.Max(0f, value);
    }
    public float FadeInDuration
    {
        get => fadeInDuration;
        set => fadeInDuration = Mathf.Max(0.01f, value);
    }
    public float FadeOutDuration
    {
        get => fadeOutDuration;
        set => fadeOutDuration = Mathf.Max(0.01f, value);
    }
    public float FloatAmplitude
    {
        get => floatAmplitude;
        set => floatAmplitude = Mathf.Max(0f, value);
    }
    public float FloatSpeed
    {
        get => floatSpeed;
        set => floatSpeed = Mathf.Max(0f, value);
    }
    public Vector3 PromptLocalOffset
    {
        get => promptLocalOffset;
        set
        {
            promptLocalOffset = value;
            ApplyPromptPosition(currentFloatOffsetY);
        }
    }
    public bool PixelSnapFloating
    {
        get => pixelSnapFloating;
        set => pixelSnapFloating = value;
    }
    public Transform PromptRoot => promptRoot;
    public CanvasGroup PromptCanvasGroup => promptCanvasGroup;
    public TMP_Text PromptText => promptText;
    public bool IsPlayerGroundedOnPlatform => EvaluateGroundedState();

    private void Awake()
    {
        TryGetComponent(out platformCollider);
        ResolvePromptReferencesIfNeeded();
        ResetVisualAndState();
    }

    private void OnEnable()
    {
        if (platformCollider == null)
        {
            TryGetComponent(out platformCollider);
        }

        ResolvePromptReferencesIfNeeded();
        ResetVisualAndState();
        SubscribeGlyphEvents();
        RefreshPromptText();
    }

    private void OnDisable()
    {
        UnsubscribeGlyphEvents();
        ClearTrackedPlayer();
        ResetVisualAndState();
    }

    private void OnDestroy()
    {
        UnsubscribeGlyphEvents();
    }

    private void Update()
    {
        bool groundedOnTop = EvaluateGroundedState();
        StepStateMachine(Time.deltaTime, groundedOnTop);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        ProcessPlayerCollision(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        ProcessPlayerCollision(collision);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision == null || collision.collider == null)
        {
            return;
        }

        if (touchingPlayerColliders.Remove(collision.collider) && touchingPlayerColliders.Count == 0)
        {
            trackedGroundCheck = null;
            trackedBody = null;
        }
    }

    /// <summary>
    /// 상태 머신을 지정된 델타 시간과 접지 여부로 1스텝 진행한다.
    /// (런타임 Update 및 에디터 단위 테스트 공용)
    /// </summary>
    public void StepStateMachine(float deltaTime, bool isGroundedOnTop)
    {
        float dt = Mathf.Max(0f, deltaTime);

        switch (state)
        {
            case PromptState.Hidden:
                delayTimer = 0f;
                regroundDelayTimer = 0f;
                floatTimer = 0f;
                currentFloatOffsetY = 0f;
                if (currentAlpha > 0f)
                {
                    currentAlpha = 0f;
                    ApplyAlpha(0f);
                }
                ApplyPromptPosition(0f);

                if (isGroundedOnTop)
                {
                    if (showDelay <= 0f)
                    {
                        state = PromptState.FadingIn;
                    }
                    else
                    {
                        state = PromptState.WaitingDelay;
                    }
                }
                break;

            case PromptState.WaitingDelay:
                if (!isGroundedOnTop)
                {
                    delayTimer = 0f;
                    state = PromptState.Hidden;
                    break;
                }

                delayTimer += dt;
                if (delayTimer >= showDelay)
                {
                    delayTimer = showDelay;
                    floatTimer = 0f;
                    currentFloatOffsetY = 0f;
                    ApplyPromptPosition(0f);
                    state = PromptState.FadingIn;
                }
                break;

            case PromptState.FadingIn:
                if (!isGroundedOnTop)
                {
                    regroundDelayTimer = 0f;
                    state = PromptState.FadingOut;
                    break;
                }

                ApplyPromptPosition(currentFloatOffsetY);
                float inStep = dt / Mathf.Max(fadeInDuration, 0.01f);
                currentAlpha = Mathf.MoveTowards(currentAlpha, 1f, inStep);
                ApplyAlpha(currentAlpha);

                if (currentAlpha >= 1f)
                {
                    currentAlpha = 1f;
                    ApplyAlpha(1f);
                    floatTimer = 0f;
                    currentFloatOffsetY = 0f;
                    ApplyPromptPosition(0f);
                    state = PromptState.Floating;
                }
                break;

            case PromptState.Floating:
                if (!isGroundedOnTop)
                {
                    regroundDelayTimer = 0f;
                    state = PromptState.FadingOut;
                    break;
                }

                if (currentAlpha < 1f)
                {
                    currentAlpha = 1f;
                    ApplyAlpha(1f);
                }

                floatTimer += dt;
                float rawOffsetY = Mathf.Sin(floatTimer * floatSpeed) * floatAmplitude;
                currentFloatOffsetY = pixelSnapFloating ? SnapToPixelGrid(rawOffsetY) : rawOffsetY;
                ApplyPromptPosition(currentFloatOffsetY);
                break;

            case PromptState.FadingOut:
                float outStep = dt / Mathf.Max(fadeOutDuration, 0.01f);
                currentAlpha = Mathf.MoveTowards(currentAlpha, 0f, outStep);
                ApplyAlpha(currentAlpha);

                if (isGroundedOnTop)
                {
                    regroundDelayTimer += dt;
                    if (regroundDelayTimer >= showDelay && currentAlpha > 0f)
                    {
                        delayTimer = showDelay;
                        regroundDelayTimer = 0f;
                        state = PromptState.FadingIn;
                        break;
                    }
                }
                else
                {
                    regroundDelayTimer = 0f;
                }

                if (currentAlpha <= 0f)
                {
                    currentAlpha = 0f;
                    ApplyAlpha(0f);
                    floatTimer = 0f;
                    currentFloatOffsetY = 0f;
                    ApplyPromptPosition(0f);

                    if (isGroundedOnTop)
                    {
                        delayTimer = regroundDelayTimer;
                        regroundDelayTimer = 0f;
                        state = delayTimer >= showDelay ? PromptState.FadingIn : PromptState.WaitingDelay;
                    }
                    else
                    {
                        delayTimer = 0f;
                        regroundDelayTimer = 0f;
                        state = PromptState.Hidden;
                    }
                }
                break;
        }
    }

    /// <summary>
    /// 현재 활성 입력 장치(키보드/게임패드) 및 리바인딩에 맞춰 키 프롬프트 글리프를 갱신한다.
    /// </summary>
    public void RefreshPromptText()
    {
        if (promptText == null)
        {
            return;
        }

        InputGlyphManager manager = EnsureSubscribedGlyphManager();
        if (promptText.spriteAsset == null && TMP_Settings.defaultSpriteAsset == null && manager != null)
        {
            TMP_SpriteAsset spriteAsset = manager.GetSpriteAsset();
            if (spriteAsset != null)
            {
                promptText.spriteAsset = spriteAsset;
            }
        }

        string formatted = BuildPromptMarkup(manager);
        if (!string.Equals(promptText.text, formatted, StringComparison.Ordinal))
        {
            promptText.text = formatted;
        }
    }

    public static float SnapToPixelGrid(float value)
    {
        return Mathf.Round(value * PixelsPerUnit) / PixelsPerUnit;
    }

    private string BuildPromptMarkup(InputGlyphManager manager)
    {
        if (manager != null)
        {
            string downGlyph = manager.GetGlyphMarkup(downActionPath);
            string jumpGlyph = manager.GetGlyphMarkup(jumpActionPath);

            if (!string.IsNullOrEmpty(downGlyph) && !string.IsNullOrEmpty(jumpGlyph))
            {
                return downGlyph + (joinSeparator ?? DefaultJoinSeparator) + jumpGlyph;
            }
        }

        return string.IsNullOrEmpty(fallbackMarkup) ? DefaultFallbackMarkup : fallbackMarkup;
    }

    private void ProcessPlayerCollision(Collision2D collision)
    {
        if (collision == null || collision.collider == null || !IsPlayerObject(collision.gameObject, collision.collider))
        {
            return;
        }

        if (IsTopSurfaceCollision(collision))
        {
            touchingPlayerColliders.Add(collision.collider);

            if (trackedGroundCheck == null)
            {
                collision.gameObject.TryGetComponent(out trackedGroundCheck);
            }

            if (trackedBody == null)
            {
                trackedBody = collision.rigidbody;
            }
        }
        else if (touchingPlayerColliders.Remove(collision.collider) && touchingPlayerColliders.Count == 0)
        {
            trackedGroundCheck = null;
            trackedBody = null;
        }
    }

    private bool IsPlayerObject(GameObject go, Collider2D col)
    {
        if (string.IsNullOrEmpty(playerTag))
        {
            return false;
        }

        if (go != null && go.CompareTag(playerTag))
        {
            return true;
        }

        return col != null && col.CompareTag(playerTag);
    }

    private bool IsTopSurfaceCollision(Collision2D collision)
    {
        if (collision == null || collision.collider == null)
        {
            return false;
        }

        if (!IsColliderAboveTopSurface(collision.collider))
        {
            return false;
        }

        int count = collision.GetContacts(contactBuffer);
        if (count <= 0)
        {
            return false;
        }

        // Unity 2D OnCollision*: ContactPoint2D.normal은 incoming collider(플레이어) -> this collider(플랫폼) 방향을 가리킨다.
        // 따라서 플레이어가 위에서 플랫폼 상단을 누를 때 normal.y는 -1.0에 가깝다.
        for (int i = 0; i < count; i++)
        {
            if (contactBuffer[i].normal.y <= -minContactNormalY)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsColliderAboveTopSurface(Collider2D playerCollider)
    {
        if (playerCollider == null)
        {
            return false;
        }

        if (platformCollider == null)
        {
            return true;
        }

        Bounds platformBounds = platformCollider.bounds;
        Bounds playerBounds = playerCollider.bounds;

        if (playerBounds.min.y < platformBounds.max.y - topSurfaceTolerance)
        {
            return false;
        }

        bool horizontalOverlap =
            playerBounds.max.x > platformBounds.min.x + 0.01f &&
            playerBounds.min.x < platformBounds.max.x - 0.01f;

        return horizontalOverlap;
    }

    private bool EvaluateGroundedState()
    {
        if (touchingPlayerColliders.Count == 0)
        {
            return false;
        }

        staleColliderBuffer.Clear();
        bool anyValidTopContact = false;

        foreach (Collider2D col in touchingPlayerColliders)
        {
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
            {
                staleColliderBuffer.Add(col);
                continue;
            }

            if (platformCollider != null && !platformCollider.IsTouching(col))
            {
                staleColliderBuffer.Add(col);
                continue;
            }

            if (IsColliderAboveTopSurface(col))
            {
                anyValidTopContact = true;
            }
        }

        for (int i = 0; i < staleColliderBuffer.Count; i++)
        {
            touchingPlayerColliders.Remove(staleColliderBuffer[i]);
        }

        if (touchingPlayerColliders.Count == 0)
        {
            trackedGroundCheck = null;
            trackedBody = null;
            return false;
        }

        if (!anyValidTopContact)
        {
            return false;
        }

        if (trackedGroundCheck != null)
        {
            return trackedGroundCheck.grounded;
        }

        if (trackedBody != null && trackedBody.linearVelocity.y > 0.1f)
        {
            return false;
        }

        return true;
    }

    private void ClearTrackedPlayer()
    {
        touchingPlayerColliders.Clear();
        staleColliderBuffer.Clear();
        trackedGroundCheck = null;
        trackedBody = null;
    }

    private void ResetVisualAndState()
    {
        state = PromptState.Hidden;
        delayTimer = 0f;
        regroundDelayTimer = 0f;
        floatTimer = 0f;
        currentAlpha = 0f;
        currentFloatOffsetY = 0f;

        ApplyPromptPosition(0f);
        ApplyAlpha(0f);
    }

    private void ResolvePromptReferencesIfNeeded()
    {
        if (promptCanvasGroup == null)
        {
            promptCanvasGroup = GetComponentInChildren<CanvasGroup>(true);
        }

        if (promptRoot == null && promptCanvasGroup != null)
        {
            promptRoot = promptCanvasGroup.transform;
        }

        if (promptText == null)
        {
            promptText = GetComponentInChildren<TMP_Text>(true);
        }

        if (promptRoot == null && promptText != null)
        {
            promptRoot = promptText.transform;
        }
    }

    private void ApplyPromptPosition(float offsetY)
    {
        if (promptRoot == null)
        {
            return;
        }

        Vector3 target = promptLocalOffset;
        target.y += offsetY;
        promptRoot.localPosition = target;
    }

    private void ApplyAlpha(float alpha)
    {
        float clamped = Mathf.Clamp01(alpha);

        if (promptCanvasGroup != null)
        {
            promptCanvasGroup.alpha = clamped;
        }
        else if (promptText != null)
        {
            promptText.alpha = clamped;
        }
    }

    private void SubscribeGlyphEvents()
    {
        InputGlyphManager.OnManagerInitialized -= HandleGlyphManagerInitialized;
        InputGlyphManager.OnManagerInitialized += HandleGlyphManagerInitialized;
        EnsureSubscribedGlyphManager();
    }

    private void UnsubscribeGlyphEvents()
    {
        InputGlyphManager.OnManagerInitialized -= HandleGlyphManagerInitialized;

        if (subscribedGlyphManager != null)
        {
            subscribedGlyphManager.OnGlyphsChanged -= HandleGlyphsChanged;
            subscribedGlyphManager = null;
        }
    }

    private InputGlyphManager EnsureSubscribedGlyphManager()
    {
        if (subscribedGlyphManager != null)
        {
            return subscribedGlyphManager;
        }

        InputGlyphManager manager = InputGlyphManager.EnsureInstance();
        if (manager != null && isActiveAndEnabled)
        {
            subscribedGlyphManager = manager;
            subscribedGlyphManager.OnGlyphsChanged -= HandleGlyphsChanged;
            subscribedGlyphManager.OnGlyphsChanged += HandleGlyphsChanged;
        }

        return manager;
    }

    private void HandleGlyphManagerInitialized(InputGlyphManager manager)
    {
        if (this == null || !isActiveAndEnabled || manager == null)
        {
            return;
        }

        if (subscribedGlyphManager != manager)
        {
            if (subscribedGlyphManager != null)
            {
                subscribedGlyphManager.OnGlyphsChanged -= HandleGlyphsChanged;
            }

            subscribedGlyphManager = manager;
            subscribedGlyphManager.OnGlyphsChanged -= HandleGlyphsChanged;
            subscribedGlyphManager.OnGlyphsChanged += HandleGlyphsChanged;
        }

        RefreshPromptText();
    }

    private void HandleGlyphsChanged()
    {
        if (this == null || !isActiveAndEnabled)
        {
            return;
        }

        RefreshPromptText();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        showDelay = Mathf.Max(0f, showDelay);
        fadeInDuration = Mathf.Max(0.01f, fadeInDuration);
        fadeOutDuration = Mathf.Max(0.01f, fadeOutDuration);
        floatAmplitude = Mathf.Max(0f, floatAmplitude);
        floatSpeed = Mathf.Max(0f, floatSpeed);
        topSurfaceTolerance = Mathf.Max(0f, topSurfaceTolerance);

        if (!Application.isPlaying && promptRoot != null)
        {
            promptRoot.localPosition = promptLocalOffset;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 worldCenter = transform.TransformPoint(promptLocalOffset);
        Gizmos.color = new Color(1f, 0.9f, 0.35f, 0.85f);
        Gizmos.DrawWireCube(worldCenter, new Vector3(2.875f, 0.75f, 0.05f));

        if (floatAmplitude > 0f)
        {
            Gizmos.color = new Color(0.4f, 0.85f, 1f, 0.65f);
            Vector3 top = transform.TransformPoint(promptLocalOffset + Vector3.up * floatAmplitude);
            Vector3 bottom = transform.TransformPoint(promptLocalOffset - Vector3.up * floatAmplitude);
            Gizmos.DrawLine(bottom, top);
        }
    }
#endif
}
