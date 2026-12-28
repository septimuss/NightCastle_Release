using UnityEngine;

public class BehaviourRotateAttack : StateMachineBehaviour
{
    [SerializeField] private bool singlePosAttack;
    [SerializeField] private bool rangeAttack;
    [SerializeField] private float rotateTime;
    [SerializeField] private float rotationSpeed;
    [SerializeField] private float rangeSpeed;
    [SerializeField] private string projectileName;
    [SerializeField] private string preFxName;
    private EnemyController enemyController;
    private Transform playerPos;
    private float timer;
    private bool fired;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyController == null)
        {
            animator.transform.parent.TryGetComponent(out enemyController);
        }
        if (enemyController.sightCheck.target != null)
        {
            playerPos = enemyController.sightCheck.target.transform;
        }
        else
        {
            playerPos = GameObject.FindGameObjectWithTag("PlayerBody").GetComponent<Transform>();
        }

        if (preFxName != "")
        {
            enemyController.effect.PlayFX(preFxName, enemyController.enemyCombat.projectiles[0].muzzle[0], attach: true);
        }
        enemyController.TrackingTarget(playerPos);
        enemyController.rotationSpeed = rotationSpeed;
        enemyController.clampRotation = true;
        fired = false;
        timer = rotateTime;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (BibleRuntime.Lost(enemyController)) return;
        if (timer > 0f && !fired)
        {
            timer -= Time.deltaTime;
            enemyController.RotateToTarget();
        }
        else if (timer > 0f && fired)
        {

        }
        else
        {
            fired = true;
            timer = 999f;
            enemyController.effect.Clear();
            // OnStateExit에서 한번에 원래 각도로 리셋해야하기때문에 instantRotation을 켜준다
            enemyController.instantRotation = true;
            Quaternion rot = animator.transform.parent.rotation;
            if (singlePosAttack)
            {
                enemyController.enemyCombat.SinglePositionAttack(0, projectileName, animator.transform.parent.localScale.x, enemyController.enemyCombat.projectiles[0].muzzle[0].position, null, rot);
            }
            if (rangeAttack)
            {
                enemyController.enemyCombat.RangeAttackRotation(0, 0, animator.transform.parent.localScale.x, rangeSpeed, rot);
            }
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        enemyController.ResetRotation();
        enemyController.instantRotation = false;
    }
}
