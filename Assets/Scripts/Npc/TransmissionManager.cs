using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TransmissionManager : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private CanvasGroup canvas;
    [SerializeField] private GameObject menuBox;
    [SerializeField] private Button transmissionButton;
    [SerializeField] private Button talkButton;
    [SerializeField] private Button leaveButton;
    [SerializeField] private Button difficultyButton;
    [SerializeField] private TMP_Text top;
    [SerializeField] private ShopNpcController shopNpcController;
    private DifficultySelectionUI difficultyUI;

    [Header("Dialog ID")]
    [SerializeField] private float waitDuration = 0.5f;
    [SerializeField] private string dialogContextKey = "Rebecca";
    [SerializeField] private int nightBossMeetDialogId = 2100;
    [SerializeField] private int transmissionOpendDialogId = 2020;
    [SerializeField] private int innOpendDialogId = 2200;
    [SerializeField] private int smithOpendDialogId = 2300;
    [SerializeField] private int labOpendDialogId = 2400;
    [SerializeField] private int saberOpendDialogId = 2500;
    [SerializeField] private int assassinOpendDialogId = 2600;
    [SerializeField] private int angelOpendDialogId = 2700;
    [SerializeField] private int eligosOpendDialogId = 2800;
    [SerializeField] private int nightbossOpendDialogId = 2900;

    [SerializeField] private int normalDialogId = 2000;
    [SerializeField] private int talkDialogId = 2020;
    [SerializeField] private int byeDialogId = 0;

    private int pendingDialogId; // 이번에 "처음" 출력할 대사 ID (없으면 0)

    private void Awake()
    {
        SetupButtonTexts();
        if (difficultyButton != null)
        {
            difficultyButton.onClick.AddListener(OnDifficultyButtonClicked);
        }
    }

    private void Start()
    {
        DataBase.Instance.staminaManager.SwitchStaminaRegen(false);
        DataBase.Instance.PauseGame(false);
        menuBox.SetActive(false);
        canvas.interactable = false;

        EvaluateFirstTimeDialog();

        bool isTransmissionActive = GetTransmissionCondition();

        if (pendingDialogId != 0)
        {
            EnsureInteractionRecorded(pendingDialogId);

            if (isTransmissionActive)
            {
                StartCoroutine(WaitForDialog(waitDuration, pendingDialogId, ShowTransmissionMenu));
            }
            else
            {
                StartCoroutine(WaitForDialog(waitDuration, pendingDialogId, LeaveToChapel));
            }
            return;
        }

        if (isTransmissionActive)
        {
            if (IsRecorded(transmissionOpendDialogId))
            {
                ShowTransmissionMenu();
            }
            else
            {
                EnsureInteractionRecorded(transmissionOpendDialogId);
                StartCoroutine(WaitForDialog(waitDuration, transmissionOpendDialogId, ShowTransmissionMenu));
            }
        }
        else
        {
            StartCoroutine(WaitForDialog(waitDuration, normalDialogId, LeaveToChapel));
        }
    }

    private void SetupButtonTexts()
    {
        if (top != null)
        {
            top.text = Parser.Instance.FindStringByEnum("TXT_CHAPEL_TOP");
        }
        if (difficultyButton != null)
        {
            difficultyButton.GetComponentInChildren<TMP_Text>().text =
                Parser.Instance.FindStringByEnum("BTN_DIFFICULTY_CHANGE");
        }
        transmissionButton.GetComponentInChildren<TMP_Text>().text =
            Parser.Instance.FindStringByEnum("BTN_REBECCA_TRANS");
        talkButton.GetComponentInChildren<TMP_Text>().text =
            Parser.Instance.FindStringByEnum("BTN_TALK");
        leaveButton.GetComponentInChildren<TMP_Text>().text =
            Parser.Instance.FindStringByEnum("BTN_LEAVE");
    }

    /// <summary>
    /// DB의 현재 상태를 조회하여 아직 한 번도 출력하지 않은 첫 달성 조건 대사 ID를 우선순위대로 반환한다.
    /// </summary>
    public static int EvaluatePendingFirstTimeDialogId(
        int nightBossMeetId,
        int innOpenedId,
        int smithOpenedId,
        int labOpenedId,
        int saberDefeatedId,
        int assassinDefeatedId,
        int angelDefeatedId,
        int eligosDefeatedId,
        int nightBossDefeatedId)
    {
        if (DataBase.Instance == null) return 0;

        int resolved = 0;

        CheckCandidate(DataBase.Instance.nightBossMeet, nightBossMeetId);
        CheckCandidate(DataBase.Instance.IsShopOpened("inn"), innOpenedId);
        CheckCandidate(DataBase.Instance.IsShopOpened("smith"), smithOpenedId);
        CheckCandidate(DataBase.Instance.IsShopOpened("lab"), labOpenedId);
        CheckCandidate(DataBase.Instance.IsBossDefeated("Saber"), saberDefeatedId);
        CheckCandidate(DataBase.Instance.IsBossDefeated("Assassin"), assassinDefeatedId);
        CheckCandidate(DataBase.Instance.IsBossDefeated("Angel"), angelDefeatedId);
        CheckCandidate(DataBase.Instance.IsBossDefeated("Eligos"), eligosDefeatedId);
        CheckCandidate(DataBase.Instance.IsBossDefeated("NightBoss"), nightBossDefeatedId);

        return resolved;

        void CheckCandidate(bool condition, int dialogId)
        {
            if (resolved != 0) return;
            if (!condition) return;
            if (dialogId == 0) return;
            if (IsInteractionRecorded(dialogId)) return;

            resolved = dialogId;
        }
    }

    private static bool IsInteractionRecorded(int dialogId)
    {
        return DataBase.Instance != null
            && DataBase.Instance.interactions != null
            && DataBase.Instance.interactions.Exists(x => x.id == dialogId);
    }

    private void EvaluateFirstTimeDialog()
    {
        pendingDialogId = EvaluatePendingFirstTimeDialogId(
            nightBossMeetDialogId,
            innOpendDialogId,
            smithOpendDialogId,
            labOpendDialogId,
            saberOpendDialogId,
            assassinOpendDialogId,
            angelOpendDialogId,
            eligosOpendDialogId,
            nightbossOpendDialogId);
    }

    private bool IsRecorded(int dialogId)
    {
        return IsInteractionRecorded(dialogId);
    }

    private bool GetTransmissionCondition()
    {
        return DataBase.Instance.transmissionActive;
    }

    /// <summary>
    /// dialogId가 아직 기록되지 않았다면 interactions에 1회용으로 기록
    /// </summary>
    private void EnsureInteractionRecorded(int dialogId)
    {
        if (dialogId == 0) return;
        var exists = DataBase.Instance.interactions.Find(x => x.id == dialogId);
        if (exists != null) return;

        var interaction = new Interaction
        {
            id = dialogId,
            active = false,
            loop = false
        };
        DataBase.Instance.interactions.Add(interaction);
    }

    private IEnumerator WaitForDialog(float wait, int dialogId, Action action)
    {
        yield return new WaitForSecondsRealtime(wait);
        if (dialogId > 0)
        {
            shopNpcController?.SetTalking(true);
        }
        NPCDialogManager.ShowUIDialog(dialogId, false, action, dialogContextKey);
    }

    private void ShowTransmissionMenu()
    {
        SetupButtonTexts();
        if (difficultyButton != null)
        {
            difficultyButton.gameObject.SetActive(CanChangeDifficulty());
        }
        ConfigureMenuNavigation();
        canvas.interactable = true;
        menuBox.SetActive(true);
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        transmissionButton.Select();
        shopNpcController?.ResetExpression();
    }

    private bool CanChangeDifficulty()
    {
        return DataBase.Instance.transmissionActive &&
            SceneManager.GetActiveScene().name == "Rebecca";
    }

    public void OnDifficultyButtonClicked()
    {
        if (!CanChangeDifficulty() || !menuBox.activeInHierarchy || !canvas.interactable) return;
        if (difficultyUI == null) difficultyUI = DifficultySelectionUI.GetOrCreate(canvas);
        if (difficultyUI == null) return;
        difficultyUI.Open(DataBase.Instance.CurrentDifficulty, canvas, difficulty =>
        {
            if (CanChangeDifficulty() && DataBase.Instance.CurrentDifficulty != difficulty)
                DataBase.Instance.SetDifficulty(difficulty);
            ReturnFromDifficulty();
        }, ReturnFromDifficulty, true);
        menuBox.SetActive(false);
    }

    private void ReturnFromDifficulty()
    {
        ShowTransmissionMenu();
        if (difficultyButton != null && difficultyButton.gameObject.activeInHierarchy)
        {
            difficultyButton.Select();
        }
    }

    private void ConfigureMenuNavigation()
    {
        Button[] buttons = difficultyButton != null && difficultyButton.gameObject.activeSelf
            ? new[] { transmissionButton, talkButton, difficultyButton, leaveButton }
            : new[] { transmissionButton, talkButton, leaveButton };
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = buttons[(i + buttons.Length - 1) % buttons.Length],
                selectOnDown = buttons[(i + 1) % buttons.Length],
            };
        }
    }

    public void OnTransmissionButtonClicked()
    {
        canvas.interactable = false;
        menuBox.SetActive(false);
        MapUI.Instance.ShowChapelSelectionMode();
    }

    public void ReturnFromMap()
    {
        DataBase.Instance.PauseGame(false);
        InputManager.Instance.SwitchActionMap("UI");
        ShowTransmissionMenu();
        transmissionButton.Select();
    }

    public void OnTalkButtonClicked()
    {
        canvas.interactable = false;
        menuBox.SetActive(false);
        StartCoroutine(WaitForDialog(waitDuration, talkDialogId, ShowTransmissionMenu));
    }

    public void OnLeaveButtonClicked()
    {
        canvas.interactable = false;
        menuBox.SetActive(false);
        shopNpcController?.SetSmiling(true);
        if (byeDialogId > 0)
        {
            StartCoroutine(WaitForDialog(waitDuration, byeDialogId, LeaveToChapel));
        }
        else
        {
            LeaveToChapel();
        }
    }

    public void LeaveToChapel()
    {
        shopNpcController?.SetTalking(false);
        LoadingSceneController.Instance.LoadScene("Chapel", OnLeaveComplete);
    }

    private void OnLeaveComplete()
    {
        Vector2 playerPos = Parser.Instance.rebeccaPos;
        DataBase.Instance.CreatePlayerCharacter(playerPos);
        DataBase.Instance.LoadFromDataBase();
        WorldTime.WorldTime.Instance.StartWorldTime();
        InGameUIManager.Instance.UISetActive(true);
        DataBase.Instance.staminaManager.SwitchStaminaRegen(true);
        DataBase.Instance.PauseGame(false);
        InputManager.Instance.LoadCurrentActionMap();
    }
}
