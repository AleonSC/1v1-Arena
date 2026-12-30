// Prints what BeachPoster has painted: puts the evening sky behind it, a sun in rings with rays round it, and all of that onto rough paper. The
// numbers are those of the picture it is modelled on, Mockups/BeachWater/finish.py.
Shader "Arena/Beach Page"
{
    Properties { _MainTex ("", 2D) = "white" {} _Grain ("", 2D) = "gray" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            sampler2D _Grain;
            float4 _MainTex_TexelSize;
            float4 _Page; // the film's height / 2160; how many of its dots go into one of the screen's; seconds; 1: colours are linear
            float4 _Sky;  // where the horizon is, and the sun; the picture's shape

            float3 Hex(float r, float g, float b) { return float3(r, g, b) / 255.0; }

            float3 Heaven(float2 uv)
            {
                float down = 1.0 - uv.y;
                float3 c = lerp(Hex(0xf2, 0xa6, 0x5a), Hex(0xfb, 0xd8, 0x91), smoothstep(0.0, 0.16, down));
                float2 off = float2((uv.x - _Sky.y) * _Sky.z, uv.y - _Sky.x);
                float r = length(off);
                if (r < 0.42) c = Hex(0xf6, 0xb5, 0x66);
                if (r < 0.30) c = Hex(0xf9, 0xc6, 0x79);
                if (r < 0.20) c = Hex(0xfd, 0xe3, 0xa4);
                if (r < 0.105) c = Hex(0xff, 0xf6, 0xd8);
                float ray = frac(atan2(off.y, off.x) * 14.0 / 3.14159265 + _Page.z * 0.02);
                if (ray < 0.5 && r > 0.42) c *= 0.955;
                return c;
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 dot_ = _MainTex_TexelSize.xy, px = i.uv * _MainTex_TexelSize.zw / _Page.x; // as if the film were 2160 high
                float3 f = 0.0;
                for (int k = 0; k < 4; k++)
                {
                    float2 uv = i.uv + (float2(k % 2, k / 2) - 0.5) * 0.5 * _Page.y * dot_;
                    float4 t = tex2Dlod(_MainTex, float4(uv, 0, 0));
                    f += lerp(Heaven(uv), t.rgb, t.a) * 0.25;
                }
                // Paper
                float4 g = tex2Dlod(_Grain, float4(px / 2.0 / 256.0, 0, 0)), h = tex2Dlod(_Grain, float4(px / 9.0 / 256.0 + 0.31, 0, 0));
                f *= 1.0 + 0.024 * (g.r - 0.5) * 6.0;
                f *= 1.0 - 0.045 * step(0.55, h.a) - 0.02 * step(0.5, h.b);
                f = saturate(f);
                if (_Page.w > 0.5) f = pow(f, 2.2);
                return float4(f, 1.0);
            }
            ENDCG
        }
    }
}
