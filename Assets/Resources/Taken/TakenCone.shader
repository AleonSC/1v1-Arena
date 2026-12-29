// Light that can be seen in the air: the ship's beam and the farmer's torch. The mesh only says where to look (a cone from its tip
// along +z); it's one flat patch of colour over whatever is behind it, with rays and rings drawn on its skin.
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
        Blend SrcAlpha OneMinusSrcAlpha, Zero One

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
                o.tip = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                o.axis = normalize(mul((float3x3)unity_ObjectToWorld, float3(0, 0, 1)));
                return o;
            }

            // The skin of the beam at one spot: rays down it, rings that run up it.
            float Skin(float3 p, float3 tip, float3 axis)
            {
                float3 off = p - tip; float along = dot(off, axis);
                float turn = atan2(off.z, off.x) / 6.2832 + 0.5, ray = abs(frac(turn * 13.0 + 0.15 * _TakenMoon.w) - 0.5) * 2.0, thick = 0.16 + 0.22 * Hash(float3(floor(turn * 13.0 + 0.15 * _TakenMoon.w), 1.0, 2.0));
                float ring = abs(frac(along * 0.55 + _TakenMoon.w * 1.4) - 0.5) * 2.0;
                return max(step(ray, thick), step(ring, 0.16)) * step(_Shape.w, along);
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
                // It starts at the hatch, and ends where it's told to.
                float slow = abs(dv) < 1e-4 ? 1e-4 : dv, ends = (_Shape.y - dp) / slow, starts = (_Shape.w - dp) / slow;
                if (dv > 0.0) { t1 = min(t1, ends); t0 = max(t0, starts); } else { t0 = max(t0, ends); t1 = min(t1, starts); }
                bool inside = t0 <= 0.02;
                t0 = max(t0, 0.02); t1 = min(t1, behind);
                if (t1 <= t0) discard;

                float3 hue = Hue(_Color.rgb * _Color.rgb), look; float much;
                if (_Shape.z > 0.5)
                {
                    // Roofs stop it.
                    float3 p = eye + way * t0, q = eye + way * t1;
                    float2 plan = tex2Dlod(_TakenRoofs, float4((p.xz + FARM) / (2.0 * FARM), 0, 0)).rg;
                    if (plan.r > 0.5 && p.y < 3.2 && !inside) discard;
                    float on = step(0.012, _Color.w), front = inside ? 0.0 : Skin(p, i.tip, axis), back = t1 < behind - 0.01 ? Skin(q, i.tip, axis) : 0.0;
                    float thick = saturate((t1 - t0) / (2.0 * slope * max(dot(p - i.tip, axis), 0.5)) * 1.6); // little at its edges
                    look = lerp(hue, 1.0, 0.12 + 0.18 * back); look = lerp(look, 1.0, front * 0.85);
                    much = on * (inside ? 0.20 + 0.25 * back : lerp(0.94, 0.52, saturate(thick * 3.0 - 0.15)) + 0.36 * front);
                    much = max(much, (1.0 - on) * saturate(_Color.w * 60.0) * 0.16 * step(0.3, thick));
                }
                else
                {
                    // The torch: a pale wedge that ends in strokes. For whoever holds it, hardly anything.
                    float far = max(dot(eye + way * t0 - i.tip, axis), 0.0), wedge = saturate((t1 - t0) * 1.6 / max(slope * far, 0.15));
                    look = lerp(hue, 1.0, 0.45);
                    much = saturate(_Color.w * 8.0) * (inside ? 0.04 : 0.40 * step(0.30, wedge) * saturate(1.3 - far / _Shape.y * 1.6));
                }
                return TakenOut(look, saturate(much) * (1.0 - 0.9 * _TakenEyes.y));
            }
            ENDCG
        }
    }
    Fallback Off
}
