using UnityEngine;

[DisallowMultipleComponent, DefaultExecutionOrder(215)]
public sealed class NCVfxProjectile : MonoBehaviour
{
    private ProjectileController projectile;
    private SpriteRenderer main, accent, flare;
    private Renderer[] original;
    private bool[] originalOff;
    private Animator rayAnimator;
    private double born, stageAt;
    private int kind, grade, stage;
    private bool running, left;

    public static NCVfxProjectile Bind(ProjectileController owner, BibleCastContext cast)
    {
        if (!owner || !Application.isPlaying || cast == null ||
            (cast.MagicId != 25 && cast.MagicId != 27 && cast.MagicId != 28)) return null;
        NCVfxProjectile view = null;
        try
        {
            int id = cast.MagicId, rank = 0;
            if (id == 25)
            {
                cast.TryGetValue(BibleAbilityEffectKey.RayWidthScale, out float scale);
                rank = scale >= 1.5f ? 2 : scale >= 1.25f ? 1 : 0;
                if (!NCVfxArt.Rays[rank].Load()) return null;
            }
            if (id == 27)
            {
                cast.TryGetValue(BibleAbilityEffectKey.OrbStageCap, out float cap);
                rank = Mathf.Clamp(Mathf.RoundToInt(cap) - 1, 0, 2);
                for (int i = 0; i <= rank; ++i)
                    if (!NCVfxArt.Orbs[i].Load() || !NCVfxArt.Growth[i].Load()) return null;
            }
            if (id == 28)
            {
                rank = cast.HasEffect(BibleAbilityEffectKey.OrbitSpeedScale) ? 2 :
                    cast.HasEffect(BibleAbilityEffectKey.OrbitBlock) ? 1 : 0;
                if (!NCVfxArt.Shields[rank].Load() || !NCVfxArt.ShieldStart.Load() ||
                    !NCVfxArt.Block.Load() || !NCVfxArt.Expire.Load() ||
                    !(rank == 2 ? NCVfxArt.Trail1 : NCVfxArt.Trail0).Load()) return null;
            }
            if (!owner.TryGetComponent(out view)) view = owner.gameObject.AddComponent<NCVfxProjectile>();
            view.Begin(owner, id, rank);
            return view;
        }
        catch (System.Exception ex)
        {
            if (view) view.StopVisual();
            Debug.LogWarning("[Bible VFX 5] Keeping original projectile FX. " + ex.Message, owner);
            return null;
        }
    }

    private void Begin(ProjectileController owner, int id, int rank)
    {
        StopVisual();
        projectile = owner;
        kind = id;
        grade = rank;
        born = stageAt = Time.timeAsDouble;
        stage = 0;
        left = transform.localScale.x < 0f;
        if (original == null)
        {
            // Cache the original renderers before adding any visual children.
            // Keep every Animator alive for HBOn, HBOff and audio events.
            original = GetComponentsInChildren<Renderer>(true);
            originalOff = new bool[original.Length];
            rayAnimator = GetComponent<Animator>();
        }
        if (!main) main = NCVfxArt.Layer(transform, "Body", -10);
        if (kind == 28)
        {
            if (!accent) accent = NCVfxArt.Layer(transform, "Arc", -11);
            if (!flare) flare = NCVfxArt.Layer(transform, "Spark", -9);
        }
        for (int i = 0; i < original.Length; ++i)
        {
            if (!original[i]) continue;
            originalOff[i] = original[i].forceRenderingOff;
            original[i].forceRenderingOff = true;
        }
        running = true;
        enabled = true;
        Draw();
    }

    private void LateUpdate()
    {
        if (!running) return;
        if (!projectile || !projectile.BibleState.IsConfigured || projectile.BibleState.MagicId != kind)
        {
            StopVisual();
            return;
        }
        Draw();
    }

    private void Draw()
    {
        int index = NCVfxArt.Tick(born);
        NCVfxArt.Align(transform, main.transform);
        if (kind == 25)
        {
            double elapsed = Time.timeAsDouble - born;
            if (rayAnimator && rayAnimator.isActiveAndEnabled && rayAnimator.isInitialized &&
                rayAnimator.runtimeAnimatorController && rayAnimator.layerCount > 0)
            {
                AnimatorStateInfo state = rayAnimator.GetCurrentAnimatorStateInfo(0);
                if (state.length > .01f && state.normalizedTime >= 0)
                    elapsed = state.normalizedTime * state.length;
            }
            int f = Mathf.FloorToInt((float)elapsed * 60f + .001f);
            // The atlas was sampled at 20 fps, with special keys for HB events.
            index = f == 39 ? 12 : f == 54 ? 17 : f == 69 ? 22 : f == 110 ? 37 : f / 3;
            NCVfxArt.Show(main, NCVfxArt.Rays[grade].Once(index));
        }
        else if (kind == 27)
        {
            int next = Mathf.Clamp(projectile.BibleState.ActionCounter, 0, grade);
            if (next != stage) { stage = next; stageAt = Time.timeAsDouble; }
            int age = NCVfxArt.Tick(stageAt);
            var start = NCVfxArt.Growth[stage];
            Sprite frame = age < start.Count ? start.At(age) : NCVfxArt.Orbs[stage].Loop(age - start.Count);
            NCVfxArt.Show(main, frame, left);
        }
        else if (kind == 28)
        {
            NCVfxArt.Align(transform, accent.transform);
            NCVfxArt.Align(transform, flare.transform);
            float angle = Mathf.Repeat(transform.eulerAngles.z - 90f, 360f);
            int step = Mathf.RoundToInt(angle * (64f / 360f)) % 64;
            var arc = grade == 2 ? NCVfxArt.Trail1 : NCVfxArt.Trail0;
            NCVfxArt.Show(accent, arc.At(step));
            NCVfxArt.Show(main, NCVfxArt.Shields[grade].Loop(index));
            NCVfxArt.Show(flare, NCVfxArt.ShieldStart.Once(index));
        }
    }

    public bool ShieldFlash(bool blocked)
    {
        if (!running || kind != 28) return false;
        try { return NCVfxBurst.Play(transform.position, blocked); }
        catch (System.Exception ex) { Debug.LogWarning("[Bible VFX 5] " + ex.Message, this); return false; }
    }

    public void StopVisual()
    {
        if (!running) return;
        running = false;
        for (int i = 0; i < original.Length; ++i)
            if (original[i]) original[i].forceRenderingOff = originalOff[i];
        NCVfxArt.Show(main, null);
        NCVfxArt.Show(accent, null);
        NCVfxArt.Show(flare, null);
        enabled = false;
    }
    private void OnDisable() => StopVisual();
}
