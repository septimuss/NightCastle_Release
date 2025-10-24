using System;
using System.Collections;
using TMPro;
using UI.Dialogs;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class TransmissionManager : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private CanvasGroup canvas;
    [SerializeField] private GameObject menuBox;
    [SerializeField] private Button transmissionButton;
    [SerializeField] private Button talkButton;
    [SerializeField] private Button leaveButton;

    [Header("Dialog ID")]

    [SerializeField] private int nightBossMeetDialogId;
    [SerializeField] private int transmissionOpendDialogId;
    [SerializeField] private int innOpendDialogId;
    [SerializeField] private int smithOpendDialogId;
    [SerializeField] private int labOpendDialogId;
    [SerializeField] private int saberOpendDialogId;
    [SerializeField] private int assassinOpendDialogId; // 원본: "Assasin" 조건명은 DB 쪽에 맞추세요.
    [SerializeField] private int angelOpendDialogId;
    [SerializeField] private int eligosOpendDialogId;
    [SerializeField] private int nightbossOpendDialogId;

    [SerializeField] private int normalDialogId;
    [SerializeField] private int talkDialogId;
    [SerializeField] private int byeDialogId;

    private bool newDialog;
    private int pendingDialogId; // 이번에 “처음” 출력할 대사 ID (없으면 0)

    private InteractionManager interactionManager;
    private Animator animator;

    private void Awake()
    {
        SetupButtonTexts();
        TryGetComponent(out interactionManager);
        TryGetComponent(out animator);
    }

    private void OnEnable()
    {
        if (interactionManager != null)
        {
            interactionManager.OnInteractionTriggered += HandleInteraction;
        }

        // 현재 상태에서 최초 달성 조건이 있는지 사전 점검
        EvaluateFirstTimeDialog();
    }

    private void OnDisable()
    {
        if (interactionManager != null)
        {
            interactionManager.OnInteractionTriggered -= HandleInteraction;
        }
    }

    private void HandleInteraction()
    {
        if (interactionManager != null)
        {
            interactionManager.triggercollider.enabled = false;
        }

        StartTransmissionSequence();
    }

    private void SetupButtonTexts()
    {
        transmissionButton.GetComponentInChildren<TMP_Text>().text = Parser.Instance.FindStringByEnum("BTN_REBECCA_TRANS");
        talkButton.GetComponentInChildren<TMP_Text>().text = Parser.Instance.FindStringByEnum("BTN_TALK");
        leaveButton.GetComponentInChildren<TMP_Text>().text = Parser.Instance.FindStringByEnum("BTN_LEAVE");
    }

    /// <summary>
    /// Start 시점의 상황에 따라:
    /// 1) pendingDialogId(처음 달성)가 있으면: 그 대사 1회 출력 + interactions에 저장.
    ///    - transmissionActive면 대사 후 메뉴 표시
    ///    - 아니면 일반처럼 복귀
    /// 2) 없으면 기존 로직 유지
    /// </summary>
    private void StartTransmissionSequence()
    {
        DataBase.Instance.PauseGame(interactionManager != null && interactionManager.pauseGame);
        InputManager.Instance.SwitchActionMap("UI");

        bool isTransmissionActive = GetTransmissionCondition();

        if (pendingDialogId != 0)
        {
            // 처음 달성된 조건의 대사를 1회만 출력하도록 즉시 기록
            EnsureInteractionRecorded(pendingDialogId);

            // 전송 가능 여부에 따라 후속 액션 분기
            if (isTransmissionActive)
            {
                StartCoroutine(WaitForDialog(1f, pendingDialogId, ShowTransmissionMenu));
            }
            else
            {
                StartCoroutine(WaitForDialog(1f, pendingDialogId, LeaveToGame));
            }
            return;
        }

        // 여기부터는 기존 동작
        if (isTransmissionActive)
        {
            var interaction = DataBase.Instance.interactions.Find(x => x.id == transmissionOpendDialogId);
            if (interaction != null)
            {
                // 바로 메뉴 표시
                ShowTransmissionMenu();
            }
            else
            {
                // 전송 시스템 최초 안내 대사 1회 출력 후 기록하고 메뉴
                EnsureInteractionRecorded(transmissionOpendDialogId);
                StartCoroutine(WaitForDialog(1f, transmissionOpendDialogId, ShowTransmissionMenu));
            }
        }
        else
        {
            // 일반 대사 출력 후 종료
            StartCoroutine(WaitForDialog(1f, normalDialogId, LeaveToGame));
        }
    }

    /// <summary>
    /// DB의 현재 상태를 조회하여 “아직 한 번도 출력하지 않은 첫 달성 조건”을 탐지.
    /// 탐지 시 pendingDialogId 설정 및 newDialog=true
    /// </summary>
    private void EvaluateFirstTimeDialog()
    {
        animator.SetBool("pray", true);
        pendingDialogId = 0;
        newDialog = false;

        // 위에서 아래로 "우선순위"를 유지하면서,
        // 아직 기록되지 않은 첫 번째 조건을 하나만 선택
        CheckCandidate(DataBase.Instance.nightBossMeet, nightBossMeetDialogId);
        CheckCandidate(DataBase.Instance.IsShopOpened("inn"), innOpendDialogId);
        CheckCandidate(DataBase.Instance.IsShopOpened("smith"), smithOpendDialogId);
        CheckCandidate(DataBase.Instance.IsShopOpened("lab"), labOpendDialogId);
        CheckCandidate(DataBase.Instance.IsBossDefeated("Saber"), saberOpendDialogId);
        CheckCandidate(DataBase.Instance.IsBossDefeated("Assassin"), assassinOpendDialogId);
        CheckCandidate(DataBase.Instance.IsBossDefeated("Angel"), angelOpendDialogId);
        CheckCandidate(DataBase.Instance.IsBossDefeated("Eligos"), eligosOpendDialogId);
        CheckCandidate(DataBase.Instance.IsBossDefeated("NightBoss"), nightbossOpendDialogId);


        // 로컬 헬퍼: 아직 아무 것도 선택되지 않았고, 조건이 참이며, 기록도 안됐으면 채택
        void CheckCandidate(bool condition, int dialogId)
        {
            if (pendingDialogId != 0) return;      // 이미 하나 고른 경우 더 내려가지 않음
            if (!condition) return;                // 조건 불충족
            if (dialogId == 0) return;             // 미세팅 보호
            if (IsRecorded(dialogId)) return;      // 이미 interactions에 기록됨

            pendingDialogId = dialogId;
            newDialog = true;
            animator.SetBool("pray", false);
            animator.SetTrigger("talk");
        }
    }

    private bool IsRecorded(int dialogId)
    {
        return DataBase.Instance.interactions.Exists(x => x.id == dialogId);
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
        if (dialogId != 0)
        {
            yield return new WaitForSecondsRealtime(wait);
            DialogUI.Instance.DialogDataGenerete(dialogId, true, action);
            DialogUI.Instance.ShowDialog();
        }
        else
        {
            yield return new WaitForSecondsRealtime(wait);
            action?.Invoke();
        }
    }

    private void ShowTransmissionMenu()
    {
        canvas.interactable = true;
        menuBox.SetActive(true);
        transmissionButton.Select();
    }

    public void OnTransmissionButtonClicked()
    {
        canvas.interactable = false;
        menuBox.SetActive(false);
        MapUI.Instance.ShowChapelSelectionMode();
        if (interactionManager != null)
        {
            interactionManager.triggercollider.enabled = true;
        }
    }

    public void OnTalkButtonClicked()
    {
        canvas.interactable = false;
        menuBox.SetActive(false);
        StartCoroutine(WaitForDialog(1f, talkDialogId, ShowTransmissionMenu));
    }

    public void OnLeaveButtonClicked()
    {
        canvas.interactable = false;
        menuBox.SetActive(false);
        StartCoroutine(WaitForDialog(1f, byeDialogId, LeaveToGame));
    }

    private void LeaveToGame()
    {
        EvaluateFirstTimeDialog();
        DataBase.Instance.PauseGame(false);
        InputManager.Instance.SwitchActionMap("Player");

        if (interactionManager != null)
        {
            interactionManager.triggercollider.enabled = true;
        }
    }
}
