using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialOverlayUI : MonoBehaviour
{
    private enum TrackingMode
    {
        None = 0,
        MessageOnly = 1,
        RectTarget = 2,
        RectTargets = 3,
        WorldTarget = 4
    }

    [Header("Canvas & Container")]
    [SerializeField] private Canvas overlayCanvas;
    [SerializeField] private RectTransform overlayRoot;
    [SerializeField] private int overlaySortingOrder = 500;

    [Header("4-Way Dimmed Mask")]
    [SerializeField] private Image dimTop;
    [SerializeField] private Image dimBottom;
    [SerializeField] private Image dimLeft;
    [SerializeField] private Image dimRight;
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.65f);

    [Header("Highlight Frame & Arrow")]
    [SerializeField] private Image highlightFrame;
    [SerializeField] private Image arrowImage;
    [SerializeField] private Sprite frameSpriteOverride = null;
    [SerializeField] private Sprite arrowSpriteOverride = null;
    [SerializeField] private Color frameColor = new Color(1f, 0.88f, 0.45f, 1f);
    [SerializeField] private Color arrowColor = new Color(1f, 0.92f, 0.45f, 1f);
    [SerializeField] private float frameOutset = 4f;
    [SerializeField] private Vector2 arrowSize = new Vector2(36f, 36f);
    [SerializeField] private float arrowOffset = 20f;
    [SerializeField] private float arrowBobAmplitude = 8f;
    [SerializeField] private float arrowBobSpeed = 5f;
    [Tooltip("Base Z rotation (degrees) when arrowSpriteOverride points downward by default.")]
    [SerializeField] private float arrowSpriteBaseRotation = 0f;

    [Header("Message Box")]
    [SerializeField] private RectTransform messageBoxRect;
    [SerializeField] private Image messageBoxBg;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Sprite messageBgSpriteOverride = null;
    [SerializeField] private Color messageBgColor = new Color(0.08f, 0.08f, 0.12f, 0.92f);
    [SerializeField] private Color messageTextColor = Color.white;
    [SerializeField] private float messageMaxWidth = 960f;
    [SerializeField] private float messageMinHeight = 104f;
    [SerializeField] private Vector2 messagePadding = new Vector2(36f, 22f);
    [SerializeField] private float messageVerticalMargin = 88f;

    private readonly Vector3[] worldCorners = new Vector3[4];
    private readonly List<RectTransform> multiTargets = new List<RectTransform>();

    private bool initialized;
    private bool isVisible;
    private TrackingMode trackingMode = TrackingMode.None;
    private RectTransform trackedRectTarget;
    private Transform trackedWorldTarget;
    private Vector2 targetPadding;
    private Vector2 worldBoxSize;
    private Vector2 worldScreenOffset;
    private TutorialArrowDirection arrowDirection = TutorialArrowDirection.Down;

    private Texture2D placeholderFrameTexture;
    private Sprite placeholderFrameSprite;
    private Texture2D placeholderArrowTexture;
    private Sprite placeholderArrowSprite;

    public bool IsVisible => isVisible;

    private void Awake()
    {
        EnsureInitialized();
        if (!isVisible)
        {
            SetOverlayVisualsActive(false);
        }
    }

    private void OnEnable()
    {
        ApplyCanvasSorting();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying && initialized)
        {
            ApplyCanvasSorting();
            ApplySpriteOverrides();
            DisableAllRaycastTargets();
        }
    }
