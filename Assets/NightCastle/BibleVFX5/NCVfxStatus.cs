using UnityEngine;

[DisallowMultipleComponent, DefaultExecutionOrder(210)]
public sealed class NCVfxStatus : MonoBehaviour
{
    private PlayerController player;
    private EffectManager effects;
    private SpriteRenderer wings, leaves, pulse, blades, fire;
    private NCVfxArt.Strip opening, tick, flames;
    private double healAt, pulseAt, riskAt, endAt;
    private bool praying, boosting, ending;

    public static NCVfxStatus Begin(PlayerController owner, EffectManager manager, int id, float ratio)
    {
        if (!Application.isPlaying || !owner || !manager || (id != 26 && id != 30)) return null;
        try
        {
            int step = ratio <= 0f ? 0 : ratio >= (id == 26 ? .0999f : .9999f) ? 2 : 1;
            if (id == 26)
            {
                if (!NCVfxArt.Prayers[step].Load() || !NCVfxArt.HealLoop.Load() ||
                    !NCVfxArt.HealTick.Load() || !NCVfxArt.HealLast.Load()) return null;
            }
            else if (!NCVfxArt.Swords.Load() || !NCVfxArt.Flames[step].Load() || !NCVfxArt.FireEnd.Load()) return null;

            if (!owner.TryGetComponent(out NCVfxStatus view))
                view = owner.gameObject.AddComponent<NCVfxStatus>();
            view.player = owner;
            view.effects = manager;
            if (id == 26)
            {
                if (!view.wings) view.wings = NCVfxArt.Layer(view.transform, "Prayer", -5);
                if (!view.leaves) view.leaves = NCVfxArt.Layer(view.transform, "Leaves", -6);
                if (!view.pulse) view.pulse = NCVfxArt.Layer(view.transform, "HealTick", -2);
                view.opening = NCVfxArt.Prayers[step];
                view.tick = null;
                view.healAt = Time.timeAsDouble;
                view.praying = true;
            }
            else
            {
                if (!view.blades) view.blades = NCVfxArt.Layer(view.transform, "Swords", -4);
                if (!view.fire) view.fire = NCVfxArt.Layer(view.transform, "Fire", -7);
                view.flames = NCVfxArt.Flames[step];
                view.riskAt = Time.timeAsDouble;
                view.boosting = true;
                view.ending = false;
            }
            view.enabled = true;
            return view;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[Bible VFX 5] Keeping original status FX. " + ex.Message, owner);
            return null;
        }
    }

    public void HealTick(bool last)
    {
        if (!praying) return;
        tick = last ? NCVfxArt.HealLast : NCVfxArt.HealTick;
        pulseAt = Time.timeAsDouble;
    }

    public void EndHeal(bool completed)
    {
        praying = false;
        if (!completed) tick = null;
        NCVfxArt.Show(wings, null);
        NCVfxArt.Show(leaves, null);
        if (tick == null) NCVfxArt.Show(pulse, null);
    }

    public void EndRisk(bool completed)
    {
        boosting = false;
        ending = completed && player && !player.dead && isActiveAndEnabled;
        endAt = Time.timeAsDouble;
        NCVfxArt.Show(blades, null);
        NCVfxArt.Show(fire, null);
    }

    private void Draw(SpriteRenderer r, Sprite sprite)
    {
        if (!r) return;
        if (sprite) NCVfxArt.Align(transform, r.transform);
        NCVfxArt.Show(r, sprite);
    }

    private void LateUpdate()
    {
        if (!player || player.dead || !effects)
        {
            EndHeal(false);
            EndRisk(false);
            enabled = false;
            return;
        }
        if (praying && !effects.TryGetEffect(EffectType.Heal, out _)) EndHeal(false);
        if (boosting && !effects.TryGetEffect(EffectType.RiskBoost, out _)) EndRisk(false);
        if (praying)
        {
            int n = NCVfxArt.Tick(healAt);
            Draw(wings, opening.Once(n));
            Draw(leaves, NCVfxArt.HealLoop.Loop(n));
        }
        if (tick != null)
        {
            int n = NCVfxArt.Tick(pulseAt);
            Draw(pulse, tick.Once(n));
            if (n >= tick.Count) tick = null;
        }
        if (boosting)
        {
            int n = NCVfxArt.Tick(riskAt);
            Draw(blades, NCVfxArt.Swords.Once(n));
            Draw(fire, flames.Loop(n));
        }
        else if (ending)
        {
            int n = NCVfxArt.Tick(endAt);
            Draw(fire, NCVfxArt.FireEnd.Once(n));
            if (n >= NCVfxArt.FireEnd.Count) ending = false;
        }
        if (!praying && !boosting && tick == null && !ending) enabled = false;
    }

    private void OnDisable()
    {
        // If the actor is temporarily deactivated let the authoritative status
        // manager decide what can resume. Drop transient particles.
        tick = null;
        ending = false;
        NCVfxArt.Show(wings, null);
        NCVfxArt.Show(leaves, null);
        NCVfxArt.Show(pulse, null);
        NCVfxArt.Show(blades, null);
        NCVfxArt.Show(fire, null);
    }
}
