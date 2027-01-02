// The wet street. What is upside down below it shines through, more where water stands and further away. On it two lanes of light: uv is metres
// across and along.
Shader "Arena/Sector Road"
{
    Properties { _Mine ("Colour of the lane one runs in", Vector) = (0.1, 0.94, 1, 0) _Theirs ("And of the other", Vector) = (1, 0.165, 0.427, 0) _At ("Where one is", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Sector.cginc"
            float4 _Mine, _Theirs;
            float _At;
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            v2f vert(appdata v) { v2f o; o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0)); o.uv = v.uv.xy; return o; }

            float3 Tube(float d, float3 c, float wide)
            {
                float core = 1.0 - smoothstep(0.018, 0.018 + wide, d), body = 1.0 - smoothstep(0.05, 0.05 + wide, d);
                return White * core * 0.6 + c * (body * 1.1 + 0.42 * exp(-d * 7.0) + 0.10 * exp(-d * 1.7));
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv;
                float far = length(i.world - _WorldSpaceCameraPos), wide = max(fwidth(p.x), 0.004);
                float graze = 1.0 - saturate((_WorldSpaceCameraPos.y - i.world.y) / max(far, 0.01));
                float water = smoothstep(0.42, 0.62, Cloud(p * float2(0.42, 0.2)));
                float dull = lerp(0.80, 0.50, water) - 0.18 * pow(graze, 3.0);
                float3 c = lerp(float3(0.045, 0.036, 0.105), float3(0.03, 0.025, 0.075), water) + 0.02 * Noise(p * 26.0) * (1.0 - water) * saturate(1.0 - far / 25.0);
                bool walk = p.x < -2.75 || p.x > 6.25;
                if (walk)
                {
                    float2 q = frac(p / float2(0.8, 1.2)), e = max(fwidth(p) / float2(0.8, 1.2), 0.01);
                    float gap = max(1.0 - smoothstep(0.02, 0.02 + e.x, q.x), 1.0 - smoothstep(0.02, 0.02 + e.y, q.y));
                    c = lerp(c + float3(0.03, 0.025, 0.06), c * 0.5, gap * saturate(1.0 - far / 30.0));
                }
                float3 light = 0;
                // Rings where drops fall
                [unroll] for (int k = 0; k < 2; k++)
                {
                    float2 g = p * 2.3 + k * 5.7, cell = floor(g);
                    float h = Hash2(cell + k * 31.0), t = frac(_SectorNow.x * (1.1 + h) + h * 7.0), d = length(frac(g) - 0.5 - (h - 0.5) * 0.4);
                    light += float3(0.35, 0.45, 0.65) * (1.0 - t) * smoothstep(0.05, 0.0, abs(d - t * 0.4)) * saturate(1.0 - far / 14.0) * step(Hash2(cell + floor(_SectorNow.x * (1.1 + h) + h * 7.0)), 0.55);
                }
                light += Tube(abs(abs(p.x) - 2.4), _Mine.rgb, wide) * (0.9 + 0.25 * _SectorNow.z);
                light += Tube(min(abs(p.x - 2.95), abs(p.x - 5.9)), _Theirs.rgb, wide);
                // Arrows along both lanes. On one's own a light runs ahead with the song
                for (int lane = 0; lane < 2; lane++)
                {
                    float mid = lane == 0 ? 0.0 : 4.425, half0 = lane == 0 ? 0.96 : 0.6, row = floor(p.y / 2.6), x = abs(p.x - mid);
                    float z = p.y - row * 2.6 - 0.3 - (half0 - x) * (0.6 / half0);
                    float e = max(fwidth(p.y), 0.01), on = (1.0 - smoothstep(half0 - wide, half0 + wide, x)) * smoothstep(-e, e, z) * (1.0 - smoothstep(0.32 - e, 0.32 + e, z));
                    float ahead = row * 2.6 - _At, hot = lane == 0 && ahead < 14.0 && ahead > -3.0 && frac(_SectorNow.y / 4.0 - row / 4.0) < 0.25 ? 1.0 : 0.0;
                    on *= saturate(1.0 - far / 60.0);
                    light += on * (lane == 0 ? lerp(_Mine.rgb * 0.26, Amber * (0.6 + 0.6 * _SectorNow.z), hot) : _Theirs.rgb * 0.24);
                }
                float alpha = lerp(dull, 1.0, 1.0 - exp(-pow(far / 150.0, 2.0)));
                return Shown(Haze(c, i.world) * alpha + light * exp(-far / 120.0), alpha);
            }
            ENDCG
        }
    }
}
