using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class BehaviourSwordbatReturn : StateMachineBehaviour
{
    [SerializeField] float returnSpeed;
    private BehaviourEnemyEntry entry;
    private Vector2 toPos;
    private Vector2 oldPos;
    private float count;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        oldPos = entry.enemyController.transform.position;
        toPos = new Vector2(oldPos.x, entry.enemyController.originTransform.position.y);
        count = 0f;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        Vector2 targetPos;
        //(Mathf.Round(entry.enemyController.transform.position.y) >= Mathf.Round(toPos.y))
        if (Mathf.Approximately(entry.enemyController.transform.position.y, toPos.y))
        {
            entry.rigidbody.MovePosition(toPos);
            animator.SetBool("return", false);
        }
        else
        {
            count += Time.deltaTime * returnSpeed;
            targetPos = Vector2.MoveTowards(new Vector2(oldPos.x, oldPos.y + 0.1f), new Vector2(oldPos.x, toPos.y), count); // Y축만 이동
            entry.rigidbody.MovePosition(targetPos);
        }

    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.rigidbody.constraints = RigidbodyConstraints2D.FreezeRotation;
    }
}
