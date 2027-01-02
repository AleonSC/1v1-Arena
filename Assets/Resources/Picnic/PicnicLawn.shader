// The ground of No Picnic, painted by where it is: two lawns in squares with a hem in their owner's colour, the strip of earth between them, and the meadow.
Shader "Arena/Picnic Lawn"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Picnic.cginc"
            #include "AutoLight.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; SHADOW_COORDS(2) };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = float3(0.0, 1.0, 0.0);
                TRANSFER_SHADOW(o)
                return o;
            }

            static const float U = 8.0, R = 9.0;

            float3 Paint(float2 p)
            {
                float2 q = float2(abs(p.x) - 1.0, p.y + R * 0.5);
                float side = step(0.0, p.x);
                float3 c;
                if (q.x > 0.0 && q.y > 0.0 && q.x < U && q.y < R)
                {
                    float2 i = floor(q), f = frac(q);
                    float seam = min(min(f.x, 1.0 - f.x), min(f.y, 1.0 - f.y)), odd = fmod(i.x + i.y, 2.0);
                    c = lerp(float3(0.22, 0.42, 0.13), float3(0.36, 0.53, 0.17), odd) * (0.95 + 0.1 * Hash(i + side * 31.0));
                    c = lerp(c * 0.72, c, smoothstep(0.0, 0.07, seam + 0.03 * Noise(p * 9.0)));
                }
                else
                {
                    float off = max(max(-q.x, q.x - U), max(-q.y, q.y - R));
                    float earth = length(max(abs(p) - float2(0.5, R * 0.5 - 0.4), 0.0)) - 0.5 + (Noise(p * 1.3) - 0.5) * 0.12;
                    c = lerp(float3(0.36, 0.52, 0.17), float3(0.47, 0.61, 0.25), smoothstep(0.48, 0.52, Noise(p * 0.28 + 4.0) + Noise(p * 1.7) * 0.12));
                    if (earth < 0.0) c = earth > -0.12 ? float3(0.40, 0.22, 0.10) : float3(0.58, 0.36, 0.18);
                    else if (off < 0.16 && off > 0.0) c = lerp(float3(0.66, 0.07, 0.035), float3(0.05, 0.18, 0.58), side);
                }
                return lerp(c, float3(0.86, 0.84, 0.58), 0.55 * Noise(p * 1.3) * Noise(p * 3.7 + 5.0) + 0.1 * Noise(p * 14.0));
            }

            float4 frag(v2f i) : SV_Target
            {
                float lit = Lit(i.normal, i.world, SHADOW_ATTENUATION(i));
                return float4(Haze(WashGround(Paint(float2(i.world.x, -i.world.z)), lit), i.world), 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
