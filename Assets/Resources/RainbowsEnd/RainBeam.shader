// Light that only adds: the beam that stands in the pot, gusts of wind, rings.
Shader "Arena/Rain Beam"
{
    Properties
    {
        _Color ("Light", Color) = (1, 1, 1, 1)
        _Shape ("0 beam in all colours, 1 streak of wind, 2 ring", Float) = 0
        _Fill ("Ring: how far it has got", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Rainbow.cginc"

            half4 _Color;
            float _Shape, _Fill;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.uv = v.uv;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _RainSun.w, x = uv.x * 2 - 1;
                half3 c = Lin(_Color.rgb) * _Color.a;
                if (_Shape < 0.5)
                {
                    half3 hue = saturate(half3(1.4 - abs(x + 0.75) * 2.0, 1.25 - abs(x + 0.02) * 2.0, 1.35 - abs(x - 0.7) * 2.0));
                    half a = pow(saturate(1 - x * x), 1.6) * pow(saturate(1 - uv.y), 1.7) * saturate(uv.y * 14);
                    a *= 0.75 + 0.4 * Noise(float2(x * 7 + t * 0.12, uv.y * 3 - t * 0.35));
                    c *= lerp(hue, half3(1, 0.95, 0.8), 0.25) * a * smoothstep(5, 22, length(i.world.xz - _WorldSpaceCameraPos.xz)); // not in the way of whoever is there
                }
                else if (_Shape < 1.5) c *= saturate(1 - x * x) * sin(saturate(uv.y) * 3.1416) * smoothstep(2, 7, length(i.world - _WorldSpaceCameraPos));
                else
                {
                    float r = length(uv - 0.5) * 2, w = lerp(0.2, 0.05, _Fill);
                    c *= smoothstep(w, 0, abs(r - lerp(0.3, 0.94, _Fill))) * (1 - _Fill);
                }
                return half4(c, 1); // as it is in either colour space: over a bright sky that comes to much the same
            }
            ENDCG
        }
    }
    Fallback Off
}
