// The train's windows: nearly nothing but what they mirror.
Shader "Arena/HushGlass"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" }
        Pass
        {
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Hushed.cginc"
            float _Still;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; };
            v2f vert (float4 vertex : POSITION, float3 normal : NORMAL)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(normal);
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                Cut(i.world);
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                if (dot(n, view) < 0) n = -n;
                half edge = pow(1 - saturate(dot(n, view)), 4);
                bool inside = _HushMood.y > 0.5;
                half3 c = Around(i.world, reflect(-view, n), 1.2, inside) * (0.10 + 0.6 * edge) * (1 - saturate(_HushMatte));
                c = Night(c + half3(0.004, 0.007, 0.008), Bright(c), Far(i.world), Gloom(), 0);
                return Out(c, 0.16 + 0.4 * edge);
            }
            ENDCG
        }
    }
}
