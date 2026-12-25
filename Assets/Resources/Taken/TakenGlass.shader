// The dome of the ship: glass that mostly shows its edges and the sky.
Shader "Taken/Glass"
{
    Properties { _Team ("Player's colour, and in w how bright it is inside", Vector) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Taken.cginc"

            float4 _Team;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal), r = reflect(-v, n), team = Pick(_Team.rgb);
                float edge = pow(1.0 - saturate(dot(n, v)), 3.0), f = 0.05 + 0.95 * edge;
                float3 c = TakenHeaven(normalize(float3(r.x, max(r.y, 0.02), r.z))) * (3.0 * f) + _TakenMoonLook.rgb * (TakenGloss(n, v, _TakenMoon.xyz, 0.10) * 0.10);
                c += team * (_Team.w * (0.035 + 0.55 * edge));
                float a = 0.10 + 0.55 * edge;
                if (_TakenEyes.y > 0.001) c = lerp(c, Thermal(0.30) * a, _TakenEyes.y);
                return float4(TakenOut(c, 1.0).rgb, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
