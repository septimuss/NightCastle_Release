using System.Collections;
using UnityEngine;

/// <summary>
/// Chapel 씬에 배치된 레베카 스프라이트의 대기 애니메이션(기도/신규 대사 호출)을 유지하고,
/// 조건 달성형 1회성 대사를 Rebecca 씬 이동 없이 인게임에서 재생하는 컴포넌트.
/// </summary>
public class RebeccaChapelVisual : MonoBehaviour
{
    [Header("First-Time Dialog IDs")]
    [SerializeField] private int nightBossMeetDialogId = 2100;
    [SerializeField] private int innOpendDialogId = 2200;
    [SerializeField] private int smithOpendDialogId = 2300;
    [SerializeField] private int labOpendDialogId = 2400;
    [SerializeField] private int saberOpendDialogId = 2500;
    [SerializeField] private int assassinOpendDialogId = 2600;
    [SerializeField] private int angelOpendDialogId = 2700;
    [SerializeField] private int eligosOpendDialogId = 2800;
    [SerializeField] private int nightbossOpendDialogId = 2900;

    [Header("In-Game Dialog")]
    [SerializeField] private string dialogContextKey = "Rebecca";
    [SerializeField] private float dialogDelay = 0f;
    [Tooltip("대사 종료 후 트리거 콜라이더를 다시 켜기까지의 대기 시간. InteractionManager 쿨다운(0.5초)보다 길어야 재인터렉션이 정상 동작한다.")]
    [SerializeField] private float colliderReenableDelay = 0.6f;

    private Animator animator;
    private InteractionManager interactionManager;
    private bool isPlayingDialog = false;
    private Coroutine reenableColliderRoutine;

    private void Awake()
    {
        TryGetComponent(out animator);
        TryGetComponent(out interactionManager);
    }

    private void OnEnable()
    {
        UpdateIdleAnimation();
    }

    private int GetPendingDialogId()
    {
        return TransmissionManager.EvaluatePendingFirstTimeDialogId(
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

    public void UpdateIdleAnimation()
    {
        if (animator == null)
        {
            TryGetComponent(out animator);
        }
        if (animator == null || DataBase.Instance == null)
        {
            return;
        }

        int pendingId = GetPendingDialogId();

        if (pendingId != 0)
        {
            animator.SetBool("pray", false);
            animator.SetTrigger("talk");
        }
        else
        {
            animator.ResetTrigger("talk");
            animator.SetBool("pray", true);
        }
    }

    /// <summary>
    /// 미출력 1회성 대사가 있으면 인게임에서 재생하고 true를 반환한다(씬 이동 차단).
    /// 없으면 false를 반환하여 호출자가 기존대로 Rebecca 씬으로 이동하도록 한다.
    /// </summary>
    public bool TryStartPendingDialog()
    {
        if (isPlayingDialog)
        {
            return true;
        }
        if (DataBase.Instance == null)
        {
            return false;
        }

        int pendingId = GetPendingDialogId();
        if (pendingId == 0)
        {
            return false;
        }

        isPlayingDialog = true;
        TransmissionManager.RecordInteractionOnce(pendingId);

        if (reenableColliderRoutine != null)
        {
            StopCoroutine(reenableColliderRoutine);
            reenableColliderRoutine = null;
        }
        if (interactionManager != null && interactionManager.triggercollider != null)
        {
            interactionManager.triggercollider.enabled = false;
        }

        DataBase.Instance.PauseGame(true);
        InputManager.Instance.SwitchActionMap("UI");
        StartCoroutine(PlayOneTimeDialogRoutine(pendingId));
        return true;
    }

    private IEnumerator PlayOneTimeDialogRoutine(int dialogId)
    {
        if (dialogDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(dialogDelay);
        }
        NPCDialogManager.ShowUIDialog(dialogId, true, OnOneTimeDialogFinished, dialogContextKey);
    }

    private void OnOneTimeDialogFinished()
    {
        isPlayingDialog = false;
        DataBase.Instance.PauseGame(false);
        InputManager.Instance.SwitchActionMap("Player");

        if (interactionManager != null && interactionManager.triggercollider != null)
        {
            // InteractionManager의 쿨다운(스케일 타임 기준)이 끝난 뒤 콜라이더를 켜야
            // OnTriggerEnter2D가 정상 처리되어 재인터렉션이 가능하다.
            reenableColliderRoutine = StartCoroutine(ReenableColliderRoutine());
        }

        // 남은 1회성 대사가 있으면 다시 말풍선 표시, 없으면 pray 상태로 복귀
        UpdateIdleAnimation();
    }

    private IEnumerator ReenableColliderRoutine()
    {
        if (colliderReenableDelay > 0f)
        {
            yield return new WaitForSeconds(colliderReenableDelay);
        }
        if (interactionManager != null && interactionManager.triggercollider != null)
        {
            interactionManager.triggercollider.enabled = true;
        }
        reenableColliderRoutine = null;
    }
}
