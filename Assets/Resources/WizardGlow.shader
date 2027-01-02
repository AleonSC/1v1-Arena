// Everything in Wizard Duel that is light, fire or smoke. Scripts/Scenarios/WizardDuel/SpellGlow.cs builds the mesh, facing
// the camera. Light adds to what's behind it, smoke covers it: both go
// through the same blend.
Shader "Arena/Wizard Glow"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+30" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Offset -1, -1

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "ArenaArt.cginc"
            #include "WizardSign.cginc"

            float _WizTime;

            // uv: xy where in the shape, -1..1. z: how bright. w: kind, plus a random number below 1
            // color: rgb, a: how old (fire, smoke), how much of it is drawn (circles), how silky (streams), 0 to 1
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            /// The colour of something that burns in the colour c: deep at the edges, c, and nearly white where it's hottest.
            float3 Burn(float3 c, float heat)
            {
                float3 deep = c * c * 0.55, hot = lerp(c, float3(1.0, 1.0, 1.0), 0.6) * 1.25;
                return lerp(lerp(deep, c * 1.12, smoothstep(0.05, 0.5, heat)), hot, smoothstep(0.62, 1.05, heat));
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv.xy, step_ = fwidth(p);
                float kind = floor(i.uv.w + 0.001), seed = saturate(i.uv.w - kind), d = length(p), away = saturate(1.0 - d);
                float3 c = i.color.rgb;
                float light = 0.0, cover = 0.0;
                if (kind < 0.5) light = away * away * (0.55 + 0.45 * away);                 // soft
                else if (kind < 1.5) { float soft = max(fwidth(d), 0.02); light = smoothstep(1.0, 1.0 - soft * 1.6, d) * (0.78 + 0.22 * away); }    // core
                else if (kind < 2.5) { float r = (d - 0.88) * 9.0; light = exp(-r * r) * saturate((1.0 - d) * 14.0); }                              // ring
                else if (kind < 3.5) light = p.x * p.x;                                     // flat, x from faint to full
                else if (kind < 4.5)                                                        // a candle's flame
                {
                    float up = p.y * 0.5 + 0.5, t = _WizTime * (5.0 + seed * 3.0) + seed * 40.0;
                    float x = p.x + (sin(t) * 0.12 + sin(t * 2.7 + 1.0) * 0.06) * up * up;
                    float wide = 0.50 * pow(saturate(up * 1.15), 0.55) * pow(saturate(1.0 - up), 0.75) * (0.95 + 0.08 * sin(t * 1.7));
                    float in_ = saturate(1.0 - abs(x) / max(wide, 0.001));
                    light = smoothstep(0.0, 0.5, in_) * smoothstep(0.0, 0.1, up);
                    c = lerp(c, float3(1.0, 0.93, 0.72), in_ * in_ * smoothstep(0.15, 0.4, up)) * (0.5 + 1.1 * in_);
                    c = lerp(float3(0.12, 0.22, 0.75), c, smoothstep(0.04, 0.26, up));
                }
                else if (kind < 5.5)                                                        // fire
                {
                    // Licks upward, eaten away from its edges as it gets older.
                    float2 q = p * 1.35 + seed * 61.0;
                    float2 bend = float2(ArtNoise(q * 1.4 + float2(0.0, -_WizTime * 1.3)), ArtNoise(q * 1.4 + float2(9.0, -_WizTime * 1.1))) - 0.5;
                    float n = ArtFbm3(q + bend * 0.9 + float2(0.0, -_WizTime * 1.6)) * 0.75 + ArtNoise(q * 3.3 + bend * 2.0 + float2(0.0, -_WizTime * 3.2)) * 0.25;
                    float heat = (away * 1.25 + (n - 0.5) * 2.3 - i.color.a * 1.1 - 0.06) * saturate(away * 3.5);
                    cover = smoothstep(0.0, 0.55, heat);
                    float fold = ArtFbm3(q * 1.9 - bend * 2.4 + float2(4.0, -_WizTime * 2.0));      // darker folds in it
                    heat *= lerp(0.45, 1.35, smoothstep(0.30, 0.72, fold));
                    c = Burn(c * float3(0.92, 0.80, 0.80), heat * (0.92 - 0.55 * i.color.a)) * cover; cover *= 0.96;
                    light = 1.0;
                }
                else if (kind < 6.5)                                                        // smoke, mist
                {
                    float2 q = p * 1.1 + seed * 61.0;
                    float n = ArtFbm3(q + float2(seed, _WizTime * 0.1));
                    cover = saturate(away * 1.3 + (n - 0.62) * 1.6) * saturate(away * 3.0) * saturate(i.uv.z) * (1.0 - i.color.a) * saturate(i.color.a * 8.0);
                    c *= 0.75 + n * 0.5;
                    return float4(c * cover, cover);
                }
                else if (kind < 7.5)                                                        // a glint: four rays
                {
                    float2 a = abs(p);
                    light = saturate(1.0 - pow(pow(a.x, 0.5) + pow(a.y, 0.5), 2.0)) + pow(away, 6.0);
                }
                else if (kind < 8.5)                                                        // a magic circle, seed: whose
                {
                    float2 m = MagicCircle(p, floor(seed * 16.0), i.color.a, _WizTime, max(length(step_) * 0.75, 0.0008));
                    c = lerp(c, float3(1.0, 1.0, 1.0), saturate(m.x) * 0.42) * m.x * 1.1 + c * m.y * 0.34;
                    light = 1.0;
                }
                else if (kind < 9.5)                                                        // one sign
                {
                    light = Sign(p * 1.35, floor(seed * 16.0), max(length(step_), 0.001));
                    c = lerp(c, float3(1.0, 1.0, 1.0), light * 0.4); light = light * 1.2 + away * away * 0.45;
                }
                else if (kind < 10.5)                                                       // a ball that burns
                {
                    float r = d * 1.45, high = sqrt(saturate(1.0 - r * r)), turn = _WizTime * 1.9;
                    float2 q = p * 1.45 / (0.55 + high * 0.6) * 1.7 + seed * 61.0;          // as if drawn on a ball
                    q = float2(q.x * cos(turn * 0.3) - q.y * sin(turn * 0.3), q.x * sin(turn * 0.3) + q.y * cos(turn * 0.3));
                    float2 bend = float2(ArtNoise(q * 1.1 + turn), ArtNoise(q * 1.1 + 31.0 - turn)) * 2.2;
                    float n = ArtFbm3(q + bend), vein = pow(saturate(1.0 - abs(n - 0.5) * 5.0), 3.0);
                    // Flares reach out past its edge.
                    float a = atan2(p.x, p.y), flare = ArtNoise(float2(a * 2.5465, turn * 2.4 + seed * 9.0)) * 0.6 + ArtNoise(float2(a * 5.0930 + 9.0, turn * 4.0)) * 0.4;
                    float skin = smoothstep(1.0, 0.86, r), heat = 0.30 + 0.55 * vein + 0.5 * high * n + 0.25 * i.color.a;
                    float out_ = saturate(1.0 - (r - 0.9) / (0.08 + 0.55 * flare * flare * 1.6)) * (1.0 - skin) * saturate(away * 6.0);
                    c = Burn(c, heat) * skin + Burn(c, 0.25 + out_ * 0.6) * out_ * out_;
                    cover = max(skin * 0.96, out_ * 0.5); light = 1.0;
                }
                else if (kind < 11.5)                                                       // a stream. x: across, y: 0 at its head, 1 at its end
                {
                    float y = p.y, x = p.x, run = _WizTime * 3.4 + seed * 50.0;
                    // Flames that tear off...
                    float n = ArtFbm3(float2(x * 1.3 + seed * 30.0, y * 4.0 - run)) * 0.7 + ArtNoise(float2(x * 3.5, y * 10.0 - run * 2.2)) * 0.3;
                    float heat = 1.18 - abs(x) * (0.75 + y * 0.5) - y * 1.05 + (n - 0.5) * (1.1 + y * 1.4);
                    heat *= saturate((1.0 - abs(x)) * 5.0) * saturate((1.0 - y) * 4.0);
                    float body = smoothstep(0.02, 0.35, heat);
                    // ...or silk: threads that wind round each other.
                    float silk = 0.0;
                    for (int k = 0; k < 4; k++)
                    {
                        float at = sin(y * (7.0 + k * 1.7) - run * (1.1 + 0.2 * k) + k * 1.9) * (0.25 + 0.16 * k) * (0.35 + y * 0.65);
                        silk += exp(-pow((x - at) * (13.0 - k), 2.0));
                    }
                    silk = (silk * 0.8 + 0.30 * saturate(1.0 - abs(x)) * saturate(1.0 - abs(x))) * (1.0 - y) * (1.0 - y) * saturate(y * 9.0 + 0.05);
                    float3 fire = Burn(c, heat) * body, thread = lerp(c, float3(1.0, 1.0, 1.0), saturate(silk - 0.5) * 0.6) * silk;
                    c = lerp(fire, thread, i.color.a); cover = body * 0.8 * (1.0 - i.color.a); light = 1.0;
                }
                else                                                                        // a snowflake, no two the same
                {
                    float a = (atan2(p.x, p.y)) / 6.2831853 * 6.0; a = (a - floor(a + 0.5)) / 6.0 * 6.2831853;
                    float2 q = float2(abs(sin(a)) * d, cos(a) * d);
                    float f = max(q.x, q.y - 0.92);
                    for (int k = 0; k < 3; k++) { float e = 0.25 + k * 0.22 + 0.1 * frac(seed * 7.0 * (k + 1)), g = 0.12 + 0.22 * frac(seed * 13.0 * (k + 1.5)); f = min(f, SignBar(q, float4(0.0, e, g, e + g * 0.7))); }
                    float px = length(step_);
                    light = smoothstep(0.055 + px, 0.055 - px * 0.5, f) * saturate(1.4 - px) + away * away * 0.3;
                }
                c *= light * i.uv.z;
                #ifndef UNITY_COLORSPACE_GAMMA
                c *= c * (c * 0.305306011 + 0.682171111) + 0.012522878;
                #endif
                // Light also hides what's behind it, the more the brighter it is. So where a lot of it piles up it stays the
                // colour it has instead of ending up white.
                float most = max(c.r, max(c.g, c.b));
                return float4(c, max(cover * saturate(i.uv.z), most / (most + lerp(0.85, 0.3, saturate(most)))));
            }
            ENDCG
        }
    }
    Fallback Off
}
