// Paints and inks what RobbersInk has written down: flat gouache, one step of shade, violet where you can't see, and a line of ink that never
// quite sits on its colour. The numbers are those of the picture it's modelled on, Art/RobbersAndRobbers/source/caper.py.
Shader "Arena/Robbers Page"
{
    Properties { _MainTex ("", 2D) = "white" {} _Table ("", 2D) = "white" {} _Grain ("", 2D) = "gray" {} _Lines ("", 2D) = "black" {} }
    CGINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    sampler2D _Table;
    sampler2D _Grain;
    sampler2D _Lines;
    float4 _MainTex_TexelSize;
    float4 _Page; // the film's height / 2160; how many of its dots go into one of the screen's; seconds; 1: colours are linear

    float3 Hex(float r, float g, float b) { return float3(r, g, b) / 255.0; }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // where ink goes: red a line, green one round somebody
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float4 a = tex2Dlod(_MainTex, float4(i.uv, 0, 0));
                float2 out_ = 0.0;
                for (int k = 0; k < 2; k++)
                {
                    float4 b = tex2Dlod(_MainTex, float4(i.uv - (k == 0 ? float2(_MainTex_TexelSize.x, 0) : float2(0, _MainTex_TexelSize.y)), 0, 0));
                    float ia = floor(a.g / 4.0), ib = floor(b.g / 4.0);
                    if (ia == 0.0 || ib == 0.0) continue; // marks have no line round them
                    bool other = ia != ib, folk = fmod(a.r, 4.0) > 2.5 || fmod(b.r, 4.0) > 2.5;
                    // One colour ends (its second one is the same), or it bends sharply
                    if (other || dot(a.ba - b.ba, a.ba - b.ba) > 0.55) out_.x = 1.0;
                    if (other && folk && (fmod(a.r, 4.0) > 2.5) != (fmod(b.r, 4.0) > 2.5)) out_.y = 1.0;
                }
                return float4(out_, 0, 1);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            float3 Paint(float4 t, out float state)
            {
                state = fmod(t.r, 4.0);
                float shade = fmod(floor(t.r / 4.0), 2.0), lit = fmod(floor(t.r / 8.0), 2.0), whose = fmod(t.g, 4.0);
                float4 own = tex2Dlod(_Table, float4((floor(t.r / 16.0) + 0.5) / 128.0, 0.5, 0, 0));
                float3 f = own.rgb;
                float lum = dot(f, float3(0.3, 0.55, 0.15));
                if (state < 0.5) { f = lum > 0.72 ? Hex(0x6a, 0x4a, 0x86) : lum > 0.45 ? Hex(0x4c, 0x32, 0x68) : Hex(0x3c, 0x26, 0x56); f *= 1.0 - 0.16 * shade; }
                else if (state > 1.5 && state < 2.5) f *= 1.0 - 0.26 * shade;
                else if (shade > 0.5) f = f * 0.70 + Hex(0x5a, 0x2a, 0x6a) * 0.12;
                if (lit > 0.5)
                {
                    float k = own.a * (whose > 1.5 ? 0.45 : 1.0);
                    float3 hot = whose > 1.5 ? Hex(0xff, 0xf0, 0xb0) : whose > 0.5 ? Hex(0xff, 0x8a, 0x3c) : Hex(0xff, 0xe1, 0x4d);
                    f = f * (1.0 - 0.92 * k) + hot * k * (1.0 - 0.16 * shade);
                }
                return f;
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 dot_ = _MainTex_TexelSize.xy, px = i.uv * _MainTex_TexelSize.zw / _Page.x; // as if the film were 2160 high
                float size = _Page.x;
                // Neither colour nor line is quite where it should be
                float2 off = (tex2Dlod(_Grain, float4(px / 26.0 / 256.0, 0, 0)).rg - 0.5) * 7.0, off2 = (tex2Dlod(_Grain, float4(px / 20.0 / 256.0 + 0.37, 0, 0)).rg - 0.5) * 9.0;

                float3 f = 0.0; float state = 0.0, unseen = 0.0, outside = 0.0, step_ = _Page.y * 0.25;
                for (int k = 0; k < 4; k++)
                {
                    float2 uv = i.uv + (off * size + (float2(k % 2, k / 2) - 0.5) * 2.0 * step_) * dot_;
                    f += Paint(tex2Dlod(_MainTex, float4((floor(uv / dot_) + 0.5) * dot_, 0, 0)), state) * 0.25;
                    unseen += state < 0.5 ? 0.25 : 0.0; outside += state > 1.5 && state < 2.5 ? 0.25 : 0.0;
                }

                // Gouache: streaks of a brush, and speckles
                float4 g = tex2Dlod(_Grain, float4(px / 256.0, 0, 0));
                float streak = (g.b - 0.5) * 6.0, speck = (g.a - 0.5) * 6.0;
                f *= 1.0 + 0.028 * streak + 0.02 * speck;
                f = lerp(f, Hex(0xf7, 0xe9, 0xc6), 0.4 * step(2.75, speck + 0.5 * streak));

                // Ink
                float2 line_ = 0.0, at = i.uv + (off2 + float2(-1.8, -1.4)) * size * dot_;
                for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++)
                {
                    float2 e = tex2Dlod(_Lines, float4(at + float2(x, y) * size * dot_, 0, 0)).rg;
                    float r = x * x + y * y;
                    line_ += e * float2(exp(-r / 1.2) * 0.265, exp(-r / 4.4) * 0.074);
                }
                float ink = max(smoothstep(0.17, 0.36, line_.x), smoothstep(0.10, 0.17, line_.y));
                ink *= 1.0 - 0.3 * step(2.2, (tex2Dlod(_Grain, float4(px / 3.0 / 256.0, 0, 0)).g - 0.5) * 6.0); // the brush runs dry
                float3 dark = lerp(Hex(0x1b, 0x12, 0x30), Hex(0x0f, 0x2a, 0x33), outside);
                f = lerp(f, lerp(dark, Hex(0xa9, 0x8a, 0xc8), unseen), ink * lerp(0.95, 0.5, unseen));
                f = saturate(f);
                if (_Page.w > 0.5) f = pow(f, 2.2);
                return float4(f, 1.0);
            }
            ENDCG
        }
    }
}
