using System.Collections.Generic;
using UnityEngine;

namespace NightCastle.CommonVFX
{
    [DisallowMultipleComponent]
    public sealed class NCGate : MonoBehaviour
    {
        private static readonly Dictionary<EnemyController,NCGate> Active = new();
        private readonly NCGatePose departing = new();
        private EnemyController target;
        private int generation;
        private NCCommonBurst effect;
        private NCGateReveal view;
        private bool exit;
        private const string PoolKey="Fx_Summon";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetMap() => Active.Clear();

        private static Vector3 Node(EnemyController e)
        {
            return NCCommonArt.Snap(e.effect && e.effect.fxNode ? e.effect.fxNode.position :
                e.transform.position + Vector3.up*.7f);
        }

        // A ticket belongs to a single pool checkout, even if a long summoning delay outlives it.
        public readonly struct Ticket
        {
            private readonly NCCommonBurst fx;
            private readonly int serial;
            internal Ticket(NCCommonBurst value)
            {
                fx=value;
                serial=fx ? fx.Serial : 0;
            }
            public void Bind(EnemyController enemy)
            {
                if (!enemy || !fx || !fx.Running || fx.Serial!=serial || !fx.Gate) return;
                var existing=Current(enemy);
                if (existing && existing!=fx.Gate) { fx.Finish(); return; }
                fx.Gate.Track(enemy);
            }
        }

        public static Ticket BeforeSpawn(string key,Vector2 pos)
        {
            GameObject go=ObjectPoolManager.instance.GetGo(key,pos);
            if (go && key==PoolKey && go.TryGetComponent<NCCommonBurst>(out var fx) && fx.Gate)
            {
                go.transform.position=NCCommonArt.Snap((Vector3)pos + Vector3.up*.7f);
                return new Ticket(fx);
            }
            return default;
        }

        private static NCGate Current(EnemyController e)
        {
            if (Active.TryGetValue(e,out var g))
            {
                if (g && g.effect && g.effect.Running && g.generation==e.SpawnGeneration) return g;
                Active.Remove(e);
            }
            return null;
        }

        private static NCGate Rent(EnemyController e)
        {
            var pool=ObjectPoolManager.instance;
            if (!pool || !pool.IsReady || !pool.HasPool(PoolKey)) return null;
            var go=pool.GetGo(PoolKey,Node(e));
            return go && go.TryGetComponent<NCGate>(out var g) ? g : null;
        }

        // Only a real, protected Entry state may mask the body. Unprotected spawns show the gate alone.
        public static void Entry(EnemyController e,Animator anim,bool hidden)
        {
            try { StartEntry(e,anim,hidden); }
            catch (System.Exception ex)
            {
                EndEntry(anim);
                Debug.LogException(ex,e);
            }
        }

        private static void StartEntry(EnemyController e,Animator anim,bool hidden)
        {
            if (!e || !anim) return;
            var g=Current(e);
            if (!g) g=Rent(e);
            if (!g) return;
            g.Track(e);
            if (hidden || g.effect.Frame>=24) return;
            if (!anim.TryGetComponent<NCGateReveal>(out var overlay))
                overlay=anim.gameObject.AddComponent<NCGateReveal>();
            g.view=overlay;
            overlay.Show(e, g.effect);
        }

        public static void EndEntry(Animator anim)
        {
            if (anim && anim.TryGetComponent<NCGateReveal>(out var cover)) cover.End();
        }

        // Capture now; the caller can rebind and release the enemy in this very same stack.
        public static void Exit(EnemyController e)
        {
            // A presentation failure must never skip the caller's cleanup and pool return.
            try { StartExit(e); }
            catch (System.Exception ex) { Debug.LogException(ex,e); }
        }

        private static void StartExit(EnemyController e)
        {
            if (!e || !e.isActiveAndEnabled || e.DeathResult!=null) return;
            var entering=Current(e);
            if (entering) entering.effect.Finish();
            EndEntry(e.animator);
            var g=Rent(e);
            if (!g) return;
            g.exit=true;
            g.transform.position=Node(e);
            if (e.activeSprite) g.departing.Capture(e.activeSprite, g.transform, false);
        }

        internal void ResetGate(NCCommonBurst owner)
        {
            Clear();
            effect=owner;
        }

        private void Track(EnemyController e)
        {
            target=e;
            generation=e.SpawnGeneration;
            Active[e]=this;
            transform.position=Node(e);
        }

