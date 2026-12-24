// The control room's window: mostly what it mirrors.
Shader "Arena/Crash Glass"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Crash.cginc"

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
                half edge = pow(1 - abs(dot(n, view)), 4);
                half3 c = Around(i.world, reflect(-view, n), 0.5) * (0.05 + 0.6 * edge) + half3(0.004, 0.008, 0.01);
                return Over(Calm(c), 0.12 + edge * 0.4, 0.05);
            }
            ENDCG
        }
    }
}
