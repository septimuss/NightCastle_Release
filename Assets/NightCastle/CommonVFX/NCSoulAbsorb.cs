using UnityEngine;

namespace NightCastle.CommonVFX
{
    // Lives on Enoch, independently of every pooled pickup.
    [DisallowMultipleComponent,DefaultExecutionOrder(830)]
    public sealed class NCSoulAbsorb : MonoBehaviour
    {
        private const float Duration=16f/60f;
        private SpriteRenderer core;
        private readonly SpriteRenderer[] motes=new SpriteRenderer[32];
        private readonly Vector3[] positions=new Vector3[32];
        private readonly float[] times=new float[32];
        private int drift, residual;
        private float started;
        private bool flashing;
        private Vector3 Chest => NCCommonArt.Snap(transform.position+Vector3.up*.6f);

        internal void Touch()
        {
            enabled=true;
            if (!core) core=NCCommonArt.Child(transform,"Soul absorb","FX",4);
            if (!flashing || Time.time-started>=Duration)
            {
                started=Time.time;
                flashing=true;
                core.sprite=NCCommonArt.Pickup[0];
                core.transform.position=Chest;
            }
            else
            {
                // One short response per additional pickup without restarting the main flash.
                for (int j=0;j<2;j++)
                {
                    int i=drift;
                    drift=(drift+1)%12;
                    Emit(i,new Vector3(((i*7)%11-5)/16f,(i%4-2)/16f,0),0);
                }
            }
        }

        internal void Leave(Vector3 p,float age)
        {
            Emit(12+residual,p,age);
            residual=(residual+1)%20;
        }

        private void Emit(int i,Vector3 p,float age)
        {
            if (!motes[i]) motes[i]=NCCommonArt.Child(transform,"Soul residual","FX",i<12 ? 5 : 0);
            times[i]=Time.time-age;
            positions[i]=p;
            motes[i].sprite=NCCommonArt.Dots[2];
        }

        private void LateUpdate()
        {
            int f=Mathf.Max(0,Mathf.FloorToInt((Time.time-started)*60+.001f));
            if (flashing)
            {
                flashing=f<16;
                core.sprite=flashing ? NCCommonArt.Pickup[f/2] : null;
                core.transform.position=Chest;
            }
            bool any=flashing;
            for (int i=0;i<motes.Length;i++)
            {
                var r=motes[i];
                if (!r || !r.sprite) continue;
                int j=Mathf.Max(0,Mathf.FloorToInt((Time.time-times[i])*60));
                if (j>=10) { r.sprite=null; continue; }
                any=true;
                r.transform.position=i<12 ? Chest+positions[i]+Vector3.up*(j/16f) : positions[i]+Vector3.up*(j/6/16f);
                r.sprite=NCCommonArt.Dots[Mathf.Max(0,(i<12 ? 4 : 2)-j/2)];
            }
            if (!any) enabled=false;
        }

        private void OnDisable()
        {
            flashing=false;
            if (core) core.sprite=null;
            foreach(var r in motes) if(r) r.sprite=null;
        }
    }
}
