#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NightCastle.EditorTools
{
    // Read-only. No prefab, controller, importer or scene is edited by this command.
    internal static class NCEnemyFaceChecks
    {
        private const string Root = "Assets/NightCastle/DragonFace/";
        private const string Enemy = "Assets/Animations/Enemy/enemy_16/enemy_16_attack";
        private const string Prefabs = "Assets/Resources/Prefabs/";
        private static readonly string[] Types = { "Frost", "Ember", "Venom", "Tempest" };
        private static readonly string[] Ends = { "", "_a", "_b", "_c" };

        internal static string Dragon()
        {
            var dragon = Load<GameObject>(Prefabs + "Enemy/DragonFace.prefab");
            var shot = Load<GameObject>(Prefabs + "Projectile/Projectile_FireBreath_a.prefab");
            var controller = Load<AnimatorController>(Root + "Animations/DF_Breath.controller");
            var original = Load<AnimationClip>("Assets/Animations/Projectiles/projectile_firebreath_a.anim");
            var baseAttack = Load<AnimationClip>(Enemy + ".anim");
            var slots = dragon.GetComponent<EnemyController>().sprites;
            Require(slots != null && slots.Length >= Types.Length, "DragonFace.sprites");
            Require(shot.GetComponent<Animator>().runtimeAnimatorController == controller, shot.name);
            var machine = controller.layers[0].stateMachine;
            Require(controller.layers[0].name == "Base Layer" && machine.defaultState.motion == original, "Base Layer");
            Require(Mathf.Approximately(shot.GetComponent<ProjectileController>().lifeTime, 1.1f), "lifeTime");
            for (int i = 0; i < Types.Length; i++)
            {
                string tag = "DF_" + Types[i];
                string name = "Sprite" + Ends[i];
                GameObject face = slots[i];
                Require(face && face.name == name, name);
                string path = Root + "Sprites/" + tag;
                Sheet(path + "_Breath.png", 20, 86, 31);
                Sheet(path + "_Jaw.png", 5, 32, 32);
                Sheet("Assets/Resources/Images/Enemy/enemy_16" + Ends[i] + ".png", 3, 32, 32);

                var action = Load<AnimationClip>(Enemy + Ends[i] + ".anim");
                var faceController = face.GetComponent<Animator>().runtimeAnimatorController;
                if (i == 0)
                    Require(faceController.animationClips.Contains(baseAttack), name + " base attack");
                else
                {
                    var ov = faceController as AnimatorOverrideController;
                    Require(ov && ov[baseAttack] == action, name + " override");
                }
                var entries = new SerializedObject(face.GetComponent<EnemyCombat>()).FindProperty("projectiles");
                Require(entries != null && entries.arraySize > 0, name + " projectiles");
                var first = entries.GetArrayElementAtIndex(0);
                Require(first.FindPropertyRelative("prefab").objectReferenceValue == shot, name + " pool key");
                var nozzle = first.FindPropertyRelative("muzzle").GetArrayElementAtIndex(0).objectReferenceValue as Transform;
                var ready = face.transform.Find("fireReady").GetComponent<SpriteRenderer>();
                Require(nozzle && nozzle.parent == face.transform &&
                        nozzle.localPosition == ready.transform.localPosition, name + " FireNode");
                Require(!ready.enabled && ready.sprite && ready.sprite.name == tag + "_Breath_Charge_00", name + " ready");
                var heads = Keys(action, "");
                var charge = Keys(action, "fireReady");
                Require(heads.Select(x => x.value).Distinct().Count() == 8 &&
                        heads.All(x => x.value is Sprite s && (s.name.StartsWith(tag + "_Jaw_") ||
                        AssetDatabase.GetAssetPath(s) == "Assets/Resources/Images/Enemy/enemy_16" + Ends[i] + ".png")), name + " head keys");
                Require(charge.Any(x => Frame(x.time) == 45 && x.value == null) &&
                        charge.Where(x => Frame(x.time) < 45).All(x => x.value && x.value.name.StartsWith(tag + "_Breath_Charge_")), name + " charge");
                var clip = Load<AnimationClip>(Root + "Animations/" + tag + ".anim");
                Require(machine.states.Any(x => x.state.name == tag && x.state.motion == clip), tag + " state");
                Require(Mathf.Approximately(original.length, clip.length) && !clip.isLooping &&
                        Mathf.Approximately(clip.frameRate, 60f), tag + " duration");
                var jet = Keys(clip, "");
                Require(jet.Length == 13, tag + " frame count");
                for (int k = 0; k < jet.Length; k++)
                    Require(Frame(jet[k].time) == 5 * k && jet[k].value &&
                            jet[k].value.name == tag + "_Breath_Jet_" + k.ToString("00"), tag + " jet " + k);
                Require(Events(clip).SequenceEqual(Events(original)), tag + " events");
            }
            return "DragonFace · 4형태, 브레스 4종, 112개 스프라이트와 발사 이벤트 일치";
        }

        internal static string Devil()
        {
            const string dir = "Assets/Animations/Enemy/enemy_06/";
            const string art = "Assets/NightCastle/DevilFace/Sprites/";
            var root = Load<GameObject>(Prefabs + "Enemy/DevilFace.prefab");
            var shot = Load<GameObject>(Prefabs + "Projectile/Projectile_Boomerang.prefab");
            var physics = shot.GetComponent<ProjectileController>();
            var original = shot.GetComponent<SpriteRenderer>();
            if (!original) original = shot.GetComponentInChildren<SpriteRenderer>(true);
            Require(physics && shot.GetComponent<Rigidbody2D>() && original &&
                    shot.GetComponentInChildren<Collider2D>(true), "Projectile_Boomerang 구성");
            Require(physics.initialSpeed > 0f && physics.decelerationDuration > 0f &&
                    physics.returnSpeed > 0f && physics.returnDelay >= 0f, "부메랑 이동 설정");
            var slots = root.GetComponent<EnemyController>().sprites;
            Require(slots != null && slots.Length == 6 && slots[4] == slots[3] && slots[5] == slots[3], "DevilFace.sprites");
            var main = Load<AnimatorController>(dir + "enemy_06.controller");
            // These two components are part of the optional package. Resolve them at
            // inspection time so the Hub can compile before install and after removal.
            var attack = AssetDatabase.LoadAllAssetsAtPath(dir + "enemy_06.controller")
                .FirstOrDefault(x => x && x.GetType().Name == "BehaviourDevilFaceAttack");
            Require(attack, "enemy_06.controller / BehaviourDevilFaceAttack");
            var timing = new SerializedObject(attack);
            var seconds = new float[4];
            var styles = new[] { "Crescent", "Shears", "Triskelion", "Saw" };
            string[] jaw = { "Set", "Draw", "Cock", "Lock", "Release", "Recover" };
            string[] phases = { "Out", "Turn", "Back" };
            for (int i = 0; i < 4; ++i)
            {
                string stem = "enemy_06" + Ends[i];
                string tag = "Devil_" + styles[i];
                var face = slots[i];
                Require(face && face.name == "Sprite" + Ends[i], stem + " sprite");
                var entry = face.GetComponent<EnemyCombat>().projectiles;
                Require(entry != null && entry.Length == 1 && entry[0].id == 0 && entry[0].prefab == shot, stem + " projectile");
                var fire = entry[0].muzzle;
                Require(fire != null && fire.Length == 1 && fire[0] && fire[0].parent == face.transform &&
                    fire[0].name == "FireNode" && fire[0].localPosition == new Vector3(0.7f, -0.3f, 0f), stem + " muzzle");
                var controller = face.GetComponent<Animator>().runtimeAnimatorController;
                foreach (string suffix in new[] { "_idle.anim", "_entry.anim", "_range.anim" })
                {
                    var clip = Load<AnimationClip>(dir + "enemy_06" + suffix);
                    var target = Load<AnimationClip>(dir + stem + suffix);
                    Require(main.animationClips.Contains(clip), clip.name);
                    if (i == 0) Require(controller == main, stem + " main");
                    else Require(controller is AnimatorOverrideController ov && ov[clip] == target, stem + suffix);
                }
                seconds[i] = timing.FindProperty("cooltime" + (i + 1)).floatValue;
                var view = face.GetComponent("DevilFaceAttackView") as MonoBehaviour;
                Require(view && view.enabled, stem + " / DevilFaceAttackView");
                var data = new SerializedObject(view);
                Require(data.FindProperty("blade").enumValueIndex == i, stem + " blade");
                Sheet("Assets/Resources/Images/Enemy/" + stem + ".png", 2, 32, 32);
                Sheet(art + tag + "_Jaw.png", 6, 32, 32);
                Sheet(art + tag + "_Blade.png", 72, 17, 17, true);
                Frames(data.FindProperty("poses"), new[] { stem + "_0", stem + "_1" }
                    .Concat(jaw.Select(x => tag + "_Jaw_" + x)).ToArray());
                Frames(data.FindProperty("flight"), phases.SelectMany(ph => Enumerable.Range(0, 24)
                    .Select(n => tag + "_Blade_" + ph + "_" + n.ToString("00"))).ToArray());
            }
            string size = original.sprite ? original.sprite.rect.size.ToString() : "콜라이더 기준";
            return "DevilFace · 4형태, 발사체 4종, 스프라이트 320개 연결 확인" +
                   "\n발사 대기(초) " + string.Join(" / ", seconds.Select(d => d.ToString("0.###"))) +
                   $"\n부메랑 {size} · 초속 {physics.initialSpeed} · 감속 {physics.decelerationDuration}s" +
                   $" · 정지 {physics.returnDelay}s · 회수 속도 {physics.returnSpeed} · 수명 {physics.lifeTime}s";
        }

        private static void Frames(SerializedProperty items, string[] expected)
        {
            Require(items != null && items.arraySize == expected.Length, "스프라이트 배열 길이");
            for (int n = 0; n < expected.Length; n++)
            {
                var sprite = items.GetArrayElementAtIndex(n).objectReferenceValue as Sprite;
                Require(sprite && sprite.name == expected[n], expected[n]);
            }
        }

        private static ObjectReferenceKeyframe[] Keys(AnimationClip clip, string path)
        {
            var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip)
                .Single(x => x.type == typeof(SpriteRenderer) && x.path == path && x.propertyName == "m_Sprite");
            return AnimationUtility.GetObjectReferenceCurve(clip, binding);
        }

        private static string[] Events(AnimationClip clip) =>
            AnimationUtility.GetAnimationEvents(clip).Select(x =>
                Frame(x.time) + "/" + x.functionName + "/" + x.stringParameter).ToArray();

        private static int Frame(float time) => Mathf.RoundToInt(time * 60f);

        private static void Sheet(string path, int count, int width, int height, bool center = false)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            Require(sprites.Length == count && sprites.All(s =>
                    s.rect.width == width && s.rect.height == height && s.pixelsPerUnit == 16f &&
                    s.pivot == new Vector2(center ? width / 2f : 0f, height / 2f) && s.texture.filterMode == FilterMode.Point), path);
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Require(asset != null, path);
            return asset;
        }

        private static void Require(bool pass, string description)
        {
            if (!pass) throw new InvalidOperationException(description);
        }
    }
}
#endif
