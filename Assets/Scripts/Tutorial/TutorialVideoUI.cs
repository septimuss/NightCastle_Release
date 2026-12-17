using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

public class TutorialVideoUI : MonoBehaviour
{
    private enum VideoState
    {
        Idle = 0,
        Preparing = 1,
        Playing = 2,
        WaitingConfirm = 3
    }

    [Header("UI References")]
    [SerializeField] private GameObject rootPanel = null;
    [SerializeField] private Image dimBackground = null;
    [SerializeField] private RawImage videoRawImage = null;
    [SerializeField] private AspectRatioFitter aspectRatioFitter = null;
    [SerializeField] private VideoPlayer videoPlayer = null;
    [SerializeField] private TMP_Text confirmPromptText = null;

    [Header("Playback Settings")]
    [SerializeField] private float prepareTimeoutSeconds = 5f;
    [SerializeField, Min(0f)] private float defaultConfirmDelaySeconds = 3.5f;
    [SerializeField] private int overlaySortingOrder = 510;
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.85f);
    [SerializeField] private Vector2 videoFrameHorizontalPadding = new Vector2(140f, 140f);
    [SerializeField] private float videoFrameTopPadding = 90f;
    [SerializeField] private float videoFrameBottomPadding = 140f;

    private readonly List<RebindUI> subscribedRebindUIs = new List<RebindUI>();

    private Canvas overlayCanvas;
    private RenderTexture runtimeRenderTexture;
    private Coroutine prepareTimeoutCoroutine;
    private Coroutine confirmDelayCoroutine;
    private InputAction directConfirmAction;
    private DataBase cachedDataBase;
    private TutorialManager cachedTutorialManager;
    private TutorialManager subscribedTutorialManager;
    private InputManager subscribedInputManager;

    private bool initialized;
    private bool isClosing;
    private bool isDestroying;
    private bool isApplicationQuitting;

    private VideoState state = VideoState.Idle;
    private string currentTutorialId;
    private float currentConfirmDelaySeconds;
    private float previousTimeScale = 1f;
    private string previousActionMapName;
    private int confirmReadyFrame = -1;
    private Action<bool> onClosedCallback;

    public bool IsActive => state != VideoState.Idle;

    private void Awake()
    {
        EnsureInitialized();
        if (state == VideoState.Idle && rootPanel != null)
        {
            rootPanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        ApplyCanvasSorting();
    }

    private void OnApplicationQuit()
    {
        isApplicationQuitting = true;
    }

    private void OnDisable()
    {
        StopPrepareTimeoutCoroutine();
        StopConfirmDelayCoroutine();

        if (!isClosing && state != VideoState.Idle)
        {
            HandleErrorOrAbort(endSession: true);
        }
    }

    private void OnDestroy()
    {
        isDestroying = true;
        StopPrepareTimeoutCoroutine();
        StopConfirmDelayCoroutine();

        if (state != VideoState.Idle)
        {
            CloseAndRestore(completedSuccessfully: false, endSession: true);
        }
        else
        {
            UnsubscribeAll();
            ReleaseRenderTexture();
        }
    }

    public void EnsureInitialized()
    {
        if (initialized && HasAllRequiredReferences())
        {
            ApplyCanvasSorting();
            ConfigureVideoPlayerDefaults();
            EnforceDimRaycastBlocking();
            return;
        }

        EnsureCanvas();
        EnsureRootPanelAndBackground();
        EnsureVideoDisplay();
        EnsureConfirmPromptText();
        EnsureVideoPlayer();

        ApplyCanvasSorting();
        ConfigureVideoPlayerDefaults();
        EnforceDimRaycastBlocking();

        initialized = true;
    }

    public void Play(string tutorialId, VideoClip clip, Action<bool> onClosed, float confirmDelayOverride = -1f)
    {
        if (state != VideoState.Idle || isClosing)
        {
            onClosed?.Invoke(false);
            return;
        }

        if (clip == null)
        {
            Debug.LogWarning($"[TutorialVideoUI] VideoClip이 비어 있어 재생을 건너뜁니다. (tutorialId: '{tutorialId}')");
            onClosed?.Invoke(false);
            return;
        }

        TutorialManager tutorialManager = TutorialManager.Instance;
        if (tutorialManager == null ||
            !tutorialManager.TryBeginSession(TutorialSessionType.VideoDemo))
        {
            onClosed?.Invoke(false);
            return;
        }

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        EnsureInitialized();

        currentTutorialId = tutorialId;
        currentConfirmDelaySeconds = confirmDelayOverride >= 0f
            ? confirmDelayOverride
            : Mathf.Max(0f, defaultConfirmDelaySeconds);
        onClosedCallback = onClosed;
        previousTimeScale = Time.timeScale;
        previousActionMapName = ResolveCurrentActionMapName();
        confirmReadyFrame = -1;
        cachedDataBase = DataBase.Instance;
        cachedTutorialManager = tutorialManager;

        ResetResidualPlayerInputs();
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        if (cachedDataBase != null)
        {
            cachedDataBase.PauseGame(true);
        }
        else
        {
            Time.timeScale = 0f;
        }

        if (InputManager.Instance != null)
        {
            InputManager.Instance.SwitchActionMap("UI");
        }

        tutorialManager.InputGate.SetGate(TutorialAllowedInput.UiConfirm);
        if (subscribedTutorialManager != null)
        {
            subscribedTutorialManager.OnSessionAborted -= HandleSessionAborted;
        }
        tutorialManager.OnSessionAborted -= HandleSessionAborted;
        tutorialManager.OnSessionAborted += HandleSessionAborted;
        subscribedTutorialManager = tutorialManager;

        if (rootPanel != null)
        {
            rootPanel.SetActive(true);
        }
        ApplyCanvasSorting();

        SetConfirmPromptVisible(false);
        if (videoRawImage != null)
        {
            videoRawImage.texture = null;
            videoRawImage.enabled = false;
        }

        state = VideoState.Preparing;

        ConfigureVideoPlayerDefaults();
        SubscribeVideoPlayerEvents();

        StopConfirmDelayCoroutine();
        StopPrepareTimeoutCoroutine();

        videoPlayer.Stop();
        videoPlayer.source = VideoSource.VideoClip;
        videoPlayer.clip = clip;
        videoPlayer.Prepare();

        if (state == VideoState.Preparing && !isClosing)
        {
            if (isActiveAndEnabled)
            {
                prepareTimeoutCoroutine = StartCoroutine(PrepareTimeoutRoutine());
            }
            else
            {
                HandleErrorOrAbort(endSession: true);
            }
        }
    }

    public bool TryHandleConfirmInput()
    {
        if (state != VideoState.WaitingConfirm || isClosing)
        {
            return false;
        }

        // Block same-frame residual confirm input
        if (Time.frameCount <= confirmReadyFrame)
        {
            return false;
        }

        DataBase db = cachedDataBase != null ? cachedDataBase : DataBase.Instance;
        if (db != null)
        {
            db.MarkTutorialShown(currentTutorialId);
        }

        CloseAndRestore(completedSuccessfully: true, endSession: true);
        return true;
    }

    private IEnumerator PrepareTimeoutRoutine()
    {
        float timeout = Mathf.Max(0.5f, prepareTimeoutSeconds);
        float elapsed = 0f;

        while (state == VideoState.Preparing && elapsed < timeout)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        prepareTimeoutCoroutine = null;

        if (state == VideoState.Preparing)
        {
            Debug.LogWarning($"[TutorialVideoUI] 영상 준비 시간이 초과되었습니다({timeout:F1}s). (tutorialId: '{currentTutorialId}')");
            HandleErrorOrAbort(endSession: true);
        }
    }

    private void OnPrepareCompleted(VideoPlayer source)
    {
        if (state != VideoState.Preparing || isClosing)
        {
            return;
        }

        StopPrepareTimeoutCoroutine();

        int width = source != null && source.width > 0 ? (int)source.width : 1280;
        int height = source != null && source.height > 0 ? (int)source.height : 720;

        AllocateRenderTexture(width, height);

        if (videoRawImage != null)
        {
            videoRawImage.texture = runtimeRenderTexture;
            videoRawImage.enabled = true;
        }

        if (aspectRatioFitter != null)
        {
            aspectRatioFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspectRatioFitter.aspectRatio = (float)width / height;
        }

        SetConfirmPromptVisible(false);
        state = VideoState.Playing;
        videoPlayer.Play();

        if (state != VideoState.Playing || isClosing)
        {
            return;
        }

        StopConfirmDelayCoroutine();
        if (currentConfirmDelaySeconds > 0f)
        {
            if (isActiveAndEnabled)
            {
                confirmDelayCoroutine = StartCoroutine(ConfirmDelayRoutine(currentConfirmDelaySeconds));
            }
            else
            {
                HandleErrorOrAbort(endSession: true);
            }
        }
        else
        {
            EnterWaitingConfirm();
        }
    }

    private IEnumerator ConfirmDelayRoutine(float delaySeconds)
    {
        float elapsed = 0f;

        while (state == VideoState.Playing && !isClosing && elapsed < delaySeconds)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        confirmDelayCoroutine = null;

        if (state != VideoState.Playing || isClosing)
        {
            yield break;
        }

        EnterWaitingConfirm();
    }

    private void EnterWaitingConfirm()
    {
        if (state != VideoState.Playing || isClosing)
        {
            return;
        }

        // Keep looping video playback uninterrupted while waiting for confirmation
        state = VideoState.WaitingConfirm;
        confirmReadyFrame = Time.frameCount;

        RefreshConfirmPromptText();
        SetConfirmPromptVisible(true);

        SubscribeWaitingConfirmListeners();
    }

    private void OnVideoErrorReceived(VideoPlayer source, string message)
    {
        if (state == VideoState.Idle || isClosing)
        {
            return;
        }

        Debug.LogWarning($"[TutorialVideoUI] 영상 재생 오류가 발생했습니다: {message} (tutorialId: '{currentTutorialId}')");
        HandleErrorOrAbort(endSession: true);
    }

    private void HandleSessionAborted(TutorialSessionType sessionType)
    {
        if (sessionType != TutorialSessionType.VideoDemo)
        {
            return;
        }

        if (state == VideoState.Idle || isClosing)
        {
            return;
        }

        HandleErrorOrAbort(endSession: false);
    }

    private void HandleErrorOrAbort(bool endSession)
    {
        StopPrepareTimeoutCoroutine();
        StopConfirmDelayCoroutine();
        CloseAndRestore(completedSuccessfully: false, endSession: endSession);
    }

    private void CloseAndRestore(bool completedSuccessfully, bool endSession)
    {
        if (isClosing || state == VideoState.Idle)
        {
            return;
        }

        isClosing = true;
        StopPrepareTimeoutCoroutine();
        StopConfirmDelayCoroutine();
        UnsubscribeAll();

        if (videoPlayer != null)
        {
            videoPlayer.Stop();
            videoPlayer.targetTexture = null;
            videoPlayer.clip = null;
        }

        ReleaseRenderTexture();
        SetConfirmPromptVisible(false);

        if (rootPanel != null)
        {
            rootPanel.SetActive(false);
        }

        Action<bool> callback = onClosedCallback;
        onClosedCallback = null;
        currentTutorialId = null;
        currentConfirmDelaySeconds = 0f;
        confirmReadyFrame = -1;
        state = VideoState.Idle;

        TutorialManager activeTutorialManager = cachedTutorialManager != null
            ? cachedTutorialManager
            : (TutorialManager.HasInstance ? TutorialManager.Instance : null);
        cachedTutorialManager = null;

        if (activeTutorialManager != null)
        {
            activeTutorialManager.InputGate.ClearGate();
            if (endSession)
            {
                activeTutorialManager.EndSession(TutorialSessionType.VideoDemo);
            }
        }

        DataBase db = cachedDataBase != null
            ? cachedDataBase
            : (!isDestroying && !isApplicationQuitting ? DataBase.Instance : null);
        cachedDataBase = null;

        if (previousTimeScale > 0f)
        {
            if (db != null)
            {
                db.PauseGame(false);
            }
            Time.timeScale = previousTimeScale;
        }
        else
        {
            Time.timeScale = previousTimeScale;
        }

        if (!isDestroying &&
            !isApplicationQuitting &&
            !string.IsNullOrEmpty(previousActionMapName) &&
            InputManager.HasInstance &&
            InputManager.Instance.playerInput != null &&
            InputManager.Instance.playerInput.actions != null &&
            InputManager.Instance.playerInput.actions.FindActionMap(previousActionMapName) != null)
        {
            InputManager.Instance.SwitchActionMap(previousActionMapName);
        }

        isClosing = false;
        callback?.Invoke(completedSuccessfully);
    }

    private void SubscribeVideoPlayerEvents()
    {
        if (videoPlayer == null) return;
        UnsubscribeVideoPlayerEvents();
        videoPlayer.prepareCompleted += OnPrepareCompleted;
        videoPlayer.errorReceived += OnVideoErrorReceived;
    }

    private void UnsubscribeVideoPlayerEvents()
    {
        if (videoPlayer == null) return;
        videoPlayer.prepareCompleted -= OnPrepareCompleted;
        videoPlayer.errorReceived -= OnVideoErrorReceived;
    }

    private void SubscribeWaitingConfirmListeners()
    {
        UnsubscribeWaitingConfirmListeners();

        if (InputManager.HasInstance)
        {
            InputManager inputManager = InputManager.Instance;
            inputManager.OnDeviceChanged += HandleDeviceChanged;
            subscribedInputManager = inputManager;

            if (inputManager.rebindUI != null)
            {
                SubscribeRebindUI(inputManager.rebindUI);
            }

            // Direct UI/Confirm (or UI/Submit) performed hook so confirm works even if
            // PlayerInput UnityEvents do not have UI/Confirm wired to InputManager.OnConfirm.
            InputActionAsset actions = inputManager.playerInput != null
                ? inputManager.playerInput.actions
                : null;
            if (actions != null)
            {
                for (int i = 0; i < TutorialBindingFormatter.ConfirmActionPaths.Length; i++)
                {
                    InputAction found = actions.FindAction(
                        TutorialBindingFormatter.ConfirmActionPaths[i],
                        throwIfNotFound: false);
                    if (found != null)
                    {
                        directConfirmAction = found;
                        directConfirmAction.performed += HandleDirectConfirmPerformed;
                        break;
                    }
                }
            }
        }

        RebindUI[] sceneRebindUIs = FindObjectsByType<RebindUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < sceneRebindUIs.Length; i++)
        {
            SubscribeRebindUI(sceneRebindUIs[i]);
        }
    }

    private void SubscribeRebindUI(RebindUI rebindUI)
    {
        if (rebindUI == null || subscribedRebindUIs.Contains(rebindUI))
        {
            return;
        }

        rebindUI.OnBindingChanged += HandleBindingChanged;
        subscribedRebindUIs.Add(rebindUI);
    }

    private void UnsubscribeWaitingConfirmListeners()
    {
        if (directConfirmAction != null)
        {
            directConfirmAction.performed -= HandleDirectConfirmPerformed;
            directConfirmAction = null;
        }

        if (subscribedInputManager != null)
        {
            subscribedInputManager.OnDeviceChanged -= HandleDeviceChanged;
        }
        subscribedInputManager = null;

        for (int i = 0; i < subscribedRebindUIs.Count; i++)
        {
            if (subscribedRebindUIs[i] != null)
            {
                subscribedRebindUIs[i].OnBindingChanged -= HandleBindingChanged;
            }
        }
        subscribedRebindUIs.Clear();
    }

    private void UnsubscribeAll()
    {
        UnsubscribeVideoPlayerEvents();
        UnsubscribeWaitingConfirmListeners();

        if (subscribedTutorialManager != null)
        {
            subscribedTutorialManager.OnSessionAborted -= HandleSessionAborted;
        }
        subscribedTutorialManager = null;
    }

    private void HandleDirectConfirmPerformed(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            TryHandleConfirmInput();
        }
    }

    private void HandleDeviceChanged(TutorialDeviceKind device)
    {
        if (state == VideoState.WaitingConfirm)
        {
            RefreshConfirmPromptText();
        }
    }

    private void HandleBindingChanged(string changedActionPath)
    {
        if (state == VideoState.WaitingConfirm)
        {
            RefreshConfirmPromptText();
        }
    }

    private void RefreshConfirmPromptText()
    {
        if (confirmPromptText == null) return;

        confirmPromptText.richText = true;
        if (confirmPromptText.spriteAsset == null && TMP_Settings.defaultSpriteAsset == null)
        {
            InputGlyphManager glyphManager = InputGlyphManager.EnsureInstance();
            if (glyphManager != null)
            {
                TMP_SpriteAsset spriteAsset = glyphManager.GetSpriteAsset();
                if (spriteAsset != null)
                {
                    confirmPromptText.spriteAsset = spriteAsset;
                }
            }
        }

        InputGlyphText.AttachOrGet(confirmPromptText).SetLocalizationKey(
            "TXT_TUTO_VIDEO_CONFIRM",
            TutorialTextFormatter.GetVideoConfirmTemplate());
    }

    private void SetConfirmPromptVisible(bool visible)
    {
        if (confirmPromptText != null)
        {
            confirmPromptText.gameObject.SetActive(visible);
        }
    }

    private void StopPrepareTimeoutCoroutine()
    {
        if (prepareTimeoutCoroutine != null)
        {
            StopCoroutine(prepareTimeoutCoroutine);
            prepareTimeoutCoroutine = null;
        }
    }

    private void StopConfirmDelayCoroutine()
    {
        if (confirmDelayCoroutine != null)
        {
            StopCoroutine(confirmDelayCoroutine);
            confirmDelayCoroutine = null;
        }
    }

    private void AllocateRenderTexture(int width, int height)
    {
        ReleaseRenderTexture();

        runtimeRenderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
        {
            name = "TutorialVideoRT",
            hideFlags = HideFlags.DontSave
        };
        runtimeRenderTexture.Create();

        if (videoPlayer != null)
        {
            videoPlayer.targetTexture = runtimeRenderTexture;
        }
    }

    private void ReleaseRenderTexture()
    {
        if (videoPlayer != null)
        {
            videoPlayer.targetTexture = null;
        }

        if (videoRawImage != null)
        {
            videoRawImage.texture = null;
        }

        if (runtimeRenderTexture != null)
        {
            runtimeRenderTexture.Release();
            Destroy(runtimeRenderTexture);
            runtimeRenderTexture = null;
        }
    }

    private void ConfigureVideoPlayerDefaults()
    {
        if (videoPlayer == null) return;

        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = true;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
        videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
    }

    private void EnforceDimRaycastBlocking()
    {
        if (dimBackground != null)
        {
            dimBackground.raycastTarget = true;
        }
    }

    private bool HasAllRequiredReferences()
    {
        return overlayCanvas != null &&
               rootPanel != null &&
               dimBackground != null &&
               videoRawImage != null &&
               aspectRatioFitter != null &&
               videoPlayer != null &&
               confirmPromptText != null;
    }

    private void EnsureCanvas()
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

        if (GetComponent<GraphicRaycaster>() == null)
        {
            gameObject.AddComponent<GraphicRaycaster>();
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

    private void EnsureRootPanelAndBackground()
    {
        if (rootPanel == null)
        {
            rootPanel = new GameObject("RootPanel", typeof(RectTransform));
            rootPanel.transform.SetParent(overlayCanvas.transform, false);
            StretchFull(rootPanel.GetComponent<RectTransform>());
        }

        if (dimBackground == null)
        {
            var bgObj = new GameObject("DimBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgObj.transform.SetParent(rootPanel.transform, false);
            StretchFull(bgObj.GetComponent<RectTransform>());
            dimBackground = bgObj.GetComponent<Image>();
            dimBackground.color = dimColor;
            dimBackground.raycastTarget = true;
        }
    }

    private void EnsureVideoDisplay()
    {
        if (videoRawImage == null)
        {
            var containerObj = new GameObject("VideoFrameContainer", typeof(RectTransform));
            containerObj.transform.SetParent(rootPanel.transform, false);
            RectTransform containerRect = containerObj.GetComponent<RectTransform>();
            StretchFull(containerRect);
            containerRect.offsetMin = new Vector2(videoFrameHorizontalPadding.x, videoFrameBottomPadding);
            containerRect.offsetMax = new Vector2(-videoFrameHorizontalPadding.y, -videoFrameTopPadding);

            var rawObj = new GameObject("VideoRawImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(AspectRatioFitter));
            rawObj.transform.SetParent(containerRect, false);
            StretchFull(rawObj.GetComponent<RectTransform>());

            videoRawImage = rawObj.GetComponent<RawImage>();
            videoRawImage.color = Color.white;
            videoRawImage.raycastTarget = false;

            aspectRatioFitter = rawObj.GetComponent<AspectRatioFitter>();
            aspectRatioFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspectRatioFitter.aspectRatio = 16f / 9f;
        }
        else if (aspectRatioFitter == null)
        {
            aspectRatioFitter = videoRawImage.GetComponent<AspectRatioFitter>();
            if (aspectRatioFitter == null)
            {
                aspectRatioFitter = videoRawImage.gameObject.AddComponent<AspectRatioFitter>();
            }
            aspectRatioFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        }
    }

    private void EnsureConfirmPromptText()
    {
        if (confirmPromptText == null)
        {
            var textObj = new GameObject("ConfirmPromptText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(rootPanel.transform, false);
            RectTransform rt = textObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 70f);
            rt.sizeDelta = new Vector2(900f, 64f);

            TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
            tmp.font = ResolveFallbackFontAsset();
            tmp.fontSize = 36f;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;

            confirmPromptText = tmp;
        }
        else if (confirmPromptText.font == null)
        {
            confirmPromptText.font = ResolveFallbackFontAsset();
        }

        if (confirmPromptText != null)
        {
            EnsureLocalizedFont(confirmPromptText);
            confirmPromptText.richText = true;
        }
    }

    private void EnsureVideoPlayer()
    {
        if (videoPlayer == null)
        {
            videoPlayer = GetComponent<VideoPlayer>();
            if (videoPlayer == null)
            {
                videoPlayer = gameObject.AddComponent<VideoPlayer>();
            }
        }
    }

    private static string ResolveCurrentActionMapName()
    {
        if (InputManager.HasInstance &&
            InputManager.Instance.playerInput != null &&
            InputManager.Instance.playerInput.currentActionMap != null)
        {
            return InputManager.Instance.playerInput.currentActionMap.name;
        }

        return "Player";
    }

    private static void ResetResidualPlayerInputs()
    {
        if (InputManager.HasInstance)
        {
            InputManager input = InputManager.Instance;
            input.upPressed = false;
            input.downPressed = false;
            if (input.pc != null)
            {
                input.pc.inputmove = 0f;
            }
            if (input.animator != null)
            {
                input.animator.SetBool("jumpPress", false);
                input.animator.SetBool("sitdown", false);
                input.animator.SetBool("cast", false);
            }
        }

        if (DataBase.Instance != null)
        {
            DataBase.Instance.inputInteraction = false;
        }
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
}
