// Everything solid: blades, launchers, the stadium. A vertex colour is the paint; its alpha says how much of the player's
// colour goes over it (see Art/Ripcord/base.py).
Shader "Arena/Ripcord Solid"
{
    Properties
    {
        _Tint ("The player's colour. Alpha: how brightly what glows does", Color) = (1, 1, 1, 1)
        _Look ("Smooth, metal, how much it glows, stands apart from the stage", Vector) = (0.6, 0, 0, 0)
        _Flash ("Light over all of it", Color) = (1, 1, 1, 0)
        _Edge ("Light from behind", Color) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Rip.cginc"

            half4 _Tint, _Flash, _Edge;
            float4 _Look;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                half3 base = Pick(i.color.rgb);
                base *= lerp(half3(1, 1, 1), Lin(_Tint.rgb), i.color.a);
                half away = 1 - saturate(dot(n, view));
                half3 c = Lit(base, _Look.x, _Look.y, i.world, n, view, 1);
                c = lerp(c, base * _Look.z * _Tint.a * (1.15 - 0.5 * away) + base * 0.06, saturate(_Look.z * 10));
                c += Lin(_Edge.rgb) * (_Edge.a * away * away);
                c = lerp(c, Stage(c), 1 - _Look.w);
                c = lerp(c, Lin(_Flash.rgb) * 1.6, _Flash.a * (0.5 + 0.5 * away));
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
