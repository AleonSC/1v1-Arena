// Panes, and the ice round a frozen mallet: mostly what they mirror. _Tint.a = how thick they look.
Shader "Arena/HockeyGlass"
{
    Properties { _Tint ("Colour", Color) = (0.8, 0.95, 1, 0.06) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Hockey.cginc"

            half4 _Tint;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                half edge = pow(1 - abs(dot(n, view)), 3);
                half3 body = Lin(_Tint.rgb) * AirLight(i.world, n) * _Tint.a * 0.9;
                half3 c = body + Around(i.world, reflect(-view, n), 1.5) * (0.04 + 0.4 * edge) + Lin(_Tint.rgb) * edge * _Tint.a * 0.8;
                return Over(Calm(c), saturate(_Tint.a * 0.75 + edge * 0.2), 0.03);
            }
            ENDCG
        }
    }
}
