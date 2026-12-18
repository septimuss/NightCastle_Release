using UnityEngine;

/// <summary>
/// Chapel 씬에 배치된 레베카 스프라이트의 대기 애니메이션(기도/신규 대사 호출)을 유지하는 경량 컴포넌트.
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

    private Animator animator;

    private void Awake()
    {
        TryGetComponent(out animator);
    }

    private void OnEnable()
    {
        UpdateIdleAnimation();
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

        int pendingId = TransmissionManager.EvaluatePendingFirstTimeDialogId(
            nightBossMeetDialogId,
            innOpendDialogId,
            smithOpendDialogId,
            labOpendDialogId,
            saberOpendDialogId,
            assassinOpendDialogId,
            angelOpendDialogId,
            eligosOpendDialogId,
            nightbossOpendDialogId);

        if (pendingId != 0)
        {
            animator.SetBool("pray", false);
            animator.SetTrigger("talk");
        }
        else
        {
            animator.SetBool("pray", true);
        }
    }
}
