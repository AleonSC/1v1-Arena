// The avenue of Hang Time: walls of windows, the wet street, signs, roofs, lamps and cars, in black and white.
// HangCity.cs writes the corners. Colour: the paint, alpha 1/255: lit by itself. uv0: metres along, metres up, kind, seed; uv1: style.
// Kinds: 0 a thing, 1 a wall with windows, 2 the street, 5 bare stone, 6 a neon sign.
Shader "Arena/Hang City"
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
            #include "Hang.cginc"
            #include "AutoLight.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 uv : TEXCOORD2;
                float4 more : TEXCOORD3;
                SHADOW_COORDS(4)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.uv = v.uv;
                o.more = v.more;
                TRANSFER_SHADOW(o)
                return o;
            }

            /// A window that shines in the wet street.
            float Shine(float2 u, float seed)
            {
                float2 q = u / float2(2.1, 3.9), c = floor(q), f = frac(q);
                return step(0.68, Hash2(c * 1.7 + seed)) * step(0.24, f.x) * step(f.x, 0.76) * step(0.2, f.y) * step(f.y, 0.8) * (0.45 + 0.55 * Hash2(c + 3.1));
            }

            float Facade(v2f i, float3 n, float3 v, float light, float dist)
            {
                const float2 size = float2(2.1, 3.9), low = float2(0.24, 0.2), high = float2(0.76, 0.8);
                float2 q = i.uv.xy / size, cell = floor(q), f = q - cell, soft = max(fwidth(q) * 0.7, 0.002);
                float2 a = smoothstep(low - soft, low + soft, f) * (1.0 - smoothstep(high - soft, high + soft, f));
                float glass = a.x * a.y, h = Hash2(cell + i.uv.w * 7.7), lit = step(0.62, Hash2(cell * 1.7 + i.uv.w));
                float blur = saturate(max(soft.x, soft.y) * 1.6 - 0.5); // too far away to tell them apart
                glass = lerp(glass, 0.31, blur);
                float pane = 0.05 + 0.14 * pow(1.0 - abs(dot(v, n)), 3.0), lamp = lit * step(0.18, h) * (0.42 + 0.58 * h);
                float blind = lerp(1.0, 0.72 + 0.28 * step(0.4, frac(f.y * 9.0)), step(h, 0.55) * step(dist, 60.0));
                pane += lamp * blind * (1.0 - 0.35 * smoothstep(0.2, 0.8, abs(f.x - 0.5) * 2.0));
                float stone = light * (0.86 + 0.2 * Cloud(i.uv.xy * float2(0.7, 0.16)));
                stone = lerp(stone, pane, glass);
                if (i.uv.y < 7.6 && i.world.y < 8.0) // shops
                {
                    float2 s = frac(i.uv.xy / float2(7.0, 7.6));
                    float open = step(0.35, Hash2(float2(floor(i.uv.x / 7.0), i.uv.w)));
                    stone = lerp(stone, 0.80 - 0.35 * abs(s.x - 0.5), step(0.08, s.x) * step(s.x, 0.92) * step(0.05, s.y) * step(s.y, 0.55) * open);
                }
                return stone;
            }

            float Wet(float3 w, float3 v, float dist)
            {
                float2 p = float2(w.x, fmod(abs(w.z), 512.0));
                float3 r = reflect(-v, normalize(float3((Noise(p * 3.0) - 0.5) * 0.10, 1.0, (Noise(p * 3.0 + 9.0) - 0.5) * 0.34)));
                float x = abs(w.x), road = step(x, 11.0), light = lerp(0.13, 0.045, road);
                float side = r.x < 0.0 ? -1.0 : 1.0, t = (side * 15.0 - w.x) / (abs(r.x) < 0.001 ? 0.001 * side : r.x);
                float3 hit = w + r * t;
                float n = floor(hit.z / 21.0), shine = 0.0;
                for (int k = -1; k < 2; k++) shine += Shine(float2(hit.z, max(hit.y + k * 1.6, 0.0)), Hash1(n + side * 7.0) * 99.0) / 3.0;
                shine += 0.7 * step(hit.y, 4.5) * step(0.3, Hash1(n * 3.0 + side));
                light += shine * 0.62 * exp(-t * 0.006) * lerp(0.55, 1.0, road) + 0.11 * pow(saturate(r.y), 2.0);
                light += 0.25 * road * step(x, 0.12) * step(frac(w.z / 8.0), 0.5);
                return light + step(0.975, Hash2(floor(p * 2.2) + floor(_HangNow.x * 9.0))) * 0.25 * step(dist, 60.0); // rain
            }

            float4 frag(v2f i) : SV_Target
            {
                i.uv.w = floor(i.uv.w * 32.0 + 0.5) / 32.0;
                float3 n = normalize(i.normal), v = _WorldSpaceCameraPos - i.world;
                float dist = length(v), kind = floor(i.uv.z + 0.5), paint = Grey(i.color.rgb), shadow = SHADOW_ATTENUATION(i);
                v /= dist;
                float moon = saturate(dot(n, _WorldSpaceLightPos0.xyz)) * shadow, lamps = exp(-i.world.y / 13.0), light;
                if (kind == 1.0) light = Facade(i, n, v, paint * (0.50 + moon * 1.05 + lamps * 0.40), dist);
                else if (kind == 2.0) light = Wet(i.world, v, dist);
                else if (kind == 6.0)
                {
                    if (i.more.x > 1.5) light = 0.95 - 0.5 * step(0.5, frac(i.uv.x * 1.2)); // over a door
                    else
                    {
                        float bars = max(step(abs(abs(i.uv.x - 0.85) - 0.62), 0.07), step(length(float2(i.uv.x - 0.85, (frac(i.uv.y / 2.2) - 0.5) * 2.2)) - 0.42, 0.0));
                        float tired = step(0.93, frac(i.uv.w * 3.7)) * step(0.55, Hash1(floor(_HangNow.x * 11.0) + i.uv.w)) * _HangNow.y; // one in a few has a loose wire
                        light = 0.06 + bars * 0.95 * (1.0 - 0.8 * tired);
                    }
                }
                else
                {
                    light = paint * (0.25 + moon * 0.95 + lamps * 0.45) + 0.10 * pow(1.0 - saturate(dot(n, v)), 3.0);
                    if (i.color.a * 255.0 > 0.5 && i.color.a * 255.0 < 1.5) light = 1.0;
                }
                light = Haze(light, i.world, dist);
                return HangOut(light.xxx, 1.0);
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
