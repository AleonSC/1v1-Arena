// Everything solid: land, wood, leaves, people, gold. _Kind says what it is made of (RainLook.cs has the list).
Shader "Arena/Rain Solid"
{
    Properties
    {
        _Kind ("Kind", Float) = 0
        _Tint ("Colour of the coat", Color) = (1, 1, 1, 1)
        _Sack ("How far open, how tall", Vector) = (1, 1, 0, 0)
        _SackAt ("Middle of its bottom", Vector) = (0, 0, 0, 0)
        _SackUp ("Which way its mouth is", Vector) = (0, 1, 0, 0)
        _Bend ("Sways this far at the top, from this height, to that", Vector) = (0, 0, 1, 0)
        _Glow ("Light of its own", Color) = (0, 0, 0, 0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Rainbow.cginc"

            #define GRASS 1
            #define ROCK 2
            #define WOOD 3
            #define LEAF 4
            #define CLOTH 5
            #define COAT 6
            #define SKIN 7
            #define PAINT 8
            #define GOLD 9
            #define IRON 10
            #define CLOUD 11
            #define GLOW 12
            #define BURLAP 13

            float _Kind;
            half4 _Tint, _Glow;
            float4 _Sack, _SackAt, _SackUp, _Bend;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 local : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 color : COLOR;
                half2 sun : TEXCOORD3; // how much of it there is, and whether it is behind a leaf
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = mul(unity_ObjectToWorld, v.vertex).xyz;
                half3 n = UnityObjectToWorldNormal(v.normal);
                o.local = v.vertex.xyz * length(float3(unity_ObjectToWorld[0][0], unity_ObjectToWorld[1][0], unity_ObjectToWorld[2][0])); // in metres, however the file was scaled
                float t = _RainSun.w;
                if (_Sack.w > 0.5)
                {
                    // The sack: its neck is drawn in, and it slumps as it empties. v says how high up a spot is.
                    float3 d = p - _SackAt.xyz, up = _SackUp.xyz;
                    float y = dot(d, up), h = v.uv.y;
                    float3 r = d - up * y;
                    float shut = 1 - _Sack.x, neck = lerp(1, 0.86, smoothstep(0.35, 0.66, h));
                    neck = lerp(neck, 0.50, smoothstep(0.66, 0.85, h)); neck = lerp(neck, 0.62, smoothstep(0.88, 1.05, h));
                    float wide = lerp(1, neck, saturate(shut)) * (1 + 0.20 * max(0, 1 - _Sack.y) * saturate(h * 4) * saturate(1.7 - h * 1.4));
                    p = _SackAt.xyz + up * (y * lerp(1, _Sack.y, saturate(h * 3))) + r * wide;
                }
                else if (_Kind > LEAF - 0.5 && _Kind < LEAF + 0.5 || _Kind > COAT - 0.5 && _Kind < COAT + 0.5 && _Sack.z > 0.5)
                {
                    // Leaves and flags: v says how loose a spot is.
                    float loose = v.uv.y, strong = 0.05 + 0.10 * _Sack.z;
                    float a = t * 1.7 + p.x * 0.7 + p.z * 0.55, b = t * (3.1 + 3 * _Sack.z) - p.x * 2.3 * (1 + _Sack.z) + p.y * 2.0;
                    p += loose * strong * float3(sin(a) + 0.45 * sin(b), 0.35 * sin(b + 1.1), 0.7 * cos(a * 1.3) + 1.2 * _Sack.z * sin(b));
                    p.x += loose * 0.16 * _RainWind.x * saturate((p.z - 146) / 3) * saturate((163 - p.z) / 3);
                }
                float up_ = saturate((p.y - _Bend.y) / max(_Bend.z - _Bend.y, 0.01));
                p.x += _Bend.x * up_ * up_;
                o.world = p;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.normal = n;
                o.color = half4(Pick(v.color.rgb), v.color.a);
                o.sun = half2(v.uv.x, 0);
                return o;
            }

            // Turns the normal the way a surface with these heights would.
            half3 Bump(half3 n, float3 p, float high)
            {
                float3 dx = ddx(p), dy = ddy(p);
                float3 a = cross(dy, n), b = cross(n, dx);
                float det = dot(dx, a);
                float3 g = sign(det) * (ddx(high) * a + ddy(high) * b);
                return normalize(abs(det) * n - g + 1e-9 * n);
            }

            half4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                half kind = floor(_Kind + 0.5);
                half3 base = i.color.rgb, n = normalize(i.normal) * (facing > 0 ? 1 : -1), view = normalize(_WorldSpaceCameraPos - i.world);
                half open = i.color.a, sun = i.sun.x, polish = 0, metal = 0, wrap = 0.12, through = 0;
                float far = length(_WorldSpaceCameraPos - i.world);
                Near(i.pos, far);
                half near = saturate(1.4 - far * 0.045); // fine grain would only flicker further off
                float3 p = i.local;

                if (kind == GRASS)
                {
                    float a = Noise(p.xy * 2.1 + p.z), b = Noise(p.xy * 17 + p.z * 5), c = Noise(p.xy * 46);
                    base *= 0.80 + 0.28 * a + near * (0.22 * b + 0.16 * c - 0.10);
                    base = lerp(base * half3(0.94, 0.90, 0.95), base * half3(1.06, 1.0, 0.66), saturate(a * 1.6 - 0.75));
                    n = Bump(n, i.world, near * 0.018 * b);
                    wrap = 0.25;
                }
                else if (kind == ROCK)
                {
                    float a = Noise3(p * 1.3), b = Noise3(p * float3(3.1, 3.1, 7)), c = Noise3(p * 15);
                    float seam = abs(frac(p.z * 0.85 + a * 0.55 + b * 0.10) - 0.5) * 2; // it lies in layers
                    base *= 0.62 + 0.32 * a + 0.24 * b + near * 0.14 * (c - 0.5);
                    base *= lerp(0.80, 1, smoothstep(0.0, 0.34, seam));
                    n = Bump(n, i.world, 0.07 * b + near * 0.014 * c + 0.035 * smoothstep(0.0, 0.4, seam));
                }
                else if (kind == WOOD)
                {
                    float a = Noise3(p * float3(5, 5, 2.4)), b = Noise3(p * float3(34, 9, 34));
                    base *= 0.82 + 0.26 * a + near * 0.24 * (b - 0.45);
                    n = Bump(n, i.world, near * 0.006 * b);
                    polish = 0.18;
                }
                else if (kind == LEAF) { wrap = 0.35; through = 0.55; base *= 0.86 + 0.3 * Noise3(p * 3); }
                else if (kind == CLOTH || kind == COAT)
                {
                    if (kind == COAT) base *= Lin(_Tint.rgb);
                    float2 w = sin(p.xy * 420) * sin(p.zz * 420);
                    base *= 0.93 + 0.12 * Noise3(p * 9) + near * near * 0.06 * w.x;
                    wrap = 0.22;
                }
                else if (kind == BURLAP)
                {
                    float a = atan2(p.y, p.x) * 46, weave = sin(a) * sin(p.z * 160);
                    base *= 0.86 + 0.24 * Noise3(p * 13) + near * 0.16 * weave;
                    n = Bump(n, i.world, near * 0.0016 * weave);
                    wrap = 0.2;
                }
                else if (kind == SKIN) { wrap = 0.38; polish = 0.25; }
                else if (kind == PAINT) { wrap = 0.18; polish = 0.62; }
                else if (kind == GOLD) { metal = 1; polish = 0.86; }
                else if (kind == IRON) { metal = 0.75; polish = 0.62; base *= 0.85 + 0.3 * Noise3(p * 11); }

                half below;
                half cast = Shaded(i.world, n, below);
                half3 s = _RainSun.xyz;
                half to = dot(n, s), lit = saturate((to + wrap) / (1 + wrap)) * sun * cast;
                half3 light = SUNLIGHT * lit + Around(n) * open * lerp(1, below, 0.6);
                light *= lerp(1, below, 0.35);

                if (kind == CLOUD)
                {
                    half soft = saturate(to * 0.5 + 0.5), rim = 1 - saturate(dot(n, view));
                    half puff = Noise3(i.world * 0.9) * 0.6 + Noise3(i.world * 2.6) * 0.4;
                    half3 c = lerp(half3(0.30, 0.37, 0.58), half3(0.80, 0.74, 0.69), smoothstep(0.12, 0.98, soft * (0.72 + 0.28 * open) + 0.16 * (puff - 0.5)));
                    c = lerp(c, half3(0.74, 0.73, 0.76), rim * rim * 0.45) * lerp(1, below, 0.55) * lerp(0.8, 1, cast);
                    return Out(Haze(c, i.world), 1);
                }
                if (kind == GLOW) return Out(Haze(base * (1.5 + 0.2 * sin(_RainSun.w * 3 + i.world.x * 5 + i.world.z * 3)) + 0.1, i.world), 1);

                half3 half_ = normalize(view + s);
                half away = 1 - saturate(dot(n, view)), fres = pow(away, 4);
                half shiny = exp2(2 + polish * 8), spec = pow(saturate(dot(n, half_)), shiny) * (shiny + 6) * 0.045 * sun * cast;
                half3 c = base * light * (1 - metal);
                c += base * through * SUNLIGHT * saturate(-to) * sun * cast * half3(0.9, 1.0, 0.35);
                if (kind == SKIN) c += base * half3(0.30, 0.07, 0.03) * saturate(1 - abs(to) * 2.2) * sun;
                half3 mirror = Sky(reflect(-view, n)) * lerp(0.35, 1, open);
                half3 f0 = lerp(half3(0.045, 0.045, 0.045), base * 1.25, metal);
                c += (f0 + (1 - f0) * fres * (metal > 0 ? 1 : 0.5) * polish) * mirror * (metal > 0 ? 1.0 : 0.35 * open);
                c += spec * SUNLIGHT * polish * lerp(half3(0.25, 0.25, 0.25), base * 1.3 + 0.08, metal);
                if (kind == GOLD)
                {
                    c += base * (0.28 * light + 0.06);
                    // Now and then a glint.
                    float3 cell = floor(i.world * 14);
                    float one = Hash3(cell);
                    c += step(0.965, one) * pow(saturate(sin(_RainSun.w * (1.5 + 3 * one) + one * 90)), 24) * near * half3(2.2, 1.9, 1.1) * open;
                }
                c += half3(0.36, 0.48, 0.66) * fres * 0.22 * open * (0.4 + 0.6 * saturate(n.y + 0.4)); // the sky from behind
                c += Lin(_Glow.rgb) * _Glow.a * (0.35 + 0.65 * away);
                return Out(Haze(c, i.world), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
