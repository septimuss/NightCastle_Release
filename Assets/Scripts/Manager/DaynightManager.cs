using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using SceneLight = global::WorldTime.WorldLight;

public class DaynightManager : Singleton<DaynightManager>
{
    public float worldVolumeWeight;
    public Color worldLightColor;

    public void DaynightSetting()
    {
        // Keep the legacy Volume path unchanged for a lighting-only comparison.
        Volume ppv = FindFirstObjectByType<Volume>();
        if (ppv != null)
        {
            ppv.weight = worldVolumeWeight;
        }

        RefreshSceneLights(SceneManager.GetActiveScene());
    }

    // Call once after the arrival callback, before validating the world camera.
    // No global tag lookup, no transfer of the previous scene's gradient color.
    // Zero means no active WorldLight. Fixed-light scenes keep their authored color.
    // A negative result means an invalid scene or an incomplete refresh.
    public static int RefreshSceneLights(Scene destination)
    {
        if (!destination.IsValid() || !destination.isLoaded) return -1;
        int applied = 0;
        bool failed = false;
        foreach (var root in destination.GetRootGameObjects())
        {
            if (!root.activeInHierarchy) continue;
            foreach (var light in root.GetComponentsInChildren<SceneLight>(false))
            {
                if (light == null || !light.isActiveAndEnabled) continue;
                if (light.RefreshNow())
                {
                    applied++;
                    continue;
                }
                failed = true;
                Debug.LogWarning("[WorldLight] Could not apply the scene clock to " +
                    destination.name + "/" + light.name, light);
            }
        }
        return failed ? -1 : applied;
    }

    public void SaveWorldVolume(float _weight)
    {
        worldVolumeWeight = _weight;
    }

    public void SaveWorldLight(Color _color)
    {
        worldLightColor = _color;
    }
}
