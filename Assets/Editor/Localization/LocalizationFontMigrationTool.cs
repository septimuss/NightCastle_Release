#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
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
    public static class LocalizationFontMigrationTool
    {
        private const string DryRunMenuPath = "Tools/Localization/4. Dry-Run Silver Font Migration";
        private const string PilotApplyMenuPath = "Tools/Localization/5. Apply Silver Font Migration (Pilot Only)";
        private const string AllApplyMenuPath = "Tools/Localization/6. Apply Silver Font Migration (All Project Assets)";


        private const string SilverFontGuid = "468fb1cb60ac98247808a58cf5b1ee0d";
        private const string TmpSettingsAssetPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string DryRunReportFileName = "Font_Migration_DryRun.md";
        private const string DefaultReplacementFontAssetPath = "Assets/Resources/Localization/Fonts/Silver_Latin.asset";
        private const string LangNamesReplacementFontAssetPath = "Assets/Resources/Localization/Fonts/Silver_LangNames.asset";

        private static readonly string[] PilotPrefabAssetPaths =
        {
            "Assets/Resources/Prefabs/UI/Option.prefab",
            "Assets/Resources/Prefabs/UI/Menu.prefab",
            "Assets/Resources/Prefabs/UI/DialogUI.prefab"
        };

        private static readonly string[] PilotSceneAssetPaths =
        {
            "Assets/Scenes/Title.unity"
        };

        private static readonly string[] ExpectedActiveFontKeys =
        {
            "Silver_Latin",
            "Silver_JP",
            "Silver_KR",
            "Silver_LangNames"
        };

        private enum MigrationMode
        {
            DryRunAll,
            ApplyPilotOnly,
            ApplyAll
        }

        private sealed class MigrationCandidate
        {
            public string AssetType;
            public string AssetPath;
            public string HierarchyPath;
            public string ComponentType;
            public string Ownership;
            public string SourcePrefabPath;
            public bool UseLanguageNamesFont;
            public string LanguageNamesReason;
            public string ActionTaken;
            public bool IsInactive;
        }

        private sealed class FontPlacementCheck
        {
            public string FontKey;
            public bool ExistsInResources;
            public bool ExistsInNonResourcesFonts;
        }

        private sealed class MigrationReport
        {
            public MigrationMode Mode;
            public string SilverFontPath;
            public int PrefabsScanned;
            public int ScenesScanned;
            public int TotalTmpComponentsScanned;
            public int AssetsModified;
            public int AddedCount;
            public int UpdatedCount;
            public int AlreadyConfiguredCount;
            public int DeferredToPrefabCount;
            public int FontsReplacedCount;
            public int MeshRendererMaterialsReplacedCount;
            public readonly List<MigrationCandidate> Candidates = new List<MigrationCandidate>();
            public readonly Dictionary<string, int> ExcludedFontCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            public readonly List<FontPlacementCheck> PilotFontChecks = new List<FontPlacementCheck>();
            public readonly List<string> ModifiedAssetPaths = new List<string>();
            public readonly List<string> Warnings = new List<string>();
        }

        [NCCommand("loc.dry", "Localization", "Silver 교체 사전 검사", NCTab.Routine, NCAction.Report,
            "씬과 프리팹을 저장하지 않고 전체 교체 대상 보고서를 작성합니다.", 60, Legacy = DryRunMenuPath, CleanScenes = true)]
        public static void DryRunSilverFontMigration()
        {
            ExecuteMigration(MigrationMode.DryRunAll);
        }

        [NCCommand("loc.pilot", "Localization", "Silver 시범 교체", NCTab.Maintenance, NCAction.Change,
            "시범 대상 프리팹과 씬에 폰트 교체를 적용합니다. 사전 검사 결과를 먼저 확인하세요.", 10, Legacy = PilotApplyMenuPath)]
        public static void ApplyPilotSilverFontMigration()
        {
            string message =
                "파일럿 대표 에셋 4종에 LocalizedFont를 부착합니다:\n" +
                "- Assets/Resources/Prefabs/UI/Option.prefab\n" +
                "- Assets/Resources/Prefabs/UI/Menu.prefab\n" +
                "- Assets/Resources/Prefabs/UI/DialogUI.prefab\n" +
                "- Assets/Scenes/Title.unity\n\n" +
                "• Silver.asset(GUID 468fb1cb60ac98247808a58cf5b1ee0d) 참조 TMP_Text만 대상으로 하며 DOSGothic SDF는 제외합니다.\n" +
                "• OptionManager.languageDropdown(Caption/Item) 및 currentLan은 useLanguageNamesFont = true로 자동 설정됩니다.\n" +
                "• 이미 동일 설정인 에셋은 저장하지 않습니다.";

            if (!EditorUtility.DisplayDialog("Phase 3 - Pilot Silver Font Migration", message, "적용", "취소"))
            {
                return;
            }

            ExecuteMigration(MigrationMode.ApplyPilotOnly);
        }

        [NCCommand("loc.all", "Localization", "Silver 전체 교체", NCTab.Maintenance, NCAction.Change,
            "프로젝트 대상 프리팹과 씬의 폰트 참조를 일괄 변경하고 저장합니다.", 20, Legacy = AllApplyMenuPath)]
        public static void ApplyAllSilverFontMigration()
        {
            string message =
                "프로젝트 전체 Prefab 및 Scene의 Silver.asset 참조 TMP_Text에 대해 Phase 4 전체 마이그레이션을 실행합니다.\n\n" +
                "• 모든 Silver 참조 TMP_Text에 LocalizedFont를 부착(또는 유지)합니다.\n" +
                "• 직렬화된 m_fontAsset / m_sharedMaterial 및 3D TextMeshPro의 MeshRenderer 머티리얼을\n" +
                "  Silver_Latin(일반) / Silver_LangNames(언어 드롭다운·표시)로 교체해 레거시 Silver.asset 참조를 0건으로 정리합니다.\n" +
                "• DOSGothic SDF(57건) 및 TMP_SpriteAsset(font_image 등)은 절대 변경하지 않습니다.\n\n" +
                "계속 진행하시겠습니까?";

            if (!EditorUtility.DisplayDialog("Phase 4 - All Project Silver Font Migration", message, "전체 적용", "취소"))
            {
                return;
            }

            ExecuteMigration(MigrationMode.ApplyAll);
        }

        private static void ExecuteMigration(MigrationMode mode)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[LocalizationFontMigrationTool] Play Mode에서는 실행할 수 없습니다. Edit Mode에서 다시 실행하세요.");
                return;
            }

            if (HasAnyDirtyOpenScene())
            {
                const string dirtyMsg =
                    "현재 열려 있는 씬에 저장되지 않은 변경 사항이 있습니다.\n" +
                    "변경 사항을 먼저 저장하거나 되돌린 뒤 다시 실행해 주세요.";
                EditorUtility.DisplayDialog("Localization Font Migration", dirtyMsg, "확인");
                Debug.LogError("[LocalizationFontMigrationTool] " + dirtyMsg.Replace("\n", " "));
                return;
            }

            string silverFontPath = AssetDatabase.GUIDToAssetPath(SilverFontGuid);
            if (string.IsNullOrEmpty(silverFontPath))
            {
                Debug.LogError($"[LocalizationFontMigrationTool] GUID '{SilverFontGuid}'에 해당하는 Silver.asset 경로를 찾을 수 없습니다.");
                return;
            }

            TMP_FontAsset silverFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(silverFontPath);
            if (silverFont == null)
            {
                Debug.LogError($"[LocalizationFontMigrationTool] '{silverFontPath}'에서 Silver.asset을 로드하지 못했습니다.");
                return;
            }

            TMP_FontAsset defaultReplacementFont = null;
            TMP_FontAsset langNamesReplacementFont = null;
            bool replaceSerializedSilverReferences = mode == MigrationMode.ApplyAll;

            if (replaceSerializedSilverReferences)
            {
                defaultReplacementFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DefaultReplacementFontAssetPath);
                langNamesReplacementFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LangNamesReplacementFontAssetPath);

                if (defaultReplacementFont == null || langNamesReplacementFont == null)
                {
                    Debug.LogError(
                        $"[LocalizationFontMigrationTool] Phase 4 전체 마이그레이션에 필요한 교체 폰트를 찾지 못했습니다.\n" +
                        $"- Silver_Latin ({DefaultReplacementFontAssetPath}): {(defaultReplacementFont != null ? "OK" : "MISSING")}\n" +
                        $"- Silver_LangNames ({LangNamesReplacementFontAssetPath}): {(langNamesReplacementFont != null ? "OK" : "MISSING")}");
                    return;
                }
            }

            bool isDefaultFontSilver = IsTmpSettingsDefaultFontSilver(silverFont);
            HashSet<Texture> silverAtlasTextures = CollectSilverAtlasTextures(silverFont);
            HashSet<Material> silverMaterials = CollectSilverMaterials(silverFont, silverAtlasTextures);

            List<string> targetPrefabPaths;
            List<string> targetScenePaths;

            if (mode == MigrationMode.ApplyPilotOnly)
            {
                targetPrefabPaths = PilotPrefabAssetPaths
                    .Where(p => !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(p)))
                    .ToList();
                targetScenePaths = PilotSceneAssetPaths
                    .Where(p => !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(p)))
                    .ToList();

                foreach (string p in PilotPrefabAssetPaths.Concat(PilotSceneAssetPaths))
                {
                    if (string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(p)))
                    {
                        Debug.LogWarning($"[LocalizationFontMigrationTool] 파일럿 대상 에셋을 찾을 수 없습니다: '{p}'");
                    }
                }
            }
            else
            {
                targetPrefabPaths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => !string.IsNullOrEmpty(p) && p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                targetScenePaths = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => !string.IsNullOrEmpty(p) && p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            MigrationReport report = new MigrationReport
            {
                Mode = mode,
                SilverFontPath = silverFontPath,
                PrefabsScanned = targetPrefabPaths.Count,
                ScenesScanned = targetScenePaths.Count
            };

            CheckPilotFontPlacement(report);

            bool applyChanges = mode != MigrationMode.DryRunAll;
            HashSet<string> targetPrefabSet = new HashSet<string>(targetPrefabPaths, StringComparer.OrdinalIgnoreCase);
            HashSet<string> processedPrefabSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            SceneSetup[] originalSceneSetup = EditorSceneManager.GetSceneManagerSetup();
            int totalAssets = Math.Max(1, targetPrefabPaths.Count + targetScenePaths.Count);

            try
            {
                // 1단계: Prefab을 Scene보다 먼저 처리하여 Scene 내 PrefabInstance에 자동 상속되도록 보장
                for (int i = 0; i < targetPrefabPaths.Count; i++)
                {
                    string prefabPath = targetPrefabPaths[i];
                    EditorUtility.DisplayProgressBar(
                        $"Localization Font Migration ({mode})",
                        $"Prefab ({i + 1}/{targetPrefabPaths.Count}): {prefabPath}",
                        (float)i / totalAssets);

                    ProcessPrefab(
                        prefabPath,
                        silverFont,
                        defaultReplacementFont,
                        langNamesReplacementFont,
                        replaceSerializedSilverReferences,
                        isDefaultFontSilver,
                        silverMaterials,
                        applyChanges,
                        targetPrefabSet,
                        processedPrefabSet,
                        report);

                    if (applyChanges)
                    {
                        processedPrefabSet.Add(prefabPath);
                    }
                }

                // Prefab 저장이 있었으면 Scene 열기 전에 AssetDatabase를 동기화
                if (applyChanges && report.AssetsModified > 0)
                {
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                }

                // 2단계: Scene 처리
                for (int i = 0; i < targetScenePaths.Count; i++)
                {
                    string scenePath = targetScenePaths[i];
                    EditorUtility.DisplayProgressBar(
                        $"Localization Font Migration ({mode})",
                        $"Scene ({i + 1}/{targetScenePaths.Count}): {scenePath}",
                        (float)(targetPrefabPaths.Count + i) / totalAssets);

                    ProcessScene(
                        scenePath,
                        silverFont,
                        defaultReplacementFont,
                        langNamesReplacementFont,
                        replaceSerializedSilverReferences,
                        isDefaultFontSilver,
                        silverMaterials,
                        applyChanges,
                        targetPrefabSet,
                        processedPrefabSet,
                        report);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                RestoreOriginalSceneSetup(originalSceneSetup);
            }

            if (applyChanges && report.AssetsModified > 0)
            {
                AssetDatabase.SaveAssets();
            }

            if (mode == MigrationMode.DryRunAll)
            {
                string projectRoot = LocalizationPipelinePaths.GetProjectRoot();
                string reportRelPath = LocalizationPipelinePaths.DocsLocalizationRelativeDir + "/" + DryRunReportFileName;
                string reportFullPath = LocalizationPipelinePaths.ToFullPath(projectRoot, reportRelPath);
                string markdown = BuildDryRunMarkdown(report);
                LocalizationFileIO.WriteUtf8NoBomIfChanged(reportFullPath, markdown, normalizeLineEndingsToLf: true);

                LogDryRunSummary(report, reportFullPath);
            }
            else
            {
                LogApplySummary(report);
            }
        }

        private static void ProcessPrefab(
            string prefabPath,
            TMP_FontAsset silverFont,
            TMP_FontAsset defaultReplacementFont,
            TMP_FontAsset langNamesReplacementFont,
            bool replaceSerializedSilverReferences,
            bool isDefaultFontSilver,
            HashSet<Material> silverMaterials,
            bool applyChanges,
            HashSet<string> targetPrefabSet,
            HashSet<string> processedPrefabSet,
            MigrationReport report)
        {
            GameObject prefabRoot = null;
            try
            {
                prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                if (prefabRoot == null)
                {
                    report.Warnings.Add($"Prefab 로드 실패(null): `{prefabPath}`");
                    return;
                }

                Dictionary<TMP_Text, string> langNamesTargets = CollectLanguageNamesTextTargets(new[] { prefabRoot });
                TMP_Text[] tmpComponents = prefabRoot.GetComponentsInChildren<TMP_Text>(true);
                bool prefabModified = false;

                for (int i = 0; i < tmpComponents.Length; i++)
                {
                    if (ProcessTmpComponent(
                            tmpComponents[i],
                            assetType: "Prefab",
                            assetPath: prefabPath,
                            silverFont: silverFont,
                            defaultReplacementFont: defaultReplacementFont,
                            langNamesReplacementFont: langNamesReplacementFont,
                            replaceSerializedSilverReferences: replaceSerializedSilverReferences,
                            isDefaultFontSilver: isDefaultFontSilver,
                            silverMaterials: silverMaterials,
                            langNamesTargets: langNamesTargets,
                            applyChanges: applyChanges,
                            targetPrefabSet: targetPrefabSet,
                            processedPrefabSet: processedPrefabSet,
                            report: report))
                    {
                        prefabModified = true;
                    }
                }

                if (applyChanges && prefabModified)
                {
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                    report.AssetsModified++;
                    report.ModifiedAssetPaths.Add(prefabPath);
                }
            }
            catch (Exception ex)
            {
                report.Warnings.Add($"Prefab 처리 예외 (`{prefabPath}`): {ex.Message}");
            }
            finally
            {
                if (prefabRoot != null)
                {
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
                }
            }
        }

        private static void ProcessScene(
            string scenePath,
            TMP_FontAsset silverFont,
            TMP_FontAsset defaultReplacementFont,
            TMP_FontAsset langNamesReplacementFont,
            bool replaceSerializedSilverReferences,
            bool isDefaultFontSilver,
            HashSet<Material> silverMaterials,
            bool applyChanges,
            HashSet<string> targetPrefabSet,
            HashSet<string> processedPrefabSet,
            MigrationReport report)
        {
            try
            {
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                if (!scene.IsValid())
                {
                    report.Warnings.Add($"Scene 열기 실패(Invalid): `{scenePath}`");
                    return;
                }

                GameObject[] roots = scene.GetRootGameObjects();
                Dictionary<TMP_Text, string> langNamesTargets = CollectLanguageNamesTextTargets(roots);
                bool sceneModified = false;

                for (int r = 0; r < roots.Length; r++)
                {
                    if (roots[r] == null)
                    {
                        continue;
                    }

                    TMP_Text[] tmpComponents = roots[r].GetComponentsInChildren<TMP_Text>(true);
                    for (int i = 0; i < tmpComponents.Length; i++)
                    {
                        if (ProcessTmpComponent(
                                tmpComponents[i],
                                assetType: "Scene",
                                assetPath: scenePath,
                                silverFont: silverFont,
                                defaultReplacementFont: defaultReplacementFont,
                                langNamesReplacementFont: langNamesReplacementFont,
                                replaceSerializedSilverReferences: replaceSerializedSilverReferences,
                                isDefaultFontSilver: isDefaultFontSilver,
                                silverMaterials: silverMaterials,
                                langNamesTargets: langNamesTargets,
                                applyChanges: applyChanges,
                                targetPrefabSet: targetPrefabSet,
                                processedPrefabSet: processedPrefabSet,
                                report: report))
                        {
                            sceneModified = true;
                        }
                    }
                }

                if (applyChanges && sceneModified)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    report.AssetsModified++;
                    report.ModifiedAssetPaths.Add(scenePath);
                }
            }
            catch (Exception ex)
            {
                report.Warnings.Add($"Scene 처리 예외 (`{scenePath}`): {ex.Message}");
            }
        }

        private static bool ProcessTmpComponent(
            TMP_Text tmp,
            string assetType,
            string assetPath,
            TMP_FontAsset silverFont,
            TMP_FontAsset defaultReplacementFont,
            TMP_FontAsset langNamesReplacementFont,
            bool replaceSerializedSilverReferences,
            bool isDefaultFontSilver,
            HashSet<Material> silverMaterials,
            Dictionary<TMP_Text, string> langNamesTargets,
            bool applyChanges,
            HashSet<string> targetPrefabSet,
            HashSet<string> processedPrefabSet,
            MigrationReport report)
        {
            if (tmp == null)
            {
                return false;
            }

            report.TotalTmpComponentsScanned++;

            TMP_FontAsset assignedFont = tmp.font;
            Material assignedSharedMaterial = tmp.fontSharedMaterial;

            bool isExplicitSilverFont = assignedFont == silverFont;
            bool isImplicitSilverFont = assignedFont == null && isDefaultFontSilver;
            bool isSilverMaterial = assignedSharedMaterial != null && silverMaterials.Contains(assignedSharedMaterial);

            if (!isExplicitSilverFont && !isImplicitSilverFont && !isSilverMaterial)
            {
                string excludedName = assignedFont != null ? assignedFont.name : "(Null)";
                if (!report.ExcludedFontCounts.TryGetValue(excludedName, out int count))
                {
                    count = 0;
                }
                report.ExcludedFontCounts[excludedName] = count + 1;
                return false;
            }

            bool desiredUseLanguageNames = langNamesTargets.TryGetValue(tmp, out string langNamesReason);
            if (!desiredUseLanguageNames)
            {
                langNamesReason = string.Empty;
            }

            bool isPartOfPrefabInstance =
                PrefabUtility.IsPartOfPrefabInstance(tmp.gameObject) &&
                !PrefabUtility.IsAddedGameObjectOverride(tmp.gameObject);

            string sourcePrefabPath = isPartOfPrefabInstance
                ? PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(tmp.gameObject)
                : string.Empty;

            LocalizedFont existing = tmp.GetComponent<LocalizedFont>();
            bool modified = false;
            bool deferredToPrefab = false;
            bool effectiveUseLanguageNames = desiredUseLanguageNames;
            string actionTaken;

            if (existing != null)
            {
                bool currentFlag = ReadUseLanguageNamesFontFlag(existing);
                if (currentFlag == desiredUseLanguageNames)
                {
                    effectiveUseLanguageNames = currentFlag;
                    actionTaken = "AlreadyConfigured";
                    report.AlreadyConfiguredCount++;
                }
                else
                {
                    // PrefabInstance에서 이미 true로 설정된 경우(예: Option.prefab의 caption/itemText)
                    // 씬에서 false로 덮어쓰지 않고, true 승격이 필요한 경우에만 갱신
                    if (isPartOfPrefabInstance && currentFlag && !desiredUseLanguageNames)
                    {
                        effectiveUseLanguageNames = true;
                        actionTaken = "AlreadyConfigured";
                        report.AlreadyConfiguredCount++;
                    }
                    else
                    {
                        effectiveUseLanguageNames = desiredUseLanguageNames;
                        actionTaken = applyChanges ? "Updated" : "WouldUpdate";
                        report.UpdatedCount++;
                        if (applyChanges)
                        {
                            WriteUseLanguageNamesFontFlag(existing, desiredUseLanguageNames);
                            modified = true;
                        }
                    }
                }
            }
            else if (isPartOfPrefabInstance && !string.IsNullOrEmpty(sourcePrefabPath))
            {
                // PrefabInstance 소속 오브젝트는 원본 Prefab에 부착해야 중복 컴포넌트·불필요한 씬 오버라이드를 방지할 수 있다.
                // 단, All 모드에서 원본 Prefab이 이미 처리되었는데도 LocalizedFont가 없다면 씬에서 폰트를 Silver로 오버라이드한 예외 케이스로 부착한다.
                bool shouldDeferToSourcePrefab =
                    !processedPrefabSet.Contains(sourcePrefabPath) &&
                    (report.Mode == MigrationMode.ApplyPilotOnly ||
                     report.Mode == MigrationMode.DryRunAll ||
                     targetPrefabSet.Contains(sourcePrefabPath));

                if (shouldDeferToSourcePrefab)
                {
                    deferredToPrefab = true;
                    actionTaken = "DeferredToPrefab";
                    report.DeferredToPrefabCount++;
                }
                else
                {
                    actionTaken = applyChanges ? "Added (SceneOverride)" : "WouldAdd";
                    report.AddedCount++;
                    if (applyChanges)
                    {
                        LocalizedFont added = tmp.gameObject.AddComponent<LocalizedFont>();
                        WriteUseLanguageNamesFontFlag(added, desiredUseLanguageNames);
                        modified = true;
                    }
                }
            }
            else
            {
                actionTaken = applyChanges ? "Added" : "WouldAdd";
                report.AddedCount++;
                if (applyChanges)
                {
                    LocalizedFont added = tmp.gameObject.AddComponent<LocalizedFont>();
                    WriteUseLanguageNamesFontFlag(added, desiredUseLanguageNames);
                    modified = true;
                }
            }

            // Phase 4 전체 마이그레이션: 직렬화된 Silver.asset 폰트·머티리얼 및 3D TextMeshPro MeshRenderer 머티리얼 교체
            if (applyChanges && replaceSerializedSilverReferences && !deferredToPrefab)
            {
                TMP_FontAsset replacementFont = effectiveUseLanguageNames
                    ? langNamesReplacementFont
                    : defaultReplacementFont;

                if (ReplaceSerializedSilverReferences(
                        tmp,
                        replacementFont,
                        silverFont,
                        isDefaultFontSilver,
                        silverMaterials,
                        out bool replacedMeshRendererMaterial))
                {
                    modified = true;
                    report.FontsReplacedCount++;
                    if (replacedMeshRendererMaterial)
                    {
                        report.MeshRendererMaterialsReplacedCount++;
                    }
                    actionTaken += "+FontReplaced";
                }
            }

            report.Candidates.Add(new MigrationCandidate
            {
                AssetType = assetType,
                AssetPath = assetPath,
                HierarchyPath = BuildHierarchyPath(tmp.transform),
                ComponentType = tmp.GetType().Name,
                Ownership = isPartOfPrefabInstance ? "PrefabInstance" : "Native",
                SourcePrefabPath = sourcePrefabPath ?? string.Empty,
                UseLanguageNamesFont = effectiveUseLanguageNames,
                LanguageNamesReason = langNamesReason,
                ActionTaken = actionTaken,
                IsInactive = IsInactiveInHierarchy(tmp.transform)
            });

            return modified;
        }

        private static bool ReplaceSerializedSilverReferences(
            TMP_Text tmp,
            TMP_FontAsset replacementFont,
            TMP_FontAsset silverFont,
            bool isDefaultFontSilver,
            HashSet<Material> silverMaterials,
            out bool replacedMeshRendererMaterial)
        {
            replacedMeshRendererMaterial = false;
            if (tmp == null || replacementFont == null)
            {
                return false;
            }

            bool changed = false;
            Material replacementMaterial = replacementFont.material;

            using (SerializedObject tmpSo = new SerializedObject(tmp))
            {
                SerializedProperty fontAssetProp = tmpSo.FindProperty("m_fontAsset");
                if (fontAssetProp != null)
                {
                    TMP_FontAsset currentFont = fontAssetProp.objectReferenceValue as TMP_FontAsset;
                    if (currentFont == silverFont || (currentFont == null && isDefaultFontSilver))
                    {
                        fontAssetProp.objectReferenceValue = replacementFont;
                        changed = true;
                    }
                }

                SerializedProperty sharedMatProp = tmpSo.FindProperty("m_sharedMaterial");
                if (sharedMatProp != null && replacementMaterial != null)
                {
                    Material currentMat = sharedMatProp.objectReferenceValue as Material;
                    if (currentMat == null || silverMaterials.Contains(currentMat))
                    {
                        sharedMatProp.objectReferenceValue = replacementMaterial;
                        changed = true;
                    }
                }

                if (changed)
                {
                    tmpSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // 3D TextMeshPro(Blocked.prefab, DamageNumber.prefab 등)의 MeshRenderer.m_Materials 슬롯에 남은 Silver Material도 함께 교체
            MeshRenderer meshRenderer = tmp.GetComponent<MeshRenderer>();
            if (meshRenderer != null && replacementMaterial != null)
            {
                using (SerializedObject mrSo = new SerializedObject(meshRenderer))
                {
                    SerializedProperty materialsProp = mrSo.FindProperty("m_Materials");
                    if (materialsProp != null && materialsProp.isArray)
                    {
                        bool mrChanged = false;
                        for (int i = 0; i < materialsProp.arraySize; i++)
                        {
                            SerializedProperty elem = materialsProp.GetArrayElementAtIndex(i);
                            Material slotMat = elem != null ? elem.objectReferenceValue as Material : null;
                            if (slotMat != null && silverMaterials.Contains(slotMat))
                            {
                                elem.objectReferenceValue = replacementMaterial;
                                mrChanged = true;
                            }
                        }

                        if (mrChanged)
                        {
                            mrSo.ApplyModifiedPropertiesWithoutUndo();
                            replacedMeshRendererMaterial = true;
                            changed = true;
                        }
                    }
                }
            }

            return changed;
        }

        private static Dictionary<TMP_Text, string> CollectLanguageNamesTextTargets(GameObject[] roots)
        {
            Dictionary<TMP_Text, string> targets = new Dictionary<TMP_Text, string>();
            if (roots == null)
            {
                return targets;
            }

            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null)
                {
                    continue;
                }

                OptionManager[] managers = roots[r].GetComponentsInChildren<OptionManager>(true);
                for (int i = 0; i < managers.Length; i++)
                {
                    OptionManager manager = managers[i];
                    if (manager == null)
                    {
                        continue;
                    }

                    using (SerializedObject so = new SerializedObject(manager))
                    {
                        SerializedProperty dropdownProp = so.FindProperty("languageDropdown");
                        TMP_Dropdown dropdown = dropdownProp != null
                            ? dropdownProp.objectReferenceValue as TMP_Dropdown
                            : null;

                        if (dropdown != null)
                        {
                            if (dropdown.captionText != null && !targets.ContainsKey(dropdown.captionText))
                            {
                                targets.Add(dropdown.captionText, "OptionManager.languageDropdown.captionText");
                            }

                            if (dropdown.itemText != null && !targets.ContainsKey(dropdown.itemText))
                            {
                                targets.Add(dropdown.itemText, "OptionManager.languageDropdown.itemText");
                            }
                        }

                        SerializedProperty currentLanProp = so.FindProperty("currentLan");
                        TMP_Text currentLan = currentLanProp != null
                            ? currentLanProp.objectReferenceValue as TMP_Text
                            : null;

                        if (currentLan != null && !targets.ContainsKey(currentLan))
                        {
                            targets.Add(currentLan, "OptionManager.currentLan");
                        }
                    }
                }
            }

            return targets;
        }

        private static bool ReadUseLanguageNamesFontFlag(LocalizedFont component)
        {
            using (SerializedObject so = new SerializedObject(component))
            {
                SerializedProperty prop = so.FindProperty("useLanguageNamesFont");
                return prop != null && prop.boolValue;
            }
        }

        private static void WriteUseLanguageNamesFontFlag(LocalizedFont component, bool value)
        {
            using (SerializedObject so = new SerializedObject(component))
            {
                SerializedProperty prop = so.FindProperty("useLanguageNamesFont");
                if (prop != null && prop.boolValue != value)
                {
                    prop.boolValue = value;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void CheckPilotFontPlacement(MigrationReport report)
        {
            string projectRoot = LocalizationPipelinePaths.GetProjectRoot();
            for (int i = 0; i < ExpectedActiveFontKeys.Length; i++)
            {
                string key = ExpectedActiveFontKeys[i];
                string resourcesPath = LocalizationPipelinePaths.ToFullPath(
                    projectRoot,
                    "Assets/Resources/Localization/Fonts/" + key + ".asset");
                string nonResourcesPath = LocalizationPipelinePaths.ToFullPath(
                    projectRoot,
                    "Assets/Localization/Fonts/" + key + ".asset");

                report.PilotFontChecks.Add(new FontPlacementCheck
                {
                    FontKey = key,
                    ExistsInResources = File.Exists(resourcesPath),
                    ExistsInNonResourcesFonts = File.Exists(nonResourcesPath)
                });
            }
        }

        private static bool IsTmpSettingsDefaultFontSilver(TMP_FontAsset silverFont)
        {
            TMP_Settings settingsAsset = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsAssetPath);
            if (settingsAsset != null)
            {
                using (SerializedObject so = new SerializedObject(settingsAsset))
                {
                    SerializedProperty prop = so.FindProperty("m_defaultFontAsset");
                    TMP_FontAsset defaultFont = prop != null ? prop.objectReferenceValue as TMP_FontAsset : null;
                    if (defaultFont != null)
                    {
                        string path = AssetDatabase.GetAssetPath(defaultFont);
                        string guid = string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path);
                        return defaultFont == silverFont ||
                               string.Equals(guid, SilverFontGuid, StringComparison.OrdinalIgnoreCase);
                    }
                }
            }

            return TMP_Settings.defaultFontAsset == silverFont;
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
                Texture mainTex = silverFont.material.GetTexture("_MainTex");
                if (mainTex != null)
                {
                    textures.Add(mainTex);
                }
            }

            return textures;
        }

        private static HashSet<Material> CollectSilverMaterials(TMP_FontAsset silverFont, HashSet<Texture> silverAtlasTextures)
        {
            HashSet<Material> materials = new HashSet<Material>();
            if (silverFont.material != null)
            {
                materials.Add(silverFont.material);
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
                if (mat == null)
                {
                    continue;
                }

                bool matchesAtlas = mat.HasProperty("_MainTex") &&
                                    mat.GetTexture("_MainTex") != null &&
                                    silverAtlasTextures.Contains(mat.GetTexture("_MainTex"));

                if (matchesAtlas)
                {
                    materials.Add(mat);
                }
            }

            return materials;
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
                Debug.LogWarning($"[LocalizationFontMigrationTool] 원래 씬 구성 복구 중 경고: {ex.Message}");
            }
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

        private static string BuildDryRunMarkdown(MigrationReport report)
        {
            int prefabSilverCount = report.Candidates.Count(c => string.Equals(c.AssetType, "Prefab", StringComparison.Ordinal));
            int sceneSilverCount = report.Candidates.Count(c => string.Equals(c.AssetType, "Scene", StringComparison.Ordinal));
            int sceneNativeCount = report.Candidates.Count(c => string.Equals(c.AssetType, "Scene", StringComparison.Ordinal) &&
                                                                string.Equals(c.Ownership, "Native", StringComparison.Ordinal));
            int sceneInheritedCount = sceneSilverCount - sceneNativeCount;
            List<MigrationCandidate> langNameCandidates = report.Candidates.Where(c => c.UseLanguageNamesFont).ToList();
            int excludedTotal = report.ExcludedFontCounts.Values.Sum();

            StringBuilder sb = new StringBuilder(16384);
            sb.Append("# Phase 3/4: Silver Font Migration Dry-Run Report\n\n");

            // 파일럿 폰트 경로 점검
            bool anyMisplacedFont = report.PilotFontChecks.Any(c => !c.ExistsInResources && c.ExistsInNonResourcesFonts);
            bool anyMissingFont = report.PilotFontChecks.Any(c => !c.ExistsInResources);
            if (anyMisplacedFont)
            {
                sb.Append("> [!WARNING]\n");
                sb.Append("> 일부 파일럿 폰트 에셋이 `Assets/Resources/Localization/Fonts/`가 아닌 `Assets/Localization/Fonts/`에 위치해 있습니다.\n");
                sb.Append("> `FontManager`는 `Resources.Load<TMP_FontAsset>(\"Localization/Fonts/{FontKey}\")`로 로드하므로, Unity Project 창에서 해당 `.asset` 파일들을 `Assets/Resources/Localization/Fonts/`로 이동해 주세요.\n\n");
            }
            else if (anyMissingFont)
            {
                sb.Append("> [!NOTE]\n");
                sb.Append("> 일부 파일럿 폰트 에셋이 아직 `Assets/Resources/Localization/Fonts/`에 존재하지 않습니다. 생성 후 Play Mode 파일럿 검증을 진행하세요.\n\n");
            }

            sb.Append("## 1. 요약 (Summary)\n\n");
            sb.Append("| 항목 | 결과 |\n");
            sb.Append("|---|---|\n");
            sb.Append($"| **대상 폰트 (`Silver.asset`)** | `{report.SilverFontPath}` (GUID `{SilverFontGuid}`) |\n");
            sb.Append($"| **스캔 범위** | Prefab `{report.PrefabsScanned}`개, Scene `{report.ScenesScanned}`개, 전체 `TMP_Text` `{report.TotalTmpComponentsScanned}`개 |\n");
            sb.Append($"| **Silver 대상 `TMP_Text` 총계** | **`{report.Candidates.Count}`건** (Prefab `{prefabSilverCount}`건 / Scene `{sceneSilverCount}`건: Native `{sceneNativeCount}`건 + PrefabInstance `{sceneInheritedCount}`건) |\n");
            sb.Append($"| **`useLanguageNamesFont = true` 자동 판정** | **`{langNameCandidates.Count}`건** |\n");
            sb.Append($"| **제외된 비-Silver `TMP_Text` 총계** | **`{excludedTotal}`건** |\n");
            sb.Append($"| **부착 예정 / 갱신 예정 / 이미 설정 / Prefab 위임** | `{report.AddedCount}` / `{report.UpdatedCount}` / `{report.AlreadyConfiguredCount}` / `{report.DeferredToPrefabCount}` |\n\n");

            sb.Append("## 2. 파일럿 폰트 에셋 배치 점검 (`Assets/Resources/Localization/Fonts/`)\n\n");
            sb.Append("| FontKey | `Assets/Resources/Localization/Fonts/` | `Assets/Localization/Fonts/` | 상태 |\n");
            sb.Append("|---|---|---|---|\n");
            for (int i = 0; i < report.PilotFontChecks.Count; i++)
            {
                FontPlacementCheck check = report.PilotFontChecks[i];
                string status = check.ExistsInResources
                    ? "OK (Resources 로드 가능)"
                    : (check.ExistsInNonResourcesFonts ? "이동 필요 → Resources/Localization/Fonts/" : "미생성");
                sb.Append($"| `{check.FontKey}` | {(check.ExistsInResources ? "Yes" : "No")} | {(check.ExistsInNonResourcesFonts ? "Yes" : "No")} | {status} |\n");
            }
            sb.Append("\n");

            sb.Append($"## 3. `useLanguageNamesFont = true` 자동 판정 목록 ({langNameCandidates.Count}건)\n\n");
            if (langNameCandidates.Count == 0)
            {
                sb.Append("- 없음\n\n");
            }
            else
            {
                sb.Append("| # | AssetType | AssetPath | HierarchyPath | Ownership | 판정 근거 | 예정 동작 |\n");
                sb.Append("|---:|---|---|---|---|---|---|\n");
                for (int i = 0; i < langNameCandidates.Count; i++)
                {
                    MigrationCandidate c = langNameCandidates[i];
                    sb.Append($"| {i + 1} | `{c.AssetType}` | `{LocalizationFileIO.EscapeMarkdownCell(c.AssetPath)}` | `{LocalizationFileIO.EscapeMarkdownCell(c.HierarchyPath)}` | `{c.Ownership}` | `{c.LanguageNamesReason}` | `{c.ActionTaken}` |\n");
                }
                sb.Append("\n");
            }

            sb.Append("## 4. 제외된 비-Silver 폰트 분포 (마이그레이션 미적용)\n\n");
            if (report.ExcludedFontCounts.Count == 0)
            {
                sb.Append("- 없음\n\n");
            }
            else
            {
                sb.Append("| Font Name | `TMP_Text` Count |\n");
                sb.Append("|---|---:|\n");
                foreach (KeyValuePair<string, int> kvp in report.ExcludedFontCounts.OrderByDescending(k => k.Value).ThenBy(k => k.Key, StringComparer.Ordinal))
                {
                    sb.Append($"| `{LocalizationFileIO.EscapeMarkdownCell(kvp.Key)}` | {kvp.Value} |\n");
                }
                sb.Append("\n");
            }

            sb.Append("## 5. 파일럿 대상 에셋 요약 (`5. Apply Silver Font Migration (Pilot Only)`)\n\n");
            sb.Append("| 에셋 경로 | Silver `TMP_Text` 수 | Native 부착/갱신 | PrefabInstance (상속/위임) | `useLanguageNamesFont` |\n");
            sb.Append("|---|---:|---:|---:|---:|\n");
            foreach (string pilotPath in PilotPrefabAssetPaths.Concat(PilotSceneAssetPaths))
            {
                List<MigrationCandidate> matching = report.Candidates
                    .Where(c => string.Equals(c.AssetPath, pilotPath, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                int nativeCount = matching.Count(c => string.Equals(c.Ownership, "Native", StringComparison.Ordinal));
                int instCount = matching.Count - nativeCount;
                int langCount = matching.Count(c => c.UseLanguageNamesFont);
                sb.Append($"| `{pilotPath}` | {matching.Count} | {nativeCount} | {instCount} | {langCount} |\n");
            }
            sb.Append("\n");

            sb.Append($"## 6. 전체 Silver `TMP_Text` 마이그레이션 예정 상세 ({report.Candidates.Count}건)\n\n");
            sb.Append("| # | AssetType | AssetPath | HierarchyPath | Component | Ownership | LangNames | Inactive | Planned Action |\n");
            sb.Append("|---:|---|---|---|---|---|---|---|---|\n");
            for (int i = 0; i < report.Candidates.Count; i++)
            {
                MigrationCandidate c = report.Candidates[i];
                string ownershipDisplay = string.IsNullOrEmpty(c.SourcePrefabPath)
                    ? c.Ownership
                    : $"{c.Ownership} (`{Path.GetFileName(c.SourcePrefabPath)}`)";
                sb.Append(
                    $"| {i + 1} | `{c.AssetType}` | `{LocalizationFileIO.EscapeMarkdownCell(c.AssetPath)}` | " +
                    $"`{LocalizationFileIO.EscapeMarkdownCell(c.HierarchyPath)}` | `{c.ComponentType}` | " +
                    $"{ownershipDisplay} | {(c.UseLanguageNamesFont ? "**true**" : "false")} | " +
                    $"{(c.IsInactive ? "true" : "false")} | `{c.ActionTaken}` |\n");
            }

            if (report.Warnings.Count > 0)
            {
                sb.Append($"\n## 7. 스캔 경고 ({report.Warnings.Count}건)\n\n");
                for (int i = 0; i < report.Warnings.Count; i++)
                {
                    sb.Append($"- {report.Warnings[i]}\n");
                }
            }

            return sb.ToString();
        }

        private static void LogDryRunSummary(MigrationReport report, string reportFullPath)
        {
            int langNamesCount = report.Candidates.Count(c => c.UseLanguageNamesFont);
            int dosGothicCount = report.ExcludedFontCounts.TryGetValue("DOSGothic SDF", out int d) ? d : 0;
            bool anyMisplaced = report.PilotFontChecks.Any(c => !c.ExistsInResources && c.ExistsInNonResourcesFonts);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[LocalizationFontMigrationTool] Dry-Run 완료 (프로젝트 에셋 무수정).");
            sb.AppendLine($"- Silver 대상 TMP_Text: {report.Candidates.Count}건 (useLanguageNamesFont=true: {langNamesCount}건)");
            sb.AppendLine($"- 제외된 DOSGothic SDF: {dosGothicCount}건 (전체 제외: {report.ExcludedFontCounts.Values.Sum()}건)");
            sb.AppendLine($"- 부착 예정: {report.AddedCount}건, 갱신 예정: {report.UpdatedCount}건, 이미 설정: {report.AlreadyConfiguredCount}건, Prefab 위임: {report.DeferredToPrefabCount}건");
            sb.AppendLine($"- 리포트 출력: {reportFullPath}");

            if (anyMisplaced)
            {
                sb.AppendLine("  [주의] 파일럿 폰트(.asset)가 Assets/Localization/Fonts/에 있습니다. 런타임 Resources.Load를 위해 Assets/Resources/Localization/Fonts/로 이동하세요.");
                Debug.LogWarning(sb.ToString());
            }
            else
            {
                Debug.Log(sb.ToString());
            }
        }

        private static void LogApplySummary(MigrationReport report)
        {
            string modeLabel = report.Mode == MigrationMode.ApplyPilotOnly ? "Pilot Only" : "All Project Assets";
            int langNamesCount = report.Candidates.Count(c => c.UseLanguageNamesFont);
            int dosGothicCount = report.ExcludedFontCounts.TryGetValue("DOSGothic SDF", out int d) ? d : 0;
            bool anyMisplaced = report.PilotFontChecks.Any(c => !c.ExistsInResources && c.ExistsInNonResourcesFonts);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"[LocalizationFontMigrationTool] 마이그레이션 적용 완료 ({modeLabel}).");
            sb.AppendLine($"- 스캔: Prefab {report.PrefabsScanned}개, Scene {report.ScenesScanned}개, 수정 저장된 에셋: {report.AssetsModified}개");
            sb.AppendLine($"- Silver TMP_Text: {report.Candidates.Count}건 (Added: {report.AddedCount}, Updated: {report.UpdatedCount}, AlreadyConfigured: {report.AlreadyConfiguredCount}, DeferredToPrefab: {report.DeferredToPrefabCount}, useLanguageNamesFont=true: {langNamesCount})");
            if (report.Mode == MigrationMode.ApplyAll)
            {
                sb.AppendLine($"- 레거시 Silver 참조 교체: TMP_Text {report.FontsReplacedCount}건, 3D MeshRenderer 머티리얼 {report.MeshRendererMaterialsReplacedCount}건 → Silver_Latin / Silver_LangNames");
            }
            sb.AppendLine($"- 제외된 DOSGothic SDF: {dosGothicCount}건");

            if (report.ModifiedAssetPaths.Count > 0)
            {
                sb.AppendLine("- 수정 저장된 에셋 목록:");
                for (int i = 0; i < report.ModifiedAssetPaths.Count; i++)
                {
                    sb.AppendLine($"  * {report.ModifiedAssetPaths[i]}");
                }
            }

            if (anyMisplaced)
            {
                sb.AppendLine("  [주의] 파일럿 폰트(.asset)가 Assets/Localization/Fonts/에 있습니다. Play Mode 검증 전 Unity에서 Assets/Resources/Localization/Fonts/로 이동하세요.");
                Debug.LogWarning(sb.ToString());
            }
            else
            {
                Debug.Log(sb.ToString());
            }
        }
    }
}
#endif
