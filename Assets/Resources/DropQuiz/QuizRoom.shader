// The studio. Its light was worked out in Blender (Art/DropQuiz/studio.py) and is on a picture of its own, by the second texture
// coordinates. The only light of Unity's own is there for shadows: those of whatever moves.
//   colour.rgb = paint
Shader "Arena/Quiz Room"
{
    Properties
    {
        [NoScaleOffset] _Light ("Light, as sqrt(light / 4)", 2D) = "gray" {}
        _Look ("Smoothness, how much of it is metal", Vector) = (0.2, 0, 0, 0)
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

            sampler2D _Light;
            float4 _Look;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; half3 color : COLOR; SHADOW_COORDS(3) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv1;
                o.color = Pick(v.color.rgb);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 light = tex2D(_Light, i.uv).rgb;
                light *= light * 4 * _QuizHouse.rgb;
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                // The spotlights are only part of it: a shadow is never black.
                half lit = lerp(1, lerp(0.35, 1, SHADOW_ATTENUATION(i)), saturate(dot(n, KEY) * 1.6));
                half3 c = i.color * light * lit * (1 - 0.5 * _Look.y);
                half3 spec = lerp(half3(0.05, 0.05, 0.05), i.color, _Look.y);
                half facing = saturate(dot(n, view));
                c += Studio(reflect(-view, n)) * lerp(spec, 1, 0.5 * pow(1 - facing, 4)) * _Look.x * _Look.x * (0.25 + 0.75 * lit);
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
