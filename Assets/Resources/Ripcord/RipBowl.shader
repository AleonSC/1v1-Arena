// The floor of the dish: painted steel, with the blades' shadows and reflections in it, and what runs over it when a beast
// stamps or stirs. All of it is worked out from where a spot is, so there is no picture to blur when the camera comes close.
Shader "Arena/Ripcord Bowl"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+5" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Rip.cginc"

            float4 _RipBlade[2];     // where, and how wide (0: it isn't there)
            float4 _RipColor[2];     // what it looks like from below, in linear light, and how brightly it shines on the floor
            float4 _RipWave[2];      // the ring of a stamp: x, z, how far it has got (0: none), how strong
            float4 _RipPool[2];      // a whirlpool: x, z, how strong, how far it has turned
            float4 _RipBeast[2];     // the colour of each one's beast, in linear light

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            // A painted line, as sharp as the picture allows.
            half Line(float x, float at, float half_, float px) { return smoothstep(half_ + px, half_ - px, abs(x - at)); }

            half4 frag(v2f i) : SV_Target
            {
                float2 p = i.world.xz;
                float r = length(p), turn = atan2(p.y, p.x), px = max(fwidth(r), 0.002);
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world), glow = 0;

                // Paint: a dark eye, a pale field cut by blades of a darker one, and a steel slope up to the wall.
                float bend = turn * (12 / 6.2831853) + r * 0.62, vane = abs(frac(bend) - 0.5) * 2, edge = max(fwidth(vane), 0.01);
                vane = min(vane, 1); edge = min(edge, 0.3);
                half3 field = lerp(half3(0.022, 0.034, 0.070), half3(0.046, 0.070, 0.130), smoothstep(0.5 - edge, 0.5 + edge, vane));
                half3 base = lerp(half3(0.016, 0.022, 0.042), field, smoothstep(1.05 - px, 1.05 + px, r));
                half slope = smoothstep(3.15 - px, 3.15 + px, r);
                base = lerp(base, half3(0.075, 0.090, 0.125), slope);
                half paint = Line(r, 1.05, 0.035, px) + Line(r, 3.15, 0.05, px) + Line(r, 2.18, 0.012, px) * 0.7;
                float star = cos(turn * 3 - 1.5707963) * 0.5 + 0.5; // points at the three gaps
                half eye = smoothstep(px * 1.5, -px * 1.5, r - (0.24 + 0.56 * pow(star, 5))) * (1 - smoothstep(0.13 + px, 0.13 - px, r));
                base = lerp(base, half3(0.55, 0.62, 0.74), saturate(paint * 0.85));
                base = lerp(base, half3(0.80, 0.42, 0.10), eye);
                // In front of the gaps the slope is striped.
                float gap = abs(frac((turn - 1.5707963) * (3 / 6.2831853) + 0.5) - 0.5) * 120; // degrees from the nearest
                half warn = smoothstep(16.6, 15.8, gap) * smoothstep(3.62 - px, 3.62 + px, r);
                float stripe = abs(frac((turn * 4.3 + r * 0.5) * 1.6) - 0.5) * 2, soft = min(max(fwidth(stripe), 0.02), 0.4);
                base = lerp(base, lerp(half3(0.02, 0.02, 0.03), half3(0.95, 0.38, 0.05), smoothstep(0.5 - soft, 0.5 + soft, min(stripe, 1))), warn);

                // Worn by a thousand fights: fine lines that run round.
                float wear = Noise(float2(turn * 9 + r * 2.5, r * 46)) * 0.6 + Noise(float2(turn * 23 - r * 7, r * 85)) * 0.4;
                half fine = smoothstep(0.045, 0.012, px);
                base *= 1 + (wear - 0.5) * 0.55 * fine;
                n = normalize(n + float3(cos(turn), 0, sin(turn)) * ((wear - 0.5) * 0.10 * fine));

                float3 lift = 0;
                half lit = 1;
                int k;
                for (k = 0; k < 2; k++)
                {
                    float4 w = _RipWave[k];
                    if (w.z > 0)
                    {
                        float d = length(p - w.xy), off = d - w.z, ring = exp(-off * off * 14) * w.w;
                        lift.xz += (p - w.xy) / max(d, 0.01) * (off * ring * 2.4);
                        glow += _RipBeast[k].rgb * (ring * 0.55 + exp(-off * off * 160) * w.w * 1.6);
                        glow += _RipBeast[k].rgb * (saturate(1 + off * 0.8) * step(off, 0) * 0.10 * w.w * (0.5 + 0.5 * Noise(p * 9)));
                    }
                    w = _RipPool[k];
                    if (w.z > 0)
                    {
                        float2 q = p - w.xy;
                        float d = length(q), a = atan2(q.y, q.x), near = smoothstep(3.4, 0.4, d) * w.z;
                        float arm = sin(a * 3 + log(max(d, 0.05)) * 5.5 + w.w), foam = smoothstep(0.35, 1, arm + (Noise(q * 5 + w.w * 0.3) - 0.5) * 0.9);
                        base = lerp(base, base * 0.35 + _RipBeast[k].rgb * 0.05, near);
                        glow += _RipBeast[k].rgb * (foam * near * 0.75);
                        lift.xz += q / max(d, 0.05) * (arm * 0.22 * near);
                    }
                }
                n = normalize(n + lift);

                // Shadows from the big lamp, and dark where a blade stands.
                float3 back = reflect(-view, n);
                half3 seen = 0;
                half hides = 0;
                for (k = 0; k < 2; k++)
                {
                    float4 b = _RipBlade[k];
                    if (b.w <= 0) continue;
                    float high = b.y + 0.3 - i.world.y;
                    float2 at = b.xz - KEY.xz / KEY.y * high;
                    lit *= 1 - 0.78 * smoothstep(b.w * 1.10 + high * 0.22, b.w * 0.72 - high * 0.1, length(p - at)) * saturate(1.6 - high * 0.45);
                    float under = length(p - b.xz);
                    lit *= 1 - 0.55 * smoothstep(b.w * 1.05, b.w * 0.2, under) * saturate(1 - (b.y - i.world.y + 0.1) * 0.8);
                    glow += _RipColor[k].rgb * (_RipColor[k].a * 0.35 * pow(saturate(1 - under / (b.w * 3.2)), 2)) * (0.4 + base * 4);
                    // Its reflection: where the way back meets the height of its rim.
                    if (back.y > 0.03 && high > 0)
                    {
                        float there = length(i.world.xz + back.xz * (high / back.y) - b.xz);
                        half in_ = smoothstep(b.w * 1.04, b.w * 0.86, there) * saturate(1.5 - high * 0.5);
                        seen += _RipColor[k].rgb * in_ * (0.55 + 0.45 * smoothstep(0.1, 0.9, there / b.w));
                        hides = max(hides, in_);
                    }
                }

                half away = 1 - saturate(dot(n, view)), f = away * away * away;
                half pool = Pool(i.world);
                half3 light = (KEYLIGHT * saturate(dot(n, KEY)) * lit + BACKLIGHT * 0.8 * saturate(dot(n, BACK)) * (0.5 + 0.5 * lit)) * _RipTime.z + Around(n) * (0.35 + 0.65 * _RipTime.z);
                half3 c = base * (light * pool + Lamps(i.world, n));
                half shine = lerp(0.075, 0.70, f) * (1 - warn * 0.4);
                c += (Room(back, 0.32 + 0.2 * (wear - 0.5)) * (1 - hides) * (0.55 + 0.45 * lit) + seen * 1.4) * shine;
                c += half3(0.10, 0.45, 0.95) * ((Line(r, 3.15, 0.018, px) + Line(r, 1.05, 0.012, px)) * (0.35 + 0.9 * _RipTime.y) * _RipTime.z);
                for (k = 0; k < LAMPS; k++) // sparks and beasts mirrored in the steel
                {
                    float3 to = _RipLampAt[k].xyz - i.world;
                    float far = length(to), near = saturate(1 - far * _RipLampAt[k].w);
                    c += _RipLamp[k].rgb * (near * pow(saturate(dot(back, to / max(far, 1e-3))), 26) * (0.12 + shine) * 1.4);
                }
                return Out(Stage(c) + glow, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
