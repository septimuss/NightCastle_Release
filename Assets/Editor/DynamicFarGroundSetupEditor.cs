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
    private const string RootPath = "Assets/Resources/Images/FarGround_HighSky";
    private const string MaterialsDir = "Assets/Materials/FarGround";
    private const string PrefabsDir = "Assets/Prefabs";
    private const string QuadMeshPath = MaterialsDir + "/FarGroundQuad_20x11_25.asset";
    private const string PrefabPath = PrefabsDir + "/DynamicFarGround.prefab";

    private const string SkyShaderName = "NightCastle/URP2D/FarGroundSkyCrossfade";
    private const string CloudShaderName = "NightCastle/URP2D/FarGroundCloudPaletteParallax";
    private const string SpriteUnlitMatPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

    [MenuItem("Tools/NightCastle/Setup HighSky FarGround Textures")]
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

    [MenuItem("Tools/NightCastle/Setup HighSky FarGround (Textures + Materials + Prefab)")]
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

    [MenuItem("Tools/NightCastle/Swap FarGround In Active Scene (Safe Rollback)")]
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

    private static Mesh CreateOrUpdateQuadMesh(float width, float height)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(QuadMeshPath);
        bool isNew = mesh == null;
        if (isNew)
        {
            mesh = new Mesh { name = "FarGroundQuad_20x11_25" };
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
            AssetDatabase.CreateAsset(mesh, QuadMeshPath);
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
        Material spriteUnlit = AssetDatabase.LoadAssetAtPath<Material>(SpriteUnlitMatPath);
        if (spriteUnlit == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (s != null)
            {
                string fallbackPath = MaterialsDir + "/Mat_FG_SpriteUnlit.mat";
                spriteUnlit = LoadOrCreateMaterial(fallbackPath, s);
            }
        }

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
                RootPath + "/Celestial/stars_phase_a_320x100.png",
                spriteUnlit, -45, new Vector3(0f, 2.5f, 0f));

            SpriteRenderer starsB = CreateSpriteChild(
                root.transform, "L1_Stars_B",
                RootPath + "/Celestial/stars_phase_b_320x100.png",
                spriteUnlit, -45, new Vector3(0f, 2.5f, 0f));

            Transform sunGroup = CreateGroupChild(root.transform, "L2_SunGroup");
            SpriteRenderer sunGlow = CreateSpriteChild(
                sunGroup, "L2_SunGlow",
                RootPath + "/Celestial/sun_glow_32x32.png",
                spriteUnlit, -41, Vector3.zero);
            SpriteRenderer sunDisc = CreateSpriteChild(
                sunGroup, "L2_Sun",
                RootPath + "/Celestial/sun_disc_16x16.png",
                spriteUnlit, -40, Vector3.zero);

            Transform moonGroup = CreateGroupChild(root.transform, "L2_MoonGroup");
            SpriteRenderer moonGlow = CreateSpriteChild(
                moonGroup, "L2_MoonGlow",
                RootPath + "/Celestial/moon_glow_32x32.png",
                spriteUnlit, -41, Vector3.zero);
            SpriteRenderer moonDisc = CreateSpriteChild(
                moonGroup, "L2_Moon",
                RootPath + "/Celestial/moon_full_16x16.png",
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

            SerializedProperty cloudLayersProp = so.FindProperty("cloudLayers");
            cloudLayersProp.arraySize = 3;
            SetCloudElement(cloudLayersProp.GetArrayElementAtIndex(0), cloudUpper, 0.06f, 0.6f, 0.08f);
            SetCloudElement(cloudLayersProp.GetArrayElementAtIndex(1), cloudMid, 0.12f, 1.2f, 0.15f);
            SetCloudElement(cloudLayersProp.GetArrayElementAtIndex(2), cloudLow, 0.18f, 1.8f, 0.25f);

            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log($"[NightCastle] Saved prefab: {PrefabPath}");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void SetCloudElement(SerializedProperty elem, Renderer r, float parallax, float drift, float haze)
    {
        elem.FindPropertyRelative("renderer").objectReferenceValue = r;
        elem.FindPropertyRelative("parallaxFactor").floatValue = parallax;
        elem.FindPropertyRelative("autoDriftPxPerSec").floatValue = drift;
        elem.FindPropertyRelative("hazeAmount").floatValue = haze;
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

    private static MeshRenderer CreateQuadChild(Transform parent, string name, Mesh mesh, Material mat, int sortingOrder)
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
        mr.sortingLayerName = "Default";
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
