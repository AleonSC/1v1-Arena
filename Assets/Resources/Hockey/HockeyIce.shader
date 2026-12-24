// The playing field: dark glass with glowing lines in it. Over the mirrored room and table (HockeyDeep, HockeyMirror) it puts
// its own colour, the lines, the light that everything on it throws, and marks where the table is about to do something.
Shader "Arena/HockeyIce"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry-18" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Hockey.cginc"

            float4 _HockeyGoals;        // where the middles of the red and the blue goal are, half their width, how much they glow
            float4 _HockeyPools[12];    // light on the ice: x, z, how wide, how wide the shade right under it is
            half4 _HockeyPoolColors[12];
            float4 _HockeyMarks[6];     // rings that announce something: x, z, radius, strength
            half4 _HockeyMarkColor;
            float4 _HockeyWarp;         // the black hole: strength; w: a wave running out from the middle after a goal (radius)
            float4 _HockeyWave;         // the wave's middle (x, z), radius, strength
            half4 _HockeyWaveColor;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                return o;
            }

            // A line of light: d = how far from its middle.
            half Line(float d, float wide, float soft, float halo)
            {
                d = abs(d);
                return smoothstep(wide + soft, wide - soft, d) + 0.2 * exp(-max(d - wide, 0) / halo);
            }

            half4 frag (v2f i) : SV_Target
            {
                float2 p = i.world.xz;
                // Round a black hole everything drawn in the ice is dragged along.
                float r0 = length(p);
                float turn = _HockeyWarp.x * 2.6 * exp(-r0 * 5.5), s, c0;
                sincos(turn, s, c0);
                float2 q = float2(p.x * c0 - p.y * s, p.x * s + p.y * c0) * (1 - _HockeyWarp.x * 0.35 * exp(-r0 * 6));

                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                float soft = max(fwidth(p.x), fwidth(p.y)) * 0.75 + 0.0002;
                half isRed = smoothstep(soft, -soft, q.y), away = saturate(abs(p.y) / HALF.y);
                half3 red = _HockeyPower.y * _HockeyRed.rgb, blue = _HockeyPower.z * _HockeyBlue.rgb, end = lerp(blue, red, isRed);
                float rail = max(ToRail(p), 0);

                half3 c = half3(0.0045, 0.006, 0.012) * (1 + _HockeyPower.w * 2);
                c += end * (0.016 + 0.075 * away * away);
                c += end * (0.30 * exp(-rail * 34) + 0.10 * exp(-rail * 9));

                // Air holes, until they're too small to see.
                float2 cell = (frac(p * 40) - 0.5) / 40;
                float hole = length(cell);
                half holes = smoothstep(0.0017 + soft, 0.0017 - soft, hole) * saturate(1.6 - soft * 900);
                c *= 1 - 0.85 * holes;

                float mark = Line(q.y, 0.0035, soft, 0.02) + Line(length(q) - 0.2, 0.0035, soft, 0.02) + Line(max(length(q) - 0.014, 0), 0.002, soft, 0.02);
                c += half3(0.75, 0.9, 1) * mark * 0.62 * (0.5 + 0.5 * _HockeyPower.x);
                float2 goal = float2(isRed > 0.5 ? _HockeyGoals.x : _HockeyGoals.y, isRed > 0.5 ? -HALF.y : HALF.y);
                float arc = Line(length(p - goal) - (_HockeyGoals.z + 0.14), 0.0035, soft, 0.02) + Line(abs(q.y) - 0.5, 0.0022, soft, 0.014);
                c += end * arc * 0.75;
                // The mouth of the goal.
                float2 mouth = float2(max(abs(p.x - goal.x) - _HockeyGoals.z, 0), p.y - goal.y);
                c += end * _HockeyGoals.w * (0.5 * exp(-length(mouth) * 26) + 0.25 * exp(-length(mouth) * 9));

                float shade = 1;
                for (int k = 0; k < 12; k++)
                {
                    float d = length(p - _HockeyPools[k].xy);
                    shade *= 1 - 0.72 * smoothstep(_HockeyPools[k].w * 1.35 + 0.0001, _HockeyPools[k].w * 0.7, d);
                    float f = d / max(_HockeyPools[k].z, 0.001);
                    c += _HockeyPoolColors[k].rgb * (exp(-f * f * 1.5) * 0.6 + 0.4 / (1 + f * f * f * f * 3));
                }

                for (int m = 0; m < 6; m++)
                {
                    if (_HockeyMarks[m].w <= 0) continue;
                    float2 to = p - _HockeyMarks[m].xy;
                    float d = length(to), a = atan2(to.y, to.x) / 6.2831853;
                    float dash = smoothstep(0.25, 0.32, abs(frac(a * 12 + _Time.y * 0.7) - 0.5) * 1.0 + 0.05);
                    float ring = Line(d - _HockeyMarks[m].z, 0.005, soft, 0.014) * dash + 0.16 * step(d, _HockeyMarks[m].z) * (0.35 + 0.65 * frac(1 - d / _HockeyMarks[m].z + _Time.y * 1.6));
                    c += Lin(_HockeyMarkColor.rgb) * ring * _HockeyMarks[m].w;
                }

                float wave = length(p - _HockeyWave.xy) - _HockeyWave.z;
                c += Lin(_HockeyWaveColor.rgb) * _HockeyWave.w * (exp(-wave * wave * 900) + 0.35 * exp(-abs(wave) * 9) * step(wave, 0));

                // How much of the mirrored room shows.
                half facing = saturate(view.y), mirror = (0.13 + 0.8 * pow(1 - facing, 3)) * (1 - 0.7 * holes) * (0.55 + 0.45 * shade);
                #ifdef UNITY_COLORSPACE_GAMMA
                mirror = pow(mirror, 0.4545);
                #endif
                return Out(Calm(c * shade), 1 - mirror);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
