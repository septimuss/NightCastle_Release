Shader "NightCastle/URP2D/FarGroundCloudPaletteParallax"
{
    Properties
    {
        _MainTex ("Cloud Index Texture (Linear, Repeat)", 2D) = "black" {}
        _Ramp0 ("Tone 0 - Shadow (64)", Color) = (0.424, 0.494, 0.596, 1)
        _Ramp1 ("Tone 1 - Mid Shadow (128)", Color) = (0.612, 0.682, 0.769, 1)
        _Ramp2 ("Tone 2 - Mid Lit (192)", Color) = (0.816, 0.855, 0.894, 1)
        _Ramp3 ("Tone 3 - Highlight (255)", Color) = (0.957, 0.957, 0.933, 1)

        _HazeColor ("Horizon Haze Color", Color) = (0.7, 0.78, 0.85, 1)
        _HazeAmount ("Haze Blend", Range(0, 1)) = 0.15
        _OffsetU ("Horizontal UV Offset", Float) = 0
        _TexWidthPx ("Texture Width (px)", Float) = 320
        _SnapPixels ("Snap UV To Pixel Grid (0=Smooth, 1=Snap)", Float) = 0
        _GlobalAlpha ("Global Alpha", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "Queue"="Transparent"
            "RenderPipeline"="UniversalPipeline"
        }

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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Ramp0;
                float4 _Ramp1;
                float4 _Ramp2;
                float4 _Ramp3;
                float4 _HazeColor;
                float _HazeAmount;
                float _OffsetU;
                float _TexWidthPx;
                float _SnapPixels;
                float _GlobalAlpha;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float uOffset = (_SnapPixels > 0.5)
                    ? (round(_OffsetU * _TexWidthPx) / _TexWidthPx)
                    : _OffsetU;
                float2 uv = float2(frac(IN.uv.x + uOffset), IN.uv.y);

                half4 idxSample = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                if (idxSample.a < 0.5) discard;

                float lum = idxSample.r;
                half3 mapped;
                if (lum < 0.375)      mapped = _Ramp0.rgb;
                else if (lum < 0.625) mapped = _Ramp1.rgb;
                else if (lum < 0.875) mapped = _Ramp2.rgb;
                else                  mapped = _Ramp3.rgb;

                mapped = lerp(mapped, _HazeColor.rgb, _HazeAmount);
                return half4(mapped, idxSample.a * _GlobalAlpha);
            }
            ENDHLSL
        }
    }
}
