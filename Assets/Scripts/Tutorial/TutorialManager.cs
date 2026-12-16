using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TutorialManager : MonoBehaviour
{
    private static TutorialManager instance;
    private static bool isApplicationQuitting;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        isApplicationQuitting = false;
    }

    public static bool HasInstance => !isApplicationQuitting && instance != null;

    public static TutorialInputGate ActiveInputGate => !isApplicationQuitting && instance != null ? instance.InputGate : null;

    public static TutorialManager Instance
    {
        get
        {
            if (isApplicationQuitting)
            {
                return null;
            }

            if (instance == null)
            {
                TutorialManager existing = FindFirstObjectByType<TutorialManager>();
                if (existing != null)
                {
                    instance = existing;
                }
                else
                {
                    var managerObject = new GameObject("TutorialManager");
                    instance = managerObject.AddComponent<TutorialManager>();
                }
            }

            return instance;
        }
    }

    public TutorialSessionType CurrentSession { get; private set; } = TutorialSessionType.None;
    public bool IsAnyTutorialActive => CurrentSession != TutorialSessionType.None;
    public TutorialInputGate InputGate { get; } = new TutorialInputGate();

    public event Action<TutorialSessionType> OnSessionStarted;
    public event Action<TutorialSessionType> OnSessionEnded;
    public event Action<TutorialSessionType> OnSessionAborted;

    private TutorialOverlayUI fallbackOverlayUI;

    public TutorialOverlayUI OverlayUI
    {
        get
        {
            if (InGameUIManager.HasInstance)
            {
                return InGameUIManager.Instance.GetOrCreateTutorialOverlayUI();
            }

            InGameUIManager existingInGameUI = FindFirstObjectByType<InGameUIManager>();
            if (existingInGameUI != null)
            {
                return existingInGameUI.GetOrCreateTutorialOverlayUI();
            }

            if (fallbackOverlayUI == null)
            {
                fallbackOverlayUI = FindFirstObjectByType<TutorialOverlayUI>();
            }

            if (fallbackOverlayUI == null)
            {
                var overlayObj = new GameObject("TutorialOverlayUI_Fallback");
                overlayObj.transform.SetParent(transform, false);
                fallbackOverlayUI = overlayObj.AddComponent<TutorialOverlayUI>();
            }

            fallbackOverlayUI.EnsureInitialized();
            return fallbackOverlayUI;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
        SceneManager.activeSceneChanged += HandleActiveSceneChanged;
    }

    private void OnApplicationQuit()
    {
        isApplicationQuitting = true;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
            InputGate.ClearGate();
            CurrentSession = TutorialSessionType.None;
            instance = null;
        }
    }

    public bool TryBeginSession(TutorialSessionType type)
    {
        if (type == TutorialSessionType.None)
        {
            return false;
        }

        if (CurrentSession != TutorialSessionType.None)
        {
            return false;
        }

        CurrentSession = type;
        OnSessionStarted?.Invoke(type);
        return true;
    }

    public void EndSession(TutorialSessionType type)
    {
        if (type == TutorialSessionType.None)
        {
            return;
        }

        if (CurrentSession != type)
        {
            return;
        }

        CurrentSession = TutorialSessionType.None;
        InputGate.ClearGate();
        HideOverlayIfPresent();
        OnSessionEnded?.Invoke(type);
    }

    public void ForceAbortActiveTutorial()
    {
        TutorialSessionType abortedSession = CurrentSession;
        CurrentSession = TutorialSessionType.None;

        InputGate.ClearGate();
        HideOverlayIfPresent();

        if (abortedSession != TutorialSessionType.None)
        {
            OnSessionAborted?.Invoke(abortedSession);
        }
    }

    private void HandleActiveSceneChanged(Scene previousScene, Scene nextScene)
    {
        if (isApplicationQuitting)
        {
            return;
        }

        if (IsAnyTutorialActive || InputGate.IsActive || IsExistingOverlayVisible())
        {
            ForceAbortActiveTutorial();
        }
    }

    private bool IsExistingOverlayVisible()
    {
        if (InGameUIManager.HasInstance &&
            InGameUIManager.Instance.TutorialOverlayUI != null &&
            InGameUIManager.Instance.TutorialOverlayUI.IsVisible)
        {
            return true;
        }

        return fallbackOverlayUI != null && fallbackOverlayUI.IsVisible;
    }

    private void HideOverlayIfPresent()
    {
        if (InGameUIManager.HasInstance && InGameUIManager.Instance.TutorialOverlayUI != null)
        {
            InGameUIManager.Instance.TutorialOverlayUI.Hide();
        }

        if (fallbackOverlayUI != null)
        {
            fallbackOverlayUI.Hide();
        }
    }
}
