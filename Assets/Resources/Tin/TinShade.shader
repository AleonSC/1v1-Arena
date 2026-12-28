// The long shadow a kid throws on the street, flat on it. It only says where: the page makes it dark (TinPage.shader), so two of them don't add up.
Shader "Arena/TinShade"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Cull Off ZWrite Off
            ColorMask A
            Blend One One
            BlendOp Min
            Offset -1, -1
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Tin.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 limb : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float high : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o; float3 at = v.vertex.xyz, n = v.normal;
                Bend(at, n, v.uv, v.limb);
                float3 w = mul(unity_ObjectToWorld, float4(at, 1)).xyz;
                o.high = max(w.y, 0);
                w -= _TinSun.xyz * (o.high / _TinSun.y); w.y = 0.014;
                // Up on the grass it's a hand higher
                if (abs(w.x) > 5.45) w.y = 0.12;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                return o;
            }

            // Further up there's less of it. Below a half is shadow, above that is how sharp things are
            half4 frag (v2f i) : SV_Target { return half4(1, 1, 1, saturate(i.high * 0.26) * 0.5); }
            ENDCG
        }
    }
}
