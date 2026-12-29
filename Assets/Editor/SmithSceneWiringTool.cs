#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using NightCastle.Tooling;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightCastle.Editor
{
    public static class SmithSceneWiringTool
    {
        private const string ScenePath = "Assets/Scenes/Smith.unity";

        [NCCommand("scene.smith", "Scene", "Smith 참조 연결", NCTab.Maintenance, NCAction.Change,
            "열린 씬을 닫고 Smith 씬을 단독으로 열어 매니저 참조 7개를 연결하고 씬을 저장합니다.", 10, Legacy = "Tools/Night Castle/Wire Smith Scene References")]
        public static void WireSmithSceneMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[SmithSceneWiringTool] Cannot run in Play Mode.");
                return;
            }

            if (!WireSmithScene())
            {
                Debug.LogError("[SmithSceneWiringTool] Wiring failed.");
            }
        }

        public static void ExecuteBatchWiring()
        {
            try
            {
                if (!WireSmithScene())
                {
                    EditorApplication.Exit(1);
                    return;
                }

                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        public static bool WireSmithScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[SmithSceneWiringTool] Failed to open scene: {ScenePath}");
                return false;
            }

            SmithManager smithManager = UnityEngine.Object.FindFirstObjectByType<SmithManager>(FindObjectsInactive.Include);
            if (smithManager == null)
            {
                Debug.LogError("[SmithSceneWiringTool] SmithManager not found in scene.");
                return false;
            }

            Transform root = smithManager.transform;

            GameObject weaponEnhanceInfo = FindChildGameObject(root, "WeaponEnhanceInfo");
            TMP_Text soulLabelText = FindChildComponent<TMP_Text>(root, "SoulPanel/Soul");
            Image infoIconImage = FindChildComponent<Image>(root, "WeaponEnhanceInfo/InfoTop/Icon");
            TMP_Text infoNameText = FindChildComponent<TMP_Text>(root, "WeaponEnhanceInfo/InfoTop/Name");
            TMP_Text levelLabelText = FindChildComponent<TMP_Text>(root, "WeaponEnhanceInfo/LevelInfo/Lable");
            TMP_Text levelValueText = FindChildComponent<TMP_Text>(root, "WeaponEnhanceInfo/LevelInfo/Value");
            TMP_Text statLinesText = FindChildComponent<TMP_Text>(root, "WeaponEnhanceInfo/StatLines/StatLinesText");

            var missing = new List<string>();
            Check(weaponEnhanceInfo, "WeaponEnhanceInfo", missing);
            Check(soulLabelText, "SoulPanel/Soul", missing);
            Check(infoIconImage, "WeaponEnhanceInfo/InfoTop/Icon", missing);
            Check(infoNameText, "WeaponEnhanceInfo/InfoTop/Name", missing);
            Check(levelLabelText, "WeaponEnhanceInfo/LevelInfo/Lable", missing);
            Check(levelValueText, "WeaponEnhanceInfo/LevelInfo/Value", missing);
            Check(statLinesText, "WeaponEnhanceInfo/StatLines/StatLinesText", missing);

            if (missing.Count > 0)
            {
                Debug.LogError("[SmithSceneWiringTool] Missing references:\n - " + string.Join("\n - ", missing));
                return false;
            }

            SerializedObject so = new SerializedObject(smithManager);
            AssignRef(so, "weaponEnhanceInfo", weaponEnhanceInfo);
            AssignRef(so, "soulLabelText", soulLabelText);
            AssignRef(so, "infoIconImage", infoIconImage);
            AssignRef(so, "infoNameText", infoNameText);
            AssignRef(so, "levelLabelText", levelLabelText);
            AssignRef(so, "levelValueText", levelValueText);
            AssignRef(so, "statLinesText", statLinesText);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(smithManager);
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);

            Debug.Log($"[SmithSceneWiringTool] Wired 7 references on SmithManager. SaveScene={saved}");
            return saved;
        }

        private static GameObject FindChildGameObject(Transform root, string path)
        {
            Transform t = root.Find(path);
            return t != null ? t.gameObject : null;
        }

        private static T FindChildComponent<T>(Transform root, string path) where T : Component
        {
            Transform t = root.Find(path);
            return t != null ? t.GetComponent<T>() : null;
        }

        private static void Check(UnityEngine.Object obj, string label, List<string> missing)
        {
            if (obj == null)
            {
                missing.Add(label);
            }
        }

        private static void AssignRef(SerializedObject so, string propertyName, UnityEngine.Object value)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop == null)
            {
                throw new InvalidOperationException($"SerializedProperty '{propertyName}' not found on SmithManager.");
            }
            prop.objectReferenceValue = value;
        }
    }
}
#endif
