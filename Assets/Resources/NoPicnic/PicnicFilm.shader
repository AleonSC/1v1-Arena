// Makes a page out of a storybook of the picture: the outlines tremble, paint gathers along them, a pencil follows wherever something ends (found in the
// depth of the picture), and round it all is the edge of the paper.
Shader "Arena/Picnic Film"
{
    Properties { _MainTex ("Picture", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float Far(float2 u)
            {
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0.0) u.y = 1.0 - u.y;
                #endif
                return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, u));
            }
            /// Where something ends, and something else goes on behind it.
            float Edge(float2 u, float2 d)
            {
                float m = Far(u) * 2.0;
                return smoothstep(0.07, 0.2, abs(Far(u + float2(d.x, 0)) + Far(u - float2(d.x, 0)) - m) + abs(Far(u + float2(0, d.y)) + Far(u - float2(0, d.y)) - m));
            }
            float3 Seen(float2 u) { return tex2Dlod(_MainTex, float4(u, 0, 0)).rgb; }
            /// Where one colour turns into another.
            float Turn(float2 u, float2 d) { return length(Seen(u + d) - Seen(u - d)) + length(Seen(u + float2(d.x, -d.y)) - Seen(u - float2(d.x, -d.y))); }

            float3 Tone(float3 c)
            {
                c *= 1.7667;
                c = float3(dot(c, float3(0.59719, 0.35458, 0.04823)), dot(c, float3(0.07600, 0.90834, 0.01566)), dot(c, float3(0.02840, 0.13383, 0.83777)));
                c = (c * (c + 0.0245786) - 0.000090537) / (c * (0.983729 * c + 0.4329510) + 0.238081);
                return saturate(float3(dot(c, float3(1.60475, -0.53108, -0.07367)), dot(c, float3(-0.10208, 1.10813, -0.00605)), dot(c, float3(-0.00327, -0.07276, 1.07602))));
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 size = abs(_MainTex_TexelSize.zw);
                float w = size.y / 900.0;
                float2 one = w / size, px = i.uv / one;
                float2 u = i.uv + (float2(Noise(px * 0.035), Noise(px * 0.035 + 40.0)) - 0.5) * 2.6 * one + (float2(Noise(px * 0.2), Noise(px * 0.2 + 9.0)) - 0.5) * 1.3 * one;
                float3 c = Seen(u) * (1.0 - 0.22 * saturate(Turn(u, 2.6 * one)));
                float pen = max(Edge(u, 1.1 * one), smoothstep(0.5, 1.3, Turn(u, 0.8 * one)) * 0.7) * (0.55 + 0.45 * Noise(px * 0.09));
                c = pow(max(c, 0.0), 1.16) * 1.02;
                c = lerp(c, float3(0.05, 0.03, 0.025), pen * 0.85);
                float grain = Noise(px * 0.75) * 0.6 + Noise(px * 0.31) * 0.4;
                c *= 0.9 + 0.17 * grain;
                float2 v = abs(i.uv - 0.5) * 2.0;
                float off = smoothstep(0.985, 1.05, max(v.x * 0.985, v.y) + 0.1 * (Noise(px * 0.016) - 0.5) + 0.05 * (Noise(px * 0.07) - 0.5));
                c = lerp(c, float3(0.93, 0.87, 0.73) * (0.95 + 0.08 * grain), off);
                c = LinearToGammaSpace(Tone(c));
                // Everything before this is light as it is. What the screen wants depends on the project.
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