        internal void Draw(int frame)
        {
            if (exit)
            {
                departing.Draw(frame<12 ? 12 : 23-frame);
                return;
            }
            if (target && target.isActiveAndEnabled && generation==target.SpawnGeneration && view && view.InEntry)
                transform.position=Node(target);
        }

        internal void Clear()
        {
            if (!ReferenceEquals(target,null) && Active.TryGetValue(target,out var g) && g==this)
                Active.Remove(target);
            if (view && effect && effect.Frame<24) view.Cancel(effect,effect.Serial);
            target=null;
            view=null;
            exit=false;
            departing.Clear();
        }
    }

    // A temporary independent copy uses the original sprite's own UVs (also for atlased sprites).
    // No shared SpriteMask ranges and no mutations of a monster's material or property block.
    internal sealed class NCGatePose
    {
        private sealed class Part
        {
            internal SpriteRenderer source, copy;
            internal readonly MaterialPropertyBlock properties = new();
        }

        private readonly List<Part> parts=new();
        private readonly List<SpriteRenderer> candidates=new();
        private int count;
        private bool live;
        private static readonly int Window=Shader.PropertyToID("_Window");
        private static readonly int Step=Shader.PropertyToID("_StepNC");
        private static readonly int Tint=Shader.PropertyToID("_TintNC");

        internal void Capture(GameObject model,Transform holder,bool follow)
        {
            Clear();
            live=follow;
            model.GetComponentsInChildren(true,candidates);
            foreach (var src in candidates)
            {
                if (!src || !src.enabled || !src.gameObject.activeInHierarchy || src.forceRenderingOff ||
                    !DeathVisualSnapshot.Body(src,model.transform) || (!follow && (!src.sprite || src.color.a<=.001f))) continue;
                if (count==parts.Count) parts.Add(new Part());
                var part=parts[count++];
                if (!part.copy) part.copy=NCCommonArt.Child(holder,"NC gate pose","Enemy",0);
                part.source=follow ? src : null;
                var dst=part.copy;
                dst.gameObject.layer=src.gameObject.layer;
                dst.sortingLayerID=src.sortingLayerID;
                dst.sortingOrder=src.sortingOrder;
                if (follow)
                {
                    // The copy is a child of its source, including multipart bosses and negative scale.
                    dst.transform.SetParent(src.transform,false);
                    dst.transform.localPosition=Vector3.zero;
                    dst.transform.localRotation=Quaternion.identity;
                    src.forceRenderingOff=true;
                }
                Sync(part,src);
            }
            candidates.Clear();
            Draw(follow ? -1 : 12);
        }

        private void Sync(Part part,SpriteRenderer src)
        {
            var dst=part.copy;
            dst.sprite=src.sprite;
            Vector3 scale=live ? Vector3.one : src.transform.lossyScale;
            if (!live) dst.transform.SetPositionAndRotation(src.transform.position,src.transform.rotation);
            if (src.flipX) scale.x*=-1;
            if (src.flipY) scale.y*=-1;
            dst.transform.localScale=scale;
            Color c=src.color;
            if (live) c.a=1;
            part.properties.SetColor(Tint,c);
        }

        internal void Draw(int step)
        {
            Bounds box=default;
            bool have=false;
            for (int i=0;i<count;i++)
            {
                var p=parts[i];
                if (!p.copy) continue;
                if (live && p.source) Sync(p,p.source);
                bool ok=step>=0 && p.copy.sprite && (!live || (p.source && p.source.enabled && p.source.gameObject.activeInHierarchy));
                p.copy.enabled=ok;
                if (!ok) continue;
                var b=p.copy.bounds;
                if (!have) box=b;
                else box.Encapsulate(b);
                have=true;
            }
            if (!have) return;
            Vector4 window=new(box.center.x,box.center.y,1f/Mathf.Max(.0625f,box.size.x),1f/Mathf.Max(.0625f,box.size.y));
            for (int i=0;i<count;i++)
            {
                var p=parts[i];
                if (!p.copy || !p.copy.enabled) continue;
                p.properties.SetVector(Window,window);
                p.properties.SetFloat(Step,step);
                p.copy.SetPropertyBlock(p.properties);
            }
        }

        internal void Clear()
        {
            for (int i=0;i<count;++i)
            {
                var p=parts[i];
                if (p.source) p.source.forceRenderingOff=false;
                p.source=null;
                if (p.copy)
                {
                    p.copy.enabled=false;
                    p.copy.sprite=null;
                    p.copy.SetPropertyBlock(null);
                }
            }
            count=0;
        }
    }
}
