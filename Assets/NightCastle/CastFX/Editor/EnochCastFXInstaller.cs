using System;
using System.IO;
using System.Linq;
using UnityEditor;
using NightCastle.Tooling;
using UnityEditor.Animations;
using UnityEngine;

namespace NightCastle.CastVisuals.Editor
{
    // Editor-only. No runtime components, player state edits or changes to shared clips.
    public static class EnochCastFXInstaller
    {
        const string Root = "Assets/NightCastle/CastFX";
        const string Output = Root + "/Generated";
        const string Menu = "Tools/Night Castle/Enoch Cast FX/";
        const int Count = 60;
        const float Rate = 60f;
        static readonly string[] Names = { "Fx_Cast", "FX_CastEnd" };
        static string Prefab(string name) => "Assets/Resources/Prefabs/Fx/" + name + ".prefab";
        static string ClipPath(string name) => Output + "/" + name + ".anim";
        static string ControllerPath(string name) => Output + "/" + name + ".controller";

        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("[Enoch Cast FX] " + message);
        }

        static Sprite[] Frames(string name)
        {
            string path = Root + "/Sprites/" + name + ".png";
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(x => x.name, StringComparer.Ordinal).ToArray();
            Require(sprites.Length == Count, path + " needs its supplied .meta (60 sprites).");
            for (int i = 0; i < Count; ++i)
            {
                var sprite = sprites[i];
                Require(sprite.name == name + "_" + i.ToString("00") &&
                        sprite.rect == new Rect(i % 10 * 48, (5 - i / 10) * 48, 48, 48) &&
                        sprite.pivot == new Vector2(24, 8) && sprite.pixelsPerUnit == 16,
                    "Invalid slice " + sprite.name + " in " + path);
            }
            return sprites;
        }

        // Resolve the actual renderer relative to the FX Animator, including child renderers.
        static string Inspect(GameObject root, out Animator animator, out SpriteRenderer sr, out SerializedObject fx)
        {
            Require(root != null, "Missing prefab or Git LFS object. Pull the original prefabs first.");
            var animators = root.GetComponentsInChildren<Animator>(true);
            var renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            Require(animators.Length <= 1 && renderers.Length == 1, root.name + " needs one SpriteRenderer and at most one Animator.");
            animator = animators.SingleOrDefault();
            sr = renderers[0];
            Transform start = animator == null ? root.transform : animator.transform;
            Require(sr.transform == start || sr.transform.IsChildOf(start), "Renderer outside the FX Animator.");
            var controller = root.GetComponents<MonoBehaviour>().FirstOrDefault(x => x != null && x.GetType().Name == "FXController");
            Require(controller != null, root.name + " has no root FXController.");
            fx = new SerializedObject(controller);
            Require(fx.FindProperty("lifeTime")?.propertyType == SerializedPropertyType.Float, "Missing FXController.lifeTime");
            return AnimationUtility.CalculateTransformPath(sr.transform, start);
        }

