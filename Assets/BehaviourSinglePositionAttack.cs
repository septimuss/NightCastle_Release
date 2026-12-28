using Unity.Mathematics;
using UnityEngine;

public class BehaviourSinglePositionAttack : StateMachineBehaviour
{
    [Header("Settings")]
    [SerializeField] private bool useTarget_fix; 
    [SerializeField] private bool useTarget; // 플레이어에게 발사되는 타입. x좌표만 플레이어 참조하고 y는 부모 참조
    [SerializeField] private bool useQuaternion; // 발사 시점의 부모 rotation을 발사체에 적용
    [SerializeField] private bool useMuzzle; // 사용 시 뮤즐 0번을 참조
    [SerializeField] private bool useTracking = false; // 발사 전에 플레이어 추적 (eligos 전용)
    [SerializeField] private int projectileIndex = 0;
    [SerializeField] private float readyTime;
    [SerializeField] private float delayTime;
    [SerializeField] private int damage = 0;
    [SerializeField] private string projectileName;
    [SerializeField] private string fxPrefabName;
    [SerializeField] private string nextAnimationTrigger;
    private EnemyController enemyController;
    private Transform player;
    private Vector2 targetPos;
    private float readyTimer;
    private float delayTimer;
    private bool delayStart;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyController == null)
        {
            animator.transform.parent.TryGetComponent(out enemyController);
        }
        if (enemyController.sightCheck.target != null)
        {
            player = enemyController.sightCheck.target.transform;
        }
        else
        {
            if (DataBase.Instance.playerController != null)
            player = DataBase.Instance.playerController.transform;
        }
        if (!player || !BibleRuntime.CanPerceive(enemyController,player)) { player = null; return; }
        if (useTarget)
        {
            targetPos = new Vector2(player.position.x, animator.transform.parent.position.y);
        }
        else if (useTarget_fix)
        {
            targetPos = player.position;
        }
        else
        {
            if (useMuzzle)
            {
                for (int i = 0; i < enemyController.enemyCombat.projectiles.Length; i++)
                {
                    if (enemyController.enemyCombat.projectiles[i].id == projectileIndex)
                    {
                        targetPos = enemyController.enemyCombat.projectiles[i].muzzle[0].position;
                        break;
                    }
                }
            }
            else
            {
                targetPos = animator.transform.parent.position;
            }
        }
        readyTimer = readyTime;
        delayTimer = delayTime;
        delayStart = false;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (!player) return;
        if (readyTimer <= 0f)
        {
            readyTimer = 999f;
            if (player != null)
            {
                if (useTracking)
                {
                    if (useMuzzle)
                    {
                        for (int i = 0; i < enemyController.enemyCombat.projectiles.Length; i++)
                        {
                            if (enemyController.enemyCombat.projectiles[i].id == projectileIndex)
                            {
                                targetPos = enemyController.enemyCombat.projectiles[i].muzzle[0].position;
                                break;
                            }
                        }
                    }
                }
                if (useQuaternion)
                {
                    Quaternion quaternion = animator.transform.parent.rotation;
                    enemyController.enemyCombat.SinglePositionAttack(damage, projectileName, animator.transform.parent.localScale.x, targetPos, fxPrefabName,quaternion);
                }
                else
                {
                    enemyController.enemyCombat.SinglePositionAttack(damage, projectileName, animator.transform.parent.localScale.x, targetPos, fxPrefabName);
                }
            }
            delayStart = true;
        }
        else
        {
            readyTimer -= Time.deltaTime;
            if (useTracking)
            {
                enemyController.TrackingTarget(player);
            }
        }
        if (delayStart)
        {
            if(delayTimer <= 0f)
            {
                delayTimer = 999f;
                if(nextAnimationTrigger != "")
                {
                    animator.SetTrigger(nextAnimationTrigger);
                }
            }
            else
            {
                delayTimer -= Time.deltaTime;
            }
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
