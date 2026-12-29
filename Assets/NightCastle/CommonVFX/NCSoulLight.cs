using UnityEngine;

namespace NightCastle.CommonVFX
{
    [DisallowMultipleComponent,DefaultExecutionOrder(820)]
    public sealed class NCSoulLight : MonoBehaviour
    {
        private const float Tick=1f/30f;
        private readonly SpriteRenderer[] tail=new SpriteRenderer[5];
        private readonly Vector3[] positions=new Vector3[5];
        private readonly float[] ages=new float[5];
        private SpriteRenderer head;
        private Sprite[] loop;
        private int phase, cursor, sample;
        private Vector3 last;
        private float age, remainder;
        private static int phaseCounter;

        public static bool Begin(SoulInfo soul,int value) => Prepare(soul.gameObject,value);

        internal static bool Prepare(GameObject soul,int value)
        {
            if (!NCCommonArt.Ready()) return false;
            if (!soul.TryGetComponent<NCSoulLight>(out var lamp))
            {
                if (!soul.TryGetComponent<SpriteRenderer>(out var original)) return false;
                lamp=soul.AddComponent<NCSoulLight>();
                if (soul.TryGetComponent<Animator>(out var animator)) animator.enabled=false;
                original.enabled=false;
                if (soul.TryGetComponent<TrailRenderer>(out var trail))
                {
                    trail.emitting=false; trail.Clear(); trail.enabled=false;
                }
                lamp.head=NCCommonArt.Child(soul.transform,"Soul light","FX",1);
                for (int i=0;i<lamp.tail.Length;i++)
                    lamp.tail[i]=NCCommonArt.Child(soul.transform,"Soul dot","FX",0);
            }
            lamp.StartDrop(value);
            return true;
        }

        private void StartDrop(int value)
        {
            ClearDots();
            phase=phaseCounter++ & 3;
            sample=phase*3;
            loop=value>=10 ? NCCommonArt.Large : NCCommonArt.Soul;
            head.sprite=loop[phase];
            last=transform.position;
            head.transform.position=NCCommonArt.Snap(last);
            remainder=age=0;
        }

        private void ClearDots()
        {
            cursor=0;
            for (int i=0;i<tail.Length;i++)
            {
                ages[i]=1;
                if (tail[i]) tail[i].sprite=null;
            }
        }

        private void OnDisable()
        {
            ClearDots();
            if (head) head.sprite=null;
        }

        private void LateUpdate()
        {
            Vector3 current=transform.position;
            float dt=Time.deltaTime;
            age+=dt;
            head.transform.position=NCCommonArt.Snap(current);
            head.sprite=loop[(Mathf.FloorToInt(age*15f)+phase)&3];
            if ((last-current).sqrMagnitude>4f || dt>.18f)
            {
                ClearDots(); last=current; remainder=0;
            }
            for (int i=0;i<5;i++) ages[i]+=dt;
            remainder+=dt;
            while (remainder>=Tick)
            {
                remainder-=Tick;
                Vector3 at=Vector3.Lerp(last,current,1f-remainder/Mathf.Max(.00001f,dt));
                at=NCCommonArt.Snap(at);
                // Start each point a tick behind the head. Do not leave a ribbon when stationary.
                if ((last-current).sqrMagnitude<.000001f || at==head.transform.position)
                    at=NCCommonArt.Snap(last);
                if (at==head.transform.position) continue;
                bool repeat=false;
                for (int i=0;i<5;i++) if (ages[i]<5*Tick && positions[i]==at) repeat=true;
                if (repeat) continue;
                // One-pixel scatter with a stable pattern. Do not advance the gameplay RNG.
                int k=sample=(sample+1)&15;
                if (k==7 || k==12) continue;
                if (k%3!=0) at.y+=(k%2==0 ? 1 : -1)/16f;
                if (k%5==0) at.x+=(k%2==0 ? -1 : 1)/16f;
                positions[cursor]=at;
                ages[cursor]=remainder;
                cursor=(cursor+1)%5;
            }
            last=current;
            for (int i=0;i<5;i++)
            {
                int t=Mathf.FloorToInt(ages[i]/Tick);
                if (t>=5) { tail[i].sprite=null; continue; }
                // Remember world positions. The Rigidbody2D continues to use its own subpixel coordinates.
                Vector3 pt=positions[i]+Vector3.up*(t/3/16f);
                if ((pt-head.transform.position).sqrMagnitude<.009f) { tail[i].sprite=null; continue; }
                tail[i].transform.position=pt;
                tail[i].sprite=NCCommonArt.Dots[t==0 ? 3 : t<3 ? 2 : 4-t];
            }
        }

        public static void Collected(SoulInfo soul)
        {
            if (!soul.TryGetComponent<NCSoulLight>(out var lamp) || !lamp.head) return;
            var db=DataBase.Instance;
            if (!db || !db.playerController) return;
            lamp.Deliver(db.playerController.transform);
        }

        internal void Deliver(Transform player)
        {
            if (!player.TryGetComponent<NCSoulAbsorb>(out var burst))
                burst=player.gameObject.AddComponent<NCSoulAbsorb>();
            burst.Touch();
            for (int i=0;i<tail.Length;i++)
                if (tail[i].sprite) burst.Leave(tail[i].transform.position,ages[i]);
        }
    }
}
