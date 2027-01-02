// The panes of the greenhouse: mostly what's behind them, some sky, some dirt.
Shader "Cats/Glass"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Cats.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            v2f vert(float4 vertex : POSITION, float3 normal : NORMAL)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = mul((float3x3)unity_ObjectToWorld, normal);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                if (dot(n, v) < 0.0) n = -n;
                float f = 0.05 + 0.95 * pow(1.0 - saturate(dot(n, v)), 5.0), dirt = smoothstep(0.45, 0.8, Fbm(i.world * 4.0)) * 0.14 + 0.05 * saturate(0.7 - i.world.y);
                float3 r = reflect(-v, n);
                float3 c = CatsHeaven(normalize(float3(r.x, abs(r.y) + 0.03, r.z))) * f + _CatsSunLook.rgb * (pow(saturate(dot(r, _CatsSun.xyz)), 260.0) * 2.0 + dirt * 0.25) + float3(0.02, 0.035, 0.028);
                float4 air = CatsAir(i.world);
                return CatsOut(c, 1.0) * float4(1, 1, 1, saturate(f + dirt + 0.05)) * air.a;
            }
            ENDCG
        }
    }
    Fallback Off
}
