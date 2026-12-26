// Everything solid in Stopgap, from the cliffs to the last nail. What a spot is made of, how much it shines and how much light gets
// there all come with the model (Art/Stopgap/bench.py) or the land (GapLand.cs); layers, grain, rust and dust are worked out here.
Shader "Gap/Solid"
{
    Properties
    {
        _Tint ("Tint, and in w how it is lit up", Vector) = (1, 1, 1, 0)
        _Team ("Player's colour, and in w how cracked it is", Vector) = (1, 1, 1, 0)
    }

    CGINCLUDE
    #pragma target 3.5
    #include "Gap.cginc"
    #include "AutoLight.cginc"

    float4 _Tint, _Team;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 made : TEXCOORD1; float4 color : COLOR; };
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 made : TEXCOORD2;    // what it is made of, how much it shines, which way its grain runs
                float3 at : TEXCOORD3;      // in the thing's own metres, so that its grain goes along with it
                float3 own : TEXCOORD5;     // which way the surface faces there
                float4 color : COLOR;
                SHADOW_COORDS(4)
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                o.at = v.vertex.xyz * length(unity_ObjectToWorld._m00_m10_m20);
                o.own = v.normal;
                o.made = float3(v.made, v.uv.x);
                o.color = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }

            // Tilts n the way a surface with bumps `high` metres high would lie.
            float3 Bumped(float3 n, float3 p, float high)
            {
                float3 dx = ddx(p), dy = ddy(p), a = cross(dy, n), b = cross(n, dx);
                float d = dot(dx, a);
                float3 g = sign(d) * (ddx(high) * a + ddy(high) * b);
                return normalize(max(abs(d), 1e-9) * n - g);
            }

            // Flowers all over a shirt. x: petals, y: the heart of one, z: leaves.
            float3 Flowers(float3 p, float3 n)
            {
                float3 q = p * 8.5, cell = floor(q - 0.5), all = float3(0, 0, 0);
                float3 a = normalize(cross(n, float3(0.31, 0.87, 0.38))), b = cross(n, a);
                for (int i = 0; i < 8; i++)
                {
                    float3 c = cell + float3(i & 1, (i >> 1) & 1, i >> 2);
                    float chance = Hash(c * 7.0 + 3.0);
                    float3 to = q - (c + 0.5 + (float3(Hash(c), Hash(c + 9.0), Hash(c + 21.0)) - 0.5) * 0.5);
                    to -= n * dot(to, n);
                    float2 f = float2(dot(to, a), dot(to, b));
                    float r = length(f), turn = atan2(f.y, f.x) + chance * 6.3;
                    if (chance < 0.62)
                    {
                        float petal = 0.36 * (0.70 + 0.30 * abs(cos(turn * 2.5)));
                        all.x = max(all.x, smoothstep(petal + 0.02, petal - 0.02, r));
                        all.y = max(all.y, smoothstep(0.11, 0.08, r));
                    }
                    else all.z = max(all.z, smoothstep(0.03, -0.01, abs(f.x * cos(chance * 40.0) + f.y * sin(chance * 40.0)) - 0.13 * (1.0 - r * r / 0.18)) * step(r, 0.42));
                }
                return all;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), p = i.at, c = Pick(i.color.rgb), w = i.world;
                float kind = floor(i.made.x + 0.5), far = length(_WorldSpaceCameraPos - w), detail = saturate(1.3 - far / 16.0);
                Stuff s;
                s.smooth = i.made.y; s.metal = 0.0; s.open = i.color.a; s.glow = float3(0, 0, 0); s.thin = 0.0;
                float high = 0.0;

                if (kind < 0.5) c *= 0.88 + 0.22 * Fbm(p * 23.0); // plastic
                else if (kind < 1.5) // metal
                {
                    float worn = Fbm(p * 14.0), rust = smoothstep(0.62, 0.76, worn + (1.0 - s.open) * 0.18);
                    s.metal = 0.75 * (1.0 - rust);
                    s.smooth *= lerp(0.75 + 0.5 * Noise(p * float3(18.0, 190.0, 18.0)), 0.25, rust);
                    c = lerp(c, float3(0.22, 0.085, 0.030), rust * 0.85);
                }
                else if (kind < 2.5) // paint, faded by the sun, with dust on it and rust under it
                {
                    float a = Fbm(p * 6.0 + 3.0), chip = smoothstep(0.765, 0.80, Fbm(p * 19.0)), dust = smoothstep(0.35, 0.8, a) * saturate(n.y * 0.7 + 0.3);
                    c *= 0.86 + 0.26 * a;
                    c = lerp(c, float3(0.16, 0.075, 0.035), chip * 0.8);
                    c = lerp(c, float3(0.42, 0.25, 0.14), dust * 0.28);
                    s.smooth *= (1.0 - chip) * (1.0 - dust * 0.6);
                }
                else if (kind < 3.5 || (kind > 6.5 && kind < 7.5)) // wood and bark
                {
                    float3 q = i.made.z < 0.5 ? p.xyz : i.made.z < 1.5 ? p.yxz : p.zxy; // along the grain, and across
                    float grain = Noise(float3(q.x * 6.0, q.y * 90.0, q.z * 90.0) + Noise(p * 9.0) * 2.0), ring = Noise(float3(q.x * 1.6, q.y * 24.0, q.z * 24.0) + Noise(p * 3.0) * 1.5);
                    if (kind < 5.0) { c *= 0.66 + 0.36 * grain + 0.32 * ring; high = grain * 0.0010; }
                    else
                    {
                        float ridge = abs(Noise(float3(q.x * 5.0, q.y * 34.0, q.z * 34.0)) * 2.0 - 1.0);
                        c *= 0.50 + 0.75 * ridge + 0.2 * grain;
                        high = ridge * 0.010;
                    }
                    // It cracks from the middle, where people walk.
                    float mid = max(abs(p.x), max(abs(p.y), abs(p.z)));
                    float split = _Team.w * smoothstep(0.25 + 0.9 * _Team.w, 0.0, mid);
                    if (split > 0.0)
                    {
                        float line_ = abs(Noise(float3(q.x * 9.0, q.y * 30.0, q.z * 30.0) + 5.0) - 0.5) * 2.0;
                        float gap = smoothstep(0.20 * split + 0.02, 0.0, line_) * smoothstep(0.0, 0.2, split);
                        c = lerp(c, c * 0.12, gap);
                        c = lerp(c, float3(0.70, 0.48, 0.26), saturate(split * 0.55 - gap));
                        high -= gap * 0.004;
                    }
                }
                else if (kind < 4.5) // rubber, with dust on it
                {
                    float dust = smoothstep(0.35, 0.75, Fbm(p * 9.0)) * saturate(n.y * 0.5 + 0.5);
                    c = lerp(c, float3(0.30, 0.19, 0.11), dust * 0.5);
                    s.smooth *= 1.0 - dust * 0.8;
                }
                else if (kind < 5.5) // cloth
                {
                    float3 q = p * 480.0;
                    float weave = sin(q.x + q.z) * sin(q.y + q.z * 0.7);
                    c *= (0.86 + 0.28 * Fbm(p * 8.0)) * (1.0 + 0.14 * weave * detail);
                    high = weave * 0.0003;
                    s.thin = 0.10;
                }
                else if (kind < 6.5) s.thin = 0.14; // skin
                else if (kind < 8.5) // glass, dusty enough not to need seeing through
                {
                    float edge = 1.0 - saturate(dot(n, normalize(_WorldSpaceCameraPos - w)));
                    c *= 0.45 + 0.9 * edge + 0.25 * smoothstep(0.45, 0.7, Fbm(p * 12.0));
                    s.thin = 0.3;
                }
                else if (kind < 9.5) { s.glow = c * 2.2; c *= 0.4; } // lamps
                else if (kind < 10.5) { c *= 0.75 + 0.45 * Fbm(p * 14.0); high = Fbm(p * 9.0) * 0.01; } // stone
                else if (kind < 11.5) // sand: ripples, pebbles, and here and there a crack
                {
                    float a = Fbm(w * 0.7), b = Noise(w * 26.0);
                    float ripple = sin(w.z * 9.0 + Noise(w * 0.9) * 9.0 + w.x * 2.0) * 0.5 + 0.5;
                    c *= (0.80 + 0.36 * a) * (0.90 + 0.18 * b);
                    c = lerp(c, c * float3(0.80, 0.74, 0.70), smoothstep(0.45, 0.70, Fbm(w * 0.35 + 9.0)));
                    float3 cell = floor(w * 11.0);
                    float stone = step(0.972, Hash(float3(cell.x, 0.0, cell.z))) * smoothstep(0.48, 0.30, length(frac(w.xz * 11.0) - 0.5));
                    c = lerp(c, lerp(float3(0.30, 0.15, 0.09), float3(0.50, 0.33, 0.23), Hash(cell.zyx + 5.0)), stone * detail);
                    high = ripple * 0.004 + b * 0.003 + stone * 0.012;
                }
                else if (kind < 12.5) // plants
                {
                    c *= 0.78 + 0.4 * Fbm(p * 11.0);
                    s.thin = 0.18;
                }
                else if (kind < 13.5) // rust
                {
                    c *= lerp(float3(0.72, 0.66, 0.62), float3(1.35, 1.12, 0.95), smoothstep(0.32, 0.68, Fbm(p * 7.0))) * (0.8 + 0.4 * Noise(p * 61.0));
                    s.metal = 0.15;
                }
                else if (kind < 14.5) // the canyon's own rock: layer upon layer, with dark streaks where the rain ran down
                {
                    float bend = Noise(float3(w.x * 0.05, 1.0, w.z * 0.05)) * 3.2 + Noise(w * 0.45) * 0.35, y = w.y + bend;
                    float broad = Noise(float3(0.5, y * 0.42, 0.5)), thin_ = Noise(float3(3.5, y * 2.3, 0.5)), fine = lerp(0.5, Noise(float3(w.x * 0.6, y * 11.0, w.z * 0.6)), saturate(1.3 - far / 34.0));
                    float3 layer = lerp(float3(0.62, 0.36, 0.27), float3(1.12, 1.02, 0.96), smoothstep(0.25, 0.62, broad));
                    layer = lerp(layer, float3(1.30, 1.42, 1.50), smoothstep(0.70, 0.80, thin_) * 0.55);
                    float steep = saturate(1.35 - abs(n.y) * 1.6), a = Fbm(w * 1.3);
                    c *= lerp(float3(1, 1, 1), layer, 0.35 + 0.65 * steep) * (0.74 + 0.40 * a) * (0.86 + 0.24 * fine);
                    float streak = smoothstep(0.52, 0.80, Noise(float3(w.x * 1.7, w.y * 0.10, w.z * 1.7) + 3.0)) * steep;
                    c *= 1.0 - streak * 0.42;
                    c = lerp(c, float3(0.50, 0.28, 0.16), saturate(n.y * 1.6 - 0.75) * smoothstep(0.35, 0.65, a) * 0.6); // sand on the ledges
                    high = fine * 0.030 * steep + a * 0.06 + Noise(w * 9.0) * 0.012 * detail;
                }
                else if (kind < 15.5) // the river
                {
                    float2 run = float2(_GapSun.w * 1.1, 0.0);
                    float a = Fbm(float3(w.xz * float2(0.5, 1.1) + run, 1.0)), b = Fbm(float3(w.xz * float2(1.6, 3.0) + run * 2.2, 5.0));
                    high = a * 0.35 + b * 0.10;
                    c = lerp(c, float3(0.62, 0.66, 0.60), smoothstep(0.62, 0.74, b * 0.6 + a * 0.45) * 0.7);
                }
                else // what is the player's own colour. Red: how much of it, green: how bright
                {
                    float3 own = lerp(float3(0.70, 0.64, 0.52), Pick(_Team.rgb), i.color.r) * (0.35 + 1.3 * i.color.g);
                    if (kind < 16.5)
                    {
                        float3 f = Flowers(p, normalize(i.own));
                        own *= 0.80;
                        own = lerp(own, own * float3(0.35, 0.55, 0.45) + float3(0.0, 0.03, 0.01), f.z * 0.8);
                        own = lerp(own, float3(0.88, 0.80, 0.62), f.x);
                        own = lerp(own, float3(0.86, 0.42, 0.05), f.y);
                    }
                    c = own * (0.88 + 0.22 * Fbm(p * 9.0));
                    s.thin = 0.10;
                }
                n = lerp(n, Bumped(n, w, high), saturate(1.4 - far / (kind > 13.5 && kind < 15.5 ? 120.0 : 30.0)));

                s.color = min(c * Pick(_Tint.rgb), 0.95);
                s.normal = normalize(n);
                float rim = pow(1.0 - saturate(dot(s.normal, normalize(_WorldSpaceCameraPos - w))), 2.0);
                s.glow = s.glow * Pick(_Tint.rgb) + _Tint.w * (float3(1.0, 0.80, 0.34) * (0.08 + 0.9 * rim) + s.color * 0.8);
                return GapOut(GapHaze(GapLight(s, w, SHADOW_ATTENUATION(i)), w), 1.0);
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

            v2f vert(appdata v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
