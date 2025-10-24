using UnityEngine;

[DisallowMultipleComponent]
public class ObjectMoverTrigger : MonoBehaviour
{
    [Header("Target ObjectMovers")]
    [SerializeField] private ObjectMover[] movers;

    [Header("Trigger Behavior")]
    [Tooltip("On trigger enter, move targets to this state.")]
    [SerializeField] private bool moveToTargetOnEnter = true;

    [Tooltip("On trigger exit, revert to the opposite state.")]
    [SerializeField] private bool revertOnExit = true;

    [Header("Filter")]
    [SerializeField] private string playerTag = "PlayerBody";

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag)) return;
        Apply(moveToTargetOnEnter);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag)) return;
        if (revertOnExit) Apply(!moveToTargetOnEnter);
    }

    private void Apply(bool toTarget)
    {
        if (movers == null) return;
        foreach (var m in movers)
        {
            if (m == null) continue;
            if (toTarget) m.ForceMoveToTarget();
            else m.ForceMoveToOriginal();
        }
    }
}
