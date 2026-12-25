// The balcony, what stands on it, and what stands on the roofs. The paint is in the vertices.
//   color.a = 0 dull, up to 0.5 shiny, 1 glows by itself. _Look = a tint, and its strength in alpha
Shader "Arena/Updraft Solid"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Sun ("How much of the sun gets here: below 0 it is looked up", Float) = -1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Fold.cginc"

            half4 _Tint;
            float _Sun;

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
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half3 n = normalize(i.normal);
                if (dot(n, view) < 0) n = -n;
                half3 base = Pick(i.color.rgb) * Lin(_Tint.rgb);
                half shiny = saturate(i.color.a * 2) * step(i.color.a, 0.75), glows = saturate(i.color.a * 4 - 3);
                half sun = _Sun < 0 ? Sunny(i.world, n) : _Sun;
                half3 c = Lit(base, i.world, n, sun, 1);
                // The sun comes from behind most things here: a bright edge.
                half away = 1 - saturate(dot(n, view));
                c += SUNLIGHT * base * (sun * away * away * saturate(dot(-view, SUN) * 0.6 + 0.4) * 0.35);
                float3 r = reflect(-view, n);
                c += (Sky(normalize(float3(r.x, abs(r.y) + 0.02, r.z))) * (0.10 + 0.75 * pow(away, 4)) + SUNLIGHT * 2.5 * pow(saturate(dot(r, SUN)), 60) * sun) * shiny;
                c = lerp(c, base * 2.6, glows);
                return Out(Haze(c, i.world), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
