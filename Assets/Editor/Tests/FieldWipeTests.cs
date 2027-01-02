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
