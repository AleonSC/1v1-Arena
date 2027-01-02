// What has no light and shade of its own: stains on the grass, bars over a bug's head, a beam of sun, and the ring that shows how far something reaches.
Shader "Arena/Picnic Flat"
{
    Properties
    {
        _Tint ("Colour over it", Vector) = (1, 1, 1, 1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _Test ("In front of everything: 8", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-30" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_Test]
            Cull Off
            Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Picnic.cginc"
            float4 _Tint;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 color : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = float4(Real(v.color.rgb), v.color.a) * _Tint;
                return o;
            }
            float4 frag(v2f i) : SV_Target { return i.color; }
            ENDCG
        }
    }
}
