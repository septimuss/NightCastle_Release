using UnityEngine;

public class BehaviourDevilFaceAttack : StateMachineBehaviour
{
    // Keep the original serialized controller fields, including the legacy wind-up FX.
    [Header("level1")]
    [SerializeField] public float cooltime1;
    [SerializeField] public string preFxName1;
    [Header("level2")]
    [SerializeField] public float cooltime2;
    [SerializeField] public string preFxName2;
    [Header("level3")]
    [SerializeField] public float cooltime3;
    [SerializeField] public string preFxName3;
    [Header("level4")]
    [SerializeField] public float cooltime4;
    [SerializeField] public string preFxName4;

    private EnemyController owner;
    private EnemyCombat combat;
    private DevilFaceAttackView view;
    private Transform muzzle;
    private System.Action<ProjectileController> onShot;
    private float delay, timer, direction;
    private bool fired, custom, legacyFX;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        owner = animator.GetComponentInParent<EnemyController>();
        combat = animator.GetComponent<EnemyCombat>();
        view = animator.GetComponent<DevilFaceAttackView>();
        fired = custom = legacyFX = false;
        muzzle = null;
        if (!owner || !owner.statsManager || !combat)
            return;

        // Cooldown follows the stats. Art follows the active Sprite object, even in waves.
        direction = owner.transform.localScale.x;
        string before;
        switch (owner.statsManager.currentLevel)
        {
            case 1: delay = cooltime1; before = preFxName1; break;
            case 2: delay = cooltime2; before = preFxName2; break;
            case 3: delay = cooltime3; before = preFxName3; break;
            default: delay = cooltime4; before = preFxName4; break;
        }
        timer = delay;
        var slots = combat.projectiles;
        if (slots == null || slots.Length == 0 || slots[0].muzzle == null ||
            slots[0].muzzle.Length == 0 || !slots[0].muzzle[0] || !slots[0].prefab)
            return;
        muzzle = slots[0].muzzle[0];

        custom = slots.Length == 1 && slots[0].id == 0 && slots[0].muzzle.Length == 1 &&
                 slots[0].prefab.name == "Projectile_Boomerang" && view && view.isActiveAndEnabled &&
                 view.BeginCharge();
        if (custom)
            onShot ??= Launch;
        else if (owner.effect && !string.IsNullOrEmpty(before))
        {
            owner.effect.PlayFX(before, muzzle);
            legacyFX = true;
        }
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (fired || !muzzle || !combat || !owner || !owner.statsManager)
            return;
        // Retain the old check-before-subtraction and the exact level delay.
        if (timer > 0f)
        {
            timer -= Time.deltaTime;
            if (custom && view)
                view.SetCharge(1f - Mathf.Clamp01(timer / delay));
            return;
        }

        fired = true;
        if (!custom || !view)
        {
            ClearLegacy();
            combat.BoomerangAttack(0, 0, direction);
            return;
        }

        // Null pre-FX invokes the callback synchronously. Zero direction preserves
        // the pooled transform, as in Combat.BoomerangAttack.
        combat.SinglePositionAttack(owner.statsManager.stats.atk, combat.projectiles[0].prefab.name,
                                    0f, muzzle.position, null, null, onShot);
        // No shot was borrowed if the pool failed. Do not leave the charge visible.
        view.CancelCharge();
    }

    private void Launch(ProjectileController shot)
    {
        shot.BoomerangProjectile(shot.power, direction);
        view.Release(shot, direction);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (custom && view) view.CancelCharge();
        ClearLegacy();
        muzzle = null;
    }

    private void ClearLegacy()
    {
        if (legacyFX && owner && owner.effect) owner.effect.Clear();
        legacyFX = false;
    }
}
