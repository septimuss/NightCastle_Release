using NightCastle.Transitions;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using Asset.Scripts.Manager;

public class LoadingSceneController : MonoBehaviour
{
    #region Singleton

    private static LoadingSceneController instance;
    public static LoadingSceneController Instance
    {
        get
        {
            if (instance == null)
            {
                LoadingSceneController sceneController = FindFirstObjectByType<LoadingSceneController>();
                if (sceneController != null)
                {
                    instance = sceneController;
                }
                else
                {
                    // 인스턴스가 없다면 생성
                    instance = Create();
                }
            }

            return instance;
        }
    }

    #endregion

    private static LoadingSceneController Create()
    {
        // 리소스에서 로드
        return Instantiate(Resources.Load<LoadingSceneController>("Prefabs/UI/Loading"));
    }

    private void Awake()
    {
        if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
    }

    [SerializeField] private CanvasGroup mCanvasGroup;

    [SerializeField] private PixelTransition pixelTransition;
    public static bool IsTransitioning => instance && instance.busy;
    public static bool ProtectArrival => IsTransitioning && instance.current.NeedsPlayer;
    public enum LoadPhase { Idle, Closing, Loading, Activating, Initializing, PreparingPlayer, Opening }
    public LoadPhase Phase { get; private set; }
    public bool LastArrivalVerified { get; private set; }

    // Arrival contract and presentation are independent. Scripted scenes own their input/clock.
    private enum Arrival { Scripted, Player, Door }
    private readonly struct Request
    {
        internal readonly string SceneName;
        internal readonly Arrival Kind;
        internal readonly Action Init;
        internal readonly FieldWipeDirection Direction;
        internal bool NeedsPlayer => Kind != Arrival.Scripted;
        internal Request(string scene, Arrival kind, Action init, FieldWipeDirection direction = FieldWipeDirection.Auto)
        {
            SceneName = scene;
            Kind = kind;
            Init = init;
            Direction = direction;
        }
    }

    [SerializeField, Min(0.1f)] private float arrivalTimeout = 0.75f;
    [SerializeField] private bool traceLoads;
    private readonly Queue<Request> pending = new Queue<Request>();
    private Request current;
    private AsyncOperation operation;
    private Scene destination;
    private Coroutine process;
    private InputManager lockedInput;
    private bool busy, wiping, ownsPause, activated, committed, lostOverlay;
    private float previousScale, resumeScale;
    private Exception activationError;
    private int serial;
    private PlayerController arriving;
    private RoomManager rooms;
    private Animator animator;
    private SpriteRenderer bodySprite;
    private int renderedFrame;
    private string waiting;
    private bool initialIdleRequired;
    private int firstAirRender;
    private static readonly int EntryState = Animator.StringToHash("entry");

    public void LoadScene(string sceneName, Action action = null) =>
        Submit(new Request(sceneName, Arrival.Scripted, action));

    public void LoadGameplayScene(string sceneName, Action action) =>
        Submit(new Request(sceneName, Arrival.Player, action));

    public void LoadFieldScene(string sceneName, FieldWipeDirection direction, Action spawn) =>
        Submit(new Request(sceneName, Arrival.Door, spawn, direction));

    private void Submit(Request request)
    {
        if (busy)
        {
            // Door requests originate from a scene that is about to be destroyed.
            if (request.Kind == Arrival.Door) return;
            if (request.Kind == Arrival.Player && current.Kind == request.Kind &&
                current.SceneName == request.SceneName) return;
            pending.Enqueue(request);
            return;
        }
        gameObject.SetActive(true);
        current = request;
        previousScale = Time.timeScale;
        busy = true;
        LastArrivalVerified = false;
        serial++;
        process = StartCoroutine(RunLoad());
    }

    private void Mark(LoadPhase phase)
    {
        Phase = phase;
        TraceStep(phase.ToString());
    }

