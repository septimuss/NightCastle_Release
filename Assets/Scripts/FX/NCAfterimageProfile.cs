using System;
using UnityEngine;

namespace NightCastle.Afterimages
{
    public sealed class NCAfterimageProfile : ScriptableObject
    {
        [Serializable]
        public sealed class Style
        {
            public string name;
            public bool useAfterimages;
            [Tooltip("기존 잔상 파티클의 공유 머티리얼입니다. 프리팹은 변경하지 않습니다.")]
            public Material legacyMaterial;
            [Min(1)] public float spacingPixels = 6;
            [Min(.01f)] public float lifetime = .16f;
            [Range(1, 12)] public int maxCount = 4;
            [Range(-20,-1)] public int sortingOffset = -1;
            public bool includeWeapons = true;
            [Range(0,1)] public float silhouette = 1;
            [ColorUsage(false)] public Color startColor, middleColor, endColor;
            public AnimationCurve opacity;
            [Tooltip("Unlit HDR 가산 밝기. 실제 빛 번짐은 카메라와 Volume의 Bloom에 따라 달라집니다.")]
            public AnimationCurve emission;
            [Tooltip("1이면 디졸브를 사용하지 않습니다.")]
            [Range(0,1)] public float dissolveStart = 1;
            [Range(1,2)] public int blockSize = 1;
            [Range(0,1)] public float directional;
            public bool innerOutline;
            [ColorUsage(true,true)] public Color outlineColor;
            [Range(0,1)] public float fill = 1;
            public Color Tint(float t) => t < .5f
                ? Color.Lerp(startColor, middleColor, t * 2)
                : Color.Lerp(middleColor, endColor, t * 2 - 1);
        }

        public Material sharedMaterial;
        public Style[] styles;
        public Style Resolve(ParticleSystem legacy, Transform owner)
        {
            if (!sharedMaterial || !sharedMaterial.shader || !sharedMaterial.shader.isSupported ||
                styles == null) return null;
            var renderer = legacy ? legacy.GetComponent<ParticleSystemRenderer>() : null;
            var material = renderer ? renderer.sharedMaterial : null;
            if (material)
                foreach (var s in styles)
                    if (s != null && s.legacyMaterial == material) return s.useAfterimages ? s : null;

            // A newly authored child of a known prefab may have no legacy particle at all.
            for (var t = owner; t; t = t.parent)
            {
                var key = t.name.Replace("(Clone)", "").Trim();
                if (key == "1005_ElfArcher") key = "ElfArcher";
                if (key != "Enoch" && key != "ElfArcher") continue;
                foreach (var s in styles)
                    if (s != null && s.name == key) return s.useAfterimages ? s : null;
            }
            return null;
        }
    }
}
