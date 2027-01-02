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

#nullable enable
    private readonly Queue<(string scene, Action? callback)> pending = new();
    private AsyncOperation? operation;
    private string? target;
    private Action? onArrival;
    private InputManager? lockedInput;
    private bool busy, wiping, activated, ownsPause;
    private float previousScale;
    private Coroutine? process;
    private Coroutine? initialization;
    private RawImage? overlay;
    private bool lostOverlay;

    public void LoadScene(string sceneName, Action? action = null)
    {
        if (busy)
        {
            pending.Enqueue((sceneName, action));
            return;
        }
        Begin(sceneName, action, false);
    }

    public void LoadFieldScene(string sceneName, FieldWipeDirection direction, Action spawn)
    {
        if (busy) return;
        if (!isActiveAndEnabled || !pixelTransition || !pixelTransition.TryBegin(direction))
        {
            LoadScene(sceneName, () =>
            {
                try { spawn(); }
                finally { InputManager.Instance.LoadCurrentActionMap(); }
            });
            return;
        }
        Begin(sceneName, spawn, true);
    }

    private void Begin(string sceneName, Action? action, bool useWipe)
    {
        gameObject.SetActive(true);
        busy = true;
        wiping = useWipe;
        target = sceneName;
        onArrival = action;
        previousScale = Time.timeScale;
        process = StartCoroutine(RunLoad());
    }

    // Drive one iterator so failures in any synchronous step also release the load gate.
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
        if (pending.Count > 0)
        {
            var next = pending.Dequeue();
            LoadScene(next.scene, next.callback);
        }
    }

    private IEnumerator LoadSteps()
    {
        float close = wiping ? pixelTransition.CloseDuration : 1f;
        float hold = wiping ? pixelTransition.MinimumHoldTime : 1f;
        float open = wiping ? pixelTransition.OpenDuration : 1f;
        if (wiping)
        {
            overlay = pixelTransition.GetComponent<RawImage>();
            lockedInput = InputManager.Instance;
            lockedInput.ToggleCurrentActionMap(false);
            mCanvasGroup.alpha = 0f;
        }

        Pause();
        foreach (var frame in Animate(false, close))
            yield return frame;

        double covered = Time.realtimeSinceStartupAsDouble;
        if (wiping) yield return null;

        SceneManager.sceneLoaded += OnSceneLoaded;
        operation = SceneManager.LoadSceneAsync(target!);
        if (operation == null) throw new InvalidOperationException($"Cannot load {target}");
        operation.allowSceneActivation = false;
        while ((wiping && operation.progress < 0.9f) || Time.realtimeSinceStartupAsDouble - covered < hold)
            yield return null;

        Resume(1f);
        operation.allowSceneActivation = true;
        while (!operation.isDone) yield return null;
        if (!activated) throw new InvalidOperationException($"Scene did not activate: {target}");

        if (wiping)
        {
            foreach (var frame in InitializeScene()) yield return frame;
            if (Time.timeScale > 0f) Pause();
            // Let Start, LateUpdate and camera follow run behind the opaque mask.
            yield return null;
        }
        foreach (var frame in Animate(true, open))
            yield return frame;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != target) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameStateManager.Instance.StateCheck(scene.name);
        activated = true;
        if (!wiping) initialization = StartCoroutine(InitializeScene().GetEnumerator());
    }

    private IEnumerable InitializeScene()
    {
        yield return null;
        Physics2D.SyncTransforms();
        if (Time.timeScale > 0f) yield return new WaitForFixedUpdate();
        Physics2D.SyncTransforms();
        var callback = onArrival;
        onArrival = null;
        initialization = null;
        callback?.Invoke();
    }

    public static float TransitionProgress(float elapsed, float duration) =>
        duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);

    private IEnumerable Animate(bool opening, float duration)
    {
        float elapsed = 0f;
        if (wiping) Draw(opening, 0f);
        double start = Time.realtimeSinceStartupAsDouble;
        while (elapsed < duration)
        {
            if (wiping) yield return null;
            elapsed += Time.unscaledDeltaTime;
            // The first delta can include work before the request (e.g. scene activation).
            if (wiping) elapsed = Mathf.Min(elapsed, (float)(Time.realtimeSinceStartupAsDouble - start));
            Draw(opening, TransitionProgress(elapsed, duration));
            if (!wiping) yield return null;
        }
        Draw(opening, 1f);
    }

    private void Draw(bool opening, float progress)
    {
        if (wiping && !lostOverlay && pixelTransition && pixelTransition.Running)
            pixelTransition.SetProgress(opening, progress);
        else
            mCanvasGroup.alpha = opening ? 1f - progress : progress;
    }

    private void LateUpdate()
    {
        if (!wiping || lostOverlay) return;
        if (pixelTransition && pixelTransition.Running && overlay && overlay.isActiveAndEnabled) return;
        lostOverlay = true;
        if (pixelTransition) pixelTransition.EndTransition();
        mCanvasGroup.alpha = 1f;
    }

    private void Pause()
    {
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
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (operation != null && !operation.isDone) operation.allowSceneActivation = true;
        if (initialization != null) StopCoroutine(initialization);
        initialization = null;
        overlay = null;
        lostOverlay = false;
        operation = null;
        onArrival = null;
        target = null;
        Resume(previousScale);
        if (wiping && pixelTransition) pixelTransition.EndTransition();
        if (mCanvasGroup) mCanvasGroup.alpha = 0f;
        var input = lockedInput;
        lockedInput = null;
        busy = wiping = activated = false;
        process = null;
        if (input != null) input.LoadCurrentActionMap();
    }

    private void OnDisable()
    {
        if (!busy) return;
        if (process != null) StopCoroutine(process);
        pending.Clear();
        Finish();
    }

    public void FadeIn(float fadeOutTime, Action? nextEvent = null)
    {
        StartCoroutine(CoFadeIn(fadeOutTime, nextEvent));
    }

    public void FadeOut(float fadeOutTime, Action? nextEvent = null)
    {
        StartCoroutine(CoFadeOut(fadeOutTime, nextEvent));
    }

    // 투명 -> 불투명
    IEnumerator CoFadeIn(float fadeOutTime, Action? nextEvent = null)
    {
        float process = 0f;
        float duration = 1.0f;
        // Fade In
        while (process < duration)
        {
            process += Time.unscaledDeltaTime / fadeOutTime;
            float t = process / duration; // 0~1로 정규화
            mCanvasGroup.alpha = Mathf.Lerp(0.0f, 1.0f, t);
            yield return null;
        }
        if (nextEvent != null) nextEvent();
    }

    // 불투명 -> 투명
    IEnumerator CoFadeOut(float fadeOutTime, Action? nextEvent = null)
    {
        float process = 0f;
        float duration = 1.0f;
        // Fade In
        while (process < duration)
        {
            process += Time.unscaledDeltaTime / fadeOutTime;
            float t = process / duration; // 0~1로 정규화
            mCanvasGroup.alpha = Mathf.Lerp(1.0f, 0.0f, t);
            yield return null;
        }
        if (nextEvent != null) nextEvent();
    }
}