    private void TraceStep(string message)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (traceLoads)
            Debug.Log($"[Load {serial}] {current.SceneName} {current.Kind} {message} frame={Time.frameCount} scale={Time.timeScale}", this);
#endif
    }

    private IEnumerator RunLoad()
    {
        var steps = LoadSteps();
        while (busy)
        {
            try
            {
                if (!steps.MoveNext()) break;
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                break;
            }
            yield return steps.Current;
        }
        Finish();
        if (!busy && pending.Count > 0) Submit(pending.Dequeue());
    }

    private IEnumerator LoadSteps()
    {
        Mark(LoadPhase.Closing);
        if (current.NeedsPlayer)
        {
            lockedInput = InputManager.Instance;
            lockedInput.BeginSceneLock();
        }
        wiping = current.Kind == Arrival.Door && pixelTransition && pixelTransition.TryBegin(current.Direction);
        float close = wiping ? pixelTransition.CloseDuration : 1f;
        float hold = wiping ? pixelTransition.MinimumHoldTime : 1f;
        float open = wiping ? pixelTransition.OpenDuration : 1f;
        if (wiping) mCanvasGroup.alpha = 0f;
        Pause();
        foreach (var frame in Animate(false, close)) yield return frame;
        double covered = Time.realtimeSinceStartupAsDouble;
        yield return null;

        Mark(LoadPhase.Loading);
        SceneManager.sceneLoaded += OnSceneLoaded;
        operation = SceneManager.LoadSceneAsync(current.SceneName);
        if (operation == null) throw new InvalidOperationException($"Cannot load {current.SceneName}");
        operation.allowSceneActivation = false;
        while (operation.progress < 0.9f || Time.realtimeSinceStartupAsDouble - covered < hold)
            yield return null;

        Mark(LoadPhase.Activating);
        // Existing UI, wave and game-state loads can intentionally leave a paused scene.
        if (!ownsPause && Time.timeScale == 0f) Time.timeScale = 1f;
        else Resume(1f);
        operation.allowSceneActivation = true;
        while (!operation.isDone) yield return null;
        if (activationError != null) throw new InvalidOperationException("StateCheck failed", activationError);
        if (!activated || !destination.isLoaded || SceneManager.GetActiveScene() != destination)
            throw new InvalidOperationException($"Unexpected scene after loading {current.SceneName}");

        // Let scene Start and the tilemap update before running the one arrival callback.
        Mark(LoadPhase.Initializing);
        yield return null;
        Physics2D.SyncTransforms();
        double tick = Time.fixedTimeAsDouble;
        double limit = Time.realtimeSinceStartupAsDouble + 0.25;
        while (Time.timeScale > 0f && Time.fixedTimeAsDouble == tick && Time.realtimeSinceStartupAsDouble < limit)
            yield return null;
        Physics2D.SyncTransforms();
        current.Init?.Invoke();
        TraceStep("callback complete");

        if (current.NeedsPlayer)
        {
            Mark(LoadPhase.PreparingPlayer);
            DaynightManager.RefreshSceneLights(destination);
            foreach (var frame in PreparePlayer()) yield return frame;
            // Do not suspend a scene-owned event or a shop's tutorial during a long fade.
            if (current.Kind == Arrival.Door && Time.timeScale > 0f) Pause();
        }
        committed = true;
        Mark(LoadPhase.Opening);
        foreach (var frame in Animate(true, open)) yield return frame;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!busy || scene.name != current.SceneName || mode != LoadSceneMode.Single) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        destination = scene;
        try
        {
            GameStateManager.Instance.StateCheck(scene.name);
            activated = true;
        }
        catch (Exception e) { activationError = e; }
    }

    private IEnumerable PreparePlayer()
    {
        var db = DataBase.Instance;
        arriving = db.playerController;
        if (!arriving || arriving.gameObject.scene != destination)
            throw new InvalidOperationException($"[Load] Missing destination player in {current.SceneName}");
        animator = db.animator;
        if (animator && animator.transform.IsChildOf(arriving.transform))
        {
            bodySprite = animator.GetComponent<SpriteRenderer>();
            if (!bodySprite) bodySprite = animator.GetComponentInChildren<SpriteRenderer>();
            initialIdleRequired = current.Kind == Arrival.Door && animator.GetBehaviour<BehaviourEnochIdle>() != null;
        }
        else animator = null;

        Physics2D.SyncTransforms();
        rooms = RoomManager.Instance;
        if (rooms) rooms.Prepare(arriving);
        firstAirRender = renderedFrame = -1;
        waiting = "world camera not rendered";
        TraceStep($"spawn={arriving.GetInstanceID()} room={(rooms && rooms.Selected ? rooms.Selected.roomId : -1)}");
        UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += OnRendered;
        Camera.onPostRender += CheckCamera;
        double deadline = Time.realtimeSinceStartupAsDouble + Mathf.Max(0.1f, arrivalTimeout);
        // Only inspect a completed render from this request. No scaled waits, including on timeout.
        while (renderedFrame < 0 && Time.realtimeSinceStartupAsDouble < deadline)
            yield return null;
        StopWatching();
        LastArrivalVerified = renderedFrame >= 0;
        if (!LastArrivalVerified)
            Debug.LogWarning($"[Load {serial}] {current.SceneName}: preparation timed out ({waiting}). Opening in recovery mode.", this);
        else TraceStep($"world ready at frame={renderedFrame}");
    }

    private void OnRendered(UnityEngine.Rendering.ScriptableRenderContext context, Camera cam) => CheckCamera(cam);

    private void CheckCamera(Camera cam)
    {
        if (renderedFrame >= 0 || !cam || cam.cameraType != CameraType.Game || !arriving ||
            arriving.gameObject.scene != destination || !cam.isActiveAndEnabled) return;
        if (rooms && rooms.HasRoomCameras)
        {
            var room = rooms.Selected;
            if (!room || !room.View || room.View.Follow != rooms.Follow)
            { waiting = "room selection / Follow"; return; }
            var brain = cam.GetComponent<Cinemachine.CinemachineBrain>();
            if (!brain || !brain.isActiveAndEnabled)
            {
                if (cam == Camera.main) waiting = "missing or inactive Cinemachine Brain";
                return;
            }
            if (brain.IsBlending || !ReferenceEquals(brain.ActiveVirtualCamera, room.View))
            { waiting = "Cinemachine live camera / blend"; return; }
        }
        else if (cam != Camera.main) return;

        if (!arriving.HasArrivalPhysics)
        { waiting = "first player physics update"; return; }
        if (!animator || !animator.isActiveAndEnabled || !animator.isInitialized ||
            !bodySprite || !bodySprite.enabled || !bodySprite.gameObject.activeInHierarchy ||
            !bodySprite.sprite || bodySprite.color.a <= 0f || bodySprite.forceRenderingOff)
        { waiting = "player animator / sprite"; return; }
        if ((cam.cullingMask & (1 << bodySprite.gameObject.layer)) == 0)
        { waiting = "player layer excluded by world camera"; return; }
        Vector3 point = cam.WorldToViewportPoint(bodySprite.bounds.center);
        if (point.z < cam.nearClipPlane || point.z > cam.farClipPlane ||
            point.x < 0f || point.x > 1f || point.y < 0f || point.y > 1f)
        { waiting = "player outside world camera"; return; }

        // Enoch's entry clip initializes behaviours but still shows the prefab sprite.
        if (animator.layerCount == 0 || animator.IsInTransition(0) ||
            animator.GetCurrentAnimatorStateInfo(0).shortNameHash == EntryState ||
            animator.GetBool("grounded") != arriving.GetGrounded())
        { waiting = "ground / base animation"; return; }
        // A spawn slightly above the floor may report air for its first physics tick.
        // A real fall must never be held until landing.
        if (!arriving.GetGrounded())
        {
            if (firstAirRender < 0) firstAirRender = Time.frameCount;
            if (firstAirRender == Time.frameCount) { waiting = "first airborne sample"; return; }
        }
        if (initialIdleRequired && arriving.GetGrounded() && !animator.GetBool("run") && !arriving.HasEnteredArrivalIdle)
        { waiting = "initial idle"; return; }
        var weapon = DataBase.Instance.equippedWeapon;
        if (weapon != null && weapon.itemId != 0)
        {
            int layer = animator.GetLayerIndex(weapon.itemSubType.ToString());
            if (layer < 0 || animator.GetInteger("ActiveAttackLayer") != layer ||
                animator.GetLayerWeight(layer) < 0.99f || animator.IsInTransition(layer))
            { waiting = "weapon layer"; return; }
        }
        renderedFrame = Time.frameCount;
        TraceStep($"camera={cam.name} sprite={bodySprite.sprite.name} grounded={arriving.GetGrounded()}");
    }

    private void StopWatching()
    {
        UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= OnRendered;
        Camera.onPostRender -= CheckCamera;
    }

    public static float TransitionProgress(float elapsed, float duration) =>
        duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);

    private IEnumerable Animate(bool opening, float duration)
    {
        float elapsed = 0f;
        Draw(opening, 0f);
        double start = Time.realtimeSinceStartupAsDouble;
        while (elapsed < duration)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            // The first delta can include work before the request (e.g. scene activation).
            elapsed = Mathf.Min(elapsed, (float)(Time.realtimeSinceStartupAsDouble - start));
            Draw(opening, TransitionProgress(elapsed, duration));
        }
        Draw(opening, 1f);
    }

    private void Draw(bool opening, float progress)
    {
        if (wiping && !lostOverlay && pixelTransition && pixelTransition.Running)
            pixelTransition.SetProgress(opening, progress);
        else if (lostOverlay && !opening)
            mCanvasGroup.alpha = 1f;
        else
            mCanvasGroup.alpha = opening ? 1f - progress : progress;
    }

    private void LateUpdate()
    {
        if (!wiping || lostOverlay) return;
        if (pixelTransition && pixelTransition.HasLiveOverlay) return;
        lostOverlay = true;
        if (pixelTransition) pixelTransition.EndTransition();
        mCanvasGroup.alpha = 1f;
    }

    private void Pause()
    {
        if (Time.timeScale == 0f) return;
        resumeScale = Time.timeScale;
        ownsPause = true;
        Time.timeScale = 0f;
    }

    private void Resume(float scale)
    {
        if (ownsPause && Time.timeScale == 0f) Time.timeScale = scale;
        ownsPause = false;
    }

    private void Finish()
    {
        if (!busy) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        StopWatching();
        if (operation != null && !operation.isDone) operation.allowSceneActivation = true;
        if (ownsPause) Resume(committed ? resumeScale : previousScale);
        else if (!committed && Time.timeScale == 1f) Time.timeScale = previousScale;
        if (committed && current.Kind == Arrival.Door && Time.timeScale == 1f)
            Time.timeScale = previousScale;
        if (wiping && pixelTransition) pixelTransition.EndTransition();
        if (mCanvasGroup) mCanvasGroup.alpha = 0f;
        var input = lockedInput;
        lockedInput = null;
        operation = null;
        activationError = null;
        arriving = null;
        rooms = null;
        animator = null;
        bodySprite = null;
        initialIdleRequired = false;
        lostOverlay = wiping = activated = committed = false;
        process = null;
        destination = default;
        current = default;
        Phase = LoadPhase.Idle;
        busy = false;
        if (input) input.EndSceneLock();
    }

    private void OnDisable()
    {
        if (!busy) return;
        if (process != null) StopCoroutine(process);
        pending.Clear();
        Finish();
    }

    public void FadeIn(float fadeOutTime, Action nextEvent = null)
    {
        StartCoroutine(CoFadeIn(fadeOutTime, nextEvent));
    }

    public void FadeOut(float fadeOutTime, Action nextEvent = null)
    {
        StartCoroutine(CoFadeOut(fadeOutTime, nextEvent));
    }

    // 투명 -> 불투명
    IEnumerator CoFadeIn(float fadeOutTime, Action nextEvent = null)
    {
        while (busy) yield return null;
        float process = 0f;
        float duration = 1.0f;
        // Fade In
        while (process < duration)
        {
            if (busy) { yield return null; continue; }
            process += fadeOutTime <= 0f ? 1f : Time.unscaledDeltaTime / fadeOutTime;
            float t = process / duration; // 0~1로 정규화
            mCanvasGroup.alpha = Mathf.Lerp(0.0f, 1.0f, t);
            yield return null;
        }
        if (nextEvent != null) nextEvent();
    }

    // 불투명 -> 투명
    IEnumerator CoFadeOut(float fadeOutTime, Action nextEvent = null)
    {
        while (busy) yield return null;
        float process = 0f;
        float duration = 1.0f;
        // Fade In
        while (process < duration)
        {
            if (busy) { yield return null; continue; }
            process += fadeOutTime <= 0f ? 1f : Time.unscaledDeltaTime / fadeOutTime;
            float t = process / duration; // 0~1로 정규화
            mCanvasGroup.alpha = Mathf.Lerp(1.0f, 0.0f, t);
            yield return null;
        }
        if (nextEvent != null) nextEvent();
    }
}
