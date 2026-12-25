// Light on nothing at all, on sheets the game puts up: the ring of light round a lantern (0), the trail of a blade (1: along
// its u, the edge at v = 1), and rings on the ground (2).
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
                if (_Shape < 0.5)
                {
                    // A ring of light faces whoever looks, a little on this side of what makes it.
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
                float2 q = i.uv * 2.0 - 1.0;
                float r = length(q), a;
                if (_Shape < 0.5) { float k = saturate(1.0 - r); a = k * k * (0.35 + 0.65 * k * k); }
                else if (_Shape < 1.5) a = i.uv.x * i.uv.x * (0.12 + 0.88 * pow(i.uv.y, 3.0)) * smoothstep(1.02, 0.94, i.uv.y) * i.color.a;
                else a = smoothstep(0.12, 0.0, abs(r - 0.82)) + 0.10 * smoothstep(0.82, 0.5, r);
                return float4(c.rgb * (a * c.a), 1.0);
            }
            ENDCG
        }
    }
}
