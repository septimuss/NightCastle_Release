using UnityEngine;

public class SaberFire : StateMachineBehaviour
{
    [SerializeField] private bool firewave;
    [SerializeField] private bool firebomb;
    [SerializeField] private float readyTime;
    [SerializeField] private float delayTime;
    [SerializeField] private string fxName;
    [Header("FireBomb Settings")]
    [SerializeField] private string projectileName;
    private BehaviourEnemyEntry entry;
    private float timer;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        timer = readyTime;
        if (fxName != "")
        {
            entry.enemyController.effect.PlayFX(fxName, animator.transform.parent, attach: false);
        }
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {

        if (timer <= 0)
        {
            if (firebomb)
            {
                entry.enemyController.enemyCombat.SinglePositionAttack(0, projectileName, 0, animator.transform.parent.position);
            }
            if (firewave)
            {
                entry.enemyController.enemyCombat.RangeAttack(0, 0, 1, 6f, 0f);
                entry.enemyController.enemyCombat.RangeAttack(0, 0, -1, 6f, 0f);
            }
            timer = delayTime;
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
