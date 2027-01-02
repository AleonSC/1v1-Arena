// The hall. How much light falls on every corner was worked out by Art/SayCheese/build.py: it is the vertex colour's alpha. uv.x: see Kind in Sim/Venue.cs.
Shader "Arena/ConHall"
{
    Properties { _Floor ("How much light falls on the floor", 2D) = "gray" {} }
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

            sampler2D _Floor; // 100 m each way, from 50 m to the left of the balcony: FLOOR in build.py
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
                float2 f = float2(i.world.x + 50, i.world.z) / 100;
                float light = i.color.a;
                if (i.world.y < 0.05 && i.normal.y > 0.5 && f.x > 0 && f.x < 1 && f.y < 1) light = tex2Dlod(_Floor, float4(f, 0, 0)).r;
                float3 c = HallLight(i.color.rgb, light, i.world);
                c = lerp(c, Shining(i.color.rgb, i.kind > 3.5 ? 30 : 2.2), step(2.5, i.kind));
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
