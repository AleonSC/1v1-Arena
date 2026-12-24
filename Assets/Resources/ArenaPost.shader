// Bloom + colour grade + vignette for the Built-in render pipeline. Lives in Resources so it is
// always included in builds. Driven by PostFx.cs, which switches itself off if this can't run.
Shader "Hidden/Arena/Post"
{
    Properties { _MainTex ("Texture", 2D) = "black" {} }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;
    float _Threshold, _Bloom, _Vignette, _Saturation, _Contrast, _Rush, _Grain, _Fringe, _Night;

    // Average of four bilinear taps, `r` texels out.
    half3 Box(float2 uv, float r)
    {
        float2 d = _MainTex_TexelSize.xy * r;
        half3 c = tex2D(_MainTex, uv + float2(-d.x, -d.y)).rgb;
        c += tex2D(_MainTex, uv + float2(d.x, -d.y)).rgb;
        c += tex2D(_MainTex, uv + float2(-d.x, d.y)).rgb;
        c += tex2D(_MainTex, uv + float2(d.x, d.y)).rgb;
        return c * 0.25;
    }

    half4 fragBright(v2f_img i) : SV_Target
    {
        half3 c = min(Box(i.uv, 1.0), 4.0);
        half peak = max(c.r, max(c.g, c.b));
        half knee = saturate((peak - _Threshold) / max(1.0 - _Threshold, 0.001));
        return half4(c * knee, 1.0);
    }

    half4 fragDown(v2f_img i) : SV_Target { return half4(Box(i.uv, 1.0), 1.0); }

    // Drawn additively onto the next larger level; each wider step counts a little less.
    half4 fragUp(v2f_img i) : SV_Target { return half4(Box(i.uv, 0.5) * 0.75, 1.0); }

    half4 fragFinal(v2f_img i) : SV_Target
    {
        float2 uvBloom = i.uv;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0.0) uvBloom.y = 1.0 - uvBloom.y; // MSAA on Direct3D flips the source
        #endif
        half3 c = tex2D(_MainTex, i.uv).rgb;
        if (_Fringe > 0.0)
        {
            float2 out2 = i.uv - 0.5;
            float2 split = out2 * dot(out2, out2) * _Fringe * 0.012;
            c.r = tex2D(_MainTex, i.uv - split).r;
            c.b = tex2D(_MainTex, i.uv + split).b;
        }
        if (_Rush > 0.0)
        {
            // Smear outwards, more towards the edges, so the road ahead stays sharp.
            float2 away = i.uv - 0.5;
            float2 pull = away * dot(away, away) * _Rush * 0.045;
            c += tex2D(_MainTex, i.uv - pull).rgb;
            c += tex2D(_MainTex, i.uv - pull * 2.0).rgb;
            c += tex2D(_MainTex, i.uv - pull * 3.0).rgb;
            c += tex2D(_MainTex, i.uv - pull * 4.0).rgb;
            c *= 0.2;
        }
        half3 b = tex2D(_BloomTex, uvBloom).rgb * _Bloom;
        c += b * (1.0 - saturate(c) * 0.6); // softer on already-bright pixels, so colours don't wash out

        half grey = dot(c, half3(0.299, 0.587, 0.114));
        c = lerp(half3(grey, grey, grey), c, _Saturation);
        half3 s = saturate(c);
        c = lerp(c, s * s * (3.0 - 2.0 * s), _Contrast);

        // Cold shadows, warm highlights.
        half bright = saturate(dot(c, half3(0.299, 0.587, 0.114)) * 2.0);
        c *= lerp(half3(1, 1, 1), lerp(half3(0.86, 1.0, 1.13), half3(1.08, 1.0, 0.9), bright), _Night);

        float2 v = i.uv - 0.5;
        c *= 1.0 - _Vignette * smoothstep(0.12, 0.62, dot(v, v) * 1.3);

        if (_Grain > 0.0)
        {
            float2 at = floor(i.uv * _MainTex_TexelSize.zw / 1.5) + frac(_Time.y * float2(17.3, 11.9)) * 512.0;
            half noise = frac(52.9829189 * frac(dot(at, float2(0.06711056, 0.00583715)))) + frac(sin(dot(at, float2(12.9898, 78.233))) * 43758.5453) - 1.0;
            #ifdef UNITY_COLORSPACE_GAMMA
            c += noise * _Grain * 0.05 * (1.0 - 0.7 * saturate(bright));
            #else
            c += noise * _Grain * (0.004 + c * 0.14) * (1.0 - 0.7 * saturate(bright));
            #endif
        }
        return half4(max(c, 0.0), 1.0);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBright
            ENDCG }

        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragDown
            ENDCG }

        Pass { Blend One One
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragUp
            ENDCG }

        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragFinal
            ENDCG }
    }
    Fallback Off
}
