using System.Xml.Linq;
using UnityEngine;

public class LilithThunder : StateMachineBehaviour
{

    [SerializeField] private float delayTime;
    [SerializeField] private float coolTime;
    [SerializeField] string fxName;
    private float timer;
    private EnemyCombat enemyCombat;
    private Transform fireNode;
    private int count;
    private int randomSave;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyCombat == null)
        {
            enemyCombat = animator.GetComponent<EnemyCombat>();
        }
        count = 0;
        randomSave = 0;
        timer = delayTime;
        fireNode = enemyCombat.projectiles[0].muzzle[0];
        ObjectPoolManager.instance.GetGo(fxName, fireNode.position);
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer < 0)
        {
            if (count == 0)
            {
                randomSave = Random.Range(0, 3); // 0~2 중 하나
            }
            else
            {
                int result = Random.Range(0, 2);  // 0~1 중 하나
                if (result >= randomSave)
                {
                    result++; // 제외된 값 이상부터는 한 칸 밀어준다
                    randomSave = result;
                }
                else
                {
                    randomSave = result;
                }
            }
            enemyCombat.SinglePositionAttack(0, enemyCombat.projectiles[randomSave].prefab.name, -1f, fireNode.position);
            count++;
            if (count == 3)
            {
                timer = 999f;
            }
            else
            {
                timer = coolTime;
            }
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    //override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

    // OnStateMove is called right after Animator.OnAnimatorMove()
    //override public void OnStateMove(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that processes and affects root motion
    //}

    // OnStateIK is called right after Animator.OnAnimatorIK()
    //override public void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that sets up animation IK (inverse kinematics)
    //}
}
