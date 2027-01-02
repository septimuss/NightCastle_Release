#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WorldTime;

public static class DynamicFarGroundSetupEditor
{
    // HighSky (Stages 1~3)
    private const string RootPath = "Assets/Resources/Images/FarGround_HighSky";
    private const string HighSkyCelestialPath = RootPath + "/Celestial";
    private const string MaterialsDir = "Assets/Materials/FarGround";
    private const string PrefabsDir = "Assets/Prefabs";
    private const string QuadMeshPath = MaterialsDir + "/FarGroundQuad_20x11_25.asset";
    private const string PrefabPath = PrefabsDir + "/DynamicFarGround.prefab";

    // Stage 4 Spire (Storm Weather Extension)
    private const string Stage4RootPath = "Assets/Resources/Images/FarGround_Stage4_Spire";
    private const string Stage4MatPath = "Assets/Materials/FarGround_Stage4_Spire";
    private const string Stage4PrefabPath = "Assets/Resources/Prefabs/Farground/DynamicFarGround_Stage4Spire.prefab";

    // Stage 3 Courtyard (Banquet Hall / Courtyard Extension)
    private const string Stage3RootPath = "Assets/Resources/Images/FarGround_Stage3_Courtyard";
    private const string Stage3MatPath = "Assets/Materials/FarGround_Stage3_Courtyard";
    private const string Stage3PrefabPath = "Assets/Resources/Prefabs/Farground/DynamicFarGround_Stage3Courtyard.prefab";

    // Start / Intro Bridge FarGround + Pixel River Reflection
    private const string IntroRootPath = "Assets/Resources/Images/FarGround_IntroBridge";
    private const string IntroMatPath = "Assets/Materials/FarGround_IntroBridge";
    private const string IntroQuadMeshPath = IntroMatPath + "/FarGroundQuad_20x14.asset";
    private const string IntroPrefabPath = "Assets/Resources/Prefabs/Farground/IntroBridgeFarGround.prefab";

    private const string SkyShaderName = "NightCastle/URP2D/FarGroundSkyCrossfade";
    private const string CloudShaderName = "NightCastle/URP2D/FarGroundCloudPaletteParallax";
    private const string RainShaderName = "NightCastle/URP2D/FarGroundRainParallax";
    private const string IntroTintShaderName = "NightCastle/URP2D/IntroLayerTint";
    private const string PixelRiverShaderName = "NightCastle/URP2D/PixelRiverReflection";
    private const string SpriteUnlitMatPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

    // =========================================================================
    // HighSky FarGround (Stages 1~3)
    // =========================================================================

    [MenuItem("Tools/NightCastle/Setup HighSky FarGround (Textures + Materials + Prefab)", false, 10)]
    public static void SetupAll()
    {
        ApplyTextureSettings();
        AssetDatabase.Refresh();

        EnsureFolder("Assets/Materials", "FarGround");
        EnsureFolder("Assets", "Prefabs");

        Mesh quadMesh = CreateOrUpdateQuadMesh(20f, 11.25f);

        Material matSky = CreateOrUpdateSkyMaterial(
            MaterialsDir + "/Mat_FG_Sky.mat",
            RootPath + "/Backgrounds/sky_gradient_day_320x180.png",
            RootPath + "/Backgrounds/sky_gradient_evening_320x180.png",
            RootPath + "/Backgrounds/sky_gradient_night_320x180.png");

        Material matMountains = CreateOrUpdateSkyMaterial(
            MaterialsDir + "/Mat_FG_Mountains.mat",
            RootPath + "/Backgrounds/mountains_mist_day_320x180.png",
            RootPath + "/Backgrounds/mountains_mist_evening_320x180.png",
            RootPath + "/Backgrounds/mountains_mist_night_320x180.png");

        Material matCloudUpper = CreateOrUpdateCloudMaterial(
            MaterialsDir + "/Mat_FG_Cloud_Upper.mat",
            RootPath + "/Clouds/LuminanceIndex/clouds_tier1_upper_wispy_index_320x180.png",
            0.08f);

        Material matCloudMid = CreateOrUpdateCloudMaterial(
            MaterialsDir + "/Mat_FG_Cloud_Mid.mat",
            RootPath + "/Clouds/LuminanceIndex/clouds_tier2_mid_cumulus_index_320x180.png",
            0.15f);

        Material matCloudLow = CreateOrUpdateCloudMaterial(
            MaterialsDir + "/Mat_FG_Cloud_Low.mat",
            RootPath + "/Clouds/LuminanceIndex/clouds_tier3_low_horizon_index_320x180.png",
            0.25f);

        BuildPrefab(quadMesh, matSky, matMountains, matCloudUpper, matCloudMid, matCloudLow);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[NightCastle] HighSky FarGround full setup complete (Textures, Materials, Prefab).");
    }

