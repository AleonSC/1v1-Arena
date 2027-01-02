// Light in the air: the flash of a camera down in the crowd (uv from -1 to 1), and the beam of the spotlight (uv.x across it, uv.y down it; color.a: 1).
Shader "Arena/ConGlow"
{
    Properties { _Glow ("Colour and strength", Vector) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend One One
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Glow;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float beam : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv; o.beam = v.color.a;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float d = length(i.uv), star = exp(-d * d * 14) + 0.5 * exp(-abs(i.uv.x) * 26 - abs(i.uv.y) * 4) + 0.5 * exp(-abs(i.uv.y) * 26 - abs(i.uv.x) * 4);
                star *= saturate(1.6 - d * 1.6);
                float beam = pow(saturate(1 - i.uv.x * i.uv.x), 1.5) * (0.35 + 0.65 * i.uv.y) * 0.16;
                return float4(_Glow.rgb * _Glow.a * lerp(star, beam, i.beam), 0);
            }
            ENDCG
        }
    }
    Fallback Off
}
