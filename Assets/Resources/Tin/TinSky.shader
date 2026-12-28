// The sky over the street: a low sun at the end of it, and a few flat clouds.
Shader "Arena/TinSky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Tin.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.way = v.vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + v.vertex.xyz * 200, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.way), sun = normalize(float3(-0.10, 0.135, 1));
                float3 c = Heaven(d);
                float2 p = d.xz / max(d.y + 0.10, 0.05);
                float cloud = Noise(p * float2(0.45, 1.5) + float2(_TinSun.w * 0.004, 2)) * 0.6 + Noise(p * float2(1.1, 3.6) + 9) * 0.4;
                c = lerp(c, lerp(float3(1.0, 0.56, 0.42), float3(0.80, 0.62, 0.70), saturate(d.y * 2)), smoothstep(0.62, 0.86, cloud) * 0.42 * smoothstep(0.05, 0.22, d.y));
                float near = dot(d, sun);
                c += float3(1.0, 0.55, 0.22) * (pow(saturate(near), 26) * 0.55 + pow(saturate(near), 260) * 0.9);
                c = lerp(c, float3(3.4, 2.7, 1.7), smoothstep(0.9972, 0.9979, near));
                return half4(Film(c), 1);
            }
            ENDCG
        }
    }
}
