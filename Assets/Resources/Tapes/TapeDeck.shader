// The picture of Run It Back: first in large dots, few colours and with lines round things (pass 0), then as an old camcorder has it on
// tape (pass 1). TapesDeck.cs runs them.
Shader "Hidden/Arena/Tape Deck"
{
    Properties { _MainTex ("Picture", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Letters;
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    float4 _Size; // our dots across and up, and one of them
    float4 _Tape; // seconds, how worn, how torn, how fast it winds
    float4 _Mood; // a flash, dark corners, 0, 0

    float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
    float Noise(float x) { float i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f); return lerp(Hash(float2(i, 1.7)), Hash(float2(i + 1.0, 1.7)), f); }
    float Spread(float2 p)
    {
        int2 q = int2(p) & 3;
        float4 rows[4] = { float4(0, 8, 2, 10), float4(12, 4, 14, 6), float4(3, 11, 1, 9), float4(15, 7, 13, 5) };
        return (rows[q.y][q.x] + 0.5) / 16.0;
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag

            /// One over how far away that is: along anything flat it goes evenly, so only edges stand out.
            float Near(float2 uv) { return 1.0 / LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv)); }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 dot_ = floor(i.uv * _Size.xy), uv = (dot_ + 0.5) * _Size.zw;
                float3 c = tex2D(_MainTex, uv).rgb;
                float o = Near(uv), l = Near(uv - float2(_Size.z, 0)), r = Near(uv + float2(_Size.z, 0)), d = Near(uv - float2(0, _Size.w)), u = Near(uv + float2(0, _Size.w));
                float edge = max(2.0 * o - l - r, 2.0 * o - u - d) / o, clear = smoothstep(0.012, 0.028, o); // far off there are no lines
                float outline = step(0.034, edge) * clear, crease = step(0.0085, edge) * (1.0 - step(0.034, edge)) * smoothstep(0.035, 0.07, o);
                c = lerp(c, c * float3(0.34, 0.25, 0.42), outline * 0.88);
                c = lerp(c, min(c * 1.20 + 0.03, 1.0), crease);
                // More colour, then only so many of them
                float grey = dot(c, float3(0.3, 0.59, 0.11));
                c = saturate(lerp(grey.xxx, c, 1.16));
                const float steps = 20.0;
                c = floor(c * steps + 0.5 + (Spread(dot_) - 0.5) * 0.5) / steps;
                return float4(c, 1.0);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag

            float3 Dot(float2 at) { return tex2D(_MainTex, (clamp(at, 0.0, _Size.xy - 1.0) + 0.5) * _Size.zw).rgb; }
            float4 Letter(float2 at) { return tex2D(_Letters, (at + 0.5) * _Size.zw); }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 fine = i.uv * _Size.xy, at = floor(fine), in_ = frac(fine), v = i.uv;
                float t = _Tape.x, wear = _Tape.y, torn = _Tape.z, wind = _Tape.w, beat = floor(t * 24.0), row = at.y;
                // Rows slip sideways, always by whole dots
                float slip = (Noise(v.y * 38.0 + t * 3.0) - 0.5) * (0.5 + wear * 2.6) + (Hash(float2(row, beat)) - 0.5) * wear * 1.7;
                float band = exp(-pow((v.y - frac(t * 0.085 + 0.3 * Noise(t * 0.4))) * (15.0 - 6.0 * wear), 2.0)) * wear;
                slip += band * (Hash(float2(row * 0.37, beat)) - 0.5) * 22.0;
                float fast = wind * (smoothstep(0.040, 0.0, abs(v.y - 0.22 - 0.02 * sin(t * 9.0))) + smoothstep(0.040, 0.0, abs(v.y - 0.72 + 0.02 * sin(t * 7.0))));
                slip += fast * (Hash(float2(row, beat)) - 0.5) * 44.0;
                slip += torn * step(0.42, Noise(v.y * 9.0 + beat * 3.0)) * (Noise(v.y * 30.0 + beat * 7.0) - 0.5) * 130.0;
                float foot = step(row, 2.5); // where the heads change over: the last rows are never right
                slip += foot * (4.0 + 12.0 * Hash(float2(row, beat)));
                float2 q = float2(at.x + round(slip), at.y + round(torn * torn * (Noise(beat * 1.7) - 0.5) * 40.0));

                // How bright it is stays where it belongs. The colour runs a little to the right
                float3 a = Dot(q);
                float y = dot(a, float3(0.299, 0.587, 0.114));
                float3 run = 0.0; float all = 0.0;
                for (int k = 0; k < 5; k++) { float w = 1.0 - k * 0.17; run += Dot(q - float2(k * (0.7 + wear * 1.3), 0.0)) * w; all += w; }
                run /= all;
                float3 tint = run - dot(run, float3(0.299, 0.587, 0.114));
                float3 c = lerp(a, y + tint * (1.10 - 0.35 * wear), 0.55 + 0.45 * wear);

                // What the camera writes is on the tape as well
                float2 p = float2(at.x + round(clamp(slip, -30.0, 30.0) * lerp(1.0, 0.25, wear * (1.0 - torn))), at.y);
                float4 o = Letter(p);
                c = lerp(c, 0.04, saturate(max(Letter(p + float2(-1, 1)).a, Letter(p + float2(0, 1)).a) - o.a) * 0.75);
                c = lerp(c, o.rgb, o.a);

                // Corners, grain, dropouts
                float2 m = v * 2.0 - 1.0; float corner = dot(m * m, m * m);
                c *= lerp(1.0 - _Mood.y * (0.16 * step(0.62 + Spread(at) * 0.16, corner) + 0.18 * step(1.02 + Spread(at) * 0.18, corner)), 1.0, o.a);
                c += (Hash(at + beat * 0.137) - 0.5) * (0.030 + 0.075 * wear + torn * 0.22);
                float2 streak = float2(floor((at.x + Hash(float2(row, beat)) * 26.0) / 14.0), row + beat * 1.3);
                c = lerp(c, 0.95, step(1.0 - (0.0006 + 0.0065 * wear + 0.03 * torn + 0.06 * fast + 0.05 * band), Hash(streak)) * 0.8);
                c += band * 0.08 + fast * Hash(float2(floor(at.x / 2.0), row + beat)) * 0.5 + foot * (Hash(float2(floor(at.x / 2.0), row + beat)) - 0.3) * 0.55;
                c = lerp(c, 1.0, _Mood.x);
                // One can just about see the dots
                c *= 1.0 - 0.075 * step(0.74, in_.y);
                c = lerp(float3(0.045, 0.030, 0.065), float3(1.0, 0.985, 0.95), saturate(c));
                #ifndef UNITY_COLORSPACE_GAMMA
                c = pow(c, 2.2);
                #endif
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
