using System;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightCastle.EditorTests
{
    public class LanguageSelectPopupTests
    {
        private const string PopupPrefabPath = "Assets/Resources/Prefabs/UI/LanguageSelectPopup.prefab";
        private const string OptionPrefabPath = "Assets/Resources/Prefabs/UI/Option.prefab";
        private const string MenuPrefabPath = "Assets/Resources/Prefabs/UI/Menu.prefab";
        private const string TitleScenePath = "Assets/Scenes/Title.unity";
        private const float ExpectedPpuMultiplier = 0.1666667f;

        [Test]
        public void PopupPrefab_MeetsPixelFontAndAssetRules()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PopupPrefabPath);
            Assert.IsNotNull(prefab, "LanguageSelectPopup.prefab must exist.");

            LanguageSelectPopup popup = prefab.GetComponent<LanguageSelectPopup>();
            Assert.IsNotNull(popup, "LanguageSelectPopup component must be attached to root.");

            Canvas canvas = prefab.GetComponent<Canvas>();
            Assert.IsNotNull(canvas, "Root Canvas required for top-level sorting.");
            SerializedObject canvasSo = new SerializedObject(canvas);
            Assert.IsTrue(canvasSo.FindProperty("m_OverrideSorting").boolValue, "Root Canvas m_OverrideSorting must be true.");
            Assert.GreaterOrEqual(canvasSo.FindProperty("m_SortingOrder").intValue, 100, "Root Canvas sortingOrder must sit above Menu/Option.");

            Transform modalTr = prefab.transform.Find("ModalPanel");
            Assert.IsNotNull(modalTr, "ModalPanel missing.");
            RectTransform modalRt = modalTr as RectTransform;
            Assert.AreEqual(new Vector2(1116f, 864f), modalRt.sizeDelta, "ModalPanel size must be 1116x864.");

            Image modalImg = modalTr.GetComponent<Image>();
            Assert.IsNotNull(modalImg);
            Assert.AreEqual("ui_edgeSlice", modalImg.sprite.name);
            Assert.AreEqual(Image.Type.Sliced, modalImg.type);
            Assert.AreEqual(ExpectedPpuMultiplier, modalImg.pixelsPerUnitMultiplier, 0.0001f);

            // Check every sliced/tiled pixel image uses 0.1666667 (1/6), never 0.16
            foreach (Image img in prefab.GetComponentsInChildren<Image>(true))
            {
                if (img.type == Image.Type.Sliced || img.type == Image.Type.Tiled)
                {
                    Assert.AreEqual(ExpectedPpuMultiplier, img.pixelsPerUnitMultiplier, 0.0001f,
                        $"Image '{img.name}' must use PPU Multiplier 0.1666667.");
                }
            }

            // Check every TMP_Text uses Silver_* font (never DOSGothic), multiple of 19, no AutoSize
            foreach (TMP_Text tmp in prefab.GetComponentsInChildren<TMP_Text>(true))
            {
                Assert.IsNotNull(tmp.font, $"TMP_Text '{tmp.name}' must have a font.");
                Assert.IsFalse(tmp.font.name.Contains("DOSGothic"), $"TMP_Text '{tmp.name}' must not use DOSGothic.");
                Assert.IsFalse(tmp.enableAutoSizing, $"TMP_Text '{tmp.name}' must not enable Auto Size.");
                Assert.AreEqual(0f, tmp.fontSize % 19f, 0.001f,
                    $"TMP_Text '{tmp.name}' fontSize ({tmp.fontSize}) must be an integer multiple of 19.");
            }

            // Check every RectTransform has localScale == (1,1,1)
            foreach (RectTransform rt in prefab.GetComponentsInChildren<RectTransform>(true))
            {
                Assert.AreEqual(Vector3.one, rt.localScale, $"RectTransform '{rt.name}' must not modify localScale.");
            }

            // HeaderText must stay fixed English "LANGUAGE" with Silver_Latin and no LocalizedFont
            TMP_Text header = modalTr.Find("HeaderText")?.GetComponent<TMP_Text>();
            Assert.IsNotNull(header);
            Assert.AreEqual("LANGUAGE", header.text);
            Assert.AreEqual("Silver_Latin", header.font.name);
            Assert.AreEqual(76f, header.fontSize, 0.001f);
            Assert.IsNull(header.GetComponent<LocalizedFont>(), "HeaderText must stay fixed English Silver_Latin.");

            // KeyGuide icons must be 66x72 independent Images with preserveAspect
            Image confirmIcon = modalTr.Find("KeyGuideGroup/ConfirmGuide/KeyIcon")?.GetComponent<Image>();
            Image cancelIcon = modalTr.Find("KeyGuideGroup/CancelGuide/KeyIcon")?.GetComponent<Image>();
            Assert.IsNotNull(confirmIcon);
            Assert.IsNotNull(cancelIcon);
            Assert.AreEqual(new Vector2(66f, 72f), confirmIcon.rectTransform.sizeDelta);
            Assert.AreEqual(new Vector2(66f, 72f), cancelIcon.rectTransform.sizeDelta);
            Assert.IsTrue(confirmIcon.preserveAspect);
            Assert.IsTrue(cancelIcon.preserveAspect);
        }

        [Test]
        public void PopupRuntime_Handles10And12Languages_NavigationAndCallbacks()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PopupPrefabPath);
            Assert.IsNotNull(prefab);

            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                LanguageSelectPopup popup = instance.GetComponent<LanguageSelectPopup>();
                Assert.IsNotNull(popup);

                // 1) Test 10 languages -> 2 columns (468x90, spacing 24x18)
                List<LanguageEntry> tenLangs = CreateSampleLanguages(10);
                string selected = null;
                bool closed = false;

                popup.Open(tenLangs, "L03", code => selected = code, () => closed = true);

                Assert.IsTrue(popup.IsOpen);
                Assert.IsTrue(LanguageSelectPopup.IsAnyPopupOpen);
                Assert.AreEqual(2, popup.ActiveColumnCount);
                Assert.AreEqual(10, popup.SpawnedItems.Count);
                Assert.AreEqual(LanguageSelectPopup.TwoColumnCellSize, popup.LanguageGrid.cellSize);
                Assert.AreEqual(LanguageSelectPopup.TwoColumnSpacing, popup.LanguageGrid.spacing);

                // Verify initial focus is on L03 (index 3, row 1 col 1)
                Assert.IsTrue(popup.SpawnedItems[3].IsFocused);
                Assert.IsTrue(popup.SpawnedItems[3].IsCurrentLanguage);
                Assert.AreEqual(popup.SpawnedItems[2].Button, popup.SpawnedItems[3].Button.navigation.selectOnLeft);
                Assert.AreEqual(popup.SpawnedItems[1].Button, popup.SpawnedItems[3].Button.navigation.selectOnUp);
                Assert.AreEqual(popup.SpawnedItems[5].Button, popup.SpawnedItems[3].Button.navigation.selectOnDown);

                // Bottom row down goes to CloseButton
                Assert.AreEqual(popup.CloseButton, popup.SpawnedItems[8].Button.navigation.selectOnDown);
                Assert.AreEqual(popup.CloseButton, popup.SpawnedItems[9].Button.navigation.selectOnDown);
                // CloseButton up returns to last focused column (col 1 -> index 9)
                Assert.AreEqual(popup.SpawnedItems[9].Button, popup.CloseButton.navigation.selectOnUp);

                // Verify Cancel closes without selecting
                popup.OnCancel(null);
                Assert.IsFalse(popup.IsOpen);
                Assert.IsFalse(LanguageSelectPopup.IsAnyPopupOpen);
                Assert.IsTrue(closed);
                Assert.IsNull(selected);

                // 2) Test 12 languages -> 3 columns (312x90, spacing 18x18)
                List<LanguageEntry> twelveLangs = CreateSampleLanguages(12);
                selected = null;
                closed = false;

                popup.Open(twelveLangs, "L00", code => selected = code, () => closed = true);

                Assert.AreEqual(3, popup.ActiveColumnCount);
                Assert.AreEqual(12, popup.SpawnedItems.Count);
                Assert.AreEqual(LanguageSelectPopup.ThreeColumnCellSize, popup.LanguageGrid.cellSize);
                Assert.AreEqual(LanguageSelectPopup.ThreeColumnSpacing, popup.LanguageGrid.spacing);
                Assert.AreEqual(popup.SpawnedItems[1].Button, popup.SpawnedItems[0].Button.navigation.selectOnRight);
                Assert.AreEqual(popup.SpawnedItems[3].Button, popup.SpawnedItems[0].Button.navigation.selectOnDown);
                Assert.AreEqual(popup.CloseButton, popup.SpawnedItems[11].Button.navigation.selectOnDown);

                // Verify grid fits strictly within ModalPanel width (1116) and above CloseButton
                float threeColWidth = 3f * LanguageSelectPopup.ThreeColumnCellSize.x + 2f * LanguageSelectPopup.ThreeColumnSpacing.x;
                float fourRowHeight = 4f * LanguageSelectPopup.ThreeColumnCellSize.y + 3f * LanguageSelectPopup.ThreeColumnSpacing.y;
                Assert.LessOrEqual(threeColWidth, 1116f - 96f, "3-column grid must stay inside ModalPanel borders.");
                Assert.LessOrEqual(156f + fourRowHeight, 864f - 120f, "4 rows must not overlap CloseButton.");

                // Submit item 5
                popup.SpawnedItems[5].OnSubmit(null);
                Assert.AreEqual("L05", selected);
                Assert.IsFalse(closed);
                Assert.IsFalse(popup.IsOpen);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void OptionAndMenuPrefabs_ReplacedDropdownWithLanguageButton()
        {
            VerifyOptionPrefab(OptionPrefabPath);
            VerifyOptionPrefab(MenuPrefabPath);
        }

        [Test]
        public void TitleScene_UINavGroupPointsToLanguageButton()
        {
            Scene scene = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            OptionManager[] managers = UnityEngine.Object.FindObjectsByType<OptionManager>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            Assert.GreaterOrEqual(managers.Length, 1);

            foreach (OptionManager om in managers)
            {
                Assert.IsNotNull(om.LanguageButton, "Title scene OptionManager.LanguageButton must be assigned.");
                Assert.IsNotNull(om.LanguageValueText, "Title scene OptionManager.LanguageValueText must be assigned.");

                UINavGroup[] navGroups = om.GetComponentsInChildren<UINavGroup>(true);
                Assert.GreaterOrEqual(navGroups.Length, 1, "Title scene OptionMenu should have UINavGroup.");
                foreach (UINavGroup nav in navGroups)
                {
                    Assert.AreEqual(om.LanguageButton, nav.firstSelectedOverride,
                        "Title scene UINavGroup.firstSelectedOverride must point to LanguageButton.");
                }
            }
        }

        private static void VerifyOptionPrefab(string prefabPath)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Assert.IsNotNull(root, $"Failed to load {prefabPath}");
            try
            {
                OptionManager om = root.GetComponentInChildren<OptionManager>(true);
                Assert.IsNotNull(om, $"OptionManager missing in {prefabPath}");
                Assert.IsNotNull(om.LanguageButton, $"languageButton missing in {prefabPath}");
                Assert.IsNotNull(om.LanguageValueText, $"languageValueText missing in {prefabPath}");
                Assert.AreEqual("LanguageButton", om.LanguageButton.gameObject.name);
                Assert.IsNull(om.LanguageButton.GetComponent<TMP_Dropdown>(), $"TMP_Dropdown must be removed in {prefabPath}");

                SerializedObject omSo = new SerializedObject(om);
                Assert.IsNotNull(omSo.FindProperty("languagePopupPrefab").objectReferenceValue,
                    $"languagePopupPrefab must be assigned in {prefabPath}");

                Image btnImg = om.LanguageButton.GetComponent<Image>();
                Assert.IsNotNull(btnImg);
                Assert.AreEqual("ui_backRect", btnImg.sprite.name);
                Assert.AreEqual(ExpectedPpuMultiplier, btnImg.pixelsPerUnitMultiplier, 0.0001f);

                Assert.AreEqual("Silver_LangNames", om.LanguageValueText.font.name);
                Assert.AreEqual(57f, om.LanguageValueText.fontSize, 0.001f);
                Assert.IsFalse(om.LanguageValueText.enableAutoSizing);

                Transform panel = om.LanguageButton.transform.parent;
                Selectable fullscreen = panel.Find("FullscreenDropdown")?.GetComponent<Selectable>();
                Selectable bgm = panel.Find("BgmSlider")?.GetComponent<Selectable>();
                Assert.IsNotNull(fullscreen);
                Assert.IsNotNull(bgm);
                Assert.AreEqual(fullscreen, om.LanguageButton.navigation.selectOnUp, $"Up nav broken in {prefabPath}");
                Assert.AreEqual(bgm, om.LanguageButton.navigation.selectOnDown, $"Down nav broken in {prefabPath}");
                Assert.AreEqual(om.LanguageButton, fullscreen.navigation.selectOnDown, $"Fullscreen down nav broken in {prefabPath}");
                Assert.AreEqual(om.LanguageButton, bgm.navigation.selectOnUp, $"BGM up nav broken in {prefabPath}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static List<LanguageEntry> CreateSampleLanguages(int count)
        {
            var list = new List<LanguageEntry>(count);
            for (int i = 0; i < count; i++)
            {
                list.Add(new LanguageEntry($"L{i:00}", $"Lang {i:00}"));
            }

            return list;
        }
    }
}
