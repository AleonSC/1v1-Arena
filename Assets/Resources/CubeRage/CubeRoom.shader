// The classroom. Its light was worked out in Blender (Art/CubeRage/room.py) and is on a picture of its own, by the second texture
// coordinates. The only light of Unity's own is there for shadows: those of the two players and what they throw about.
//   colour.rgb = paint
Shader "Arena/CubeRoom"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Texture", 2D) = "white" {}
        [NoScaleOffset] _Light ("Light, as sqrt(light / 4)", 2D) = "gray" {}
        _Look ("Smoothness, shines by itself, how strongly", Vector) = (0.2, 0, 1, 0)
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

            sampler2D _MainTex, _Light;
            float4 _Look;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; half4 color : COLOR; SHADOW_COORDS(3) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = float4(v.uv, v.uv1);
                o.color = half4(Pick(v.color.rgb), 1);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 paint = i.color.rgb * Lin(tex2D(_MainTex, i.uv.xy).rgb);
                if (_Look.y > 0.5) return Out(paint * _Look.z, 1);
                half3 light = tex2D(_Light, i.uv.zw).rgb;
                light *= light * 4;
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                // The daylight is only part of it: a shadow is never black.
                half lit = lerp(1, lerp(0.42, 1, SHADOW_ATTENUATION(i)), saturate(dot(n, WINDOW) * 1.6));
                half3 c = paint * light * lit;
                half3 r = reflect(-view, n);
                half facing = saturate(dot(n, view)), shine = _Look.x * _Look.x * (0.10 + 0.9 * pow(1 - facing, 4));
                c += light * lit * shine * (0.35 + 2.2 * smoothstep(0.55, 1, dot(r, WINDOW)));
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
