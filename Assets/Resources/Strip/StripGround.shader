// The tarmac, with its lines and years of rubber, and the desert round it. All drawn from where on the ground it is.
Shader "Arena/StripGround"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Strip.cginc"

            static const float LANE = 2.7, PAVED = 7.6, FINISH = 402.3; // Art/Strip/base.py and StripLook.cs have the same

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            // A line from a to b, no sharper than a pixel is wide.
            half Between(float x, float a, float b, float px) { return saturate((x - a) / px + 0.5) * saturate((b - x) / px + 0.5); }

            half4 frag (v2f i) : SV_Target
            {
                float2 p = i.world.xz;
                float2 px = max(fwidth(p), 1e-4);
                float3 view = _WorldSpaceCameraPos - i.world;
                float far = length(view); view /= far;
                half3 n = normalize(i.normal); if (n.y < 0) n = -n;

                // How much of the finest grain can still be seen.
                half fine = saturate(1.4 - max(px.x, px.y * 0.6) * 26), mid = saturate(1.3 - max(px.x, px.y * 0.5) * 3.2);
                float grain = lerp(0.5, Noise(p * 41), fine), blotch = lerp(0.5, Noise(p * float2(2.3, 0.55)), mid), wide = Noise(p * float2(0.31, 0.071) + 7);
                float x = abs(p.x), lane = abs(x - LANE);

                // The desert.
                float ripple = lerp(0.5, Noise(p * float2(1.1, 3.1) + blotch * 2), mid);
                half3 sand = lerp(half3(0.150, 0.086, 0.052), half3(0.265, 0.165, 0.100), wide * 0.55 + ripple * 0.25 + grain * 0.2);
                sand *= 1 - 0.30 * Between(frac(x * 0.55 + wide) , 0.2, 0.5, max(px.x, 0.15)) * step(x, 17) * mid; // where people have driven
                float pebble = Noise(p * 9.0 + 3); sand *= 1 + (step(0.80, pebble) * 0.45 - step(pebble, 0.12) * 0.3) * mid * fine;

                // The road, and sand blown over its edge.
                half road = saturate((PAVED + 0.55 * (Noise(p * float2(1.7, 0.6) + 40) - 0.5) + 0.25 * (blotch - 0.5) - x) / max(px.x, 0.10) + 0.5);
                half dust = saturate((x - PAVED + 1.3) * 0.7) * (0.35 + 0.65 * wide);
                half3 tar = lerp(half3(0.040, 0.040, 0.046), half3(0.078, 0.076, 0.080), wide * 0.5 + blotch * 0.3 + grain * 0.2);
                tar *= 1 + (grain - 0.5) * 0.7 * fine;
                float crack = abs(Noise(p * float2(0.35, 0.8) + 90) - 0.5); tar *= 1 - 0.55 * saturate(1 - crack * 90 / (1 + 30 * px.x)) * mid;
                // Rubber, laid down by everyone who ever left here in a hurry.
                float groove = exp(-pow((abs(lane + 0.02 * sin(p.y * 0.4)) - 0.90) / 0.27, 2)), hurry = smoothstep(-16, -5, p.y) * (0.36 + 0.64 * exp(-max(p.y, 0) / 55)) * (1 - 0.6 * smoothstep(420, 520, p.y));
                half rubber = saturate(groove * hurry * (0.78 + 0.5 * blotch));
                tar = lerp(tar, half3(0.011, 0.011, 0.013), rubber * 0.88);
                tar = lerp(tar, sand * 0.8, dust * 0.6);
                // Paint.
                half worn = 0.62 + 0.38 * saturate(blotch * 1.4 + grain * 0.4), white = 0, yellow = 0;
                half open = step(-14, p.y) * step(p.y, FINISH + 60);
                white = max(white, Between(x, 5.42, 5.56, px.x));
                yellow = max(Between(x, 0.07, 0.17, px.x), 0) ;
                white = max(white, Between(p.y, -0.02, 0.24, px.y) * step(x, 5.5) * open);
                float2 square = floor(float2(p.x, p.y - FINISH) / 0.45);
                half chequer = Between(p.y, FINISH, FINISH + 1.8, px.y) * step(x, 5.5);
                half check = abs(frac((square.x + square.y) * 0.5) * 2 - 1) > 0.5 ? 1 : 0;
                check = lerp(0.5, check, saturate(1.5 - max(px.x, px.y) * 2.2));
                tar = lerp(tar, half3(0.60, 0.59, 0.56), white * worn * (1 - chequer) * (1 - rubber * 0.5));
                tar = lerp(tar, half3(0.62, 0.36, 0.05), yellow * worn * (1 - chequer));
                tar = lerp(tar, lerp(half3(0.012, 0.012, 0.014), half3(0.66, 0.65, 0.62), check), chequer * (0.75 + 0.25 * worn));
                half3 own = lerp(sand, tar, road);

                // Light: from the lamps, less under the cars.
                half3 light = LitAt(p, 0), glow = 0;
                for (int c = 0; c < 2; c++)
                {
                    float2 d = abs(p - (_StripCars[c].xy - float2(0, 2.3))) - float2(0.92, 2.15);
                    float out_ = length(max(d, 0)), in_ = min(max(d.x, d.y), 0);
                    light *= 1 - 0.86 * saturate(1 - out_ / 0.42) * saturate(0.55 - in_ * 2.2);
                    glow += _StripGlow[c].rgb * exp(-out_ * out_ * 7) * 0.55;
                }
                half3 col = own * (light + Moving(i.world, n) + glow * 4);

                // What it mirrors. Grazing, a road shines; the smoother the rubber the more.
                half3 bump = normalize(n + float3(Noise(p * 13) - 0.5, 0, Noise(p * 13 + 50) - 0.5) * 0.05 * mid);
                float3 r = reflect(-view, bump); r.y = abs(r.y);
                half fresnel = pow(1 - saturate(dot(n, view)), 5), sheen = road * (1 - dust * 0.8) * (0.55 + 0.75 * rubber + 0.35 * (blotch - 0.5)) + 0.05;
                col += (Sky(normalize(r + float3(0, 0.07, 0))) + SunGlow(r)) * fresnel * 0.42 * sheen;
                col += SODIUM * LampGlint(i.world, r, float2(0.035, 0.16)) * (0.10 + 0.9 * fresnel) * 1.5 * sheen;
                return Out(Calm(Air(col, i.world)), 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
