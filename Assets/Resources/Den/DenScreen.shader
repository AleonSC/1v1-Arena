// The glass of the TV, and of the arcade in the corner. Until someone picks a game it shows one playing by itself: two karts on
// a split screen. Everything on it is drawn here.
Shader "Arena/DenScreen"
{
    Properties
    {
        _Show ("What's on: 0 karts, 1 the menu's sunset, 2 the arcade's stars", Float) = 0
        [NoScaleOffset] _Menu ("The menu's sunset", 2D) = "black" {}
        _On ("How bright, how disturbed, how long ago its game began", Vector) = (1, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Den.cginc"

            float _Show;
            sampler2D _Menu;
            float4 _On;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float Noise(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            half Box(float2 p, float2 lo, float2 hi) { return step(lo.x, p.x) * step(p.x, hi.x) * step(lo.y, p.y) * step(p.y, hi.y); }

            // A kart from behind, 16 by 14 dots, its wheels on y = 0.
            half4 Kart(float2 p, half3 paint, float lean)
            {
                p.x += p.y * lean;
                half4 c = 0;
                half3 ink = half3(0.03, 0.03, 0.04);
                if (Box(float2(abs(p.x), p.y), float2(5, 0), float2(8, 5))) c = half4(ink, 1);
                if (Box(float2(abs(p.x), p.y), float2(0, 1), float2(5, 6))) c = half4(paint * (p.y > 4 ? 1.2 : 0.8), 1);
                if (Box(float2(abs(p.x), p.y), float2(0, 2), float2(3, 3))) c = half4(0.8, 0.75, 0.6, 1);
                if (length((p - float2(0, 9)) * float2(1, 1)) < 3.7) c = half4(p.y > 9 ? paint * 1.25 : p.y > 7.6 ? half3(0.9, 0.9, 0.85) : paint * 0.7, 1);
                return c;
            }

            // One half of the screen: 160 x 60 dots from the bottom left.
            half3 Race(float2 dots, int who, float t)
            {
                half3 red = half3(0.95, 0.10, 0.07), blue = half3(0.08, 0.28, 1);
                float drive = t * (7.0 + 0.3 * who) + who * 40;
                float bend = sin(drive * 0.09) + 0.6 * sin(drive * 0.053 + 1.3);
                const float horizon = 36;
                half3 c;
                if (dots.y >= horizon)
                {
                    float up = (dots.y - horizon) / (60 - horizon), way = dots.x + bend * 26 + drive * bend * 0.05;
                    c = lerp(half3(0.98, 0.52, 0.42), half3(0.22, 0.16, 0.55), up);
                    float sun = length(float2(dots.x - 80 + bend * 22, dots.y - horizon - 9));
                    if (sun < 9 && frac(dots.y * 0.25) > 0.25 * (1 - up * 2)) c = half3(1, 0.85, 0.35);
                    float hill = 4 + 3.5 * sin(way * 0.06) + 2 * sin(way * 0.17 + 2);
                    if (dots.y - horizon < floor(hill)) c = half3(0.18, 0.10, 0.36);
                }
                else
                {
                    float deep = 30 / (horizon - dots.y + 0.5), at = drive + deep * 3.2;
                    float mid = 80 + bend * deep * deep * 0.55, half_ = 92 / deep * 0.55;
                    float off = (dots.x - mid) / half_, band = step(0.5, frac(at * 0.25));
                    c = band ? half3(0.13, 0.55, 0.16) : half3(0.10, 0.44, 0.13);
                    if (abs(off) < 1.14) c = band ? half3(0.95, 0.94, 0.9) : half3(0.85, 0.12, 0.1);
                    if (abs(off) < 1) c = band ? half3(0.34, 0.33, 0.38) : half3(0.30, 0.29, 0.34);
                    if (abs(off) < 0.03 && band) c = half3(0.95, 0.9, 0.6);
                }
                // The other one, ahead or right behind; then your own.
                float lead = 2.2 + 1.5 * sin(t * 0.37), deep = 1.5 + lead;
                half4 k;
                if (who == (sin(t * 0.21) > 0 ? 1 : 0))
                {
                    k = Kart((dots - float2(80 + bend * deep * deep * 0.55 + sin(t * 0.9) * 40 / deep, horizon - 30 / deep)) * deep * 0.72, who ? red : blue, 0);
                    c = lerp(c, k.rgb, k.a);
                }
                float steer = sin(t * 0.8 + who * 2);
                k = Kart((dots - float2(80 + steer * 14, 5 + step(0.5, frac(t * 9)) )) * 0.72, who ? blue : red, cos(t * 0.8 + who * 2) * 0.16);
                c = lerp(c, k.rgb, k.a);
                // Laps, and how much boost is left.
                for (int i = 0; i < 3; i++) if (Box(dots, float2(6 + i * 7, 51), float2(11 + i * 7, 56))) c = i <= (int)fmod(drive / 90, 3) ? half3(1, 0.85, 0.2) : half3(0.12, 0.1, 0.2);
                if (Box(dots, float2(120, 51), float2(154, 55))) c = dots.x < 121 + 32 * frac(t * 0.23 + who * 0.4) ? (who ? blue : red) * 1.2 : half3(0.12, 0.1, 0.2);
                return c;
            }

            half3 Stars(float2 uv, float t)
            {
                half3 c = half3(0.01, 0.01, 0.05);
                for (int k = 0; k < 3; k++)
                {
                    float2 p = floor(float2(uv.x * 96, uv.y * 128 + t * (10 + k * 14)));
                    if (Noise(p + k * 17) > 0.992) c += half3(0.5, 0.7, 1) * (0.4 + 0.3 * k);
                }
                float2 at = floor(uv * float2(96, 128)) - float2(48 + 26 * sin(t * 0.9), 20);
                if (abs(at.x) < 5 - max(at.y, 0) && at.y > -4 && at.y < 6) c = half3(0.2, 1, 0.8);
                float2 foes = floor(uv * float2(96, 128)) - float2(6 * sin(t * 1.7), 84);
                float2 cell = fmod(foes + float2(96, 0), float2(16, 14));
                if (foes.y > 0 && foes.y < 40 && cell.x > 3 && cell.x < 12 && cell.y < 8 && Noise(float2(abs(cell.x - 7.5), cell.y) + 3) > 0.35) c = half3(1, 0.25, 0.6);
                if (abs(at.x) < 1 && fmod(at.y + t * 60, 50) < 5 && at.y > 6) c = half3(1, 1, 0.5);
                return c;
            }

            half3 Picture(float2 uv, float t)
            {
                float2 dots = floor(uv * float2(160, 120));
                int who = dots.y < 60 ? 1 : 0;
                half3 c = half3(0, 0, 0);
                if (_Show > 1.5) c = Stars(uv, t);
                else if (abs(dots.y - 59.5) >= 1) c = Race(float2(dots.x, dots.y - (who ? 0 : 60)), who, t);
                return c;
            }

            half4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv, off = uv - 0.5;
                uv = 0.5 + off * (1 + dot(off, off) * 0.09) * 1.02; // the picture bulges too
                float t = _Time.y + _On.z, row = floor(uv.y * 240);
                uv.x += _On.y * (Noise(float2(row, floor(t * 22))) - 0.5) * 0.12;
                half inside = step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1), menu = _Show > 1.5 ? 0 : saturate(_Show);
                half3 c = Lin(Picture(uv, t)), sunset = Lin(tex2D(_Menu, 0.5 + (uv - 0.5) * 0.94).rgb) * 0.62; // no brighter than it was painted
                c = lerp(c * inside, sunset, menu); // it fills the glass to the edge
                half3 snow = Noise(floor(uv * float2(320, 240)) + frac(t * 13.7) * 91);
                c = lerp(c, snow * 0.7, saturate(_On.y));
                // Lines, only from close up. The menu brings its own (GameManager.DenTv.cs), and two sets would clash.
                float wide = fwidth(uv.y * 240);
                c *= lerp(1, 0.72 + 0.42 * sin(uv.y * 240 * 6.2831853) * 0.5 + 0.21, saturate(1.4 - wide * 2) * (1 - menu));
                c *= (1.25 - dot(off, off) * 0.9) * (0.98 + 0.02 * sin(t * 97)) * _On.x;

                half3 view = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                half3 mirror = Around(i.world, reflect(-view, n), 1.5);
                c += mirror * ((0.03 + 0.5 * pow(1 - saturate(dot(n, view)), 5)) * (_Show > 0.5 && _Show < 1.5 ? 0.35 : 1)) + half3(0.002, 0.003, 0.003);
                return Out(c * 1.7, 1);
            }
            ENDCG
        }
    }
    Fallback "Unlit/Texture"
}
