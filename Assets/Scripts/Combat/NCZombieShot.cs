using System.Collections.Generic;
using UnityEngine;

// A lease on the stock acid or bomb. Animator still owns HBOn/HBOff and PlaySFX.
[DefaultExecutionOrder(10000)]
public sealed class NCZombieShot : MonoBehaviour
{
    private static Texture2D sheet;
    private static readonly Sprite[] frames = new Sprite[4 * 447];
    private static readonly string[] forms = { "Sprite", "Sprite_a", "Sprite_b", "Sprite_c" };
    private static readonly Vector2[,] centers = {
        { new(.8f,-.20f), new(.8f,-.30f), new(.9f,-.50f) },
        { new(.8f,-.27f), new(.8f,-.35f), new(.9f,-.50f) },
        { new(.75f,-.12f), new(.85f,-.21f), new(.9f,-.46f) },
        { new(.8f,-.15f), new(.8f,-.22f), new(.9f,-.43f) }
    };
    private readonly HashSet<StatsManager> hit = new();
    private readonly BoxCollider2D[] boxes = new BoxCollider2D[3];
    private readonly Vector2[] offsets = new Vector2[3], sizes = new Vector2[3];
    private ProjectileController projectile;
    private Animator clock;
    private SpriteRenderer display;
    private Sprite original;
    private EnemyController caster;
    private int generation, variant, pose;
    private bool bound;
    private float started;
    internal int Ticket { get; private set; }
    internal bool HasHit(StatsManager target) => hit.Contains(target);
    internal void Record(StatsManager target, int ticket)
    {
        if (bound && ticket == Ticket) hit.Add(target);
    }

    internal static int Variant(EnemyController owner)
    {
        if (!owner || !owner.activeSprite || owner.sprites == null) return -1;
        for (int i = 0; i < 4 && i < owner.sprites.Length; i++)
            if (owner.sprites[i] == owner.activeSprite && owner.activeSprite.name == forms[i]) return i;
        return -1;
    }

    internal static Sprite Frame(int slot, int px, int py)
    {
        if (!sheet)
        {
            var data = Resources.Load<TextAsset>("NCZombieComparison");
            if (!data) return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(texture, data.bytes, true) ||
                texture.width != 1600 || texture.height != 1620)
            {
                Destroy(texture);
                Debug.LogError("[Zombie] NCZombieComparison.bytes 크기 또는 형식 오류");
                return null;
            }
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = "NCZombieComparison";
            sheet = texture;
            System.Array.Clear(frames, 0, frames.Length);
        }
        if (!frames[slot])
        {
            var area = new Rect(slot % 40 * 40, 1620 - (1 + slot / 40) * 36, 40, 36);
            frames[slot] = Sprite.Create(sheet, area, new Vector2(px / 40f, py / 36f),
                16f, 0, SpriteMeshType.FullRect);
        }
        return frames[slot];
    }

    // SelfBomb already guarantees one request per enable. Do not replay despawns.
    internal static bool TryBurst(EnemyController owner, GameObject source, string key, Vector3 position)
    {
        if (key != "Projectile_Zombie_Bomb") return false;
        int form = Variant(owner);
        if (form < 0) return false;
        if (source != owner.activeSprite || !owner.NCZLethal) return true;
        try
        {
            var sprite = owner.NCZLastSprite;
            if (!sprite && source.TryGetComponent(out SpriteRenderer body)) sprite = body.sprite;
            string n = sprite ? sprite.name : "";
            int index = n.Length == 0 ? 0 : n[n.Length - 1] - '0';
            int captured = index >= 0 && index < 6 ? index : 0;
            owner.enemyCombat.SinglePositionAttack(0, key, owner.transform.localScale.x,
                position, null, null, p => Bind(p, owner, form, captured));
        }
        catch (System.Exception ex) { Debug.LogException(ex, owner); }
        return true;
    }

    internal static NCZombieShot Bind(ProjectileController p, EnemyController owner, int form, int captured)
    {
        if (!p || !p.isActiveAndEnabled) return null;
        NCZombieShot shot = null;
        try
        {
            if (!p.TryGetComponent(out shot)) shot = p.gameObject.AddComponent<NCZombieShot>();
            if (shot.bound) shot.ResetLease();
            shot.enabled = true;
            shot.Begin(p, owner, form, captured);
            return shot;
        }
        catch (System.Exception ex)
        {
            if (shot) shot.enabled = false;
            Debug.LogException(ex, p);
            return null;
        }
    }

    private void Begin(ProjectileController p, EnemyController owner, int form, int captured)
    {
        Ticket++;
        projectile = p;
        clock = p.GetComponent<Animator>();
        display = p.GetComponent<SpriteRenderer>();
        original = display.sprite;
        variant = form;
        pose = captured;
        started = Time.time;
        bound = true;
        p.NCZLease = this;
        if (pose < 0)
        {
            for (int i = 0; i < 3; i++)
            {
                var box = transform.Find("HitboxRoot/HB_" + (i + 1)).GetComponent<BoxCollider2D>();
                offsets[i] = box.offset;
                sizes[i] = box.size;
                boxes[i] = box;
                box.offset = centers[form, i] - (Vector2)box.transform.localPosition;
                if (form == 1 && i == 1) box.size = new Vector2(1.3f, .95f);
            }
            if (form == 3)
            {
                caster = owner;
                generation = owner.SpawnGeneration;
                caster.OnDeadEvent += StopFire;
            }
        }
        Paint(0);
    }

    private void Paint(int f)
    {
        int slot = variant * 447;
        if (pose < 0) slot += Mathf.Clamp(f, 0, 29);
        else slot += f < 62 ? 30 + pose * 62 + f : 402 + Mathf.Min(89, f) - 62;
        var sprite = pose < 0 ? Frame(slot, 8, 19) : Frame(slot, 20, 7);
        if (sprite) display.sprite = sprite;
    }

    private bool LostCaster => variant == 3 && pose < 0 &&
        (!caster || !caster.isActiveAndEnabled || caster.SpawnGeneration != generation ||
         Variant(caster) != 3 || !caster.activeSprite.activeInHierarchy);

    private void FixedUpdate() { if (bound && LostCaster) StopFire(); }

    private void LateUpdate()
    {
        if (!bound) return;
        if (LostCaster) { StopFire(); return; }
        float seconds = Time.time - started;
        if (clock && clock.isActiveAndEnabled && clock.isInitialized)
        {
            var state = clock.GetCurrentAnimatorStateInfo(0);
            if (state.length > 0f && !float.IsInfinity(state.length))
                seconds = state.normalizedTime * state.length;
        }
        Paint(Mathf.Max(0, Mathf.FloorToInt(seconds * 60f + .001f)));
    }

    internal void Cancel(int ticket) { if (Ticket == ticket) StopFire(); }
    private void StopFire()
    {
        if (bound && variant == 3 && pose < 0 && projectile) projectile.CleanUp();
    }

    private void OnDisable()
    {
        ResetLease();
        enabled = false;
    }

    private void ResetLease()
    {
        if (!bound) return;
        bound = false;
        if (caster) caster.OnDeadEvent -= StopFire;
        if (projectile && projectile.NCZLease == this) projectile.NCZLease = null;
        if (display) display.sprite = original;
        for (int i = 0; i < 3; i++)
        {
            if (!boxes[i]) continue;
            boxes[i].offset = offsets[i];
            boxes[i].size = sizes[i];
            boxes[i] = null;
        }
        hit.Clear();
        original = null;
        caster = null;
        projectile = null;
        display = null;
        clock = null;
    }
}
