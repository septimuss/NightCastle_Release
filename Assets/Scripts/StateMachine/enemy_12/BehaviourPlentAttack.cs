using UnityEngine;

public class BehaviourPlentAttack : StateMachineBehaviour
{
    [Header("level1")]
    [SerializeField] public float min1;
    [SerializeField] public float max1;
    [Header("level2")]
    [SerializeField] public float min2;
    [SerializeField] public float max2;
    [Header("level3")]
    [SerializeField] public float min3;
    [SerializeField] public float max3;
    [Header("level4")]
    [SerializeField] public float min4;
    [SerializeField] public float max4;

    [SerializeField] public string spinePrefabName;
    [SerializeField] public string fxPrefabName;

    private float timer;
    private BehaviourEnemyEntry entry;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        switch (entry.statsManager.currentLevel)
        {
            case 1:
                timer = Random.Range(min1, max1);
                break;
            case 2:
                timer = Random.Range(min2, max2);
                break;
            case 3:
                timer = Random.Range(min3, max3);
                break;
            case 4:
                timer = Random.Range(min4, max4);
                break;
        }

    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry.sightCheck.target != null)
        {
            Transform target = entry.sightCheck.target.transform;
            entry.enemyController.TrackingTarget(target);
            if (timer <= 0)
            {
                entry.enemyController.enemyCombat.SinglePositionAttack(0, spinePrefabName, 0, new Vector2(target.position.x, animator.transform.position.y), fxPrefabName);
                switch (entry.statsManager.currentLevel)
                {
                    case 1:
                        timer = Random.Range(min1, max1);
                        break;
                    case 2:
                        timer = Random.Range(min2, max2);
                        break;
                    case 3:
                        timer = Random.Range(min3, max3);
                        break;
                    case 4:
                        timer = Random.Range(min4, max4);
                        break;
                }
            }
            else
            {
                timer -= Time.deltaTime;
            }
        }
        else
        {
            animator.SetBool("wakeup", false);
            animator.SetBool("attack", false);
        }
    }
}
