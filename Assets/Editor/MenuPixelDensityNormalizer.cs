#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NightCastle.EditorTools
{
    /// <summary>
    /// NightCastle Menu UI 픽셀 밀도 균일화 에디터 유틸리티 (1920x1080 캔버스 기준 1도트 = 6px 통일).
    ///
    /// [적용 원칙]
    /// - 캔버스 기준 해상도(1920x1080, Reference PPU 16, Pixel Perfect ON)는 유지한다.
    /// - 폰트(TMP_Text.fontSize / FontAsset)는 일절 수정하지 않는다.
    /// - 다른 크기의 컨테이너를 쓰더라도 내부 아이콘은 96x96(16x16 원본의 정확히 6배)으로 고정하여
    ///   스케일이 아닌 "실제 도트 길이"만 변하도록 유지한다.
    ///
    /// [함께 확인할 런타임 상수]
    /// Assets/Scripts/UI/Menu/MenuUnifiedContentPanel.cs (19~30줄):
    ///   WeaponCellSize = new Vector2(144f, 144f); // 또는 132f (6의 배수 통일)
    ///   BibleCellSize  = new Vector2(144f, 144f); // 또는 132f
    ///   StoneCellSize  = new Vector2(144f, 144f); // 여유를 두려면 156f (내부 IconImage는 96x96 고정)
    ///   Spacing / Padding 도 6의 배수(예: 24, 30, 36, 54, 60) 권장.
    /// </summary>
    internal static class MenuPixelDensityNormalizer
    {
        private const string MenuPrefabPath = "Assets/Resources/Prefabs/UI/Menu.prefab";
        private const string BackRectSpritePath = "Assets/Resources/Images/UI/ui_backRect.png";
        private const string GlyphSpriteAssetPath = "Assets/TextMesh Pro/Resources/Sprite Assets/font_image.asset";

        private const string MenuRoot = "Tools/Night Castle/Menu Pixel Density/";
        private const string LogPrefix = "[NC Menu Pixel] ";

        // 1920x1080 / 320x180 = 정확히 6배 (1도트 = 6px)
        private const float PixelScale = 6f;
        private const float TargetSlicedPpuMultiplier = 1f / PixelScale; // 0.16666667f (기존 0.16 = 6.25배 교정)

        // 16x16 도트 아이콘의 6배 = 96x96
        private const float TargetIconSize = 16f * PixelScale; // 96f

        // 6의 배수 슬롯 컨테이너 크기 (ui_backRect border 3px * 6 = 18px, 양쪽 36px)
        // 132 = 96 + 36 (타이트), 144 = 96 + 36 + 12 (안쪽 1도트 여백)
        private const float TargetGridSlotSize = 132f;
        private const float TargetBibleSlotSize = 132f;
        private const float TargetLeftTabSlotSize = 144f;

        // LeftBox/Menu/* 의 ui_button_default.png 를 중앙 슬롯과 동일한 ui_backRect.png 로 교체할지 여부
        private const bool ReplaceLeftTabSpriteWithBackRect = true;

        private static readonly string[] LeftTabNames = { "Equip", "Inventory", "Bible", "System" };
        private static readonly string[] BibleSlotNames = { "BibleSlotUp", "BibleSlotDown", "BibleSlotLeft", "BibleSlotRight" };
        private static readonly string[] WeaponCardNames = { "MainCard", "SubCard" };

        [MenuItem(MenuRoot + "1. Audit Menu.prefab (Dry Run)")]
        private static void AuditMenuPrefab()
        {
            RunMenuPass(applyChanges: false);
        }

        [MenuItem(MenuRoot + "2. Normalize Menu.prefab (1 dot = 6px)")]
        private static void NormalizeMenuPrefab()
        {
            if (!EditorUtility.DisplayDialog(
                    "Menu.prefab 픽셀 밀도 통일 (1도트 = 6px)",
                    "Menu.prefab의 9-Slice PPU 배율(1/6), 아이콘 크기(96x96 고정), 슬롯/탭 크기(6의 배수)를 통일합니다.\n" +
                    "※ 폰트 크기와 폰트 에셋은 수정하지 않습니다.\n\n진행하시겠습니까?",
                    "적용", "취소"))
            {
                return;
            }

            RunMenuPass(applyChanges: true);
        }

        [MenuItem(MenuRoot + "3. Audit Glyph Scale (font_image.asset)")]
        private static void AuditGlyphScale()
        {
            TMP_SpriteAsset spriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(GlyphSpriteAssetPath);
            if (spriteAsset == null)
            {
                Debug.LogError($"{LogPrefix}글리프 에셋을 찾을 수 없습니다: {GlyphSpriteAssetPath}");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"{LogPrefix}=== font_image.asset 글리프 픽셀 밀도 점검 (목표: 1도트 = {PixelScale:0}px) ===");

            string[] sampleKeys = { "key_z", "key_x", "key_spc", "pad_a", "pad_b" };
            var charTable = spriteAsset.spriteCharacterTable;
            var glyphTable = spriteAsset.spriteGlyphTable;

            foreach (string keyName in sampleKeys)
            {
                TMP_SpriteCharacter ch = charTable.Find(c => string.Equals(c.name, keyName, StringComparison.Ordinal));
                if (ch == null)
                {
                    continue;
                }

                TMP_SpriteGlyph glyph = glyphTable.Find(g => g.index == ch.glyphIndex);
                if (glyph == null)
                {
                    continue;
                }

                float w = glyph.glyphRect.width;
                float h = glyph.glyphRect.height;
                float targetW = w * PixelScale;
                float targetH = h * PixelScale;

                sb.AppendLine(
                    $"  - {keyName,-8} | 원본: {w:0}x{h:0}px | 현재 m_Scale: {ch.scale:0.###} | " +
                    $"1도트=6px 목표 렌더 크기: {targetW:0}x{targetH:0}px");
            }

            sb.AppendLine("  [안내] 우측 하단 KeyGuide(Z/SPACE)를 독립 Image로 배치하면 크기(66x72, 162x72)를 폰트와 무관하게 고정할 수 있습니다.");
            sb.AppendLine("  [안내] 설명문 인라인 <sprite>는 최종 폰트 크기를 확정한 뒤, 화면 세로가 72px(12*6)가 되도록 m_Scale을 맞추세요.");
            Debug.Log(sb.ToString());
        }

        [MenuItem(MenuRoot + "4. Audit UI Sprite Importers (PPU 16 / Point)")]
        private static void AuditUiSpriteImporters()
        {
            RunSpriteImporterPass(applyChanges: false);
        }

        [MenuItem(MenuRoot + "5. Fix UI Sprite Importers (PPU 16 / Point)")]
        private static void FixUiSpriteImporters()
        {
            if (!EditorUtility.DisplayDialog(
                    "UI 스프라이트 임포터 통일",
                    "Assets/Resources/Images/UI 및 Item 폴더에서 FilterMode != Point 이거나 PPU != 16 인 텍스처를 일괄 교정합니다.\n계속하시겠습니까?",
                    "적용", "취소"))
            {
                return;
            }

            RunSpriteImporterPass(applyChanges: true);
        }

        private static void RunMenuPass(bool applyChanges)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MenuPrefabPath);
            if (root == null)
            {
                Debug.LogError($"{LogPrefix}프리팹을 불러올 수 없습니다: {MenuPrefabPath}");
                return;
            }

            try
            {
                var log = new StringBuilder();
                log.AppendLine($"{LogPrefix}=== Menu.prefab {(applyChanges ? "정규화 적용" : "점검 (Dry Run)")} ===");

                int changeCount = 0;

                // 1) 모든 9-Slice Image 중 기존 0.16 계열(비정수 6.25배) -> 1/6 (0.16666667f) 교정
                changeCount += ProcessSlicedImages(root.transform, applyChanges, log);

                // 2) 중앙 그리드 슬롯 (MenuItemSlot_01 ~ N) 및 내부 IconImage 96x96 고정
                changeCount += ProcessGridSlots(root.transform, applyChanges, log);

                // 3) 바이블 장착 슬롯 (BibleSlotUp/Down/Left/Right) 및 내부 BibleImage 96x96 고정
                changeCount += ProcessBibleEquipSlots(root.transform, applyChanges, log);

                // 4) 장착 무기 카드 아이콘 (MainCard_Icon, SubCard_Icon) 132x132 -> 96x96 고정
                changeCount += ProcessWeaponLoadoutIcons(root.transform, applyChanges, log);

                // 5) 좌측 메뉴 탭 (LeftBox/Menu/Equip, Inventory, Bible, System) 150 -> 144, 내부 Image 100 -> 96, 스프라이트 통일
                changeCount += ProcessLeftMenuTabs(root.transform, applyChanges, log);

                if (applyChanges && changeCount > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, MenuPrefabPath);
                    AssetDatabase.SaveAssets();
                    log.AppendLine($"{LogPrefix}저장 완료: 총 {changeCount}건 수정됨 -> {MenuPrefabPath}");
                    log.AppendLine($"{LogPrefix}[중요] 런타임 셀 크기는 Assets/Scripts/UI/Menu/MenuUnifiedContentPanel.cs (19~30줄)의 " +
                                   "WeaponCellSize / BibleCellSize / StoneCellSize 도 6의 배수(예: 132 또는 144)로 맞춰주세요.");
                }
                else
                {
                    log.AppendLine($"{LogPrefix}완료: {(applyChanges ? "변경 사항 없음" : $"수정 대상 {changeCount}건 발견")}");
                }

                Debug.Log(log.ToString());
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static int ProcessSlicedImages(Transform root, bool apply, StringBuilder log)
        {
            int count = 0;
            Image[] images = root.GetComponentsInChildren<Image>(includeInactive: true);

            foreach (Image img in images)
            {
                if (img.type != Image.Type.Sliced)
                {
                    continue;
                }

                // 기존 0.16 으로 수동 보정된 픽셀 프레임들만 1/6로 교정 (Viewport/Scrollbar 등 기본 1.0은 제외)
                if (img.pixelsPerUnitMultiplier >= 0.99f)
                {
                    continue;
                }

                if (Mathf.Abs(img.pixelsPerUnitMultiplier - TargetSlicedPpuMultiplier) > 0.0005f)
                {
                    log.AppendLine($"  [Sliced PPU] {GetPath(img.transform)}: {img.pixelsPerUnitMultiplier:0.######} -> {TargetSlicedPpuMultiplier:0.######}");
                    if (apply)
                    {
                        var so = new SerializedObject(img);
                        so.FindProperty("m_PixelsPerUnitMultiplier").floatValue = TargetSlicedPpuMultiplier;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    count++;
                }
            }

            return count;
        }

        private static int ProcessGridSlots(Transform root, bool apply, StringBuilder log)
        {
            int count = 0;
            Transform grid = root.Find("UI/Main/UnifiedContentPanel/GridContainer");
            if (grid == null)
            {
                log.AppendLine("  [경고] UI/Main/UnifiedContentPanel/GridContainer 를 찾을 수 없습니다.");
                return 0;
            }

            for (int i = 0; i < grid.childCount; i++)
            {
                Transform slot = grid.GetChild(i);
                if (!slot.name.StartsWith("MenuItemSlot_", StringComparison.Ordinal))
                {
                    continue;
                }

                RectTransform slotRt = slot as RectTransform;
                if (slotRt != null && (slotRt.sizeDelta - new Vector2(TargetGridSlotSize, TargetGridSlotSize)).sqrMagnitude > 0.01f)
                {
                    log.AppendLine($"  [Grid Slot] {GetPath(slot)}: sizeDelta {slotRt.sizeDelta} -> ({TargetGridSlotSize}, {TargetGridSlotSize})");
                    if (apply)
                    {
                        SetRectSizeOnly(slotRt, TargetGridSlotSize, TargetGridSlotSize);
                    }
                    count++;
                }

                Transform iconTr = slot.Find("IconImage");
                if (iconTr is RectTransform iconRt)
                {
                    bool needsFix =
                        (iconRt.anchorMin - new Vector2(0.5f, 0.5f)).sqrMagnitude > 0.0001f ||
                        (iconRt.anchorMax - new Vector2(0.5f, 0.5f)).sqrMagnitude > 0.0001f ||
                        (iconRt.sizeDelta - new Vector2(TargetIconSize, TargetIconSize)).sqrMagnitude > 0.01f ||
                        iconRt.anchoredPosition.sqrMagnitude > 0.01f;

                    if (needsFix)
                    {
                        log.AppendLine(
                            $"  [Grid Icon] {GetPath(iconTr)}: anchor({iconRt.anchorMin}->{iconRt.anchorMax}), size={iconRt.sizeDelta} " +
                            $"-> Center Anchor, size=({TargetIconSize}, {TargetIconSize})");
                        if (apply)
                        {
                            SetCenteredFixedRect(iconRt, TargetIconSize, TargetIconSize);
                            EnsurePreserveAspect(iconTr.GetComponent<Image>());
                        }
                        count++;
                    }
                }
            }

            return count;
        }

        private static int ProcessBibleEquipSlots(Transform root, bool apply, StringBuilder log)
        {
            int count = 0;
            Transform panel = root.Find("UI/Main/UnifiedContentPanel/BibleEquipPanel");
            if (panel == null)
            {
                log.AppendLine("  [경고] UI/Main/UnifiedContentPanel/BibleEquipPanel 을 찾을 수 없습니다.");
                return 0;
            }

            foreach (string slotName in BibleSlotNames)
            {
                Transform slot = panel.Find(slotName);
                if (slot == null)
                {
                    continue;
                }

                if (slot is RectTransform slotRt &&
                    (slotRt.sizeDelta - new Vector2(TargetBibleSlotSize, TargetBibleSlotSize)).sqrMagnitude > 0.01f)
                {
                    log.AppendLine($"  [Bible Slot] {GetPath(slot)}: sizeDelta {slotRt.sizeDelta} -> ({TargetBibleSlotSize}, {TargetBibleSlotSize})");
                    if (apply)
                    {
                        SetRectSizeOnly(slotRt, TargetBibleSlotSize, TargetBibleSlotSize);
                    }
                    count++;
                }

                Transform iconTr = slot.Find("BibleImage");
                if (iconTr is RectTransform iconRt &&
                    ((iconRt.sizeDelta - new Vector2(TargetIconSize, TargetIconSize)).sqrMagnitude > 0.01f ||
                     (iconRt.anchorMin - new Vector2(0.5f, 0.5f)).sqrMagnitude > 0.0001f ||
                     (iconRt.anchorMax - new Vector2(0.5f, 0.5f)).sqrMagnitude > 0.0001f))
                {
                    log.AppendLine($"  [Bible Icon] {GetPath(iconTr)}: sizeDelta {iconRt.sizeDelta} -> ({TargetIconSize}, {TargetIconSize})");
                    if (apply)
                    {
                        SetCenteredFixedRect(iconRt, TargetIconSize, TargetIconSize);
                        EnsurePreserveAspect(iconTr.GetComponent<Image>());
                    }
                    count++;
                }
            }

            return count;
        }

        private static int ProcessWeaponLoadoutIcons(Transform root, bool apply, StringBuilder log)
        {
            int count = 0;
            Transform strip = root.Find("UI/Main/UnifiedContentPanel/WeaponLoadoutStrip");
            if (strip == null)
            {
                log.AppendLine("  [경고] UI/Main/UnifiedContentPanel/WeaponLoadoutStrip 을 찾을 수 없습니다.");
                return 0;
            }

            foreach (string cardName in WeaponCardNames)
            {
                Transform iconTr = strip.Find($"{cardName}/{cardName}_Icon");
                if (iconTr is RectTransform iconRt &&
                    (iconRt.sizeDelta - new Vector2(TargetIconSize, TargetIconSize)).sqrMagnitude > 0.01f)
                {
                    log.AppendLine($"  [Weapon Equipped Icon] {GetPath(iconTr)}: sizeDelta {iconRt.sizeDelta} -> ({TargetIconSize}, {TargetIconSize})");
                    if (apply)
                    {
                        SetRectSizeOnly(iconRt, TargetIconSize, TargetIconSize);
                        EnsurePreserveAspect(iconTr.GetComponent<Image>());
                    }
                    count++;
                }
            }

            return count;
        }

        private static int ProcessLeftMenuTabs(Transform root, bool apply, StringBuilder log)
        {
            int count = 0;
            Transform menuGroup = root.Find("UI/Main/LeftBox/Menu");
            if (menuGroup == null)
            {
                log.AppendLine("  [경고] UI/Main/LeftBox/Menu 를 찾을 수 없습니다.");
                return 0;
            }

            Sprite backRectSprite = ReplaceLeftTabSpriteWithBackRect
                ? AssetDatabase.LoadAssetAtPath<Sprite>(BackRectSpritePath)
                : null;

            foreach (string tabName in LeftTabNames)
            {
                Transform tab = menuGroup.Find(tabName);
                if (tab == null)
                {
                    continue;
                }

                if (tab is RectTransform tabRt &&
                    (tabRt.sizeDelta - new Vector2(TargetLeftTabSlotSize, TargetLeftTabSlotSize)).sqrMagnitude > 0.01f)
                {
                    log.AppendLine($"  [Left Tab] {GetPath(tab)}: sizeDelta {tabRt.sizeDelta} -> ({TargetLeftTabSlotSize}, {TargetLeftTabSlotSize})");
                    if (apply)
                    {
                        SetRectSizeOnly(tabRt, TargetLeftTabSlotSize, TargetLeftTabSlotSize);
                    }
                    count++;
                }

                Image tabImg = tab.GetComponent<Image>();
                if (ReplaceLeftTabSpriteWithBackRect && tabImg != null && backRectSprite != null && tabImg.sprite != backRectSprite)
                {
                    string oldName = tabImg.sprite != null ? tabImg.sprite.name : "null";
                    log.AppendLine($"  [Left Tab Sprite] {GetPath(tab)}: {oldName} -> {backRectSprite.name}");
                    if (apply)
                    {
                        var so = new SerializedObject(tabImg);
                        so.FindProperty("m_Sprite").objectReferenceValue = backRectSprite;
                        so.FindProperty("m_Type").enumValueIndex = (int)Image.Type.Sliced;
                        so.FindProperty("m_PixelsPerUnitMultiplier").floatValue = TargetSlicedPpuMultiplier;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    count++;
                }

                Transform iconTr = tab.Find("Image");
                if (iconTr is RectTransform iconRt &&
                    (iconRt.sizeDelta - new Vector2(TargetIconSize, TargetIconSize)).sqrMagnitude > 0.01f)
                {
                    log.AppendLine($"  [Left Tab Icon] {GetPath(iconTr)}: sizeDelta {iconRt.sizeDelta} -> ({TargetIconSize}, {TargetIconSize})");
                    if (apply)
                    {
                        SetCenteredFixedRect(iconRt, TargetIconSize, TargetIconSize);
                        EnsurePreserveAspect(iconTr.GetComponent<Image>());
                    }
                    count++;
                }
            }

            return count;
        }

        private static void RunSpriteImporterPass(bool applyChanges)
        {
            string[] searchFolders = { "Assets/Resources/Images/UI", "Assets/Resources/Images/Item" };
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", searchFolders);

            var log = new StringBuilder();
            log.AppendLine($"{LogPrefix}=== UI/Item 텍스처 임포터 {(applyChanges ? "교정" : "점검")} (대상: PPU=16, Point) ===");

            int count = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                {
                    continue;
                }

                if (importer.textureType != TextureImporterType.Sprite)
                {
                    continue;
                }

                bool badFilter = importer.filterMode != FilterMode.Point;
                bool badPpu = Mathf.Abs(importer.spritePixelsPerUnit - 16f) > 0.01f;
                bool badComp = importer.textureCompression != TextureImporterCompression.Uncompressed;

                if (!badFilter && !badPpu && !badComp)
                {
                    continue;
                }

                log.AppendLine(
                    $"  - {path} | PPU={importer.spritePixelsPerUnit} | Filter={importer.filterMode} | Comp={importer.textureCompression}");

                if (applyChanges)
                {
                    importer.filterMode = FilterMode.Point;
                    importer.spritePixelsPerUnit = 16f;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }

                count++;
            }

            log.AppendLine($"{LogPrefix}총 {count}개 텍스처 {(applyChanges ? "재임포트 완료" : "교정 필요")}");
            Debug.Log(log.ToString());
        }

        private static void SetRectSizeOnly(RectTransform rt, float width, float height)
        {
            var so = new SerializedObject(rt);
            so.FindProperty("m_SizeDelta").vector2Value = new Vector2(width, height);
            so.FindProperty("m_LocalScale").vector3Value = Vector3.one;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetCenteredFixedRect(RectTransform rt, float width, float height)
        {
            var so = new SerializedObject(rt);
            so.FindProperty("m_AnchorMin").vector2Value = new Vector2(0.5f, 0.5f);
            so.FindProperty("m_AnchorMax").vector2Value = new Vector2(0.5f, 0.5f);
            so.FindProperty("m_Pivot").vector2Value = new Vector2(0.5f, 0.5f);
            so.FindProperty("m_AnchoredPosition").vector2Value = Vector2.zero;
            so.FindProperty("m_SizeDelta").vector2Value = new Vector2(width, height);
            so.FindProperty("m_LocalScale").vector3Value = Vector3.one;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsurePreserveAspect(Image img)
        {
            if (img == null)
            {
                return;
            }

            var so = new SerializedObject(img);
            so.FindProperty("m_PreserveAspect").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string GetPath(Transform tr)
        {
            var stack = new Stack<string>();
            Transform cur = tr;
            while (cur != null)
            {
                stack.Push(cur.name);
                cur = cur.parent;
            }
            return string.Join("/", stack);
        }
    }
}
#endif