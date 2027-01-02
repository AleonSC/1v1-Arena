// Whatever shines by itself in Hang Time: the lines they hang from, sparks, and the star where a kick lands.
Shader "Arena/Hang Line"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" }
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Hang.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; return o; }
            float4 frag(v2f i) : SV_Target { return HangOut(i.color.rgb, 1.0); }
            ENDCG
        }
    }
}
