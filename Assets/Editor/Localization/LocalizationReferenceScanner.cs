#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using NightCastle.Tooling;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightCastle.Editor.Localization
{
    public static class LocalizationReferenceScanner
    {
        private const string MenuPath = "Tools/Localization/Phase 0 - Scan Silver Font References";
        private const string SilverFontGuid = "468fb1cb60ac98247808a58cf5b1ee0d";
        private const string TmpSettingsAssetPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string OutputRelativeDir = "Docs/Localization";
        private const string CsvFileName = "Silver_References.csv";
        private const string SummaryFileName = "Silver_Materials_Summary.md";
        private const int ExpectedDosGothicSdfCount = 57;

        private static readonly string[] SplitSilverFontPrefixes =
        {
            "Silver_Latin",
            "Silver_JP",
            "Silver_KR",
            "Silver_CHT",
            "Silver_CHS",
            "Silver_LangNames"
        };

        private static readonly HashSet<string> ScannedRawGuidExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".unity",
            ".prefab",
            ".mat",
            ".asset",
            ".controller",
            ".anim"
        };

        private static readonly string[] InspectedTmpKeywords =
        {
            "OUTLINE_ON",
            "UNDERLAY_ON",
            "UNDERLAY_INNER",
            "GLOW_ON",
            "BEVEL_ON",
            "MASK_HARD",
            "MASK_SOFT"
        };

        private sealed class ReferenceRow
        {
            public string AssetType;
            public string AssetPath;
            public string HierarchyPath;
            public string ComponentType;
            public string FontName;
            public string MaterialName;
            public bool IsDefaultMaterial;
            public bool IsInactive;
        }

        private sealed class MaterialSummaryInfo
        {
            public Material Material;
            public string MaterialName;
            public string AssetPath;
            public string ShaderName;
            public bool IsDefaultMaterial;
            public string DiscoveryReason;
            public string EnabledKeywords;
            public string SuggestedStyleKey;
            public int UsageCount;
            public int PrefabUsageCount;
            public int SceneUsageCount;
        }

        private sealed class ResidualReferenceHit
        {
            public string Category;
            public string RelativePath;
            public int LineNumber;
            public string Detail;
        }

        private sealed class TmpSettingsSnapshot
        {
            public bool AssetFound;
            public string DefaultFontName;
            public string DefaultFontPath;
            public string DefaultFontGuid;
            public bool IsDefaultFontSilver;
            public readonly List<string> FallbackFonts = new List<string>();
        }

        [NCCommand("loc.scan", "Localization", "Silver 참조 스캔", NCTab.Routine, NCAction.Report,
            "프리팹과 씬 등에서 기존 폰트 참조를 찾고 CSV와 요약 문서를 작성합니다.", 50, Legacy = MenuPath, CleanScenes = true)]
        public static void ScanSilverFontReferences()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[LocalizationReferenceScanner] Play Mode에서는 실행할 수 없습니다. Edit Mode에서 다시 실행하세요.");
                return;
            }

            if (HasAnyDirtyOpenScene())
            {
                const string dirtyMsg =
                    "현재 열려 있는 씬에 저장되지 않은 변경 사항이 있습니다.\n" +
                    "읽기 전용 스캐너는 씬을 자동 저장하거나 수정하지 않으므로, 변경 사항을 먼저 저장 또는 되돌린 뒤 다시 실행해 주세요.";
                EditorUtility.DisplayDialog("Phase 0 - Silver Font Reference Scanner", dirtyMsg, "확인");
                Debug.LogError("[LocalizationReferenceScanner] " + dirtyMsg.Replace("\n", " "));
                return;
            }

            string silverFontPath = AssetDatabase.GUIDToAssetPath(SilverFontGuid);
            TMP_FontAsset silverFont = !string.IsNullOrEmpty(silverFontPath)
                ? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(silverFontPath)
                : null;

            List<string> scanWarnings = new List<string>();
            if (string.IsNullOrEmpty(silverFontPath))
            {
                silverFontPath = "(Not Found / Removed)";
                scanWarnings.Add($"GUID '{SilverFontGuid}'에 해당하는 Silver.asset을 찾지 못했습니다 (삭제된 경우 정상 — 원시 GUID 및 스크립트 잔여 참조 검사는 계속 진행).");
            }
            else if (silverFont == null)
            {
                scanWarnings.Add($"'{silverFontPath}'에서 TMP_FontAsset 로드 실패 — 원시 GUID 및 스크립트 잔여 참조 검사는 계속 진행합니다.");
            }

            TmpSettingsSnapshot tmpSettingsSnapshot = InspectTmpSettings(silverFont);
            HashSet<Texture> silverAtlasTextures = silverFont != null
                ? CollectSilverAtlasTextures(silverFont)
                : new HashSet<Texture>();
            Dictionary<Material, MaterialSummaryInfo> silverMaterials = silverFont != null
                ? DiscoverSilverMaterials(silverFont, silverFontPath, silverAtlasTextures)
                : new Dictionary<Material, MaterialSummaryInfo>();

            List<string> prefabPaths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !string.IsNullOrEmpty(p) && p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();

            List<string> scenePaths = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !string.IsNullOrEmpty(p) && p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();

            List<ReferenceRow> rows = new List<ReferenceRow>();
            Dictionary<string, int> otherFontUsageCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            int totalTmpComponentsScanned = 0;

            SceneSetup[] originalSceneSetup = EditorSceneManager.GetSceneManagerSetup();

            try
            {
                // 1. Scan all prefabs (read-only)
                for (int i = 0; i < prefabPaths.Count; i++)
                {
                    string prefabPath = prefabPaths[i];
                    float progress = prefabPaths.Count > 0 ? (float)i / Math.Max(1, prefabPaths.Count + scenePaths.Count) : 0f;
                    EditorUtility.DisplayProgressBar(
                        "Phase 0/4 - Scanning Silver References",
                        $"Prefab ({i + 1}/{prefabPaths.Count}): {prefabPath}",
                        progress);

                    ScanPrefab(
                        prefabPath,
                        silverFont,
                        tmpSettingsSnapshot.IsDefaultFontSilver,
                        silverMaterials,
                        rows,
                        otherFontUsageCounts,
                        scanWarnings,
                        ref totalTmpComponentsScanned);
                }

                // 2. Scan all scenes (read-only, no save)
                for (int i = 0; i < scenePaths.Count; i++)
                {
                    string scenePath = scenePaths[i];
                    float progress = (float)(prefabPaths.Count + i) / Math.Max(1, prefabPaths.Count + scenePaths.Count);
                    EditorUtility.DisplayProgressBar(
                        "Phase 0/4 - Scanning Silver References",
                        $"Scene ({i + 1}/{scenePaths.Count}): {scenePath}",
                        progress);

                    ScanScene(
                        scenePath,
                        silverFont,
                        tmpSettingsSnapshot.IsDefaultFontSilver,
                        silverMaterials,
                        rows,
                        otherFontUsageCounts,
                        scanWarnings,
                        ref totalTmpComponentsScanned);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                RestoreOriginalSceneSetup(originalSceneSetup);
            }

            // 3. Scan serialized assets for raw legacy Silver GUID & Assets/Scripts/ for legacy Silver hardcoding
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            List<ResidualReferenceHit> rawGuidHits = ScanRawGuidReferences(projectRoot, silverFontPath);
            List<ResidualReferenceHit> runtimeScriptHits = ScanRuntimeScriptsForLegacySilver(projectRoot);

            // Write outputs outside Assets/ (Docs/Localization/)
            string outputDir = Path.Combine(projectRoot, OutputRelativeDir.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(outputDir);

            string csvOutputPath = Path.Combine(outputDir, CsvFileName);
            string summaryOutputPath = Path.Combine(outputDir, SummaryFileName);

            WriteReferencesCsv(csvOutputPath, rows);
            WriteMaterialsSummaryMarkdown(
                summaryOutputPath,
                silverFont,
                silverFontPath,
                tmpSettingsSnapshot,
                silverMaterials,
                rows,
                otherFontUsageCounts,
                rawGuidHits,
                runtimeScriptHits,
                prefabPaths.Count,
                scenePaths.Count,
                totalTmpComponentsScanned,
                scanWarnings);

            int dosGothicCount = otherFontUsageCounts.TryGetValue("DOSGothic SDF", out int dg) ? dg : 0;
            bool isOutsideResources = silverFont == null ||
                                      silverFontPath.IndexOf("/Resources/", StringComparison.OrdinalIgnoreCase) < 0;
            bool phase4ZeroRefPass =
                rows.Count == 0 &&
                rawGuidHits.Count == 0 &&
                runtimeScriptHits.Count == 0 &&
                !tmpSettingsSnapshot.IsDefaultFontSilver &&
                isOutsideResources &&
                dosGothicCount == ExpectedDosGothicSdfCount;

            string logMsg =
                $"[LocalizationReferenceScanner] 스캔 완료 (읽기 전용).\n" +
                $"- Silver.asset: {silverFontPath} (Resources 외부 격리: {(isOutsideResources ? "YES" : "NO")})\n" +
                $"- TMP Settings 기본 폰트: {tmpSettingsSnapshot.DefaultFontName} (Silver 여부: {(tmpSettingsSnapshot.IsDefaultFontSilver ? "Yes" : "No")})\n" +
                $"- 스캔 범위: Prefab {prefabPaths.Count}개, Scene {scenePaths.Count}개, 전체 TMP_Text {totalTmpComponentsScanned}개\n" +
                $"- 레거시 Silver 참조: TMP_Text {rows.Count}건 / 원시 GUID {rawGuidHits.Count}건 / 런타임 스크립트 {runtimeScriptHits.Count}건\n" +
                $"- DOSGothic SDF 보존: {dosGothicCount}건 (기준 {ExpectedDosGothicSdfCount}건)\n" +
                $"- Phase 4 레거시 참조 0건 게이트: {(phase4ZeroRefPass ? "PASS" : "CHECK REQUIRED")}\n" +
                $"- 출력 CSV: {csvOutputPath}\n" +
                $"- 출력 요약: {summaryOutputPath}";

            if (phase4ZeroRefPass)
            {
                Debug.Log(logMsg);
            }
            else
            {
                Debug.LogWarning(logMsg);
            }
        }

        private static bool HasAnyDirtyOpenScene()
        {
            int loadedCount = SceneManager.sceneCount;
            for (int i = 0; i < loadedCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.IsValid() && scene.isDirty)
                {
                    return true;
                }
            }

            return false;
        }

        private static void RestoreOriginalSceneSetup(SceneSetup[] originalSetup)
        {
            try
            {
                if (originalSetup != null && originalSetup.Length > 0 && originalSetup.All(s => s != null && !string.IsNullOrEmpty(s.path)))
                {
                    EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
                }
                else
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LocalizationReferenceScanner] 원래 씬 구성 복구 중 경고 발생: {ex.Message}");
            }
        }

        private static TmpSettingsSnapshot InspectTmpSettings(TMP_FontAsset silverFont)
        {
            TmpSettingsSnapshot snapshot = new TmpSettingsSnapshot();
            TMP_Settings settingsAsset = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsAssetPath);

            if (settingsAsset != null)
            {
                snapshot.AssetFound = true;
                using (SerializedObject serializedSettings = new SerializedObject(settingsAsset))
                {
                    SerializedProperty defaultFontProp = serializedSettings.FindProperty("m_defaultFontAsset");
                    TMP_FontAsset defaultFont = defaultFontProp != null
                        ? defaultFontProp.objectReferenceValue as TMP_FontAsset
                        : null;

                    PopulateDefaultFontSnapshot(snapshot, defaultFont, silverFont);

                    SerializedProperty fallbacksProp = serializedSettings.FindProperty("m_fallbackFontAssets");
                    if (fallbacksProp != null && fallbacksProp.isArray)
                    {
                        for (int i = 0; i < fallbacksProp.arraySize; i++)
                        {
                            SerializedProperty elem = fallbacksProp.GetArrayElementAtIndex(i);
                            TMP_FontAsset fbFont = elem != null ? elem.objectReferenceValue as TMP_FontAsset : null;
                            snapshot.FallbackFonts.Add(FormatFontAssetDescriptor(fbFont));
                        }
                    }
                }

                return snapshot;
            }

            // Fallback to runtime TMP_Settings static access if asset path differs
            TMP_FontAsset staticDefault = TMP_Settings.defaultFontAsset;
            PopulateDefaultFontSnapshot(snapshot, staticDefault, silverFont);
            if (TMP_Settings.fallbackFontAssets != null)
            {
                for (int i = 0; i < TMP_Settings.fallbackFontAssets.Count; i++)
                {
                    snapshot.FallbackFonts.Add(FormatFontAssetDescriptor(TMP_Settings.fallbackFontAssets[i]));
                }
            }

            return snapshot;
        }

        private static void PopulateDefaultFontSnapshot(TmpSettingsSnapshot snapshot, TMP_FontAsset defaultFont, TMP_FontAsset silverFont)
        {
            if (defaultFont == null)
            {
                snapshot.DefaultFontName = "(None)";
                snapshot.DefaultFontPath = "(None)";
                snapshot.DefaultFontGuid = "(None)";
                snapshot.IsDefaultFontSilver = false;
                return;
            }

            string path = AssetDatabase.GetAssetPath(defaultFont);
            string guid = string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path);
            snapshot.DefaultFontName = defaultFont.name;
            snapshot.DefaultFontPath = string.IsNullOrEmpty(path) ? "(Unknown)" : path;
            snapshot.DefaultFontGuid = string.IsNullOrEmpty(guid) ? "(Unknown)" : guid;
            snapshot.IsDefaultFontSilver = defaultFont == silverFont ||
                                           string.Equals(guid, SilverFontGuid, StringComparison.OrdinalIgnoreCase);
        }

        private static string FormatFontAssetDescriptor(TMP_FontAsset font)
        {
            if (font == null)
            {
                return "(Missing / Null)";
            }

            string path = AssetDatabase.GetAssetPath(font);
            return string.IsNullOrEmpty(path) ? font.name : $"{font.name} (`{path}`)";
        }

        private static HashSet<Texture> CollectSilverAtlasTextures(TMP_FontAsset silverFont)
        {
            HashSet<Texture> textures = new HashSet<Texture>();

            if (silverFont.atlasTexture != null)
            {
                textures.Add(silverFont.atlasTexture);
            }

            if (silverFont.atlasTextures != null)
            {
                for (int i = 0; i < silverFont.atlasTextures.Length; i++)
                {
                    if (silverFont.atlasTextures[i] != null)
                    {
                        textures.Add(silverFont.atlasTextures[i]);
                    }
                }
            }

            if (silverFont.material != null && silverFont.material.HasProperty("_MainTex"))
            {
                Texture matMainTex = silverFont.material.GetTexture("_MainTex");
                if (matMainTex != null)
                {
                    textures.Add(matMainTex);
                }
            }

            return textures;
        }

        private static Dictionary<Material, MaterialSummaryInfo> DiscoverSilverMaterials(
            TMP_FontAsset silverFont,
            string silverFontPath,
            HashSet<Texture> silverAtlasTextures)
        {
            Dictionary<Material, MaterialSummaryInfo> materials = new Dictionary<Material, MaterialSummaryInfo>();

            if (silverFont.material != null)
            {
                materials[silverFont.material] = CreateMaterialSummaryInfo(
                    silverFont.material,
                    silverFontPath + " (Sub-Asset)",
                    isDefaultMaterial: true,
                    discoveryReason: "Silver.asset 기본 내장 머티리얼");
            }

            string[] materialGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
            for (int i = 0; i < materialGuids.Length; i++)
            {
                string matPath = AssetDatabase.GUIDToAssetPath(materialGuids[i]);
                if (string.IsNullOrEmpty(matPath) || !matPath.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null || materials.ContainsKey(mat))
                {
                    continue;
                }

                bool matchesAtlas = mat.HasProperty("_MainTex") &&
                                    mat.GetTexture("_MainTex") != null &&
                                    silverAtlasTextures.Contains(mat.GetTexture("_MainTex"));

                string fileName = Path.GetFileNameWithoutExtension(matPath);
                bool isSplitFontName = IsSplitSilverFontName(mat.name) || IsSplitSilverFontName(fileName);
                bool matchesName = !isSplitFontName &&
                                   ((!string.IsNullOrEmpty(mat.name) && mat.name.IndexOf("Silver", StringComparison.OrdinalIgnoreCase) >= 0) ||
                                    (!string.IsNullOrEmpty(fileName) && fileName.IndexOf("Silver", StringComparison.OrdinalIgnoreCase) >= 0));

                if (!matchesAtlas && !matchesName)
                {
                    continue;
                }

                string reason;
                if (matchesAtlas && matchesName)
                {
                    reason = "_MainTex 아틀라스 일치 + 이름 'Silver' 포함";
                }
                else if (matchesAtlas)
                {
                    reason = "_MainTex 아틀라스 일치";
                }
                else
                {
                    reason = "이름에 'Silver' 포함";
                }

                materials[mat] = CreateMaterialSummaryInfo(
                    mat,
                    matPath,
                    isDefaultMaterial: false,
                    discoveryReason: reason);
            }

            return materials;
        }

        private static MaterialSummaryInfo CreateMaterialSummaryInfo(
            Material mat,
            string assetPath,
            bool isDefaultMaterial,
            string discoveryReason)
        {
            string matName = mat != null ? mat.name : "(Null)";
            string shaderName = (mat != null && mat.shader != null) ? mat.shader.name : "(None)";
            string enabledKeywords = CollectEnabledTmpKeywords(mat);
            string suggestedStyleKey = SuggestStyleKey(mat, isDefaultMaterial);

            return new MaterialSummaryInfo
            {
                Material = mat,
                MaterialName = matName,
                AssetPath = assetPath,
                ShaderName = shaderName,
                IsDefaultMaterial = isDefaultMaterial,
                DiscoveryReason = discoveryReason,
                EnabledKeywords = enabledKeywords,
                SuggestedStyleKey = suggestedStyleKey,
                UsageCount = 0,
                PrefabUsageCount = 0,
                SceneUsageCount = 0
            };
        }

        private static string CollectEnabledTmpKeywords(Material mat)
        {
            if (mat == null)
            {
                return "-";
            }

            List<string> active = new List<string>();
            for (int i = 0; i < InspectedTmpKeywords.Length; i++)
            {
                if (mat.IsKeywordEnabled(InspectedTmpKeywords[i]))
                {
                    active.Add(InspectedTmpKeywords[i]);
                }
            }

            return active.Count > 0 ? string.Join(", ", active) : "(None)";
        }

        private static string SuggestStyleKey(Material mat, bool isDefaultMaterial)
        {
            if (isDefaultMaterial)
            {
                return string.Empty;
            }

            if (mat == null)
            {
                return "Custom";
            }

            string raw = mat.name ?? string.Empty;

            // Remove leading "Silver" token
            int silverIndex = raw.IndexOf("Silver", StringComparison.OrdinalIgnoreCase);
            if (silverIndex >= 0)
            {
                raw = raw.Remove(silverIndex, "Silver".Length);
            }

            // Tokenize and filter boilerplate words
            string[] tokens = raw.Split(new[] { ' ', '-', '_', '.', '/', '\\', '(', ')' }, StringSplitOptions.RemoveEmptyEntries);
            List<string> meaningful = new List<string>();
            for (int i = 0; i < tokens.Length; i++)
            {
                string t = tokens[i];
                if (string.Equals(t, "SDF", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(t, "Material", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(t, "Preset", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(t, "Font", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string cleaned = CleanIdentifierToken(t);
                if (!string.IsNullOrEmpty(cleaned))
                {
                    meaningful.Add(cleaned);
                }
            }

            if (meaningful.Count > 0)
            {
                string joined = string.Concat(meaningful);
                if (string.Equals(joined, "DropShadow", StringComparison.OrdinalIgnoreCase))
                {
                    return "Shadow";
                }
                return joined;
            }

            // Derive from TMP shader keywords when material name has no style suffix
            List<string> fromKeywords = new List<string>();
            if (mat.IsKeywordEnabled("OUTLINE_ON")) fromKeywords.Add("Outline");
            if (mat.IsKeywordEnabled("UNDERLAY_ON") || mat.IsKeywordEnabled("UNDERLAY_INNER")) fromKeywords.Add("Shadow");
            if (mat.IsKeywordEnabled("GLOW_ON")) fromKeywords.Add("Glow");
            if (mat.IsKeywordEnabled("BEVEL_ON")) fromKeywords.Add("Bevel");

            return fromKeywords.Count > 0 ? string.Concat(fromKeywords) : "Custom";
        }

        private static string CleanIdentifierToken(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                return string.Empty;
            }

            StringBuilder sb = new StringBuilder(token.Length);
            for (int i = 0; i < token.Length; i++)
            {
                char c = token[i];
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(sb.Length == 0 ? char.ToUpperInvariant(c) : c);
                }
            }

            return sb.ToString();
        }

        private static void ScanPrefab(
            string prefabPath,
            TMP_FontAsset silverFont,
            bool isDefaultFontSilver,
            Dictionary<Material, MaterialSummaryInfo> silverMaterials,
            List<ReferenceRow> rows,
            Dictionary<string, int> otherFontUsageCounts,
            List<string> scanWarnings,
            ref int totalTmpComponentsScanned)
        {
            GameObject prefabRoot = null;
            try
            {
                prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                if (prefabRoot == null)
                {
                    scanWarnings.Add($"Prefab 로드 실패(null): `{prefabPath}`");
                    return;
                }

                TMP_Text[] tmpComponents = prefabRoot.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < tmpComponents.Length; i++)
                {
                    InspectTmpComponent(
                        tmpComponents[i],
                        assetType: "Prefab",
                        assetPath: prefabPath,
                        silverFont: silverFont,
                        isDefaultFontSilver: isDefaultFontSilver,
                        silverMaterials: silverMaterials,
                        rows: rows,
                        otherFontUsageCounts: otherFontUsageCounts,
                        ref totalTmpComponentsScanned);
                }
            }
            catch (Exception ex)
            {
                scanWarnings.Add($"Prefab 스캔 예외 (`{prefabPath}`): {ex.Message}");
            }
            finally
            {
                if (prefabRoot != null)
                {
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
                }
            }
        }

        private static void ScanScene(
            string scenePath,
            TMP_FontAsset silverFont,
            bool isDefaultFontSilver,
            Dictionary<Material, MaterialSummaryInfo> silverMaterials,
            List<ReferenceRow> rows,
            Dictionary<string, int> otherFontUsageCounts,
            List<string> scanWarnings,
            ref int totalTmpComponentsScanned)
        {
            try
            {
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                if (!scene.IsValid())
                {
                    scanWarnings.Add($"Scene 열기 실패(Invalid): `{scenePath}`");
                    return;
                }

                GameObject[] roots = scene.GetRootGameObjects();
                for (int r = 0; r < roots.Length; r++)
                {
                    if (roots[r] == null)
                    {
                        continue;
                    }

                    TMP_Text[] tmpComponents = roots[r].GetComponentsInChildren<TMP_Text>(true);
                    for (int i = 0; i < tmpComponents.Length; i++)
                    {
                        InspectTmpComponent(
                            tmpComponents[i],
                            assetType: "Scene",
                            assetPath: scenePath,
                            silverFont: silverFont,
                            isDefaultFontSilver: isDefaultFontSilver,
                            silverMaterials: silverMaterials,
                            rows: rows,
                            otherFontUsageCounts: otherFontUsageCounts,
                            ref totalTmpComponentsScanned);
                    }
                }
            }
            catch (Exception ex)
            {
                scanWarnings.Add($"Scene 스캔 예외 (`{scenePath}`): {ex.Message}");
            }
        }

        private static void InspectTmpComponent(
            TMP_Text tmp,
            string assetType,
            string assetPath,
            TMP_FontAsset silverFont,
            bool isDefaultFontSilver,
            Dictionary<Material, MaterialSummaryInfo> silverMaterials,
            List<ReferenceRow> rows,
            Dictionary<string, int> otherFontUsageCounts,
            ref int totalTmpComponentsScanned)
        {
            if (tmp == null)
            {
                return;
            }

            totalTmpComponentsScanned++;

            TMP_FontAsset assignedFont = tmp.font;
            Material assignedSharedMaterial = tmp.fontSharedMaterial;

            bool isExplicitSilverFont = silverFont != null && assignedFont == silverFont;
            bool isImplicitSilverFont = assignedFont == null && isDefaultFontSilver;
            bool isSilverMaterial = assignedSharedMaterial != null && silverMaterials.ContainsKey(assignedSharedMaterial);

            if (!isExplicitSilverFont && !isImplicitSilverFont && !isSilverMaterial)
            {
                string otherFontName = assignedFont != null ? assignedFont.name : "(Null)";
                if (!otherFontUsageCounts.TryGetValue(otherFontName, out int count))
                {
                    count = 0;
                }
                otherFontUsageCounts[otherFontName] = count + 1;
                return;
            }

            TMP_FontAsset effectiveFont = assignedFont != null ? assignedFont : (isImplicitSilverFont ? silverFont : null);
            Material silverDefaultMaterial = silverFont != null ? silverFont.material : null;
            Material defaultFontMaterial = effectiveFont != null ? effectiveFont.material : silverDefaultMaterial;
            Material effectiveMaterial = assignedSharedMaterial != null ? assignedSharedMaterial : defaultFontMaterial;

            bool isDefaultMaterial = assignedSharedMaterial == null ||
                                     (defaultFontMaterial != null && assignedSharedMaterial == defaultFontMaterial) ||
                                     (silverDefaultMaterial != null && assignedSharedMaterial == silverDefaultMaterial);

            if (effectiveMaterial != null)
            {
                if (!silverMaterials.TryGetValue(effectiveMaterial, out MaterialSummaryInfo matInfo))
                {
                    string matAssetPath = AssetDatabase.GetAssetPath(effectiveMaterial);
                    if (string.IsNullOrEmpty(matAssetPath))
                    {
                        matAssetPath = "(Embedded / Unresolved)";
                    }

                    matInfo = CreateMaterialSummaryInfo(
                        effectiveMaterial,
                        matAssetPath,
                        isDefaultMaterial,
                        discoveryReason: "TMP_Text 컴포넌트 참조에서 발견");
                    silverMaterials[effectiveMaterial] = matInfo;
                }

                matInfo.UsageCount++;
                if (string.Equals(assetType, "Prefab", StringComparison.Ordinal))
                {
                    matInfo.PrefabUsageCount++;
                }
                else
                {
                    matInfo.SceneUsageCount++;
                }
            }

            string fontName;
            if (assignedFont != null)
            {
                fontName = assignedFont.name;
            }
            else if (isImplicitSilverFont)
            {
                string defaultName = silverFont != null ? silverFont.name : "Silver";
                fontName = $"{defaultName} (Default via TMP Settings)";
            }
            else
            {
                fontName = "(Null)";
            }

            string materialName = effectiveMaterial != null ? effectiveMaterial.name : "(Null)";

            rows.Add(new ReferenceRow
            {
                AssetType = assetType,
                AssetPath = assetPath,
                HierarchyPath = BuildHierarchyPath(tmp.transform),
                ComponentType = tmp.GetType().Name,
                FontName = fontName,
                MaterialName = materialName,
                IsDefaultMaterial = isDefaultMaterial,
                IsInactive = IsInactiveInHierarchy(tmp.transform)
            });
        }

        private static string BuildHierarchyPath(Transform target)
        {
            if (target == null)
            {
                return string.Empty;
            }

            Stack<string> segments = new Stack<string>();
            Transform current = target;
            while (current != null)
            {
                segments.Push(current.name);
                current = current.parent;
            }

            return string.Join("/", segments);
        }

        private static bool IsInactiveInHierarchy(Transform target)
        {
            Transform current = target;
            while (current != null)
            {
                if (!current.gameObject.activeSelf)
                {
                    return true;
                }
                current = current.parent;
            }

            return false;
        }

        private static void WriteReferencesCsv(string csvPath, List<ReferenceRow> rows)
        {
            StringBuilder sb = new StringBuilder(Math.Max(1024, rows.Count * 128));
            sb.AppendLine("AssetType,AssetPath,HierarchyPath,ComponentType,FontName,MaterialName,IsDefaultMaterial,IsInactive");

            for (int i = 0; i < rows.Count; i++)
            {
                ReferenceRow row = rows[i];
                sb.Append(EscapeCsv(row.AssetType)).Append(',')
                  .Append(EscapeCsv(row.AssetPath)).Append(',')
                  .Append(EscapeCsv(row.HierarchyPath)).Append(',')
                  .Append(EscapeCsv(row.ComponentType)).Append(',')
                  .Append(EscapeCsv(row.FontName)).Append(',')
                  .Append(EscapeCsv(row.MaterialName)).Append(',')
                  .Append(row.IsDefaultMaterial ? "true" : "false").Append(',')
                  .Append(row.IsInactive ? "true" : "false")
                  .AppendLine();
            }

            File.WriteAllText(csvPath, sb.ToString(), new UTF8Encoding(false));
        }

        private static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            bool needsQuotes = value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0;
            if (!needsQuotes)
            {
                return value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static bool IsSplitSilverFontName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            for (int i = 0; i < SplitSilverFontPrefixes.Length; i++)
            {
                if (name.IndexOf(SplitSilverFontPrefixes[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static List<ResidualReferenceHit> ScanRawGuidReferences(string projectRoot, string silverFontAssetPath)
        {
            List<ResidualReferenceHit> hits = new List<ResidualReferenceHit>();
            string assetsFullDir = Path.Combine(projectRoot, "Assets");
            if (!Directory.Exists(assetsFullDir))
            {
                return hits;
            }

            string normalizedSilverPath = !string.IsNullOrEmpty(silverFontAssetPath)
                ? silverFontAssetPath.Replace('\\', '/')
                : string.Empty;

            string[] allFiles = Directory.GetFiles(assetsFullDir, "*.*", SearchOption.AllDirectories)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            for (int i = 0; i < allFiles.Length; i++)
            {
                string fullPath = allFiles[i];
                string ext = Path.GetExtension(fullPath);
                if (!ScannedRawGuidExtensions.Contains(ext))
                {
                    continue;
                }

                string relPath = fullPath.Substring(projectRoot.Length + 1).Replace('\\', '/');
                if (!string.IsNullOrEmpty(normalizedSilverPath) &&
                    string.Equals(relPath, normalizedSilverPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string content;
                try
                {
                    content = File.ReadAllText(fullPath, Encoding.UTF8);
                }
                catch
                {
                    continue;
                }

                if (content.IndexOf(SilverFontGuid, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                string category = ClassifyAssetCategory(relPath, ext);
                string[] lines = content.Split('\n');
                int matchCount = 0;
                int firstLine = 0;
                string firstLinePreview = string.Empty;

                for (int l = 0; l < lines.Length; l++)
                {
                    if (lines[l].IndexOf(SilverFontGuid, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        matchCount++;
                        if (firstLine == 0)
                        {
                            firstLine = l + 1;
                            firstLinePreview = lines[l].Trim();
                            if (firstLinePreview.Length > 100)
                            {
                                firstLinePreview = firstLinePreview.Substring(0, 100) + "...";
                            }
                        }
                    }
                }

                hits.Add(new ResidualReferenceHit
                {
                    Category = category,
                    RelativePath = relPath,
                    LineNumber = firstLine,
                    Detail = $"GUID {matchCount}회 출현 (최초 L{firstLine}: `{firstLinePreview}`)"
                });
            }

            return hits;
        }

        private static string ClassifyAssetCategory(string relPath, string ext)
        {
            if (string.Equals(relPath, TmpSettingsAssetPath, StringComparison.OrdinalIgnoreCase))
            {
                return "TMP Settings";
            }

            if (string.Equals(ext, ".unity", StringComparison.OrdinalIgnoreCase)) return "Scene";
            if (string.Equals(ext, ".prefab", StringComparison.OrdinalIgnoreCase)) return "Prefab";
            if (string.Equals(ext, ".mat", StringComparison.OrdinalIgnoreCase)) return "Material";
            return "Asset";
        }

        private static List<ResidualReferenceHit> ScanRuntimeScriptsForLegacySilver(string projectRoot)
        {
            List<ResidualReferenceHit> hits = new List<ResidualReferenceHit>();
            string scriptsFullDir = Path.Combine(projectRoot, "Assets", "Scripts");
            if (!Directory.Exists(scriptsFullDir))
            {
                return hits;
            }

            string[] scriptFiles = Directory.GetFiles(scriptsFullDir, "*.cs", SearchOption.AllDirectories)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            for (int i = 0; i < scriptFiles.Length; i++)
            {
                string fullPath = scriptFiles[i];
                string relPath = fullPath.Substring(projectRoot.Length + 1).Replace('\\', '/');
                string[] lines;
                try
                {
                    lines = File.ReadAllLines(fullPath, Encoding.UTF8);
                }
                catch
                {
                    continue;
                }

                for (int l = 0; l < lines.Length; l++)
                {
                    string line = lines[l];
                    bool hasGuid = line.IndexOf(SilverFontGuid, StringComparison.OrdinalIgnoreCase) >= 0;
                    bool hasLegacySilverToken = !hasGuid && ContainsLegacySilverToken(line);

                    if (hasGuid || hasLegacySilverToken)
                    {
                        string trimmed = line.Trim();
                        if (trimmed.Length > 100)
                        {
                            trimmed = trimmed.Substring(0, 100) + "...";
                        }

                        hits.Add(new ResidualReferenceHit
                        {
                            Category = "RuntimeScript",
                            RelativePath = relPath,
                            LineNumber = l + 1,
                            Detail = hasGuid
                                ? $"레거시 GUID 참조: `{trimmed}`"
                                : $"레거시 'Silver' 참조 의심: `{trimmed}`"
                        });
                    }
                }
            }

            return hits;
        }

        private static bool ContainsLegacySilverToken(string line)
        {
            if (string.IsNullOrEmpty(line) || line.IndexOf("Silver", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            // 분할 폰트 키(Silver_Latin, Silver_JP, Silver_KR, Silver_CHT, Silver_CHS, Silver_LangNames)는 정상 참조이므로 제외
            string masked = line;
            for (int i = 0; i < SplitSilverFontPrefixes.Length; i++)
            {
                masked = ReplaceCaseInsensitive(masked, SplitSilverFontPrefixes[i], string.Empty);
            }

            return masked.IndexOf("Silver", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string ReplaceCaseInsensitive(string source, string oldValue, string newValue)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(oldValue))
            {
                return source;
            }

            StringBuilder sb = new StringBuilder(source.Length);
            int pos = 0;
            while (pos < source.Length)
            {
                int idx = source.IndexOf(oldValue, pos, StringComparison.OrdinalIgnoreCase);
                if (idx < 0)
                {
                    sb.Append(source, pos, source.Length - pos);
                    break;
                }

                sb.Append(source, pos, idx - pos);
                sb.Append(newValue);
                pos = idx + oldValue.Length;
            }

            return sb.ToString();
        }

        private static void WriteMaterialsSummaryMarkdown(
            string summaryPath,
            TMP_FontAsset silverFont,
            string silverFontPath,
            TmpSettingsSnapshot tmpSettings,
            Dictionary<Material, MaterialSummaryInfo> silverMaterials,
            List<ReferenceRow> rows,
            Dictionary<string, int> otherFontUsageCounts,
            List<ResidualReferenceHit> rawGuidHits,
            List<ResidualReferenceHit> runtimeScriptHits,
            int prefabCount,
            int sceneCount,
            int totalTmpComponentsScanned,
            List<string> scanWarnings)
        {
            int prefabRefCount = rows.Count(r => string.Equals(r.AssetType, "Prefab", StringComparison.Ordinal));
            int sceneRefCount = rows.Count(r => string.Equals(r.AssetType, "Scene", StringComparison.Ordinal));
            int inactiveRefCount = rows.Count(r => r.IsInactive);
            int dosGothicCount = otherFontUsageCounts.TryGetValue("DOSGothic SDF", out int dg) ? dg : 0;
            bool isOutsideResources = silverFont == null ||
                                      silverFontPath.IndexOf("/Resources/", StringComparison.OrdinalIgnoreCase) < 0;
            bool phase4ZeroRefPass =
                rows.Count == 0 &&
                rawGuidHits.Count == 0 &&
                runtimeScriptHits.Count == 0 &&
                !tmpSettings.IsDefaultFontSilver &&
                isOutsideResources &&
                dosGothicCount == ExpectedDosGothicSdfCount;

            List<MaterialSummaryInfo> orderedMaterials = silverMaterials.Values
                .OrderByDescending(m => m.IsDefaultMaterial)
                .ThenByDescending(m => m.UsageCount)
                .ThenBy(m => m.MaterialName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            StringBuilder sb = new StringBuilder(4096);
            sb.AppendLine("# Phase 0/4: Silver Font & Materials Summary");
            sb.AppendLine();
            sb.AppendLine($"> 생성 시각: `{DateTime.Now:yyyy-MM-dd HH:mm:ss}`  ");
            sb.AppendLine($"> 스캔 도구: `Tools/Night Castle/Tool Hub → Localization → Silver 참조 스캔` (Read-Only)");
            sb.AppendLine();

            sb.AppendLine("## 0. Phase 4 레거시 `Silver.asset` 참조 0건 게이트 점검");
            sb.AppendLine();
            sb.AppendLine("| 검증 항목 | 현재 값 | 목표 기준 | 판정 |");
            sb.AppendLine("|---|---|---|---|");
            sb.AppendLine($"| **`TMP_Text` 레거시 Silver 참조** | `{rows.Count}`건 | `0`건 | **{(rows.Count == 0 ? "PASS" : "FAIL")}** |");
            sb.AppendLine($"| **에셋 원시 GUID(`{SilverFontGuid}`) 잔여 참조** | `{rawGuidHits.Count}`개 파일 | `0`건 (Scene/Prefab/Material/TMP Settings 포함) | **{(rawGuidHits.Count == 0 ? "PASS" : "FAIL")}** |");
            sb.AppendLine($"| **런타임 스크립트(`Assets/Scripts/`) 레거시 Silver 참조** | `{runtimeScriptHits.Count}`건 | `0`건 | **{(runtimeScriptHits.Count == 0 ? "PASS" : "FAIL")}** |");
            sb.AppendLine($"| **`TMP Settings.asset` 기본 폰트** | `{tmpSettings.DefaultFontName}` | `Silver_Latin` (Silver 아님) | **{(!tmpSettings.IsDefaultFontSilver ? "PASS" : "FAIL")}** |");
            sb.AppendLine($"| **레거시 `Silver.asset` 위치** | `{silverFontPath}` | `Resources/` 외부 격리 (`Assets/Localization/Archive/` 등) | **{(isOutsideResources ? "PASS" : "FAIL")}** |");
            sb.AppendLine($"| **`DOSGothic SDF` 보존 건수** | `{dosGothicCount}`건 | `{ExpectedDosGothicSdfCount}`건 유지 | **{(dosGothicCount == ExpectedDosGothicSdfCount ? "PASS" : "CHECK")}** |");
            sb.AppendLine($"| **Phase 4 종합 판정** | **{(phase4ZeroRefPass ? "ALL PASS" : "PENDING")}** | 전 항목 PASS | **{(phase4ZeroRefPass ? "PASS" : "FAIL")}** |");
            sb.AppendLine();

            sb.AppendLine("## 1. 조사 대상 및 스캔 개요");
            sb.AppendLine();
            sb.AppendLine($"- **Silver.asset 경로**: `{silverFontPath}` (GUID: `{SilverFontGuid}`)");
            sb.AppendLine($"- **Silver.asset 기본 머티리얼**: `{(silverFont != null && silverFont.material != null ? silverFont.material.name : "(None)")}`");
            sb.AppendLine($"- **스캔 범위**: Prefab `{prefabCount}`개, Scene `{sceneCount}`개 (비활성 오브젝트 및 중첩 프리팹 포함)");
            sb.AppendLine($"- **전체 `TMP_Text` 컴포넌트 수**: `{totalTmpComponentsScanned}`개");
            sb.AppendLine($"- **Silver 참조 `TMP_Text` 총계**: `{rows.Count}`개 (Prefab `{prefabRefCount}`개 / Scene `{sceneRefCount}`개 / 비활성 `{inactiveRefCount}`개)");
            sb.AppendLine($"- **상세 CSV**: `Docs/Localization/{CsvFileName}`");
            sb.AppendLine();

            sb.AppendLine("## 2. TMP Settings 현황 (`Assets/TextMesh Pro/Resources/TMP Settings.asset`)");
            sb.AppendLine();
            sb.AppendLine($"- **에셋 로드 여부**: `{(tmpSettings.AssetFound ? "Found" : "Fallback to TMP_Settings.instance")}`");
            sb.AppendLine($"- **기본 폰트 (`m_defaultFontAsset`)**: `{tmpSettings.DefaultFontName}` (`{tmpSettings.DefaultFontPath}`, GUID: `{tmpSettings.DefaultFontGuid}`, Silver 여부: `{(tmpSettings.IsDefaultFontSilver ? "Yes" : "No")}`)");
            if (tmpSettings.FallbackFonts.Count == 0)
            {
                sb.AppendLine("- **전역 폴백 폰트 (`m_fallbackFontAssets`)**: `(없음 — 0개)`");
            }
            else
            {
                sb.AppendLine($"- **전역 폴백 폰트 (`m_fallbackFontAssets`)** ({tmpSettings.FallbackFonts.Count}개):");
                for (int i = 0; i < tmpSettings.FallbackFonts.Count; i++)
                {
                    sb.AppendLine($"  {i + 1}. {tmpSettings.FallbackFonts[i]}");
                }
            }
            sb.AppendLine();

            sb.AppendLine("## 3. 발견된 고유 Silver 머티리얼 목록 및 Phase 3 `{StyleKey}` 제안");
            sb.AppendLine();
            sb.AppendLine("| Material Name | Asset Path | Shader Name | Active TMP Keywords | Default? | Total Uses (Prefab / Scene) | Discovery Reason | Suggested `{StyleKey}` |");
            sb.AppendLine("|---|---|---|---|---|---:|---|---|");

            for (int i = 0; i < orderedMaterials.Count; i++)
            {
                MaterialSummaryInfo info = orderedMaterials[i];
                string styleKeyCell = string.IsNullOrEmpty(info.SuggestedStyleKey)
                    ? "`\"\"` (기본)"
                    : $"`\"{EscapeMarkdownCell(info.SuggestedStyleKey)}\"`";

                sb.Append("| `").Append(EscapeMarkdownCell(info.MaterialName)).Append("` ")
                  .Append("| `").Append(EscapeMarkdownCell(info.AssetPath)).Append("` ")
                  .Append("| `").Append(EscapeMarkdownCell(info.ShaderName)).Append("` ")
                  .Append("| ").Append(EscapeMarkdownCell(info.EnabledKeywords)).Append(' ')
                  .Append("| ").Append(info.IsDefaultMaterial ? "Yes" : "No").Append(' ')
                  .Append("| ").Append(info.UsageCount).Append(" (").Append(info.PrefabUsageCount).Append(" / ").Append(info.SceneUsageCount).Append(") ")
                  .Append("| ").Append(EscapeMarkdownCell(info.DiscoveryReason)).Append(' ')
                  .Append("| ").Append(styleKeyCell).Append(" |")
                  .AppendLine();
            }

            sb.AppendLine();
            sb.AppendLine("## 4. 참고: 비-Silver 폰트 사용 `TMP_Text` 분포");
            sb.AppendLine();
            if (otherFontUsageCounts.Count == 0)
            {
                sb.AppendLine("- 없음 (스캔된 모든 `TMP_Text`가 `Silver.asset` 또는 Silver 머티리얼을 참조함)");
            }
            else
            {
                sb.AppendLine("| Font Name | `TMP_Text` Count |");
                sb.AppendLine("|---|---:|");
                foreach (KeyValuePair<string, int> kvp in otherFontUsageCounts.OrderByDescending(k => k.Value).ThenBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
                {
                    sb.Append("| `").Append(EscapeMarkdownCell(kvp.Key)).Append("` | ").Append(kvp.Value).Append(" |").AppendLine();
                }
            }

            sb.AppendLine();
            sb.AppendLine($"## 5. 원시 GUID(`{SilverFontGuid}`) 및 런타임 스크립트 잔여 참조 ({rawGuidHits.Count + runtimeScriptHits.Count}건)");
            sb.AppendLine();
            if (rawGuidHits.Count == 0 && runtimeScriptHits.Count == 0)
            {
                sb.AppendLine("- 없음 (씬, 프리팹, 머티리얼, `TMP Settings.asset`, 런타임 스크립트 어디에도 레거시 `Silver.asset` 참조 없음)");
            }
            else
            {
                sb.AppendLine("| # | Category | Path | Line | Details |");
                sb.AppendLine("|---:|---|---|---:|---|");
                int idx = 0;
                foreach (ResidualReferenceHit hit in rawGuidHits.Concat(runtimeScriptHits))
                {
                    idx++;
                    sb.Append("| ").Append(idx)
                      .Append(" | `").Append(EscapeMarkdownCell(hit.Category)).Append("` | `")
                      .Append(EscapeMarkdownCell(hit.RelativePath)).Append("` | ")
                      .Append(hit.LineNumber)
                      .Append(" | ").Append(EscapeMarkdownCell(hit.Detail)).Append(" |")
                      .AppendLine();
                }
            }

            if (scanWarnings.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("## 6. 스캔 중 경고");
                sb.AppendLine();
                for (int i = 0; i < scanWarnings.Count; i++)
                {
                    sb.Append("- ").AppendLine(scanWarnings[i]);
                }
            }

            File.WriteAllText(summaryPath, sb.ToString(), new UTF8Encoding(false));
        }

        private static string EscapeMarkdownCell(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
        }
    }
}
#endif
