// The last thing that happens to the picture of Quiet Please: bright letters bleed a little into the dark, and the corners are darker still.
Shader "Arena/Quiet Film"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
        _Glow ("Glow", 2D) = "black" {}
        _Film ("Glow, corners, grain, seconds", Vector) = (0.5, 0.5, 0.02, 0)
        _Side ("Which way", Vector) = (1, 0, 0, 0)
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Glow;
    float4 _MainTex_TexelSize, _Film, _Side;

    // It works on what is on the screen, whatever the project draws in
    float3 Seen(float2 uv)
    {
        float3 c = saturate(tex2D(_MainTex, uv).rgb);
        #ifndef UNITY_COLORSPACE_GAMMA
        c = LinearToGammaSpace(c);
        #endif
        return c;
    }

    // What is bright, a quarter of the size
    float4 Small(v2f_img i) : SV_Target
    {
        float2 s = _MainTex_TexelSize.xy;
        float3 c = Seen(i.uv + s * float2(-1, -1)) + Seen(i.uv + s * float2(1, -1)) + Seen(i.uv + s * float2(-1, 1)) + Seen(i.uv + s);
        c *= 0.25;
        return float4(c * smoothstep(0.15, 0.7, max(c.r, max(c.g, c.b))), 1.0);
    }
    float4 Soft(v2f_img i) : SV_Target
    {
        float2 s = _MainTex_TexelSize.xy * _Side.xy;
        float3 c = tex2D(_MainTex, i.uv).rgb * 0.227;
        c += (tex2D(_MainTex, i.uv + s * 1.385).rgb + tex2D(_MainTex, i.uv - s * 1.385).rgb) * 0.316;
        c += (tex2D(_MainTex, i.uv + s * 3.231).rgb + tex2D(_MainTex, i.uv - s * 3.231).rgb) * 0.0705;
        return float4(c, 1.0);
    }
    float4 All(v2f_img i) : SV_Target
    {
        float3 c = Seen(i.uv), g = tex2D(_Glow, i.uv).rgb;
        float2 q = i.uv - 0.5;
        c = 1.0 - (1.0 - saturate(c)) * (1.0 - saturate(g * _Film.x));
        c *= 1.0 - _Film.y * smoothstep(0.25, 0.85, length(q * float2(1.15, 1.0)));
        float n = frac(sin(dot(floor(i.uv * _MainTex_TexelSize.zw * 0.5) + _Film.w, float2(12.9898, 78.233))) * 43758.5453);
        c += (n - 0.5) * _Film.z * (0.3 + c.g);
        #ifndef UNITY_COLORSPACE_GAMMA
        c = GammaToLinearSpace(saturate(c));
        #endif
        return float4(c, 1.0);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Small
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Soft
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment All
            ENDCG }
    }
}
