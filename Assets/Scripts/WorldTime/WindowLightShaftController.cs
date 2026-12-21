using System;
using UnityEngine;
using static WorldTime.WorldTimeConstants;

namespace WorldTime
{
    [DisallowMultipleComponent]
    public sealed class WindowLightShaftController : MonoBehaviour
    {
        [Serializable]
        private struct Shaft
        {
            public SpriteRenderer renderer;
            [Min(0)] public float intensity;
        }

        [SerializeField] private WorldTime clock;
        [SerializeField] private Gradient gradient = DefaultGradient();
        [SerializeField, Min(0)] private float groupIntensity = 1f;
        [SerializeField] private Shaft[] shafts = Array.Empty<Shaft>();

        private int lastMinute = -1;
        private int nextSearchFrame;
        private bool warned;

        private void OnEnable() => RefreshNow();

        private void OnDisable()
        {
            ApplyColor(Color.clear);
            lastMinute = -1;
        }

        private void OnValidate() => lastMinute = -1;

        public void RefreshNow()
        {
            if (!isActiveAndEnabled) return;
            lastMinute = -1;
            nextSearchFrame = 0;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (!clock && Time.frameCount >= nextSearchFrame)
            {
                clock = FindFirstObjectByType<WorldTime>();
                nextSearchFrame = Time.frameCount + 30;
            }

            if (!clock || clock.currentTime == null)
            {
                if (lastMinute != -2) ApplyColor(Color.clear);
                lastMinute = -2;
                return;
            }

            var time = clock.currentTime.timeSpan;
            int minute = time.Hours * 60 + time.Minutes;
            if (minute == lastMinute) return;
            lastMinute = minute;
            ApplyColor(EvaluateColor(minute));
        }

        public Color EvaluateColor(int minute) => gradient.Evaluate(minute / (float)MinutesInDay);

        private void ApplyColor(Color color)
        {
            float alpha = color.a * groupIntensity;
            foreach (var shaft in shafts)
            {
                if (!shaft.renderer)
                {
                    if (!warned) Debug.LogWarning("Missing window light renderer.", this);
                    warned = true;
                    continue;
                }
                color.a = Mathf.Clamp01(alpha * shaft.intensity);
                shaft.renderer.color = color;
            }
        }

        private static Gradient DefaultGradient()
        {
            var colors = new GradientColorKey[8];
            var alphas = new GradientAlphaKey[8];
            void Key(int index, int hour, byte r, byte g, byte b, float alpha)
            {
                float t = hour * 60f / MinutesInDay;
                colors[index] = new GradientColorKey(new Color32(r, g, b, 255), t);
                alphas[index] = new GradientAlphaKey(alpha, t);
            }

            Key(0, MidnightHour, 135, 149, 207, 0f);
            Key(1, MorningHour, 180, 191, 231, .015f);
            Key(2, DaybreakHour, 255, 213, 160, .070f);
            Key(3, NoonHour, 213, 234, 255, .100f);
            Key(4, AfternoonHour, 255, 174, 114, .085f);
            Key(5, EveningHour, 172, 182, 229, .020f);
            Key(6, NightHour, 145, 174, 245, .030f);
            Key(7, 24, 135, 149, 207, 0f);
            var result = new Gradient { mode = GradientMode.Blend };
            result.SetKeys(colors, alphas);
            return result;
        }
    }
}
