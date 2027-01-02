using System;
using UnityEngine;
using static WorldTime.WorldTimeConstants;

namespace WorldTime
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class DynamicFarGroundController : MonoBehaviour
    {
        [Serializable]
        public struct CloudLayer
        {
            public Renderer renderer;
            [Range(0f, 1f)] public float parallaxFactor;
            public float autoDriftPxPerSec;
            [Range(0f, 1f)] public float hazeAmount;
            [Tooltip("Stage4 Storm: 맑은 낮(storm=0)일 때 아래로 숨기는 픽셀 오프셋 (적란운용)")]
            public float clearDayDropPx;
            [Tooltip("Stage4 Storm: 맑은 낮(storm=0)일 때 최소 알파")]
            [Range(0f, 1f)] public float clearDayMinAlpha;
            [Tooltip("Stage4 Storm: 폭풍(storm=1)일 때 풍속 배율")]
            public float stormSpeedMultiplier;
        }

        [Serializable]
        public struct RainLayer
        {
            public Renderer renderer;
            [Range(0f, 1f)] public float parallaxFactor;
            public Vector2 uvVelocityPxPerSec;
            [Range(0f, 1f)] public float appearThreshold;
            [Range(0f, 1f)] public float maxAlpha;
        }

        [Serializable]
        public class ExtraCrossfadeLayer
        {
            public MeshRenderer renderer;
            [Range(0f, 0.55f)] public float parallaxFactor = 0.14f;
            [Tooltip("체크 시 UV 스크롤 대신 우측 앵커 기준 제한 스웨이로 이동(근경 첨탑 기둥용)")]
            public bool useClampedLocalSway = false;
            [Tooltip("useClampedLocalSway 활성 시 좌우 최대 이동량(네이티브 픽셀 단위)")]
            public float maxSwayPixels = 5f;
            [Tooltip("스웨이 반응 감도 (카메라 X 이동당 라디안/계수)")]
            public float swaySensitivity = 0.035f;

            [NonSerialized] public Vector3 baseLocalPosition;
            [NonSerialized] public bool basePosCaptured;
        }

        [Header("References")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private WorldTime clock;
        [SerializeField] private Renderer skyRenderer;
        [SerializeField] private Renderer mountainsRenderer;
        [SerializeField] private CloudLayer[] cloudLayers = Array.Empty<CloudLayer>();

        [Header("Extra Crossfade Architecture Layers (Stage 3 Courtyard 등)")]
        [SerializeField] private ExtraCrossfadeLayer[] extraCrossfadeLayers = Array.Empty<ExtraCrossfadeLayer>();

        [Header("Celestial")]
        [SerializeField] private SpriteRenderer starsPhaseA;
        [SerializeField] private SpriteRenderer starsPhaseB;
        [SerializeField] private Transform sunGroup;
        [SerializeField] private SpriteRenderer sunDisc;
        [SerializeField] private SpriteRenderer sunGlow;
        [SerializeField] private Transform moonGroup;
        [SerializeField] private SpriteRenderer moonDisc;
        [SerializeField] private SpriteRenderer moonGlow;

        [Header("Stage 4 Storm Weather (Clear Day -> Stormy Night)")]
        [SerializeField] private bool enableStormWeather = false;
        [SerializeField] private bool useStormCloudPalette = false;
        [SerializeField] private RainLayer[] rainLayers = Array.Empty<RainLayer>();
        [SerializeField] private SpriteRenderer lightningBoltRenderer;
        [SerializeField] private Sprite[] lightningBoltSprites = Array.Empty<Sprite>();
        [SerializeField] private Vector2 lightningIntervalSec = new Vector2(4.5f, 9.5f);
        [SerializeField] private Vector2 lightningHorizontalRangePx = new Vector2(-110f, 110f);
        [SerializeField] private float lightningYOffsetPx = 22f;

        [Header("Pixel Metrics")]
        [SerializeField] private float pixelsPerUnit = 16f;
        [SerializeField] private float viewWidthPx = 320f;
        [SerializeField] private float viewHeightPx = 180f;
        [SerializeField] private bool snapRootToPixelGrid = false;

        public float ViewHeightPx => viewHeightPx;

        [Header("Visibility (Optional RoomManager Filter)")]
        [SerializeField, Range(0f, 1f)] private float globalAlpha = 1f;
        [SerializeField] private int[] hiddenRoomIds = Array.Empty<int>();
        [SerializeField] private float fadeSpeed = 3f;

        private float currentAlpha = 1f;
        private int nextSearchFrame;

        private float[] cloudBaseLocalY;
        private float[] cloudAccumulatedDriftPx;
        private Vector2[] rainAccumulatedUvPx;

        private MaterialPropertyBlock skyBlock;
        private MaterialPropertyBlock mtnBlock;
        private MaterialPropertyBlock[] extraCrossfadeBlocks;
        private MaterialPropertyBlock[] cloudBlocks;
        private MaterialPropertyBlock[] rainBlocks;

        // Lightning double-flash state
        private float nextLightningTimer = 3.5f;
        private float flashElapsed = -1f;
        private float currentFlashIntensity;

        // Cached Shader IDs
        private static readonly int DayWeightId = Shader.PropertyToID("_DayWeight");
        private static readonly int EveWeightId = Shader.PropertyToID("_EveWeight");
        private static readonly int NightWeightId = Shader.PropertyToID("_NightWeight");
        private static readonly int DawnTintStrengthId = Shader.PropertyToID("_DawnTintStrength");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        private static readonly int FlashStrengthId = Shader.PropertyToID("_FlashStrength");
        private static readonly int GlobalAlphaId = Shader.PropertyToID("_GlobalAlpha");
        private static readonly int Ramp0Id = Shader.PropertyToID("_Ramp0");
        private static readonly int Ramp1Id = Shader.PropertyToID("_Ramp1");
        private static readonly int Ramp2Id = Shader.PropertyToID("_Ramp2");
        private static readonly int Ramp3Id = Shader.PropertyToID("_Ramp3");
        private static readonly int HazeColorId = Shader.PropertyToID("_HazeColor");
        private static readonly int HazeAmountId = Shader.PropertyToID("_HazeAmount");
        private static readonly int OffsetUId = Shader.PropertyToID("_OffsetU");
        private static readonly int OffsetVId = Shader.PropertyToID("_OffsetV");
        private static readonly int SnapPixelsId = Shader.PropertyToID("_SnapPixels");
        private static readonly int RainAlphaId = Shader.PropertyToID("_RainAlpha");
        private static readonly int FlashBoostId = Shader.PropertyToID("_FlashBoost");

        // HighSky Default 4-Tone Ramps
        private static readonly Color[] DayRamp = { Hex("#6C7E98"), Hex("#9CAEC4"), Hex("#D0DAE4"), Hex("#F4F4EE") };
        private static readonly Color[] EveRamp = { Hex("#482A52"), Hex("#86445C"), Hex("#D0705C"), Hex("#FCB874") };
        private static readonly Color[] NightRamp = { Hex("#18223C"), Hex("#283656"), Hex("#44567A"), Hex("#6C80A4") };

        // Stage 4 Spire Storm 4-Tone Ramps
        private static readonly Color[] SpireDayRamp = { Hex("#7C92AE"), Hex("#AEC0D6"), Hex("#DEE8F0"), Hex("#FAFAF6") };
        private static readonly Color[] SpireEveRamp = { Hex("#382244"), Hex("#70364E"), Hex("#BC6052"), Hex("#F6AA68") };
        private static readonly Color[] SpireNightStormRamp = { Hex("#101624"), Hex("#1C2638"), Hex("#2E3C52"), Hex("#485A72") };
        private static readonly Color[] SpireLightningRamp = { Hex("#2A3852"), Hex("#567092"), Hex("#9CC2E0"), Hex("#E8F8FF") };

        private static readonly Color DayHaze = Hex("#B6C6D4");
        private static readonly Color EveHaze = Hex("#C68274");
        private static readonly Color NightHaze = Hex("#38486A");
        private static readonly Color SkyFlashTint = Hex("#8CB2E0");
        private static readonly Color SeaFlashTint = Hex("#A4C6E8");

        private void Awake()
        {
            EnsureRuntimeBuffers();
            if (lightningBoltRenderer != null)
                lightningBoltRenderer.enabled = false;
        }

        private void OnEnable()
        {
            EnsureRuntimeBuffers();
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
            EnsureRuntimeBuffers();
            ResolveReferences();
            if (targetCamera == null) return;

            // 1. 카메라 위치 추적
            Vector3 camPos = targetCamera.transform.position;
            float rootX = snapRootToPixelGrid
                ? Mathf.Round(camPos.x * pixelsPerUnit) / pixelsPerUnit
                : camPos.x;
            float rootY = snapRootToPixelGrid
                ? Mathf.Round(camPos.y * pixelsPerUnit) / pixelsPerUnit
                : camPos.y;
            transform.position = new Vector3(rootX, rootY, 0f);

            // 2. 실내/지하 방 가시성 페이드
            currentAlpha = Mathf.MoveTowards(currentAlpha, globalAlpha, fadeSpeed * Time.unscaledDeltaTime);

            // 3. 시간대 가중치 및 폭풍 강도(stormFactor) 평가
            float hour = 12f;
            if (clock != null && clock.currentTime != null)
            {
                var ts = clock.currentTime.timeSpan;
                hour = (float)(ts.TotalMinutes % MinutesInDay) / 60f;
            }

            EvaluateTimeWeights(hour, out float wDay, out float wEve, out float wNgt, out float dawnTint, out float starAlpha);
            float stormFactor = enableStormWeather ? EvaluateStormFactor(hour) : 0f;

            // 4. 원경 번개 더블 플래시 갱신
            UpdateLightningFlash(stormFactor);

            // 5. 하늘 및 운해/산맥 크로스페이드 갱신
            UpdateCrossfadeBlock(skyRenderer, skyBlock, wDay, wEve, wNgt, dawnTint, SkyFlashTint, currentFlashIntensity * 0.36f, currentAlpha);
            UpdateCrossfadeBlock(mountainsRenderer, mtnBlock, wDay, wEve, wNgt, dawnTint * 0.75f, SeaFlashTint, currentFlashIntensity * 0.22f, currentAlpha);

            // 5-1. 추가 건축 크로스페이드 레이어 (Stage 3 Courtyard 등)
            if (extraCrossfadeLayers != null && extraCrossfadeLayers.Length > 0)
            {
                float worldWidthUnits = viewWidthPx / Mathf.Max(1f, pixelsPerUnit);
                for (int i = 0; i < extraCrossfadeLayers.Length; i++)
                {
                    var layer = extraCrossfadeLayers[i];
                    if (layer == null || layer.renderer == null) continue;

                    if (!layer.basePosCaptured)
                    {
                        layer.baseLocalPosition = layer.renderer.transform.localPosition;
                        layer.basePosCaptured = true;
                    }

                    float offsetU = 0f;
                    if (layer.useClampedLocalSway)
                    {
                        // 우측 앵커 첨탑은 텍스처 우측 끝(x=319)이 불투명하므로 localPosition.x를 [0, +maxSway] 범위로만 이동해야
                        // 우측 가장자리가 뷰포트 밖으로 미세하게 확장되어 빈 틈새가 생기지 않음
                        float maxSway = Mathf.Max(0f, layer.maxSwayPixels);
                        float sway01 = 0.5f - 0.5f * Mathf.Sin(camPos.x * layer.swaySensitivity);
                        float swayUnits = Mathf.Clamp(sway01 * maxSway, 0f, maxSway) / Mathf.Max(1f, pixelsPerUnit);
                        var lp = layer.baseLocalPosition;
                        lp.x = layer.baseLocalPosition.x + swayUnits;
                        layer.renderer.transform.localPosition = lp;
                        offsetU = 0f;
                    }
                    else
                    {
                        offsetU = (camPos.x * layer.parallaxFactor) / worldWidthUnits;
                    }

                    var block = extraCrossfadeBlocks[i];
                    layer.renderer.GetPropertyBlock(block);
                    block.SetFloat(DayWeightId, wDay);
                    block.SetFloat(EveWeightId, wEve);
                    block.SetFloat(NightWeightId, wNgt);
                    block.SetFloat(DawnTintStrengthId, dawnTint * 0.75f);
                    block.SetColor(FlashColorId, SeaFlashTint);
                    block.SetFloat(FlashStrengthId, currentFlashIntensity * 0.22f);
                    block.SetFloat(GlobalAlphaId, currentAlpha);
                    block.SetFloat(OffsetUId, offsetU);
                    block.SetFloat(SnapPixelsId, 0f);
                    layer.renderer.SetPropertyBlock(block);
                }
            }

            // 6. 구름 3계층 UV 심리스 스크롤 + 적란운 상승 + 4-Tone 팔레트 리매핑
            float dt = Time.deltaTime;
            float wSum = Mathf.Max(0.0001f, wDay + wEve + wNgt);
            Color haze = (DayHaze * wDay + EveHaze * wEve + NightHaze * wNgt) / wSum;

            Color[] dRamp = useStormCloudPalette ? SpireDayRamp : DayRamp;
            Color[] eRamp = useStormCloudPalette ? SpireEveRamp : EveRamp;
            Color[] nRamp = useStormCloudPalette ? SpireNightStormRamp : NightRamp;

            Color r0 = (dRamp[0] * wDay + eRamp[0] * wEve + nRamp[0] * wNgt) / wSum;
            Color r1 = (dRamp[1] * wDay + eRamp[1] * wEve + nRamp[1] * wNgt) / wSum;
            Color r2 = (dRamp[2] * wDay + eRamp[2] * wEve + nRamp[2] * wNgt) / wSum;
            Color r3 = (dRamp[3] * wDay + eRamp[3] * wEve + nRamp[3] * wNgt) / wSum;

            if (currentFlashIntensity > 0.01f)
            {
                float fBlend = currentFlashIntensity * 0.72f;
                r0 = Color.Lerp(r0, SpireLightningRamp[0], fBlend);
                r1 = Color.Lerp(r1, SpireLightningRamp[1], fBlend);
                r2 = Color.Lerp(r2, SpireLightningRamp[2], fBlend);
                r3 = Color.Lerp(r3, SpireLightningRamp[3], fBlend);
            }

            for (int i = 0; i < cloudLayers.Length; i++)
            {
                var cl = cloudLayers[i];
                if (cl.renderer == null) continue;

                float speedMult = enableStormWeather && cl.stormSpeedMultiplier > 1f
                    ? Mathf.Lerp(1f, cl.stormSpeedMultiplier, stormFactor)
                    : 1f;
                cloudAccumulatedDriftPx[i] += dt * cl.autoDriftPxPerSec * speedMult;

                // 맑은 낮 -> 폭풍 밤 적란운 상승 보간
                if (enableStormWeather && cl.clearDayDropPx > 0.01f)
                {
                    float rawDropPx = (1f - stormFactor) * cl.clearDayDropPx;
                    float dropPx = snapRootToPixelGrid ? Mathf.Round(rawDropPx) : rawDropPx;
                    Vector3 lp = cl.renderer.transform.localPosition;
                    lp.y = cloudBaseLocalY[i] - (dropPx / pixelsPerUnit);
                    cl.renderer.transform.localPosition = lp;
                }

                float layerAlpha = enableStormWeather && cl.clearDayMinAlpha > 0f && cl.clearDayMinAlpha < 1f
                    ? Mathf.Lerp(cl.clearDayMinAlpha, 1f, stormFactor)
                    : 1f;

                float camOffsetPx = camPos.x * pixelsPerUnit * cl.parallaxFactor;
                float offsetU = (camOffsetPx - cloudAccumulatedDriftPx[i]) / viewWidthPx;

                var block = cloudBlocks[i];
                cl.renderer.GetPropertyBlock(block);
                block.SetColor(Ramp0Id, r0);
                block.SetColor(Ramp1Id, r1);
                block.SetColor(Ramp2Id, r2);
                block.SetColor(Ramp3Id, r3);
                block.SetColor(HazeColorId, haze);
                block.SetFloat(HazeAmountId, cl.hazeAmount);
                block.SetFloat(OffsetUId, offsetU);
                block.SetFloat(GlobalAlphaId, currentAlpha * layerAlpha);
                cl.renderer.SetPropertyBlock(block);
            }

            // 7. 2단 대각선 픽셀 빗줄기 갱신 (Stage 4 Storm)
            UpdateRainLayers(camPos, stormFactor, dt);

            // 8. 별 2위상 반짝임 (폭풍 시 구름에 자연 차폐)
            float effStarAlpha = starAlpha * (1f - stormFactor * 0.88f);
            if (starsPhaseA != null)
            {
                float twA = Mathf.Sin(Time.time * 1.4f) > 0f ? 1f : 0.45f;
                starsPhaseA.color = new Color(1f, 1f, 1f, effStarAlpha * twA * currentAlpha);
            }
            if (starsPhaseB != null)
            {
                float twB = Mathf.Sin(Time.time * 1.4f + Mathf.PI) > 0f ? 1f : 0.45f;
                starsPhaseB.color = new Color(1f, 1f, 1f, effStarAlpha * twB * currentAlpha);
            }

            // 9. 해·달 호(Arc) 이동 (폭풍 시 구름에 차폐)
            UpdateCelestialArc(hour, stormFactor);
        }

        private void EnsureRuntimeBuffers()
        {
            if (skyBlock == null) skyBlock = new MaterialPropertyBlock();
            if (mtnBlock == null) mtnBlock = new MaterialPropertyBlock();

            int extraLen = extraCrossfadeLayers != null ? extraCrossfadeLayers.Length : 0;
            if (extraCrossfadeBlocks == null || extraCrossfadeBlocks.Length != extraLen)
            {
                extraCrossfadeBlocks = new MaterialPropertyBlock[extraLen];
                for (int i = 0; i < extraLen; i++)
                    extraCrossfadeBlocks[i] = new MaterialPropertyBlock();
            }

            if (cloudBlocks == null || cloudBlocks.Length != cloudLayers.Length)
            {
                cloudBlocks = new MaterialPropertyBlock[cloudLayers.Length];
                cloudBaseLocalY = new float[cloudLayers.Length];
                cloudAccumulatedDriftPx = new float[cloudLayers.Length];
                for (int i = 0; i < cloudLayers.Length; i++)
                {
                    cloudBlocks[i] = new MaterialPropertyBlock();
                    if (cloudLayers[i].renderer != null)
                        cloudBaseLocalY[i] = cloudLayers[i].renderer.transform.localPosition.y;
                }
            }

            if (rainBlocks == null || rainBlocks.Length != rainLayers.Length)
            {
                rainBlocks = new MaterialPropertyBlock[rainLayers.Length];
                rainAccumulatedUvPx = new Vector2[rainLayers.Length];
                for (int i = 0; i < rainLayers.Length; i++)
                    rainBlocks[i] = new MaterialPropertyBlock();
            }
        }

        private void UpdateRainLayers(Vector3 camPos, float stormFactor, float dt)
        {
            if (rainLayers == null || rainLayers.Length == 0) return;

            for (int i = 0; i < rainLayers.Length; i++)
            {
                var rl = rainLayers[i];
                if (rl.renderer == null) continue;

                float rainAlpha = 0f;
                if (enableStormWeather && stormFactor > rl.appearThreshold)
                {
                    float norm = Mathf.Clamp01((stormFactor - rl.appearThreshold) / Mathf.Max(0.01f, 1f - rl.appearThreshold));
                    rainAlpha = norm * rl.maxAlpha;
                }

                if (rainAlpha > 0.005f)
                {
                    rainAccumulatedUvPx[i] += rl.uvVelocityPxPerSec * dt;
                    rainAccumulatedUvPx[i].x %= viewWidthPx;
                    rainAccumulatedUvPx[i].y %= viewHeightPx;
                }

                float camOffsetPx = camPos.x * pixelsPerUnit * rl.parallaxFactor;
                float offsetU = (camOffsetPx - rainAccumulatedUvPx[i].x) / viewWidthPx;
                float offsetV = rainAccumulatedUvPx[i].y / viewHeightPx;

                var block = rainBlocks[i];
                rl.renderer.GetPropertyBlock(block);
                block.SetFloat(OffsetUId, offsetU);
                block.SetFloat(OffsetVId, offsetV);
                block.SetFloat(RainAlphaId, rainAlpha);
                block.SetFloat(FlashBoostId, currentFlashIntensity);
                block.SetFloat(GlobalAlphaId, currentAlpha);
                rl.renderer.SetPropertyBlock(block);
            }
        }

        private void UpdateLightningFlash(float stormFactor)
        {
            if (!enableStormWeather || stormFactor < 0.7f)
            {
                currentFlashIntensity = 0f;
                flashElapsed = -1f;
                if (lightningBoltRenderer != null) lightningBoltRenderer.enabled = false;
                return;
            }

            if (flashElapsed < 0f)
            {
                currentFlashIntensity = 0f;
                nextLightningTimer -= Time.deltaTime;
                if (nextLightningTimer <= 0f)
                {
                    flashElapsed = 0f;
                    nextLightningTimer = UnityEngine.Random.Range(lightningIntervalSec.x, lightningIntervalSec.y);

                    if (lightningBoltRenderer != null && lightningBoltSprites.Length > 0)
                    {
                        lightningBoltRenderer.sprite = lightningBoltSprites[UnityEngine.Random.Range(0, lightningBoltSprites.Length)];
                        float rx = UnityEngine.Random.Range(lightningHorizontalRangePx.x, lightningHorizontalRangePx.y);
                        lightningBoltRenderer.transform.localPosition = SnapLocal(rx, lightningYOffsetPx);
                    }
                }
            }
            else
            {
                flashElapsed += Time.deltaTime;
                // Double-flash envelope: [0..0.09s] Peak1 -> [0.09..0.15s] Dip -> [0.15..0.22s] Peak2 -> Done
                if (flashElapsed < 0.09f)
                    currentFlashIntensity = 0.95f;
                else if (flashElapsed < 0.15f)
                    currentFlashIntensity = 0.25f;
                else if (flashElapsed < 0.22f)
                    currentFlashIntensity = 0.75f;
                else
                {
                    currentFlashIntensity = 0f;
                    flashElapsed = -1f;
                }
            }

            if (lightningBoltRenderer != null)
            {
                bool showBolt = currentFlashIntensity >= 0.65f && currentAlpha > 0.05f;
                lightningBoltRenderer.enabled = showBolt;
                if (showBolt)
                    lightningBoltRenderer.color = new Color(1f, 1f, 1f, currentFlashIntensity * currentAlpha);
            }
        }

        private void UpdateCrossfadeBlock(Renderer r, MaterialPropertyBlock block, float wd, float we, float wn, float dawn, Color flashCol, float flashStrength, float alpha)
        {
            if (r == null) return;
            r.GetPropertyBlock(block);
            block.SetFloat(DayWeightId, wd);
            block.SetFloat(EveWeightId, we);
            block.SetFloat(NightWeightId, wn);
            block.SetFloat(DawnTintStrengthId, dawn);
            block.SetColor(FlashColorId, flashCol);
            block.SetFloat(FlashStrengthId, flashStrength);
            block.SetFloat(GlobalAlphaId, alpha);
            r.SetPropertyBlock(block);
        }

        private void UpdateCelestialArc(float hour, float stormFactor)
        {
            if (sunGroup != null)
            {
                bool showSun = hour >= 5.5f && hour <= 18.75f;
                float sunVis = Mathf.Clamp01(1f - stormFactor * 0.85f);
                sunGroup.gameObject.SetActive(showSun && sunVis > 0.05f);
                if (showSun && sunVis > 0.05f)
                {
                    float u = (hour - 5.5f) / (18.75f - 5.5f);
                    float px = Mathf.Lerp(-124f, 124f, u);
                    float arc = Mathf.Sin(u * Mathf.PI);
                    float py = Mathf.Lerp(-14f, 64f, arc);
                    sunGroup.localPosition = SnapLocal(px, py);

                    float low = Mathf.Clamp01(1f - arc * 2.1f);
                    Color core = Color.Lerp(Hex("#FFFCE8"), Hex("#FFD68C"), low);
                    Color glow = Color.Lerp(Hex("#FFE8B0"), Hex("#FC844A"), low);
                    if (sunDisc != null) sunDisc.color = new Color(core.r, core.g, core.b, currentAlpha * sunVis);
                    if (sunGlow != null) sunGlow.color = new Color(glow.r, glow.g, glow.b, (0.55f + low * 0.25f) * currentAlpha * sunVis);
                }
            }

            if (moonGroup != null)
            {
                float mh = hour >= 18.5f ? hour - 18.5f : hour + 5.5f;
                bool showMoon = mh >= 0f && mh <= 11.5f;
                float moonVis = Mathf.Max(0.15f, 1f - stormFactor * 0.82f);
                moonGroup.gameObject.SetActive(showMoon);
                if (showMoon)
                {
                    float u = mh / 11.5f;
                    float px = Mathf.Lerp(-120f, 120f, u);
                    float arc = Mathf.Sin(u * Mathf.PI);
                    float py = Mathf.Lerp(-8f, 66f, arc);
                    moonGroup.localPosition = SnapLocal(px, py);
                    if (moonDisc != null) moonDisc.color = new Color(1f, 1f, 1f, currentAlpha * moonVis);
                    if (moonGlow != null) moonGlow.color = new Color(0.55f, 0.65f, 0.88f, 0.45f * currentAlpha * moonVis);
                }
            }
        }

        private static float EvaluateStormFactor(float hour)
        {
            float h = (hour % 24f + 24f) % 24f;
            if (h >= 7.5f && h <= 15.5f) return 0f;
            if (h > 15.5f && h < 18.5f)
            {
                float u = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (h - 15.5f) / 3f);
                return 0.55f * u;
            }
            if (h >= 18.5f && h < 20.5f)
            {
                float u = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (h - 18.5f) / 2f);
                return 0.55f + 0.45f * u;
            }
            if (h >= 20.5f || h < 4.5f) return 1f;
            // 04:30 ~ 07:30 Dawn clearing
            float uClear = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (h - 4.5f) / 3f);
            return 1f - uClear;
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
