// The floor of the court: black glass. What it mirrors is drawn a second time below it, upside down, and shows through.
Shader "Arena/Neon Floor"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Neon.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            v2f vert(float4 v : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float3 p = i.world, eye = _WorldSpaceCameraPos - p;
                float far = length(eye), t = _NeonClock.x;
                eye /= far;
                float pixel = far * 0.0011 / max(eye.y, 0.12);
                half3 side = Side(p.z);
                half edge = 1 - saturate(eye.y), mirror = 0.10 + 0.62 * edge * edge * edge;

                // Tiles a metre wide, each cut into quarters by finer lines
                float2 big = abs(frac(p.xz + float2(0.2, 0)) - 0.5), small = abs(frac(p.xz * 4 + float2(0.8, 0)) - 0.5) / 4;
                float lineBig = 0.5 - max(big.x, big.y), lineSmall = 0.125 - max(small.x, small.y);
                half lines = Thin(lineBig, 0.012, pixel) * 0.55 + exp(-lineBig * 16) * 0.05, fine = Thin(lineSmall, 0.004, pixel) * 0.10;
                float tile = Hash(floor(p.xz + float2(0.2, 0)) + 40.5);

                // A pulse runs out from the middle to both ends, all the time
                half pulse = exp(-abs(frac(abs(p.z) / 8 - t * 0.16) - 0.5) * 9);
                half3 c = side * (lines * (0.65 + 1.0 * pulse) + fine) + side * (0.006 + 0.010 * tile);

                // The line in the middle, the frame, and a ring for each to stand in
                half hot = 1 + 0.6 * _NeonClock.w * (0.5 + 0.5 * sin(t * 9));
                c += half3(0.75, 0.95, 1) * (Thin(p.z, 0.035, pixel) * 2.2 + exp(-abs(p.z) * 7) * 0.16) * hot;
                float ends = abs(abs(p.z) - 7.55), sides = abs(abs(p.x) - 3.78), box = max(abs(p.x) - 3.78, abs(p.z) - 7.55);
                c += side * (Thin(box, 0.018, pixel) * 1.3 + exp(-abs(box) * 11) * 0.09) * hot;
                float home = length(p.xz - float2(0, p.z < 0 ? -5.0 : 5.0)), turn = atan2(p.x, abs(p.z) - 5.0) * 0.159155;
                c += side * (Thin(home - 1.35, 0.016, pixel) * 0.9 + Thin(home - 1.22, 0.035, pixel) * step(0.42, frac(turn * 12 + t * 0.05)) * 0.35);
                c += half3(0.7, 0.9, 1) * Thin(length(p.xz) - 1.0, 0.014, pixel) * 0.7;

                // Light from the balls and from the suits
                c += Lamps(p, float3(0, 1, 0)) * (0.10 + 0.55 * lines + 0.10 * tile);
                for (int k = 0; k < 2; k++)
                {
                    float2 to = p.xz - _NeonFolk[k].xz;
                    half3 own = k == 0 ? Pick(_NeonRed.rgb) : Pick(_NeonBlue.rgb);
                    c += own * _NeonFolk[k].w * exp(-dot(to, to) * 1.5) * (0.055 + 0.5 * lines);
                }

                // Where a ball came down, every quarter of a tile lights up as the wave gets there
                float2 mid = (floor(p.xz * 4 + float2(0.8, 0)) + 0.5 - float2(0.8, 0)) / 4;
                half inside = smoothstep(0.02, 0.05, lineSmall);
                c += Waves(p, float3(mid.x, 0, mid.y), 0.25 + 0.4 * (1 - inside));

                c += Outside(p, reflect(-eye, float3(0, 1, 0))) * mirror * 0.75;
                return Out(c, 1 - mirror * 0.9 - 0.16);
            }
            ENDCG
        }
    }
    Fallback Off
}
