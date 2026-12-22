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
    float _Threshold, _Bloom, _Vignette, _Saturation, _Contrast;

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
        half3 b = tex2D(_BloomTex, uvBloom).rgb * _Bloom;
        c += b * (1.0 - saturate(c) * 0.6); // softer on already-bright pixels, so colours don't wash out

        half grey = dot(c, half3(0.299, 0.587, 0.114));
        c = lerp(half3(grey, grey, grey), c, _Saturation);
        half3 s = saturate(c);
        c = lerp(c, s * s * (3.0 - 2.0 * s), _Contrast);

        float2 v = i.uv - 0.5;
        c *= 1.0 - _Vignette * smoothstep(0.12, 0.62, dot(v, v) * 1.3);
        return half4(c, 1.0);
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
