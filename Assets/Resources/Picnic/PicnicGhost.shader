// What is about to be built: the same as PicnicSolid, but one can see the lawn through it.
Shader "Arena/Picnic Ghost"
{
    Properties
    {
        _Team ("Whose colour, and how much", Vector) = (1, 1, 1, 0)
        _Walk ("How far it has walked", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Picnic.cginc"
            #include "PicnicSolid.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 color : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                o.color = Hue(v);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            float4 frag(v2f i) : SV_Target { return float4(Wash(i.color, Lit(normalize(i.normal), i.world, 1.0)), 0.62); }
            ENDCG
        }
    }
}
