// The beams of the torch and the headlights: a flat sheet of see-through paper in two lengths, as far as there's nothing in the way. The mesh only
// says where to look (a cone from its tip along +z).
Shader "Cause/Cone"
{
    Properties
    {
        _Color ("Colour, and in w how strong", Vector) = (1, 1, 1, 1)
        _Shape ("Slope of the sides, length, how much of that is the brighter part, where it starts", Vector) = (0.2, 10, 0, 0.02)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Front ZWrite Off ZTest Always
        Blend One OneMinusSrcColor // as if printed over it: what is bright already stays as it is

        Pass
        {
            CGPROGRAM
            // Or the Editor draws it plain light blue until it has been compiled.
            #pragma editor_sync_compilation
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Cause.cginc"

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

                // How far in from the tip the looks goes through it: the two parts of it, and none right in front of an eye that is in it.
                float first = dp + dv * t0, last = dp + dv * t1, near = min(first, last), most = max(first, last);
                float there = saturate((most - _Shape.w) * 40.0) * saturate((t1 - t0) * 30.0) * saturate(t0 * 5.0);
                float inner = Cut(-near, -_Shape.y * _Shape.z, 0.0);
                clip(there - 0.004);
                return CauseOut(_Color.rgb * (_Color.w * there * lerp(0.55, 1.0, inner)), 0.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
