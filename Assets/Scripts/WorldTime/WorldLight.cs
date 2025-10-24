using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WorldTime
{
    [RequireComponent(typeof(Light2D))]
    public class WorldLight : MonoBehaviour
    {
        public Light2D worldLight;
        public Gradient gradient;

        private void Awake()
        {
            worldLight = GetComponent<Light2D>();
        }
        private void Start()
        {
            if (WorldTime.Instance != null)
            {
                WorldTime.Instance.WorldTimeChanged += OnWorldTimeChanged;
            }
        }
        private void OnDestroy()
        {
            if(WorldTime.Instance != null)
            {
                WorldTime.Instance.WorldTimeChanged -= OnWorldTimeChanged;
            }
        }
        public void LightColorChange(float _value)
        {
            worldLight.color = gradient.Evaluate(_value);
        }

        private void OnWorldTimeChanged(object sender, TimeSpan newTime)
        {
            float value = PercentOfDay(newTime);
            LightColorChange(value);
            DaynightManager.Instance.SaveWorldLight(worldLight.color);
        }

        private float PercentOfDay(TimeSpan timeSpan)
        {
            return (float)timeSpan.TotalMinutes % WorldTimeConstants.MinutesInDay / WorldTimeConstants.MinutesInDay;
        }
    }

}


