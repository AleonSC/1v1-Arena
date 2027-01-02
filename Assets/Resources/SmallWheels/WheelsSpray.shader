// Sprays onto the sheet of paint in Small Wheels (WheelsPaint.cs). The points come as places on it, from -1 to 1, x to the right and y up. It
// keeps what it's told: colours as on the screen, already times how thick they are.
Shader "Arena/Wheels Spray"
{
    Properties { _Main ("Both splashes and the dab, side by side", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Main;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = float4(v.vertex.xy, 0.5, 1.0);
            #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y; // so that y = 1 is the end of the texture that v = 1 is
            #endif
                o.color = v.color; o.uv = v.uv.xy;
                return o;
            }

            float4 frag(v2f i) : SV_Target { return tex2D(_Main, i.uv) * i.color; }
            ENDCG
        }
    }
}
