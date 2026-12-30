// Puts the light on the screen: what is bright spreads, then it is squeezed into what a screen can show. Driven by DressFilm.cs.
Shader "Hidden/Arena/Dress Film"
{
    Properties { _MainTex ("Picture", 2D) = "black" {} }
    CGINCLUDE
    #include "Dress.cginc"
    sampler2D _MainTex, _Spread;
    float4 _MainTex_TexelSize;
    float4 _Film; // hit, focus, slipping, dark
    float _Bright;

    float3 Down(float2 uv, float first)
    {
        float3 c = 0.0; float all = 0.0;
        for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
        {
            float k = (2.0 - abs((float)x)) * (2.0 - abs((float)y));
            float3 s = min(tex2D(_MainTex, uv + float2(x, y) * _MainTex_TexelSize.xy).rgb, 14.0);
            float l = max(s.r, max(s.g, s.b));
            if (first > 0.5) { s *= smoothstep(0.55, 1.5, l); k /= 1.0 + l * 0.35; }
            c += s * k; all += k;
        }
        return c / all;
    }
    float4 fragFirst(v2f_img i) : SV_Target { return float4(Down(i.uv, 1.0), 1.0); }
    float4 fragDown(v2f_img i) : SV_Target { return float4(Down(i.uv, 0.0), 1.0); }
    // Added to the next larger one
    float4 fragUp(v2f_img i) : SV_Target
    {
        float3 c = 0.0;
        for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) c += tex2D(_MainTex, i.uv + float2(x, y) * _MainTex_TexelSize.xy).rgb * ((2.0 - abs((float)x)) * (2.0 - abs((float)y)));
        return float4(c / 16.0 * 0.82, 1.0);
    }

    float4 fragFilm(v2f_img i) : SV_Target
    {
        float t = _DressNow.x, hit = _Film.x, focus = _Film.y;
        float2 q = i.uv;
        float g = Any(float2(floor(q.y * 46.0), floor(t * 30.0)));
        q.x += (g - 0.5) * step(0.78, g) * _Film.z * 0.09;
        float2 d = q - 0.5, apart = d * 2.0 * (0.0010 + hit * 0.006 + focus * 0.0025 + _Film.z * 0.006) * (0.3 + dot(d, d) * 3.0);
        float3 c = float3(tex2D(_MainTex, q + apart).r, tex2D(_MainTex, q).g, tex2D(_MainTex, q - apart).b), s = 0.0;
        for (int k = 1; k < 7; k++) s += tex2D(_MainTex, q - d * (float)k * 0.012 * hit).rgb;
        c = lerp(c, s / 6.0, 0.45 * smoothstep(0.05, 0.45, length(d)) * min(1.0, hit * 2.0));
        float2 at = q;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0.0) at.y = 1.0 - at.y; // MSAA on Direct3D flips the source
        #endif
        c += tex2D(_Spread, at).rgb * 0.42 * _Bright;
        float l = dot(c, float3(0.3, 0.6, 0.1));
        c = lerp(c, l * float3(0.62, 0.82, 1.15), focus * 0.55);
        c *= (1.0 - focus * 0.35 * smoothstep(0.2, 0.75, length(d))) * (1.0 - _Film.w);
        c = max(c, 0.0) * 1.12;
        c = saturate((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14));
        c *= 1.0 - 0.42 * smoothstep(0.42, 0.95, length(d * float2(1.0, 0.9)));
        #ifdef UNITY_COLORSPACE_GAMMA
        c = pow(c, 1.0 / 2.2);
        #endif
        c += (Any(floor(i.uv * _ScreenParams.xy) * 0.017 + frac(t) * 61.0) - 0.5) * 0.018;
        return float4(c, 1.0);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass { CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment fragFirst
            ENDCG }

        Pass { CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment fragDown
            ENDCG }

        Pass { Blend One One
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment fragUp
            ENDCG }

        Pass { CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment fragFilm
            ENDCG }
    }
    Fallback Off
}
