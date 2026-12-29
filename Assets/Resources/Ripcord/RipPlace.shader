// The ground they fight on, the cliffs round it, and what stands far off. It has no pictures: everything it is painted with is worked
// out here. A vertex colour says how open to the sky a spot is (r), and what it belongs to (g): see Art/Ripcord/places.py.
Shader "Arena/Ripcord Place"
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
            #include "Rip.cginc"
            #include "UnityLightingCommon.cginc"
            #include "AutoLight.cginc"

            #define K 0.7727 // how large it was drawn: see places.py

            float4 _RipWave[2]; // a stamp, whose ring runs over the floor: where (x, z), how far it has got, how strong
            float4 _RipPool[2]; // a whirl: where (x, z), how strong, how far it has turned
            float4 _RipOwn[2];  // what each beast shines with

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 color : COLOR; UNITY_SHADOW_COORDS(2) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                UNITY_TRANSFER_SHADOW(o, float2(0, 0))
                return o;
            }

            // Whether the marks of the ring go over a spot: two circles, six lines between them, and a small one in the middle. Worn off here and there.
            float Marks(float2 p, float worn)
            {
                float r = length(p), slope = max(fwidth(p.x), fwidth(p.y)) + 1e-4, turn = atan2(p.y, p.x) * 57.29578;
                float2 at = float2(abs(r - 3.25), abs(r - 6.41));
                float m = max(1 - Over(at.x, 0.070, slope), 1 - Over(at.y, 0.100, slope));
                m = max(m, 1 - Over(abs(r - 6.76), 0.031, slope));
                m = max(m, 1 - Over(abs(r - 0.89), 0.078, slope));
                float line_ = abs(frac((turn + 15) / 60) * 60 - 30) * r / 57.29578;
                m = max(m, (1 - Over(line_, 0.046, slope)) * step(3.25, r) * step(r, 6.41));
                return m * Over(worn, -0.42);
            }

            half3 Canyon(float3 p, half3 n, bool far, bool ground)
            {
                static const half3 BANDS[6] = { half3(0.784, 0.408, 0.235), half3(0.851, 0.514, 0.314), half3(0.706, 0.318, 0.184), half3(0.878, 0.604, 0.384), half3(0.761, 0.373, 0.220), half3(0.659, 0.290, 0.188) };
                float3 q = p / (far ? K * 5 : K);
                half3 side = 0, top = 0;
                half flat_ = smoothstep(0.52, 0.60, n.y);
                float h = (q.y * 0.95 + 0.35 * Noise(q / 2.6 + 3) + 0.10 * Noise(q / 0.6 + 17)) * 1.15, w = fwidth(h);
                if (flat_ < 1)
                {
                    float i = floor(h) + 600, f = h - floor(h);
                    int now = (int)fmod(i, 6), below = (int)fmod(i + 5, 6);
                    side = lerp(BANDS[below], BANDS[now] * lerp(0.80, 1, Over(f, 0.10, w)), Over(f, 0.0, w));
                    if (fmod(i, 3) < 0.5) side = lerp(side, half3(0.941, 0.753, 0.541), Over(f, 0.55, w) - Over(f, 0.62, w));
                }
                if (flat_ > 0)
                {
                    float2 g = q.xz;
                    float a = Noise(g / 2.3 + 5) + 0.4 * Noise(g / 0.7 + 6), b = Noise(g / 1.2 + 27) + 0.5 * Noise(g / 0.35 + 8);
                    top = lerp(half3(0.918, 0.706, 0.451), half3(0.957, 0.788, 0.541), Over(a, 0.28));
                    top = lerp(top, half3(0.863, 0.616, 0.361), Over(b, 0.62));
                    if (ground)
                    {
                        float worn = Noise(g / 0.9 + 9) + 0.5 * Noise(g / 0.28 + 10), c = Cracks((g + 0.25 * float2(Noise(g / 0.8 + 11), Noise(g / 0.8 + 52))) / 2.6) * 2.6;
                        top = lerp(half3(0.710, 0.455, 0.271), top, Over(c, 0.035 + 0.03 * worn));
                        top = lerp(top, half3(0.984, 0.902, 0.741), Marks(p.xz, worn));
                    }
                }
                return lerp(side, top, flat_);
            }

            // glows: where the marks shine.
            half3 Volcano(float3 p, half3 n, bool far, bool ground, out half glows)
            {
                float3 q = p / (far ? K * 4 : K);
                float a = Noise(q / 1.1 + 3) + 0.5 * Noise(q / 0.4 + 4);
                half3 side = lerp(half3(0.227, 0.192, 0.278), half3(0.290, 0.251, 0.345), Over(a, 0.25));
                half3 top = lerp(half3(0.345, 0.306, 0.439), lerp(half3(0.416, 0.376, 0.514), half3(0.490, 0.451, 0.588), Over(a, 0.30)), Over(a, -0.62));
                half flat_ = smoothstep(0.50, 0.60, n.y);
                glows = 0;
                if (ground && n.y > 0.9)
                {
                    float2 g = q.xz;
                    glows = Marks(p.xz, Noise(g / 0.9 + 9) + 0.5 * Noise(g / 0.28 + 10));
                    top = lerp(top, half3(1.0, 0.541, 0.227), glows);
                }
                return lerp(side, top, flat_);
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 p = i.world, eye = p - _WorldSpaceCameraPos;
                half3 n = normalize(i.normal);
                float z = length(eye) / K;
                half kind = i.color.g, open = i.color.r, key = KROCK, glows = 0;
                bool far = kind > 0.3, ground = kind < 0.1, cone = kind > 0.5 && kind < 0.7;
                UNITY_LIGHT_ATTENUATION(shadow, i, p);
                half lit = Lit(saturate(dot(n, _WorldSpaceLightPos0.xyz)) * shadow);
                half3 c, base;
                [branch] if (_RipTime.w < 0.5)
                {
                    base = Canyon(p, n, far, ground);
                    c = Toned(base, lit, open);
                    if (far) c = lerp(c, half3(0.725, 0.839, 0.918), min(1 - exp(-max(z - 30, 0) / 150), 0.80));
                }
                else
                {
                    base = Volcano(p, n, far, ground, glows);
                    c = Toned(base, lit, open);
                    // The lava lights them from below.
                    half low = exp(-max(p.y + 1.3, 0) * 1.55) * (1 - saturate(abs(n.y)));
                    c = Screen(c, half3(0.95, 0.30, 0.05) * (0.55 * smoothstep(0.16, 0.19, low) + 0.45 * smoothstep(0.46, 0.50, low)));
                    if (far)
                    {
                        half up = smoothstep(-0.02, 0.16, eye.y / (z * K));
                        c = lerp(c, lerp(half3(0.878, 0.322, 0.180), half3(0.353, 0.165, 0.416), up), min(1 - exp(-max(z - 24, 0) / 190), 0.72));
                    }
                    if (cone) // streams of lava run down it
                    {
                        float3 q = p / K;
                        float turn = atan2(q.z - 420, q.x - 14), run = abs(frac(turn * 5.2 + 0.25 * sin(q.y * 0.13) + 0.12 * sin(q.y * 0.4)) - 0.5), wide = 0.015 + 0.055 * saturate(q.y / 39);
                        half hot = 1 - Over(run, wide);
                        c = lerp(c, half3(1, 0.690, 0.231), hot);
                        c = lerp(c, half3(1, 0.816, 0.439), Over(q.y, 36.5));
                    }
                    c = lerp(c, half3(1.0, 0.541, 0.227) * (0.94 + 0.06 * sin(_RipTime.x * 2.3)), glows);
                }
                if (!far)
                {
                    c = Lamps(c, base, p, n);
                    [unroll] for (int k = 0; k < 2; k++)
                    {
                        float2 to = p.xz - _RipWave[k].xy;
                        float r = length(to), off = _RipWave[k].z - r;
                        // The ring of a stamp: a bright edge, and cracks that close again behind it.
                        half ring = step(0, off) * (1 - Over(off, 0.30)) + step(0, off) * (1 - Over(off, 2.2)) * (1 - Over(Cracks(p.xz * 1.15 + k * 7), 0.05 + 0.10 * saturate(1 - off / 2.2)));
                        c = lerp(c, lerp(_RipOwn[k].rgb, half3(1, 1, 1), 0.45), saturate(ring) * step(0.01, _RipWave[k].w) * smoothstep(0.5, 0.7, n.y));
                        // A whirl: arms that wind inwards.
                        float2 at = p.xz - _RipPool[k].xy;
                        float out_ = length(at), arm = frac((atan2(at.y, at.x) + out_ * 1.15 + _RipPool[k].w) * (3 / 6.2831853)), reach = _RipPool[k].z * 5.2;
                        half drawn = (1 - Over(out_, reach)) * smoothstep(0.5, 0.7, n.y), thick = 0.42 * saturate(1 - out_ / max(reach, 0.01));
                        c = lerp(c, lerp(c, _RipOwn[k].rgb, 0.45), drawn * (1 - Over(abs(arm - 0.5), thick + 0.08, fwidth(out_) * 0.6)));
                        c = lerp(c, lerp(_RipOwn[k].rgb, half3(1, 1, 1), 0.55), drawn * (1 - Over(abs(arm - 0.5), thick * 0.4, fwidth(out_) * 0.6)));
                    }
                }
                key = far ? KFAR : ground ? KFLOOR : KROCK;
                return Out(c, glows > 0.5 ? KSHINE : key);
            }
            ENDCG
        }
        UsePass "Arena/Ripcord Solid/SHADOW"
    }
    Fallback Off
}
