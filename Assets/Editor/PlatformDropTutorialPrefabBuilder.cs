#if UNITY_EDITOR
using System;
using NightCastle.Tooling;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace NightCastle.EditorTools
{
    /// <summary>
    /// Platform_Stage1.prefab 원본을 보존한 채 복사하여
    /// 하향 점프(방향키 하단 + 점프 키) 튜토리얼 프리팹을 안전하게 구성·검증하는 에디터 도구.
    /// </summary>
    public static class PlatformDropTutorialPrefabBuilder
    {
        public const string SourcePrefabPath = "Assets/Resources/Prefabs/Level/Platforms/Platform_Stage1.prefab";
        public const string TargetPrefabPath = "Assets/Resources/Prefabs/Level/Platforms/Platform_Stage1_DropTutorial.prefab";

        private const string SilverLatinFontPath = "Assets/Resources/Localization/Fonts/Silver_Latin.asset";
        private const string FontImageSpriteAssetPath = "Assets/TextMesh Pro/Resources/Sprite Assets/font_image.asset";

        private const string PromptCanvasName = "DropTutorialPromptCanvas";
        private const string PromptTextName = "KeyPromptText";
        private const string PromptSortingLayerName = "UI";
        private const int PromptSortingOrder = 20;

        // 320x180(PPU 16) 기준 1920x1080 캔버스(1도트 = 6px)와 동일한 1/96 스케일.
        // fontSize = 57 (Silver 19px 격자의 3배)일 때 font_image 글리프(m_Scale = 2)가 정확히 1도트 = 1스프라이트픽셀로 렌더링된다.
        private const float WorldCanvasScale = 1f / 96f;
        private const float PromptFontSize = 57f;
        private static readonly Vector2 PromptCanvasSize = new Vector2(320f, 96f);
        private static readonly Vector3 DefaultPromptLocalOffset = new Vector3(0f, 1.875f, 0f);

        private const string LogPrefix = "[NC DropTutorial] ";

        [NCCommand("level.platform.drop_tutorial_build", "Level", "하향 점프 튜토리얼 플랫폼 프리팹 생성", NCTab.Maintenance, NCAction.Generate,
            "Platform_Stage1.prefab을 복사해 Platform_Stage1_DropTutorial.prefab을 구성하고 Silver 키 글리프 프롬프트를 연결합니다.", 50)]
        public static void BuildPrefabCommand()
        {
            BuildPrefab();
        }

        [NCCommand("level.platform.drop_tutorial_verify", "Level", "하향 점프 튜토리얼 플랫폼 프리팹 검증", NCTab.Routine, NCAction.Check,
            "원본 Platform_Stage1.prefab 보존 여부와 신규 Platform_Stage1_DropTutorial.prefab 구성을 검증합니다.", 51)]
        public static void VerifyPrefabCommand()
        {
            VerifyPrefab();
        }

        /// <summary>
        /// 배치모드(-executeMethod) 또는 Tool Hub에서 호출 가능한 프리팹 생성 진입점.
        /// </summary>
        public static void BuildPrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Play Mode에서는 실행할 수 없습니다.");
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath) == null)
            {
                throw new InvalidOperationException($"원본 플랫폼 프리팹을 찾을 수 없습니다: {SourcePrefabPath}");
            }

            TMP_FontAsset silverFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SilverLatinFontPath);
            if (silverFont == null)
            {
                throw new InvalidOperationException($"Silver 폰트 에셋을 찾을 수 없습니다: {SilverLatinFontPath}");
            }

            TMP_SpriteAsset spriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(FontImageSpriteAssetPath);
            if (spriteAsset == null)
            {
                throw new InvalidOperationException($"font_image 스프라이트 에셋을 찾을 수 없습니다: {FontImageSpriteAssetPath}");
            }

            // 1. 기존 타깃이 있으면 제거 후 원본을 안전하게 AssetDatabase.CopyAsset으로 복사 (원본 무변경)
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TargetPrefabPath) != null)
            {
                if (!AssetDatabase.DeleteAsset(TargetPrefabPath))
                {
                    throw new InvalidOperationException($"기존 대상 프리팹 삭제 실패: {TargetPrefabPath}");
                }
            }

            if (!AssetDatabase.CopyAsset(SourcePrefabPath, TargetPrefabPath))
            {
                throw new InvalidOperationException($"프리팹 복사 실패: {SourcePrefabPath} -> {TargetPrefabPath}");
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. PrefabUtility.LoadPrefabContents로 복사본만 수정
            GameObject root = PrefabUtility.LoadPrefabContents(TargetPrefabPath);
            if (root == null)
            {
                throw new InvalidOperationException($"복사본 프리팹 로드 실패: {TargetPrefabPath}");
            }

            try
            {
                root.name = "Platform_Stage1_DropTutorial";

                PlatformDropTutorialPrompt prompt = root.GetComponent<PlatformDropTutorialPrompt>();
                if (prompt == null)
                {
                    prompt = root.AddComponent<PlatformDropTutorialPrompt>();
                }

                // 기존 동일 이름 자식이 있으면 정리
                Transform existingCanvas = root.transform.Find(PromptCanvasName);
                if (existingCanvas != null)
                {
                    UnityEngine.Object.DestroyImmediate(existingCanvas.gameObject);
                }

                int uiLayer = LayerMask.NameToLayer("UI");
                if (uiLayer < 0)
                {
                    uiLayer = 5;
                }

                // 3. 월드 스페이스 Canvas + CanvasGroup 생성
                var canvasGo = new GameObject(
                    PromptCanvasName,
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasGroup));
                canvasGo.layer = uiLayer;
                canvasGo.transform.SetParent(root.transform, false);

                RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
                ConfigureCanvasRectTransform(canvasRt);

                Canvas canvas = canvasGo.GetComponent<Canvas>();
                ConfigureWorldCanvas(canvas);

                CanvasGroup canvasGroup = canvasGo.GetComponent<CanvasGroup>();
                ConfigureCanvasGroup(canvasGroup);

                // 4. TextMeshProUGUI + LocalizedFont 자식 생성
                var textGo = new GameObject(
                    PromptTextName,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(TextMeshProUGUI),
                    typeof(LocalizedFont));
                textGo.layer = uiLayer;
                textGo.transform.SetParent(canvasGo.transform, false);

                RectTransform textRt = textGo.GetComponent<RectTransform>();
                ConfigureTextRectTransform(textRt);

                TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
                ConfigurePromptText(tmp, silverFont, spriteAsset);

                LocalizedFont localizedFont = textGo.GetComponent<LocalizedFont>();
                ConfigureLocalizedFont(localizedFont);

                // 5. SerializedObject로 PlatformDropTutorialPrompt 참조 및 기본값 바인딩
                ConfigurePromptComponent(prompt, canvasGo.transform, canvasGroup, tmp);

                // 6. 프리팹 저장
                PrefabUtility.SaveAsPrefabAsset(root, TargetPrefabPath);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            VerifyPrefab();
            Debug.Log($"{LogPrefix}프리팹 생성 및 검증 완료: {TargetPrefabPath}");
        }

        public static void VerifyPrefab()
        {
            GameObject sourceRoot = PrefabUtility.LoadPrefabContents(SourcePrefabPath);
            if (sourceRoot == null)
            {
                throw new InvalidOperationException($"원본 프리팹 로드 실패: {SourcePrefabPath}");
            }

            try
            {
                if (sourceRoot.GetComponent<PlatformDropTutorialPrompt>() != null ||
                    sourceRoot.transform.Find(PromptCanvasName) != null)
                {
                    throw new InvalidOperationException("원본 Platform_Stage1.prefab이 수정되었습니다!");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(sourceRoot);
            }

            GameObject targetRoot = PrefabUtility.LoadPrefabContents(TargetPrefabPath);
            if (targetRoot == null)
            {
                throw new InvalidOperationException($"신규 프리팹 로드 실패: {TargetPrefabPath}");
            }

            try
            {
                Require(targetRoot.CompareTag("Platform"), "Tag가 'Platform'이 아닙니다.");
                Require(targetRoot.layer == LayerMask.NameToLayer("Ground"), "Layer가 'Ground'가 아닙니다.");
                Require(targetRoot.GetComponent<SpriteRenderer>() != null, "SpriteRenderer가 누락되었습니다.");

                BoxCollider2D box = targetRoot.GetComponent<BoxCollider2D>();
                Require(box != null && box.usedByEffector, "BoxCollider2D(usedByEffector=true)가 누락되었습니다.");

                PlatformEffector2D effector = targetRoot.GetComponent<PlatformEffector2D>();
                Require(effector != null && effector.useOneWay, "PlatformEffector2D(useOneWay=true)가 누락되었습니다.");

                PlatformDropTutorialPrompt prompt = targetRoot.GetComponent<PlatformDropTutorialPrompt>();
                Require(prompt != null, "PlatformDropTutorialPrompt 컴포넌트가 누락되었습니다.");
                Require(prompt.PromptRoot != null, "promptRoot 참조가 비어 있습니다.");
                Require(prompt.PromptCanvasGroup != null, "promptCanvasGroup 참조가 비어 있습니다.");
                Require(prompt.PromptText != null, "promptText 참조가 비어 있습니다.");
                Require(Mathf.Approximately(prompt.ShowDelay, 2.0f), $"showDelay 기본값 불일치: {prompt.ShowDelay}");
                Require(Mathf.Approximately(prompt.PromptCanvasGroup.alpha, 0f), $"초기 CanvasGroup alpha가 0이 아닙니다: {prompt.PromptCanvasGroup.alpha}");

                Canvas canvas = prompt.PromptRoot.GetComponent<Canvas>();
                Require(canvas != null && canvas.renderMode == RenderMode.WorldSpace, "WorldSpace Canvas 구성이 올바르지 않습니다.");
                Require(canvas.sortingLayerName == PromptSortingLayerName, $"Sorting Layer 불일치: {canvas.sortingLayerName}");

                TMP_Text text = prompt.PromptText;
                Require(!text.enableAutoSizing, "Auto Size (Best Fit)는 비활성화되어야 합니다.");
                Require(Mathf.Approximately(text.fontSize, PromptFontSize), $"fontSize가 57(19의 정수배)이 아닙니다: {text.fontSize}");
                Require(text.font != null && text.font.name == "Silver_Latin", $"폰트가 Silver_Latin이 아닙니다: {text.font}");
                Require(text.spriteAsset != null && text.spriteAsset.name == "font_image", $"스프라이트 에셋이 font_image가 아닙니다: {text.spriteAsset}");
                Require(text.GetComponent<LocalizedFont>() != null, "LocalizedFont 컴포넌트가 누락되었습니다.");

                Debug.Log($"{LogPrefix}검증 통과: 원본 무손상 + {TargetPrefabPath} 구성 정상.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(targetRoot);
            }
        }

        private static void ConfigureCanvasRectTransform(RectTransform rt)
        {
            var so = new SerializedObject(rt);
            so.FindProperty("m_LocalPosition").vector3Value = DefaultPromptLocalOffset;
            so.FindProperty("m_LocalRotation").quaternionValue = Quaternion.identity;
            so.FindProperty("m_LocalScale").vector3Value = new Vector3(WorldCanvasScale, WorldCanvasScale, WorldCanvasScale);
            so.FindProperty("m_AnchorMin").vector2Value = new Vector2(0.5f, 0.5f);
            so.FindProperty("m_AnchorMax").vector2Value = new Vector2(0.5f, 0.5f);
            so.FindProperty("m_Pivot").vector2Value = new Vector2(0.5f, 0.5f);
            so.FindProperty("m_AnchoredPosition").vector2Value = new Vector2(DefaultPromptLocalOffset.x, DefaultPromptLocalOffset.y);
            so.FindProperty("m_SizeDelta").vector2Value = PromptCanvasSize;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureWorldCanvas(Canvas canvas)
        {
            const AdditionalCanvasShaderChannels tmpChannels =
                AdditionalCanvasShaderChannels.TexCoord1 |
                AdditionalCanvasShaderChannels.Normal |
                AdditionalCanvasShaderChannels.Tangent;

            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingLayerName = PromptSortingLayerName;
            canvas.sortingOrder = PromptSortingOrder;
            canvas.additionalShaderChannels = tmpChannels;

            var so = new SerializedObject(canvas);
            so.FindProperty("m_RenderMode").enumValueIndex = (int)RenderMode.WorldSpace;
            so.FindProperty("m_OverrideSorting").boolValue = true;
            so.FindProperty("m_SortingLayerID").intValue = SortingLayer.NameToID(PromptSortingLayerName);
            so.FindProperty("m_SortingOrder").intValue = PromptSortingOrder;
            so.FindProperty("m_AdditionalShaderChannelsFlag").intValue = (int)tmpChannels;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureCanvasGroup(CanvasGroup group)
        {
            var so = new SerializedObject(group);
            so.FindProperty("m_Alpha").floatValue = 0f;
            so.FindProperty("m_Interactable").boolValue = false;
            so.FindProperty("m_BlocksRaycasts").boolValue = false;
            so.FindProperty("m_IgnoreParentGroups").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureTextRectTransform(RectTransform rt)
        {
            var so = new SerializedObject(rt);
            so.FindProperty("m_LocalPosition").vector3Value = Vector3.zero;
            so.FindProperty("m_LocalRotation").quaternionValue = Quaternion.identity;
            so.FindProperty("m_LocalScale").vector3Value = Vector3.one;
            so.FindProperty("m_AnchorMin").vector2Value = Vector2.zero;
            so.FindProperty("m_AnchorMax").vector2Value = Vector2.one;
            so.FindProperty("m_Pivot").vector2Value = new Vector2(0.5f, 0.5f);
            so.FindProperty("m_AnchoredPosition").vector2Value = Vector2.zero;
            so.FindProperty("m_SizeDelta").vector2Value = Vector2.zero;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigurePromptText(TextMeshProUGUI tmp, TMP_FontAsset silverFont, TMP_SpriteAsset spriteAsset)
        {
            tmp.font = silverFont;
            if (silverFont.material != null)
            {
                tmp.fontSharedMaterial = silverFont.material;
            }

            tmp.spriteAsset = spriteAsset;
            tmp.enableAutoSizing = false;
            tmp.fontSize = PromptFontSize;
            tmp.color = Color.white;
            tmp.tintAllSprites = false;
            tmp.richText = true;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            tmp.text = PlatformDropTutorialPrompt.DefaultFallbackMarkup;

            var so = new SerializedObject(tmp);
            so.FindProperty("m_fontAsset").objectReferenceValue = silverFont;
            so.FindProperty("m_sharedMaterial").objectReferenceValue = silverFont.material;
            so.FindProperty("m_spriteAsset").objectReferenceValue = spriteAsset;
            so.FindProperty("m_enableAutoSizing").boolValue = false;
            so.FindProperty("m_fontSize").floatValue = PromptFontSize;
            so.FindProperty("m_fontSizeBase").floatValue = PromptFontSize;
            so.FindProperty("m_tintAllSprites").boolValue = false;
            so.FindProperty("m_isRichText").boolValue = true;
            so.FindProperty("m_RaycastTarget").boolValue = false;
            so.FindProperty("m_text").stringValue = PlatformDropTutorialPrompt.DefaultFallbackMarkup;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureLocalizedFont(LocalizedFont localizedFont)
        {
            var so = new SerializedObject(localizedFont);
            so.FindProperty("useLanguageNamesFont").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigurePromptComponent(
            PlatformDropTutorialPrompt prompt,
            Transform promptRoot,
            CanvasGroup canvasGroup,
            TMP_Text promptText)
        {
            var so = new SerializedObject(prompt);
            so.FindProperty("promptRoot").objectReferenceValue = promptRoot;
            so.FindProperty("promptCanvasGroup").objectReferenceValue = canvasGroup;
            so.FindProperty("promptText").objectReferenceValue = promptText;
            so.FindProperty("showDelay").floatValue = 2.0f;
            so.FindProperty("fadeInDuration").floatValue = 0.5f;
            so.FindProperty("fadeOutDuration").floatValue = 0.35f;
            so.FindProperty("floatAmplitude").floatValue = 0.125f;
            so.FindProperty("floatSpeed").floatValue = 3.0f;
            so.FindProperty("promptLocalOffset").vector3Value = DefaultPromptLocalOffset;
            so.FindProperty("pixelSnapFloating").boolValue = true;
            so.FindProperty("downActionPath").stringValue = PlatformDropTutorialPrompt.DefaultDownActionPath;
            so.FindProperty("jumpActionPath").stringValue = PlatformDropTutorialPrompt.DefaultJumpActionPath;
            so.FindProperty("joinSeparator").stringValue = PlatformDropTutorialPrompt.DefaultJoinSeparator;
            so.FindProperty("fallbackMarkup").stringValue = PlatformDropTutorialPrompt.DefaultFallbackMarkup;
            so.FindProperty("playerTag").stringValue = "PlayerBody";
            so.FindProperty("topSurfaceTolerance").floatValue = 0.16f;
            so.FindProperty("minContactNormalY").floatValue = 0.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(LogPrefix + message);
            }
        }
    }
}
#endif
