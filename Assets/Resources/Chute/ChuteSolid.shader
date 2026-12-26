// Everything that falls, floats or stands in the field: painted, in the sun.
//   colour.rgb = paint
Shader "Arena/Chute Solid"
{
    Properties
    {
        _Paint ("Colour on top of its own", Color) = (1, 1, 1, 1)
        _Look ("Smoothness, how much of it is metal, shines by itself, light gets through", Vector) = (0.25, 0, 0, 0)
        _Flash ("Shines by itself, and its edge in alpha", Color) = (0, 0, 0, 0)
        _Slack ("Cloth: how much it flaps, and how fast", Vector) = (0, 0, 0, 0)
    }

    CGINCLUDE
    #pragma target 3.0
    #include "Chute.cginc"
    #include "AutoLight.cginc"
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            half4 _Paint, _Look, _Flash;
            float4 _Slack;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half3 color : COLOR; SHADOW_COORDS(2) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float3 p = v.vertex.xyz;
                v.vertex.xyz += v.normal * _Slack.x * sin(dot(p, float3(7.3, 5.1, 6.1)) - _Time.y * _Slack.y);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = Pick(v.color.rgb);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 paint = i.color * Lin(_Paint.rgb), n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                if (dot(n, view) < 0) n = -n; // the inside of a bath, or of the parachute
                half facing = saturate(dot(n, view)), sun = dot(n, SUN), shadow = lerp(0.25, 1, SHADOW_ATTENUATION(i));
                half3 light = Around(n) + SUNLIGHT * saturate(sun * 0.85 + 0.15) * shadow;
                light += SUNLIGHT * _Look.w * saturate(-sun); // through the cloth
                half3 c = paint * light * (1 - _Look.y * 0.55);
                // The sky in whatever is smooth.
                half3 r = reflect(-view, n), mirror = lerp(half3(0.30, 0.38, 0.30), Day(half3(r.x, abs(r.y), r.z)), smoothstep(-0.15, 0.15, r.y));
                half edge = pow(1 - facing, 4), smooth = _Look.x;
                half3 spec = lerp(half3(0.04, 0.04, 0.04), paint, _Look.y);
                c += mirror * lerp(spec, 1, edge * 0.7) * smooth * smooth;
                c += spec * SUNLIGHT * pow(saturate(dot(r, SUN)), 6 + 200 * smooth * smooth) * smooth * 5 * shadow;
                c += Day(half3(0, 0.1, 0)) * paint * edge * 0.35; // and an edge of light, to stand out from the ground
                c = lerp(c, paint * 2.2, _Look.z);
                c = Haze(c, i.world);
                c += _Flash.rgb * (0.4 + paint) + _Flash.rgb * (_Flash.a * pow(1 - facing, 2) * 1.6);
                return Out(c, 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            Cull Off
            CGPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_shadowcaster
            ENDCG
        }
    }
}
