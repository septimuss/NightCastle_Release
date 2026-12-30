Shader "NightCastle/URP2D/FarGroundSkyCrossfade"
{
    Properties
    {
        _DayTex ("Day Texture", 2D) = "white" {}
        _EveTex ("Evening Texture", 2D) = "white" {}
        _NightTex ("Night Texture", 2D) = "white" {}

        _DayWeight ("Day Weight", Range(0, 1)) = 1
        _EveWeight ("Evening Weight", Range(0, 1)) = 0
        _NightWeight ("Night Weight", Range(0, 1)) = 0

        _DawnTint ("Dawn Tint Color", Color) = (0.86, 0.61, 0.72, 1)
        _DawnTintStrength ("Dawn Tint Strength", Range(0, 1)) = 0
        _GlobalAlpha ("Global Alpha", Range(0, 1)) = 1
        _FlashColor ("Lightning Flash Color", Color) = (0.55, 0.70, 0.88, 1)
        _FlashStrength ("Lightning Flash Strength", Range(0, 1)) = 0
        _OffsetU ("Horizontal UV Offset", Float) = 0
        _TexWidthPx ("Texture Width (px)", Float) = 320
        _SnapPixels ("Snap UV To Pixel Grid (0=Smooth, 1=Snap)", Float) = 0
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

            TEXTURE2D(_DayTex);   SAMPLER(sampler_DayTex);
            TEXTURE2D(_EveTex);   SAMPLER(sampler_EveTex);
            TEXTURE2D(_NightTex); SAMPLER(sampler_NightTex);

            CBUFFER_START(UnityPerMaterial)
                float _DayWeight;
                float _EveWeight;
                float _NightWeight;
                float4 _DawnTint;
                float _DawnTintStrength;
                float _GlobalAlpha;
                float4 _FlashColor;
                float _FlashStrength;
                float _OffsetU;
                float _TexWidthPx;
                float _SnapPixels;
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
                float2 uv = IN.uv;
                if (abs(_OffsetU) > 0.00001)
                {
                    float uOffset = (_SnapPixels > 0.5)
                        ? (round(_OffsetU * _TexWidthPx) / _TexWidthPx)
                        : _OffsetU;
                    uv.x = frac(IN.uv.x + uOffset);
                }

                half4 cDay = SAMPLE_TEXTURE2D(_DayTex, sampler_DayTex, uv);
                half4 cEve = SAMPLE_TEXTURE2D(_EveTex, sampler_EveTex, uv);
                half4 cNgt = SAMPLE_TEXTURE2D(_NightTex, sampler_NightTex, uv);

                float wSum = max(0.0001, _DayWeight + _EveWeight + _NightWeight);
                half4 col = (cDay * _DayWeight + cEve * _EveWeight + cNgt * _NightWeight) / wSum;

                col.rgb = lerp(col.rgb, _DawnTint.rgb, _DawnTintStrength);
                col.rgb = lerp(col.rgb, _FlashColor.rgb, _FlashStrength);
                col.a *= _GlobalAlpha;
                return col;
            }
            ENDHLSL
        }
    }
}
