// Light that is added on top: the ring round the parachute, sparks, the trail it leaves. Colours come with the corners.
//   uv.x = across (-1..1)
Shader "Arena/Chute Mark"
{
    Properties { _Tint ("Colour, and how strong", Color) = (1, 0.8, 0.3, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+5" "IgnoreProjector" = "True" }
        Blend SrcAlpha One
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Chute.cginc"

            half4 _Tint;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half a = saturate(1 - abs(i.uv.x));
                return Out(Pick(i.color.rgb) * Lin(_Tint.rgb) * 1.6, a * a * i.color.a * _Tint.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
