using System;
using UnityEngine;
using static WorldTime.WorldTimeConstants;

namespace WorldTime
{
    [DisallowMultipleComponent]
    public sealed class DynamicFarGroundController : MonoBehaviour
    {
        [Serializable]
        private struct CloudLayer
        {
            public Renderer renderer;
            [Range(0f, 1f)] public float parallaxFactor;
            public float autoDriftPxPerSec;
            [Range(0f, 1f)] public float hazeAmount;
        }

        [Header("References")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private WorldTime clock;
        [SerializeField] private Renderer skyRenderer;
        [SerializeField] private Renderer mountainsRenderer;
        [SerializeField] private CloudLayer[] cloudLayers = Array.Empty<CloudLayer>();

        [Header("Celestial")]
        [SerializeField] private SpriteRenderer starsPhaseA;
        [SerializeField] private SpriteRenderer starsPhaseB;
        [SerializeField] private Transform sunGroup;
        [SerializeField] private SpriteRenderer sunDisc;
        [SerializeField] private SpriteRenderer sunGlow;
        [SerializeField] private Transform moonGroup;
        [SerializeField] private SpriteRenderer moonDisc;
        [SerializeField] private SpriteRenderer moonGlow;

        [Header("Pixel Metrics")]
        [SerializeField] private float pixelsPerUnit = 16f;
        [SerializeField] private float viewWidthPx = 320f;
        [SerializeField] private float viewHeightPx = 180f;

        public float ViewHeightPx => viewHeightPx;

        [Header("Visibility (Optional RoomManager Filter)")]
        [SerializeField, Range(0f, 1f)] private float globalAlpha = 1f;
        [SerializeField] private int[] hiddenRoomIds = Array.Empty<int>();
        [SerializeField] private float fadeSpeed = 3f;

        private float currentAlpha = 1f;
        private float driftTimer;
        private int nextSearchFrame;

        private MaterialPropertyBlock skyBlock;
        private MaterialPropertyBlock mtnBlock;
        private MaterialPropertyBlock[] cloudBlocks;

        // Cached Shader IDs
        private static readonly int DayWeightId = Shader.PropertyToID("_DayWeight");
        private static readonly int EveWeightId = Shader.PropertyToID("_EveWeight");
        private static readonly int NightWeightId = Shader.PropertyToID("_NightWeight");
        private static readonly int DawnTintStrengthId = Shader.PropertyToID("_DawnTintStrength");
        private static readonly int GlobalAlphaId = Shader.PropertyToID("_GlobalAlpha");
        private static readonly int Ramp0Id = Shader.PropertyToID("_Ramp0");
        private static readonly int Ramp1Id = Shader.PropertyToID("_Ramp1");
        private static readonly int Ramp2Id = Shader.PropertyToID("_Ramp2");
        private static readonly int Ramp3Id = Shader.PropertyToID("_Ramp3");
        private static readonly int HazeColorId = Shader.PropertyToID("_HazeColor");
        private static readonly int HazeAmountId = Shader.PropertyToID("_HazeAmount");
        private static readonly int OffsetUId = Shader.PropertyToID("_OffsetU");

        // Pre-baked 4-Tone Ramps
        private static readonly Color[] DayRamp = {
            Hex("#6C7E98"), Hex("#9CAEC4"), Hex("#D0DAE4"), Hex("#F4F4EE")
        };
        private static readonly Color[] EveRamp = {
            Hex("#482A52"), Hex("#86445C"), Hex("#D0705C"), Hex("#FCB874")
        };
        private static readonly Color[] NightRamp = {
            Hex("#18223C"), Hex("#283656"), Hex("#44567A"), Hex("#6C80A4")
        };

        private static readonly Color DayHaze = Hex("#B6C6D4");
        private static readonly Color EveHaze = Hex("#C68274");
        private static readonly Color NightHaze = Hex("#38486A");

        private void Awake()
        {
            EnsurePropertyBlocks();
        }

        private void OnEnable()
        {
            EnsurePropertyBlocks();
            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.RoomChanged += OnRoomChanged;
                bool hide = Array.IndexOf(hiddenRoomIds, RoomManager.Instance.currentRoom) >= 0;
                globalAlpha = hide ? 0f : 1f;
                currentAlpha = globalAlpha;
            }
        }

        private void OnDisable()
        {
            if (RoomManager.Instance != null)
                RoomManager.Instance.RoomChanged -= OnRoomChanged;
        }

