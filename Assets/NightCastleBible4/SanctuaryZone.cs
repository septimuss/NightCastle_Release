using System.Collections.Generic;
using UnityEngine;
using NightCastle.Bible4;

public enum BibleSource { Auto, Enemy, Ally, Trap, Forced }
public enum BibleAttack { Auto, Shot, Area, Laser, Contact }

[DisallowMultipleComponent]
public sealed class SanctuaryZone : MonoBehaviour
{
    internal static SanctuaryZone Active { get; private set; }
    internal static Transform Rebecca;
    private BibleEffectView view;
    private BibleRuntime owner;
    private float radius, left;
    private Vector2 center;
    private readonly List<Collider2D> nearby = new List<Collider2D>(32);

    internal bool Open(BibleRuntime b, BibleCastContext c, int ticket)
    {
        view = GetComponent<BibleEffectView>();
        owner = b;
        center = transform.position;
        left = c.Duration;
        radius = 2f*(c.TryGetValue(BibleAbilityEffectKey.SanctuaryRadiusScale,out float scale) ? scale : 1);
        var sensor = GetComponent<CircleCollider2D>();
        if (ticket == 0 || !sensor || !view || !view.flash || !b.torso) return false;
        view.Play(c.Level);
        view.main.sprite = view.frames[radius >= 3 ? 2 : radius >= 2.5f ? 1 : 0];
        view.accent.transform.position = new Vector3(center.x,b.torso.bounds.min.y,transform.position.z);
        sensor.radius = radius;
        sensor.enabled = true;
        Active = this;
        Physics2D.OverlapCircle(center,radius,BibleTargets.All,nearby);
        foreach (var other in nearby) Erase(other);
        nearby.Clear();
        return true;
    }
    private void Erase(Collider2D col)
    {
        if (Active != this || !col) return;
        var p = col.GetComponentInParent<ProjectileController>();
        if (p) p.CheckSanctuary(null,true);
    }
    void OnTriggerEnter2D(Collider2D col)
    {
        if (Active != this || !col) return;
        var projectile = col.GetComponentInParent<ProjectileController>();
        if (projectile) projectile.TouchZone(this);
    }
    internal bool Step(float dt) { left -= dt; if (left>0) return true; Close(); return false; }
    void OnDisable() { if (Active==this) Active=null; }
    internal void Close() { if (Active==this) Active=null; gameObject.SetActive(false); Destroy(gameObject); }
    public static bool Guard(Collider2D body)
    {
        var z = Active;
        if (!z || !body || !z.owner) return false;
        Collider2D representative;
        if (body.transform.IsChildOf(z.owner.transform)) representative = z.owner.torso;
        else if (Rebecca && body.transform.IsChildOf(Rebecca))
        {
            representative = Rebecca.GetComponent<Collider2D>();
            if (!representative || !representative.enabled) representative = body;
        }
        else return false;
        if (!representative || ((Vector2)representative.bounds.center-z.center).sqrMagnitude > z.radius*z.radius) return false;
        z.view.Guard(representative.bounds.center);
        return true;
    }

    public static bool Entry(Vector2 start, Vector2 end, Vector2 origin, float r, out float t)
    {
        Vector2 d=end-start, v=start-origin;
        float a=d.sqrMagnitude, b=Vector2.Dot(v,d), c=v.sqrMagnitude-r*r;
        t=0;
        if (c<=0) return true;
        float disc=b*b-a*c;
        if (a<1e-10f || b>=0 || disc<0) return false;
        t=(-b-Mathf.Sqrt(disc))/a;
        return t<=1;
    }
    internal bool Intercept(Vector2 start, Vector2 end, float extent, Collider2D victim, bool touching)
    {
        if (!Entry(start,end,center,radius+extent,out float t))
        {
            if (!touching) return false;
            t=1;
        }
        if (victim && t>0)
        {
            Vector2 d=end-start;
            if (d.sqrMagnitude>1e-8f)
            {
                Vector2 first=victim.ClosestPoint(start);
                float bodyT=Mathf.Max(0,(Vector2.Dot(first-start,d)/d.magnitude-extent)/d.magnitude);
                if (bodyT+1e-5f<t) return false;
            }
        }
        Vector2 point=Vector2.Lerp(start,end,t);
        if (t>0) point=center+(point-center).normalized*radius;
        view.Guard(point);
        return true;
    }
}
