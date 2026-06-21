using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class BehaviourDemonBardFly : StateMachineBehaviour
{
    [SerializeField] public float lifeTime;
    [Header("level1")]
    [SerializeField] public float accelerationTime;
    [SerializeField] public float maxSpeed;
    [Header("level2")]
    [SerializeField] public float waveHeight;
    [SerializeField] public float waveSpeed;
    [Header("level3")]
    [SerializeField] public float waveRandom;
    [Header("level4")]
    [SerializeField] public float waveSpeedRandom;

    private BehaviourEnemyEntry entry;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        timer = lifeTime;
        switch (entry.statsManager.currentLevel)
        {
            case 1:
                entry.enemyController.CoAccelerate(accelerationTime, maxSpeed);
                break;
            case 2:
                entry.enemyController.FlyZigzag(entry.enemyController.moveSpeed, waveHeight, waveSpeed);
                break;
            case 3:
                float randomWaveHeight = Random.Range(waveHeight / waveRandom, waveHeight * waveRandom);
                entry.enemyController.FlyZigzag(entry.enemyController.moveSpeed, randomWaveHeight, waveSpeed);
                break;
            case 4:
                FlyRandomZigzag();
                break;
            default:
                FlyRandomZigzag();
                break;
        }
    }

    private void FlyRandomZigzag()
    {
        float randomWaveHeight = Random.Range(waveHeight / waveRandom, waveHeight * waveRandom);
        float randomWaveSpeed = Random.Range(waveSpeed / waveRandom, waveSpeed * waveRandom);
        float randomSpeed = Random.Range(entry.enemyController.moveSpeed / waveRandom, entry.enemyController.moveSpeed * waveRandom);
        entry.enemyController.FlyZigzag(randomSpeed, randomWaveHeight, randomWaveSpeed);
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(timer <= 0)
        {
            entry.enemyController.CleanUp();
        }
        else
        {
            timer -= Time.deltaTime;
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