        private void LateUpdate()
        {
            EnsurePropertyBlocks();
            ResolveReferences();
            if (targetCamera == null) return;

            // 1. 카메라 위치 추적 (1픽셀 그리드 스냅)
            Vector3 camPos = targetCamera.transform.position;
            float snappedX = Mathf.Round(camPos.x * pixelsPerUnit) / pixelsPerUnit;
            float snappedY = Mathf.Round(camPos.y * pixelsPerUnit) / pixelsPerUnit;
            transform.position = new Vector3(snappedX, snappedY, 0f);

            // 2. 실내/지하 방 가시성 페이드
            currentAlpha = Mathf.MoveTowards(currentAlpha, globalAlpha, fadeSpeed * Time.unscaledDeltaTime);

            // 3. 시간대 가중치 평가 (WorldTime 없는 프리뷰 씬에서는 12:00 기준)
            float hour = 12f;
            if (clock != null && clock.currentTime != null)
            {
                var ts = clock.currentTime.timeSpan;
                hour = (float)(ts.TotalMinutes % MinutesInDay) / 60f;
            }
            EvaluateTimeWeights(hour, out float wDay, out float wEve, out float wNgt, out float dawnTint, out float starAlpha);

            // 4. 하늘 및 산맥 크로스페이드 갱신
            UpdateCrossfadeBlock(skyRenderer, skyBlock, wDay, wEve, wNgt, dawnTint, currentAlpha);
            UpdateCrossfadeBlock(mountainsRenderer, mtnBlock, wDay, wEve, wNgt, dawnTint * 0.75f, currentAlpha);

            // 5. 구름 3계층 UV 심리스 스크롤 + 팔레트 리매핑
            driftTimer += Time.deltaTime;
            float wSum = Mathf.Max(0.0001f, wDay + wEve + wNgt);
            Color haze = (DayHaze * wDay + EveHaze * wEve + NightHaze * wNgt) / wSum;
            Color r0 = (DayRamp[0] * wDay + EveRamp[0] * wEve + NightRamp[0] * wNgt) / wSum;
            Color r1 = (DayRamp[1] * wDay + EveRamp[1] * wEve + NightRamp[1] * wNgt) / wSum;
            Color r2 = (DayRamp[2] * wDay + EveRamp[2] * wEve + NightRamp[2] * wNgt) / wSum;
            Color r3 = (DayRamp[3] * wDay + EveRamp[3] * wEve + NightRamp[3] * wNgt) / wSum;

            for (int i = 0; i < cloudLayers.Length; i++)
            {
                var cl = cloudLayers[i];
                if (cl.renderer == null) continue;
                var block = cloudBlocks[i];
                cl.renderer.GetPropertyBlock(block);

                float camOffsetPx = camPos.x * pixelsPerUnit * cl.parallaxFactor;
                float driftPx = driftTimer * cl.autoDriftPxPerSec;
                float offsetU = (camOffsetPx - driftPx) / viewWidthPx;

                block.SetColor(Ramp0Id, r0);
                block.SetColor(Ramp1Id, r1);
                block.SetColor(Ramp2Id, r2);
                block.SetColor(Ramp3Id, r3);
                block.SetColor(HazeColorId, haze);
                block.SetFloat(HazeAmountId, cl.hazeAmount);
                block.SetFloat(OffsetUId, offsetU);
                block.SetFloat(GlobalAlphaId, currentAlpha);
                cl.renderer.SetPropertyBlock(block);
            }

            // 6. 별 2위상 반짝임
            if (starsPhaseA != null)
            {
                float twA = Mathf.Sin(Time.time * 1.4f) > 0f ? 1f : 0.45f;
                starsPhaseA.color = new Color(1f, 1f, 1f, starAlpha * twA * currentAlpha);
            }
            if (starsPhaseB != null)
            {
                float twB = Mathf.Sin(Time.time * 1.4f + Mathf.PI) > 0f ? 1f : 0.45f;
                starsPhaseB.color = new Color(1f, 1f, 1f, starAlpha * twB * currentAlpha);
            }

            // 7. 해·달 호(Arc) 이동 (1픽셀 스냅)
            UpdateCelestialArc(hour);
        }

        private void EnsurePropertyBlocks()
        {
            if (skyBlock == null) skyBlock = new MaterialPropertyBlock();
            if (mtnBlock == null) mtnBlock = new MaterialPropertyBlock();
            if (cloudBlocks == null || cloudBlocks.Length != cloudLayers.Length)
            {
                cloudBlocks = new MaterialPropertyBlock[cloudLayers.Length];
                for (int i = 0; i < cloudBlocks.Length; i++)
                    cloudBlocks[i] = new MaterialPropertyBlock();
            }
        }