#endif

    private void OnDestroy()
    {
        if (placeholderFrameSprite != null)
        {
            Destroy(placeholderFrameSprite);
            placeholderFrameSprite = null;
        }
        if (placeholderFrameTexture != null)
        {
            Destroy(placeholderFrameTexture);
            placeholderFrameTexture = null;
        }
        if (placeholderArrowSprite != null)
        {
            Destroy(placeholderArrowSprite);
            placeholderArrowSprite = null;
        }
        if (placeholderArrowTexture != null)
        {
            Destroy(placeholderArrowTexture);
            placeholderArrowTexture = null;
        }
    }

    private void LateUpdate()
    {
        if (!isVisible) return;
        RefreshVisuals();
    }

    public void EnsureInitialized()
    {
        if (initialized && HasAllRequiredReferences())
        {
            ApplyCanvasSorting();
            ApplySpriteOverrides();
            DisableAllRaycastTargets();
            return;
        }

        EnsureCanvasAndRoot();
        EnsureDimPanels();
        EnsureHighlightFrame();
        EnsureArrow();
        EnsureMessageBox();

        ApplyCanvasSorting();
        ApplySpriteOverrides();
        DisableAllRaycastTargets();

        initialized = true;
    }

    public void ShowForRectTarget(
        RectTransform target,
        string message,
        Vector2 padding,
        TutorialArrowDirection arrowDir)
    {
        PrepareForShow();
        trackingMode = TrackingMode.RectTarget;
        trackedRectTarget = target;
        multiTargets.Clear();
        trackedWorldTarget = null;
        targetPadding = padding;
        arrowDirection = arrowDir;

        SetMessageText(message);
        RefreshVisuals();
    }

    public void ShowForRectTargets(
        IReadOnlyList<RectTransform> targets,
        string message,
        Vector2 padding,
        TutorialArrowDirection arrowDir)
    {
        PrepareForShow();
        trackingMode = TrackingMode.RectTargets;
        trackedRectTarget = null;
        trackedWorldTarget = null;
        multiTargets.Clear();

        if (targets != null)
        {
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null)
                {
                    multiTargets.Add(targets[i]);
                }
            }
        }

        targetPadding = padding;
        arrowDirection = arrowDir;

        SetMessageText(message);
        RefreshVisuals();
    }

    public void ShowForWorldTarget(
        Transform worldTarget,
        Vector2 screenBoxSize,
        Vector2 screenOffset,
        string message,
        TutorialArrowDirection arrowDir)
    {
        PrepareForShow();
        trackingMode = TrackingMode.WorldTarget;
        trackedRectTarget = null;
        multiTargets.Clear();
        trackedWorldTarget = worldTarget;
        worldBoxSize = screenBoxSize;
        worldScreenOffset = screenOffset;
        arrowDirection = arrowDir;

        SetMessageText(message);
        RefreshVisuals();
    }

    public void ShowMessageOnly(string message)
    {
        PrepareForShow();
        trackingMode = TrackingMode.MessageOnly;
        trackedRectTarget = null;
        multiTargets.Clear();
        trackedWorldTarget = null;

        SetMessageText(message);
        RefreshVisuals();
    }

    public void UpdateMessage(string message)
    {
        if (!initialized)
        {
            EnsureInitialized();
        }

        SetMessageText(message);
        if (isVisible)
        {
            RefreshVisuals();
        }
    }

    public void Hide()
    {
        isVisible = false;
        trackingMode = TrackingMode.None;
        trackedRectTarget = null;
        trackedWorldTarget = null;
        multiTargets.Clear();

        SetOverlayVisualsActive(false);
    }

    public void ApplySpriteOverrides()
    {
        if (highlightFrame != null)
        {
            Sprite frameSprite = frameSpriteOverride != null
                ? frameSpriteOverride
                : GetOrCreatePlaceholderFrameSprite();

            highlightFrame.sprite = frameSprite;
            highlightFrame.type = frameSprite != null && frameSprite.border != Vector4.zero
                ? Image.Type.Sliced
                : Image.Type.Simple;
            highlightFrame.color = frameColor;
        }

        if (arrowImage != null)
        {
            arrowImage.sprite = arrowSpriteOverride != null
                ? arrowSpriteOverride
                : GetOrCreatePlaceholderArrowSprite();
            arrowImage.color = arrowColor;
            arrowImage.preserveAspect = true;
        }

        if (messageBoxBg != null)
        {
            messageBoxBg.sprite = messageBgSpriteOverride;
            messageBoxBg.type = messageBgSpriteOverride != null && messageBgSpriteOverride.border != Vector4.zero
                ? Image.Type.Sliced
                : Image.Type.Simple;
            messageBoxBg.color = messageBgColor;
        }

        ApplyDimColors();
    }

    private void PrepareForShow()
    {
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        EnsureInitialized();
        isVisible = true;
        SetOverlayVisualsActive(true);
        ApplyCanvasSorting();
    }

    private void SetOverlayVisualsActive(bool active)
    {
        if (overlayRoot != null && overlayRoot.gameObject != gameObject)
        {
            overlayRoot.gameObject.SetActive(active);
            return;
        }

        if (dimTop != null) dimTop.gameObject.SetActive(active);
        if (dimBottom != null) dimBottom.gameObject.SetActive(active);
        if (dimLeft != null) dimLeft.gameObject.SetActive(active);
        if (dimRight != null) dimRight.gameObject.SetActive(active);
        if (highlightFrame != null) highlightFrame.gameObject.SetActive(active);
        if (arrowImage != null) arrowImage.gameObject.SetActive(active);
        if (messageBoxRect != null) messageBoxRect.gameObject.SetActive(active);
    }

    private void SetMessageText(string message)
    {
        if (messageText == null) return;

        messageText.richText = true;
        EnsureMessageSpriteAsset();

        bool hasMessage = !string.IsNullOrEmpty(message);
        InputGlyphText glyphText = InputGlyphText.AttachOrGet(messageText);
        if (hasMessage)
        {
            glyphText.SetTemplate(message);
        }
        else
        {
            glyphText.Clear();
        }

        if (messageBoxRect != null)
        {
            messageBoxRect.gameObject.SetActive(isVisible && hasMessage);
        }
    }

    private void EnsureMessageSpriteAsset()
    {
        if (messageText == null || messageText.spriteAsset != null || TMP_Settings.defaultSpriteAsset != null)
        {
            return;
        }

        InputGlyphManager glyphManager = InputGlyphManager.EnsureInstance();
        if (glyphManager != null)
        {
            TMP_SpriteAsset spriteAsset = glyphManager.GetSpriteAsset();
            if (spriteAsset != null)
            {
                messageText.spriteAsset = spriteAsset;
            }
        }
    }

    private void RefreshVisuals()
    {
        if (overlayRoot == null) return;

        Rect canvasRect = overlayRoot.rect;
        if (canvasRect.width <= 0.01f || canvasRect.height <= 0.01f)
        {
            Canvas.ForceUpdateCanvases();
            canvasRect = overlayRoot.rect;
            if (canvasRect.width <= 0.01f || canvasRect.height <= 0.01f)
            {
                return;
            }
        }

        bool hasHole = TryComputeTargetBounds(out Vector2 holeMin, out Vector2 holeMax);

        if (hasHole)
        {
            float clampedLeft = Mathf.Clamp(holeMin.x, canvasRect.xMin, canvasRect.xMax);
            float clampedRight = Mathf.Clamp(holeMax.x, canvasRect.xMin, canvasRect.xMax);
            float clampedBottom = Mathf.Clamp(holeMin.y, canvasRect.yMin, canvasRect.yMax);
            float clampedTop = Mathf.Clamp(holeMax.y, canvasRect.yMin, canvasRect.yMax);

            if (clampedRight < clampedLeft)
            {
                float mid = (clampedLeft + clampedRight) * 0.5f;
                clampedLeft = mid;
                clampedRight = mid;
            }
            if (clampedTop < clampedBottom)
            {
                float mid = (clampedBottom + clampedTop) * 0.5f;
                clampedBottom = mid;
                clampedTop = mid;
            }

            UpdateFourWayDimMask(canvasRect, clampedLeft, clampedBottom, clampedRight, clampedTop);
            UpdateHighlightFrame(canvasRect, clampedLeft, clampedBottom, clampedRight, clampedTop);
            UpdateArrow(canvasRect, clampedLeft, clampedBottom, clampedRight, clampedTop);
            UpdateMessageBoxLayout(canvasRect, true, clampedBottom, clampedTop);
        }
        else
        {
            SetDimAndHighlightActive(false);
            UpdateMessageBoxLayout(canvasRect, false, 0f, 0f);
        }
    }

    private bool TryComputeTargetBounds(out Vector2 minLocal, out Vector2 maxLocal)
    {
        minLocal = Vector2.zero;
        maxLocal = Vector2.zero;

        switch (trackingMode)
        {
            case TrackingMode.RectTarget:
                if (trackedRectTarget == null || !trackedRectTarget.gameObject.activeInHierarchy)
                {
                    return false;
                }
                if (!TryGetRectBoundsInOverlay(trackedRectTarget, out minLocal, out maxLocal))
                {
                    return false;
                }
                minLocal -= targetPadding;
                maxLocal += targetPadding;
                return true;

            case TrackingMode.RectTargets:
                bool foundAny = false;
                Vector2 unionMin = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
                Vector2 unionMax = new Vector2(float.NegativeInfinity, float.NegativeInfinity);

                for (int i = 0; i < multiTargets.Count; i++)
                {
                    RectTransform rect = multiTargets[i];
                    if (rect == null || !rect.gameObject.activeInHierarchy) continue;

                    if (TryGetRectBoundsInOverlay(rect, out Vector2 rMin, out Vector2 rMax))
                    {
                        unionMin = Vector2.Min(unionMin, rMin);
                        unionMax = Vector2.Max(unionMax, rMax);
                        foundAny = true;
                    }
                }

                if (!foundAny) return false;
                minLocal = unionMin - targetPadding;
                maxLocal = unionMax + targetPadding;
                return true;

            case TrackingMode.WorldTarget:
                if (trackedWorldTarget == null || !trackedWorldTarget.gameObject.activeInHierarchy)
                {
                    return false;
                }

                Camera cam = Camera.main;
                if (cam == null) return false;

                Vector3 screenPoint = cam.WorldToScreenPoint(trackedWorldTarget.position);
                if (screenPoint.z < 0f) return false;

                Camera overlayCam = GetOverlayCamera();
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        overlayRoot,
                        new Vector2(screenPoint.x, screenPoint.y),
                        overlayCam,
                        out Vector2 localCenter))
                {
                    return false;
                }

                localCenter += worldScreenOffset;
                Vector2 halfSize = new Vector2(
                    Mathf.Max(1f, worldBoxSize.x * 0.5f),
                    Mathf.Max(1f, worldBoxSize.y * 0.5f));
                minLocal = localCenter - halfSize;
                maxLocal = localCenter + halfSize;
                return true;

            default:
                return false;
        }
    }

    private bool TryGetRectBoundsInOverlay(RectTransform target, out Vector2 minLocal, out Vector2 maxLocal)
    {
        target.GetWorldCorners(worldCorners);

        Camera sourceCam = null;
        Canvas targetCanvas = target.GetComponentInParent<Canvas>();
        if (targetCanvas != null)
        {
            Canvas rootTargetCanvas = targetCanvas.rootCanvas;
            if (rootTargetCanvas != null && rootTargetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                sourceCam = rootTargetCanvas.worldCamera != null ? rootTargetCanvas.worldCamera : Camera.main;
            }
        }

        Camera overlayCam = GetOverlayCamera();

        minLocal = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        maxLocal = new Vector2(float.NegativeInfinity, float.NegativeInfinity);

        for (int i = 0; i < 4; i++)
        {
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(sourceCam, worldCorners[i]);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    overlayRoot,
                    screenPoint,
                    overlayCam,
                    out Vector2 localPoint))
            {
                return false;
            }

            minLocal = Vector2.Min(minLocal, localPoint);
            maxLocal = Vector2.Max(maxLocal, localPoint);
        }

        return true;
    }

    private Camera GetOverlayCamera()
    {
        if (overlayCanvas == null) return null;

        Canvas rootCanvas = overlayCanvas.rootCanvas != null ? overlayCanvas.rootCanvas : overlayCanvas;
        if (rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            return null;
        }

        return rootCanvas.worldCamera != null ? rootCanvas.worldCamera : Camera.main;
    }

    private void UpdateFourWayDimMask(Rect canvasRect, float holeLeft, float holeBottom, float holeRight, float holeTop)
    {
        // Top band: full canvas width, above the hole
        SetLocalRect(dimTop, canvasRect, canvasRect.xMin, holeTop, canvasRect.xMax, canvasRect.yMax);

        // Bottom band: full canvas width, below the hole
        SetLocalRect(dimBottom, canvasRect, canvasRect.xMin, canvasRect.yMin, canvasRect.xMax, holeBottom);

        // Left band: only between holeBottom and holeTop to prevent alpha overlap
        SetLocalRect(dimLeft, canvasRect, canvasRect.xMin, holeBottom, holeLeft, holeTop);

        // Right band: only between holeBottom and holeTop to prevent alpha overlap
        SetLocalRect(dimRight, canvasRect, holeRight, holeBottom, canvasRect.xMax, holeTop);
    }

    private void UpdateHighlightFrame(Rect canvasRect, float holeLeft, float holeBottom, float holeRight, float holeTop)
    {
        if (highlightFrame == null) return;

        float xMin = Mathf.Max(canvasRect.xMin, holeLeft - frameOutset);
        float yMin = Mathf.Max(canvasRect.yMin, holeBottom - frameOutset);
        float xMax = Mathf.Min(canvasRect.xMax, holeRight + frameOutset);
        float yMax = Mathf.Min(canvasRect.yMax, holeTop + frameOutset);

        SetLocalRect(highlightFrame, canvasRect, xMin, yMin, xMax, yMax);
    }

    private void UpdateArrow(Rect canvasRect, float holeLeft, float holeBottom, float holeRight, float holeTop)
    {
        if (arrowImage == null) return;

        arrowImage.gameObject.SetActive(true);
        RectTransform rt = arrowImage.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = arrowSize;

        float centerX = (holeLeft + holeRight) * 0.5f;
        float centerY = (holeBottom + holeTop) * 0.5f;
        float halfW = arrowSize.x * 0.5f;
        float halfH = arrowSize.y * 0.5f;
        float bob = Mathf.Sin(Time.unscaledTime * arrowBobSpeed) * arrowBobAmplitude;

        Vector2 localPos;
        float zRotation;

        switch (arrowDirection)
        {
            case TutorialArrowDirection.Up:
                localPos = new Vector2(centerX, holeBottom - arrowOffset - halfH - bob);
                zRotation = arrowSpriteBaseRotation + 180f;
                break;

            case TutorialArrowDirection.Left:
                localPos = new Vector2(holeRight + arrowOffset + halfW + bob, centerY);
                zRotation = arrowSpriteBaseRotation - 90f;
                break;

            case TutorialArrowDirection.Right:
                localPos = new Vector2(holeLeft - arrowOffset - halfW - bob, centerY);
                zRotation = arrowSpriteBaseRotation + 90f;
                break;

            case TutorialArrowDirection.Down:
            default:
                localPos = new Vector2(centerX, holeTop + arrowOffset + halfH + bob);
                zRotation = arrowSpriteBaseRotation;
                break;
        }

        const float edgeMargin = 8f;
        localPos.x = Mathf.Clamp(localPos.x, canvasRect.xMin + halfW + edgeMargin, canvasRect.xMax - halfW - edgeMargin);
        localPos.y = Mathf.Clamp(localPos.y, canvasRect.yMin + halfH + edgeMargin, canvasRect.yMax - halfH - edgeMargin);

        rt.anchoredPosition = new Vector2(localPos.x - canvasRect.xMin, localPos.y - canvasRect.yMin);
        rt.localEulerAngles = new Vector3(0f, 0f, zRotation);
    }

    private void UpdateMessageBoxLayout(Rect canvasRect, bool hasHole, float holeBottom, float holeTop)
    {
        if (messageBoxRect == null || messageText == null) return;

        bool hasMessage = !string.IsNullOrEmpty(messageText.text);
        messageBoxRect.gameObject.SetActive(isVisible && hasMessage);
        if (!hasMessage) return;

        float maxBoxWidth = Mathf.Clamp(messageMaxWidth, 240f, Mathf.Max(240f, canvasRect.width - 80f));
        float textWrapWidth = Mathf.Max(120f, maxBoxWidth - messagePadding.x * 2f);
        Vector2 preferred = messageText.GetPreferredValues(messageText.text, textWrapWidth, 0f);
        float boxWidth = Mathf.Clamp(preferred.x + messagePadding.x * 2f, 360f, maxBoxWidth);
        float boxHeight = Mathf.Max(messageMinHeight, preferred.y + messagePadding.y * 2f);

        float centerX = (canvasRect.xMin + canvasRect.xMax) * 0.5f;
        float centerY;

        if (hasHole)
        {
            float canvasCenterY = (canvasRect.yMin + canvasRect.yMax) * 0.5f;
            float targetCenterY = (holeBottom + holeTop) * 0.5f;
            bool placeAtTop = targetCenterY < canvasCenterY;

            centerY = placeAtTop
                ? canvasRect.yMax - messageVerticalMargin - boxHeight * 0.5f
                : canvasRect.yMin + messageVerticalMargin + boxHeight * 0.5f;
        }
        else
        {
            centerY = canvasRect.yMin + messageVerticalMargin + boxHeight * 0.5f;
        }

        messageBoxRect.anchorMin = Vector2.zero;
        messageBoxRect.anchorMax = Vector2.zero;
        messageBoxRect.pivot = new Vector2(0.5f, 0.5f);
        messageBoxRect.sizeDelta = new Vector2(boxWidth, boxHeight);
        messageBoxRect.anchoredPosition = new Vector2(centerX - canvasRect.xMin, centerY - canvasRect.yMin);
    }

    private void SetDimAndHighlightActive(bool active)
    {
        if (dimTop != null) dimTop.gameObject.SetActive(active);
        if (dimBottom != null) dimBottom.gameObject.SetActive(active);
        if (dimLeft != null) dimLeft.gameObject.SetActive(active);
        if (dimRight != null) dimRight.gameObject.SetActive(active);
        if (highlightFrame != null) highlightFrame.gameObject.SetActive(active);
        if (arrowImage != null) arrowImage.gameObject.SetActive(active);
    }

    private static void SetLocalRect(Image image, Rect parentRect, float xMin, float yMin, float xMax, float yMax)
    {
        if (image == null) return;

        float width = Mathf.Max(0f, xMax - xMin);
        float height = Mathf.Max(0f, yMax - yMin);
        bool shouldShow = width > 0.01f && height > 0.01f;

        if (image.gameObject.activeSelf != shouldShow)
        {
            image.gameObject.SetActive(shouldShow);
        }

        if (!shouldShow) return;

        RectTransform rt = image.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.zero;
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = new Vector2(xMin - parentRect.xMin, yMin - parentRect.yMin);
        rt.sizeDelta = new Vector2(width, height);
    }

    private bool HasAllRequiredReferences()
    {
        return overlayCanvas != null &&
               overlayRoot != null &&
               dimTop != null &&
               dimBottom != null &&
               dimLeft != null &&
               dimRight != null &&
               highlightFrame != null &&
               arrowImage != null &&
               messageBoxRect != null &&
               messageBoxBg != null &&
               messageText != null;
    }

    private void EnsureCanvasAndRoot()
    {
        bool hasParentCanvas = transform.parent != null && transform.parent.GetComponentInParent<Canvas>() != null;

        if (overlayCanvas == null)
        {
            overlayCanvas = GetComponent<Canvas>();
            if (overlayCanvas == null)
            {
                overlayCanvas = gameObject.AddComponent<Canvas>();
            }
        }

        if (hasParentCanvas)
        {
            RectTransform selfRect = transform as RectTransform;
            if (selfRect != null)
            {
                StretchFull(selfRect);
            }
        }
        else
        {
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = overlayCanvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = overlayCanvas.gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0f;
            }
        }

        if (overlayRoot == null)
        {
            var rootObj = new GameObject("OverlayRoot", typeof(RectTransform));
            rootObj.transform.SetParent(overlayCanvas.transform, false);
            overlayRoot = rootObj.GetComponent<RectTransform>();
            StretchFull(overlayRoot);
        }
    }

    private void ApplyCanvasSorting()
    {
        if (overlayCanvas == null) return;

        bool isNestedCanvas = overlayCanvas.transform.parent != null &&
                              overlayCanvas.transform.parent.GetComponentInParent<Canvas>() != null;

        if (isNestedCanvas)
        {
            overlayCanvas.overrideSorting = true;
        }

        overlayCanvas.sortingOrder = overlaySortingOrder;
    }

    private void EnsureDimPanels()
    {
        if (dimTop == null) dimTop = CreateChildImage("DimTop", overlayRoot, dimColor);
        if (dimBottom == null) dimBottom = CreateChildImage("DimBottom", overlayRoot, dimColor);
        if (dimLeft == null) dimLeft = CreateChildImage("DimLeft", overlayRoot, dimColor);
        if (dimRight == null) dimRight = CreateChildImage("DimRight", overlayRoot, dimColor);
        ApplyDimColors();
    }

    private void ApplyDimColors()
    {
        if (dimTop != null) dimTop.color = dimColor;
        if (dimBottom != null) dimBottom.color = dimColor;
        if (dimLeft != null) dimLeft.color = dimColor;
        if (dimRight != null) dimRight.color = dimColor;
    }

    private void EnsureHighlightFrame()
    {
        if (highlightFrame == null)
        {
            highlightFrame = CreateChildImage("HighlightFrame", overlayRoot, frameColor);
        }
    }

    private void EnsureArrow()
    {
        if (arrowImage == null)
        {
            arrowImage = CreateChildImage("Arrow", overlayRoot, arrowColor);
            arrowImage.rectTransform.sizeDelta = arrowSize;
        }
    }

    private void EnsureMessageBox()
    {
        if (messageBoxRect == null)
        {
            var boxObj = new GameObject("MessageBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            boxObj.transform.SetParent(overlayRoot, false);
            messageBoxRect = boxObj.GetComponent<RectTransform>();
            messageBoxBg = boxObj.GetComponent<Image>();
            messageBoxBg.color = messageBgColor;
        }
        else if (messageBoxBg == null)
        {
            messageBoxBg = messageBoxRect.GetComponent<Image>();
            if (messageBoxBg == null)
            {
                messageBoxBg = messageBoxRect.gameObject.AddComponent<Image>();
            }
        }

        if (messageText == null)
        {
            var textObj = new GameObject("MessageText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(messageBoxRect, false);
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            StretchFull(textRect);
            textRect.offsetMin = new Vector2(messagePadding.x, messagePadding.y);
            textRect.offsetMax = new Vector2(-messagePadding.x, -messagePadding.y);

            TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
            tmp.font = ResolveFallbackFontAsset();
            tmp.fontSize = 34f;
            tmp.color = messageTextColor;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            messageText = tmp;
        }
        else if (messageText.font == null)
        {
            messageText.font = ResolveFallbackFontAsset();
        }

        if (messageText != null)
        {
            EnsureLocalizedFont(messageText);
            messageText.richText = true;
            EnsureMessageSpriteAsset();
        }
    }

    private void DisableAllRaycastTargets()
    {
        SetRaycastTargetFalse(dimTop);
        SetRaycastTargetFalse(dimBottom);
        SetRaycastTargetFalse(dimLeft);
        SetRaycastTargetFalse(dimRight);
        SetRaycastTargetFalse(highlightFrame);
        SetRaycastTargetFalse(arrowImage);
        SetRaycastTargetFalse(messageBoxBg);
        SetRaycastTargetFalse(messageText);

        GraphicRaycaster ownRaycaster = GetComponent<GraphicRaycaster>();
        if (ownRaycaster != null)
        {
            ownRaycaster.enabled = false;
        }
    }

    private static void SetRaycastTargetFalse(Graphic graphic)
    {
        if (graphic != null)
        {
            graphic.raycastTarget = false;
        }
    }

    private static Image CreateChildImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private static void EnsureLocalizedFont(TMP_Text target)
    {
        if (target == null)
        {
            return;
        }

        LocalizedFont localizedFont = target.GetComponent<LocalizedFont>();
        if (localizedFont == null)
        {
            localizedFont = target.gameObject.AddComponent<LocalizedFont>();
        }

        localizedFont.RefreshFont();
    }

    private static TMP_FontAsset ResolveFallbackFontAsset()
    {
        if (FontManager.CurrentFontAsset != null)
        {
            return FontManager.CurrentFontAsset;
        }

        if (InGameUIManager.HasInstance &&
            InGameUIManager.Instance.tutorialText != null &&
            InGameUIManager.Instance.tutorialText.font != null)
        {
            return InGameUIManager.Instance.tutorialText.font;
        }

        return TMP_Settings.defaultFontAsset;
    }

    private Sprite GetOrCreatePlaceholderFrameSprite()
    {
        if (placeholderFrameSprite != null) return placeholderFrameSprite;

        const int size = 24;
        const int border = 3;

        placeholderFrameTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };

        var pixels = new Color32[size * size];
        var white = new Color32(255, 255, 255, 255);
        var clear = new Color32(0, 0, 0, 0);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool isBorder = x < border || x >= size - border || y < border || y >= size - border;
                pixels[y * size + x] = isBorder ? white : clear;
            }
        }

        placeholderFrameTexture.SetPixels32(pixels);
        placeholderFrameTexture.Apply(false, false);

        placeholderFrameSprite = Sprite.Create(
            placeholderFrameTexture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(4f, 4f, 4f, 4f));
        placeholderFrameSprite.hideFlags = HideFlags.DontSave;

        return placeholderFrameSprite;
    }

    private Sprite GetOrCreatePlaceholderArrowSprite()
    {
        if (placeholderArrowSprite != null) return placeholderArrowSprite;

        const int size = 16;

        placeholderArrowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };

        var pixels = new Color32[size * size];
        var white = new Color32(255, 255, 255, 255);
        var clear = new Color32(0, 0, 0, 0);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool filled = false;
                if (y >= 1 && y <= 14)
                {
                    float t = (y - 1f) / 13f;
                    float halfWidth = Mathf.Lerp(0.5f, 7f, t);
                    filled = Mathf.Abs((x + 0.5f) - 8f) <= halfWidth;
                }

                pixels[y * size + x] = filled ? white : clear;
            }
        }

        placeholderArrowTexture.SetPixels32(pixels);
        placeholderArrowTexture.Apply(false, false);

        placeholderArrowSprite = Sprite.Create(
            placeholderArrowTexture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f);
        placeholderArrowSprite.hideFlags = HideFlags.DontSave;

        return placeholderArrowSprite;
    }
}
