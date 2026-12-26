// Whatever moves in the studio: the podiums, the bolts, the host, the audience.
//   colour.rgb = paint
//   colour.a   = for the audience: who it is, so that they don't all jump at once
Shader "Arena/Quiz Solid"
{
    Properties
    {
        _Paint ("Colour on top of its own", Color) = (1, 1, 1, 1)
        _Look ("Smoothness, how much of it is metal, shines by itself", Vector) = (0.25, 0, 0, 0)
        _Bob ("The audience: how high they jump, how fast", Vector) = (0, 0, 0, 0)
    }

    CGINCLUDE
    #pragma target 3.0
    #include "Quiz.cginc"
    #include "AutoLight.cginc"
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            half4 _Paint, _Look;
            float4 _Bob;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half3 color : COLOR; SHADOW_COORDS(2) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float4 at = mul(unity_ObjectToWorld, v.vertex);
                float who = v.color.a * 40;
                at.y += _Bob.x * abs(sin(_Time.y * _Bob.y * (0.85 + 0.3 * frac(who * 0.37)) + who));
                at.x += _Bob.z * sin(_Time.y * 1.3 + who);
                o.world = at.xyz;
                o.pos = mul(UNITY_MATRIX_VP, at);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = Pick(v.color.rgb);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 paint = i.color * Lin(_Paint.rgb), n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                half facing = saturate(dot(n, view)), shadow = lerp(0.2, 1, SHADOW_ATTENUATION(i)), low = saturate((0.15 - i.world.y) / (0.15 - SLIME));
                half3 key = half3(1.55, 1.42, 1.22) * saturate(dot(n, KEY) * 0.85 + 0.15) * shadow;
                half3 light = key + lerp(half3(0.13, 0.10, 0.20), half3(0.34, 0.30, 0.46), n.y * 0.5 + 0.5);
                light += half3(0.05, 0.55, 0.65) * saturate(-n.x * 0.8 + n.z * 0.5) + half3(0.80, 0.16, 0.42) * saturate(n.x * 0.8 + n.z * 0.5); // the walls' colours, from behind
                light += half3(0.16, 0.95, 0.05) * saturate(0.35 - n.y) * (0.10 + low);
                half3 c = paint * light * (1 - _Look.y * 0.55) * _QuizHouse.rgb;
                half3 r = reflect(-view, n), spec = lerp(half3(0.04, 0.04, 0.04), paint, _Look.y);
                half edge = pow(1 - facing, 4);
                c += Studio(r) * lerp(spec, 1, edge * 0.7) * _Look.x * _Look.x * 1.3;
                c += spec * half3(1.55, 1.42, 1.22) * _QuizHouse.rgb * pow(saturate(dot(r, KEY)), 6 + 200 * _Look.x * _Look.x) * _Look.x * 5 * shadow;
                c = lerp(c, paint * (1.25 + 0.9 * facing), _Look.z);
                return Out(c, 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_shadowcaster
            ENDCG
        }
    }
}
