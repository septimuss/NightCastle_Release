Shader "NightCastle/CommonVFX/Pixel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [NoScaleOffset] _Cut ("12 cell mask", 2D) = "white" {}
        _Window ("Origin, inverse size", Vector) = (0,0,0,0)
        _TintNC ("Tint", Color) = (1,1,1,1)
        _StepNC ("Visibility", Float) = 12
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_Cut); SAMPLER(sampler_Cut);
        CBUFFER_START(UnityPerMaterial)
            float4 _Window;
            float4 _TintNC;
            float _StepNC;
        CBUFFER_END
        struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 relative : TEXCOORD1; };
        Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0)
        {
            Varyings o;
            float3 ws = TransformObjectToWorld(p);
            o.pos = TransformWorldToHClip(ws);
            o.relative = (ws.xy - _Window.xy) * _Window.zw + 0.5;
            o.uv = uv;
            return o;
        }
        half SampleGateMask(float2 cell, float index)
        {
            float row = floor(index / 6);
            float2 tile = float2(index - row * 6, 1 - row);
            return SAMPLE_TEXTURE2D_LOD(_Cut, sampler_Cut, (tile * 31 + cell + 0.5) / float2(186,62), 0).a;
        }
        half4 Frag(Varyings i) : SV_Target
        {
            half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _TintNC;
            if (_StepNC < 12.0)
            {
                float2 pixel = clamp(floor(i.relative * 31), 0, 30);
                half shown = SampleGateMask(pixel, _StepNC);
                half one = _StepNC < 0.5 ? 0 : SampleGateMask(pixel, max(0, _StepNC - 1));
                half three = _StepNC < 2.5 ? 0 : SampleGateMask(pixel, max(0, _StepNC - 3));
                half four = _StepNC < 3.5 ? 0 : SampleGateMask(pixel, max(0, _StepNC - 4));
                c.a *= shown;
                // A pale moving edge followed by two purple bands, on the original pixel grid.
                half3 edge = one < 0.5 ? half3(.992,.878,1.0) :
                            (three < 0.5 ? half3(.678,.424,.969) : half3(.255,.137,.435));
                #ifndef UNITY_COLORSPACE_GAMMA
                edge = pow((edge + 0.055) / 1.055, 2.4);
                #endif
                c.rgb = lerp(edge, c.rgb, four);
            }
            return c;
        }
        ENDHLSL
        Pass {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
        Pass {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}
