// The shadow under somebody's feet: it darkens the floor.
Shader "Arena/LairShade"
{
    Properties { _Tint ("How dark, in alpha", Color) = (0, 0, 0, 0.6) }
    SubShader
    {
        Tags { "Queue" = "Transparent-20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend Zero OneMinusSrcAlpha
        ZWrite Off
        Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Tint;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy * 2 - 1; return o; }
            half4 frag (v2f i) : SV_Target { half a = saturate(1 - dot(i.uv, i.uv)); return half4(0, 0, 0, a * a * _Tint.a); }
            ENDCG
        }
    }
    Fallback Off
}