        static AnimationClip BuildClip(string name, Sprite[] frames, string path, bool loop)
        {
            string file = ClipPath(name);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(file);
            if (clip == null)
            {
                Require(!File.Exists(file), "Invalid existing clip " + file);
                clip = new AnimationClip { name = name };
                AssetDatabase.CreateAsset(clip, file);
            }
            clip.ClearCurves();
            clip.frameRate = Rate;
            clip.wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
            var binding = EditorCurveBinding.PPtrCurve(path, typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[Count];
            for (int i = 0; i < Count; ++i)
                keys[i] = new ObjectReferenceKeyframe { time = i / Rate, value = frames[i] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.startTime = 0f;
            settings.stopTime = Count / Rate;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssetIfDirty(clip);
            return clip;
        }

        static AnimatorController BuildController(string name, AnimationClip clip)
        {
            string file = ControllerPath(name);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(file);
            if (controller == null)
            {
                Require(!File.Exists(file), "Invalid existing controller " + file);
                controller = AnimatorController.CreateAnimatorControllerAtPath(file);
            }
            Require(controller != null && controller.layers.Length == 1, "Unexpected generated controller " + file);
            var machine = controller.layers[0].stateMachine;
            Require(machine.states.Length <= 1 && machine.anyStateTransitions.Length == 0,
                "Unexpected transitions in " + file);
            var state = machine.states.Length == 0 ? machine.AddState(name) : machine.states[0].state;
            Require(state.transitions.Length == 0, "Unexpected transition in " + file);
            state.motion = clip;
            state.speed = 1f;
            state.cycleOffset = 0f;
            machine.defaultState = state;
            EditorUtility.SetDirty(state);
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
            return controller;
        }

        static void ValidateClip(AnimationClip clip, Sprite[] frames, string path, bool loop)
        {
            Require(clip != null && Mathf.Abs(clip.frameRate - Rate) < .001f &&
                Mathf.Abs(clip.length - 1f) < .001f && AnimationUtility.GetAnimationClipSettings(clip).loopTime == loop,
                "Check clip duration (1 s), sample rate and Loop Time.");
            var curves = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            Require(curves.Length == 1 && curves[0].type == typeof(SpriteRenderer) && curves[0].path == path &&
                    curves[0].propertyName == "m_Sprite", "Unexpected sprite binding " + clip.name);
            var keys = AnimationUtility.GetObjectReferenceCurve(clip, curves[0]);
            Require(keys.Length == Count, clip.name + " must contain 60 keys.");
            for (int i = 0; i < Count; i++)
                Require(keys[i].value == frames[i] && Mathf.Abs(keys[i].time - i / Rate) < .0001f,
                    clip.name + " key " + i);
        }

        [NCCommand("cast.apply", "FX · Cast", "캐스팅 애니메이션 재생성", NCTab.Routine, NCAction.Change,
            "두 시트에서 클립과 컨트롤러를 생성하고 FX_Cast 및 FX_CastEnd 프리팹을 갱신합니다.", 10, Legacy = Menu + "Apply")]
        public static void Apply()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play Mode first.");
            string backup = "Library/NightCastleCastFX/" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(backup);
            foreach (var name in Names)
            {
                string file = Prefab(name);
                Frames(name);
                Inspect(AssetDatabase.LoadAssetAtPath<GameObject>(file), out _, out _, out _);
                File.Copy(file, Path.Combine(backup, Path.GetFileName(file)));
            }
            if (!AssetDatabase.IsValidFolder(Output))
                AssetDatabase.CreateFolder(Root, "Generated");
            var controllers = new AnimatorController[2];
            for (int i = 0; i < Names.Length; i++)
            {
                string name = Names[i];
                var frames = Frames(name);
                string path = Inspect(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab(name)), out _, out _, out _);
                var clip = BuildClip(name, frames, path, i == 0);
                ValidateClip(clip, frames, path, i == 0);
                controllers[i] = BuildController(name, clip);
            }
            try
            {
                for (int i = 0; i < Names.Length; i++)
                {
                    string name = Names[i], file = Prefab(name);
                    var root = PrefabUtility.LoadPrefabContents(file);
                    try
                    {
                        Inspect(root, out var animator, out var sr, out var fx);
                        if (animator == null) animator = root.AddComponent<Animator>();
                        animator.enabled = true;
                        animator.runtimeAnimatorController = controllers[i];
                        animator.keepAnimatorStateOnDisable = false;
                        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        animator.updateMode = AnimatorUpdateMode.Normal;
                        sr.sprite = Frames(name)[0];
                        fx.FindProperty("lifeTime").floatValue = i == 0 ? 0f : Count / Rate;
                        fx.ApplyModifiedPropertiesWithoutUndo();
                        PrefabUtility.SaveAsPrefabAsset(root, file, out bool ok);
                        Require(ok, "Failed to save " + file);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                }
                Verify();
                Debug.Log("[Enoch Cast FX] Original prefabs saved in " + backup);
            }
            catch
            {
                foreach (var name in Names)
                {
                    string file = Prefab(name);
                    File.Copy(Path.Combine(backup, Path.GetFileName(file)), file, true);
                    AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceUpdate);
                }
                throw;
            }
        }

        [NCCommand("cast.verify", "FX · Cast", "캐스팅 FX 검증", NCTab.Routine, NCAction.Check,
            "60프레임 시트와 클립, 반복 설정, 컨트롤러, 프리팹 수명을 검사합니다.", 20, Legacy = Menu + "Verify")]
        public static void Verify()
        {
            for (int i = 0; i < Names.Length; i++)
            {
                string name = Names[i];
                var frames = Frames(name);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab(name));
                var path = Inspect(go, out var animator, out var sr, out var fx);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath(name));
                ValidateClip(clip, frames, path, i == 0);
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath(name));
                Require(animator != null && animator.runtimeAnimatorController == controller && controller != null &&
                        controller.layers[0].stateMachine.defaultState.motion == clip && sr.sprite == frames[0] &&
                        Mathf.Approximately(fx.FindProperty("lifeTime").floatValue, i == 0 ? 0f : 1f),
                        "Verify prefab, controller and lifetime for " + name);
            }
            Debug.Log("[Enoch Cast FX] OK. Fx_Cast loops. FX_CastEnd plays 60 keys once in 1 second.");
        }
    }
}
