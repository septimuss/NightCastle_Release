using UnityEngine;

public class BehaviourEnochRun : StateMachineBehaviour
{
    private BehaviourEnochEntry entry;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnochEntry>();
        }
        entry.controller.Rotation();
        entry.controller.jumpable = true;
        animator.SetBool("sitdown", false);
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry.controller.inputmove == 0) return;

        entry.controller.Rotation();

        // 1) 플랫폼 속도 추출
        //    groundCheck에 platformRef(Provider>RB) 넣어둔 전제. 없으면 0 처리.
        float platVy = 0f;
        if (entry.groundCheck != null && entry.groundCheck.platformRef != null)
            platVy = entry.groundCheck.platformRef.GetVy();

        Vector2 platformVel = new Vector2(0f, platVy); // 수평 이동 플랫폼이면 Vx도 더해도 됨

        // 2) 내가 내는 '상대' 이동속도 계산
        Vector2 moveRel;
        if (entry.groundCheck.isSlope)
        {
            // 기존 경사 이동 공식을 그대로 사용 (접선 벡터 per * -1f)
            moveRel = entry.controller.inputmove * entry.controller.moveSpeed * entry.groundCheck.per * -1f;
        }
        else
        {
            // 평지: 상대 이동은 X축만, Y=0 (상대 기준)
            moveRel = new Vector2(entry.controller.inputmove * entry.controller.moveSpeed, 0f);
        }
        // 3) 최종 속도 합성
        Vector2 finalVel;

        if (entry.groundCheck.grounded)
        {
            // 지면 위: 플랫폼이 있으면 그 속도를 '베이스'로 사용
            // (정지 지면이면 platformVel=0 → 기존과 동일)
            finalVel = platformVel + moveRel;
        }
        else
        {
            // 공중: 절대 y를 덮지 말고 현 y를 보존(중력/점프 유지)
            finalVel = new Vector2(platformVel.x + moveRel.x, entry.body.linearVelocity.y);
        }

        entry.body.linearVelocity = finalVel;
    }
}
