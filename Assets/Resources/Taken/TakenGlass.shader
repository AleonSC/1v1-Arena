// The dome of the ship: a bubble with a pale blue tint, a bright edge and two hard highlights.
Shader "Taken/Glass"
{
    Properties { _Team ("Player's colour, and in w how bright it is inside", Vector) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, Zero One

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
                float3 v = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal), r = reflect(-v, n), hue = Hue(_Team.rgb * _Team.rgb);
                float edge = 1.0 - abs(dot(n, v)), rim = Crisp(edge, 0.74), line_ = Crisp(edge, 0.925), shine = Crisp(dot(r, normalize(float3(-0.45, 0.80, -0.40))), 0.90), low = Crisp(dot(r, normalize(float3(0.55, 0.55, 0.62))), 0.965);
                float3 c = lerp(lerp(hue, 1.0, 0.55), 1.0, max(shine, low)); c = lerp(c, lerp(hue, 1.0, 0.2), rim * (1.0 - shine)); c = lerp(c, 0.0, line_);
                float a = max(max(0.26, rim * 0.72), max(max(shine, low) * 0.95, line_));
                if (_TakenEyes.y > 0.5) { c = Thermal(0.30); a = 0.5; }
                return TakenOut(c, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
