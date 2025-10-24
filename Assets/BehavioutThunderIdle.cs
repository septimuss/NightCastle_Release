using UnityEngine;

public class BehavioutThunderIdle : StateMachineBehaviour
{
    [SerializeField] private float max;
    [SerializeField] private float min;
    private EnemySightCheck sight;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (sight == null)
        {
            sight = animator.GetComponentInChildren<EnemySightCheck>();
        }
        timer = Random.Range(min, max);
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0 && sight.target != null)
        {
            animator.SetTrigger("warning");
            timer = max;
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
