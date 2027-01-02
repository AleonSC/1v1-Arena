// Lines, along the edges of what was modelled: flat strips that turn to the eye, about as wide as a pen's whatever is behind them.
Shader "Arena/LoopsInk"
{
    Properties { _Thick ("Thick", Float) = 1 }
    SubShader
    {
        Tags { "Queue" = "Transparent-400" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Loops.cginc"

            float _Thick;
            // normal: which way it runs; uv.x: which side; uv1: how thick, how far along
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 on : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 at = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz, way = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));
                float3 to = _WorldSpaceCameraPos - at;
                float far = length(to);
                at += to / far * min(0.025, far * 0.10); // in front of the edge it belongs to
                float4 clip = mul(UNITY_MATRIX_VP, float4(at, 1)), ahead = mul(UNITY_MATRIX_VP, float4(at + way * 0.01 * (1.0 + far), 1));
                float unit = _ScreenParams.y / 900.0, full = Wide(0.013 * v.uv1.x * _Thick, clip.w), pixels = clamp(full, 1.0 * unit, 2.7 * unit);
                float wave = sin(v.uv1.y * 5.3) * 0.5 + sin(v.uv1.y * 12.1 + 1.3) * 0.3;
                pixels *= 0.86 + 0.30 * wave;
                float side = v.uv.x * 2.0 - 1.0;
                o.pos = Beside(clip, ahead, side, pixels * 0.5 + 0.8);
                o.pos.xy += float2(sin(v.uv1.y * 3.1 + 0.7), cos(v.uv1.y * 2.3)) * 0.55 * unit / _ScreenParams.xy * 2.0 * o.pos.w;
                o.on = float4(side * (pixels * 0.5 + 0.8), pixels * 0.5, v.uv1.y, 1);
                o.color = v.color;
                o.color.a = saturate(full / unit * 0.62 + 0.10) * saturate(far * 3.0 - 0.6) * saturate(1.35 - far * 0.022);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float a = saturate(i.on.y + 0.5 - abs(i.on.x)), dry = tex2D(_LoopsBrush, float2(i.on.z * 0.9, i.on.x * 0.02 + 0.3)).r;
                return float4(lerp(INK, i.color.rgb, 0.6), i.color.a * a * (0.72 + 0.28 * smoothstep(0.08, 0.35, dry)));
            }
            ENDCG
        }
    }
}
