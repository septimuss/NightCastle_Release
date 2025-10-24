using System.Threading;
using UnityEngine;

public class AngelLaser : StateMachineBehaviour
{
    [SerializeField] private float rotationSpeed;
    [SerializeField] private string projectileName;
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
        fired = false;
        timer = 2f;

        enemyController.effect.PlayFX("Fx_Angel_charge", enemyController.enemyCombat.projectiles[0].muzzle[0]);
        //enemyController.effect.PlayFX("Fx_Line", enemyController.enemyCombat.projectiles[0].muzzle[0], attach: true, inheritFacingX: false);
        enemyController.TrackingTarget(playerPos);

        // range랑 로테이션 설정이 다르기 때문
        enemyController.rotationSpeed = rotationSpeed;
        enemyController.clampRotation = true;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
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
            //enemyController.clampRotation = true;
            enemyController.instantRotation = true;
            Quaternion rot = animator.transform.parent.rotation;
            enemyController.enemyCombat.SinglePositionAttack(0, projectileName, animator.transform.parent.localScale.x, enemyController.enemyCombat.projectiles[0].muzzle[0].position, null, rot);
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        enemyController.ResetRotation();
        enemyController.instantRotation = false;
    }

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
