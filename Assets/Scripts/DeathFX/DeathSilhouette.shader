Shader "NightCastle/DeathSilhouette"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _Noise ("Thresholds", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            float4 _Height, _Tint, _White;
            float _Flash, _Progress;
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 pixel:TEXCOORD1; };
            Varyings Vert(float3 pos:POSITION, float2 uv:TEXCOORD0, float2 pixel:TEXCOORD1)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(pos);
                o.uv = uv;
                o.pixel = pixel;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float2 xy = floor(i.pixel);
                float h = dot(_Height.xy, xy + 0.5) + _Height.z;
                float n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, (floor(xy * 0.5) + 0.5) / 64.0).r;
                if (_Progress >= saturate(0.72*h + 0.28*n)) discard;
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Tint;
                c.rgb = lerp(c.rgb, _White.rgb, _Flash);
                return c;
            }
            ENDHLSL
        }
    }
}
