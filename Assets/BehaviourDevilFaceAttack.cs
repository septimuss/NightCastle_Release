using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class BehaviourDevilFaceAttack : StateMachineBehaviour
{
    [Header("level1")]
    [SerializeField] public float cooltime1;
    [SerializeField] public string preFxName1;
    [Header("level2")]
    [SerializeField] public float cooltime2;
    [SerializeField] public string preFxName2;
    [Header("level3")]
    [SerializeField] public float cooltime3;
    [SerializeField] public string preFxName3;
    [Header("level4")]
    [SerializeField] public float cooltime4;
    [SerializeField] public string preFxName4;

    private float cooltime;
    private float timer;
    private float dir;
    private EnemyController enemyController;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyController == null)
        {
            animator.transform.parent.TryGetComponent(out  enemyController);
        }
        dir = enemyController.transform.localScale.x;
        switch (enemyController.statsManager.currentLevel)
        {
            case 1:
                cooltime = cooltime1;
                enemyController.effect.PlayFX(preFxName1, enemyController.enemyCombat.projectiles[0].muzzle[0].transform);
                break;
            case 2:
                cooltime = cooltime2;
                enemyController.effect.PlayFX(preFxName2, enemyController.enemyCombat.projectiles[0].muzzle[0].transform);
                break;
            case 3:
                cooltime = cooltime3;
                enemyController.effect.PlayFX(preFxName3, enemyController.enemyCombat.projectiles[0].muzzle[0].transform);
                break;
            case 4:
                cooltime = cooltime4;
                enemyController.effect.PlayFX(preFxName4, enemyController.enemyCombat.projectiles[0].muzzle[0].transform);
                break;
            default:
                cooltime = cooltime4;
                enemyController.effect.PlayFX(preFxName4, enemyController.enemyCombat.projectiles[0].muzzle[0].transform);
                break;
        }
        timer = cooltime;
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0)
        {
            enemyController.effect.Clear();
            enemyController.enemyCombat.BoomerangAttack(0, 0, dir);
            timer = 5000f;
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        enemyController.effect.Clear();
    }
}
