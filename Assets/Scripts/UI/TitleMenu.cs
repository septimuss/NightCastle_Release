using Asset.Scripts.Manager;
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class TitleMenu : MonoBehaviour
{
    [SerializeField] private Button pressZ;
    [SerializeField] private Button startBtn;
    [SerializeField] private Button continueBtn;
    [SerializeField] private Button optionBtn;
    [SerializeField] private Button configBtn;
    [SerializeField] private Button keyboardBtn;
    [SerializeField] private Button gamepadBtn;
    [SerializeField] private Button quitBtn;
    [SerializeField] private CanvasGroup menuCanvas;
    [SerializeField] private CanvasGroup logoCanvas;
    [SerializeField] private CanvasGroup titleCanvas;
    [SerializeField] private CanvasGroup castleCanvas;
    [SerializeField] private CanvasGroup optionCanvas;
    [SerializeField] private CanvasGroup keyboardCanvas;
    [SerializeField] private CanvasGroup gamepadCanvas;

    [SerializeField] private OptionManager optionManager;
    [SerializeField] private KeySettingManager keyboardManager;
    [SerializeField] private KeySettingManager gamepadManager;
    [SerializeField] private float logoDelay;

    private string m_Path;
    private string save_Path;
    private bool fileExists;


    private void Awake()
    {
        titleCanvas.alpha = 0f;
        menuCanvas.alpha = 0f;
        logoCanvas.alpha = 0f;
    }
    private void Start()
    {
        m_Path = Application.persistentDataPath;
#if UNITY_EDITOR
        // 에디터: 평문 JSON
        save_Path = System.IO.Path.Combine(m_Path, "data.json");
#else
    // 빌드: 암호화 SAV
    save_Path = System.IO.Path.Combine(m_Path, "data.sav");
#endif
        fileExists = File.Exists(save_Path);
        Debug.Log(save_Path);
        InputManager.Instance.LoadKeyConfig(InputManager.Instance.playerInput.actions);
        optionManager.Initialize(menuCanvas, optionBtn);
        keyboardManager.Initialize(menuCanvas, optionBtn);
        gamepadManager.Initialize(menuCanvas, optionBtn);
        StartCoroutine(WaitForFadeout(1f));
    }

    private IEnumerator WaitForFadeout(float _wait)
    {
        yield return new WaitForSecondsRealtime(_wait);
        SoundManager.Instance.TransitionBGM("title", 1f);
        StartCoroutine(CoFadeOut(logoDelay, castleCanvas, TitleFadeIn));
    }
    private void TitleFadeIn()
    {
        StartCoroutine(CoFadeIn(1f, titleCanvas, LogoFadeIn));
        pressZ.gameObject.SetActive(true);
    }
    private void LogoFadeIn()
    {
        StartCoroutine(CoFadeIn(2f, logoCanvas));
        pressZ.Select();
    }

    public void ActiveStartButton()
    {
        if (!fileExists)
        {
            startBtn.Select();
        }
        else
        {
            continueBtn.Select();
        }
    }
#nullable enable
    IEnumerator CoFadeIn(float _fadeTime, CanvasGroup _canvas, Action? nextEvent = null)
    {
        float process = 0f;
        // Fade In
        while (process < 1.0f)
        {
            process += Time.deltaTime / _fadeTime;
            _canvas.alpha = Mathf.Lerp(0.0f, 1.0f, process);  // Fade from 0 to 1
            yield return null;
        }
        if (nextEvent != null) nextEvent();
    }
    IEnumerator CoFadeOut(float duration, CanvasGroup canvas, Action? nextEvent = null)
    {
        if (canvas == null) yield break;

        if (duration <= 0f)
        {
            canvas.alpha = 0f;
            nextEvent?.Invoke();
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;                     // 필요 시 Time.unscaledDeltaTime
            float t = Mathf.Clamp01(elapsed / duration);   // 0 → 1
            canvas.alpha = Mathf.Lerp(1f, 0.2f, t);          // 1에서 0으로 부드럽게
            yield return null;
        }
        nextEvent?.Invoke();
    }

    public void OnPressZ()
    {
        StartCoroutine(CoFadeIn(1f, menuCanvas, ActiveStartButton));
        pressZ.gameObject.SetActive(false);
        MenuBtnToggle(true);
    }
    public void MenuBtnToggle(bool toggle)
    {
        startBtn.gameObject.SetActive(toggle);
        continueBtn.gameObject.SetActive(toggle);
        optionBtn.gameObject.SetActive(toggle);
        quitBtn.gameObject.SetActive(toggle);
    }
    private void OptionBtnToggle(bool toggle)
    {
        configBtn.gameObject.SetActive(toggle);
        keyboardBtn.gameObject.SetActive(toggle);
        gamepadBtn.gameObject.SetActive(toggle);
    }
    public void OnStart()
    {
        StartCoroutine(TitleTransitions());
        // 게임을 첨 시작 = NewGameStart(true)

        GameStateManager.Instance.NewGameStart(true);
        GameStateManager.Instance.activeState.SwitchState();
    }
    public void OnContinue()
    {
        if (!fileExists)
        {
            SoundManager.Instance.PlaySound2D("cancel", 0f, false, SoundType.SFX);
            return;
        }
        else
        {
            StartCoroutine(TitleTransitions());
            // 게임을 로드 = NewGameStart(false)
            GameStateManager.Instance.NewGameStart(false);
            GameStateManager.Instance.activeState.SwitchState();
        }
    }
    public void OnOption()
    {
        menuCanvas.interactable = false;
        menuCanvas.alpha = 0f;
        MenuBtnToggle(false);
        OptionBtnToggle(true);
        StartCoroutine(CoFadeIn(1f, optionCanvas, OptionMenuOpen));
    }
    private void OptionMenuOpen()
    {
        configBtn.Select();
    }
    public void OnConfig()
    {
        OptionBtnToggle(false);
        optionManager.OnOption();
    }
    public void OnKeyboardConfig()
    {
        OptionBtnToggle(false);
        keyboardManager.Show();
    }
    public void OnGamepadConfig()
    {
        OptionBtnToggle(false);
        gamepadManager.Show();
    }
    public void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // 실제 빌드된 게임에서 실행 중이라면 게임 종료
        Application.Quit();
#endif
    }

    IEnumerator TitleTransitions()
    {
        menuCanvas.interactable = false;
        menuCanvas.alpha = 0f;
        SoundManager.Instance.FadeCurrentBGMOut(1f); // 1.5초에 걸쳐 0으로
        SoundManager.Instance.PlaySound2D("start", 0f, false, SoundType.SFX);
        yield return null;
    }

    public void OnTest()
    {
        GameStateManager.Instance.testmap = true;
        GameStateManager.Instance.NewGameStart(true);
        GameStateManager.Instance.activeState.SwitchState();
    }
}
