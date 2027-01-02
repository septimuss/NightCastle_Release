Shader "NightCastle/UI/FieldWipe"
{
    Properties
    {
        [PerRendererData] _MainTex ("RawImage (unused)", 2D) = "white" {}
        [NoScaleOffset] _EdgeData ("Edge data (320 x 1, linear)", 2D) = "black" {}
        _Ink ("Ink", Color) = (0.01960784,0.01960784,0.0627451,1)
        _Travel ("Travel", Range(0,1)) = 0
        [ToggleUI] _Opening ("Opening", Float) = 0
        [Enum(Right,1,Left,2,Up,3,Down,4)] _Direction ("Direction", Float) = 1
        _StepPixels ("Band height", Range(2,12)) = 4
        _Variation ("Jitter in pixels", Range(0,6)) = 2
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask RGB
        Pass
        {
            Name "FIELD_WIPE"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _EdgeData;
            float4 _Ink;
            float _Travel, _Opening, _Direction, _StepPixels, _Variation;
            struct Vertex { float4 pos : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varying { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float alpha : TEXCOORD1; };
            Varying vert(Vertex v)
            {
                Varying o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.uv = v.uv;
                o.alpha = v.color.a;
                return o;
            }

            // Top-left integer coordinates. A dedicated full-rect RawImage supplies UV 0..1.
            float coverage(float2 uv)
            {
                bool opening = _Opening > 0.5;
                if (_Travel <= 0.0) return opening ? 1.0 : 0.0;
                if (_Travel >= 1.0) return opening ? 0.0 : 1.0;
                float2 px = min(floor(saturate(float2(uv.x, 1.0-uv.y)) * float2(320,180)), float2(319,179));
                bool vertical = _Direction > 2.5;
                float span = vertical ? 180.0 : 320.0;
                float along = vertical ? px.y : px.x;
                if (_Direction > 1.5 && _Direction < 3.5) along = span-1.0-along;
                float across = vertical ? px.x : px.y;
                float unit = clamp(floor(_StepPixels+0.5), 2.0, 12.0);
                float band = floor(across/unit)*unit;
                float2 code = tex2Dlod(_EdgeData,float4((band+0.5)/320.0,0,0,0)).rg;
                float jitter = (floor(code.r*2.0+0.5)-1.0)*clamp(floor(_Variation+0.5),0.0,6.0);
                float slope = floor(((vertical ? band*(180.0/320.0) : band)-84.0)/12.0)*3.0;
                float edge = floor((span+68.0)*_Travel+0.5)-34.0+slope+jitter;
                float outside = opening ? edge-1.0-along : along-edge;
                if (outside < 0.0) return 1.0;
                if (outside >= 6.0) return 0.0;
                float slot = floor(outside*0.5);
                float row = floor((across-band)*2.0/unit);
                float bits = floor(code.g*255.0+0.5);
                float bit = fmod(floor(bits/exp2(slot)),2.0);
                return (row == fmod(slot,2.0)) ? bit : 0.0;
            }
            float4 frag(Varying i) : SV_Target
            {
                return float4(_Ink.rgb, coverage(i.uv)*i.alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
