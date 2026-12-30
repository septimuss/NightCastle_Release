Shader "NightCastle/URP2D/FarGroundRainParallax"
{
    Properties
    {
        _MainTex ("Rain Tile Texture (Repeat)", 2D) = "black" {}
        _TintColor ("Rain Tint", Color) = (0.85, 0.92, 1, 1)
        _OffsetU ("Horizontal UV Offset", Float) = 0
        _OffsetV ("Vertical UV Offset", Float) = 0
        _TexSizePx ("Texture Size (px)", Vector) = (320, 180, 0, 0)
        _SnapPixels ("Snap UV To Pixel Grid (0=Smooth, 1=Snap)", Float) = 0
        _RainAlpha ("Rain Alpha", Range(0, 1)) = 0
        _FlashBoost ("Lightning Brightness Boost", Range(0, 1)) = 0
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
                float4 _TintColor;
                float _OffsetU;
                float _OffsetV;
                float4 _TexSizePx;
                float _SnapPixels;
                float _RainAlpha;
                float _FlashBoost;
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
                float alphaOut = _RainAlpha * _GlobalAlpha;
                if (alphaOut <= 0.005) discard;

                float uOffset = (_SnapPixels > 0.5)
                    ? (round(_OffsetU * _TexSizePx.x) / _TexSizePx.x)
                    : _OffsetU;
                float vOffset = (_SnapPixels > 0.5)
                    ? (round(_OffsetV * _TexSizePx.y) / _TexSizePx.y)
                    : _OffsetV;
                float2 uv = float2(frac(IN.uv.x + uOffset), frac(IN.uv.y + vOffset));

                half4 sampleCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                if (sampleCol.a < 0.05) discard;

                half3 rgb = sampleCol.rgb * _TintColor.rgb * (1.0 + _FlashBoost * 0.35);
                return half4(saturate(rgb), sampleCol.a * alphaOut);
            }
            ENDHLSL
        }
    }
}
