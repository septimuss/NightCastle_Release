using UnityEngine;

public class LilithRage : StateMachineBehaviour
{
    [SerializeField] private float maxTime;
    [SerializeField] private float minTime;
    [SerializeField] private float attackRange;
    [SerializeField] private Vector2 left;
    [SerializeField] private Vector2 right;
    [SerializeField] private Vector2 center;
    private float timer;
    private Transform playerPos;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        timer = Random.Range(minTime, maxTime);
        playerPos = DataBase.Instance.playerController.transform;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer < 0)
        {
            timer = maxTime;
            Vector3 attackRangeCheck = playerPos.position - animator.transform.parent.position;
            float sqrLen = attackRangeCheck.sqrMagnitude;
            if (sqrLen < attackRange * attackRange)
            {
                animator.SetTrigger("charge");
            }
            else
            {
                Vector2 result = VectorUtils.GetClosest(playerPos.position, left, right, center);
                if (result.normalized == left.normalized)
                {
                    animator.SetTrigger("leftbeam");
                }
                else if (result.normalized == right.normalized)
                {
                    animator.SetTrigger("rightbeam");
                }
                else
                {
                    animator.SetTrigger("centerbeam");
                }
            }
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
