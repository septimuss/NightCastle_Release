using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NpcRangeAttack : StateMachineBehaviour
{
    public int megidoR = 1;
    public int megidoL = 2;
    public float cooltime;
    public float velocityX;
    public float velocityY;
    private float timer;
    private NpcController controller;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        timer = cooltime;
        if(controller == null)
        {
            animator.transform.parent.TryGetComponent(out controller);
        }
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0)
        {
            controller.combat.RangeAttack(megidoR, 0, controller.moveDir, velocityX, velocityY);
            controller.combat.RangeAttack(megidoL, 0, controller.moveDir * -1, velocityX, velocityY * -1);
            timer = cooltime * 10;
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
