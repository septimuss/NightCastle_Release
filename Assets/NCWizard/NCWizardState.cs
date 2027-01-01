using UnityEngine;

// Three instances on the dedicated Wizard controller. The original cast and entry stay intact.
public sealed class NCWizardState : StateMachineBehaviour
{
    public enum Action { Idle, Warp, Attack }
    [SerializeField] Action action;
    [SerializeField, Min(0f), Tooltip("공격 모션 종료 후 다음 시전 또는 순간이동을 결정하기까지의 대기 시간(초). 0이면 즉시 판정합니다.")]
    float postAttackDelay = 0.5f;
    NCWizard wizard;
    bool attackStarted;
    bool requested;
    public override void OnStateEnter(Animator animator, AnimatorStateInfo info, int layer)
    {
        wizard = animator.GetComponent<NCWizard>();
        requested = attackStarted = false;
        if (!wizard) return;
        if (action == Action.Warp) wizard.StartWarp();
        attackStarted = action == Action.Attack && wizard.Attack();
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo info, int layer)
    {
        if (requested || !wizard || !wizard.isActiveAndEnabled || Time.deltaTime <= 0) return;
        string trigger = null;
        if (action == Action.Idle) trigger = wizard.Decide();
        if (action == Action.Warp) trigger = wizard.Tick();
        if (trigger == null) return;
        requested = true;
        animator.SetTrigger(trigger);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo info, int layer)
    {
        if (action == Action.Warp && wizard) wizard.EndWarp();
        // The controller exits Attack at normalized time 1. Damage may cut it short.
        if (attackStarted && info.normalizedTime >= 1f && wizard && wizard.isActiveAndEnabled)
            wizard.BeginRecovery(postAttackDelay);
        attackStarted = false;
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(NCWizardState))]
internal sealed class NCWizardStateEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var action = serializedObject.FindProperty("action");
        UnityEditor.EditorGUILayout.PropertyField(action);
        if (action.enumValueIndex == (int)NCWizardState.Action.Attack)
            UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("postAttackDelay"));
        serializedObject.ApplyModifiedProperties();
    }
}
#endif
