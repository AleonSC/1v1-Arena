// What cars leave behind in Short Circuit: tracks on the ground, and dust over it. The colour is as it is seen; it only gets darker in the shade.
//   uv: from 0 to 1 across and along, then what it is (0 a track, 1 a puff, 2 a ring), and a number of its own
Shader "Arena/Rc Mark"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "DisableBatching" = "True" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "Always" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "RcLight.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : TEXCOORD0; float4 uv : TEXCOORD1; float3 world : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.color = v.color; o.uv = v.uv;
                return o;
            }

            float Dots(float2 p) { return frac(sin(dot(floor(p), float2(12.9898, 78.233))) * 43758.5453); }
            float Soft(float2 p) { float2 f = frac(p); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(Dots(p), Dots(p + float2(1, 0)), f.x), lerp(Dots(p + float2(0, 1)), Dots(p + float2(1, 1)), f.x), f.y); }

            float4 frag(v2f i) : SV_Target
            {
                float2 q = i.uv.xy * 2.0 - 1.0;
                float a = i.color.a, d = length(q);
                if (i.uv.z < 0.5) a *= smoothstep(1.0, 0.45, abs(q.x)) * (0.55 + 0.45 * Soft(i.world.xz * 26.0));
                else if (i.uv.z < 1.5) a *= smoothstep(0.0, 0.75, 1.0 - d - 0.55 * (0.65 * Soft(q * 2.1 + i.uv.w * 37.0) + 0.35 * Soft(q * 4.7 + i.uv.w * 91.0) - 0.15));
                else a *= smoothstep(0.10, 0.03, abs(d - 0.86));
                float3 c = i.color.rgb * lerp(lerp(_RcShade.rgb, float3(1, 1, 1), 0.25), float3(1, 1, 1), Sunny(i.world));
                return float4(Shown(c), saturate(a));
            }
            ENDCG
        }
    }
}
