using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AssassinDisappear : StateMachineBehaviour
{
    public float timer;
    public float minTimer;
    public float maxTimer;
    public int rand;
    public float ambushHeight;
    private Transform playerPos;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        timer = Random.Range(minTimer, maxTimer);
        rand = Random.Range(0, 2);
        playerPos = GameObject.FindWithTag("PlayerBody").GetComponent<Transform>();
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0)
        {
            if (rand == 0)
            {
                animator.transform.parent.position = new Vector2(playerPos.position.x, playerPos.position.y + ambushHeight);
                animator.SetTrigger("ambush");
            }
            else
            {
                animator.transform.parent.position = new Vector2(playerPos.position.x, animator.transform.parent.position.y);
                animator.SetTrigger("appear");
            }
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }

    //override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //}

    // OnStateIK is called right after Animator.OnAnimatorIK()
    //override public void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that sets up animation IK (inverse kinematics)
    //}
}
