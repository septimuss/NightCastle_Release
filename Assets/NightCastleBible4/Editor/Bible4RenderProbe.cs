using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightCastle.Bible4.Editor
{
    // A single, opt-in Play session. No camera, profile, scene or package asset is saved.
    [InitializeOnLoad]
    internal static class Bible4RenderProbe
    {
        const string Key="NightCastle.Bible4.SkipGamePostOnce";
        const string Menu="Tools/Night Castle/Test Next Play Without Game Post FX";
        const string Package="Packages/com.unity.render-pipelines.universal";
        static readonly List<UniversalAdditionalCameraData> changed=new();
        static readonly HashSet<int> seen=new();
        static int depth;

        static Bible4RenderProbe()
        {
            EditorApplication.playModeStateChanged+=PlayChanged;
            AssemblyReloadEvents.beforeAssemblyReload+=Restore;
            RenderPipelineManager.beginContextRendering+=Begin;
            RenderPipelineManager.endContextRendering+=End;
        }
        [MenuItem(Menu,true)]
        static bool CanArm()
        {
            UnityEditor.Menu.SetChecked(Menu,SessionState.GetBool(Key,false));
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }
        [MenuItem(Menu)]
        static void Arm()
        {
            bool enabled=!SessionState.GetBool(Key,false);
            SessionState.SetBool(Key,enabled);
            UnityEditor.Menu.SetChecked(Menu,enabled);
            ReportSource();
            Debug.Log(enabled ? "[Bible4] Next Play only: temporarily skip Game camera post-processing. Stop to restore." :
                                "[Bible4] Post-processing test cancelled.");
        }
        internal static void ReportSource()
        {
            try
            {
                var pkg=UnityEditor.PackageManager.PackageInfo.FindForAssetPath(Package+"/package.json");
                if (pkg==null) return;
                var path=Path.Combine(pkg.resolvedPath,"Runtime","Passes","PostProcessPassRenderGraph.cs");
                if (!File.Exists(path)) return;
                var source=File.ReadAllLines(path);
                const int reported=2569;
                if (source.Length<reported) return;
                Debug.Log($"[Bible4] Unity {Application.unityVersion}, URP {pkg.version}, local PostProcessPassRenderGraph.cs at reported line:\n"+
                    string.Join("\n",Array.ConvertAll(new[]{reported-1,reported,reported+1},
                        n=>n<=source.Length ? n+"  "+source[n-1].Trim() : "")));
            }
            catch (Exception ex) { Debug.LogWarning("[Bible4] URP source lookup skipped: "+ex.Message); }
        }
        static void PlayChanged(PlayModeStateChange state)
        {
            if (state==PlayModeStateChange.ExitingEditMode) seen.Clear();
            if (state!=PlayModeStateChange.ExitingPlayMode && state!=PlayModeStateChange.EnteredEditMode) return;
            Restore();
            if (!SessionState.GetBool(Key,false)) return;
            SessionState.EraseBool(Key);
            UnityEditor.Menu.SetChecked(Menu,false);
            Debug.Log($"[Bible4] Post-processing test ended. Game cameras bypassed: {seen.Count}. Normal settings restored.");
            seen.Clear();
        }
        static void Begin(ScriptableRenderContext context,List<Camera> cameras)
        {
            if (!Application.isPlaying || !SessionState.GetBool(Key,false)) return;
            ++depth;
            foreach (var cam in cameras)
            {
                if (!cam || cam.cameraType!=CameraType.Game || !cam.TryGetComponent(out UniversalAdditionalCameraData data)) continue;
                Skip(data);
            }
        }
        static void Skip(UniversalAdditionalCameraData data)
        {
            if (!data.renderPostProcessing) return;
            changed.Add(data);
            data.renderPostProcessing=false;
            if (seen.Add(data.GetInstanceID())) Debug.Log("[Bible4] Skipping post FX for "+data.name,data);
        }
        static void End(ScriptableRenderContext context,List<Camera> cameras)
        {
            if (depth>0 && --depth==0) Restore();
        }
        static void Restore()
        {
            foreach (var data in changed) if (data) data.renderPostProcessing=true;
            changed.Clear();
            depth=0;
        }
    }
}