        private void UpdateCrossfadeBlock(Renderer r, MaterialPropertyBlock block, float wd, float we, float wn, float dawn, float alpha)
        {
            if (r == null) return;
            r.GetPropertyBlock(block);
            block.SetFloat(DayWeightId, wd);
            block.SetFloat(EveWeightId, we);
            block.SetFloat(NightWeightId, wn);
            block.SetFloat(DawnTintStrengthId, dawn);
            block.SetFloat(GlobalAlphaId, alpha);
            r.SetPropertyBlock(block);
        }

        private void UpdateCelestialArc(float hour)
        {
            // Sun: 05:30 ~ 18:45
            if (sunGroup != null)
            {
                bool showSun = hour >= 5.5f && hour <= 18.75f;
                sunGroup.gameObject.SetActive(showSun);
                if (showSun)
                {
                    float u = (hour - 5.5f) / (18.75f - 5.5f);
                    float px = Mathf.Lerp(-124f, 124f, u);
                    float arc = Mathf.Sin(u * Mathf.PI);
                    float py = Mathf.Lerp(-14f, 64f, arc);
                    sunGroup.localPosition = SnapLocal(px, py);

                    float low = Mathf.Clamp01(1f - arc * 2.1f);
                    Color core = Color.Lerp(Hex("#FFFCE8"), Hex("#FFD68C"), low);
                    Color glow = Color.Lerp(Hex("#FFE8B0"), Hex("#FC844A"), low);
                    if (sunDisc != null) sunDisc.color = new Color(core.r, core.g, core.b, currentAlpha);
                    if (sunGlow != null) sunGlow.color = new Color(glow.r, glow.g, glow.b, (0.55f + low * 0.25f) * currentAlpha);
                }
            }

            // Moon: 18:30 ~ 06:00
            if (moonGroup != null)
            {
                float mh = hour >= 18.5f ? hour - 18.5f : hour + 5.5f;
                bool showMoon = mh >= 0f && mh <= 11.5f;
                moonGroup.gameObject.SetActive(showMoon);
                if (showMoon)
                {
                    float u = mh / 11.5f;
                    float px = Mathf.Lerp(-120f, 120f, u);
                    float arc = Mathf.Sin(u * Mathf.PI);
                    float py = Mathf.Lerp(-8f, 66f, arc);
                    moonGroup.localPosition = SnapLocal(px, py);
                    if (moonDisc != null) moonDisc.color = new Color(1f, 1f, 1f, currentAlpha);
                    if (moonGlow != null) moonGlow.color = new Color(0.55f, 0.65f, 0.88f, 0.45f * currentAlpha);
                }
            }
        }

        private Vector3 SnapLocal(float px, float py)
        {
            return new Vector3(Mathf.Round(px) / pixelsPerUnit, Mathf.Round(py) / pixelsPerUnit, 0f);
        }

        private static void EvaluateTimeWeights(float hour, out float wd, out float we, out float wn, out float dawnTint, out float starAlpha)
        {
            float h = (hour % 24f + 24f) % 24f;
            if (h < 5f)
            {
                wd = 0f; we = 0f; wn = 1f; dawnTint = 0f; starAlpha = 1f;
            }
            else if (h < 6.5f)
            {
                float u = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (h - 5f) / 1.5f);
                wd = 0f; we = u * 0.75f; wn = 1f - u * 0.75f; dawnTint = u * 0.16f; starAlpha = 1f - u * 0.85f;
            }
            else if (h < 8f)
            {
                float u = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (h - 6.5f) / 1.5f);
                wd = 0.25f + 0.75f * u; we = (1f - wd) * 0.85f; wn = (1f - wd) * 0.15f; dawnTint = (1f - u) * 0.14f; starAlpha = 0f;
            }
            else if (h < 15.5f)
            {
                wd = 1f; we = 0f; wn = 0f; dawnTint = 0f; starAlpha = 0f;
            }
            else if (h < 18f)
            {
                float u = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (h - 15.5f) / 2.5f);
                wd = 1f - u; we = u; wn = 0f; dawnTint = 0f; starAlpha = 0f;
            }
            else if (h < 20.5f)
            {
                float u = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (h - 18f) / 2.5f);
                wd = 0f; we = 1f - u; wn = u; dawnTint = 0f; starAlpha = u * 0.92f;
            }
            else
            {
                wd = 0f; we = 0f; wn = 1f; dawnTint = 0f; starAlpha = 1f;
            }
        }

        private void OnRoomChanged(object sender, RoomManager.RoomArgs args)
        {
            bool hide = Array.IndexOf(hiddenRoomIds, args.RoomId) >= 0;
            globalAlpha = hide ? 0f : 1f;
        }

        private void ResolveReferences()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (clock == null && Time.frameCount >= nextSearchFrame)
            {
                clock = FindFirstObjectByType<WorldTime>();
                nextSearchFrame = Time.frameCount + 30;
            }
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
