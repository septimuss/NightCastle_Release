using UnityEngine;

public class BehaviourWizardAttack : StateMachineBehaviour
{
    [SerializeField] public string spinePrefabName;
    [SerializeField] public string fxPrefabName;
    private BehaviourEnemyEntry entry;
    private EnemyCombat enemyCombat;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyCombat == null)
        {
            enemyCombat = animator.GetComponent<EnemyCombat>();
        }
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (entry.sightCheck.target != null)
        {
            Transform target = entry.sightCheck.target.transform;
            enemyCombat.SinglePositionAttack(0, spinePrefabName, 0, new Vector2(target.position.x, target.position.y + 0.5f), fxPrefabName);
        }
    }
}
