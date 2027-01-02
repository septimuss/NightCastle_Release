using UnityEngine;

public class NpcRangeAttack : StateMachineBehaviour
{
    public int megidoR = 1;
    public int megidoL = 2;
    public float cooltime;
    public float velocityX;
    public float velocityY;

    private float timer;
    private int activeCastGeneration;
    private bool hasFired;
    private NpcController controller;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (controller == null && animator.transform.parent != null)
        {
            animator.transform.parent.TryGetComponent(out controller);
        }

        timer = cooltime;
        hasFired = false;

        if (controller == null || !controller.startBattle || controller.IsCastCancelled || controller.IsForcedMoving)
        {
            hasFired = true;
            controller?.HideCastVfx();
            return;
        }

        activeCastGeneration = controller.CastGeneration;
        controller.NotifyCastStateEntered();
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (hasFired || controller == null || !controller.CanFireCastProjectile(activeCastGeneration))
        {
            return;
        }

        if (timer <= 0f)
        {
            hasFired = true;
            if (controller.combat != null)
            {
                controller.combat.RangeAttack(megidoR, 0, controller.moveDir, velocityX, velocityY);
                controller.combat.RangeAttack(megidoL, 0, controller.moveDir * -1f, velocityX, velocityY * -1f);
            }
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (controller != null)
        {
            controller.NotifyCastStateExited(activeCastGeneration);
        }
    }
}
