// The ground of Loose Ball: wet grass in stripes, mud, puddles with rain in them, white lines, and the orange ones that show where a kick is going.
Shader "Arena/Giants Turf"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "DisableBatching" = "True" }

        CGINCLUDE
        #pragma target 3.5
        #include "UnityCG.cginc"
        struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
        ENDCG

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "AutoLight.cginc"
            #include "GiantsAir.cginc"
            #include "GiantsPitch.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; SHADOW_COORDS(2) };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex); o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz; o.normal = float3(0, 1, 0);
                TRANSFER_SHADOW(o)
                return o;
            }

            /// Rings where drops fall: how the water leans.
            float2 Drops(float2 p, float t)
            {
                float2 o = 0.0;
                for (int k = 0; k < 3; k++)
                {
                    float2 q = p * 0.95 + k * float2(3.7, 1.9), c = floor(q);
                    float own = Any(c + k * 17.0), age = frac(t * 1.4 + own), beat = floor(t * 1.4 + own);
                    float2 r = frac(q) - 0.5 - 0.3 * (float2(Any(c + beat), Any(c.yx + beat + 5.0)) - 0.5);
                    float d = length(r), ring = sin((d - age * 0.42) * 60.0) * smoothstep(0.09, 0.0, abs(d - age * 0.42)) * (1.0 - age);
                    o += r / max(d, 0.02) * ring;
                }
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.world.xz;
                float away = length(_WorldSpaceCameraPos - i.world), fine = saturate(1.3 - away / 60.0), t = _GiantsSun.w;
                float mud = Mud(p), water = Puddle(p) * smoothstep(0.5, 1.0, mud), shade = SHADOW_ATTENUATION(i);
                float stripe = smoothstep(-0.06, 0.06, sin((p.x + 3.5) * 0.4488));
                // Grass
                float3 grass = lerp(float3(0.026, 0.098, 0.019), float3(0.046, 0.150, 0.030), stripe);
                grass *= 0.70 + 0.55 * Clouds(p * 0.35) + 0.45 * fine * (Noise(p * float2(9.0, 4.0)) - 0.5) + 0.35 * fine * (Noise(p * 23.0) - 0.5);
                grass = lerp(grass, float3(0.110, 0.115, 0.030), 0.35 * smoothstep(0.55, 0.75, Clouds(p * 0.21 + 40.0)));
                // Mud, with the prints of boots in it
                float lumps = Noise(p * 3.1) * 0.6 + Noise(p * 9.7) * 0.4;
                float3 earth = lerp(float3(0.040, 0.021, 0.010), float3(0.115, 0.066, 0.034), lumps);
                float3 c = lerp(grass, earth, mud);
                c = lerp(c, float3(0.80, 0.82, 0.76), Paint(p, 0.05 + away * 0.0016) * 0.92);

                float e = 0.07;
                float2 lean = float2(Noise((p + float2(e, 0)) * 3.1) - Noise((p - float2(e, 0)) * 3.1), Noise((p + float2(0, e)) * 3.1) - Noise((p - float2(0, e)) * 3.1)) / (2.0 * e) * 0.10 * mud
                    + float2(Noise(p * 14.0) - 0.5, Noise(p * 14.0 + 9.0) - 0.5) * 0.34 * fine;
                float3 n = normalize(float3(-lean.x, 1.0, -lean.y));
                Stuff s; s.colour = c; s.gloss = lerp(0.16, 0.34, mud); s.wet = lerp(0.08, 0.30, mud); s.sheen = lerp(0.5, 0.1, mud);
                float3 o = Lit(s, i.world, n, shade, 0.95);

                if (water > 0.01)
                {
                    float2 ring = Drops(p, t) * 0.30 * fine + (float2(Noise(p * 1.2 + t * 0.7), Noise(p * 1.2 - t * 0.6 + 7.0)) - 0.5) * 0.05;
                    float3 w = normalize(float3(ring.x, 1.0, ring.y)), eye = normalize(_WorldSpaceCameraPos - i.world), r = reflect(-eye, w);
                    r.y = abs(r.y);
                    float edge = 0.05 + 0.95 * pow(1.0 - saturate(dot(w, eye)), 5.0);
                    // The masts stand in it, drawn out by the wind
                    float3 masts = 0.0;
                    for (int m = 0; m < 6; m++) { float2 q = float2(m * 41.6 - 104.0, 85.5) - p; float2 to = normalize(q); float2 flat = normalize(r.xz + 1e-4); masts += float3(1.0, 0.86, 0.62) * smoothstep(0.985, 0.9997, dot(to, flat)) * exp(-abs(r.y - 0.40) * 5.0) * r.z; }
                    float3 pool = float3(0.012, 0.010, 0.008) + (Sky(r) * 1.3 + masts * 1.5 * shade) * edge * 2.0;
                    o = lerp(o, pool, water * 0.92);
                }

                // Where the kick goes: light on the ground, running the way it will
                float2 lane = Lane(p, 0.10);
                if (lane.x > 0.0)
                {
                    float run = frac(lane.y * 0.24), sure = step(50.0, lane.y);
                    float3 hot = lerp(float3(1.0, 0.13, 0.004), float3(1.0, 0.27, 0.012), smoothstep(0.55, 1.0, run)) * lerp(0.72, 1.15, sure);
                    o = lerp(o, hot * (0.75 + 0.25 * lumps) + o * 0.06, lane.x * 0.92);
                }
                return Film(Fog(o, i.world), 1.0);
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
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
