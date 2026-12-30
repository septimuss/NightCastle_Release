using System;
using UnityEngine;

namespace WorldTime
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class IntroBridgeFarGroundController : MonoBehaviour
    {
        [Header("Scene Mode")]
        [Tooltip("Start 씬: false (맑은 낮 고정) / Intro 씬: true (시간 경과에 따라 밤·비 전환)")]
        [SerializeField] private bool playIntroSequence = false;
        [SerializeField] private float introDurationSec = 32f;
        [SerializeField, Range(0f, 1f)] private float previewProgress = 0f;

        [Header("Camera & Alignment")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float pixelsPerUnit = 16f;
        [SerializeField] private float viewWidthPx = 320f;
        [SerializeField] private float viewHeightPx = 180f;
        [Tooltip("다리 타일맵 높이에 맞춰 원경 Y 기준점을 미세 조정 (월드 유닛)")]
        [SerializeField] private float farGroundYOffset = 0f;
        [SerializeField] private bool snapRootToPixelGrid = false;

        [Header("6-Layer FarGround Renderers")]
        [SerializeField] private Renderer skyRenderer;
        [SerializeField] private Renderer horizonCloudsRenderer;
        [SerializeField] private Renderer upperCloudsRenderer;
        [SerializeField] private Renderer mountainsRenderer;
        [SerializeField] private Renderer treesRenderer;
        [SerializeField] private Renderer ruinedWallsRenderer;

        [Header("2-Tier Sprite Rain Renderers")]
        [SerializeField] private Renderer rainFarRenderer;
        [SerializeField] private Renderer rainNearRenderer;

        [Header("Water Reflection Sync")]
        [SerializeField] private Renderer[] waterReflectionRenderers = Array.Empty<Renderer>();
        [Tooltip("선택 사항: 연결 시 다리·캐릭터용 Global Light 2D 색감을 fgTint와 동기화")]
        [SerializeField] private UnityEngine.Rendering.Universal.Light2D globalLight2D;

        private float elapsedSec;
        private float driftHorizonPx;
        private float driftUpperPx;
        private Vector2 rainFarUvPx;
        private Vector2 rainNearUvPx;

        private MaterialPropertyBlock skyBlock, horCldBlock, upCldBlock, mtnBlock, treeBlock, wallBlock;
        private MaterialPropertyBlock rainFarBlock, rainNearBlock;
        private MaterialPropertyBlock[] waterBlocks;

        // Shader Property IDs
        private static readonly int DayWeightId = Shader.PropertyToID("_DayWeight");
        private static readonly int EveWeightId = Shader.PropertyToID("_EveWeight");
        private static readonly int NightWeightId = Shader.PropertyToID("_NightWeight");
        private static readonly int DawnTintStrengthId = Shader.PropertyToID("_DawnTintStrength");
        private static readonly int FlashStrengthId = Shader.PropertyToID("_FlashStrength");
        private static readonly int GlobalAlphaId = Shader.PropertyToID("_GlobalAlpha");
        private static readonly int TintColorId = Shader.PropertyToID("_TintColor");
        private static readonly int Ramp0Id = Shader.PropertyToID("_Ramp0");
        private static readonly int Ramp1Id = Shader.PropertyToID("_Ramp1");
        private static readonly int Ramp2Id = Shader.PropertyToID("_Ramp2");
        private static readonly int Ramp3Id = Shader.PropertyToID("_Ramp3");
        private static readonly int HazeColorId = Shader.PropertyToID("_HazeColor");
        private static readonly int HazeAmountId = Shader.PropertyToID("_HazeAmount");
        private static readonly int OffsetUId = Shader.PropertyToID("_OffsetU");
        private static readonly int OffsetVId = Shader.PropertyToID("_OffsetV");
        private static readonly int RainAlphaId = Shader.PropertyToID("_RainAlpha");
        private static readonly int WaterTintId = Shader.PropertyToID("_WaterTint");
        private static readonly int DeepWaterColorId = Shader.PropertyToID("_DeepWaterColor");
        private static readonly int ShimmerColorId = Shader.PropertyToID("_ShimmerColor");
        private static readonly int RainIntensityId = Shader.PropertyToID("_RainIntensity");
        private static readonly int CamOffsetPxId = Shader.PropertyToID("_CamOffsetPx");

        // Palettes
        private static readonly Color[] DayCloud = { Hex("#687688"), Hex("#94A2B2"), Hex("#C6CED6"), Hex("#EAECE8") };
        private static readonly Color[] DuskCloud = { Hex("#383048"), Hex("#5E4E62"), Hex("#98767C"), Hex("#D0A898") };
        private static readonly Color[] NightCloud = { Hex("#10182A"), Hex("#1A263E"), Hex("#2A3A58"), Hex("#405476") };

        private static readonly Color DayFgTint = new Color(1.00f, 1.00f, 0.98f, 1f);
        private static readonly Color DuskFgTint = new Color(0.74f, 0.62f, 0.72f, 1f);
        private static readonly Color NightFgTint = new Color(0.30f, 0.38f, 0.58f, 1f);

        private static readonly Color DayWaterTint = new Color(0.52f, 0.60f, 0.62f, 1f);
        private static readonly Color DuskWaterTint = new Color(0.44f, 0.40f, 0.52f, 1f);
        private static readonly Color NightWaterTint = new Color(0.24f, 0.32f, 0.48f, 1f);

        private static readonly Color DayDeepWater = Hex("#223034");
        private static readonly Color DuskDeepWater = Hex("#1C1A2C");
        private static readonly Color NightDeepWater = Hex("#0A101E");

        private static readonly Color DayShimmer = Hex("#BACECE");
        private static readonly Color DuskShimmer = Hex("#A28694");
        private static readonly Color NightShimmer = Hex("#4E668E");

        private void Awake()
        {
            EnsurePropertyBlocks();
        }

        private void LateUpdate()
        {
            EnsurePropertyBlocks();
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            float dt = Time.deltaTime;
            Vector3 camPos = targetCamera.transform.position;
            float rootX = snapRootToPixelGrid
                ? Mathf.Round(camPos.x * pixelsPerUnit) / pixelsPerUnit
                : camPos.x;
            float rootY = snapRootToPixelGrid
                ? Mathf.Round((camPos.y + farGroundYOffset) * pixelsPerUnit) / pixelsPerUnit
                : (camPos.y + farGroundYOffset);
            transform.position = new Vector3(rootX, rootY, 0f);

            // 1. 진행도 평가 (Start=0 고정 / Intro=시간 경과 0->1)
            float u = previewProgress;
            if (playIntroSequence)
            {
                elapsedSec += dt;
                u = Mathf.Clamp01(elapsedSec / Mathf.Max(1f, introDurationSec));
            }

            EvaluateIntroWeights(u, out float wd, out float we, out float wn, out float rain);
            float camPx = camPos.x * pixelsPerUnit;

            // 2. 하늘 & 산맥 크로스페이드 + 산맥 패럴랙스
            SetCrossfade(skyRenderer, skyBlock, wd, we, wn, 0f);
            SetCrossfade(mountainsRenderer, mtnBlock, wd, we, wn, (camPx * 0.15f) / viewWidthPx);

            // 3. 구름 2계층 (4-Tone 리매핑 + 가속 드리프트)
            driftHorizonPx += dt * 3.5f;
            driftUpperPx += dt * (7.0f + 8.0f * rain);
            Color haze = DayCloud[2] * wd + DuskCloud[2] * we + NightCloud[1] * wn;
            Color r0 = DayCloud[0] * wd + DuskCloud[0] * we + NightCloud[0] * wn;
            Color r1 = DayCloud[1] * wd + DuskCloud[1] * we + NightCloud[1] * wn;
            Color r2 = DayCloud[2] * wd + DuskCloud[2] * we + NightCloud[2] * wn;
            Color r3 = DayCloud[3] * wd + DuskCloud[3] * we + NightCloud[3] * wn;

            SetCloud(horizonCloudsRenderer, horCldBlock, r0, r1, r2, r3, haze, 0.30f, (camPx * 0.05f + driftHorizonPx) / viewWidthPx);
            SetCloud(upperCloudsRenderer, upCldBlock, r0, r1, r2, r3, haze, 0.14f, (camPx * 0.08f + driftUpperPx) / viewWidthPx);

            // 4. 숲(L4) & 폐허 성벽(L5) 심리스 패럴랙스 + 시간대 고딕 틴트
            Color fgTint = DayFgTint * wd + DuskFgTint * we + NightFgTint * wn;
            SetTintLayer(treesRenderer, treeBlock, fgTint, (camPx * 0.32f) / viewWidthPx);
            SetTintLayer(ruinedWallsRenderer, wallBlock, fgTint, (camPx * 0.52f) / viewWidthPx);
            if (globalLight2D != null)
                globalLight2D.color = fgTint;

            // 5. 2단 스프라이트 비 (Intro에서만 rain > 0)
            UpdateRain(rainFarRenderer, rainFarBlock, ref rainFarUvPx, new Vector2(-30f, 70f), camPx, 0.22f,
                rain > 0.08f ? Mathf.Clamp01((rain - 0.08f) / 0.92f) * 0.42f : 0f, dt);
            UpdateRain(rainNearRenderer, rainNearBlock, ref rainNearUvPx, new Vector2(-55f, 130f), camPx, 0.30f,
                rain > 0.35f ? Mathf.Clamp01((rain - 0.35f) / 0.65f) * 0.68f : 0f, dt);

            // 6. Water Reflection 셰이더 동기화 (수면 색감 + 빗방울 파문)
            Color wTint = DayWaterTint * wd + DuskWaterTint * we + NightWaterTint * wn;
            Color wDeep = DayDeepWater * wd + DuskDeepWater * we + NightDeepWater * wn;
            Color wShim = DayShimmer * wd + DuskShimmer * we + NightShimmer * wn;
            for (int i = 0; i < waterReflectionRenderers.Length; i++)
            {
                var wr = waterReflectionRenderers[i];
                if (wr == null) continue;
                var wb = waterBlocks[i];
                wr.GetPropertyBlock(wb);
                wb.SetColor(WaterTintId, wTint);
                wb.SetColor(DeepWaterColorId, wDeep);
                wb.SetColor(ShimmerColorId, wShim);
                wb.SetFloat(RainIntensityId, rain);
                wb.SetFloat(CamOffsetPxId, camPx);
                wr.SetPropertyBlock(wb);
            }
        }

        private void EnsurePropertyBlocks()
        {
            if (skyBlock == null) skyBlock = new MaterialPropertyBlock();
            if (horCldBlock == null) horCldBlock = new MaterialPropertyBlock();
            if (upCldBlock == null) upCldBlock = new MaterialPropertyBlock();
            if (mtnBlock == null) mtnBlock = new MaterialPropertyBlock();
            if (treeBlock == null) treeBlock = new MaterialPropertyBlock();
            if (wallBlock == null) wallBlock = new MaterialPropertyBlock();
            if (rainFarBlock == null) rainFarBlock = new MaterialPropertyBlock();
            if (rainNearBlock == null) rainNearBlock = new MaterialPropertyBlock();

            if (waterBlocks == null || waterBlocks.Length != waterReflectionRenderers.Length)
            {
                waterBlocks = new MaterialPropertyBlock[waterReflectionRenderers.Length];
                for (int i = 0; i < waterBlocks.Length; i++)
                    waterBlocks[i] = new MaterialPropertyBlock();
            }
        }

        private static void EvaluateIntroWeights(float u, out float wd, out float we, out float wn, out float rain)
        {
            if (u < 0.34f)
            {
                wd = 1f; we = 0f; wn = 0f; rain = 0f;
            }
            else if (u < 0.62f)
            {
                float t = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (u - 0.34f) / 0.28f);
                wd = 1f - t; we = t; wn = 0f;
                rain = Mathf.Max(0f, (t - 0.30f) / 0.70f) * 0.48f;
            }
            else if (u < 0.80f)
            {
                float t = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (u - 0.62f) / 0.18f);
                wd = 0f; we = 1f - t; wn = t;
                rain = 0.48f + 0.52f * t;
            }
            else
            {
                wd = 0f; we = 0f; wn = 1f; rain = 1f;
            }
        }

        private void SetCrossfade(Renderer r, MaterialPropertyBlock b, float wd, float we, float wn, float offsetU)
        {
            if (r == null) return;
            r.GetPropertyBlock(b);
            b.SetFloat(DayWeightId, wd);
            b.SetFloat(EveWeightId, we);
            b.SetFloat(NightWeightId, wn);
            b.SetFloat(DawnTintStrengthId, 0f);
            b.SetFloat(FlashStrengthId, 0f);
            b.SetFloat(OffsetUId, offsetU);
            b.SetFloat(GlobalAlphaId, 1f);
            r.SetPropertyBlock(b);
        }

        private void SetCloud(Renderer r, MaterialPropertyBlock b, Color r0, Color r1, Color r2, Color r3, Color haze, float hazeAmt, float offsetU)
        {
            if (r == null) return;
            r.GetPropertyBlock(b);
            b.SetColor(Ramp0Id, r0);
            b.SetColor(Ramp1Id, r1);
            b.SetColor(Ramp2Id, r2);
            b.SetColor(Ramp3Id, r3);
            b.SetColor(HazeColorId, haze);
            b.SetFloat(HazeAmountId, hazeAmt);
            b.SetFloat(OffsetUId, offsetU);
            b.SetFloat(GlobalAlphaId, 1f);
            r.SetPropertyBlock(b);
        }

        private void SetTintLayer(Renderer r, MaterialPropertyBlock b, Color tint, float offsetU)
        {
            if (r == null) return;
            r.GetPropertyBlock(b);
            b.SetColor(TintColorId, tint);
            b.SetFloat(OffsetUId, offsetU);
            b.SetFloat(GlobalAlphaId, 1f);
            r.SetPropertyBlock(b);
        }

        private void UpdateRain(Renderer r, MaterialPropertyBlock b, ref Vector2 uvPx, Vector2 vel, float camPx, float par, float alpha, float dt)
        {
            if (r == null) return;
            if (alpha > 0.005f)
            {
                uvPx += vel * dt;
                uvPx.x %= viewWidthPx;
                uvPx.y %= viewHeightPx;
            }
            r.GetPropertyBlock(b);
            b.SetFloat(OffsetUId, (camPx * par - uvPx.x) / viewWidthPx);
            b.SetFloat(OffsetVId, uvPx.y / viewHeightPx);
            b.SetFloat(RainAlphaId, alpha);
            b.SetFloat(GlobalAlphaId, 1f);
            r.SetPropertyBlock(b);
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
