// The sky, on the inside of a big ball: a storm: banks of cloud that roll over each other, lit by whatever goes off below.
Shader "Arena/Sunder Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Sunder.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.way = world - _WorldSpaceCameraPos;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.way);
                half3 c = Dusk(way);
                float2 f = way.xz / (abs(way.y) + 0.34);
                float t = _SunderSun.w;
                float2 bend = float2(Noise(f * 1.1 + t * 0.03), Noise(f * 1.1 + 9)) * 1.3;
                float bank = Clouds(f * float2(1.3, 2) + bend + t * 0.05), wisp = Clouds(f * float2(2.2, 5) - bend * 1.6 + 4);
                c *= 0.55 + 1.5 * smoothstep(0.34, 0.72, bank);
                c += half3(0.075, 0.062, 0.092) * smoothstep(0.52, 0.78, wisp) * smoothstep(0, 0.3, way.y + 0.1);
                return Out(Stage(c), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
