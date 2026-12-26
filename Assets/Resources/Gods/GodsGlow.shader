// What one can see through: steam, breath, rain, sparks, whispers.
Shader "Arena/GodsGlow"
{
    Properties
    {
        _Main ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Gods.cginc"

            sampler2D _Main;
            // uv1.x: how much of what's behind it covers: 1 smoke, 0 light
            struct appdata { float4 vertex : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; half4 color : COLOR; half cover : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 p = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = Snap(mul(UNITY_MATRIX_VP, float4(p, 1)));
                o.uv = Slide(v.uv, o.pos.w, 0.3);
                o.color = v.color; o.cover = v.uv1.x;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half3 t = Old(tex2D(_Main, i.uv.xy / i.uv.z).rgb);
                half a = i.color.a * t.g;
                half4 c = Out(i.color.rgb * (0.6 + 0.4 * t), 1);
                return half4(c.rgb * a, a * i.cover);
            }
            ENDCG
        }
    }
}
