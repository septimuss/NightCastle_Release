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

        private WorldTime clock;
        private bool started;

        private void Awake()
        {
            worldLight = GetComponent<Light2D>();
        }

        private void Start()
        {
            started = true;
            RefreshNow();
        }

        private void OnEnable()
        {
            // Defer first binding until Start, after the scene's Awake calls.
            if (started) RefreshNow();
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void Unbind()
        {
            // Never use the auto-creating singleton accessor during teardown.
            if (clock != null)
            {
                clock.WorldTimeChanged -= OnWorldTimeChanged;
                clock.WorldTimeDayChanged -= OnWorldTimeChanged;
            }
            clock = null;
        }

        // Read the restored clock even when AddMinute is suspended by ProtectArrival.
        // This does not start the clock, advance time, or notify gameplay listeners.
        public bool RefreshNow()
        {
            if (!isActiveAndEnabled) return false;
            WorldTime source = WorldTime.Instance;
            if (source == null) return false;
            if (clock != source)
            {
                Unbind();
                clock = source;
                clock.WorldTimeChanged += OnWorldTimeChanged;
                clock.WorldTimeDayChanged += OnWorldTimeChanged;
            }
            return source.currentTime != null && ApplyTime(source.currentTime.timeSpan);
        }

        public void LightColorChange(float _value)
        {
            if (worldLight != null && gradient != null)
                worldLight.color = gradient.Evaluate(_value);
        }

        private void OnWorldTimeChanged(object sender, TimeSpan newTime)
        {
            if (isActiveAndEnabled) ApplyTime(newTime);
        }

        private bool ApplyTime(TimeSpan time)
        {
            if (worldLight == null) worldLight = GetComponent<Light2D>();
            if (worldLight == null || gradient == null) return false;
            LightColorChange(PercentOfDay(time));
            // Legacy observers may read the last color. It is never a scene input.
            var manager = DaynightManager.Instance;
            if (manager != null) manager.SaveWorldLight(worldLight.color);
            return true;
        }

        private static float PercentOfDay(TimeSpan timeSpan)
        {
            return (float)timeSpan.TotalMinutes % WorldTimeConstants.MinutesInDay
                / WorldTimeConstants.MinutesInDay;
        }
    }
}
