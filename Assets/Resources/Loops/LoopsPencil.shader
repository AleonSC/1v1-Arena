// The loose lines somebody would begin a drawing with. All that is left of whoever is from long ago, and what flies about when
// somebody is rubbed out.
Shader "Arena/LoopsPencil"
{
    Properties
    {
        _Tint ("Whose", Color) = (1, 0, 0, 1)
        _Age ("Age", Float) = 0
        _Gone ("Rubbed out", Float) = 0
        _Glow ("Lights up", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _Over ("Which spots it may cover", Float) = 8
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-300" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Stencil { Ref 32 ReadMask 32 Comp [_Over] } // see LoopsSuit.shader
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Loops.cginc"

            float4 _Tint;
            float _Age, _Gone, _Glow;
            // normal: which way it runs; color: how thick, how far along, -, how much of the second bone; uv: which side, a number of its own; uv1: which bones
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 on : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 at = v.vertex.xyz, way = v.normal;
                Bend(at, way, v.uv1, v.color.a);
                float seed = v.uv.y * 977.0, along = v.color.g, loose = saturate(_Age - 2.5) + _Gone;
                // Drawn anew eight times a second, and never quite the same
                at += (Hash3(seed + _LoopsClock.y) - 0.5) * (0.010 + 0.006 * loose) + (Hash3(seed * 1.7 + _LoopsClock.y) - 0.5) * (along - 0.5) * 0.030 * loose;
                float g = _Gone, h = Hash(seed);
                at += ((Hash3(seed * 3.1) - 0.5) * float3(2.6, 1.2, 2.6) + float3(0, 1.1, 0)) * g * (0.35 + h) - float3(0, 1.7, 0) * g * g;
                float3 to = _WorldSpaceCameraPos - at;
                float far = length(to);
                at += to / far * 0.05;
                float4 clip = mul(UNITY_MATRIX_VP, float4(at, 1)), ahead = mul(UNITY_MATRIX_VP, float4(at + way * 0.01 * (1.0 + far), 1));
                float unit = _ScreenParams.y / 900.0, full = Wide(0.0080 * v.color.r * 1.3, clip.w), pixels = clamp(full, 0.9 * unit, 1.9 * unit) * (0.55 + 0.75 * sin(along * 3.1416));
                float side = v.uv.x * 2.0 - 1.0;
                // The older, the fewer
                float there = saturate((_Age - 2.7) * 1.4), keep = step(Hash(seed * 0.37 + 5.0), 1.04 - saturate(_Age - 4.0) * 0.11 * (_Age - 4.0));
                float seen = max(there * keep * 0.86, saturate(g * 6.0) * step(h, 0.75)) * saturate(2.2 - 2.2 * g) * (1.0 - InTheWay(_Age));
                o.pos = seen > 0.004 ? Beside(clip, ahead, side, pixels * 0.5 + 0.8) : float4(0, 0, -9, 1);
                o.on = float4(side * (pixels * 0.5 + 0.8), pixels * 0.5, along * 0.7 + v.uv.y * 9.0, 0);
                o.color = float4(saturate(lerp(_Tint.rgb, 1.0, 0.34 + 0.30 * _Glow) * 1.12), seen * saturate(full / unit * 0.7 + 0.35));
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float grain = tex2D(_LoopsBrush, float2(i.on.z, i.on.x * 0.03)).r;
                return float4(i.color.rgb, i.color.a * saturate(i.on.y + 0.5 - abs(i.on.x)) * (0.55 + 0.55 * grain));
            }
            ENDCG
        }
    }
}
