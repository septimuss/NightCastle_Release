#if UNITY_EDITOR
using NightCastle.Transitions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NightCastle.Editor.Tests
{
    public class FieldWipeTests
    {
        [TestCase(0, -4, FieldWipeDirection.Down, FieldWipeDirection.Up)]
        [TestCase(4, -17, FieldWipeDirection.Down, FieldWipeDirection.Up)]
        [TestCase(3, 2, FieldWipeDirection.Right, FieldWipeDirection.Left)]
        [TestCase(2, 3, FieldWipeDirection.Up, FieldWipeDirection.Down)]
        [TestCase(2, 2, FieldWipeDirection.Auto, FieldWipeDirection.Auto)]
        [TestCase(0, 0, FieldWipeDirection.Auto, FieldWipeDirection.Auto)]
        public void Pair(int x, int y, FieldWipeDirection forward, FieldWipeDirection reverse)
        {
            var end = new Vector2(x, y);
            Assert.AreEqual(forward, PixelTransition.FromPair(Vector2.zero, end));
            Assert.AreEqual(reverse, PixelTransition.FromPair(end, Vector2.zero));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void Progress(int fps)
        {
            Assert.AreEqual(1f, LoadingSceneController.TransitionProgress(0, 0));
            Assert.AreEqual(0f, LoadingSceneController.TransitionProgress(-1, .2f));
            Assert.AreEqual(1f, LoadingSceneController.TransitionProgress(1, .2f));
            for (int i = 0; i <= fps / 5; i++)
                Assert.AreEqual(5f * i / fps, LoadingSceneController.TransitionProgress((float)i / fps, .2f), .00001f);
        }

        [TestCase(true, 99f, 9, false, 1f, 1, true)]
        [TestCase(false, 1f, 1, true, 99f, 9, false)]
        [TestCase(true, 2f, 9, true, 3f, 1, true)]
        [TestCase(true, 3f, 1, true, 2f, 9, false)]
        [TestCase(true, 2f, 1, true, 2f, 9, true)]
        [TestCase(true, 2f, 9, true, 2f, 1, false)]
        public void RoomOrder(bool hit, float distance, int id, bool otherHit, float otherDistance,
                              int otherId, bool expected)
        {
            Assert.AreEqual(expected, RoomManager.Prefer(hit, distance, id, otherHit, otherDistance, otherId));
            Assert.AreNotEqual(expected, RoomManager.Prefer(otherHit, otherDistance, otherId, hit, distance, id));
        }

        [Test]
        public void LoaderContract()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/UI/Loading.prefab");
            Assert.IsNotNull(prefab);
            var loader = prefab.GetComponent<LoadingSceneController>();
            Assert.IsNotNull(loader);
            Assert.AreEqual(LoadingSceneController.LoadPhase.Idle, loader.Phase);
            var fields = new SerializedObject(loader);
            Assert.AreEqual(0.75f, fields.FindProperty("arrivalTimeout").floatValue);
            Assert.IsFalse(fields.FindProperty("traceLoads").boolValue);
            Assert.IsFalse(prefab.GetComponentInChildren<PixelTransition>(true).HasLiveOverlay);
        }

        // Explicit because this opens every relevant enabled build scene as a temporary editor scene.
        [Test, Explicit("Run in Edit Mode before the first playthrough")]
        public void AuditRoomBindings()
        {
            Assert.IsFalse(EditorApplication.isPlayingOrWillChangePlaymode);
            var errors = new System.Collections.Generic.List<string>();
            int inspected = 0, boundaries = 0;
            var original = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            try
            {
                foreach (var item in EditorBuildSettings.scenes)
                {
                    if (!item.enabled) continue;
                    string path = item.path;
                    string name = System.IO.Path.GetFileNameWithoutExtension(path);
                    if (!(name.StartsWith("Stage") || name.StartsWith("EmptyChapel") ||
                          name.StartsWith("BossRoom") || name == "Chapel" || name == "Start")) continue;
                    var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
                    bool own = !scene.IsValid();
                    if (!own && !scene.isLoaded)
                    {
                        errors.Add(path + " is currently unloaded in the editor. Re-run with it closed or loaded.");
                        continue;
                    }
                    if (own) scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path,
                        UnityEditor.SceneManagement.OpenSceneMode.Additive);
                    try
                    {
                        inspected++;
                        int local = 0, brains = 0;
                        var centers = new System.Collections.Generic.HashSet<(int, Vector2)>();
                        foreach (var root in scene.GetRootGameObjects())
                        {
                            brains += root.GetComponentsInChildren<Cinemachine.CinemachineBrain>(true).Length;
                            foreach (var b in root.GetComponentsInChildren<CameraBoundaryManager>(true))
                            {
                                local++;
                                string label = $"{path} / {b.name} / room={b.roomId}";
                                var go = new SerializedObject(b).FindProperty("vrCameraObj").objectReferenceValue as GameObject;
                                if (!go || go.scene != scene || !go.GetComponent<Cinemachine.CinemachineVirtualCamera>())
                                    errors.Add(label + " has no local CinemachineVirtualCamera");
                                var box = b.GetComponent<BoxCollider2D>();
                                if (!b.GetComponent<Collider2D>()) errors.Add(label + " has no room collider");
                                else if (!box)
                                    TestContext.WriteLine(label + " uses trigger-only detection");
                                else if (b.isActiveAndEnabled && box.enabled &&
                                         !centers.Add((b.roomId, b.transform.TransformPoint(box.offset))))
                                    errors.Add(label + " duplicates an active room ID and center");
                                if (go && !go.GetComponent<Cinemachine.CinemachineImpulseListener>())
                                    TestContext.WriteLine(label + " has no optional camera shake listener");
                            }
                        }
                        boundaries += local;
                        TestContext.WriteLine($"{name}: boundaries={local}, local brains={brains} (check persistent or fixed cameras in Play Mode)");
                    }
                    finally
                    {
                        if (own) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
                    }
                }
            }
            finally
            {
                if (original.IsValid() && original.isLoaded)
                    UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
            }
            Assert.Greater(inspected, 0);
            Assert.Greater(boundaries, 0);
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }


        [Test]
        public void LoadingPrefab()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/UI/Loading.prefab");
            foreach (var component in root.GetComponentsInChildren<Component>(true))
                Assert.IsNotNull(component);
            var loader = new SerializedObject(root.GetComponent<LoadingSceneController>());
            var wipe = root.GetComponentInChildren<PixelTransition>();
            Assert.AreEqual(1, root.GetComponentsInChildren<PixelTransition>(true).Length);
            Assert.AreEqual(wipe, loader.FindProperty("pixelTransition").objectReferenceValue);
            Assert.AreEqual(root.GetComponent<CanvasGroup>(), loader.FindProperty("mCanvasGroup").objectReferenceValue);
            var fields = new SerializedObject(wipe);
            var image = (RawImage)fields.FindProperty("overlay").objectReferenceValue;
            Assert.IsFalse(image.enabled || image.maskable || image.raycastTarget);
            Assert.IsTrue(image.GetComponent<CanvasGroup>().ignoreParentGroups);
            Assert.IsTrue(image.GetComponent<Canvas>().overrideSorting);
            Assert.Greater(image.GetComponent<Canvas>().sortingOrder, 510);
            var mat = (Material)fields.FindProperty("template").objectReferenceValue;
            Assert.AreEqual("NightCastle/UI/FieldWipe", mat.shader.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(mat.shader));
            var data = (Texture2D)mat.GetTexture("_EdgeData");
            Assert.AreEqual(320, data.width);
            Assert.AreEqual(1, data.height);
            Assert.AreEqual(FilterMode.Point, data.filterMode);
            Assert.AreEqual(TextureWrapMode.Clamp, data.wrapMode);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(data));
            Assert.IsFalse(importer.sRGBTexture || importer.mipmapEnabled);
            Assert.AreEqual(TextureImporterType.Default, importer.textureType);
            Assert.AreEqual(TextureImporterNPOTScale.None, importer.npotScale);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
        }
    }
}
#endif
