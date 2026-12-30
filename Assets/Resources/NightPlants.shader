// Grass, leaves and ivy: one big mesh in vertex colours. Vertex alpha is how much the wind moves that corner.
Shader "Arena/Night Plants"
{
    Properties { _Color ("Tint", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0

        half4 _Color;

        struct Input { half4 color : COLOR; };

        void vert (inout appdata_full v)
        {
            float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
            float gust = sin(_Time.y * 1.3 + w.x * 0.35 + w.z * 0.22) * 0.6 + sin(_Time.y * 3.1 + w.x * 1.7 - w.z * 1.1) * 0.25 + 0.3;
            v.vertex.xyz += mul((float3x3)unity_WorldToObject, float3(gust, 0.0, gust * 0.6)) * v.color.a * 0.09;
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            half3 c = IN.color.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(c); // painted for gamma colours
            #endif
            o.Albedo = c * _Color.rgb;
            o.Smoothness = 0.12;
        }
        ENDCG
    }
    Fallback "Standard"
}
