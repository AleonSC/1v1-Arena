// The hallway. Its light lies in the corners' colours: see Art/SmallGods/room.py.
Shader "Arena/GodsRoom"
{
    Properties { _Main ("Texture", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Gods.cginc"

            sampler2D _Main;
            struct appdata { float4 vertex : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; half4 light : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 p = Stretch(mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz);
                o.pos = Snap(mul(UNITY_MATRIX_VP, float4(p, 1)));
                o.uv = Slide(v.uv, o.pos.w, 0.55);
                half3 k = v.color.rgb * _GodsGlow.xyz;
                half3 c = WARM * k.r + COOL * k.g + LAMP * k.b;
                // What shines, shines: bulbs, the window, the night
                o.light = half4(lerp(c * 1.05 + DARK, dot(k, 1) * half3(1.15, 1.1, 1.0), v.color.a), 1);
                return o;
            }

            half4 frag (v2f i) : SV_Target { return Out(Old(tex2D(_Main, i.uv.xy / i.uv.z).rgb) * i.light.rgb, 1); }
            ENDCG
        }
    }
}
