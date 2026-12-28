// The stations, whatever lies on them, the hands and the signs. Paint and shine come with each corner (Art/Push/mesh.py):
//   colour = paint, and how open it is there; uv1 = smooth, metal, shines by itself, how much of the player's colour it takes
Shader "Belt/Solid"
{
    Properties
    {
        _Main ("Picture", 2D) = "white" {}
        _Tint ("Whose colour, and how much of it there is", Color) = (1, 1, 1, 0)
        _Kind ("0 plain, 1 a belt, 2 a plate with a word on it", Float) = 0
        _Run ("How far the belt has run; which word", Float) = 0
        _Glow ("How much it lights up", Float) = 0
    }

    CGINCLUDE
    #pragma target 3.0
    #include "Belt.cginc"
    #include "AutoLight.cginc"
    sampler2D _Main;
    half4 _Tint;
    float _Kind, _Run, _Glow;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float4 look : TEXCOORD1; };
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

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 look : TEXCOORD3;
                half4 color : COLOR;
                SHADOW_COORDS(4)
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv; o.look = v.look;
                o.color = half4(Pick(v.color.rgb), v.color.a);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world);
                Stuff s;
                s.paint = i.color.rgb; s.smooth = i.look.x; s.metal = i.look.y; s.open = i.color.a;
                if (_Tint.a > 0.5) s.paint *= lerp(half3(1, 1, 1), Lin(_Tint.rgb), i.look.w);
                half3 glow = s.paint * i.look.z;

                if (_Kind > 0.5 && _Kind < 1.5)
                {
                    // Rubber with ribs across it. uv.y runs along the belt in metres, uv.x from edge to edge. A pale seam now and then
                    float at = i.uv.y + _Run;
                    half soft = saturate(fwidth(at) * 12);
                    half rib = lerp(smoothstep(0.30, 0.42, abs(frac(at * 9) - 0.5)), 0.35, soft);
                    s.paint *= 1 - 0.42 * rib;
                    half edge = smoothstep(0.045, 0.035, min(i.uv.x, 1 - i.uv.x));
                    half arrow = abs(frac(at * 0.8 - abs(i.uv.x - 0.5) * 0.36) - 0.5);
                    s.paint = lerp(s.paint, half3(0.62, 0.50, 0.30), smoothstep(0.050, 0.035, arrow) * step(abs(i.uv.x - 0.5), 0.16) * 0.55);
                    s.paint = lerp(s.paint, half3(0.55, 0.42, 0.22), edge * 0.7);
                }
                if (_Kind > 1.5)
                {
                    // Four words across and four down, the first at the top left
                    float k = floor(_Run + 0.5);
                    float2 uv = (float2(fmod(k, 4), 3 - floor(k / 4)) + saturate(i.uv)) / 4;
                    half3 c = Lin(tex2D(_Main, uv).rgb);
                    s.paint = c;
                    glow += c * (0.10 + _Glow);
                }
                else glow += s.paint * _Glow;

                UNITY_LIGHT_ATTENUATION(shade, i, i.world);
                return Out(Lit(s, i.world, n, v, shade) + glow, 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            struct v2s { V2F_SHADOW_CASTER; };
            v2s vertShadow (appdata v) { v2s o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            half4 fragShadow (v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
