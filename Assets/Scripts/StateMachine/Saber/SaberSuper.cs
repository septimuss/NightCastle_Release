
using UnityEngine;

public class SaberSuper : StateMachineBehaviour
{
    [SerializeField] private float trackingTime;
    private BehaviourEnemyEntry entry;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        entry.enemyController.TrackingTarget(DataBase.Instance.playerController.transform);
    }
}
