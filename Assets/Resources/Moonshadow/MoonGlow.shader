// Light on nothing at all, on sheets the game puts up: the ring of light round a lantern (0), the trail of a blade (1: along
// its u, the edge at v = 1), rings on the ground (2), a glint of steel (3), the ring that goes out from a hard blow (4) and the
// streak behind something thrown (5: along its x, the front at u = 1).
// Each is painted in thirty-two dots across, and in few shades.
Shader "Moonshadow/Glow"
{
    Properties { _Color ("Colour", Vector) = (1, 1, 1, 1) _Shape ("Shape", Float) = 0 }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Cull Off
        ZWrite Off
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Moon.cginc"

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
            UNITY_INSTANCING_BUFFER_END(Props)
            float _Shape;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                if (_Shape > 4.5)
                {
                    // Turns round its own length to whoever looks, and never gets thinner than a dot or two of the picture.
                    float3 at = mul(unity_ObjectToWorld, float4(v.vertex.x, 0.0, 0.0, 1.0)).xyz, to = _WorldSpaceCameraPos - at;
                    float3 side = cross(mul((float3x3)unity_ObjectToWorld, float3(1.0, 0.0, 0.0)), to);
                    float wide = max(length(mul((float3x3)unity_ObjectToWorld, float3(0.0, 1.0, 0.0))), length(to) * 0.009);
                    at += side * (v.vertex.y * wide / max(length(side), 1e-4));
                    o.pos = mul(UNITY_MATRIX_VP, float4(at, 1.0));
                }
                else if (_Shape < 0.5 || _Shape > 2.5)
                {
                    // These face whoever looks, a little on this side of what makes them.
                    float3 at = mul(unity_ObjectToWorld, float4(0.0, 0.0, 0.0, 1.0)).xyz, to = normalize(_WorldSpaceCameraPos - at);
                    float size = length(mul((float3x3)unity_ObjectToWorld, float3(1.0, 0.0, 0.0)));
                    at += to * 0.22 + (UNITY_MATRIX_V[0].xyz * v.vertex.x + UNITY_MATRIX_V[1].xyz * v.vertex.y) * size;
                    o.pos = mul(UNITY_MATRIX_VP, float4(at, 1.0));
                }
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 c = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                float2 q = (_Shape > 0.5 && _Shape < 1.5 ? i.uv : (floor(i.uv * 32.0) + 0.5) / 32.0) * 2.0 - 1.0;
                float r = length(q), a;
                if (_Shape < 0.5) { float k = saturate(1.0 - r); a = k * k * (0.35 + 0.65 * k * k); }
                else if (_Shape < 1.5)
                {
                    // Wide behind the blade and gone at its own tail, with a thin bright line where the point went.
                    float thin = lerp(0.55, 0.0, i.uv.x), y = saturate((i.uv.y - thin) / (1.0 - thin));
                    a = i.uv.x * i.uv.x * (0.10 + 0.70 * y * y * y) * smoothstep(1.02, 0.95, i.uv.y) * step(thin, i.uv.y);
                    a += 1.5 * i.uv.x * i.uv.x * i.uv.x * smoothstep(0.88, 0.97, i.uv.y) * smoothstep(1.02, 0.97, i.uv.y);
                    a *= i.color.a;
                }
                else if (_Shape > 4.5)
                {
                    float u = (floor(i.uv.x * 16.0) + 0.5) / 16.0, y = abs(i.uv.y * 2.0 - 1.0);
                    a = u * u * (0.45 + 0.75 * step(y, 0.5));
                }
                else if (_Shape > 3.5) a = smoothstep(0.16, 0.0, abs(r - 0.8)) * smoothstep(1.0, 0.8, r);
                else if (_Shape > 2.5)
                {
                    // Four points, the ones to the sides longer
                    float2 s = abs(q);
                    float k = saturate(1.0 - r);
                    a = k * k * k * k * 1.5 + step(s.y, 0.05) * pow(saturate(1.0 - s.x), 2.0) + 0.7 * step(s.x, 0.05) * pow(saturate(1.0 - s.y * 1.6), 2.0);
                }
                else a = smoothstep(0.12, 0.0, abs(r - 0.82)) + 0.10 * smoothstep(0.82, 0.5, r);
                a = floor(a * 12.0 + 0.5) / 12.0;
                return float4(c.rgb * (a * c.a), 1.0);
            }
            ENDCG
        }
    }
}
