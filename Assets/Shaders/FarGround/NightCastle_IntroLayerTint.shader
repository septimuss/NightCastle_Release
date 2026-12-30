Shader "NightCastle/URP2D/IntroLayerTint"
{
    Properties
    {
        _MainTex ("Layer Texture (Repeat)", 2D) = "white" {}
        _TintColor ("Time Of Day Tint", Color) = (1, 1, 1, 1)
        _OffsetU ("Horizontal UV Offset", Float) = 0
        _TexWidthPx ("Texture Width (px)", Float) = 320
        _SnapPixels ("Snap UV To Pixel Grid (0=Smooth, 1=Snap)", Float) = 0
        _GlobalAlpha ("Global Alpha", Range(0, 1)) = 1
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

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _TintColor;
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
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                if (col.a < 0.5) discard;
                col.rgb *= _TintColor.rgb;
                col.a *= _GlobalAlpha;
                return col;
            }
            ENDHLSL
        }
    }
}
