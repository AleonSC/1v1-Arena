// The hall. How much light falls on every corner was worked out by Art/Cosplay/build.py: it is the vertex colour's alpha. uv.x: see Kind in Sim/Venue.cs.
Shader "Arena/ConHall"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Cosplay.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 color : TEXCOORD2; float kind : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = v.normal; o.color = v.color; o.kind = v.uv.x;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 c = HallLight(i.color.rgb, i.color.a, i.normal, i.world, distance(_WorldSpaceCameraPos, i.world));
                c = lerp(c, Shining(i.color.rgb, i.kind > 3.5 ? 1.7 : 1.2), step(2.5, i.kind));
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
