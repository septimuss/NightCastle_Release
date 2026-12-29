Shader "NightCastle/URP2D/PixelRiverReflection"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _RenderTex ("Reflection RenderTexture", 2D) = "white" {}
        _WaterTex ("Water Mask Texture", 2D) = "white" {}
        _WaterTint ("Reflection Surface Tint", Color) = (0.52, 0.60, 0.62, 1)
        _DeepWaterColor ("Deep Water Color", Color) = (0.13, 0.19, 0.20, 1)
        _ShimmerColor ("Surface Shimmer Color", Color) = (0.73, 0.81, 0.83, 1)

        _PixelResolution ("Water Pixel Grid (W, H)", Vector) = (320, 56, 0, 0)
        _WaveSpeed ("Wave Speed", Float) = 2.4
        _WaveAmplitudePx ("Wave Amplitude (px)", Range(0, 6)) = 2.2
        _DepthDarken ("Bottom Depth Darken", Range(0, 1)) = 0.38
        _ShimmerIntensity ("Shimmer Intensity", Range(0, 1)) = 0.32
        _RainIntensity ("Rain Ripple Intensity", Range(0, 1)) = 0.0
        _CamOffsetPx ("Camera World X Offset (px)", Float) = 0.0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Tags { "LightMode"="Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            TEXTURE2D(_MainTex);   SAMPLER(sampler_MainTex);
            TEXTURE2D(_RenderTex); SAMPLER(sampler_RenderTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _WaterTint;
                float4 _DeepWaterColor;
                float4 _ShimmerColor;
                float4 _PixelResolution;
                float _WaveSpeed;
                float _WaveAmplitudePx;
                float _DepthDarken;
                float _ShimmerIntensity;
                float _RainIntensity;
                float _CamOffsetPx;
            CBUFFER_END

            float hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float wPx = max(1.0, _PixelResolution.x);
                float hPx = max(1.0, _PixelResolution.y);

                // 1. 1픽셀 행(스캔라인) 양자화 (top=0 -> bottom=1)
                float rowIdx = floor((1.0 - IN.uv.y) * hPx);
                float depth01 = saturate(rowIdx / hPx);
                float colIdx = floor(IN.uv.x * wPx);

                // 2. Kingdom / river.jpg 스타일 수평 스캔라인 파동 (1픽셀 단위 스냅)
                float t = _Time.y * _WaveSpeed;
                float amp = (0.8 + depth01 * _WaveAmplitudePx) * (1.0 + _RainIntensity * 0.55);
                float wavePx = round(
                    sin(rowIdx * 0.72 + t) * amp +
                    sin(rowIdx * 1.45 - t * 0.7) * (amp * 0.45)
                );

                // WaterReflection.cs가 캡처한 _RenderTex를 상하 반전(rowIdx=0 -> v=0) 샘플링
                float2 sampleUV = float2(
                    saturate((colIdx + wavePx + 0.5) / wPx),
                    saturate((rowIdx + 0.5) / hPx)
                );

                half4 refCol = SAMPLE_TEXTURE2D(_RenderTex, sampler_RenderTex, sampleUV);

                // 3. 3px 주기 미세 수면 명암 밴딩 + 수심 그라데이션
                float mod3 = fmod(rowIdx, 3.0);
                float band = (mod3 < 0.5) ? 0.92 : ((mod3 < 1.5) ? 1.04 : 0.98);
                half3 waterRGB = refCol.rgb * _WaterTint.rgb * band;
                waterRGB = lerp(waterRGB, _DeepWaterColor.rgb, depth01 * _DepthDarken);

                // 다리 바로 아래 1px 수면 경계선 강조
                if (rowIdx < 1.0)
                    waterRGB = lerp(waterRGB, _DeepWaterColor.rgb, 0.55);

                // 4. 가로 반짝임 스트릭 (river.jpg 시그니처)
                float streakX = floor((colIdx + _CamOffsetPx * 0.85 + _Time.y * (4.0 + depth01 * 8.0)) / 9.0);
                float hVal = hash12(float2(streakX, rowIdx));
                float shimmerMask = step(0.935, hVal) * (0.6 + 0.4 * sin(_Time.y * 2.5 + hVal * 20.0));
                float effShimmer = shimmerMask * _ShimmerIntensity * (1.0 - _RainIntensity * 0.35);
                waterRGB = lerp(waterRGB, _ShimmerColor.rgb, saturate(effShimmer));

                // 5. 우천 시 1픽셀 가로 빗방울 파문
                if (_RainIntensity > 0.12)
                {
                    float cellX = floor((colIdx + _CamOffsetPx * 0.95) / 18.0);
                    float cellY = floor(rowIdx / 4.0);
                    float seed = hash12(float2(cellX, cellY));
                    if (seed > 0.58 && fmod(rowIdx, 4.0) < 1.0)
                    {
                        float cycle = frac(_Time.y * 1.15 + seed * 7.0);
                        float rad = round(1.0 + cycle * 6.0);
                        float localX = fmod(abs(colIdx + _CamOffsetPx * 0.95), 18.0) - 9.0;
                        float onRing = step(abs(abs(localX) - rad), 0.6);
                        float ringA = onRing * (1.0 - cycle) * _RainIntensity * 0.55;
                        waterRGB = lerp(waterRGB, _ShimmerColor.rgb, saturate(ringA));
                    }
                }

                return half4(waterRGB, 1.0);
            }
            ENDHLSL
        }
    }
}
