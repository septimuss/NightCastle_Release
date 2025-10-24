using UnityEngine;
using static UnityEngine.RuleTile.TilingRuleOutput;

public class NpcIdle : StateMachineBehaviour
{
    [SerializeField] private float idleTime;
    private NpcController controller;
    private float timer = 0f;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (controller == null)
        {
            animator.transform.parent.TryGetComponent(out controller);
        }
        timer = idleTime;
    }


    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (controller.startBattle)
        {
            if (timer <= 0)
            {
                timer = idleTime;
                if (controller.target != null)
                {
                    animator.SetTrigger("attack");
                }
                else
                {
                    controller.NPCMoveToPosition(DataBase.Instance.playerController.transform);
                }
            }
            else
            {
                controller.SightCheck();
                timer -= Time.deltaTime;
            }
        }
    }


    //override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

}
