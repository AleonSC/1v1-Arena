// Light that can be seen in the air: the ship's beam and the farmer's torch. The mesh only says where to look (a cone from its tip
// along +z); what's in it is added up along the way to whatever is behind.
Shader "Taken/Cone"
{
    Properties
    {
        _Color ("Colour, and in w how strong", Vector) = (1, 1, 1, 1)
        _Shape ("Slope of the sides, length, 1 for the beam, where it starts", Vector) = (0.2, 10, 0, 0.02)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Front ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha // it takes away some of what's behind, or a white wall would burn out

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Taken.cginc"

            float4 _Color, _Shape;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 screen : TEXCOORD1; float3 tip : TEXCOORD2; float3 axis : TEXCOORD3; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.screen = ComputeScreenPos(o.pos);
                o.tip = unity_ObjectToWorld._m03_m13_m23;
                o.axis = normalize(unity_ObjectToWorld._m02_m12_m22);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos, way = normalize(i.world - eye), axis = normalize(i.axis), to = eye - i.tip;
                float slope = _Shape.x, k = 1.0 + slope * slope;
                float behind = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen))) / max(dot(way, -UNITY_MATRIX_V[2].xyz), 0.05);
                // Where this look goes in and out of the cone.
                float dv = dot(way, axis), dp = dot(to, axis), a = 1.0 - k * dv * dv, b = dot(way, to) - k * dv * dp, c = dot(to, to) - k * dp * dp, d = b * b - a * c;
                if (d <= 0.0) discard;
                d = sqrt(d);
                float s = abs(a) < 1e-4 ? 1e-4 : a, t0 = (-b - d) / s, t1 = (-b + d) / s;
                if (t0 > t1) { float q = t0; t0 = t1; t1 = q; }
                if (a < 0.0) { if (dv > 0.0) t0 = t1, t1 = 1e4; else t1 = t0, t0 = -1e4; } // looking along it: only one of the two is on this side of the tip
                float ends = (_Shape.y - dp) / (abs(dv) < 1e-4 ? 1e-4 : dv);
                if (dv > 0.0) t1 = min(t1, ends); else t0 = max(t0, ends);
                t0 = max(t0, 0.02); t1 = min(t1, behind);
                if (t1 <= t0) discard;

                const int steps = 14;
                float each = (t1 - t0) / steps, at = t0 + each * Hash(float3(floor(i.pos.xy), 3.0)), sum = 0.0;
                [loop] for (int n = 0; n < steps; n++, at += each)
                {
                    float3 p = eye + way * at;
                    float along = dot(p - i.tip, axis);
                    if (along <= _Shape.w) continue;
                    float r = length(p - i.tip - axis * along) / (along * slope), soft = saturate(1.0 - r * r), much;
                    if (_Shape.z > 0.5)
                    {
                        // Rings run up it, dust hangs in it, and roofs stop it.
                        float2 plan = tex2Dlod(_TakenRoofs, float4((p.xz + FARM) / (2.0 * FARM), 0, 0)).rg;
                        float ring = pow(0.5 + 0.5 * sin(along * 3.1 + _TakenMoon.w * 9.0), 3.0);
                        much = (0.35 + 0.65 * soft + 0.9 * smoothstep(0.45, 0.95, r)) * saturate(1.06 - r) * 6.0 * (0.55 + 0.75 * ring);
                        much *= 0.70 + 0.6 * Noise(p * float3(1.6, 0.7, 1.6) + float3(0, _TakenMoon.w * -1.6, 0));
                        much *= 1.0 - plan.r * saturate((3.4 - p.y) * 3.0);
                    }
                    else much = soft * soft * (0.7 + 0.6 * Noise(p * 1.7 + _TakenMoon.w * 0.3)) / (0.25 + along * along * 0.10) * saturate(1.0 - along / _Shape.y);
                    sum += much * each;
                }
                float3 light = Pick(_Color.rgb) * (_Color.w * sum * (1.0 - 0.92 * _TakenEyes.y));
                float3 seen = TakenOut(light, 0.0).rgb;
                return float4(seen, saturate(max(seen.r, max(seen.g, seen.b)) * (_Shape.z > 0.5 ? 0.4 : 1.0)));
            }
            ENDCG
        }
    }
    Fallback Off
}
