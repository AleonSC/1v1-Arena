// Things of light and air: where a pounce comes down, dust, sparkles, hearts, feathers. _Shape says which.
Shader "Cats/Mark"
{
    Properties
    {
        _Color ("Colour and how strong", Vector) = (1, 1, 1, 1)
        _Shape ("0 a ring on the ground, 1 a soft puff, 2 a sparkle, 3 a heart, 4 a feather, 5 a drop, 6 a petal; how far along", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Offset -1, -1

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Cats.cginc"

            float4 _Color, _Shape;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };

            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                if (_Shape.x < 0.5)
                {
                    // The ring counts as nearer than it is, or long grass would hide it. The cat is nearer still.
                    float3 way = _WorldSpaceCameraPos - o.world;
                    float4 near = mul(UNITY_MATRIX_VP, float4(o.world + way * min(0.9 / max(length(way), 1e-3), 0.45), 1.0));
                    o.pos.z = near.z / near.w * o.pos.w;
                }
                o.uv = uv * 2.0 - 1.0;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 q = i.uv;
                float r = length(q), w = max(fwidth(r), 1e-4), a = 0.0, t = _CatsSun.w;
                float3 c = Pick(_Color.rgb);
                if (_Shape.x < 0.5) // y: how far wound up, z: 1 when it would hit
                {
                    float turn = atan2(q.y, q.x), dash = lerp(smoothstep(-0.2, 0.2, sin(turn * 6.0 + t * 1.5)), 1.0, _Shape.z);
                    a = saturate((0.09 - abs(r - 0.86)) / w * 0.7 + 0.3) * dash + saturate((_Shape.y * 0.74 - r) / w + 0.5) * 0.28;
                    c *= 1.0 + 1.2 * _Shape.z;
                }
                else if (_Shape.x < 1.5) a = pow(saturate(1.0 - r), 1.6) * (0.55 + 0.9 * Noise(float3(q * 2.6 + _Shape.w * 9.0, _Shape.w * 5.0)));
                else if (_Shape.x < 2.5) { a = saturate(exp(-abs(q.x * q.y) * 90.0) * pow(saturate(1.0 - r), 1.5) + exp(-r * r * 40.0)); c *= 1.0 + 3.0 * a; }
                else if (_Shape.x < 3.5)
                {
                    float2 h = float2(abs(q.x) * 1.15, -q.y * 1.1 + 0.18 - 0.0);
                    h.y = -h.y;
                    float d = length(float2(h.x, h.y - 0.72 * sqrt(max(h.x, 0.0)) + 0.18)) - 0.62;
                    a = saturate(-d / max(fwidth(d), 1e-4) + 0.5); c *= 1.0 + 0.6 * saturate(q.y);
                }
                else if (_Shape.x < 4.5) { float d = abs(q.x) - 0.34 * sqrt(saturate(1.0 - q.y * q.y)) * (0.8 + 0.2 * sin(q.y * 22.0 + abs(q.x) * 14.0)); a = saturate(-d / w * 0.7 + 0.5); c *= 0.75 + 0.4 * smoothstep(0.02, 0.06, abs(q.x)); }
                else if (_Shape.x < 5.5) { a = saturate((0.8 - r) / w + 0.5) * (0.35 + 0.5 * r); c += pow(saturate(1.0 - length(q - float2(-0.25, 0.3)) * 2.0), 2.0) * 2.0; }
                else { float d = abs(q.x) - 0.55 * sqrt(saturate(1.0 - q.y * q.y)) * (0.7 + 0.3 * q.y); a = saturate(-d / w * 0.7 + 0.5); }
                if (_Shape.x > 0.5 && (_Shape.x < 1.5 || _Shape.x > 3.5)) c *= CatsAround(float3(0, 1, 0)) + _CatsSunLook.rgb * 0.45;
                return CatsOut(c, saturate(a * _Color.a));
            }
            ENDCG
        }
    }
    Fallback Off
}
