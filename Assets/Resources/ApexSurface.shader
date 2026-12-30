// Everything solid beside Apex Rush's road that isn't a tower or a car. MeshData.cs (Pen) writes the vertices:
//   colour: paint, a: how open to the sky; uv0: u, v, kind, roughness; uv1: glow, metal, seed, 1 in the tunnel;
//   uv2: metres right of the road's middle, above it and along it, half the road's width (0 = nowhere near the road)
Shader "Arena/Apex Surface"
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

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; float4 at : TEXCOORD2; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 uv : TEXCOORD2;
                float4 more : TEXCOORD3;
                float4 at : TEXCOORD4;
                SHADOW_COORDS(5)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = ApexLift(mul(unity_ObjectToWorld, v.vertex).xyz);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.uv = v.uv;
                o.more = v.more;
                o.at = v.at;
                TRANSFER_SHADOW(o)
                return o;
            }

            /// People in the stands: heads and shoulders in rows, some of them jumping, some taking pictures.
            float3 Crowd(float2 uv, float blur, out float glow)
            {
                float3 c = float3(0.016, 0.016, 0.026) + float3(0.02, 0.012, 0.03) * step(0.12, frac(uv.x * 2.0)) * step(frac(uv.y), 0.35); // seats
                glow = 0.0;
                for (int k = 0; k < 3; k++) // three deep, front one last
                {
                    float across = uv.x / 0.56 + float(k) * 0.37, cell = floor(across);
                    float2 h = ApexHash2(float2(cell, floor(uv.y) * 3.0 + float(k)));
                    float jump = pow(abs(sin(_ApexTime * (4.0 + h.x * 2.0) + h.y * 6.3)), 2.0) * 0.16 * step(0.35, h.y);
                    // Metres from a person's feet.
                    float2 q = float2((frac(across) - 0.5) * 0.56, frac(uv.y) * 1.7 - 0.44 + float(k) * 0.24 - jump - h.x * 0.10);
                    float head = saturate((0.115 - length(q - float2(0.0, 1.08))) * 40.0);
                    float2 chest = abs(q - float2(0.0, 0.42)) - float2(0.11, 0.42);
                    float body = saturate((0.11 - length(max(chest, 0.0))) * 40.0);
                    float2 arm = float2(abs(q.x) - 0.17 - (q.y - 0.9) * 0.12, abs(q.y - 1.12) - 0.24);
                    float arms = step(0.62, h.x) * saturate((0.045 - length(max(float2(abs(arm.x), arm.y), 0.0))) * 40.0);
                    float3 shirt = 0.5 + 0.5 * cos(6.283 * (h.x * 3.0 + float3(0.0, 0.33, 0.67)));
                    float shade = 0.40 + float(k) * 0.30;
                    c = lerp(c, lerp(shirt * shirt, 0.5, 0.25) * 0.26 * shade * (0.5 + 0.5 * saturate(q.y)), body);
                    c = lerp(c, float3(0.27, 0.15, 0.10) * (0.45 + h.y) * shade, max(head, arms));
                    float flash = step(0.992, ApexHash(float2(cell + 0.5, floor(_ApexTime * 6.0 + h.x * 20.0) + float(k) * 9.0)));
                    glow = max(glow, flash * saturate((0.09 - length(q - float2(0.10, 1.05))) * 40.0));
                }
                // Far away they run together.
                float3 mixed = float3(0.070, 0.052, 0.060) * (0.6 + 0.8 * ApexValue(uv * float2(1.4, 3.0)));
                return lerp(c, mixed, saturate(blur * 3.0 - 0.5));
            }

            /// Moving pictures for the big screens.
            float3 Screen(float2 uv, float seed)
            {
                float t = _ApexTime, kind = floor(seed * 4.0);
                float3 a = 0.5 + 0.5 * cos(6.283 * (seed * 7.0 + float3(0.0, 0.25, 0.55))), b = 0.5 + 0.5 * cos(6.283 * (seed * 13.0 + float3(0.1, 0.45, 0.8)));
                float2 p = uv - 0.5;
                float3 c;
                if (kind < 1.0)
                {
                    float bar = floor(uv.x * 14.0), high = 0.25 + 0.6 * abs(sin(t * (1.3 + ApexHash(float2(bar, 1.0)) * 2.0) + bar));
                    c = lerp(a * 0.10, lerp(a, b, uv.y), step(uv.y, high) * step(0.18, frac(uv.x * 14.0)) * step(0.25, frac(uv.y * 18.0)));
                }
                else if (kind < 2.0)
                {
                    float ring = sin(length(p * float2(1.6, 1.0)) * 34.0 - t * 5.0);
                    c = lerp(b * 0.08, a, smoothstep(0.1, 0.5, ring)) + b * smoothstep(0.17, 0.15, length(p * float2(1.6, 1.0)));
                }
                else if (kind < 3.0)
                {
                    float move = frac(uv.x * 2.0 - abs(p.y) * 1.2 - t * 0.7);
                    c = lerp(a * 0.06, lerp(a, b, uv.x), step(move, 0.5));
                }
                else
                {
                    float wave = 0.5 + 0.22 * sin(uv.x * 9.0 + t * 2.0) + 0.1 * sin(uv.x * 23.0 - t * 3.0);
                    c = lerp(a, b, uv.y) * (0.10 + 0.9 * smoothstep(0.05, 0.0, abs(uv.y - wave)) + 0.5 * step(uv.y, wave) * (0.4 + 0.6 * uv.y));
                }
                float glitch = step(0.97, ApexHash(float2(floor(uv.y * 24.0), floor(t * 9.0) + seed * 50.0)));
                return ApexLinear(saturate(c)) * (0.75 + 0.25 * sin(uv.y * 260.0)) + glitch * 0.12;
            }

            float4 frag(v2f i) : SV_Target
            {
                float shadow = SHADOW_ATTENUATION(i);
                float3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world), paint = ApexLinear(i.color.rgb);
                float kind = floor(i.uv.z + 0.5), glow = i.more.x, cover = i.more.w;
                float2 uv = i.uv.xy;
                ApexMatter m;
                m.albedo = paint;
                m.normal = n;
                m.rough = i.uv.w;
                m.metal = i.more.y;
                m.open = i.color.a;
                m.glow = 0.0;
                float grime = tex2D(_ApexNoise, float2(i.world.x + i.world.z, i.world.y * 1.3) * 0.045).b;
                // Sampled out here because textures and branches don't mix.
                bool wall = kind == 2.0;
                float streak = tex2D(_ApexNoise, wall ? float2(uv.x * 0.55, uv.y * 0.012) : float2((i.world.x + i.world.z) * 0.11, i.world.y * 0.013)).a;
                float2 fine = max(fwidth(uv), 0.01);
                #ifdef APEX_PASS
                float lump = tex2D(_ApexNoise, i.world.xz * 0.23).g * 0.5 + tex2D(_ApexNoise, float2(i.world.x - i.world.z, i.world.y * 1.3) * 0.31).g * 0.5;
                #else
                float lump = 0.5;
                #endif

                if (kind == 1.0) // glowing. Broken tubes flicker.
                {
                    float seed = i.more.z, bad = step(0.86, seed);
                    float on = 1.0 - bad * step(0.72, ApexHash(float2(floor(_ApexTime * 13.0), seed * 91.0))) * 0.85;
                    m.glow = paint * glow * on;
                    #ifdef APEX_MESA
                    m.albedo = paint * 0.4; // glass tubes in the sun
                    #else
                    m.albedo = 0.0;
                    #endif
                }
                else if (wall) // barrier: u up it from the road, v along it
                {
                    float seam = ApexBand(frac(uv.y / 6.0) * 6.0, 0.0, 0.07, max(fine.y, 0.03));
                    float scuff = streak * smoothstep(0.75, 0.25, uv.x);
                    m.albedo = paint * (0.75 + 0.5 * grime) * (1.0 - 0.55 * smoothstep(0.48, 0.75, scuff));
                    float band = ApexBand(uv.x, 0.46, 0.66, fine.x), cell = floor(uv.y / 12.0);
                    float3 tag = i.more.z > 0.0 ? ApexTagRight : ApexTagLeft;
                    m.albedo = lerp(m.albedo, tag, band * step(0.4, ApexHash(float2(cell, i.more.z))) * 0.8);
                    m.albedo *= 1.0 - 0.7 * seam;
                    m.glow = (i.more.z > 0.0 ? ApexRight : ApexLeft) * (0.02 + ApexTagGlow * uv.x * uv.x * uv.x * uv.x) * ApexNeonPower;
                }
                else if (kind == 3.0) // arrows running along a panel, towards u
                {
                    float move = frac(uv.x - abs(uv.y - 0.5) * 0.7 - _ApexTime * 1.6 * i.more.z);
                    float on = ApexBand(move, 0.0, 0.48, max(fine.x, 0.02)) * ApexBand(uv.y, 0.08, 0.92, 0.03);
                    m.glow = paint * glow * (0.04 + on);
                    m.albedo = 0.01;
                }
                else if (kind == 4.0) // chequers
                {
                    float2 q = floor(uv);
                    m.albedo = lerp(0.012, 0.62, frac((q.x + q.y) * 0.5) * 2.0);
                    m.glow = m.albedo * glow;
                }
                else if (kind == 5.0)
                {
                    float flash;
                    m.albedo = Crowd(uv, fine.x, flash);
                    #ifdef APEX_MESA
                    m.albedo *= 2.0; // in broad daylight
                    #endif
                    m.glow = flash * float3(5.0, 5.5, 7.0) + m.albedo * 0.35;
                }
                else if (kind == 6.0) m.glow = Screen(uv, i.more.z) * glow;
                else if (kind == 7.0) // concrete, streaked by the rain
                {
                    float seam = ApexBand(frac(uv.y / 4.0) * 4.0, 0.0, 0.08, max(fine.y, 0.03));
                    m.albedo *= (0.62 + 0.6 * grime) * (1.0 - 0.4 * smoothstep(0.45, 0.8, streak)) * (1.0 - 0.5 * seam);
                }
                #ifdef APEX_COUNTRY
                else if (kind == 8.0) // containers: ribbed steel, rust, and a stripe with somebody's name
                {
                    float upright = step(abs(n.y), 0.7), rib = frac(uv.x / 0.42 + 0.1), blur = saturate(fine.x * 3.0 - 0.3);
                    float groove = lerp(smoothstep(0.0, 0.12, rib) * smoothstep(0.62, 0.50, rib), 0.45, blur);
                    m.albedo *= (0.60 + 0.45 * groove) * (0.70 + 0.55 * grime) * (1.0 - 0.30 * smoothstep(0.45, 0.8, streak));
                    float frame = max(1.0 - ApexBand(uv.y, 0.10, 2.44, 0.04), step(uv.x, 0.12));
                    m.albedo = lerp(m.albedo, paint * 0.45, frame * (1.0 - blur) * upright);
                    float mark = ApexBand(uv.x, 1.2, 1.2 + 4.4 * frac(i.more.z * 7.3), 0.06) * ApexBand(uv.y, 1.35, 2.0, 0.05) * step(0.45, frac(i.more.z * 3.7)) * step(0.6, uv.x) * upright;
                    m.albedo = lerp(m.albedo, 0.55, mark * 0.75 * step(0.3, frac(uv.x * 1.9)));
                    m.albedo = lerp(m.albedo, float3(0.10, 0.035, 0.012), smoothstep(0.62, 0.80, grime * 0.6 + streak * 0.5) * 0.7);
                    m.normal = normalize(n + normalize(cross(n, float3(0.0, 1.0, 0.001))) * (step(rib, 0.06) - ApexBand(rib, 0.54, 0.62, 0.02)) * 0.8 * (1.0 - blur) * upright);
                }
                else if (kind == 9.0) // a wall with windows in it
                {
                    float2 size = float2(2.7, 3.0), cell = floor(uv / size), q = frac(uv / size), e = max(fine / size, 0.01);
                    float pane = ApexBand(q.x, 0.22, 0.78, e.x) * ApexBand(q.y, 0.30, 0.80, e.y) * step(abs(n.y), 0.5);
                    float bar = saturate(ApexBand(abs(q.x - 0.5), -1.0, 0.018, e.x) + ApexBand(abs(q.y - 0.55), -1.0, 0.014, e.y));
                    #if defined(APEX_MESA)
                    float on = step(0.7, ApexHash(cell + i.more.z * 91.0)), planks = 1.0; // nobody needs a lamp now
                    #elif defined(APEX_PASS)
                    float on = step(0.38, ApexHash(cell + i.more.z * 91.0)), planks = 0.8 + 0.2 * step(0.12, frac(uv.y * 2.6));
                    #else
                    float on = step(0.38, ApexHash(cell + i.more.z * 91.0)), planks = 1.0;
                    #endif
                    m.albedo = lerp(m.albedo * (0.72 + 0.5 * grime) * planks, float3(0.012, 0.016, 0.022), pane);
                    m.rough = lerp(m.rough, 0.10, pane);
                    m.glow = float3(1.0, 0.56, 0.22) * pane * on * glow * (0.35 + 0.35 * q.y) * (1.0 - 0.8 * bar);
                }
                else if (kind == 10.0) // the plates of a station's skin. Round things have u running from 0 to 1
                {
                    float2 size = float2(abs(uv.x) > 1.01 ? 0.36 : 6.0, 0.36), q = uv * size, e = max(fine * size, 0.004);
                    float blur = saturate(max(e.x, e.y) * 2.0), gap = ApexBand(frac(q.x), 0.03, 0.97, e.x) * ApexBand(frac(q.y), 0.03, 0.97, e.y), h = ApexHash(floor(q) + i.more.z * 31.0);
                    m.albedo *= lerp((0.72 + 0.34 * h) * lerp(0.35, 1.0, gap), 0.86, blur) * (0.85 + 0.3 * grime);
                    m.albedo = lerp(m.albedo, float3(0.10, 0.11, 0.13), step(0.90, h) * (1.0 - blur) * 0.8);
                    m.rough = 0.36 + 0.25 * h;
                }
                else if (kind == 11.0) // firs, with snow on them. u: 0 at the trunk, 1 at the tips
                {
                    float cap = smoothstep(0.44, 0.58, lump * 0.9 + 0.20 * (0.5 - abs(uv.x - 0.55)) - i.more.z * 0.08 + 0.04);
                    m.albedo = lerp(paint * (0.5 + 0.9 * lump), float3(0.66, 0.73, 0.84), cap * 0.92);
                    m.open = 0.55 + 0.45 * uv.x;
                }
                else if (kind == 13.0) m.albedo *= 0.70 + 1.10 * abs(frac(uv.x * 9.0) - 0.5); // a cactus, with folds
                else if (kind == 14.0) // solar cells
                {
                    float2 q = uv / 1.05, e = max(fine / 1.05, 0.01);
                    float blur = saturate(max(e.x, e.y) * 1.6 - 0.2), gap = lerp(ApexBand(frac(q.x), 0.035, 0.965, e.x) * ApexBand(frac(q.y), 0.035, 0.965, e.y), 0.9, blur);
                    m.albedo = lerp(float3(0.55, 0.42, 0.20), paint * (0.7 + 0.6 * ApexHash(floor(q))), gap);
                    m.rough = lerp(0.45, 0.16, gap);
                    m.metal = 0.45;
                }
                #endif
                else m.albedo *= 0.8 + 0.4 * grime;

                // What the weather leaves on things.
                #if defined(APEX_PASS)
                if (kind != 1.0 && (kind < 3.0 || kind == 7.0 || kind == 9.0) && cover < 0.5)
                {
                    float lie = smoothstep(0.55, 0.85, n.y + (grime - 0.5) * 0.3);
                    m.albedo = lerp(m.albedo, float3(0.66, 0.73, 0.84), lie * 0.9);
                    m.rough = lerp(m.rough, 0.8, lie);
                }
                #elif defined(APEX_MESA)
                if (kind == 0.0 || kind == 7.0 || wall) m.albedo = lerp(m.albedo, float3(0.42, 0.21, 0.11), (0.12 + 0.30 * saturate(n.y)) * grime);
                #elif defined(APEX_HARBOUR)
                if (kind == 0.0 || kind == 7.0 || kind == 8.0)
                {
                    m.rough = lerp(m.rough, 0.22, 0.6 * saturate(n.y * 0.7 + 0.45));
                    m.albedo *= 0.82;
                }
                #endif

                float under;
                float3 extra = ApexCarLight(i.world, n, under) * step(0.01, i.at.w) + ApexFlashes(i.world, n) + ApexFloods(i.world, m.normal) * (1.0 - cover);
                if (i.at.w > 0.0)
                {
                    extra += ApexLamps(i.at.xyz, float3(0.0, 1.0, 0.0), i.at.w, cover) * (0.55 + 0.45 * n.y);
                    extra += ApexNeon(i.at.w + i.at.x, i.at.w - i.at.x, i.at.y) * 0.45;
                }
                #ifndef APEX_COUNTRY
                else extra += ApexLampLight * 0.10 * saturate(1.0 - i.world.y / 22.0); // the streets below
                #endif
                float3 light = ApexLight(m, v, shadow * (1.0 - cover), extra);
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
