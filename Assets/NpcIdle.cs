using UnityEngine;

public class NpcIdle : StateMachineBehaviour
{
    [SerializeField] private float idleTime;
    private NpcController controller;
    private float timer = 0f;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (controller == null && animator.transform.parent != null)
        {
            animator.transform.parent.TryGetComponent(out controller);
        }
        timer = idleTime;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (controller == null || !controller.startBattle)
        {
            return;
        }

        if (controller.CombatState == NpcCombatState.ForcedMove
            || controller.CombatState == NpcCombatState.Casting
            || controller.CombatState == NpcCombatState.FollowEnoch)
        {
            return;
        }

        Transform enoch = controller.GetValidFollowTarget();

        // 에녹과 최대 이탈 거리(Leash) 이상 멀어졌으면 최우선으로 에녹 주변 복귀
        if (enoch != null && controller.IsBeyondLeashRange(enoch))
        {
            timer = idleTime;
            controller.StartFollowEnoch();
            return;
        }

        Collider2D enemy = controller.GetValidCombatTarget();
        if (enemy != null)
        {
            controller.UpdateCombatFacing();
            if (timer <= 0f)
            {
                timer = idleTime;
                controller.TryStartCasting();
            }
            else
            {
                timer -= Time.deltaTime;
            }
            return;
        }

        // 시야 내 유효한 적이 없을 때는 에녹 주변 추적/대기만 수행
        if (enoch != null && controller.ShouldFollowEnoch(enoch))
        {
            timer = idleTime;
            controller.StartFollowEnoch();
            return;
        }

        controller.UpdateCombatFacing();
        if (timer > 0f)
        {
            timer -= Time.deltaTime;
        }
    }
}
