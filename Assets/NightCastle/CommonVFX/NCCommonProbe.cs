#if UNITY_EDITOR
using UnityEngine;

namespace NightCastle.CommonVFX
{
    // Visual playback only. Do not create an actual enemy, collectible, Rigidbody or damage collider.
    [DefaultExecutionOrder(760)]
    public sealed class NCCommonProbe : MonoBehaviour
    {
        private static NCCommonProbe current;
        private Transform player;
        private float start;
        private int stage;
        private readonly NCGatePose pose=new();
        private readonly NCSoulLight[] lights=new NCSoulLight[4];
        private GameObject model;
        private Transform recipient;
        private NCCommonBurst last;
        private int serial;
        private float rentedAt;

        public static void Run()
        {
            var pool=ObjectPoolManager.instance;
            var db=Object.FindFirstObjectByType<DataBase>();
            if (!Application.isPlaying || !pool || !pool.IsReady || Time.timeScale<=0 ||
                !pool.HasPool("Fx_Hit") || !pool.HasPool("Fx_Summon") ||
                !db || !db.playerController)
            {
                Debug.LogWarning("[NC Common VFX] 에녹이 조작 가능한 상태에서 다시 실행하세요.");
                return;
            }
            if (current || !NCCommonArt.Ready()) return;
            current=new GameObject("NC Common VFX test").AddComponent<NCCommonProbe>();
            current.player=db.playerController.transform;
            current.start=Time.time;
            current.recipient=current.Child("Chest").transform;
        }

        private GameObject Child(string label)
        {
            var go=new GameObject(label);
            go.transform.SetParent(transform,false);
            return go;
        }

        private bool Rent(string key,Vector3 position)
        {
            var obj=ObjectPoolManager.instance.GetGo(key,position);
            if(obj && obj.TryGetComponent(out last) && last.Running)
            {
                serial=last.Serial;
                rentedAt=Time.time;
                return true;
            }
            Fail(key+" 풀 연결 실패");
            return false;
        }

        private void Fail(string msg)
        {
            Debug.LogError("[NC Common VFX] "+msg);
            enabled=false;
            Destroy(gameObject);
        }

        private void LateUpdate()
        {
            if (!player || !ObjectPoolManager.instance) { Destroy(gameObject); return; }
            float t=Time.time-start;
            Vector3 chest=NCCommonArt.Snap(player.position+Vector3.up*.6f);
            recipient.position=player.position;
            if (last && last.Serial==serial && last.gameObject.activeInHierarchy &&
                Time.time-rentedAt>last.Duration/60f+Mathf.Max(.075f,Time.deltaTime*2))
            {
                Fail("재생이 끝난 효과가 반환되지 않았습니다.");
                return;
            }
            if (stage<3 && t>=stage*.44f)
            {
                if (!Rent("Fx_Hit",chest+Vector3.right*(1f+stage*.5f))) return;
                stage++;
            }
            else if (stage==3 && t>=1.4f)
            {
                Vector3 at=chest+Vector3.right*1.75f;
                if(!Rent("Fx_Summon",at)) return;
                stage++;
                var prefab=Resources.Load<GameObject>("Prefabs/Enemy/SkeletonSoldier");
                Sprite sprite=null;
                if (prefab && prefab.TryGetComponent<EnemyController>(out var enemy) && enemy.sprites!=null)
                    foreach(var root in enemy.sprites)
                        if (root && root.TryGetComponent<SpriteRenderer>(out var sr) && sr.sprite)
                        { sprite=sr.sprite; break; }
                if (!sprite)
                {
                    foreach(var actor in player.GetComponentsInChildren<SpriteRenderer>())
                        if (actor.enabled && actor.sprite && actor.sortingLayerName=="Player") {sprite=actor.sprite; break;}
                }
                if (sprite)
                {
                    model=Child("Snapshot");
                    var body=model.AddComponent<SpriteRenderer>();
                    body.sprite=sprite;
                    body.sortingLayerName="Enemy";
                    model.transform.position=at-sprite.bounds.center;
                    pose.Capture(model,transform,false);
                    body.enabled=false;
                }
                else Debug.LogWarning("[NC Common VFX] 테스트용 포즈가 없어 마법진만 표시합니다.");
            }
            else if (stage==4 && t>=2.3f)
            {
                if(!Rent("Fx_Summon",chest+Vector3.right*1.75f)) return;
                stage++;
            }
            else if(stage==5 && t>=3.03f)
            {
                pose.Clear();
                stage++;
                for(int i=0;i<4;i++)
                {
                    var dot=Child(i==3 ? "10 visual" : "1 visual");
                    dot.AddComponent<SpriteRenderer>();
                    dot.transform.position=chest+Vector3.right*2;
                    NCSoulLight.Prepare(dot,i==3 ? 10 : 1);
                    lights[i]=dot.GetComponent<NCSoulLight>();
                }
            }
            if(stage==4) pose.Draw(Mathf.Min(12,Mathf.FloorToInt((t-1.4f)*60)-12));
            if(stage==5) pose.Draw(Mathf.Min(12,23-Mathf.FloorToInt((t-2.3f)*60)));
            if(stage==6)
            {
                float u=t-3.03f;
                for(int i=0;i<4;i++)
                {
                    var lamp=lights[i];
                    if(!lamp || !lamp.gameObject.activeSelf) continue;
                    float seek=Mathf.Clamp01((u-1f)/(.12f+.046f*i));
                    float rise=Mathf.Clamp01(u);
                    Vector3 d=new(2f+(i-1.5f)*.57f*rise,Mathf.Sin(Mathf.PI*rise)*(1.1f+.17f*(i%2)),0);
                    lamp.transform.position=chest+d*(1f-seek);
                    if(seek>=1) { lamp.Deliver(recipient); lamp.gameObject.SetActive(false); }
                }
                if(u>1.8f)
                {
                    Debug.Log("[NC Common VFX] 재생 테스트 종료 · Hit 3회 / Gate 2회 / Soul 4개. 시각 결과는 Game 뷰에서 확인하세요.");
                    Destroy(gameObject);
                }
            }
        }

        private void OnDestroy() { if(current==this) current=null; }
    }
}
#endif
