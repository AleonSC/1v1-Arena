// The end of it: what a camera saw becomes a picture of an action film. Pass 0: only what is very bright, small. 1: blurred. 2: all put
// together, with the sun in the lens or grain and drizzle, and in one of two colours. See ShoulderFilm.cs.
Shader "Arena/Shoulder Film"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "Shoulder.cginc"
        sampler2D _MainTex, _Glow, _Wide;
        float4 _MainTex_TexelSize;
        float4 _Sun;    // where on the screen it is, how much of it is seen, 1 / the picture's shape
        float4 _Film;   // how much picture there is (0 black), how hurt they are, how white a flash is, how thick the black bars are
        float4 _Way;    // which way this pass blurs
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float3 c = 0.0;
                for (int k = 0; k < 4; k++) { float3 s = tex2Dlod(_MainTex, float4(i.uv + (float2(k % 2, k / 2) * 2.0 - 1.0) * _MainTex_TexelSize.xy, 0.0, 0.0)).rgb; c += min(s, 24.0); }
                c *= 0.25; float l = max(c.r, max(c.g, c.b)), from = RAIN ? 0.32 : 1.25;
                return float4(c * saturate((l - from) / max(l, 0.001)), 1.0);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float3 c = tex2Dlod(_MainTex, float4(i.uv, 0.0, 0.0)).rgb * 0.2; float all = 0.2;
                for (int k = 1; k < 7; k++) { float w = exp(-k * k * 0.085) * 0.2; c += (tex2Dlod(_MainTex, float4(i.uv + _Way.xy * k * 1.4, 0.0, 0.0)).rgb + tex2Dlod(_MainTex, float4(i.uv - _Way.xy * k * 1.4, 0.0, 0.0)).rgb) * w; all += w * 2.0; }
                return float4(c / all, 1.0);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            float3 Tone(float3 c)
            {
                float3 v = float3(dot(c, float3(0.59719, 0.35458, 0.04823)), dot(c, float3(0.07600, 0.90834, 0.01566)), dot(c, float3(0.02840, 0.13383, 0.83777)));
                v = (v * (v + 0.0245786) - 0.000090537) / (v * (0.983729 * v + 0.4329510) + 0.238081);
                return saturate(float3(dot(v, float3(1.60475, -0.53108, -0.07367)), dot(v, float3(-0.10208, 1.10813, -0.00605)), dot(v, float3(-0.00327, -0.07276, 1.07602))));
            }
            float Ghost(float2 uv, float2 at, float size) { float2 d = (uv - at) * float2(1.0 / _Sun.w, 1.0); float r = length(d) / size; return smoothstep(1.0, 0.85, r) * (0.35 + 0.65 * r * r); }
            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv, m = uv - 0.5;
                // Grain: as fine as the picture, never the same twice
                float2 dot_ = floor(uv * _MainTex_TexelSize.zw) + floor(frac(_ShNow.x * 0.37) * 977.0) * float2(1.0, 3.0); float grain = (Hash(dot_ + 0.5) + Hash(dot_.yx + 31.5)) * 0.5 - 0.5;
                float3 c;
                float split = (RAIN ? 0.0011 : 0.0006) * dot(m, m) * 4.0;
                c.r = tex2Dlod(_MainTex, float4(uv + m * split * 2.0, 0.0, 0.0)).r; c.g = tex2Dlod(_MainTex, float4(uv, 0.0, 0.0)).g; c.b = tex2Dlod(_MainTex, float4(uv - m * split * 2.0, 0.0, 0.0)).b;
                float3 glow = tex2Dlod(_Glow, float4(uv, 0.0, 0.0)).rgb, wide = tex2Dlod(_Wide, float4(uv, 0.0, 0.0)).rgb;
                if (RAIN)
                {
                    c = c * 2.3 + glow * 0.80 + wide * float3(1.15, 0.85, 1.0);
                    c = Tone(c * 0.98);
                    float l = dot(c, float3(0.3, 0.56, 0.14));
                    c = lerp(l, c, 1.16); c += float3(-0.010, 0.010, 0.016) * (1.0 - l) * (1.0 - l); // teal in the dark
                    c = saturate(c); c = LinearToGammaSpace(c);
                    c = c * 0.955 + float3(0.020, 0.028, 0.036);
                    c += grain * 0.060 * (1.0 - 0.55 * l);
                    c *= 1.0 - dot(m, m) * 0.95;
                }
                else
                {
                    c = c * 0.80 + glow * 0.16 + wide * 0.20;
                    if (_Sun.z > 0.001)
                    {
                        // The sun gets into the lens
                        float2 d = (uv - _Sun.xy) * float2(1.0 / _Sun.w, 1.0); float r = length(d), a = atan2(d.y, d.x);
                        float ray = 0.6 + 0.4 * Noise0(float2(a * 0.6366, 0.31)).r * 2.0;
                        c += float3(1.0, 0.52, 0.20) * _Sun.z * (0.55 * exp(-r * 5.0) * ray + 0.16 * exp(-r * 1.5));
                        c += float3(1.0, 0.72, 0.45) * _Sun.z * 0.5 * exp(-abs(d.y) * 130.0) * exp(-abs(d.x) * 2.4);
                        float2 way = 0.5 - _Sun.xy;
                        c += _Sun.z * (float3(0.10, 0.045, 0.012) * Ghost(uv, _Sun.xy + way * 0.72, 0.06) + float3(0.02, 0.055, 0.045) * Ghost(uv, _Sun.xy + way * 1.35, 0.035) + float3(0.055, 0.03, 0.06) * Ghost(uv, _Sun.xy + way * 1.72, 0.10) + float3(0.07, 0.035, 0.01) * Ghost(uv, _Sun.xy + way * 2.2, 0.16));
                    }
                    c = Tone(c * 0.98);
                    float l = dot(c, float3(0.3, 0.56, 0.14));
                    c = lerp(l, c, 1.10); c = lerp(c * float3(0.90, 1.0, 1.10), c * float3(1.05, 1.0, 0.92), smoothstep(0.05, 0.55, l)); // orange over teal
                    c = LinearToGammaSpace(saturate(c)); c = lerp(c, c * c * (3.0 - 2.0 * c), 0.28);
                    c += grain * 0.026 * (1.0 - 0.5 * l);
                    c *= 1.0 - dot(m, m) * 0.55;
                }
                c = lerp(c, float3(0.42, 0.0, 0.01) * (0.4 + dot(c, 0.33)), saturate(_Film.y * smoothstep(0.12, 0.62, dot(m, m) * 1.7)));
                c = lerp(c, 1.0, _Film.z) * _Film.x;
                if (abs(m.y) > 0.5 - _Film.w) c = 0.0;
                c = saturate(c);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
