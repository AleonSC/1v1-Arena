// Everything in Wizard Duel that is light, fire or smoke. Scripts/Scenarios/Wizard/SpellGlow.cs builds the mesh, facing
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
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "ArenaArt.cginc"

            float _WizTime;

            // uv: xy where in the shape, -1..1. z: how bright. w: kind, plus a random number below 1
            // color: rgb, a: how old (fire, smoke), 0 to 1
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

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv.xy;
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
                    float2 q = p * 1.5 + seed * 61.0;
                    float n = ArtFbm3(q + float2(0.0, -_WizTime * 1.6)) * 0.7 + ArtNoise(q * 3.1 + float2(0.0, -_WizTime * 3.0)) * 0.3;
                    float heat = saturate(away * 1.5 + (n - 0.5) * 1.5 * (0.45 + i.color.a) - i.color.a * 1.05) * saturate(away * 5.0);
                    c = saturate(float3(2.6, 1.25, 0.42) * heat * heat * 1.6) * lerp(float3(1.0, 0.62, 0.4), float3(1.0, 1.0, 1.0), heat) * (0.6 + heat) * c;
                    light = 1.0; cover = saturate(heat * 1.4) * 0.45;
                }
                else if (kind < 6.5)                                                        // smoke, mist
                {
                    float2 q = p * 1.1 + seed * 61.0;
                    float n = ArtFbm3(q + float2(seed, _WizTime * 0.1));
                    cover = saturate(away * 1.3 + (n - 0.62) * 1.6) * saturate(away * 3.0) * saturate(i.uv.z) * (1.0 - i.color.a) * saturate(i.color.a * 8.0);
                    c *= 0.75 + n * 0.5;
                    return float4(c * cover, cover);
                }
                else                                                                        // a glint: four rays
                {
                    float2 a = abs(p);
                    light = saturate(1.0 - pow(pow(a.x, 0.5) + pow(a.y, 0.5), 2.0)) + pow(away, 6.0);
                }
                c *= light * i.uv.z;
                #ifndef UNITY_COLORSPACE_GAMMA
                c *= c * (c * 0.305306011 + 0.682171111) + 0.012522878;
                #endif
                // Light also hides a little of what's behind it. So where a lot of it piles up, like a bolt seen from its end, it
                // stays the colour it has instead of ending up white.
                float most = max(c.r, max(c.g, c.b));
                return float4(c, max(cover, most / (most + 1.1)));
            }
            ENDCG
        }
    }
    Fallback Off
}
