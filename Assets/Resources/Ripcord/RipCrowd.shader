// The people in the seats: one mesh, small and in the dark. A vertex colour's alpha says who it belongs to.
Shader "Arena/Ripcord Crowd"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Rip.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; half3 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = mul(unity_ObjectToWorld, v.vertex).xyz;
                float who = v.color.a * 6.2831853, wild = _RipTone.w;
                p.y += abs(sin(_RipTime.x * (3.1 + frac(who * 3.7) * 2.2) + who * 5)) * (0.03 + 0.42 * wild * frac(who * 7.3 + 0.35));
                p.x += sin(_RipTime.x * 1.7 + who * 3) * 0.02;
                half3 n = UnityObjectToWorldNormal(v.normal), in_ = normalize(float3(-p.x, 2.5, -p.z));
                // Lit from the dish, less the further back they sit, and by whatever goes off down there.
                half dim_ = saturate(1.25 - (length(p.xz) - 10) * 0.075);
                half3 light = (half3(0.17, 0.22, 0.36) * saturate(dot(n, in_) * 0.7 + 0.3) + half3(0.05, 0.06, 0.10)) * dim_ * (0.35 + 0.65 * _RipTime.z) + Lamps(p * 0.55, n) * 0.35;
                light += half3(0.10, 0.16, 0.30) * pow(saturate(n.y), 3) * _RipTime.z;
                o.color = Stage(Pick(v.color.rgb) * light);
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                return o;
            }

            half4 frag(v2f i) : SV_Target { return Out(i.color, 1); }
            ENDCG
        }
    }
    Fallback Off
}
