// Everything on the moon of Moon Race: two children's moon, of cardboard, kitchen foil and a bedsheet, lit by one lamp. What something is made of is
// in its corners' alpha: 0 matt, 1 cardboard, 2 foil, 3 tape, 4 the sheet, 5 a fairy light, 6 the blankets round it, 8 shiny plastic, 9 cotton wool.
// The models come from Art/Lunar/pack.py. The numbers are those of the picture they are modelled on, Mockups/MoonRace/set_card.py.
Shader "Arena/Lunar Card"
{
    Properties { _Own ("Its own colour", Vector) = (0, 0, 0, 0) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        CGINCLUDE
        #pragma target 3.5
        #include "UnityCG.cginc"
        struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
        ENDCG

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "AutoLight.cginc"

            float4 _Own;             // a colour of its own, and how much of it
            float4 _LunarLamp;       // where the light comes from; seconds
            float4 _LunarFire[2];    // each one's engine: where it is, and how hard it burns
            float4 _LunarDrop[2];    // straight below each lander: x and z, how wide, how clear
            float4 _LunarPad[2];     // the middle of each one's rings
            float4 _LunarHue[2];     // their colours, and how clear their rings are
            float4 _LunarHill;       // where a flag belongs, and how clear that is

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : TEXCOORD2;
                float3 at : TEXCOORD3;
                float3 face : TEXCOORD4;
                SHADOW_COORDS(5)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.at = v.vertex.xyz;
                o.face = v.normal;
                TRANSFER_SHADOW(o)
                return o;
            }

            float Any(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float3 Any3(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.xxy + p.yxx) * p.zyx); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Any(i), Any(i + float2(1, 0)), f.x), lerp(Any(i + float2(0, 1)), Any(i + float2(1, 1)), f.x), f.y);
            }

            /// Which way a crumpled piece of foil looks there: flat pieces, each its own way.
            float3 Crumpled(float3 p, float3 n)
            {
                p += 0.35 * float3(Noise(p.yz * 2.1), Noise(p.zx * 2.3), Noise(p.xy * 1.9));
                float3 c = floor(p), best = 0.0;
                float least = 9.0;
                for (int k = 0; k < 27; k++)
                {
                    float3 q = c + float3(k % 3, (k / 3) % 3, k / 9) - 1.0, a = Any3(q + 57.0);
                    float3 d = q + a - p;
                    float far = dot(d, d);
                    if (far < least) { least = far; best = Any3(q + 91.0); }
                }
                return normalize(n + (best - 0.5) * 1.15);
            }

            /// What a shiny thing would see there: a dark room with one lamp, a bright floor and a few fairy lights.
            float3 Room(float3 r)
            {
                float3 c = lerp(float3(0.030, 0.034, 0.060), float3(0.30, 0.27, 0.24), smoothstep(0.12, -0.35, r.y));
                float to = saturate(dot(r, _LunarLamp.xyz));
                c += float3(1.0, 0.80, 0.56) * (0.55 * pow(to, 5.0) + 3.4 * smoothstep(0.93, 0.98, to));
                c += float3(0.6, 0.72, 1.0) * 0.30 * pow(saturate(dot(r, float3(0.55, 0.45, -0.70))), 3.0);
                return c;
            }

            /// A line drawn by hand: chalk on cloth.
            float Chalk(float2 p, float off, float wide)
            {
                float shaky = (Noise(p * 0.9) - 0.5) * 0.22;
                return smoothstep(wide, wide * 0.55, abs(off + shaky)) * (0.45 + 0.75 * smoothstep(0.25, 0.6, Noise(p * 9.0)));
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), p = i.world, c = lerp(i.color.rgb, _Own.rgb, _Own.a), eye = normalize(_WorldSpaceCameraPos - p), face = normalize(i.face);
                float kind = floor(i.color.a * 255.0 + 0.5), away = length(_WorldSpaceCameraPos - p);
                float gloss = 0.0, soft = 0.0;
                c *= c; // from here on in light, not in paint
                float3 glow = 0.0;

                if (kind > 0.5 && kind < 1.5)
                {
                    // Cardboard: the waves inside show through, and it is never quite clean
                    float across = abs(face.y) > 0.7 ? i.at.x : dot(i.at.xz, float2(-face.z, face.x)), up = abs(face.y) > 0.7 ? i.at.z : i.at.y;
                    float w = across * 78.0, fine = saturate(1.25 - fwidth(w) * 0.55);
                    c *= 1.0 + 0.10 * fine * sin(w);
                    c *= 0.80 + 0.34 * Noise(float2(across, up) * 2.3 + 7.0);
                    c *= 0.93 + 0.14 * Noise(float2(across * 34.0, up * 11.0));
                    n = normalize(n + float3(-face.z, 0.0, face.x) * cos(w) * 0.10 * fine);
                }
                else if (kind > 1.5 && kind < 2.5)
                {
                    n = Crumpled(i.at * 4.6, n);
                    n = normalize(n + (Any3(floor(i.at * 23.0)) - 0.5) * 0.22 * saturate(1.0 - away / 30.0));
                    gloss = 0.88;
                }
                else if (kind > 2.5 && kind < 3.5) { c *= 0.90 + 0.16 * Noise(i.at.xy * 30.0 + i.at.z * 17.0); gloss = 0.10; }
                else if (kind > 3.5 && kind < 4.5)
                {
                    // The sheet: creases, and what is chalked onto it
                    float2 q = p.xz + 0.6 * float2(Noise(p.xz * 0.7), Noise(p.zx * 0.7 + 9.0));
                    float e = 0.06, near = saturate(1.3 - away / 55.0);
                    float2 slope = 0.0;
                    for (int k = 0; k < 3; k++)
                    {
                        float f = k == 0 ? 0.55 : k == 1 ? 1.7 : 5.3, high = k == 0 ? 0.42 : k == 1 ? 0.15 : 0.030;
                        float2 s = q * f + k * 13.7;
                        // Folds: sharp on top
                        float a = abs(Noise(s) - 0.5), b = abs(Noise(s + float2(e * f, 0)) - 0.5), d = abs(Noise(s + float2(0, e * f)) - 0.5);
                        slope += float2(b - a, d - a) / e * high * (k == 2 ? near : 1.0);
                    }
                    n = normalize(n + float3(slope.x, 0.0, slope.y) * 0.95);
                    c *= 0.86 + 0.26 * Noise(p.xz * 0.5);
                    c *= 0.94 + 0.12 * Noise(p.xz * 60.0) * near;
                    for (int m = 0; m < 2; m++)
                    {
                        float2 off = p.xz - _LunarPad[m].xy;
                        float far = length(off), rings = 0.0;
                        if (far < 10.0)
                        {
                            rings = max(Chalk(p.xz, far - 2.5, 0.14), max(Chalk(p.xz, far - 5.5, 0.12), Chalk(p.xz, far - 9.0, 0.10)));
                            rings = max(rings, step(far, 1.0) * max(Chalk(p.xz, off.x - off.y, 0.13), Chalk(p.xz, off.x + off.y, 0.13)));
                            rings = max(rings, 0.22 * step(far, 2.5) * Noise(p.xz * float2(3.0, 11.0)));
                        }
                        c = lerp(c, _LunarHue[m].rgb * _LunarHue[m].rgb * 1.05, saturate(rings) * _LunarHue[m].a);
                        // Straight below the lander
                        float below = length(p.xz - _LunarDrop[m].xy);
                        float spot = smoothstep(_LunarDrop[m].z, _LunarDrop[m].z * 0.9, below) * (0.35 + 0.65 * smoothstep(0.62, 0.80, below / max(_LunarDrop[m].z, 0.01)));
                        glow += float3(1.0, 0.86, 0.60) * 0.24 * spot * _LunarDrop[m].w;
                    }
                    float hill = length(p.xz - _LunarHill.xy), turn = atan2(p.z - _LunarHill.y, p.x - _LunarHill.x);
                    c = lerp(c, float3(0.90, 0.47, 0.03), _LunarHill.z * Chalk(p.xz, hill - 2.2, 0.12) * step(0.32, frac(turn * 2.5465)));
                }
                else if (kind > 4.5 && kind < 5.5)
                {
                    float own = Any(floor(p.xz * 0.7) + floor(p.y * 0.3));
                    glow = c * (3.0 + 1.6 * sin(_LunarLamp.w * (0.7 + own * 1.7) + own * 40.0));
                }
                else if (kind > 5.5 && kind < 6.5) c *= 0.30 + 0.55 * Noise(float2(atan2(p.z, p.x) * 46.0, p.y * 0.12));
                else if (kind > 7.5 && kind < 8.5) gloss = 0.07;
                else if (kind > 8.5) { c *= 0.90 + 0.16 * Noise(i.at.xz * 26.0 + i.at.y * 19.0); soft = 0.35; c *= 0.80; }

                // One lamp. It stands somewhere, so it doesn't light everything
                float3 lamp = _LunarLamp.xyz;
                float3 from = p - float3(0.0, 4.0, 0.0);
                float beam = smoothstep(72.0, 22.0, length(from - lamp * dot(from, lamp)));
                float faces = dot(n, lamp), lit = saturate((faces + soft) / (1.0 + soft)) * SHADOW_ATTENUATION(i) * (0.16 + 0.84 * beam);
                float3 light = float3(1.0, 0.79, 0.54) * 1.42 * lit;
                // What comes back from the walls and the floor
                light += lerp(float3(0.095, 0.080, 0.072), float3(0.085, 0.104, 0.170), 0.5 + 0.5 * n.y);
                light += float3(0.86, 0.84, 0.90) * 0.34 * saturate(dot(n, float3(0.55, 0.45, -0.70)) * 0.8 + 0.2);
                for (int f = 0; f < 2; f++)
                {
                    float3 to = _LunarFire[f].xyz - p;
                    float d2 = dot(to, to);
                    light += float3(1.0, 0.46, 0.14) * _LunarFire[f].w * 15.0 / (5.0 + d2) * saturate(0.25 + 0.75 * dot(n, to / sqrt(d2 + 0.01)));
                }
                float3 r = reflect(-eye, n);
                float edge = pow(1.0 - saturate(dot(n, eye)), 4.0);
                float3 shine = Room(r) * (0.35 + 0.65 * SHADOW_ATTENUATION(i));
                for (int g = 0; g < 2; g++) { float3 to = normalize(_LunarFire[g].xyz - p); shine += float3(1.0, 0.46, 0.14) * saturate(_LunarFire[g].w) * pow(saturate(dot(r, to)), 6.0); }
                float much = kind > 1.5 && kind < 2.5 ? gloss : saturate(gloss + edge * gloss * 5.0);
                float3 o = lerp(c * light, shine * lerp(1.0, c * 1.15, step(0.5, gloss)), much) + glow;

                // On film
                o = max(0.0, o * (1.0 + o * 0.06) / (1.0 + o * 0.42));
                o = LinearToGammaSpace(o);
                #ifndef UNITY_COLORSPACE_GAMMA
                o = GammaToLinearSpace(o);
                #endif
                return float4(o, 1.0);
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
