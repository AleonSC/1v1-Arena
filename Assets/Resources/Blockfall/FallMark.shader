// The marks on the pile where something is about to land, and the outline of a piece that somebody is aiming. _Tint: colour and how
// clearly it shows. _Team.x: how close it is (0 to 1), y: 0 it lands right here, 1 it stops higher up, 2 an outline; z: 1 at the last
// moment; w: 1 for a piece that was called.
Shader "Blockfall/Mark"
{
    Properties
    {
        _Tint ("Tint", Vector) = (1, 1, 1, 1)
        _Team ("What it says", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off
        Offset -1, -1
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Fall.cginc"

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Team)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 q : TEXCOORD1; float4 tint : TEXCOORD2; float4 team : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_SETUP_INSTANCE_ID(v);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.q = v.uv;
                o.tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Tint);
                o.team = UNITY_ACCESS_INSTANCED_PROP(Props, _Team);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 e = abs(i.q);
                float r = max(e.x, e.y), soft = max(fwidth(r), 0.004), kind = i.team.y, near = i.team.x, haste = i.team.z;
                float3 c = Pick(i.tint.rgb);
                float a = 0.0, bright = 1.0;
                float frame = smoothstep(0.86 - soft, 0.86 + soft, r) * (1.0 - smoothstep(0.97 - soft, 0.97 + soft, r));
                float corner = frame * step(0.45, min(e.x, e.y));
                if (kind < 0.5)
                {
                    // A square that closes in: when it is full, the block is there.
                    if (near <= 0.0) { a = max(corner * 0.75, frame * 0.28); near = -1.0; }
                    float edge = 1.0 - near, body = smoothstep(edge - soft, edge + soft, r);
                    float stripes = smoothstep(0.42, 0.58, abs(frac((i.q.x + i.q.y) * 1.5 - _FallTime.x * (0.4 + 1.6 * haste)) * 2.0 - 1.0));
                    a = max(frame * 0.95, body * lerp(0.16 + 0.12 * stripes, 0.34 + 0.34 * stripes, haste) * step(r, 0.97));
                    a = max(a, exp(-abs(r - edge) * 26.0) * 0.75 * step(r, 0.97));
                    bright = 1.1 + 1.6 * haste * (0.6 + 0.4 * sin(_FallTime.x * 26.0));
                    if (i.team.w > 0.5) { float chevron = frac((abs(i.q.x) + i.q.y) * 1.6 + _FallTime.x * 2.2); a = max(a, smoothstep(0.55, 0.65, chevron) * 0.5 * step(r, 0.97)); bright += 0.5; }
                }
                else if (kind < 1.5) a = max(corner, frame * 0.30) * 0.9;
                else
                {
                    float lines = smoothstep(0.80, 0.95, frac(i.world.y * 3.0 - _FallTime.x * 1.6));
                    a = max(frame * 0.85, 0.10 + 0.12 * lines);
                    bright = 1.5;
                }
                a *= i.tint.a;
                c = FallHaze(c * bright, i.world);
                return float4(FallOut(c, 1.0).rgb * a, a * 0.92);
            }
            ENDCG
        }
    }
    Fallback Off
}
