using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Queries are local to an active Wizard. Never move the live sensor to probe a candidate.
internal sealed class NCWizardGround
{
    readonly List<Collider2D> overlaps = new List<Collider2D>(24);
    readonly List<RaycastHit2D> hits = new List<RaycastHit2D>(8);
    readonly List<RaycastHit2D> columns = new List<RaycastHit2D>(8);
    readonly ContactFilter2D ground;
    readonly ContactFilter2D all = new ContactFilter2D { useTriggers = true };
    readonly EnemyController owner;
    readonly BoxCollider2D body, sight;
    readonly Vector2 eye;
    readonly List<Collider2D> room = new List<Collider2D>();
    int roomId;
    [System.Flags]
    internal enum Block { 없음=0, 지면=1, 거리=2, 시야=4, 예약=8, 방경계=16, 공간=32, 발판폭=64, 대상=128 }
    internal Block Rejected { get; private set; }
    bool Reject(Block reason) { Rejected |= reason; return false; }
    internal NCWizardGround(EnemyController enemy, EnemySightCheck sensor)
    {
        owner = enemy;
        body = enemy.GetComponent<BoxCollider2D>();
        sight = sensor.GetComponent<BoxCollider2D>();
        eye = sensor.transform.localPosition;
        var g = new ContactFilter2D { useTriggers = false };
        g.SetLayerMask(LayerMask.GetMask("Ground"));
        ground = g;
    }

    internal bool Clear(Vector2 feet, Vector2 point)
    {
        return Physics2D.Linecast(feet + eye, point, ground, hits) == 0;
    }

    internal bool CanAim(Vector2 point)
    {
        Vector2 feet = owner.body.position;
        Vector2 d = point - feet;
        return Mathf.Abs(d.x) <= owner.attackRange && Mathf.Abs(d.y) <= owner.attackRange && Clear(feet, point);
    }

    // Stage1–5 use stationary Kinematic tilemaps. Trap and door maps can also
    // be Kinematic and motionless between cycles, so velocity alone is unsafe.
    static bool FixedTerrain(Collider2D c)
    {
        var rb = c.attachedRigidbody;
        if (!rb || rb.bodyType == RigidbodyType2D.Static) return true;
        if (rb.bodyType != RigidbodyType2D.Kinematic ||
            rb.linearVelocity.sqrMagnitude > .000001f || Mathf.Abs(rb.angularVelocity) > .001f)
            return false;
        string name = c.name;
        const string prefix = "GroundStage";
        return name.StartsWith(prefix, System.StringComparison.Ordinal) &&
               name.Length > prefix.Length && char.IsDigit(name[prefix.Length]);
    }

    static bool Tile(RaycastHit2D hit)
    {
        var c = hit.collider;
        if (!c || !c.CompareTag("Ground") || c.isTrigger || hit.normal.y < .98f ||
            hit.fraction <= 0f || c.usedByEffector ||
            !FixedTerrain(c)) return false;
        var map = c.GetComponent<Tilemap>();
        return map && c.GetComponent<TilemapCollider2D>() &&
               map.HasTile(map.WorldToCell(hit.point - Vector2.up * .04f));
    }

    bool Floor(Vector2 origin, float depth, out float y)
    {
        y = 0;
        if (Physics2D.Raycast(origin, Vector2.down, ground, hits, depth) == 0 || !Tile(hits[0])) return false;
        y = hits[0].point.y;
        return true;
    }

    internal bool Below(Vector2 feet, out Vector2 point)
    {
        point = feet + Vector2.up * .5f;
        if (!Floor(feet + Vector2.up * .08f, 2.08f, out float y)) return false;
        point.y = y + .5f;
        return CanAim(point);
    }

    bool Supported(Vector2 p, float offset)
    {
        return Floor(p + new Vector2(offset, .12f), .19f, out float y) && Mathf.Abs(p.y-y) < .035f;
    }

