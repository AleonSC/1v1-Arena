// The signs, from Signs.png. The vertex colour is how much light falls on them.
Shader "Arena/ConSign"
{
    Properties { _MainTex ("Signs", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            Offset -1, -1
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Cosplay.cginc"

            sampler2D _MainTex;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; float4 color : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.uv = v.uv; o.color = v.color;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c); // the light is worked out from colours as they're picked
                #endif
                float glow = i.color.g;
                c = lerp(HallLight(c, i.color.r, float3(0, 0, -1), i.world, distance(_WorldSpaceCameraPos, i.world)), Shining(c, 1.15), glow);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
