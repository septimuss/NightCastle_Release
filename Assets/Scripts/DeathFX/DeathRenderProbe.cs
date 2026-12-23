using UnityEngine;

public sealed class DeathRenderProbe : MonoBehaviour
{
    public DeathEffectController owner;
    void OnWillRenderObject() => owner.MarkRendered();
}
