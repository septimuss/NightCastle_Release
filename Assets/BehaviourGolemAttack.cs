using UnityEngine;

public class BehaviourGolemAttack : StateMachineBehaviour
{
    [SerializeField] private int firstId;
    [SerializeField] private int secondId;
    [SerializeField] private float firstAttackDelay;
    [SerializeField] private float secondAttackDelay;

    private float firstTimer;
    private float secondTimer;
    private EnemyController controler;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(controler == null)
        {
            animator.transform.parent.TryGetComponent(out controler);
        }
        firstTimer = firstAttackDelay;
        secondTimer = secondAttackDelay;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(firstTimer <= 0)
        {
            for (int i = 0; i < controler.enemyCombat.projectiles[firstId].muzzle.Length; i++)
            {
                Transform muzzle = controler.enemyCombat.projectiles[firstId].muzzle[i];
                controler.enemyCombat.SinglePositionAttack(0, controler.enemyCombat.projectiles[firstId].prefab.name, 0, muzzle.position);
                controler.ShakeCamera();
            }
            firstTimer = 100f;
        }
        else
        {
            firstTimer -= Time.deltaTime;
        }
        if(secondTimer <= 0 && controler.enemyCombat.projectiles.Length > 1)
        {
            for (int i = 0; i < controler.enemyCombat.projectiles[secondId].muzzle.Length; i++)
            {
                Transform muzzle = controler.enemyCombat.projectiles[secondId].muzzle[i];
                controler.enemyCombat.SinglePositionAttack(0, controler.enemyCombat.projectiles[secondId].prefab.name, 0, muzzle.position);
            }
            secondTimer = 100f;
        }
        else
        {
            secondTimer -= Time.deltaTime;
        }
    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    //override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}
}
