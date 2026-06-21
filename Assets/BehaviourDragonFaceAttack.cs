using UnityEngine;

public class BehaviourDragonFaceAttack : StateMachineBehaviour
{
    [Header("level1")]
    [SerializeField] public float cooltime1;
    [SerializeField] public float speed1;
    [Header("level2")]
    [SerializeField] public float cooltime2;
    [SerializeField] public float speed2;
    [Header("level3")]
    [SerializeField] public float cooltime3;
    [SerializeField] public float speed3;
    [Header("level4")]
    [SerializeField] public float cooltime4;
    [SerializeField] public float speed4;

    private float cooltime;
    private float timer;
    private float delay;
    private float dir;
    private string projectileName;
    private Transform fireNode;
    private EnemyCombat enemyCombat;
    private StatsManager stats;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyCombat == null)
        {
            enemyCombat = animator.GetComponent<EnemyCombat>();
        }
        if (stats == null)
        {
            stats = animator.GetComponentInParent<StatsManager>();
        }
        dir = stats.transform.localScale.x;
        switch (stats.currentLevel)
        {
            case 1:
                cooltime = cooltime1;
                break;
            case 2:
                cooltime = cooltime2;
                break;
            case 3:
                cooltime = cooltime3;
                break;
            case 4:
                cooltime = cooltime4;
                break;
            default:
                cooltime = cooltime4;
                break;
        }
        projectileName = enemyCombat.projectiles[0].prefab.name;
        fireNode = enemyCombat.projectiles[0].muzzle[0];
        timer = cooltime;
        delay = 0.5f;
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (delay <= 0)
        {
            enemyCombat.SinglePositionAttack(0, projectileName, dir, fireNode.position);
            delay = 5000f;
        }
        else
        {
            delay -= Time.deltaTime;
        }
        if(timer <= 0)
        {
            animator.SetTrigger("idle");
            timer = 5000f;
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
