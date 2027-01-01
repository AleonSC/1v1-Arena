// Where somebody has just been: a thin skin of light, for half a second after a dodge.
Shader "Arena/Dress Ghost"
{
    Properties { _Fade ("How much of it is left", Float) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Blend One One
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Dress.cginc"
            #include "DressBones.cginc"
            float4 _Glow;
            float _Fade;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 uv : TEXCOORD0; float4 bones : TEXCOORD1; float4 hangs : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = v.vertex.xyz; o.normal = v.normal;
                Posed(o.world, o.normal, v.uv, v.bones, v.hangs);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float f = pow(1.0 - abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world))), 1.6);
                return float4(_Glow.rgb * (f * 1.5 + 0.10) * (0.55 + 0.45 * step(0.5, frac(i.world.y * 38.0 - _DressNow.x * 3.0))) * _Fade, 1.0);
            }
            ENDCG
        }
    }
}
