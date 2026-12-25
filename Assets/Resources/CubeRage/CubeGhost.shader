// Where a piece would go: the same piece, but one can look through it. Colours as in CubeSolid.shader.
Shader "Arena/CubeGhost"
{
    Properties
    {
        _First ("First sticker", Color) = (1, 1, 1, 1)
        _Second ("Second sticker", Color) = (1, 1, 1, 1)
        _Third ("Third sticker", Color) = (1, 1, 1, 1)
        _Flash ("Its edge, and how solid it is in alpha", Color) = (1, 1, 1, 0.5)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass { ZWrite On ColorMask 0 } // only its front is ever seen

        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Cube.cginc"

            half4 _First, _Second, _Third, _Flash;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = half4(Pick(v.color.rgb), v.color.a);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half a = i.color.a;
                half3 paint = i.color.rgb * (a < 0.125 ? 1 : Lin(a < 0.375 ? _First.rgb : a < 0.625 ? _Second.rgb : _Third.rgb));
                half edge = pow(1 - saturate(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world))), 2);
                return Out(paint * 1.1 + Lin(_Flash.rgb) * (0.10 + edge), saturate(_Flash.a * (a < 0.125 ? 0.55 : 1) + edge * 0.4));
            }
            ENDCG
        }
    }
}
