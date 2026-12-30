using UnityEngine;

public class BehaviourDragonFaceAttack : StateMachineBehaviour
{
    [Header("level1")]
    [SerializeField] public float cooltime1;
    [SerializeField] public float speed1;
    [Header("level2")]
    [SerializeField] public float cooltime2;
    [SerializeField] public float speed2;
    [Header("level3")]
    [SerializeField] public float cooltime3;
    [SerializeField] public float speed3;
    [Header("level4")]
    [SerializeField] public float cooltime4;
    [SerializeField] public float speed4;

    private float cooltime;
    private float timer;
    private float delay;
    private float dir;
    private string projectileName;
    private Transform fireNode;
    private EnemyCombat enemyCombat;
    private StatsManager stats;

    // The pool key and the Area attack classification stay the same for every tier.
    private static readonly int[] BreathStates =
    {
        Animator.StringToHash("Base Layer.DF_Frost"),
        Animator.StringToHash("Base Layer.DF_Ember"),
        Animator.StringToHash("Base Layer.DF_Venom"),
        Animator.StringToHash("Base Layer.DF_Tempest")
    };

    private int breathState;
    private System.Action<ProjectileController> playBreath;

    private void PlayBreath(ProjectileController shot)
    {
        if (!shot || !shot.TryGetComponent(out Animator target) || !target.runtimeAnimatorController)
            return;

        // Always restart this instance, even when the same tier borrows it twice.
        // A different projectile with its own controller keeps its default motion.
        if (!target.isInitialized)
            target.Rebind();
        if (!target.HasState(0, breathState))
            return;

        // GetGo enables the renderer before this animator samples the new clip.
        if (target.TryGetComponent(out SpriteRenderer view))
            view.sprite = null;
        target.Play(breathState, 0, 0f);
    }

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyCombat == null)
        {
            enemyCombat = animator.GetComponent<EnemyCombat>();
        }
        if (stats == null)
        {
            stats = animator.GetComponentInParent<StatsManager>();
        }
        // Wave mode can use a sprite whose tier differs from the numeric stat level.
        // The last three slots in the original prefab all refer to Sprite_c.
        var owner = animator.GetComponentInParent<EnemyController>();
        int slot = owner != null && owner.sprites != null
            ? System.Array.IndexOf(owner.sprites, animator.gameObject)
            : -1;
        if (slot < 0)
            slot = stats.currentLevel - 1;
        breathState = BreathStates[Mathf.Clamp(slot, 0, BreathStates.Length - 1)];
        playBreath ??= PlayBreath;

        dir = stats.transform.localScale.x;
        switch (stats.currentLevel)
        {
            case 1:
                cooltime = cooltime1;
                break;
            case 2:
                cooltime = cooltime2;
                break;
            case 3:
                cooltime = cooltime3;
                break;
            case 4:
                cooltime = cooltime4;
                break;
            default:
                cooltime = cooltime4;
                break;
        }
        projectileName = enemyCombat.projectiles[0].prefab.name;
        fireNode = enemyCombat.projectiles[0].muzzle[0];
        timer = cooltime;
        delay = 0.5f;
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (delay <= 0)
        {
            enemyCombat.SinglePositionAttack(0, projectileName, dir, fireNode.position, null, null, playBreath);
            delay = 5000f;
        }
        else
        {
            delay -= Time.deltaTime;
        }
        if(timer <= 0)
        {
            animator.SetTrigger("idle");
            timer = 5000f;
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
}
