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
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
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

                if (kind == 1.0) // glowing. Broken tubes flicker.
                {
                    float seed = i.more.z, bad = step(0.86, seed);
                    float on = 1.0 - bad * step(0.72, ApexHash(float2(floor(_ApexTime * 13.0), seed * 91.0))) * 0.85;
                    m.glow = paint * glow * on;
                    m.albedo = 0.0;
                }
                else if (wall) // barrier: u up it from the road, v along it
                {
                    float seam = ApexBand(frac(uv.y / 6.0) * 6.0, 0.0, 0.07, max(fine.y, 0.03));
                    float scuff = streak * smoothstep(0.75, 0.25, uv.x);
                    m.albedo = paint * (0.75 + 0.5 * grime) * (1.0 - 0.55 * smoothstep(0.48, 0.75, scuff));
                    float band = ApexBand(uv.x, 0.46, 0.66, fine.x), cell = floor(uv.y / 12.0);
                    float3 tag = i.more.z > 0.0 ? float3(0.50, 0.02, 0.10) : float3(0.01, 0.16, 0.42);
                    m.albedo = lerp(m.albedo, tag, band * step(0.4, ApexHash(float2(cell, i.more.z))) * 0.8);
                    m.albedo *= 1.0 - 0.7 * seam;
                    m.glow = (i.more.z > 0.0 ? ApexPink : ApexCyan) * (0.02 + 0.22 * uv.x * uv.x * uv.x * uv.x);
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
                    m.glow = flash * float3(5.0, 5.5, 7.0) + m.albedo * 0.35;
                }
                else if (kind == 6.0) m.glow = Screen(uv, i.more.z) * glow;
                else if (kind == 7.0) // concrete, streaked by the rain
                {
                    float seam = ApexBand(frac(uv.y / 4.0) * 4.0, 0.0, 0.08, max(fine.y, 0.03));
                    m.albedo *= (0.62 + 0.6 * grime) * (1.0 - 0.4 * smoothstep(0.45, 0.8, streak)) * (1.0 - 0.5 * seam);
                }
                else m.albedo *= 0.8 + 0.4 * grime;

                float under;
                float3 extra = ApexCarLight(i.world, n, under) * step(0.01, i.at.w) + ApexFlashes(i.world, n);
                if (i.at.w > 0.0)
                {
                    extra += ApexLamps(i.at.xyz, float3(0.0, 1.0, 0.0), i.at.w, cover) * (0.55 + 0.45 * n.y);
                    extra += ApexNeon(i.at.w + i.at.x, i.at.w - i.at.x, i.at.y) * 0.45;
                }
                else extra += ApexLampLight * 0.10 * saturate(1.0 - i.world.y / 22.0); // the streets below
                float3 light = ApexLight(m, v, shadow * (1.0 - cover), extra);
                return float4(ApexOut(ApexHaze(light, i.world)), 1.0);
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
            #include "ApexCaster.cginc"
            ENDCG
        }
    }
    Fallback Off
}