    bool SameRoom(Vector2 center, Vector2 half)
    {
        if (roomId != BibleRuntime.Room) return false;
        foreach (var boundary in room)
            if (boundary && boundary.enabled &&
                boundary.OverlapPoint(center - half) && boundary.OverlapPoint(center + half) &&
                boundary.OverlapPoint(center + new Vector2(-half.x, half.y)) &&
                boundary.OverlapPoint(center + new Vector2(half.x, -half.y))) return true;
        // Only a scene without a room manager may use the unbounded test-room fallback.
        return room.Count == 0 && roomId < 0;
    }

    bool Vacant(Vector2 p)
    {
        Vector2 size = body.size;
        Vector2 center = p + body.offset;
        if (!SameRoom(center, size * .5f)) return Reject(Block.방경계);
        Physics2D.OverlapBox(center + Vector2.up * .018f, size + new Vector2(.03f,-.024f), 0f, all, overlaps);
        foreach (var col in overlaps)
        {
            if (!col || col.transform.IsChildOf(owner.transform)) continue;
            if (col.CompareTag("PlayerBody") || col.CompareTag("Npc")) return Reject(Block.공간);
            if (col.isTrigger) continue; // including the large enemy Sight boxes
            if (col.gameObject.layer == LayerMask.NameToLayer("Ground") ||
                col.CompareTag("Ground") || col.CompareTag("Platform") ||
                col.GetComponentInParent<EnemyController>()) return Reject(Block.공간);
        }
        float edge = size.x * .5f + .03f;
        return (Supported(p, 0) && Supported(p, -edge) && Supported(p, edge)) || Reject(Block.발판폭);
    }

    internal bool Allowed(Vector2 feet, Collider2D target, NCWizard caster)
    {
        Rejected = Block.없음;
        if (!target || !target.enabled || !target.gameObject.activeInHierarchy ||
            !target.CompareTag("PlayerBody") || !BibleRuntime.CanPerceive(owner, target.transform)) return Reject(Block.대상);
        Vector2 d = (Vector2)target.transform.position - feet;
        float dx = Mathf.Abs(d.x), dy = Mathf.Abs(d.y);
        if (dx < 4f || dx > 6.001f || dy > 2.001f ||
            dx > owner.attackRange || dy > owner.attackRange ||
            (feet - owner.body.position).sqrMagnitude > 36.001f) return Reject(Block.거리);
        Bounds b = target.bounds;
        Vector2 s = (Vector2)b.center - (feet + eye + sight.offset);
        if (Mathf.Abs(s.x) > sight.size.x * .5f + b.extents.x ||
            Mathf.Abs(s.y) > sight.size.y * .5f + b.extents.y || !Clear(feet,b.center)) return Reject(Block.시야);
        if (caster.Reserved(feet)) return Reject(Block.예약);
        return Vacant(feet);
    }

    static readonly float[] distances = { 5, 4.5f, 5.5f, 4, 6 };
    internal bool Find(Collider2D target, NCWizard caster, out Vector2 destination)
    {
        destination = default;
        Rejected = Block.지면;
        Block failures = Block.없음;
        if (!sight || !body || !target) return false;
        Vector2 here = owner.body.position, t = target.transform.position;
        roomId = BibleRuntime.Room;
        room.Clear();
        Physics2D.OverlapPoint(here + eye, all, overlaps);
        foreach (var col in overlaps)
        {
            var boundary = col.GetComponent<CameraBoundaryManager>();
            if (boundary && (boundary.roomId == roomId || roomId < 0)) room.Add(col);
        }
        float side = here.x <= t.x ? -1 : 1;
        for (int pass = 0; pass < 2; ++pass, side = -side)
        foreach (var gap in distances)
        {
            Vector2 start = t + new Vector2(side * gap, 2.15f);
            Physics2D.Raycast(start, Vector2.down, ground, columns, 4.3f);
            foreach (var surface in columns)
            {
                if (!Tile(surface)) continue;
                Vector2 feet = surface.point + Vector2.up * .008f;
                if (!Allowed(feet, target, caster)) { failures |= Rejected; continue; }
                destination = feet;
                return true;
            }
        }
        if (failures != Block.없음) Rejected = failures;
        return false;
    }
}
