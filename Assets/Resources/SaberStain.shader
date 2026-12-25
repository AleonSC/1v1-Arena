// Presses drops and pools of blood into the picture of the floor that SaberPool.shader shows. Whatever is deepest stays.
Shader "Arena/Saber Stain"
{
    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        BlendOp Max
        Blend One One
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "ArenaArt.cginc"
            #include "SaberLit.cginc"
            #include "SaberBlood.cginc"

            // vertex: xy in the picture, -1..1. uv: xy across the stain, -1..1, z: random, w: 1 for a pool, 0 for a splash
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = float4(v.vertex.xy, 0.5, 1.0);
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y; // or it would be read upside down
                #endif
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 u = i.uv.xy;
                float seed = i.uv.z, pool = i.uv.w, r = length(u), a = atan2(u.y, u.x + 0.00001);
                float edge = 0.62 + 0.2 * sin(a * 3.0 + seed * 40.0) * (1.0 - pool) + 0.32 * (BloodNoise(float3(cos(a) * 2.3, sin(a) * 2.3, seed * 60.0)) - 0.5) + 0.14 * (BloodNoise(float3(u * 9.0, seed * 30.0)) - 0.5);
                float deep = smoothstep(edge, edge - 0.42, r);
                if (pool < 0.5) // thrown off to the sides
                {
                    float2 g = u * 5.0, c = floor(g);
                    float q = BloodHash(float3(c, seed * 50.0));
                    deep = max(deep, step(0.8, q) * smoothstep(0.36 * q, 0.1, length(g - c - 0.5)) * 0.6 * step(r, 0.97));
                }
                deep *= lerp(0.72, 1.0, pool);
                return float4(deep, deep, deep, deep);
            }
            ENDCG
        }
    }
    Fallback Off
}
