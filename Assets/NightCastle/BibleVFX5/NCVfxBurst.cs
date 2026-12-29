using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// A shield returns to its own projectile pool immediately after a block.
// These short sprites instead belong to the scene where the impact occurred.
public sealed class NCVfxBurst : MonoBehaviour
{
    private static readonly List<NCVfxBurst> pool = new List<NCVfxBurst>(8);
    private NCVfxArt.Strip sheet;
    private SpriteRenderer image;
    private double began;
    private int room;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPool() => pool.Clear();

    internal static bool Play(Vector3 point, bool block)
    {
        NCVfxArt.Strip effect = block ? NCVfxArt.Block : NCVfxArt.Expire;
        if (!effect.Load()) return false;
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded) return false;
        NCVfxBurst fx = null;
        for (int i = pool.Count - 1; i >= 0; --i)
        {
            NCVfxBurst item = pool[i];
            if (!item) { pool.RemoveAt(i); continue; }
            if (!item.gameObject.activeSelf && item.gameObject.scene == scene) { fx = item; break; }
        }
        if (!fx)
        {
            var renderer = NCVfxArt.Layer(null, "ShieldFlash", 1, "FX");
            fx = renderer.gameObject.AddComponent<NCVfxBurst>();
            fx.image = renderer;
            pool.Add(fx);
        }
        fx.sheet = effect;
        fx.room = BibleRuntime.Room;
        fx.began = Time.timeAsDouble;
        fx.transform.position = NCVfxArt.Snap(point);
        NCVfxArt.Show(fx.image, effect.At(0));
        fx.gameObject.SetActive(true);
        return true;
    }

    private void LateUpdate()
    {
        int index = NCVfxArt.Tick(began);
        if (index >= sheet.Count || room != BibleRuntime.Room)
        {
            NCVfxArt.Show(image, null);
            gameObject.SetActive(false);
        }
        else NCVfxArt.Show(image, sheet.At(index));
    }
    private void OnDestroy() => pool.Remove(this);
}
