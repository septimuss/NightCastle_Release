Shader "NightCastle/Afterimage"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _NCGhostSource, _NCGhostInk, _NCGhostEdgeColor, _NCGhostRegion, _NCGhostStepUV;
            float4 _NCGhostStyle; // silhouette, HDR gain, inner outline, fill
            float4 _NCGhostFade;  // dissolve, block size, directional bias, reserved
            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 local : TEXCOORD1;
            };
            Varyings vert(float3 pos : POSITION, float2 uv : TEXCOORD0, float3 local : TEXCOORD1)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(pos);
                o.uv = uv;
                o.local = local;
                return o;
            }
            float maskAt(float2 uv)
            {
                float a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
                return any(uv < _NCGhostRegion.xy) || any(uv > _NCGhostRegion.zw) ? 0.0 : a;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(tex.a - 0.001);
                if (_NCGhostFade.x > 0.0)
                {
                    float2 cell = floor(floor(i.local.xy) / max(1.0, _NCGhostFade.y));
                    float rnd = frac(52.982 * frac(dot(cell, float2(.06711,.00584)) + .123));
                    float threshold = lerp(rnd, saturate(i.local.z), _NCGhostFade.z);
                    clip(threshold - _NCGhostFade.x);
                }
                float3 rgb = lerp(tex.rgb * _NCGhostSource.rgb, _NCGhostInk.rgb, _NCGhostStyle.x);
                float alpha = _NCGhostStyle.w;
                if (_NCGhostStyle.z > .5)
                {
                    float2 dx = _NCGhostStepUV.xy;
                    float2 dy = _NCGhostStepUV.zw;
                    float edge = min(min(maskAt(i.uv-dx), maskAt(i.uv+dx)),
                                     min(maskAt(i.uv-dy), maskAt(i.uv+dy)));
                    if (edge < .5) { rgb = _NCGhostEdgeColor.rgb; alpha = _NCGhostEdgeColor.a; }
                }
                return half4(rgb * (1 + _NCGhostStyle.y), saturate(tex.a * _NCGhostSource.a * _NCGhostInk.a * alpha));
            }
            ENDHLSL
        }
    }
}
