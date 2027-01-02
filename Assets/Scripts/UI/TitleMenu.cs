using Asset.Scripts.Manager;
using System;
using System.Collections;
using TMPro;
using UI.Popups;
using UnityEngine;
using UnityEngine.UI;

public class TitleMenu : MonoBehaviour
{
    [SerializeField] private Button pressZ;
    [SerializeField] private Button startBtn;
    [SerializeField] private TMP_Text startText;
    [SerializeField] private Button continueBtn;
    [SerializeField] private TMP_Text continueText;
    [SerializeField] private Button optionBtn;
    [SerializeField] private TMP_Text optionText;
    [SerializeField] private Button configBtn;
    [SerializeField] private TMP_Text configText;
    [SerializeField] private Button keyboardBtn;
    [SerializeField] private TMP_Text keyboardText;
    [SerializeField] private Button gamepadBtn;
    [SerializeField] private TMP_Text gamepadText;
    [SerializeField] private Button quitBtn;
    [SerializeField] private TMP_Text quitText;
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
    [SerializeField] private SaveSlotUI saveSlotUI;

    private bool fileExists;
    private DifficultySelectionUI difficultyUI;


    private void Awake()
    {
        titleCanvas.alpha = 0f;
        menuCanvas.alpha = 0f;
        logoCanvas.alpha = 0f;
    }
    private void Start()
    {
        fileExists = SaveSlotManager.AnySlotExists();
        EnsureSaveSlotUI();
        InputManager.Instance.LoadKeyConfig(InputManager.Instance.playerInput.actions);
        optionManager.Initialize(menuCanvas, optionBtn);
        keyboardManager.Initialize(menuCanvas, optionBtn);
        gamepadManager.Initialize(menuCanvas, optionBtn);
        RefreshLocalization();
        StartCoroutine(WaitForFadeout(1f));
    }

    public void RefreshLocalization()
    {
        if (Parser.Instance == null)
        {
            return;
        }

        if (startText != null) startText.text = Parser.Instance.FindStringByEnum("BTN_START");
        if (continueText != null) continueText.text = Parser.Instance.FindStringByEnum("BTN_CONTINUE");
        if (optionText != null) optionText.text = Parser.Instance.FindStringByEnum("BTN_OPTION");
        if (quitText != null) quitText.text = Parser.Instance.FindStringByEnum("BTN_QUIT");
        if (configText != null) configText.text = Parser.Instance.FindStringByEnum("BTN_CONFIG");
        if (keyboardText != null) keyboardText.text = Parser.Instance.FindStringByEnum("BTN_KEYBOARD_SET");
        if (gamepadText != null) gamepadText.text = Parser.Instance.FindStringByEnum("BTN_GAMEPAD_SET");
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
        GameStateManager.Instance.ClearNewGameDifficulty();
        if (difficultyUI == null) difficultyUI = DifficultySelectionUI.GetOrCreate(this);
        if (difficultyUI == null) return;
        difficultyUI.Open(GameDifficulty.Normal, menuCanvas, OnNewGameDifficultySelected,
            CancelNewGameSelection, false);
    }

    private void OnNewGameDifficultySelected(GameDifficulty difficulty)
    {
        GameStateManager.Instance.SetNewGameDifficulty(difficulty);
        if (!EnsureSaveSlotUI())
        {
            CancelNewGameSelection();
            return;
        }
        saveSlotUI.Open(SaveSlotUIMode.NewGame, menuCanvas,
            OnNewGameSlotSelected, CancelNewGameSelection);
    }

    private void CancelNewGameSelection()
    {
        GameStateManager.Instance.ClearNewGameDifficulty();
        menuCanvas.interactable = true;
        startBtn.Select();
    }
    public void OnContinue()
    {
        GameStateManager.Instance.ClearNewGameDifficulty();
        if (!EnsureSaveSlotUI()) return;
        fileExists = SaveSlotManager.AnySlotExists();
        if (!fileExists)
        {
            SoundManager.Instance.PlaySound2D("cancel", 0f, false, SoundType.SFX);
            return;
        }

        saveSlotUI.Open(
            SaveSlotUIMode.Continue,
            menuCanvas,
            OnContinueSlotSelected,
            RestoreTitleMenuSelection);
    }

    private bool EnsureSaveSlotUI()
    {
        if (saveSlotUI == null) saveSlotUI = SaveSlotUI.GetOrCreate(this);
        if (saveSlotUI != null) return true;

        Debug.LogError("TitleMenu could not open SaveSlotUI because the prefab is missing or invalid.", this);
        return false;
    }

    private void OnNewGameSlotSelected(int slot)
    {
        if (!SaveSlotManager.TryDeleteSlot(slot, out string error))
        {
            GameStateManager.Instance.ClearNewGameDifficulty();
            Debug.LogError(error);
            ShowError("TXT_SAVE_FAILED", "Failed to save the game.", startBtn);
            return;
        }

        SaveSlotManager.SetActiveSlot(slot);
        if (MapManager.Instance != null) MapManager.Instance.ClearMapData();
        StartCoroutine(TitleTransitions());
        GameStateManager.Instance.NewGameStart(true);
        GameStateManager.Instance.activeState.SwitchState();
    }

    private void OnContinueSlotSelected(int slot)
    {
        if (!DataBase.Instance.TryLoadFromJson(slot))
        {
            Debug.LogError(DataBase.Instance.LastLoadError);
            ShowError("TXT_SAVE_LOAD_FAILED", "Failed to load the game.", continueBtn);
            return;
        }

        StartCoroutine(TitleTransitions());
        GameStateManager.Instance.NewGameStart(false);
        GameStateManager.Instance.activeState.SwitchState();
    }

    private void RestoreTitleMenuSelection()
    {
        menuCanvas.interactable = true;
        ActiveStartButton();
    }

    private void ShowError(string key, string fallback, Button returnButton)
    {
        string message = fallback;
        try
        {
            string localized = Parser.Instance.FindStringByEnum(key);
            if (!string.IsNullOrEmpty(localized)) message = localized;
        }
        catch
        {
            // CSV/enum이 아직 로드되지 않은 경우 영문 fallback을 사용한다.
        }

        menuCanvas.interactable = false;
        PopupUI.Instance.SetCanvas(menuCanvas)
            .PopupType(PopupType.message)
            .SetMessage(message)
            .OnClose(() =>
            {
                menuCanvas.interactable = true;
                returnButton.Select();
            })
            .Show();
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
        GameStateManager.Instance.ClearNewGameDifficulty();
        DataBase.Instance.SetDifficulty(GameDifficulty.Normal);
        GameStateManager.Instance.testmap = true;
        GameStateManager.Instance.NewGameStart(true);
        GameStateManager.Instance.activeState.SwitchState();
    }
}
