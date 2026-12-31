// What's to be seen through the wormhole: a throat that winds away behind the front door. It says that it's far off, so that the mail in there can be drawn after it, in front of it.
Shader "Arena/DenWormHole"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry-1" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Worm.cginc"

            float4 _WormAxis; // the way it goes, for whoever looks

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = UnityObjectToClipPos(vertex);
                return o;
            }

            half4 frag (v2f i, out float depth : SV_Depth) : SV_Target
            {
                float size = _WormHole.x, now = _WormHole.w;
                float2 q = (i.world.xy - _WormAt.xy) / _WormHole.yz;
                float r = length(q), a = atan2(q.y, q.x), brim = size * WormEdge(a);
                if (size < 0.004 || r > brim) discard;
                float3 inner = _WormIn.rgb, outer = _WormOut.rgb, axis = _WormAxis.xyz;
                float3 ray = normalize(i.world - _WorldSpaceCameraPos), p = i.world, u = normalize(cross(axis, float3(0, 1, 0))), v = cross(u, axis);
                float4 end = mul(UNITY_MATRIX_VP, float4(i.world + ray * 9, 1));
                depth = end.z / end.w;
                #if defined(SHADER_API_GLCORE) || defined(SHADER_API_GLES3)
                depth = depth * 0.5 + 0.5;
                #endif
                // The way in goes on until it meets the wall.
                float d = 0;
                float2 at = 0;
                [loop] for (int k = 0; k < 70; k++)
                {
                    float3 off = p - _WormAt.xyz;
                    d = dot(off, axis);
                    float2 bend = 0.10 * d * float2(sin(d * 1.3 - now * 1.9), cos(d * 1.1 - now * 1.6)) / (1 + 0.35 * abs(d));
                    at = float2(dot(off, u), dot(off, v)) - bend;
                    float room = _WormHole.y * size * (0.16 + 0.84 / (1 + 0.95 * max(d, 0))) - length(at);
                    if (room < 0.003 && d > 0.02 || d > 9) break;
                    p += ray * clamp(room * 0.8, 0.012, 0.35);
                }
                d = max(d, 0);
                float deep = log(1 + 2.2 * d), wind = atan2(at.y, at.x) + 2.6 * deep - _WormTurn.x * 1.5, run = deep * 2.2 - _WormTurn.z * 2.1;
                float s = WormCloud(wind, run, 6), fine = WormCloud(wind + s * 1.2, run * 2.3 + 7, 14), thread = pow(saturate(1 - abs(s - 0.47) * 6.5), 3) * (0.35 + 1.3 * fine);
                float3 c = lerp(inner * 0.16, outer * 0.42, smoothstep(0.30, 0.66, s)) + lerp(inner, outer, fine) * thread * 1.5 + float3(0.8, 0.95, 1) * pow(fine, 9) * 9;
                c *= 0.75 + 1.1 * exp(-d * 1.1);
                c += (inner + outer + 0.2) * (0.7 * smoothstep(3.0, 9.0, d) + _WormTurn.w * exp(-3.5 * r / max(size, 0.05)) * 1.6);
                c += (inner * 1.2 + float3(0.25, 0.3, 0.35)) * exp(-(brim - r) * 30) * 0.9;
                return WormLit(c * smoothstep(0.0, 0.25, size));
            }
            ENDCG
        }
    }
}
