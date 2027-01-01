using UnityEngine;

// Only the sprite is replaced during this lease. BloodMagic owns its collider curve,
// sound event, power, lifetime, Sanctuary interaction and return to ObjectPoolManager.
[DisallowMultipleComponent]
public sealed class NCWizardBurst : MonoBehaviour
{
    SpriteRenderer view;
    Animator anim;
    Material original;
    Sprite initial;
    bool initialFlip, reverse;
    NCWizardArt art;
    float born;

    internal void Bind(NCWizardArt value, Material unlit, bool flip)
    {
        view = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        original = view.sharedMaterial;
        initial = view.sprite;
        initialFlip = view.flipX;
        art = value;
        reverse = flip;
        born = Time.time;
        view.sharedMaterial = unlit;
        view.sprite = art.spell[120];
        view.flipX = reverse;
        enabled = true;
    }
    void LateUpdate()
    {
        if (art == null || !view) return;
        float elapsed = Time.time - born;
        if (anim && anim.isActiveAndEnabled)
        {
            var state = anim.GetCurrentAnimatorStateInfo(0);
            if (state.length > 0) elapsed = state.length * state.normalizedTime;
        }
        view.sprite = art.spell[120 + Mathf.Clamp(Mathf.FloorToInt(elapsed * 60f + .0001f),0,29)];
        view.flipX = reverse;
    }
    void OnDisable()
    {
        if (art == null) return;
        if (view)
        {
            view.sprite = initial;
            view.sharedMaterial = original;
            view.flipX = initialFlip;
        }
        art = null;
        initial = null;
        original = null;
        enabled = false;
    }
}
