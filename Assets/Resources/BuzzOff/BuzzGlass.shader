// Window panes, the snow globe, jars, bulbs' glass: mostly what's mirrored in it.
Shader "Arena/BuzzGlass"
{
    Properties { _Team ("Colour", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Buzz.cginc"

            half4 _Team;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half3 light : TEXCOORD2; half4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.light = AirAt(v.uv1.x, float3(0, 1, 0));
                o.color = half4(Pick(v.color.rgb) * Pick(_Team.rgb), v.color.a);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half3 n = normalize(i.normal);
                if (dot(n, view) < 0) n = -n;
                half edge = pow(1 - saturate(dot(n, view)), 4);
                half3 glint, lamps = Lamps(i.world, n, view, half2(0.95, 1), glint);
                // Panes lie one behind the other, each with two sides: lit cases would be white, if every one of them were as bright as the light on it
                half lit = dot(i.light, 0.333);
                half3 c = min(Shine(reflect(-view, n), 0.05), 0.4) * (0.04 + 0.75 * edge) + glint + i.color.rgb * i.light * 0.06 / (1 + lit * (1.5 + 4 * lit));
                return Out(c, 0.07 + 0.45 * edge);
            }
            ENDCG
        }
    }
}
