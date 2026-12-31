// For the opening film's close shots: what is further off than the face or the hip in view goes soft. Sideways first, then up and
// down. Run by PostFx before everything else.
Shader "Hidden/Arena/HushBlur"
{
    Properties { _MainTex ("Texture", 2D) = "black" {} }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    float4 _Sharp; // x: metres that stay sharp, y: how far the rest is smeared, in pixels

    // How soft the spot itself is, 0 to 1, from how far off it is.
    float Soft(float2 uv)
    {
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0.0) uv.y = 1.0 - uv.y;
        #endif
        return saturate((LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))) - _Sharp.x) / 0.6);
    }

    // Both passes: a spot reaches as far as it is soft, and takes nothing from what is sharp, so that whoever is in front keeps a
    // clean edge. The softness goes on to the second pass in the alpha.
    float4 fragAcross(v2f_img i) : SV_Target
    {
        float here = Soft(i.uv), total = 1;
        float3 sum = tex2D(_MainTex, i.uv).rgb;
        for (int k = -6; k <= 6; k++)
        {
            if (k == 0) continue;
            float2 uv = i.uv + float2(k / 6.0 * _Sharp.y * here * abs(_MainTex_TexelSize.x), 0);
            float w = exp(-k * k / 14.0) * Soft(uv);
            sum += tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb * w;
            total += w;
        }
        return float4(sum / total, here);
    }

    float4 fragDown(v2f_img i) : SV_Target
    {
        float4 middle = tex2D(_MainTex, i.uv);
        float total = 1;
        float3 sum = middle.rgb;
        for (int k = -6; k <= 6; k++)
        {
            if (k == 0) continue;
            float2 uv = i.uv + float2(0, k / 6.0 * _Sharp.y * middle.a * abs(_MainTex_TexelSize.y));
            float4 there = tex2Dlod(_MainTex, float4(uv, 0, 0));
            float w = exp(-k * k / 14.0) * there.a;
            sum += there.rgb * w;
            total += w;
        }
        return float4(sum / total, 1);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragAcross
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragDown
            ENDCG
        }
    }
}
