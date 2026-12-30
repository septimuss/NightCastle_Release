using UnityEngine;
using Blade = DevilFaceAttackView.Blade;

/// <summary>Draws a single borrowed boomerang without changing its physics or pool key.</summary>
[DisallowMultipleComponent]
public sealed class DevilFaceBladeView : MonoBehaviour
{
    internal const int Angles = 24;
    private SpriteRenderer source, art;
    private TrailRenderer trail;
    private Rigidbody2D body;
    private bool hidden, trailHidden, returning;
    private Sprite[] frames;
    private Blade blade;
    private float turns, sign;

    internal static void Bind(ProjectileController shot, float direction, Blade blade, Sprite[] frames)
    {
        if (!shot || !shot.isActiveAndEnabled) return;
        if (!shot.TryGetComponent(out DevilFaceBladeView view))
            view = shot.gameObject.AddComponent<DevilFaceBladeView>();
        view.StartFlight(direction, blade, frames);
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        source = GetComponent<SpriteRenderer>();
        if (!source) source = GetComponentInChildren<SpriteRenderer>(true);
        trail = GetComponentInChildren<TrailRenderer>(true);
    }

    private void StartFlight(float direction, Blade style, Sprite[] sprites)
    {
        if (!body || !source) return; // leave a custom replacement intact
        if (frames != null) Clear();
        if (!art)
        {
            var go = new GameObject("DevilFace blade");
            go.transform.SetParent(source.transform, false);
            art = go.AddComponent<SpriteRenderer>();
            art.enabled = false;
        }

        frames = sprites;
        blade = style;
        sign = direction < 0f ? -1f : 1f;
        returning = false;
        turns = 0f;
        hidden = source.forceRenderingOff;
        source.forceRenderingOff = true;
        if (trail)
        {
            trailHidden = trail.forceRenderingOff;
            trail.forceRenderingOff = true;
        }

        art.gameObject.layer = source.gameObject.layer;
        art.sortingLayerID = source.sortingLayerID;
        art.sortingOrder = source.sortingOrder;
        art.maskInteraction = source.maskInteraction;
        if (source.sharedMaterial) art.sharedMaterial = source.sharedMaterial;
        art.flipX = (sign < 0f) != (source.transform.lossyScale.x < 0f);

        Sprite src = source.sprite;
        Vector3 center = src ? src.bounds.center : Vector3.zero;
        if (source.flipX) center.x = -center.x;
        if (source.flipY) center.y = -center.y;
        art.transform.localPosition = center;
        // Art spans 15 to 17 pixels. Snap close sizes to the native 16 PPU grid.
        float diameter = src ? Mathf.Max(src.rect.width, src.rect.height) / src.pixelsPerUnit : 1f;
        if (!src && TryGetComponent(out CircleCollider2D circle)) diameter = 2f * circle.radius;
        else if (!src && TryGetComponent(out BoxCollider2D box)) diameter = Mathf.Max(box.size.x, box.size.y);
        float scale = diameter * frames[0].pixelsPerUnit / 16f;
        if (Mathf.Abs(scale - 1f) <= 0.063f) scale = 1f;
        art.transform.localScale = new Vector3(scale, scale, 1f);
        enabled = true;
        Draw(0);
    }

    private void LateUpdate()
    {
        if (frames == null) return;
        if (!source || !body || !art)
        {
            Clear();
            return;
        }

        // Physics decides the phase, even if prefab values, fixed timestep or time scale differ.
        float forward = body.linearVelocity.x * sign;
        if (forward < -0.001f) returning = true;
        int phase = returning ? 2 : forward <= 0.001f ? 1 : 0;
        turns = Mathf.Repeat(turns + Rate(blade, phase) * Time.deltaTime, 1f);
        Draw(phase);
    }

    private void Draw(int phase)
    {
        // The parent still rotates with its collider. The child uses authored pixel angles.
        art.transform.rotation = Quaternion.identity;
        int index = Mathf.RoundToInt(turns * Angles) % Angles;
        art.sprite = frames[phase * Angles + index];
        art.color = source.color;
        art.enabled = source.enabled && !hidden;
    }

    private static float Rate(Blade style, int phase)
    {
        switch (style)
        {
            case Blade.Shears:     return phase == 0 ? 0.9f : phase == 1 ? 0.14f : 1.24f;
            case Blade.Triskelion: return phase == 0 ? 1.15f : phase == 1 ? 0.23f : -1.45f;
            case Blade.Saw:        return phase == 0 ? 0.86f : phase == 1 ? 1.34f : 1.12f;
            default:               return phase == 0 ? 1.14f : phase == 1 ? 0.32f : 1.38f;
        }
    }

    private void OnDisable() => Clear();

    private void Clear()
    {
        if (frames == null) return;
        if (source) source.forceRenderingOff = hidden;
        if (trail) trail.forceRenderingOff = trailHidden;
        if (art)
        {
            art.enabled = false;
            art.sprite = null;
        }
        frames = null;
    }
}
