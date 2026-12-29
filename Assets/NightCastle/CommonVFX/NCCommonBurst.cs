using UnityEngine;

namespace NightCastle.CommonVFX
{
    [DisallowMultipleComponent, DefaultExecutionOrder(800)]
    public sealed class NCCommonBurst : MonoBehaviour
    {
        private FXController owner;
        private SpriteRenderer main, front;
        private NCGate gate;
        private int pattern, frame;
        private double start;
        private bool playing, isGate;
        internal int Serial {get;private set;}
        internal int Frame => frame;
        internal int Duration => isGate ? 36 : pattern==3 ? 8 : 12;
        internal bool Running => playing && isActiveAndEnabled;
        internal NCGate Gate => gate;

        // Invoked by FXController.OnEnable for newly created and reused effects.
        public static bool Begin(FXController fx)
        {
            if (!fx.TryGetComponent<NCCommonBurst>(out var b))
            {
                string n=fx.gameObject.name;
                bool summon=n=="Fx_Summon(Clone)" || n=="Fx_Summon";
                if (!summon && n!="Fx_Hit(Clone)" && n!="Fx_Hit") return false;
                if (!fx.TryGetComponent<SpriteRenderer>(out var root) || !NCCommonArt.Ready()) return false;
                b=fx.gameObject.AddComponent<NCCommonBurst>();
                b.owner=fx;
                b.isGate=summon;
                b.main=root;
                if (fx.TryGetComponent<Animator>(out var animator)) animator.enabled=false;
                if (summon)
                {
                    b.front=NCCommonArt.Child(fx.transform,"Gate front","Enemy",32000);
                    b.gate=fx.gameObject.AddComponent<NCGate>();
                }
            }
            b.StartLease();
            return true;
        }

        private void StartLease()
        {
            ++Serial;
            playing=true;
            pattern=-1; frame=0;
            start=Time.timeAsDouble;
            transform.localScale=Vector3.one;
            transform.position=NCCommonArt.Snap(transform.position);
            main.sharedMaterial=NCCommonArt.Pixel;
            main.color=Color.white;
            main.enabled=true;
            main.sprite=isGate ? NCCommonArt.Back[0] : null;
            if (isGate)
            {
                front.sprite=NCCommonArt.Front[0];
                gate.ResetGate(this);
            }
        }

        private void LateUpdate()
        {
            if (!playing) return;
            // Accumulated scaled time; a pause freezes both drawing and release.
            frame=Mathf.Max(0,Mathf.FloorToInt((float)((Time.timeAsDouble-start)*60.0)+.001f));
            if (!isGate && pattern<0)
            {
                pattern=NCCommonArt.NextPattern();
                frame=0; // Always draw the contact frame, even for a physics tick just before LateUpdate.
            }
            if (frame >= Duration)
            {
                Finish();
                return;
            }
            if (isGate)
            {
                gate.Draw(frame);
                main.sprite=NCCommonArt.Back[frame/2];
                front.sprite=NCCommonArt.Front[frame/2];
            }
            else
            {
                main.sprite=NCCommonArt.Hits[pattern][pattern==3 ? NCCommonArt.Old[frame] : frame];
            }
        }

        internal void Finish()
        {
            if (!playing) return;
            playing=false;
            if (owner && owner.Pool!=null) owner.ForceReleaseFX();
            else gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            playing=false;
            if (gate) gate.Clear();
            if (front) front.sprite=null;
            if (main) main.sprite=null;
        }
    }
}
