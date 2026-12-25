// Thin things that let the light through: banks of mist between the pillars, streaks of wind, the arc of a stick, spray.
// _Kind 0: a bank of mist, on a big flat sheet. 1: anything else; its shape is in the mesh's colours, fading to its edges.
Shader "Arena/Wire Veil"
{
    Properties
    {
        _Kind ("0 mist, 1 streak", Float) = 0
        _Tint ("Colour, and how much of it", Color) = (1, 1, 1, 1)
        _Drift ("Mist: how fast it goes along x and z, how fine it is, where in it", Vector) = (0.2, 0.05, 0.05, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Wire.cginc"

            float _Kind;
            half4 _Tint;
            float4 _Drift;

            struct appdata { float4 vertex : POSITION; half4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                if (_Kind > 0.5) return Out(Lin(_Tint.rgb) * 1.15, i.color.a * _Tint.a);
                float3 to = i.world - _WorldSpaceCameraPos;
                float far = length(to);
                float3 way = to / max(far, 1e-3);
                float3 p = float3((i.world.x + _WireSun.w * _Drift.x) * _Drift.z, _Drift.w + _WireSun.w * 0.02, (i.world.z + _WireSun.w * _Drift.y) * _Drift.z);
                float bank = Rough(p) * 0.75 + Noise(p * 7) * 0.25;
                half a = smoothstep(0.40, 0.74, bank) * _Tint.a;
                a *= saturate(abs(way.y) * 5) * smoothstep(6, 16, far) * smoothstep(150, 90, length(i.world.xz)); // never seen edge on, never in one's face
                half3 c = Morning(float3(way.x, 0.10, way.z)) * 1.02 + half3(0.10, 0.09, 0.07) * bank;
                return Out(c * Lin(_Tint.rgb), a);
            }
            ENDCG
        }
    }
    Fallback Off
}
