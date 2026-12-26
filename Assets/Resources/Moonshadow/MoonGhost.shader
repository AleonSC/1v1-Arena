// A ninja that isn't there: where a blink would end, where one was before a dodge, and the rival through the walls once time is running out.
Shader "Moonshadow/Ghost"
{
    Properties
    {
        _Color ("Colour", Vector) = (0.4, 0.8, 1, 1)
        _Body ("How much of it shows besides its edge", Float) = 0.12
        _Test ("Depth test", Float) = 4
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" }
        ZWrite Off
        ZTest [_Test]
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #define MOON_NINJA
            #include "Moon.cginc"

            float4 _Color;
            float _Body;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            v2f vert(MoonCorner v)
            {
                v2f o;
                MoonBend(v);
                o.world = v.vertex.xyz;
                o.normal = v.normal;
                o.pos = MoonSnap(mul(UNITY_MATRIX_VP, v.vertex));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.world);
                float rim = pow(1.0 - saturate(dot(normalize(i.normal), v)), 2.2);
                float bands = sin(i.world.y * 42.0 - _MoonWay.w * 7.0) > 0.0 ? 1.0 : 0.55;
                return float4(_Color.rgb, saturate((_Body + rim) * bands * _Color.a));
            }
            ENDCG
        }
    }
}
