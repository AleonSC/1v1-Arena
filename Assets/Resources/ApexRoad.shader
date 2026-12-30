// Apex Rush's road: damp tarmac with painted lines and kerbs, mirroring the lamps, the neon, the sky and the cars.
// In other places than the city it lies under rain, snow or sand, or is made of plates.
// TrackMesh.cs gives every point its place on the road:
//   uv0: metres right of the middle, metres along, distance to the left edge, distance to the right edge
//   uv1: side lane (1) or not, metres past the line where a side lane parts, half the width of the hatching there, 1 in the tunnel
//   uv2: the way forward, half the width of the road
Shader "Arena/Apex Road"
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
            #pragma multi_compile _ APEX_INTRO
            #pragma multi_compile _ APEX_HARBOUR APEX_PASS APEX_MESA APEX_ORBIT
            #include "ApexArt.cginc"
            #include "AutoLight.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 at : TEXCOORD0; float4 more : TEXCOORD1; float4 way : TEXCOORD2; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 at : TEXCOORD2;
                float4 more : TEXCOORD3;
                float4 way : TEXCOORD4;
                SHADOW_COORDS(5)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = ApexLift(mul(unity_ObjectToWorld, v.vertex).xyz);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = v.normal;
                o.at = v.at;
                o.more = v.more;
                o.way = v.way;
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float shadow = SHADOW_ATTENUATION(i);
                float x = i.at.x, s = i.at.y, left = i.at.z, right = i.at.w, side = i.more.x, cover = i.more.w, reach = i.way.w;
                float3 n = normalize(i.normal), f = normalize(i.way.xyz), r = normalize(cross(n, f));
                f = cross(r, n);
                float3 v = _WorldSpaceCameraPos - i.world;
                float far = length(v);
                v /= far;
                float px = fwidth(x), ps = fwidth(s), soft = max(px, 0.02), softS = max(ps, 0.05);

                float2 grit = tex2D(_ApexNoise, float2(x, s) * 0.55).rg, coarse = tex2D(_ApexNoise, float2(s, x) * 0.137).rg;
                float patches = tex2D(_ApexNoise, float2(x * 0.055 + side * 0.4, s * 0.021)).b, streak = tex2D(_ApexNoise, float2(x * 0.21, s * 0.009)).a;

                // Tarmac, darker where the tyres go, with a strip that was dug up and laid again.
                float line1 = (abs(x) - lerp(2.6, 1.0, side)) * 0.8;
                float tar = 0.058 + (grit.r - 0.5) * 0.050 + (coarse.g - 0.5) * 0.022 + (patches - 0.5) * 0.030;
                tar *= 1.0 - 0.30 * exp(-line1 * line1) - 0.30 * smoothstep(0.55, 0.8, streak);
                float seam = ApexBand(frac(s / 38.0) * 38.0, 0.0, 0.10, softS) * (0.5 + 0.5 * step(0.5, frac(s / 76.0)));
                tar *= 1.0 - 0.5 * seam;
                float edge = min(left, right), lie = 0.0, gap = 1.0; // snow or sand, and the lines between plates
                #if defined(APEX_HARBOUR) // rain
                float wet = smoothstep(0.34, 0.56, patches + (coarse.r - 0.5) * 0.14) * (1.0 - cover);
                #elif defined(APEX_PASS) // snow blown over it, and most of it driven off again
                float wet = smoothstep(0.52, 0.64, patches + (coarse.r - 0.5) * 0.10) * (1.0 - cover) * 0.85;
                lie = smoothstep(0.42, 0.62, tex2D(_ApexNoise, float2(x * 0.10, s * 0.030)).g * 0.5 + grit.g * 0.25 + 0.55 * exp(-edge * 0.75) + 0.10 * exp(-x * x * 0.8)) * (1.0 - cover);
                #elif defined(APEX_MESA) // sun-bleached, with sand
                float wet = 0.0;
                lie = smoothstep(0.46, 0.70, tex2D(_ApexNoise, float2(x * 0.07, s * 0.022)).g * 0.5 + grit.g * 0.22 + 0.50 * exp(-edge * 0.8)) * (1.0 - cover);
                tar = tar * 1.9 + 0.02;
                #elif defined(APEX_ORBIT) // dark plates
                float wet = 0.45;
                float2 plate = float2(x / 4.75, s / 7.0);
                gap = min(ApexBand(frac(plate.x), 0.012, 0.988, max(px / 4.75, 0.004)), ApexBand(frac(plate.y), 0.010, 0.990, max(ps / 7.0, 0.004)));
                tar = (0.052 + 0.030 * ApexHash(floor(plate)) + (grit.r - 0.5) * 0.02) * lerp(0.25, 1.0, gap) * (1.0 - 0.25 * exp(-line1 * line1));
                #else
                float wet = smoothstep(0.50, 0.68, patches + (coarse.r - 0.5) * 0.10) * (1.0 - cover);
                #endif
                #ifdef APEX_MESA
                float3 albedo = float3(tar * 1.08, tar * 0.98, tar * 0.90);
                #else
                float3 albedo = float3(tar, tar * 0.98, tar * 1.06) * (1.0 - 0.45 * wet);
                #endif
                float rough = lerp(0.40 + grit.r * 0.16, 0.05, wet);

                // Paint, worn thin where it has been driven over.
                float worn = saturate(1.25 - grit.g * 0.7 - 0.5 * smoothstep(0.5, 0.75, streak));
                float white = ApexBand(abs(x), 3.08, 3.24, soft) * ApexBand(frac(s / 12.0) * 12.0, 0.0, 5.0, softS) * (1.0 - side) * step(0.5, min(left, right));
                white = max(white, max(ApexBand(left, 0.92, 1.08, soft), ApexBand(right, 0.92, 1.08, soft)));
                float gore = i.more.z, past = i.more.y;
                if (gore > 0.0)
                {
                    float within = saturate((gore - abs(past)) / soft + 0.5);
                    float hatch = max(ApexBand(abs(past), gore - 0.16, gore, soft), within * ApexBand(frac((s - abs(past) * 1.5) / 3.0), 0.0, 0.42, softS / 3.0));
                    white = max(white * (1.0 - within), hatch);
                }
                else if (gore < 0.0) white = max(white, ApexBand(abs(past), -1.0, 0.09, soft) * ApexBand(frac(s / 4.0) * 4.0, 0.0, 2.0, softS));
                float painted = white;
                white *= worn;
                float kerb = saturate((0.62 - edge) / soft + 0.5);
                float block = ApexBand(frac(s / 3.2) * 3.2, 0.0, 1.6, softS);
                float3 kerbColor = lerp(float3(0.62, 0.62, 0.64), ApexKerb, block) * (0.55 + 0.45 * worn);
                albedo = lerp(albedo, float3(0.60, 0.60, 0.58), white * 0.85);
                albedo = lerp(albedo, kerbColor, kerb);
                rough = lerp(rough, 0.34, max(white, kerb));
                #if defined(APEX_PASS)
                albedo = lerp(albedo, float3(0.62, 0.68, 0.78), lie * 0.88);
                rough = lerp(rough, 0.75, lie);
                wet *= 1.0 - lie;
                #elif defined(APEX_MESA)
                albedo = lerp(albedo, float3(0.46, 0.225, 0.115) * (0.8 + 0.4 * grit.r), lie * 0.8);
                rough = lerp(rough, 0.9, lie);
                #endif

                // Light.
                float3 bumpy = normalize(n + (r * (grit.r - 0.5) + f * (grit.g - 0.5)) * (0.16 * (1.0 - wet * 0.92)) / (1.0 + far * 0.03));
                #ifdef APEX_HARBOUR
                // Drops falling into the puddles.
                float2 pool = float2(x, s) * 2.2, spot = floor(pool);
                float beat = _ApexTime * 2.0 + ApexHash(spot) * 7.0, age = frac(beat);
                float2 drop = frac(pool) - 0.25 - ApexHash2(spot + floor(beat) * 13.0) * 0.5;
                float ripple = length(drop) - age * 0.45;
                ripple = sin(ripple * 60.0) * exp(-abs(ripple) * 22.0) * (1.0 - age);
                bumpy = normalize(bumpy + (r * drop.x + f * drop.y) * ripple * 0.45 * wet * saturate(1.4 - far / 26.0));
                #endif
                float under;
                float3 at = float3(x, 0.0, s), up = float3(0.0, 1.0, 0.0);
                float3 extra = ApexCarLight(i.world, n, under) + ApexFlashes(i.world, n) + ApexLamps(at, up, reach, cover) + ApexNeon(left, right, 0.0) + ApexFloods(i.world, n) * (1.0 - cover);
                ApexMatter m;
                m.albedo = albedo;
                m.normal = bumpy;
                m.rough = max(rough, 0.3);
                m.metal = 0.0;
                m.open = (1.0 - cover) * (0.55 + 0.45 * saturate(edge * 0.4)) * under;
                #ifdef APEX_ORBIT
                // Lines of light instead of paint, and light between the plates.
                m.glow = (lerp(ApexLeft, ApexRight, step(0.0, x)) * 0.5 + 0.5) * painted * 0.55 * (1.0 - side * 0.3) + lerp(ApexLeft, ApexRight, smoothstep(-4.0, 4.0, x)) * (1.0 - gap) * 0.55;
                #else
                m.glow = 0.0;
                #endif
                float3 light = ApexLight(m, v, shadow * (1.0 - cover), extra * under);

                // Mirror images: the sky, lamps, neon, and the cars' tail lights.
                float nv = saturate(dot(bumpy, v)), shine = (0.035 + 0.965 * pow(1.0 - nv, 5.0)) * lerp(0.42, 1.0, wet) * (1.0 - 0.6 * max(white, kerb)) * (1.0 - 0.9 * lie);
                #ifdef APEX_MESA
                shine *= 0.35;
                #endif
                float3 look = reflect(-v, bumpy), rl = float3(dot(look, r), max(dot(look, n), 0.004), dot(look, f));
                float blur = lerp(0.30, 0.035, wet);
                float3 seen = lerp(ApexAround(look, max(blur, 0.25)), float3(0.02, 0.03, 0.05), cover) * (0.35 + 0.65 * wet);
                seen += ApexLampGloss(at, rl, blur, reach, cover) + ApexNeonGloss(left + 0.42, right + 0.42, 0.0, rl, blur);
                for (int k = 0; k < 8; k++)
                {
                    // Where the reflected ray crosses the plane of the car's tail.
                    float3 way = _ApexCarWay[k].xyz, d = _ApexCar[k].xyz - way * 2.3 - i.world;
                    float towards = dot(look, way), ahead = dot(d, way) / max(towards, 0.001);
                    if (towards < 0.08 || ahead < 0.0 || ahead > 90.0) continue;
                    float3 miss = look * ahead - d;
                    float across = dot(miss, cross(n, way)), high = dot(miss, n) - 0.68;
                    float wide = 0.85 + blur * ahead * 0.10, tall = 0.07 + blur * ahead * 0.55;
                    float hit = exp(-pow(abs(across / wide), 4.0) - high * high / (tall * tall)) * 0.20 / (tall + 0.05);
                    seen += (float3(1.0, 0.02, 0.015) * (0.35 + _ApexCarWay[k].w) + float3(0.35, 0.65, 1.3) * _ApexCar[k].w * 1.5) * hit;
                }
                light += seen * shine * (0.35 + 0.65 * under);
                return ApexEmerge(float4(ApexOut(ApexHaze(light, i.world)), 1.0), i.world, false);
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
