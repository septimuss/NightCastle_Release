using UnityEngine;

public class RandomAnimation : StateMachineBehaviour
{
    [SerializeField] private float maxTime;
    [SerializeField] private float minTime;
    [SerializeField] private string trigger;

    private float timer;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        timer = Random.Range(minTime, maxTime);
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0)
        {
            timer = maxTime;
            animator.SetTrigger(trigger);
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
