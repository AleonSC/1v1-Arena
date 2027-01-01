// Everything in the library of Quiet Please that keeps its shape: shelves, floor, walls, books and what is thrown.
Shader "Arena/Quiet Print"
{
    Properties
    {
        _Sheet ("Print", 2D) = "black" {}
        _Tint ("Ink", Vector) = (1, 1, 1, 1)
        _Look ("Per metre, between the letters, grey, glow", Vector) = (0.5, 0.05, 0.75, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Quiet.cginc"
            float4 _Tint, _Look;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 rest : TEXCOORD0; float3 restN : TEXCOORD1; float3 world : TEXCOORD2; float3 normal : TEXCOORD3; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.rest = float4(v.vertex.xyz, v.color.r); o.restN = v.normal;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz; o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            float4 frag(v2f i) : SV_Target { return QuietOut(QuietPrint(i.rest.xyz, i.restN, i.world, normalize(i.normal), i.rest.w, _Tint.rgb, _Look, -1.0), 1.0); }
            ENDCG
        }
    }
}
