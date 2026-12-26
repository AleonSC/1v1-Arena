// The whole picture, put together as the first PlayStation would have: from large dots, with 32 shades each of red, green and blue
// and a pattern of four by four dots to hide how few that is. See MoonScreen.cs.
Shader "Moonshadow/Screen"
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
            float _Cell;     // how many pixels a dot is wide
            float4 _Look;    // saturation, dark corners, red and blue apart (in dots), sense of speed
            float4 _Shadows; // what dark parts are multiplied by

            /// The picture at the middle of a dot, as it goes on screen. Dots are counted from the middle, as in MoonSnap.
            float3 Dot(float2 d)
            {
                float2 size = _MainTex_TexelSize.zw;
                float3 c = tex2Dlod(_MainTex, float4((floor(size * 0.5 + (floor(d) + 0.5) * _Cell) + 0.5) / size, 0.0, 0.0)).rgb;
                #ifdef UNITY_COLORSPACE_GAMMA
                return saturate(c);
                #else
                return LinearToGammaSpace(saturate(c));
                #endif
            }

            static const float Pattern[16] = { -4.0, 0.0, -3.0, 1.0, 2.0, -2.0, 3.0, -1.0, -3.0, 1.0, -4.0, 0.0, 3.0, -1.0, 2.0, -2.0 };

            float4 frag(v2f_img i) : SV_Target
            {
                float2 size = _MainTex_TexelSize.zw, d = floor((i.uv - 0.5) * size / _Cell), at = (d + 0.5) * _Cell / (size * 0.5);
                float edge = dot(at, at);
                float3 c = Dot(d);
                if (_Look.w > 0.01)
                {
                    // Smeared outwards, more towards the edges
                    for (int k = 1; k < 4; k++) c += Dot(d * (1.0 - _Look.w * 0.05 * k * saturate(edge)));
                    c *= 0.25;
                }
                if (_Look.z > 0.01)
                {
                    float2 off = at * _Look.z;
                    c.r = Dot(d + off).r; c.b = Dot(d - off).b;
                }
                float grey = dot(c, float3(0.3, 0.59, 0.11));
                c = lerp(grey.xxx, c, _Look.x) * lerp(_Shadows.rgb, 1.0, saturate(grey * 2.0));
                c *= 1.0 - _Look.y * saturate(edge * 0.5) * saturate(edge * 0.5 + 0.35);
                int2 on = (int2)(d + 4096.0) % 4;
                c = floor(saturate(c) * 31.0 + Pattern[on.y * 4 + on.x] * 0.119 + 0.5) / 31.0;
                #ifdef UNITY_COLORSPACE_GAMMA
                return float4(saturate(c), 1.0);
                #else
                return float4(GammaToLinearSpace(saturate(c)), 1.0);
                #endif
            }
            ENDCG
        }
    }
}
