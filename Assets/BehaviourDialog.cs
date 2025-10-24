using UnityEngine;

public class BehaviourDialog : StateMachineBehaviour
{
    [SerializeField] private int dialogid;
    [SerializeField] private int dialogid_immotal;
    [SerializeField] private bool entershow;
    [SerializeField] private bool exitshow;
    private float timer;
    private EnemyController enemyController;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyController == null)
        {
            animator.transform.parent.TryGetComponent(out enemyController);
        }
        if (enemyController.statsManager.charaterId == 301)
        {
            DialogUI.Instance.DialogDataGenerete(dialogid_immotal, false, DialogEnd);
        }
        else
        {
            DialogUI.Instance.DialogDataGenerete(dialogid, false, DialogEnd);
        }
        timer = 0.1f;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer <= 0)
        {
            timer = 9999f;
            if (entershow)
            {
                DialogStart();
            }
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (exitshow)
        {
            DialogStart();
        }
    }

    public void DialogStart()
    {
        InputManager.Instance.SwitchActionMap("UI");
        DataBase.Instance.PauseGame(true);
        DialogUI.Instance.ShowDialog();
    }
    
    public void DialogEnd()
    {
        InputManager.Instance.SwitchActionMap("Player");
        DataBase.Instance.PauseGame(false);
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
