using UnityEngine;

namespace NightCastle.CommonVFX
{
    [DisallowMultipleComponent,DefaultExecutionOrder(810)]
    public sealed class NCGateReveal : MonoBehaviour
    {
        private readonly NCGatePose pose = new();
        private NCCommonBurst fx;
        private int serial,generation;
        private EnemyController enemy;
        private float started;
        internal bool InEntry {get;private set;}

        internal void Show(EnemyController e,NCCommonBurst gate)
        {
            End();
            fx=gate; serial=gate.Serial;
            enemy=e; generation=e.SpawnGeneration;
            started=Time.time;
            InEntry=true;
            enabled=true;
            pose.Capture(gameObject,transform,true);
        }

        internal void Cancel(NCCommonBurst lease,int version)
        {
            if (InEntry && fx==lease && version==serial) End();
        }

        private void LateUpdate()
        {
            if (!InEntry) return;
            if (!enemy || enemy.SpawnGeneration!=generation || !enemy.isActiveAndEnabled ||
                enemy.DeathResult!=null || !enemy.statsManager || !enemy.statsManager.IgnoreMeleeDamage ||
                Time.time-started>1.25f)
            {
                End();
                return;
            }
            // Legacy Entry clips still animate alpha for ~1s. Keep the independent overlay
            // fully visible after the portal closes, until Entry returns control to the actor.
            int step=fx && fx.Running && fx.Serial==serial ? fx.Frame-12 : 12;
            pose.Draw(Mathf.Min(step,12));
        }

        internal void End()
        {
            InEntry=false;
            pose.Clear();
            fx=null; enemy=null;
            enabled=false;
        }
        private void OnDisable() { if (InEntry) End(); }
    }
}
