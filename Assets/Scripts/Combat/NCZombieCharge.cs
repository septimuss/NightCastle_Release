using UnityEngine;

// A pooled animator can be disabled without OnStateExit.
public sealed class NCZombieCharge : MonoBehaviour
{
    private void OnDisable()
    {
        if (TryGetComponent(out SpriteRenderer r)) r.sprite = null;
    }
}
