// What a player falls apart into, and comes together from: little cubes, each of which hangs on a bone. NeonBody.cs builds the mesh.
//   vertex = where in the cube (-1..1), uv = where the cube is on the body before it is bent, uv1 = bone, size, and two dice
Shader "Arena/Neon Bits"
{
    Properties
    {
        _Team ("Whose", Vector) = (1, 1, 1, 1)
        _Fly ("Seconds; 1 apart, -1 together; the push", Vector) = (0, 1, 0, 0)
        _Push ("Which way, and how hard", Vector) = (0, 0, 0, 0)
        _From ("Where from", Vector) = (0, 0, 0, 0)
        _Flip ("Up or down", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Neon.cginc"
            float4 _Team, _Fly, _Push, _From;
            float _Flip;
            float4x4 _Bones[17];
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 at : TEXCOORD0; float4 more : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 own : TEXCOORD0; float3 normal : TEXCOORD1; float3 world : TEXCOORD2; float2 burn : TEXCOORD3; };

            float3 Spin(float3 v, float3 axis, float a) { float s = sin(a), c = cos(a); return v * c + cross(axis, v) * s + axis * dot(axis, v) * (1 - c); }

            v2f vert(appdata v)
            {
                v2f o;
                float3 at = mul(_Bones[(int)v.more.x], float4(v.at.xyz, 1)).xyz;
                float a = v.more.z, b = v.more.w, t, size = v.more.y;
                float3 out_ = normalize(at - _From.xyz + float3(a - 0.5, 0.15, b - 0.5) * 0.35), axis = normalize(float3(a - 0.5, b - 0.3, frac(a * 7.7) - 0.5)), p;
                if (_Fly.y > 0)
                {
                    // Apart: a burst from where it was hit, and then they rain down, bounce once and go out
                    t = max(0, _Fly.x - distance(at, _From.xyz) * 0.10);
                    float slow = (1 - exp(-t * 1.9)) / 1.9;
                    float3 vel = out_ * (1.2 + 4.2 * a * a) + _Push.xyz * (0.25 + 0.75 * b) * _Push.w;
                    p = at + vel * slow; p.y += (1.2 + 2.0 * b) * slow - 2.6 * t * t * (0.55 + 0.45 * a);
                    float low = 0.03 + size; p.y = p.y < low ? low + abs(p.y - low) * 0.22 * exp(-t) : p.y;
                    size *= smoothstep(2.9, 1.1, t * (0.8 + 0.5 * a)) * smoothstep(0, 0.05, _Fly.x);
                    o.burn = float2(exp(-t * 3.5) * 1.3 + 0.75 * exp(-t * 0.7) + 0.1, 1);
                }
                else
                {
                    // Together: they stream in from above and all round, the feet first
                    t = saturate((_Fly.x - at.y * 0.42 - a * 0.25) / 0.55);
                    float left = 1 - t; left *= left;
                    float3 far = float3(cos(b * 6.283 + left * 3), 0.8 + 2.2 * a, sin(b * 6.283 + left * 3)) * float3(1.7, 1, 1.7);
                    p = at + far * left;
                    size *= smoothstep(0, 0.2, t) * smoothstep(1.35, 1.0, (_Fly.x - at.y * 0.42 - a * 0.25) / 0.55);
                    t = left * 3;
                    o.burn = float2(1.6, 1);
                }
                float3 q = Spin(v.vertex.xyz, axis, t * (4 + 9 * b));
                o.normal = Spin(v.normal, axis, t * (4 + 9 * b));
                o.own = v.vertex.xyz;
                p += q * size;
                o.world = p;
                p.y *= _Flip;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 q = abs(i.own);
                float mid = max(min(q.x, q.y), min(max(q.x, q.y), q.z)); // the second longest: near 1 along the edges
                half edge = smoothstep(0.62, 0.86, mid);
                half3 team = Pick(_Team.rgb), n = normalize(i.normal);
                half3 c = half3(0.012, 0.014, 0.017) * (1 + n.y) + team * (edge * i.burn.x + 0.10 * i.burn.x) + Lamps(i.world, n) * 0.03;
                c = lerp(c, half3(3, 3, 3), saturate(i.burn.x - 1.9) * edge);
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
