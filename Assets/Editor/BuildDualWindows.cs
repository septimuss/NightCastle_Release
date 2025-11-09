#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildDualWindows
{
    // === 필요시 수정 ===
    const string STEAM_DEFINE = "STEAMWORKS";
    const string STEAM_PLUGIN_REL_PATH = "Assets/com.rlabrecque.steamworks.net/Plugins/steam_api.dll";
    const string STEAM_APPID_SOURCE = "../steam_appid.txt"; // 프로젝트 루트 기준 상대경로 예시
    const string OUTPUT_DIR = "../Builds";                   // 빌드 출력 루트
    const string STEAM_FOLDER = "NightCastle_Win64_Steam";
    const string NOSTEAM_FOLDER = "NightCastle_Win64_NoSteam";
    const string EXECUTABLE_NAME = "NightCastle.exe";

    [MenuItem("Build/Build Windows x64 (Steam + NoSteam)")]
    public static void BuildAll()
    {
        // 공통 빌드 옵션
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var target = BuildTarget.StandaloneWindows64;
        var group = BuildTargetGroup.Standalone;

        // 1) Steam 빌드
        ToggleSteamDefine(group, enable: true);
        ToggleSteamPlugin(enable: true);
        var steamOut = Path.GetFullPath(Path.Combine(OUTPUT_DIR, STEAM_FOLDER));
        EnsureEmptyDir(steamOut);
        var steamReport = BuildPlayer(scenes, Path.Combine(steamOut, EXECUTABLE_NAME), target);
        if (steamReport.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Steam build failed.");
            return;
        }
        // steam_appid.txt 복사 (있을 때만)
        TryCopySteamAppId(steamOut);

        // 2) No-Steam 빌드
        ToggleSteamDefine(group, enable: false);
        ToggleSteamPlugin(enable: false);
        var noSteamOut = Path.GetFullPath(Path.Combine(OUTPUT_DIR, NOSTEAM_FOLDER));
        EnsureEmptyDir(noSteamOut);
        var noSteamReport = BuildPlayer(scenes, Path.Combine(noSteamOut, EXECUTABLE_NAME), target);
        if (noSteamReport.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("No-Steam build failed.");
            return;
        }

        Debug.Log($"Done.\nSteam: {steamOut}\nNo-Steam: {noSteamOut}");
    }

    static BuildReport BuildPlayer(string[] scenes, string exePath, BuildTarget target)
    {
        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            target = target,
            locationPathName = exePath,
            options = BuildOptions.None
        };
        return BuildPipeline.BuildPlayer(opts);
    }

    static void ToggleSteamDefine(BuildTargetGroup group, bool enable)
    {
        var symbols = PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
        var list = symbols.Split(';').Where(s => !string.IsNullOrEmpty(s)).ToList();
        var has = list.Contains(STEAM_DEFINE);

        if (enable && !has) list.Add(STEAM_DEFINE);
        if (!enable && has) list.RemoveAll(s => s == STEAM_DEFINE);

        var joined = string.Join(";", list);
        PlayerSettings.SetScriptingDefineSymbolsForGroup(group, joined);
        Debug.Log($"[DefineSymbols:{group}] => {joined}");
    }

    static void ToggleSteamPlugin(bool enable)
    {
        var importer = AssetImporter.GetAtPath(STEAM_PLUGIN_REL_PATH) as PluginImporter;
        if (importer == null)
        {
            Debug.LogWarning($"PluginImporter not found: {STEAM_PLUGIN_REL_PATH}");
            return;
        }
        // Windows 전용 플러그인 가정: AnyPlatform 꺼두고 Windows 포함만 토글
        importer.SetCompatibleWithAnyPlatform(false);
        importer.SetCompatibleWithEditor(enable);             // 에디터에서 필요하면 true
        importer.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, enable);
        importer.SaveAndReimport();
        Debug.Log($"[Plugin:{Path.GetFileName(STEAM_PLUGIN_REL_PATH)}] Include in Win64 = {enable}");
    }

    static void TryCopySteamAppId(string buildDir)
    {
        var src = Path.GetFullPath(STEAM_APPID_SOURCE);
        if (!File.Exists(src))
        {
            Debug.LogWarning($"steam_appid.txt not found at: {src} (skip copy)");
            return;
        }
        var dst = Path.Combine(buildDir, "steam_appid.txt");
        File.Copy(src, dst, overwrite: true);
        Debug.Log($"Copied steam_appid.txt -> {dst}");
    }

    static void EnsureEmptyDir(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, true);
        Directory.CreateDirectory(path);
    }
}
#endif
