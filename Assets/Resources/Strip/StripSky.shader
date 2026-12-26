// The end of the day, on a dome that goes along with every camera: half a sun at the end of the road, with rays that turn to the beat.
Shader "Arena/StripSky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Pass
        {
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Strip.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * 900, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.way);
                half3 c = Sky(d, i.pos.xy);
                float2 off = float2(d.x - SUN.x, d.y) * (d.z > 0 ? 1 : 9); float r = length(off);
                // Rays, a little further round with every beat.
                float beat = _StripBeat.x, step_ = floor(beat) + smoothstep(0, 0.35, frac(beat)), turn = atan2(off.x, off.y) / 6.2832 * 28 + step_ * 0.5;
                half ray = saturate((abs(frac(turn) - 0.5) - 0.25) * r * 240 + 0.5) * smoothstep(0.70, 0.20, r);
                c = lerp(c, saturate(c * 1.10 + half3(0.10, 0.12, 0.03)), ray);
                // Long flat clouds with a dark underside.
                float around = atan2(d.x, d.z), h = d.y;
                float a = Noise(float2(around * 3.1 + 4, h * 30)) * 0.65 + Noise(float2(around * 9.3, h * 74 + 9)) * 0.35, below = Noise(float2(around * 3.1 + 4, (h - 0.010) * 30)) * 0.65 + Noise(float2(around * 9.3, (h - 0.010) * 74 + 9)) * 0.35;
                float where_ = smoothstep(0.03, 0.09, h) * smoothstep(0.44, 0.20, h) * smoothstep(0.17, 0.27, r) * smoothstep(3.14, 2.5, abs(around)), px = max(fwidth(a), 1e-4);
                half cloud = saturate((a * where_ - 0.56) / px + 0.5), under = saturate((below * where_ - 0.56) / px + 0.5);
                half toward = saturate(d.z * 0.5 + 0.5);
                c = lerp(c, lerp(lerp(half3(0.36, 0.17, 0.52), half3(1.00, 0.62, 0.42), toward), lerp(half3(0.24, 0.11, 0.42), half3(0.78, 0.22, 0.44), toward), 1 - under), cloud);
                // The sun: a ring of white, and stripes towards the ground.
                float sun = 0.1250 + 0.0060 * _StripBeat.y, edge = max(fwidth(r), 1e-5), up = d.y / sun;
                half stripes = saturate((abs(frac(up * 7) - 0.5) - 0.10 - 0.42 * saturate(up)) / max(fwidth(up) * 7, 1e-4) + 0.5) * step(up, 0.75);
                half disc = saturate((sun - r) / edge + 0.5);
                c = lerp(c, half3(1.00, 0.98, 0.86), saturate((sun * 1.07 - r) / edge + 0.5));
                c = lerp(c, lerp(lerp(half3(1.00, 0.84, 0.20), half3(1.00, 0.95, 0.50), Dots(i.pos.xy, saturate(up * 1.4 - 0.4))), half3(1.00, 0.48, 0.16), stripes), disc);
                // Stars: four points each.
                float2 g = float2(around * 34, d.y * 40), cell = floor(g); float s = Hash(cell + 3);
                float2 f = frac(g) - 0.5 - (float2(Hash(cell + 11), Hash(cell + 27)) - 0.5) * 0.5; f.x *= length(d.xz);
                float star = (0.05 + 0.07 * s) * (0.75 + 0.25 * sin(_StripBeat.x * 3.1416 + s * 40)), shape = sqrt(abs(f.x)) + sqrt(abs(f.y));
                c = lerp(c, half3(1, 0.96, 0.80), step(0.84, s) * step(shape, sqrt(star)) * step(0.33, h) * (1 - cloud));
                return Print(c, 1);
            }
            ENDCG
        }
    }
}
