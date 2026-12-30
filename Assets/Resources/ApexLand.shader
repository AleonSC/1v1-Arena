// The land Apex Rush's roads run over, and its rocks: wet concrete by the harbour, snow on dark stone, red sandstone in layers, or
// drifting boulders. Ground.cs and World.cs write the vertices:
//   uv0: metres right of the nearest road's middle, above it and along it, half the road's width (0 = nowhere near a road)
//   uv1: metres to the nearest road's edge, 1 for loose rock and cliffs
Shader "Arena/Apex Land"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile _ APEX_INTRO
            #pragma multi_compile APEX_HARBOUR APEX_PASS APEX_MESA APEX_ORBIT
            #include "ApexArt.cginc"
            #include "AutoLight.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 at : TEXCOORD0; float4 more : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 at : TEXCOORD2;
                float2 more : TEXCOORD3;
                SHADOW_COORDS(4)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = ApexLift(mul(unity_ObjectToWorld, v.vertex).xyz);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.at = v.at;
                o.more = v.more.xy;
                TRANSFER_SHADOW(o)
                return o;
            }

            /// The noise, laid on from three sides.
            float4 Lay(float3 p, float3 w, float size)
            {
                return tex2D(_ApexNoise, p.zy * size) * w.x + tex2D(_ApexNoise, p.xz * size) * w.y + tex2D(_ApexNoise, p.xy * size) * w.z;
            }

            float4 frag(v2f i) : SV_Target
            {
                float shadow = SHADOW_ATTENUATION(i), near = i.more.x, loose = step(0.5, i.more.y);
                float3 p = i.world, n = normalize(i.normal), v = _WorldSpaceCameraPos - p;
                float far = length(v);
                v /= far;
                // A fold in the rock may lean towards the sun while its face does not.
                float3 face = cross(ddx(p), ddy(p));
                face = normalize(face * (dot(face, v) < 0.0 ? -1.0 : 1.0) + 0.0000001);
                if (loose > 0.5)
                {
                    if (dot(n, face) < 0.0) n = -n;
                    n = normalize(lerp(face, n, smoothstep(0.0, 0.6, dot(n, face))));
                    shadow *= smoothstep(0.0, 0.2, dot(face, ApexSunDir));
                }
                float3 w = pow(abs(n), 5.0);
                w /= w.x + w.y + w.z;
                float big = Lay(p, w, 0.013).b, mid = Lay(p, w, 0.047).g, fine = Lay(p, w, 0.21).g, grit = Lay(p, w, 0.6).r, steep = 1.0 - n.y;
                ApexMatter m;
                m.metal = 0.0;
                m.open = 1.0;
                m.glow = 0.0;
                m.rough = 0.9;

                #if defined(APEX_HARBOUR) // slabs with lanes painted on them, and puddles
                float soft = max(max(fwidth(p.x), fwidth(p.z)), 0.02);
                float slab = 1.0 - 0.5 * max(ApexBand(frac(p.x / 11.0) * 11.0, 0.0, 0.10, soft), ApexBand(frac(p.z / 11.0) * 11.0, 0.0, 0.10, soft));
                float wet = smoothstep(0.42, 0.58, mid * 0.6 + big * 0.5) * step(steep, 0.2);
                m.albedo = float3(0.105, 0.108, 0.112) * (0.65 + 0.7 * big) * slab * (0.85 + 0.3 * grit) * (1.0 - 0.55 * wet);
                m.rough = lerp(0.62, 0.10, wet);
                float lane = ApexBand(abs(frac(p.x / 44.0) - 0.5) * 44.0, 21.4, 21.62, soft) + ApexBand(abs(frac(p.z / 44.0) - 0.5) * 44.0, 21.4, 21.62, soft);
                m.albedo = lerp(m.albedo, float3(0.42, 0.29, 0.03), saturate(lane) * 0.7 * step(0.35, grit) * step(steep, 0.1));
                m.albedo = lerp(m.albedo, float3(0.05, 0.05, 0.045), smoothstep(6.4, 4.0, p.y)); // the quay's wall
                m.albedo = lerp(m.albedo, float3(0.09, 0.09, 0.095) * (0.5 + mid), loose);
                #elif defined(APEX_PASS) // snow wherever it can lie
                float lie = smoothstep(0.62, 0.40, steep * 1.55 + (mid - 0.5) * 0.55 + (fine - 0.5) * 0.30 - 0.10);
                lie = lerp(lie, smoothstep(0.42, 0.72, n.y + (fine - 0.5) * 0.5), loose);
                float layer = tex2D(_ApexNoise, float2(p.y * 0.05 + mid * 0.3, (p.x + p.z) * 0.004)).g;
                float3 rock = lerp(float3(0.060, 0.064, 0.078), float3(0.150, 0.140, 0.140), layer) * (0.5 + 0.9 * fine);
                m.albedo = lerp(rock, float3(0.70, 0.77, 0.87) * (0.90 + 0.14 * big), lie);
                m.rough = lerp(0.8, 0.62, lie);
                m.glow = float3(0.3, 0.4, 0.5) * step(0.9965, ApexHash(floor(p.xz * 14.0) + floor(p.y * 9.0))) * lie * saturate(1.0 - far / 45.0); // it glitters
                n = normalize(n + float3(mid - 0.5, 0.0, fine - 0.5) * 0.30 * (0.5 + 0.5 * lie));
                #elif defined(APEX_MESA) // layers laid down one on the other, bent a little
                float y = p.y + (big - 0.5) * 9.0 + (mid - 0.5) * 2.2;
                float a = tex2D(_ApexNoise, float2(0.37, y * 0.0163)).b, b = tex2D(_ApexNoise, float2(0.11, y * 0.071)).g, c = tex2D(_ApexNoise, float2(0.83, y * 0.21)).g;
                float3 rock = lerp(float3(0.40, 0.095, 0.036), float3(0.62, 0.230, 0.090), smoothstep(0.30, 0.70, a));
                rock = lerp(rock, float3(0.74, 0.44, 0.24), smoothstep(0.60, 0.70, b) * 0.75);
                rock = lerp(rock, float3(0.24, 0.050, 0.028), smoothstep(0.62, 0.72, c) * 0.55);
                rock *= 0.62 + 0.55 * fine + 0.25 * grit;
                rock *= 1.0 - 0.45 * smoothstep(0.50, 0.75, tex2D(_ApexNoise, float2((p.x + p.z) * 0.045, p.y * 0.006)).a); // where water ran down
                float3 sand = lerp(float3(0.60, 0.270, 0.125), float3(0.72, 0.390, 0.205), big) * (0.80 + 0.30 * fine + 0.16 * grit);
                sand *= 1.0 + 0.05 * sin((p.x * 0.8 + p.z * 0.6 + mid * 5.0) * 3.0) * saturate(1.0 - far / 70.0);
                float level = lerp(smoothstep(0.30, 0.14, steep + (fine - 0.5) * 0.18), smoothstep(0.80, 0.97, n.y) * 0.6, loose);
                m.albedo = lerp(rock, sand, level);
                n = normalize(n + float3(fine - 0.5, (c - 0.5) * 1.6 * (1.0 - level), mid - 0.5) * 0.42);
                m.open = 0.75 + 0.25 * n.y;
                #else
                m.albedo = float3(0.11, 0.10, 0.10) * (0.4 + 0.9 * mid + 0.4 * grit);
                n = normalize(n + float3(mid - 0.5, fine - 0.5, grit - 0.5) * 0.6);
                #endif
                m.normal = n;

                float3 extra = ApexFloods(p, n);
                if (near < 60.0)
                {
                    float under;
                    extra += ApexCarLight(p, n, under) + ApexFlashes(p, n);
                }
                if (i.at.w > 0.0)
                {
                    extra += ApexLamps(i.at.xyz, float3(0.0, 1.0, 0.0), i.at.w, 0.0) * (0.55 + 0.45 * n.y) * saturate(1.0 - (abs(i.at.x) - i.at.w) / 26.0);
                    extra += ApexNeon(i.at.w + i.at.x, i.at.w - i.at.x, i.at.y) * 0.45;
                }
                return ApexEmerge(float4(ApexOut(ApexHaze(ApexLight(m, v, shadow, extra), p)), 1.0), i.world, false);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma multi_compile _ APEX_INTRO
            #include "ApexCaster.cginc"
            ENDCG
        }
    }
    Fallback Off
}
