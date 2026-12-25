// The panes of the railing, and the door.
Shader "Arena/Updraft Glass"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Fold.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half3 n = normalize(i.normal);
                if (dot(n, view) < 0) n = -n;
                float f = 0.05 + 0.7 * pow(1 - saturate(dot(n, view)), 4);
                float3 r = reflect(-view, n);
                r.y = abs(r.y) + 0.02;
                half3 c = Sky(normalize(r)) * f + half3(0.010, 0.022, 0.024);
                // Dust that catches the light behind it.
                c += HORIZON * (0.05 + 0.07 * Noise(i.world.xy * 4)) * pow(saturate(dot(-view, SUN)), 5);
                return Out(c, saturate(f + 0.08));
            }
            ENDCG
        }
    }
    Fallback Off
}