    [MenuItem("Tools/NightCastle/Setup HighSky FarGround Textures", false, 11)]
    public static void ApplyTextureSettings()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { RootPath });
        int count = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            bool isCloud = path.Contains("/Clouds/");
            bool isIndex = path.Contains("/LuminanceIndex/") || path.Contains("/IndividualSprites_Index/");
            bool isIndividualSprite = path.Contains("/IndividualSprites_Index/");

            importer.textureType = (isCloud && !isIndividualSprite) ? TextureImporterType.Default : TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = isCloud ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.sRGBTexture = !isIndex;
            importer.alphaIsTransparency = !path.Contains("sky_gradient_") && !path.Contains("bg_highsky_");

            importer.SaveAndReimport();
            count++;
        }

        Debug.Log($"[NightCastle] HighSky FarGround texture import settings applied to {count} textures.");
    }

    [MenuItem("Tools/NightCastle/Swap FarGround In Active Scene (Safe Rollback)", false, 12)]
    public static void SwapFarGroundInActiveScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[NightCastle] Cannot swap FarGround in Play Mode.");
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError($"[NightCastle] Prefab not found at {PrefabPath}. Run Setup HighSky FarGround first.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return;

        int deactivated = 0;
        bool hasDynamic = false;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<DynamicFarGroundController>() != null)
            {
                hasDynamic = true;
                continue;
            }
            if (root.name.IndexOf("FarGround", StringComparison.OrdinalIgnoreCase) >= 0 && root.activeSelf)
            {
                Undo.RecordObject(root, "Deactivate legacy FarGround");
                root.SetActive(false);
                deactivated++;
            }
        }

        if (!hasDynamic)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.position = Vector3.zero;
            Undo.RegisterCreatedObjectUndo(instance, "Instantiate DynamicFarGround");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[NightCastle] Scene '{scene.name}': deactivated {deactivated} legacy FarGround(s), DynamicFarGround ready (alreadyPresent={hasDynamic}).");
    }

    // =========================================================================
    // Stage 4 Spire FarGround (Clear Day -> Stormy Night)
    // =========================================================================

    [MenuItem("Tools/NightCastle/Setup Stage4 Spire FarGround (Textures + Materials + Prefab)", false, 20)]
    public static void SetupStage4SpireAll()
    {
        ApplyStage4SpireTextureSettings();
        AssetDatabase.Refresh();
        CreateStage4SpireMaterialsAndPrefab();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[NightCastle] Stage4 Spire FarGround full setup complete (Textures, Materials, Prefab).");
    }

    [MenuItem("Tools/NightCastle/Setup Stage4 Spire FarGround Textures", false, 21)]
    public static void ApplyStage4SpireTextureSettings()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { Stage4RootPath });
        int count = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            bool isCloud = path.Contains("/Clouds/");
            bool isRain = path.Contains("/Weather/rain_");
            bool isIndex = path.Contains("/LuminanceIndex/") || path.Contains("/IndividualSprites_Index/");

            importer.textureType = (isCloud || isRain) ? TextureImporterType.Default : TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = (isCloud || isRain) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.sRGBTexture = !isIndex;
            importer.alphaIsTransparency = !path.Contains("sky_gradient_") && !path.Contains("bg_spire_");

            importer.SaveAndReimport();
            count++;
        }

        Debug.Log($"[NightCastle] Stage4 Spire texture import settings applied to {count} textures.");
    }

    [MenuItem("Tools/NightCastle/Swap To Stage4 Spire In Active Scene (Safe Rollback)", false, 22)]
    public static void SwapToStage4SpireInActiveScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[NightCastle] Cannot swap Stage4 Spire FarGround in Play Mode.");
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Stage4PrefabPath);
        if (prefab == null)
        {
            Debug.LogError($"[NightCastle] Prefab not found: {Stage4PrefabPath}. Run Setup Stage4 Spire FarGround first.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return;

        foreach (var existing in UnityEngine.Object.FindObjectsByType<DynamicFarGroundController>(FindObjectsSortMode.None))
        {
            Undo.RecordObject(existing.gameObject, "Disable Previous DynamicFarGround");
            existing.gameObject.SetActive(false);
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name.IndexOf("FarGround", StringComparison.OrdinalIgnoreCase) >= 0 && root.activeSelf)
            {
                Undo.RecordObject(root, "Disable Legacy FarGround");
                root.SetActive(false);
            }
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.transform.position = Vector3.zero;
        Undo.RegisterCreatedObjectUndo(instance, "Instantiate Stage4 Spire FarGround");
        Selection.activeGameObject = instance;
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[NightCastle] Swapped active scene to DynamicFarGround_Stage4Spire (legacy kept disabled for rollback).");
    }

    // =========================================================================
    // Start / Intro Bridge FarGround & Pixel River Reflection
    // =========================================================================

    [MenuItem("Tools/NightCastle/Setup IntroBridge FarGround (Textures + Materials + Prefab)", false, 40)]
    public static void SetupIntroBridgeAll()
    {
        ApplyIntroBridgeTextureSettings();
        AssetDatabase.Refresh();
        CreateIntroBridgeMaterialsAndPrefab();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[NightCastle] IntroBridge FarGround full setup complete (Textures, Materials, Prefab).");
    }

    [MenuItem("Tools/NightCastle/Setup IntroBridge FarGround Textures", false, 41)]
    public static void ApplyIntroBridgeTextureSettings()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { IntroRootPath });
        int count = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            bool isSky = path.Contains("layer6_sky_");
            bool isIndex = path.Contains("/LuminanceIndex/") || path.Contains("/IndividualSprites_Index/");

            importer.textureType = TextureImporterType.Default;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = isSky ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.sRGBTexture = !isIndex;
            importer.alphaIsTransparency = !isSky;

            importer.SaveAndReimport();
            count++;
        }

        Debug.Log($"[NightCastle] IntroBridge texture import settings applied to {count} textures.");
    }

    [MenuItem("Tools/NightCastle/Apply IntroBridge & River Water To Active Scene (Safe Rollback)", false, 42)]
    public static void ApplyIntroBridgeToActiveScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[NightCastle] Cannot apply IntroBridge in Play Mode.");
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(IntroPrefabPath);
        Material riverMat = AssetDatabase.LoadAssetAtPath<Material>(IntroMatPath + "/Mat_Intro_PixelRiver.mat");
        Shader riverShader = Shader.Find(PixelRiverShaderName);
        if (prefab == null || riverMat == null || riverShader == null)
        {
            Debug.LogError("[NightCastle] Run 'Setup IntroBridge FarGround (Textures + Materials + Prefab)' first.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return;

        // 1. 기존 Background 및 이전 IntroBridgeFarGround 비활성화 (롤백 안전장치)
        GameObject legacyBg = GameObject.Find("Background");
        if (legacyBg != null && legacyBg.activeSelf)
        {
            Undo.RecordObject(legacyBg, "Disable Legacy Background");
            legacyBg.SetActive(false);
        }

        foreach (var prev in UnityEngine.Object.FindObjectsByType<IntroBridgeFarGroundController>(FindObjectsSortMode.None))
        {
            Undo.RecordObject(prev.gameObject, "Disable Previous IntroBridgeFarGround");
            prev.gameObject.SetActive(false);
        }

        // 2. 씬 이름 자동 판별 (Intro 씬이면 playIntroSequence = true + 기존 비 파티클 비활성화)
        bool isIntro = scene.name.IndexOf("Intro", StringComparison.OrdinalIgnoreCase) >= 0;

        if (isIntro)
        {
            foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            {
                if (ps.gameObject.name.IndexOf("Rain", StringComparison.OrdinalIgnoreCase) >= 0 && ps.gameObject.activeSelf)
                {
                    Undo.RecordObject(ps.gameObject, "Disable Legacy Particle Rain");
                    ps.gameObject.SetActive(false);
                }
            }
        }

        // 3. WaterReflection 컴포넌트 및 SpriteRenderer를 PixelRiverReflection으로 업그레이드
        var waterRenderers = new System.Collections.Generic.List<Renderer>();
        var seen = new System.Collections.Generic.HashSet<Renderer>();

        foreach (var wrComp in UnityEngine.Object.FindObjectsByType<WaterReflection>(FindObjectsSortMode.None))
        {
            Undo.RecordObject(wrComp, "Upgrade WaterReflection Shader");
            wrComp.waterShader = riverShader;
            EditorUtility.SetDirty(wrComp);

            if (wrComp.spriteRenderer != null)
            {
                Undo.RecordObject(wrComp.spriteRenderer, "Upgrade Water Reflection Material");
                wrComp.spriteRenderer.sharedMaterial = riverMat;
                if (seen.Add(wrComp.spriteRenderer))
                    waterRenderers.Add(wrComp.spriteRenderer);
            }
        }

        foreach (var sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sr.gameObject.name.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0 &&
                sr.transform.parent != null &&
                sr.transform.parent.name.StartsWith("Water Reflection", StringComparison.OrdinalIgnoreCase))
            {
                Undo.RecordObject(sr, "Upgrade Water Reflection Material");
                sr.sharedMaterial = riverMat;
                if (seen.Add(sr))
                    waterRenderers.Add(sr);
            }
        }

        // 4. IntroBridgeFarGround 프리팹 배치 및 Water Reflection 배열 자동 연결
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.transform.position = Vector3.zero;
        Undo.RegisterCreatedObjectUndo(instance, "Instantiate IntroBridgeFarGround");

        var ctrl = instance.GetComponent<IntroBridgeFarGroundController>();
        var so = new SerializedObject(ctrl);
        so.FindProperty("playIntroSequence").boolValue = isIntro;

        SerializedProperty wProp = so.FindProperty("waterReflectionRenderers");
        wProp.arraySize = waterRenderers.Count;
        for (int i = 0; i < waterRenderers.Count; i++)
            wProp.GetArrayElementAtIndex(i).objectReferenceValue = waterRenderers[i];
        so.ApplyModifiedProperties();

        Selection.activeGameObject = instance;
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[NightCastle] Applied IntroBridgeFarGround (isIntro={isIntro}) and upgraded {waterRenderers.Count} Water Reflection renderers.");
    }

    [MenuItem("Tools/NightCastle/Cleanup Intro Scene Legacy Rain & WorldLight", false, 43)]
    public static void CleanupIntroSceneConflicts()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[NightCastle] Cannot cleanup Intro scene in Play Mode.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return;

        int cleaned = 0;

        // 1. 기존 Rain 프리팹 인스턴스 비활성화
        GameObject legacyRain = GameObject.Find("Rain");
        if (legacyRain != null && legacyRain.activeSelf)
        {
            Undo.RecordObject(legacyRain, "Disable Legacy Rain In Intro");
            legacyRain.SetActive(false);
            cleaned++;
        }

        // 2. WorldLight의 WorldTime.WorldLight 스크립트만 비활성화 (Global Light 2D 자체는 다리/캐릭터용으로 유지)
        foreach (var wl in UnityEngine.Object.FindObjectsByType<WorldTime.WorldLight>(FindObjectsSortMode.None))
        {
            if (wl.enabled)
            {
                Undo.RecordObject(wl, "Disable WorldLight Script In Intro");
                wl.enabled = false;
                cleaned++;
            }

            var light2D = wl.GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>();
            if (light2D != null)
            {
                Undo.RecordObject(light2D, "Reset Intro Global Light2D To Neutral");
                light2D.color = Color.white;
                light2D.intensity = 1f;
            }
        }

        // 3. IntroBridgeFarGroundController 재생 시간을 NarrationController 총 시간(24초)에 동기화
        var introCtrl = UnityEngine.Object.FindFirstObjectByType<IntroBridgeFarGroundController>();
        var narration = UnityEngine.Object.FindFirstObjectByType<NarrationController>();
        if (introCtrl != null && narration != null)
        {
            float totalSec = narration.maxValue * (narration.fadeTime * 2f) + narration.endDelay;
            var so = new SerializedObject(introCtrl);
            so.FindProperty("playIntroSequence").boolValue = true;
            so.FindProperty("introDurationSec").floatValue = Mathf.Max(1f, totalSec);
            so.ApplyModifiedProperties();
            cleaned++;
        }

        if (cleaned > 0)
            EditorSceneManager.MarkSceneDirty(scene);

        Debug.Log($"[NightCastle] Intro scene cleanup completed ({cleaned} items updated). Save Intro.unity.");
    }

    // =========================================================================
    // Stage 3 Courtyard FarGround (Banquet Hall / Courtyard)
    // =========================================================================

    [MenuItem("Tools/NightCastle/Setup Stage3 Courtyard FarGround (Textures + Materials + Prefab)", false, 50)]
    public static void SetupStage3CourtyardAll()
    {
        SetupStage3CourtyardTextures();
        AssetDatabase.Refresh();
        CreateStage3CourtyardMaterialsAndPrefab();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[NightCastle] Stage3 Courtyard FarGround full setup complete (Textures, Materials, Prefab).");
    }

    [MenuItem("Tools/NightCastle/Setup Stage3 Courtyard FarGround Textures", false, 51)]
    public static void SetupStage3CourtyardTextures()
    {
        string bgDir = Stage3RootPath + "/Backgrounds";
        string[] clampFiles =
        {
            "sky_gradient_day_320x180.png",
            "sky_gradient_evening_320x180.png",
            "sky_gradient_night_320x180.png",
            "near_right_spire_day_320x180.png",
            "near_right_spire_evening_320x180.png",
            "near_right_spire_night_320x180.png"
        };
        string[] repeatFiles =
        {
            "mountains_mist_day_320x180.png",
            "mountains_mist_evening_320x180.png",
            "mountains_mist_night_320x180.png",
            "far_outer_walls_day_320x180.png",
            "far_outer_walls_evening_320x180.png",
            "far_outer_walls_night_320x180.png",
            "mid_castle_facilities_day_320x180.png",
            "mid_castle_facilities_evening_320x180.png",
            "mid_castle_facilities_night_320x180.png"
        };

        foreach (string f in clampFiles)
            ConfigurePixelTexture(bgDir + "/" + f, TextureWrapMode.Clamp, sRGB: true, isSprite: false);
        foreach (string f in repeatFiles)
            ConfigurePixelTexture(bgDir + "/" + f, TextureWrapMode.Repeat, sRGB: true, isSprite: false);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[NightCastle] Stage3 Courtyard textures configured (Point / Uncompressed / No MipMaps).");
    }

    [MenuItem("Tools/NightCastle/Swap To Stage3 Courtyard In Active Scene (Safe Rollback)", false, 52)]
    public static void SwapStage3CourtyardInActiveScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[NightCastle] Cannot swap Stage3 Courtyard FarGround in Play Mode.");
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Stage3PrefabPath);
        if (prefab == null)
        {
            SetupStage3CourtyardAll();
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Stage3PrefabPath);
        }

        SwapActiveSceneFarGroundWithPrefab(prefab, "DynamicFarGround_Stage3Courtyard");
    }

    // =========================================================================
    // Unified Scroll Judder & Water Reflection Hotfix
    // =========================================================================

    [MenuItem("Tools/NightCastle/Optimize Scroll & Water Reflection (Hotfix)", false, 60)]
    public static void OptimizeScrollAndWaterReflectionHotfix()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[NightCastle] Cannot run Scroll & Water Reflection Hotfix in Play Mode.");
            return;
        }

        int updatedPrefabs = 0;
        int updatedSceneInstances = 0;

        // 1. Water Reflection.prefab 최적화 (PPU 64 -> 16, 화면 밖 컬링 활성화)
        const string waterPrefabPath = "Assets/Water Reflection/Prefabs/Water Reflection.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(waterPrefabPath) != null)
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(waterPrefabPath);
            try
            {
                bool dirty = false;
                foreach (var wr in prefabRoot.GetComponentsInChildren<WaterReflection>(true))
                {
                    var so = new SerializedObject(wr);
                    var ppuProp = so.FindProperty("pixelsPerUnit");
                    var cullProp = so.FindProperty("enableOffscreenCulling");
                    var marginProp = so.FindProperty("cullingMarginUnits");

                    if (ppuProp != null && ppuProp.intValue != 16)
                    {
                        ppuProp.intValue = 16;
                        dirty = true;
                    }
                    if (cullProp != null && !cullProp.boolValue)
                    {
                        cullProp.boolValue = true;
                        dirty = true;
                    }
                    if (marginProp != null && !Mathf.Approximately(marginProp.floatValue, 2.5f))
                    {
                        marginProp.floatValue = 2.5f;
                        dirty = true;
                    }

                    if (dirty)
                        so.ApplyModifiedPropertiesWithoutUndo();
                }

                if (dirty)
                {
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, waterPrefabPath);
                    updatedPrefabs++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        // 2. 원경 프리팹들의 snapRootToPixelGrid = false 확인·저장
        string[] farGroundPrefabs =
        {
            PrefabPath,
            IntroPrefabPath,
            Stage4PrefabPath,
            Stage3PrefabPath,
            "Assets/Resources/Prefabs/Farground/stage1_1/FarGround.prefab",
            "Assets/Resources/Prefabs/Farground/stage1_2/FarGround.prefab",
            "Assets/Resources/Prefabs/Farground/stage4_1/FarGround.prefab",
            "Assets/Resources/Prefabs/Farground/stage4_2/FarGround.prefab"
        };

        foreach (string path in farGroundPrefabs)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                continue;

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool dirty = false;

                foreach (var ctrl in prefabRoot.GetComponentsInChildren<IntroBridgeFarGroundController>(true))
                {
                    var so = new SerializedObject(ctrl);
                    var snapProp = so.FindProperty("snapRootToPixelGrid");
                    if (snapProp != null && snapProp.boolValue)
                    {
                        snapProp.boolValue = false;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        dirty = true;
                    }
                }

                foreach (var ctrl in prefabRoot.GetComponentsInChildren<DynamicFarGroundController>(true))
                {
                    var so = new SerializedObject(ctrl);
                    var snapProp = so.FindProperty("snapRootToPixelGrid");
                    if (snapProp != null && snapProp.boolValue)
                    {
                        snapProp.boolValue = false;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        dirty = true;
                    }
                }

                if (dirty)
                {
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
                    updatedPrefabs++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        // 3. 현재 열린 씬의 WaterReflection 및 원경 인스턴스 오버라이드 정리
        Scene scene = SceneManager.GetActiveScene();
        if (scene.IsValid())
        {
            foreach (var wr in UnityEngine.Object.FindObjectsByType<WaterReflection>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(wr);
                var ppuProp = so.FindProperty("pixelsPerUnit");
                var cullProp = so.FindProperty("enableOffscreenCulling");
                var marginProp = so.FindProperty("cullingMarginUnits");

                bool changed = false;
                if (ppuProp != null && ppuProp.intValue != 16)
                {
                    ppuProp.intValue = 16;
                    changed = true;
                }
                if (cullProp != null && !cullProp.boolValue)
                {
                    cullProp.boolValue = true;
                    changed = true;
                }
                if (marginProp != null && !Mathf.Approximately(marginProp.floatValue, 2.5f))
                {
                    marginProp.floatValue = 2.5f;
                    changed = true;
                }

                if (changed)
                {
                    Undo.RecordObject(wr, "Optimize WaterReflection Instance");
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(wr);
                    updatedSceneInstances++;
                }
            }

            foreach (var ctrl in UnityEngine.Object.FindObjectsByType<IntroBridgeFarGroundController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(ctrl);
                var snapProp = so.FindProperty("snapRootToPixelGrid");
                if (snapProp != null && snapProp.boolValue)
                {
                    Undo.RecordObject(ctrl, "Disable Root Pixel Snap");
                    snapProp.boolValue = false;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(ctrl);
                    updatedSceneInstances++;
                }
            }

            foreach (var ctrl in UnityEngine.Object.FindObjectsByType<DynamicFarGroundController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(ctrl);
                var snapProp = so.FindProperty("snapRootToPixelGrid");
                if (snapProp != null && snapProp.boolValue)
                {
                    Undo.RecordObject(ctrl, "Disable Root Pixel Snap");
                    snapProp.boolValue = false;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(ctrl);
                    updatedSceneInstances++;
                }
            }

            if (updatedSceneInstances > 0)
                EditorSceneManager.MarkSceneDirty(scene);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[NightCastle] Scroll & Water Reflection Hotfix complete: {updatedPrefabs} prefab(s) updated, {updatedSceneInstances} active scene instance(s) updated.");
    }

    // =========================================================================
    // Batchmode Entry Points
    // =========================================================================

    public static void ExecuteBatchSetup()
    {
        try
        {
            SetupAll();
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            EditorApplication.Exit(1);
        }
    }

    public static void ExecuteBatchStage4Setup()
    {
        try
        {
            SetupStage4SpireAll();
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            EditorApplication.Exit(1);
        }
    }

    public static void ExecuteBatchIntroBridgeSetup()
    {
        try
        {
            SetupIntroBridgeAll();
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            EditorApplication.Exit(1);
        }
    }

    public static void ExecuteBatchStage3Setup()
    {
        try
        {
            SetupStage3CourtyardAll();
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            EditorApplication.Exit(1);
        }
    }

    public static void ExecuteBatchStage3SetupAndSwapScenes()
    {
        try
        {
            SetupStage3CourtyardAll();
            string[] targetScenes =
            {
                "Assets/Scenes/Stage3_1.unity",
                "Assets/Scenes/Stage3_2.unity",
                "Assets/Scenes/Stage3_3.unity"
            };
            foreach (string scenePath in targetScenes)
            {
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                SwapStage3CourtyardInActiveScene();
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[NightCastle] Saved scene with Stage3 Courtyard FarGround: {scenePath}");
            }
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            EditorApplication.Exit(1);
        }
    }

    // =========================================================================
    // Builders & Helpers
    // =========================================================================

    private static void CreateIntroBridgeMaterialsAndPrefab()
    {
        EnsureFolder("Assets/Materials", "FarGround");
        EnsureFolder("Assets/Materials", "FarGround_IntroBridge");
        EnsureFolder("Assets/Resources/Prefabs", "Farground");

        Mesh quad20x14 = CreateOrUpdateQuadMeshAt(IntroQuadMeshPath, "FarGroundQuad_20x14", 20f, 14f);
        Mesh quad20x11_25 = CreateOrUpdateQuadMesh(20f, 11.25f);

        Material matSky = CreateOrUpdateSkyMaterial(
            IntroMatPath + "/Mat_Intro_Sky.mat",
            IntroRootPath + "/Backgrounds/layer6_sky_day_320x224.png",
            IntroRootPath + "/Backgrounds/layer6_sky_dusk_320x224.png",
            IntroRootPath + "/Backgrounds/layer6_sky_night_320x224.png");

        Material matMtn = CreateOrUpdateSkyMaterial(
            IntroMatPath + "/Mat_Intro_Mountains.mat",
            IntroRootPath + "/Backgrounds/layer3_mountains_day_320x224.png",
            IntroRootPath + "/Backgrounds/layer3_mountains_dusk_320x224.png",
            IntroRootPath + "/Backgrounds/layer3_mountains_night_320x224.png");

        Material matHorCld = CreateOrUpdateCloudMaterial(
            IntroMatPath + "/Mat_Intro_HorizonClouds.mat",
            IntroRootPath + "/Clouds/LuminanceIndex/layer5_horizon_clouds_index_320x224.png",
            0.30f);

        Material matUpCld = CreateOrUpdateCloudMaterial(
            IntroMatPath + "/Mat_Intro_UpperClouds.mat",
            IntroRootPath + "/Clouds/LuminanceIndex/layer4_upper_clouds_index_320x224.png",
            0.14f);

        Shader tintShader = Shader.Find(IntroTintShaderName);
        if (tintShader == null)
            throw new InvalidOperationException($"Shader not found: {IntroTintShaderName}");

        Material matTrees = LoadOrCreateMaterial(IntroMatPath + "/Mat_Intro_Trees.mat", tintShader);
        matTrees.SetTexture("_MainTex", LoadRequired<Texture2D>(IntroRootPath + "/Backgrounds/layer2_trees_320x224.png"));
        matTrees.SetFloat("_TexWidthPx", 320f);
        matTrees.SetFloat("_GlobalAlpha", 1f);
        EditorUtility.SetDirty(matTrees);

        Material matWalls = LoadOrCreateMaterial(IntroMatPath + "/Mat_Intro_RuinedWalls.mat", tintShader);
        matWalls.SetTexture("_MainTex", LoadRequired<Texture2D>(IntroRootPath + "/Backgrounds/layer1_ruined_walls_320x224.png"));
        matWalls.SetFloat("_TexWidthPx", 320f);
        matWalls.SetFloat("_GlobalAlpha", 1f);
        EditorUtility.SetDirty(matWalls);

        Material matRFar = CreateOrUpdateRainMaterial(
            IntroMatPath + "/Mat_Intro_RainFar.mat",
            IntroRootPath + "/Weather/intro_rain_far_diagonal_320x180.png");

        Material matRNear = CreateOrUpdateRainMaterial(
            IntroMatPath + "/Mat_Intro_RainNear.mat",
            IntroRootPath + "/Weather/intro_rain_near_heavy_320x180.png");

        Shader riverShader = Shader.Find(PixelRiverShaderName);
        if (riverShader == null)
            throw new InvalidOperationException($"Shader not found: {PixelRiverShaderName}");
        Material matRiver = LoadOrCreateMaterial(IntroMatPath + "/Mat_Intro_PixelRiver.mat", riverShader);
        EditorUtility.SetDirty(matRiver);

        GameObject root = new GameObject("IntroBridgeFarGround");
        try
        {
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var ctrl = root.AddComponent<IntroBridgeFarGroundController>();

            MeshRenderer rSky = CreateQuadChild(root.transform, "L0_Sky", quad20x14, matSky, -50, "Default");
            MeshRenderer rHorCld = CreateQuadChild(root.transform, "L1_HorizonClouds", quad20x14, matHorCld, -45, "Default");
            MeshRenderer rUpCld = CreateQuadChild(root.transform, "L2_UpperClouds", quad20x14, matUpCld, -40, "Default");
            MeshRenderer rMtn = CreateQuadChild(root.transform, "L3_Mountains", quad20x14, matMtn, -35, "Default");
            MeshRenderer rTrees = CreateQuadChild(root.transform, "L4_Trees", quad20x14, matTrees, -30, "Default");
            MeshRenderer rWalls = CreateQuadChild(root.transform, "L5_RuinedWalls", quad20x14, matWalls, -25, "Default");
            MeshRenderer rRFar = CreateQuadChild(root.transform, "L6_Rain_Far", quad20x11_25, matRFar, -15, "Default");
            MeshRenderer rRNear = CreateQuadChild(root.transform, "L7_Rain_Near", quad20x11_25, matRNear, 25, "Platform");

            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("skyRenderer").objectReferenceValue = rSky;
            so.FindProperty("horizonCloudsRenderer").objectReferenceValue = rHorCld;
            so.FindProperty("upperCloudsRenderer").objectReferenceValue = rUpCld;
            so.FindProperty("mountainsRenderer").objectReferenceValue = rMtn;
            so.FindProperty("treesRenderer").objectReferenceValue = rTrees;
            so.FindProperty("ruinedWallsRenderer").objectReferenceValue = rWalls;
            so.FindProperty("rainFarRenderer").objectReferenceValue = rRFar;
            so.FindProperty("rainNearRenderer").objectReferenceValue = rRNear;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, IntroPrefabPath);
            Debug.Log($"[NightCastle] IntroBridgeFarGround prefab created -> {IntroPrefabPath}");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void CreateStage4SpireMaterialsAndPrefab()
    {
        EnsureFolder("Assets/Materials", "FarGround");
        EnsureFolder("Assets/Materials", "FarGround_Stage4_Spire");
        EnsureFolder("Assets/Resources/Prefabs", "Farground");

        Mesh quadMesh = CreateOrUpdateQuadMesh(20f, 11.25f);

        Material matSky = CreateOrUpdateSkyMaterial(
            Stage4MatPath + "/Mat_S4_Sky.mat",
            Stage4RootPath + "/Backgrounds/sky_gradient_day_320x180.png",
            Stage4RootPath + "/Backgrounds/sky_gradient_evening_320x180.png",
            Stage4RootPath + "/Backgrounds/sky_gradient_night_320x180.png");

        Material matSea = CreateOrUpdateSkyMaterial(
            Stage4MatPath + "/Mat_S4_CloudSeaPeaks.mat",
            Stage4RootPath + "/Backgrounds/cloudsea_peaks_day_320x180.png",
            Stage4RootPath + "/Backgrounds/cloudsea_peaks_evening_320x180.png",
            Stage4RootPath + "/Backgrounds/cloudsea_peaks_night_320x180.png");

        Material matC1 = CreateOrUpdateCloudMaterial(
            Stage4MatPath + "/Mat_S4_Cloud_Upper.mat",
            Stage4RootPath + "/Clouds/LuminanceIndex/clouds_tier1_upper_windswept_index_320x180.png",
            0.10f);

        Material matC2 = CreateOrUpdateCloudMaterial(
            Stage4MatPath + "/Mat_S4_Cloud_Mid.mat",
            Stage4RootPath + "/Clouds/LuminanceIndex/clouds_tier2_mid_thunderhead_index_320x180.png",
            0.14f);

        Material matC3 = CreateOrUpdateCloudMaterial(
            Stage4MatPath + "/Mat_S4_Cloud_Low.mat",
            Stage4RootPath + "/Clouds/LuminanceIndex/clouds_tier3_low_gust_index_320x180.png",
            0.30f);

        Material matRFar = CreateOrUpdateRainMaterial(
            Stage4MatPath + "/Mat_S4_Rain_Far.mat",
            Stage4RootPath + "/Weather/rain_far_diagonal_320x180.png");

        Material matRNear = CreateOrUpdateRainMaterial(
            Stage4MatPath + "/Mat_S4_Rain_Near.mat",
            Stage4RootPath + "/Weather/rain_near_heavy_320x180.png");

        Material spriteUnlit = ResolveSpriteUnlitMaterial(Stage4MatPath + "/Mat_S4_SpriteUnlit.mat");

        GameObject root = new GameObject("DynamicFarGround_Stage4Spire");
        try
        {
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var ctrl = root.AddComponent<DynamicFarGroundController>();

            MeshRenderer rSky = CreateQuadChild(root.transform, "L0_Sky", quadMesh, matSky, -50);

            SpriteRenderer srStarA = CreateSpriteChild(
                root.transform, "L1_Stars_A",
                HighSkyCelestialPath + "/stars_phase_a_320x100.png",
                spriteUnlit, -45, new Vector3(0f, 2.5f, 0f));

            SpriteRenderer srStarB = CreateSpriteChild(
                root.transform, "L1_Stars_B",
                HighSkyCelestialPath + "/stars_phase_b_320x100.png",
                spriteUnlit, -45, new Vector3(0f, 2.5f, 0f));

            Transform sunGroup = CreateGroupChild(root.transform, "L2_SunGroup");
            SpriteRenderer srSunGlow = CreateSpriteChild(
                sunGroup, "L2_SunGlow",
                HighSkyCelestialPath + "/sun_glow_32x32.png",
                spriteUnlit, -41, Vector3.zero);
            SpriteRenderer srSunDisc = CreateSpriteChild(
                sunGroup, "L2_Sun",
                HighSkyCelestialPath + "/sun_disc_16x16.png",
                spriteUnlit, -40, Vector3.zero);

            Transform moonGroup = CreateGroupChild(root.transform, "L2_MoonGroup");
            SpriteRenderer srMoonGlow = CreateSpriteChild(
                moonGroup, "L2_MoonGlow",
                HighSkyCelestialPath + "/moon_glow_32x32.png",
                spriteUnlit, -41, Vector3.zero);
            SpriteRenderer srMoonDisc = CreateSpriteChild(
                moonGroup, "L2_Moon",
                HighSkyCelestialPath + "/moon_full_16x16.png",
                spriteUnlit, -40, Vector3.zero);

            Sprite boltA = LoadRequired<Sprite>(Stage4RootPath + "/Weather/lightning_bolt_a_64x128.png");
            Sprite boltB = LoadRequired<Sprite>(Stage4RootPath + "/Weather/lightning_bolt_b_64x128.png");
            SpriteRenderer srBolt = CreateSpriteChild(
                root.transform, "L2_5_LightningBolt",
                Stage4RootPath + "/Weather/lightning_bolt_a_64x128.png",
                spriteUnlit, -38, new Vector3(0f, 1.375f, 0f));
            srBolt.enabled = false;

            MeshRenderer rC1 = CreateQuadChild(root.transform, "L3_Cloud_Upper", quadMesh, matC1, -35);
            MeshRenderer rC2 = CreateQuadChild(root.transform, "L4_Cloud_Mid", quadMesh, matC2, -30);
            MeshRenderer rC3 = CreateQuadChild(root.transform, "L5_Cloud_Low", quadMesh, matC3, -25);
            MeshRenderer rSea = CreateQuadChild(root.transform, "L6_CloudSea_Peaks", quadMesh, matSea, -20);
            MeshRenderer rRainFar = CreateQuadChild(root.transform, "L7_Rain_Far", quadMesh, matRFar, -15);
            MeshRenderer rRainNear = CreateQuadChild(root.transform, "L8_Rain_Near", quadMesh, matRNear, -10);

            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("skyRenderer").objectReferenceValue = rSky;
            so.FindProperty("mountainsRenderer").objectReferenceValue = rSea;
            so.FindProperty("starsPhaseA").objectReferenceValue = srStarA;
            so.FindProperty("starsPhaseB").objectReferenceValue = srStarB;
            so.FindProperty("sunGroup").objectReferenceValue = sunGroup;
            so.FindProperty("sunDisc").objectReferenceValue = srSunDisc;
            so.FindProperty("sunGlow").objectReferenceValue = srSunGlow;
            so.FindProperty("moonGroup").objectReferenceValue = moonGroup;
            so.FindProperty("moonDisc").objectReferenceValue = srMoonDisc;
            so.FindProperty("moonGlow").objectReferenceValue = srMoonGlow;
            so.FindProperty("enableStormWeather").boolValue = true;
            so.FindProperty("useStormCloudPalette").boolValue = true;
            so.FindProperty("lightningBoltRenderer").objectReferenceValue = srBolt;

            SerializedProperty boltsProp = so.FindProperty("lightningBoltSprites");
            boltsProp.arraySize = 2;
            boltsProp.GetArrayElementAtIndex(0).objectReferenceValue = boltA;
            boltsProp.GetArrayElementAtIndex(1).objectReferenceValue = boltB;

            SerializedProperty cloudsProp = so.FindProperty("cloudLayers");
            cloudsProp.arraySize = 3;
            SetCloudElement(cloudsProp.GetArrayElementAtIndex(0), rC1, 0.06f, -4.5f, 0.10f, 0f, 1.0f, 2.8f);
            SetCloudElement(cloudsProp.GetArrayElementAtIndex(1), rC2, 0.12f, -8.5f, 0.14f, 26f, 0.55f, 2.8f);
            SetCloudElement(cloudsProp.GetArrayElementAtIndex(2), rC3, 0.18f, -13.5f, 0.30f, 0f, 0.18f, 2.8f);

            SerializedProperty rainsProp = so.FindProperty("rainLayers");
            rainsProp.arraySize = 2;
            SetRainElement(rainsProp.GetArrayElementAtIndex(0), rRainFar, 0.24f, new Vector2(-40f, 70f), 0.12f, 0.42f);
            SetRainElement(rainsProp.GetArrayElementAtIndex(1), rRainNear, 0.30f, new Vector2(-80f, 140f), 0.30f, 0.72f);

            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, Stage4PrefabPath);
            Debug.Log($"[NightCastle] Stage4 Spire FarGround prefab created -> {Stage4PrefabPath}");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void CreateStage3CourtyardMaterialsAndPrefab()
    {
        EnsureFolder("Assets/Materials", "FarGround");
        EnsureFolder("Assets/Materials", "FarGround_Stage3_Courtyard");
        EnsureFolder("Assets/Resources/Prefabs", "Farground");

        Mesh quadMesh = CreateOrUpdateQuadMesh(20f, 11.25f);
        string bgDir = Stage3RootPath + "/Backgrounds";

        Material matSky = CreateOrUpdateSkyMaterial(
            Stage3MatPath + "/Mat_S3_Sky.mat",
            bgDir + "/sky_gradient_day_320x180.png",
            bgDir + "/sky_gradient_evening_320x180.png",
            bgDir + "/sky_gradient_night_320x180.png");

        Material matMtn = CreateOrUpdateSkyMaterial(
            Stage3MatPath + "/Mat_S3_MountainsMist.mat",
            bgDir + "/mountains_mist_day_320x180.png",
            bgDir + "/mountains_mist_evening_320x180.png",
            bgDir + "/mountains_mist_night_320x180.png");

        Material matFarWalls = CreateOrUpdateSkyMaterial(
            Stage3MatPath + "/Mat_S3_FarOuterWalls.mat",
            bgDir + "/far_outer_walls_day_320x180.png",
            bgDir + "/far_outer_walls_evening_320x180.png",
            bgDir + "/far_outer_walls_night_320x180.png");

        Material matMidCastle = CreateOrUpdateSkyMaterial(
            Stage3MatPath + "/Mat_S3_MidCastleFacilities.mat",
            bgDir + "/mid_castle_facilities_day_320x180.png",
            bgDir + "/mid_castle_facilities_evening_320x180.png",
            bgDir + "/mid_castle_facilities_night_320x180.png");

        Material matNearSpire = CreateOrUpdateSkyMaterial(
            Stage3MatPath + "/Mat_S3_NearRightSpire.mat",
            bgDir + "/near_right_spire_day_320x180.png",
            bgDir + "/near_right_spire_evening_320x180.png",
            bgDir + "/near_right_spire_night_320x180.png");

        // 기존 HighSky 구름 명도 인덱스 재사용 (sRGB OFF 유지)
        Material matC1 = CreateOrUpdateCloudMaterial(
            Stage3MatPath + "/Mat_S3_Cloud_Upper.mat",
            RootPath + "/Clouds/LuminanceIndex/clouds_tier1_upper_wispy_index_320x180.png",
            0.08f);

        Material matC2 = CreateOrUpdateCloudMaterial(
            Stage3MatPath + "/Mat_S3_Cloud_Mid.mat",
            RootPath + "/Clouds/LuminanceIndex/clouds_tier2_mid_cumulus_index_320x180.png",
            0.14f);

        Material spriteUnlit = ResolveSpriteUnlitMaterial(Stage3MatPath + "/Mat_S3_SpriteUnlit.mat");

        GameObject root = new GameObject("DynamicFarGround_Stage3Courtyard");
        try
        {
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var ctrl = root.AddComponent<DynamicFarGroundController>();

            // L0 ~ L2: 하늘, 별, 태양/달 (HighSky 공용 천체)
            MeshRenderer rSky = CreateQuadChild(root.transform, "L0_Sky", quadMesh, matSky, -50);

            SpriteRenderer srStarA = CreateSpriteChild(
                root.transform, "L1_Stars_A",
                HighSkyCelestialPath + "/stars_phase_a_320x100.png",
                spriteUnlit, -45, new Vector3(0f, 2.125f, 0f));

            SpriteRenderer srStarB = CreateSpriteChild(
                root.transform, "L1_Stars_B",
                HighSkyCelestialPath + "/stars_phase_b_320x100.png",
                spriteUnlit, -45, new Vector3(0f, 2.125f, 0f));

            Transform sunGroup = CreateGroupChild(root.transform, "L2_SunGroup");
            SpriteRenderer srSunGlow = CreateSpriteChild(sunGroup, "L2_SunGlow", HighSkyCelestialPath + "/sun_glow_32x32.png", spriteUnlit, -41, Vector3.zero);
            SpriteRenderer srSunDisc = CreateSpriteChild(sunGroup, "L2_Sun", HighSkyCelestialPath + "/sun_disc_16x16.png", spriteUnlit, -40, Vector3.zero);

            Transform moonGroup = CreateGroupChild(root.transform, "L2_MoonGroup");
            SpriteRenderer srMoonGlow = CreateSpriteChild(moonGroup, "L2_MoonGlow", HighSkyCelestialPath + "/moon_glow_32x32.png", spriteUnlit, -41, Vector3.zero);
            SpriteRenderer srMoonDisc = CreateSpriteChild(moonGroup, "L2_Moon", HighSkyCelestialPath + "/moon_full_16x16.png", spriteUnlit, -40, Vector3.zero);

            // L3 ~ L4: 상단/중단 4-Tone 구름
            MeshRenderer rC1 = CreateQuadChild(root.transform, "L3_Cloud_Upper", quadMesh, matC1, -35);
            MeshRenderer rC2 = CreateQuadChild(root.transform, "L4_Cloud_Mid", quadMesh, matC2, -30);
            rC2.transform.localPosition = new Vector3(0f, 0.25f, 0f);

            // L5: 원경 산맥 (외곽 성벽 뒤에서 봉우리가 보이도록 +14px = +0.875f 상승)
            MeshRenderer rMtn = CreateQuadChild(root.transform, "L5_Mountains_Mist", quadMesh, matMtn, -26);
            rMtn.transform.localPosition = new Vector3(0f, 0.875f, 0f);

            // L6 ~ L8: 외곽 성벽 -> 중경 성 시설 -> 우측 근경 첨탑 기둥
            MeshRenderer rFarWalls = CreateQuadChild(root.transform, "L6_Far_OuterWalls", quadMesh, matFarWalls, -22);
            MeshRenderer rMidCastle = CreateQuadChild(root.transform, "L7_Mid_CastleFacilities", quadMesh, matMidCastle, -18);
            MeshRenderer rNearSpire = CreateQuadChild(root.transform, "L8_Near_RightSpire", quadMesh, matNearSpire, -14);

            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("skyRenderer").objectReferenceValue = rSky;
            so.FindProperty("mountainsRenderer").objectReferenceValue = rMtn;
            so.FindProperty("starsPhaseA").objectReferenceValue = srStarA;
            so.FindProperty("starsPhaseB").objectReferenceValue = srStarB;
            so.FindProperty("sunGroup").objectReferenceValue = sunGroup;
            so.FindProperty("sunDisc").objectReferenceValue = srSunDisc;
            so.FindProperty("sunGlow").objectReferenceValue = srSunGlow;
            so.FindProperty("moonGroup").objectReferenceValue = moonGroup;
            so.FindProperty("moonDisc").objectReferenceValue = srMoonDisc;
            so.FindProperty("moonGlow").objectReferenceValue = srMoonGlow;
            so.FindProperty("snapRootToPixelGrid").boolValue = false;

            var stormProp = so.FindProperty("enableStormWeather");
            if (stormProp != null) stormProp.boolValue = false;
            var stormCloudProp = so.FindProperty("useStormCloudPalette");
            if (stormCloudProp != null) stormCloudProp.boolValue = false;

            // 구름 2단 배치 (상단/중단)
            SerializedProperty cloudsProp = so.FindProperty("cloudLayers");
            cloudsProp.arraySize = 2;
            SetCloudElement(cloudsProp.GetArrayElementAtIndex(0), rC1, 0.06f, 0.6f, 0.08f, 0f, 1.0f, 1.0f);
            SetCloudElement(cloudsProp.GetArrayElementAtIndex(1), rC2, 0.12f, 1.2f, 0.14f, 0f, 1.0f, 1.0f);

            // 추가 건축 크로스페이드 레이어 3종
            SerializedProperty extraProp = so.FindProperty("extraCrossfadeLayers");
            extraProp.arraySize = 3;

            var e0 = extraProp.GetArrayElementAtIndex(0);
            e0.FindPropertyRelative("renderer").objectReferenceValue = rFarWalls;
            e0.FindPropertyRelative("parallaxFactor").floatValue = 0.14f;
            e0.FindPropertyRelative("useClampedLocalSway").boolValue = false;

            var e1 = extraProp.GetArrayElementAtIndex(1);
            e1.FindPropertyRelative("renderer").objectReferenceValue = rMidCastle;
            e1.FindPropertyRelative("parallaxFactor").floatValue = 0.24f;
            e1.FindPropertyRelative("useClampedLocalSway").boolValue = false;

            var e2 = extraProp.GetArrayElementAtIndex(2);
            e2.FindPropertyRelative("renderer").objectReferenceValue = rNearSpire;
            e2.FindPropertyRelative("parallaxFactor").floatValue = 0f;
            e2.FindPropertyRelative("useClampedLocalSway").boolValue = true;
            e2.FindPropertyRelative("maxSwayPixels").floatValue = 5f;
            e2.FindPropertyRelative("swaySensitivity").floatValue = 0.035f;

            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, Stage3PrefabPath);
            Debug.Log($"[NightCastle] Stage3 Courtyard FarGround prefab created -> {Stage3PrefabPath}");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void ConfigurePixelTexture(string path, TextureWrapMode wrapMode, bool sRGB, bool isSprite)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[NightCastle] TextureImporter not found at: {path}");
            return;
        }

        importer.textureType = isSprite ? TextureImporterType.Sprite : TextureImporterType.Default;
        importer.spritePixelsPerUnit = 16f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.wrapMode = wrapMode;
        importer.sRGBTexture = sRGB;
        importer.alphaIsTransparency = !path.Contains("sky_gradient_");
        importer.SaveAndReimport();
    }

    private static void SwapActiveSceneFarGroundWithPrefab(GameObject prefab, string instanceName)
    {
        if (prefab == null)
        {
            Debug.LogError($"[NightCastle] Prefab is null for '{instanceName}'.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return;

        int disabledCount = 0;

        foreach (var existing in UnityEngine.Object.FindObjectsByType<DynamicFarGroundController>(FindObjectsSortMode.None))
        {
            if (existing == null || !existing.gameObject.activeSelf) continue;
            Undo.RecordObject(existing.gameObject, "Disable Previous DynamicFarGround");
            if (!existing.gameObject.name.EndsWith("_LegacyBackup", StringComparison.Ordinal))
                existing.gameObject.name += "_LegacyBackup";
            existing.gameObject.SetActive(false);
            disabledCount++;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name.IndexOf("FarGround", StringComparison.OrdinalIgnoreCase) >= 0 && root.activeSelf)
            {
                Undo.RecordObject(root, "Disable Legacy FarGround");
                if (!root.name.EndsWith("_LegacyBackup", StringComparison.Ordinal))
                    root.name += "_LegacyBackup";
                root.SetActive(false);
                disabledCount++;
            }
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = instanceName;
        instance.transform.position = Vector3.zero;
        Undo.RegisterCreatedObjectUndo(instance, $"Instantiate {instanceName}");
        Selection.activeGameObject = instance;
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[NightCastle] Scene '{scene.name}': swapped to {instanceName} (disabled {disabledCount} legacy object(s) as _LegacyBackup).");
    }

    private static Mesh CreateOrUpdateQuadMesh(float width, float height)
    {
        return CreateOrUpdateQuadMeshAt(QuadMeshPath, "FarGroundQuad_20x11_25", width, height);
    }

    private static Mesh CreateOrUpdateQuadMeshAt(string assetPath, string meshName, float width, float height)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        bool isNew = mesh == null;
        if (isNew)
        {
            mesh = new Mesh { name = meshName };
        }
        else
        {
            mesh.Clear();
        }

        float hw = width * 0.5f;
        float hh = height * 0.5f;
        mesh.vertices = new[]
        {
            new Vector3(-hw, -hh, 0f),
            new Vector3( hw, -hh, 0f),
            new Vector3(-hw,  hh, 0f),
            new Vector3( hw,  hh, 0f),
        };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
        };
        mesh.normals = new[]
        {
            Vector3.back,
            Vector3.back,
            Vector3.back,
            Vector3.back,
        };
        mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        mesh.RecalculateBounds();

        if (isNew)
        {
            AssetDatabase.CreateAsset(mesh, assetPath);
        }
        else
        {
            EditorUtility.SetDirty(mesh);
        }

        return mesh;
    }

    private static Material CreateOrUpdateSkyMaterial(string matPath, string dayTexPath, string eveTexPath, string nightTexPath)
    {
        Shader shader = Shader.Find(SkyShaderName);
        if (shader == null)
            throw new InvalidOperationException($"Shader not found: {SkyShaderName}");

        Material mat = LoadOrCreateMaterial(matPath, shader);
        mat.SetTexture("_DayTex", LoadRequired<Texture2D>(dayTexPath));
        mat.SetTexture("_EveTex", LoadRequired<Texture2D>(eveTexPath));
        mat.SetTexture("_NightTex", LoadRequired<Texture2D>(nightTexPath));
        mat.SetFloat("_DayWeight", 1f);
        mat.SetFloat("_EveWeight", 0f);
        mat.SetFloat("_NightWeight", 0f);
        mat.SetFloat("_DawnTintStrength", 0f);
        mat.SetFloat("_FlashStrength", 0f);
        mat.SetFloat("_GlobalAlpha", 1f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateCloudMaterial(string matPath, string indexTexPath, float hazeAmount)
    {
        Shader shader = Shader.Find(CloudShaderName);
        if (shader == null)
            throw new InvalidOperationException($"Shader not found: {CloudShaderName}");

        Material mat = LoadOrCreateMaterial(matPath, shader);
        mat.SetTexture("_MainTex", LoadRequired<Texture2D>(indexTexPath));
        mat.SetFloat("_HazeAmount", hazeAmount);
        mat.SetFloat("_TexWidthPx", 320f);
        mat.SetFloat("_GlobalAlpha", 1f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateRainMaterial(string matPath, string rainTexPath)
    {
        Shader shader = Shader.Find(RainShaderName);
        if (shader == null)
            throw new InvalidOperationException($"Shader not found: {RainShaderName}");

        Material mat = LoadOrCreateMaterial(matPath, shader);
        mat.SetTexture("_MainTex", LoadRequired<Texture2D>(rainTexPath));
        mat.SetVector("_TexSizePx", new Vector4(320f, 180f, 0f, 0f));
        mat.SetFloat("_RainAlpha", 0f);
        mat.SetFloat("_FlashBoost", 0f);
        mat.SetFloat("_GlobalAlpha", 1f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material ResolveSpriteUnlitMaterial(string fallbackMatPath)
    {
        Material spriteUnlit = AssetDatabase.LoadAssetAtPath<Material>(SpriteUnlitMatPath);
        if (spriteUnlit != null) return spriteUnlit;

        Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (s != null) return LoadOrCreateMaterial(fallbackMatPath, s);

        return AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
    }

    private static Material LoadOrCreateMaterial(string matPath, Shader shader)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else
        {
            mat.shader = shader;
        }
        return mat;
    }

    private static void BuildPrefab(
        Mesh quadMesh,
        Material matSky,
        Material matMountains,
        Material matCloudUpper,
        Material matCloudMid,
        Material matCloudLow)
    {
        Material spriteUnlit = ResolveSpriteUnlitMaterial(MaterialsDir + "/Mat_FG_SpriteUnlit.mat");

        GameObject root = new GameObject("DynamicFarGround");
        try
        {
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var controller = root.AddComponent<DynamicFarGroundController>();

            MeshRenderer skyRenderer = CreateQuadChild(root.transform, "L0_Sky", quadMesh, matSky, -50);

            SpriteRenderer starsA = CreateSpriteChild(
                root.transform, "L1_Stars_A",
                HighSkyCelestialPath + "/stars_phase_a_320x100.png",
                spriteUnlit, -45, new Vector3(0f, 2.5f, 0f));

            SpriteRenderer starsB = CreateSpriteChild(
                root.transform, "L1_Stars_B",
                HighSkyCelestialPath + "/stars_phase_b_320x100.png",
                spriteUnlit, -45, new Vector3(0f, 2.5f, 0f));

            Transform sunGroup = CreateGroupChild(root.transform, "L2_SunGroup");
            SpriteRenderer sunGlow = CreateSpriteChild(
                sunGroup, "L2_SunGlow",
                HighSkyCelestialPath + "/sun_glow_32x32.png",
                spriteUnlit, -41, Vector3.zero);
            SpriteRenderer sunDisc = CreateSpriteChild(
                sunGroup, "L2_Sun",
                HighSkyCelestialPath + "/sun_disc_16x16.png",
                spriteUnlit, -40, Vector3.zero);

            Transform moonGroup = CreateGroupChild(root.transform, "L2_MoonGroup");
            SpriteRenderer moonGlow = CreateSpriteChild(
                moonGroup, "L2_MoonGlow",
                HighSkyCelestialPath + "/moon_glow_32x32.png",
                spriteUnlit, -41, Vector3.zero);
            SpriteRenderer moonDisc = CreateSpriteChild(
                moonGroup, "L2_Moon",
                HighSkyCelestialPath + "/moon_full_16x16.png",
                spriteUnlit, -40, Vector3.zero);

            MeshRenderer cloudUpper = CreateQuadChild(root.transform, "L3_Cloud_Upper", quadMesh, matCloudUpper, -35);
            MeshRenderer cloudMid = CreateQuadChild(root.transform, "L4_Cloud_Mid", quadMesh, matCloudMid, -30);
            MeshRenderer cloudLow = CreateQuadChild(root.transform, "L5_Cloud_Low", quadMesh, matCloudLow, -25);
            MeshRenderer mountainsRenderer = CreateQuadChild(root.transform, "L6_Mountains_Mist", quadMesh, matMountains, -20);

            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("skyRenderer").objectReferenceValue = skyRenderer;
            so.FindProperty("mountainsRenderer").objectReferenceValue = mountainsRenderer;
            so.FindProperty("starsPhaseA").objectReferenceValue = starsA;
            so.FindProperty("starsPhaseB").objectReferenceValue = starsB;
            so.FindProperty("sunGroup").objectReferenceValue = sunGroup;
            so.FindProperty("sunDisc").objectReferenceValue = sunDisc;
            so.FindProperty("sunGlow").objectReferenceValue = sunGlow;
            so.FindProperty("moonGroup").objectReferenceValue = moonGroup;
            so.FindProperty("moonDisc").objectReferenceValue = moonDisc;
            so.FindProperty("moonGlow").objectReferenceValue = moonGlow;
            so.FindProperty("enableStormWeather").boolValue = false;
            so.FindProperty("useStormCloudPalette").boolValue = false;

            SerializedProperty cloudLayersProp = so.FindProperty("cloudLayers");
            cloudLayersProp.arraySize = 3;
            SetCloudElement(cloudLayersProp.GetArrayElementAtIndex(0), cloudUpper, 0.06f, 0.6f, 0.08f, 0f, 1f, 1f);
            SetCloudElement(cloudLayersProp.GetArrayElementAtIndex(1), cloudMid, 0.12f, 1.2f, 0.15f, 0f, 1f, 1f);
            SetCloudElement(cloudLayersProp.GetArrayElementAtIndex(2), cloudLow, 0.18f, 1.8f, 0.25f, 0f, 1f, 1f);

            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log($"[NightCastle] Saved prefab: {PrefabPath}");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void SetCloudElement(
        SerializedProperty elem,
        Renderer r,
        float parallax,
        float drift,
        float haze,
        float dropPx,
        float minAlpha,
        float speedMult)
    {
        elem.FindPropertyRelative("renderer").objectReferenceValue = r;
        elem.FindPropertyRelative("parallaxFactor").floatValue = parallax;
        elem.FindPropertyRelative("autoDriftPxPerSec").floatValue = drift;
        elem.FindPropertyRelative("hazeAmount").floatValue = haze;
        elem.FindPropertyRelative("clearDayDropPx").floatValue = dropPx;
        elem.FindPropertyRelative("clearDayMinAlpha").floatValue = minAlpha;
        elem.FindPropertyRelative("stormSpeedMultiplier").floatValue = speedMult;
    }

    private static void SetRainElement(
        SerializedProperty elem,
        Renderer r,
        float parallax,
        Vector2 velocity,
        float threshold,
        float maxAlpha)
    {
        elem.FindPropertyRelative("renderer").objectReferenceValue = r;
        elem.FindPropertyRelative("parallaxFactor").floatValue = parallax;
        elem.FindPropertyRelative("uvVelocityPxPerSec").vector2Value = velocity;
        elem.FindPropertyRelative("appearThreshold").floatValue = threshold;
        elem.FindPropertyRelative("maxAlpha").floatValue = maxAlpha;
    }

    private static Transform CreateGroupChild(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go.transform;
    }

    private static MeshRenderer CreateQuadChild(Transform parent, string name, Mesh mesh, Material mat, int sortingOrder, string sortingLayerName = "Default")
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;

        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        mr.sortingLayerName = sortingLayerName;
        mr.sortingOrder = sortingOrder;
        return mr;
    }

    private static SpriteRenderer CreateSpriteChild(
        Transform parent,
        string name,
        string spritePath,
        Material mat,
        int sortingOrder,
        Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadRequired<Sprite>(spritePath);
        if (mat != null) sr.sharedMaterial = mat;
        sr.sortingLayerName = "Default";
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    private static T LoadRequired<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
            throw new InvalidOperationException($"Required {typeof(T).Name} not found at: {path}");
        return asset;
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        string full = $"{parent}/{folderName}";
        if (!AssetDatabase.IsValidFolder(full))
            AssetDatabase.CreateFolder(parent, folderName);
    }
}
#endif
