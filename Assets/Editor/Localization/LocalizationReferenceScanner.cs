#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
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

        private sealed class TmpSettingsSnapshot
        {
            public bool AssetFound;
            public string DefaultFontName;
            public string DefaultFontPath;
            public string DefaultFontGuid;
            public bool IsDefaultFontSilver;
            public readonly List<string> FallbackFonts = new List<string>();
        }

        [MenuItem(MenuPath)]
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
            if (string.IsNullOrEmpty(silverFontPath))
            {
                Debug.LogError($"[LocalizationReferenceScanner] GUID '{SilverFontGuid}'에 해당하는 Silver.asset 경로를 찾을 수 없습니다.");
                return;
            }

            TMP_FontAsset silverFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(silverFontPath);
            if (silverFont == null)
            {
                Debug.LogError($"[LocalizationReferenceScanner] '{silverFontPath}'에서 TMP_FontAsset을 로드하지 못했습니다. git lfs pull 상태를 확인하세요.");
                return;
            }

            TmpSettingsSnapshot tmpSettingsSnapshot = InspectTmpSettings(silverFont);
            HashSet<Texture> silverAtlasTextures = CollectSilverAtlasTextures(silverFont);
            Dictionary<Material, MaterialSummaryInfo> silverMaterials = DiscoverSilverMaterials(silverFont, silverFontPath, silverAtlasTextures);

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
            List<string> scanWarnings = new List<string>();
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
                        "Phase 0 - Scanning Silver References",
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
                        "Phase 0 - Scanning Silver References",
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

            // Write outputs outside Assets/ (Docs/Localization/)
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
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
                prefabPaths.Count,
                scenePaths.Count,
                totalTmpComponentsScanned,
                scanWarnings);

            Debug.Log(
                $"[LocalizationReferenceScanner] 스캔 완료 (읽기 전용).\n" +
                $"- Silver.asset: {silverFontPath}\n" +
                $"- 스캔 범위: Prefab {prefabPaths.Count}개, Scene {scenePaths.Count}개, 전체 TMP_Text {totalTmpComponentsScanned}개\n" +
                $"- Silver 참조 기록: {rows.Count}건, 고유 Silver 머티리얼: {silverMaterials.Count}종\n" +
                $"- 출력 CSV: {csvOutputPath}\n" +
                $"- 출력 요약: {summaryOutputPath}");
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
                bool matchesName = (!string.IsNullOrEmpty(mat.name) && mat.name.IndexOf("Silver", StringComparison.OrdinalIgnoreCase) >= 0) ||
                                   (!string.IsNullOrEmpty(fileName) && fileName.IndexOf("Silver", StringComparison.OrdinalIgnoreCase) >= 0);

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

            bool isExplicitSilverFont = assignedFont == silverFont;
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
            Material defaultFontMaterial = effectiveFont != null ? effectiveFont.material : silverFont.material;
            Material effectiveMaterial = assignedSharedMaterial != null ? assignedSharedMaterial : defaultFontMaterial;

            bool isDefaultMaterial = assignedSharedMaterial == null ||
                                     (defaultFontMaterial != null && assignedSharedMaterial == defaultFontMaterial) ||
                                     (silverFont.material != null && assignedSharedMaterial == silverFont.material);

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
                fontName = $"{silverFont.name} (Default via TMP Settings)";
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

        private static void WriteMaterialsSummaryMarkdown(
            string summaryPath,
            TMP_FontAsset silverFont,
            string silverFontPath,
            TmpSettingsSnapshot tmpSettings,
            Dictionary<Material, MaterialSummaryInfo> silverMaterials,
            List<ReferenceRow> rows,
            Dictionary<string, int> otherFontUsageCounts,
            int prefabCount,
            int sceneCount,
            int totalTmpComponentsScanned,
            List<string> scanWarnings)
        {
            int prefabRefCount = rows.Count(r => string.Equals(r.AssetType, "Prefab", StringComparison.Ordinal));
            int sceneRefCount = rows.Count(r => string.Equals(r.AssetType, "Scene", StringComparison.Ordinal));
            int inactiveRefCount = rows.Count(r => r.IsInactive);

            List<MaterialSummaryInfo> orderedMaterials = silverMaterials.Values
                .OrderByDescending(m => m.IsDefaultMaterial)
                .ThenByDescending(m => m.UsageCount)
                .ThenBy(m => m.MaterialName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            StringBuilder sb = new StringBuilder(4096);
            sb.AppendLine("# Phase 0: Silver Font & Materials Summary");
            sb.AppendLine();
            sb.AppendLine($"> 생성 시각: `{DateTime.Now:yyyy-MM-dd HH:mm:ss}`  ");
            sb.AppendLine($"> 스캔 도구: `{MenuPath}` (Read-Only)");
            sb.AppendLine();

            sb.AppendLine("## 1. 조사 대상 및 스캔 개요");
            sb.AppendLine();
            sb.AppendLine($"- **Silver.asset 경로**: `{silverFontPath}` (GUID: `{SilverFontGuid}`)");
            sb.AppendLine($"- **Silver.asset 기본 머티리얼**: `{(silverFont.material != null ? silverFont.material.name : "(None)")}`");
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
            sb.AppendLine("> **Phase 3 확인 포인트**: 위 표의 `Suggested {StyleKey}`를 검토·확정한 뒤, 언어별 폰트 프리셋 네이밍(`Silver_{Lang}_{StyleKey}` 등)의 기준으로 사용한다.");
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

            if (scanWarnings.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("## 5. 스캔 중 경고");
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
