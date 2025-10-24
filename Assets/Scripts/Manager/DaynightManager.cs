using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class DaynightManager : Singleton<DaynightManager>
{
    public float worldVolumeWeight;
    public Color worldLightColor;

    public void DaynightSetting()
    {
        Volume ppv = FindFirstObjectByType<Volume>();
        GameObject gl = GameObject.FindWithTag("Global Light");
        Light2D light = gl.GetComponent<Light2D>();
        if (ppv != null)
        {
            ppv.weight = worldVolumeWeight;
        }
        if (light != null)
        {
            light.color = worldLightColor;
        }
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
