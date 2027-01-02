#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightCastle.Editor.Tests
{
    public class PlatformDropTutorialPromptTests
    {
        private readonly List<Object> createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }

            createdObjects.Clear();
        }

        private PlatformDropTutorialPrompt CreateHarness(
            float showDelay = 2.0f,
            float fadeInDuration = 0.5f,
            float fadeOutDuration = 0.35f,
            float floatAmplitude = 0.125f,
            float floatSpeed = 3.0f,
            bool pixelSnap = true)
        {
            GameObject root = new GameObject("TestPlatform");
            createdObjects.Add(root);

            GameObject canvasGo = new GameObject("PromptCanvas", typeof(RectTransform), typeof(CanvasGroup));
            canvasGo.transform.SetParent(root.transform, false);
            CanvasGroup group = canvasGo.GetComponent<CanvasGroup>();
            group.alpha = 0f;

            GameObject textGo = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(canvasGo.transform, false);

            PlatformDropTutorialPrompt prompt = root.AddComponent<PlatformDropTutorialPrompt>();
            var so = new SerializedObject(prompt);
            so.FindProperty("promptRoot").objectReferenceValue = canvasGo.transform;
            so.FindProperty("promptCanvasGroup").objectReferenceValue = group;
            so.FindProperty("promptText").objectReferenceValue = textGo.GetComponent<TMP_Text>();
            so.FindProperty("showDelay").floatValue = showDelay;
            so.FindProperty("fadeInDuration").floatValue = fadeInDuration;
            so.FindProperty("fadeOutDuration").floatValue = fadeOutDuration;
            so.FindProperty("floatAmplitude").floatValue = floatAmplitude;
            so.FindProperty("floatSpeed").floatValue = floatSpeed;
            so.FindProperty("promptLocalOffset").vector3Value = new Vector3(0f, 1.875f, 0f);
            so.FindProperty("pixelSnapFloating").boolValue = pixelSnap;
            so.ApplyModifiedPropertiesWithoutUndo();

            return prompt;
        }

        [Test]
        public void LeavingBeforeShowDelay_ResetsTimerAndStaysHidden()
        {
            PlatformDropTutorialPrompt prompt = CreateHarness(showDelay: 2.0f);

            prompt.StepStateMachine(0.016f, isGroundedOnTop: true);
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.WaitingDelay, prompt.CurrentState);

            prompt.StepStateMachine(1.9f, isGroundedOnTop: true);
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.WaitingDelay, prompt.CurrentState);
            Assert.AreEqual(0f, prompt.CurrentAlpha, 1e-5f);

            prompt.StepStateMachine(0.016f, isGroundedOnTop: false);
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.Hidden, prompt.CurrentState);
            Assert.AreEqual(0f, prompt.DelayTimer, 1e-5f);
            Assert.AreEqual(0f, prompt.CurrentAlpha, 1e-5f);
        }

        [Test]
        public void StayingPastShowDelay_FadesInThenFloatsWithoutPositionJump()
        {
            PlatformDropTutorialPrompt prompt = CreateHarness(showDelay: 2.0f, fadeInDuration: 0.5f, floatAmplitude: 0.125f, floatSpeed: 3.0f, pixelSnap: true);
            Vector3 basePos = prompt.PromptLocalOffset;

            prompt.StepStateMachine(0.016f, true); // Hidden -> WaitingDelay
            prompt.StepStateMachine(2.0f, true);   // WaitingDelay -> FadingIn
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.FadingIn, prompt.CurrentState);
            Assert.AreEqual(0f, prompt.CurrentAlpha, 1e-5f);
            Assert.AreEqual(basePos, prompt.PromptRoot.localPosition);

            prompt.StepStateMachine(0.25f, true);
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.FadingIn, prompt.CurrentState);
            Assert.AreEqual(0.5f, prompt.CurrentAlpha, 1e-4f);
            Assert.AreEqual(basePos, prompt.PromptRoot.localPosition);

            prompt.StepStateMachine(0.25f, true);
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.Floating, prompt.CurrentState);
            Assert.AreEqual(1f, prompt.CurrentAlpha, 1e-5f);
            Assert.AreEqual(basePos, prompt.PromptRoot.localPosition, "페이드 인 완료 직후 위치 튐이 없어야 한다.");

            // Sin(pi/2) = 1 -> +0.125 (2 dots)
            float quarterPeriod = (Mathf.PI * 0.5f) / 3.0f;
            prompt.StepStateMachine(quarterPeriod, true);
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.Floating, prompt.CurrentState);
            Assert.AreEqual(1f, prompt.CurrentAlpha, 1e-5f);
            Assert.AreEqual(basePos.y + 0.125f, prompt.PromptRoot.localPosition.y, 1e-4f);
        }

        [Test]
        public void LeavingDuringFadeInOrFloating_FadesOutFromCurrentAlpha()
        {
            PlatformDropTutorialPrompt prompt = CreateHarness(showDelay: 1.0f, fadeInDuration: 0.5f, fadeOutDuration: 0.4f);

            prompt.StepStateMachine(0.01f, true);
            prompt.StepStateMachine(1.0f, true);
            prompt.StepStateMachine(0.25f, true); // alpha = 0.5
            Assert.AreEqual(0.5f, prompt.CurrentAlpha, 1e-4f);

            // Leave mid fade-in
            prompt.StepStateMachine(0.01f, false);
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.FadingOut, prompt.CurrentState);
            Assert.AreEqual(0.5f, prompt.CurrentAlpha, 1e-4f);

            prompt.StepStateMachine(0.1f, false); // -0.25 -> 0.25
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.FadingOut, prompt.CurrentState);
            Assert.AreEqual(0.25f, prompt.CurrentAlpha, 1e-4f);

            prompt.StepStateMachine(0.1f, false); // -> 0.0 -> Hidden
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.Hidden, prompt.CurrentState);
            Assert.AreEqual(0f, prompt.CurrentAlpha, 1e-5f);
            Assert.AreEqual(prompt.PromptLocalOffset, prompt.PromptRoot.localPosition);
        }

        [Test]
        public void RegroundingDuringFadeOut_FinishesFadeOutSmoothlyThenWaitsShowDelay()
        {
            PlatformDropTutorialPrompt prompt = CreateHarness(showDelay: 2.0f, fadeInDuration: 0.5f, fadeOutDuration: 0.4f);

            prompt.StepStateMachine(0.01f, true);
            prompt.StepStateMachine(2.0f, true);
            prompt.StepStateMachine(0.5f, true); // Floating, alpha = 1.0
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.Floating, prompt.CurrentState);

            prompt.StepStateMachine(0.01f, false); // -> FadingOut
            prompt.StepStateMachine(0.2f, false);  // alpha = 0.5
            Assert.AreEqual(0.5f, prompt.CurrentAlpha, 1e-4f);

            // Re-land while fading out: alpha keeps fading down to 0, no abrupt blink up
            prompt.StepStateMachine(0.1f, true); // alpha = 0.25, regroundDelay = 0.1
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.FadingOut, prompt.CurrentState);
            Assert.AreEqual(0.25f, prompt.CurrentAlpha, 1e-4f);

            prompt.StepStateMachine(0.1f, true); // alpha = 0 -> WaitingDelay with delayTimer = 0.2
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.WaitingDelay, prompt.CurrentState);
            Assert.AreEqual(0f, prompt.CurrentAlpha, 1e-5f);
            Assert.AreEqual(0.2f, prompt.DelayTimer, 1e-4f);

            // Remaining 1.8s triggers fade-in
            prompt.StepStateMachine(1.8f, true);
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.FadingIn, prompt.CurrentState);
        }

        [Test]
        public void CustomShowDelay_IsRespected()
        {
            PlatformDropTutorialPrompt prompt = CreateHarness(showDelay: 0.5f);

            prompt.StepStateMachine(0.01f, true);
            prompt.StepStateMachine(0.49f, true);
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.WaitingDelay, prompt.CurrentState);

            prompt.StepStateMachine(0.02f, true);
            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.FadingIn, prompt.CurrentState);
        }

        [Test]
        public void PixelSnap_SnapsToSixteenthOfUnit()
        {
            Assert.AreEqual(0.0625f, PlatformDropTutorialPrompt.SnapToPixelGrid(0.05f), 1e-6f);
            Assert.AreEqual(0.125f, PlatformDropTutorialPrompt.SnapToPixelGrid(0.12f), 1e-6f);
            Assert.AreEqual(-0.0625f, PlatformDropTutorialPrompt.SnapToPixelGrid(-0.07f), 1e-6f);
        }

        [Test]
        public void OnDisable_ResetsStateAlphaAndLocalPosition()
        {
            PlatformDropTutorialPrompt prompt = CreateHarness(showDelay: 0.5f, fadeInDuration: 0.25f, floatAmplitude: 0.125f, floatSpeed: 3.0f, pixelSnap: true);
            Vector3 basePos = prompt.PromptLocalOffset;

            prompt.StepStateMachine(0.01f, true);
            prompt.StepStateMachine(0.5f, true);
            prompt.StepStateMachine(0.25f, true);
            prompt.StepStateMachine((Mathf.PI * 0.5f) / 3.0f, true);

            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.Floating, prompt.CurrentState);
            Assert.AreEqual(1f, prompt.CurrentAlpha, 1e-5f);
            Assert.AreNotEqual(basePos.y, prompt.PromptRoot.localPosition.y);

            // EditMode에서는 [ExecuteAlways]가 없는 컴포넌트에 SetActive(false) 시 Unity가 OnDisable을 자동 호출하지 않으므로 리플렉션으로 직접 검증
            prompt.gameObject.SetActive(false);
            MethodInfo onDisable = typeof(PlatformDropTutorialPrompt).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(onDisable);
            onDisable.Invoke(prompt, null);

            Assert.AreEqual(PlatformDropTutorialPrompt.PromptState.Hidden, prompt.CurrentState);
            Assert.AreEqual(0f, prompt.CurrentAlpha, 1e-5f);
            Assert.AreEqual(0f, prompt.PromptCanvasGroup.alpha, 1e-5f);
            Assert.AreEqual(basePos, prompt.PromptRoot.localPosition);
        }

        [Test]
        public void Prefab_WhenBuilt_PreservesSourceAndConfiguresDropTutorialCorrectly()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(NightCastle.EditorTools.PlatformDropTutorialPrefabBuilder.TargetPrefabPath) == null)
            {
                Assert.Inconclusive("Platform_Stage1_DropTutorial.prefab이 아직 생성되지 않았습니다. BuildPrefab() 실행 후 재검증하세요.");
            }

            Assert.DoesNotThrow(() => NightCastle.EditorTools.PlatformDropTutorialPrefabBuilder.VerifyPrefab());
        }

        [Test]
        public void Physics2D_TopLandingVsUndersideAndDropThrough_VerifiedOnBuiltPrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                NightCastle.EditorTools.PlatformDropTutorialPrefabBuilder.TargetPrefabPath);
            Assert.IsNotNull(prefab, "Platform_Stage1_DropTutorial.prefab이 존재해야 합니다.");

            // PreviewScene의 독립 PhysicsScene2D를 사용해 Physics2DSettings.asset 오염 없이 물리 시뮬레이션 검증
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                PhysicsScene2D physicsScene = previewScene.GetPhysicsScene2D();
                Assert.IsTrue(physicsScene.IsValid(), "PreviewScene의 PhysicsScene2D가 유효해야 합니다.");

                GameObject platformGo = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
                SceneManager.MoveGameObjectToScene(platformGo, previewScene);
                BoxCollider2D platformCol = platformGo.GetComponent<BoxCollider2D>();
                Assert.IsNotNull(platformCol);

                // Enoch와 동일한 Layer(9=Player), Tag(PlayerBody), 발 CapsuleCollider2D 구성
                GameObject playerGo = new GameObject("TestEnoch");
                SceneManager.MoveGameObjectToScene(playerGo, previewScene);
                playerGo.tag = "PlayerBody";
                playerGo.layer = LayerMask.NameToLayer("Player");

                Rigidbody2D rb = playerGo.AddComponent<Rigidbody2D>();
                rb.gravityScale = 3f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;

                CapsuleCollider2D footCol = playerGo.AddComponent<CapsuleCollider2D>();
                footCol.offset = new Vector2(0f, 0.1f);
                footCol.size = new Vector2(0.6f, 0.2f);
                footCol.direction = CapsuleDirection2D.Horizontal;

                // 1) 아래에서 위로 원웨이 플랫폼 통과 점프 -> 접촉 없어야 함
                playerGo.transform.position = new Vector3(0f, -0.5f, 0f);
                rb.linearVelocity = new Vector2(0f, 8f);
                Physics2D.SyncTransforms();

                bool touchedWhileRisingThrough = false;
                for (int i = 0; i < 10; i++)
                {
                    physicsScene.Simulate(0.02f);
                    if (platformCol.IsTouching(footCol))
                    {
                        touchedWhileRisingThrough = true;
                    }
                }
                Assert.IsFalse(touchedWhileRisingThrough, "아래에서 위로 원웨이 플랫폼 통과 시 충돌 접촉이 발생하면 안 됩니다.");

                // 2) 플랫폼 위에서 착지 -> 접촉 + 법선 확인
                playerGo.transform.position = new Vector3(0f, 0.25f, 0f);
                rb.linearVelocity = new Vector2(0f, -2f);
                Physics2D.SyncTransforms();

                for (int i = 0; i < 20; i++)
                {
                    physicsScene.Simulate(0.02f);
                }

                Assert.IsTrue(platformCol.IsTouching(footCol), "플랫폼 상단 착지 후 IsTouching이 true여야 합니다.");
                ContactPoint2D[] contacts = new ContactPoint2D[4];
                int contactCount = platformCol.GetContacts(contacts);
                Assert.Greater(contactCount, 0, "플랫폼 상단 착지 접촉점이 존재해야 합니다.");
                Assert.LessOrEqual(contacts[0].normal.y, -0.5f, $"플랫폼 기준 상단 착지 법선 Y는 -0.5 이하이어야 합니다. 실제={contacts[0].normal}");

                // 3) 하향 점프 IgnoreCollision 직후 즉시 접촉 해제
                Physics2D.IgnoreCollision(platformCol, footCol, true);
                rb.linearVelocity = new Vector2(0f, -1.5f);
                physicsScene.Simulate(0.02f);
                Assert.IsFalse(platformCol.IsTouching(footCol), "하향 점프 IgnoreCollision 이후 즉시 IsTouching이 false여야 합니다.");
            }
            finally
            {
                if (previewScene.IsValid())
                {
                    EditorSceneManager.ClosePreviewScene(previewScene);
                }
            }
        }
    }
}
#endif
