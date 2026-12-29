#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NightCastle.Editor.Localization;
using TMPro;
using UnityEditor;
using NightCastle.Tooling;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightCastle.Editor
{
    public static class LaboratorySceneWiringTool
    {
        private const string ScenePath = "Assets/Scenes/Laboratory.unity";
        private const string UnlockedSpritePath = "Assets/Resources/Images/UI/ui_box_blue.png";
        private const string LockedSpritePath = "Assets/Resources/Images/UI/ui_box_blue_disable.png";

        [NCCommand("scene.lab", "Scene", "Laboratory 참조 연결", NCTab.Maintenance, NCAction.Change,
            "열린 씬을 닫고 Laboratory 씬을 단독으로 열어 매니저 참조 16개를 연결하고 씬을 저장합니다.", 20, Legacy = "Tools/Night Castle/Wire Laboratory Scene References")]
        public static void WireLaboratorySceneMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[LaboratorySceneWiringTool] Cannot run in Play Mode.");
                return;
            }

            if (!WireLaboratoryScene())
            {
                Debug.LogError("[LaboratorySceneWiringTool] Wiring failed.");
            }
        }

        public static void ExecuteBatchWiringAndExport()
        {
            try
            {
                string projectRoot = LocalizationPipelinePaths.GetProjectRoot();
                var exportResult = LocalizationExporter.Export(projectRoot);
                if (!exportResult.Success)
                {
                    Debug.LogError("[LaboratorySceneWiringTool] LocalizationExporter failed: " + string.Join("; ", exportResult.Errors));
                    EditorApplication.Exit(1);
                    return;
                }

                Debug.Log($"[LaboratorySceneWiringTool] Localization exported: {exportResult.FilesWritten} written, {exportResult.FilesUnchanged} unchanged.");
                AssetDatabase.Refresh();

                if (!WireLaboratoryScene())
                {
                    EditorApplication.Exit(1);
                    return;
                }

                // Run localization validation
                LocalizationValidator.ValidateLocalizationDataMenu();
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        public static bool WireLaboratoryScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[LaboratorySceneWiringTool] Failed to open scene: {ScenePath}");
                return false;
            }

            LaboratoryManager labManager = UnityEngine.Object.FindFirstObjectByType<LaboratoryManager>(FindObjectsInactive.Include);
            if (labManager == null)
            {
                Debug.LogError("[LaboratorySceneWiringTool] LaboratoryManager not found in scene.");
                return false;
            }

            Transform root = labManager.transform;

            GameObject bibleEnhanceInfo = FindChildGameObject(root, "BibleEnhanceInfo");
            TMP_Text pageNaviText = FindChildComponent<TMP_Text>(root, "BibleEnhance/PageNavi");
            TMP_Text soulLabelText = FindChildComponent<TMP_Text>(root, "SoulPanel/Soul");
            Image infoIconImage = FindChildComponent<Image>(root, "BibleEnhanceInfo/InfoTop/Icon");
            TMP_Text infoNameText = FindChildComponent<TMP_Text>(root, "BibleEnhanceInfo/InfoTop/Name");
            TMP_Text levelLabelText = FindChildComponent<TMP_Text>(root, "BibleEnhanceInfo/LevelInfo/Lable");
            TMP_Text levelValueText = FindChildComponent<TMP_Text>(root, "BibleEnhanceInfo/LevelInfo/Value");
            TMP_Text spLabelText = FindChildComponent<TMP_Text>(root, "BibleEnhanceInfo/SPInfo/Lable");
            TMP_Text spValueText = FindChildComponent<TMP_Text>(root, "BibleEnhanceInfo/SPInfo/Value");
            TMP_Text statLinesText = FindChildComponent<TMP_Text>(root, "BibleEnhanceInfo/StatLines/StatLinesText");
            Image abilitySlotLv5Image = FindChildComponent<Image>(root, "BibleEnhanceInfo/AbilitySlotLV5");
            TMP_Text abilitySlotLv5Text = FindChildComponent<TMP_Text>(root, "BibleEnhanceInfo/AbilitySlotLV5/AbilityDescription");
            Image abilitySlotLv10Image = FindChildComponent<Image>(root, "BibleEnhanceInfo/AbilitySlotLV10");
            TMP_Text abilitySlotLv10Text = FindChildComponent<TMP_Text>(root, "BibleEnhanceInfo/AbilitySlotLV10/AbilityDescription");

            Sprite unlockedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(UnlockedSpritePath);
            Sprite lockedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LockedSpritePath);

            var missing = new List<string>();
            Check(bibleEnhanceInfo, "BibleEnhanceInfo", missing);
            Check(pageNaviText, "BibleEnhance/PageNavi", missing);
            Check(soulLabelText, "SoulPanel/Soul", missing);
            Check(infoIconImage, "BibleEnhanceInfo/InfoTop/Icon", missing);
            Check(infoNameText, "BibleEnhanceInfo/InfoTop/Name", missing);
            Check(levelLabelText, "BibleEnhanceInfo/LevelInfo/Lable", missing);
            Check(levelValueText, "BibleEnhanceInfo/LevelInfo/Value", missing);
            Check(spLabelText, "BibleEnhanceInfo/SPInfo/Lable", missing);
            Check(spValueText, "BibleEnhanceInfo/SPInfo/Value", missing);
            Check(statLinesText, "BibleEnhanceInfo/StatLines/StatLinesText", missing);
            Check(abilitySlotLv5Image, "BibleEnhanceInfo/AbilitySlotLV5", missing);
            Check(abilitySlotLv5Text, "BibleEnhanceInfo/AbilitySlotLV5/AbilityDescription", missing);
            Check(abilitySlotLv10Image, "BibleEnhanceInfo/AbilitySlotLV10", missing);
            Check(abilitySlotLv10Text, "BibleEnhanceInfo/AbilitySlotLV10/AbilityDescription", missing);
            Check(unlockedSprite, UnlockedSpritePath, missing);
            Check(lockedSprite, LockedSpritePath, missing);

            if (missing.Count > 0)
            {
                Debug.LogError("[LaboratorySceneWiringTool] Missing references:\n - " + string.Join("\n - ", missing));
                return false;
            }

            SerializedObject so = new SerializedObject(labManager);
            AssignRef(so, "bibleEnhanceInfo", bibleEnhanceInfo);
            AssignRef(so, "pageNaviText", pageNaviText);
            AssignRef(so, "soulLabelText", soulLabelText);
            AssignRef(so, "infoIconImage", infoIconImage);
            AssignRef(so, "infoNameText", infoNameText);
            AssignRef(so, "levelLabelText", levelLabelText);
            AssignRef(so, "levelValueText", levelValueText);
            AssignRef(so, "spLabelText", spLabelText);
            AssignRef(so, "spValueText", spValueText);
            AssignRef(so, "statLinesText", statLinesText);
            AssignRef(so, "abilitySlotLv5Image", abilitySlotLv5Image);
            AssignRef(so, "abilitySlotLv5Text", abilitySlotLv5Text);
            AssignRef(so, "abilitySlotLv10Image", abilitySlotLv10Image);
            AssignRef(so, "abilitySlotLv10Text", abilitySlotLv10Text);
            AssignRef(so, "abilityUnlockedSprite", unlockedSprite);
            AssignRef(so, "abilityLockedSprite", lockedSprite);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(labManager);
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);

            Debug.Log($"[LaboratorySceneWiringTool] Wired 16 references on LaboratoryManager. SaveScene={saved}");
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
                throw new InvalidOperationException($"SerializedProperty '{propertyName}' not found on LaboratoryManager.");
            }
            prop.objectReferenceValue = value;
        }
    }
}
#endif
