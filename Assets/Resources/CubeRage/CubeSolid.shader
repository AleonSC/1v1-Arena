// The cubes and everything they are made of: glossy plastic by a window.
//   colour.rgb = paint. colour.a: 0 that's all, 0.25 / 0.5 / 0.75 it takes the colour of the first, second or third sticker
Shader "Arena/CubeSolid"
{
    Properties
    {
        _First ("First sticker", Color) = (1, 1, 1, 1)
        _Second ("Second sticker", Color) = (1, 1, 1, 1)
        _Third ("Third sticker", Color) = (1, 1, 1, 1)
        _Flash ("Shines by itself, and its edge in alpha", Color) = (0, 0, 0, 0)
    }

    CGINCLUDE
    #pragma target 3.0
    #include "Cube.cginc"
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

            half4 _First, _Second, _Third, _Flash;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 color : COLOR; SHADOW_COORDS(2) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = half4(Pick(v.color.rgb), v.color.a);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half a = i.color.a;
                half3 paint = i.color.rgb * (a < 0.125 ? 1 : Lin(a < 0.375 ? _First.rgb : a < 0.625 ? _Second.rgb : _Third.rgb));
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world), r = reflect(-view, n);
                half facing = saturate(dot(n, view)), shadow = SHADOW_ATTENUATION(i);
                half3 light = lerp(half3(0.34, 0.29, 0.24), half3(0.74, 0.76, 0.80), n.y * 0.5 + 0.5) + half3(1.0, 0.95, 0.87) * (0.85 * saturate(dot(n, WINDOW) * 0.85 + 0.15) * lerp(0.15, 1, shadow));
                half3 c = paint * light;
                half edge = pow(1 - facing, 5);
                c += (0.045 + 0.5 * edge) * (Panes(r) * 2.4 * lerp(0.4, 1, shadow) + 0.25 * saturate(r.y + 0.3));
                c += _Flash.rgb * (0.35 + paint) + _Flash.rgb * (_Flash.a * pow(1 - facing, 2) * 1.5);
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
