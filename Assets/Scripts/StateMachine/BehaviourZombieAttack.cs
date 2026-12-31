using UnityEngine;

public class BehaviourZombieAttack : StateMachineBehaviour
{
    [SerializeField] private float delayTime;
    private EnemyCombat combat;
    private EnemyController owner;
    private NCZombieShot breath;
    private SpriteRenderer charge;
    private int form, generation, ticket;
    private float direction;
    private bool fired;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo state, int layer)
    {
        HideCharge();
        owner = animator.GetComponentInParent<EnemyController>();
        combat = animator.GetComponent<EnemyCombat>();
        generation = owner ? owner.SpawnGeneration : -1;
        direction = owner ? owner.transform.localScale.x : 1f;
        form = NCZombieShot.Variant(owner);
        fired = false;
        breath = null;
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo state, int layer)
    {
        if (fired || !combat || !owner || owner.SpawnGeneration != generation ||
            owner.activeSprite != animator.gameObject) return;
        float frame = state.normalizedTime * (form == 3 ? 78f : form == 2 ? 81f : 91f);
        float onset = form == 3 ? 54f : Mathf.Round(delayTime * 60f);
        if (frame + .001f < onset)
        {
            int k = Mathf.FloorToInt(frame - onset + 17.001f);
            if (form >= 0 && k >= 0) ShowCharge(animator, Mathf.Min(16, k));
            return;
        }
        fired = true;
        HideCharge();
        if (form < 0) combat.RangeAttack(0, 0, direction, 0f, 0f);
        else combat.RangeAttack(0, 0, direction, 0f, 0f, OnShot);
    }

    private void OnShot(ProjectileController projectile)
    {
        var shot = NCZombieShot.Bind(projectile, owner, form, -1);
        if (form == 3 && shot)
        {
            breath = shot;
            ticket = shot.Ticket;
        }
    }

    private void ShowCharge(Animator animator, int k)
    {
        if (!charge)
        {
            var body = animator.GetComponent<SpriteRenderer>();
            if (!body) return;
            var child = new GameObject("NCZombieCharge");
            child.layer = animator.gameObject.layer;
            child.transform.SetParent(animator.transform, false);
            child.transform.localPosition = new Vector3(.5f, .75f, 0f);
            charge = child.AddComponent<SpriteRenderer>();
            charge.sharedMaterial = body.sharedMaterial;
            charge.sortingLayerID = body.sortingLayerID;
            charge.sortingOrder = body.sortingOrder + 1;
            child.AddComponent<NCZombieCharge>();
        }
        charge.sprite = NCZombieShot.Frame(form * 447 + 430 + k, 20, 19);
    }

    private void HideCharge() { if (charge) charge.sprite = null; }

    public override void OnStateExit(Animator animator, AnimatorStateInfo state, int layer)
    {
        HideCharge();
        if (breath && state.normalizedTime < .999f) breath.Cancel(ticket);
        breath = null;
    }
}
