// What a lamp looks like to somebody it shines at: a flat star in two colours, always turned to the camera. The mesh is any quad; its middle is the lamp.
Shader "Cause/Flare"
{
    Properties
    {
        _Color ("Colour of the points, and in w how far out they are lit", Vector) = (1, 0, 0, 1)
        _Shape ("How big in metres, how many points, how far it has turned, how sharp they are", Vector) = (1, 8, 0, 0.5)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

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

            struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 mid = unity_ObjectToWorld._m03_m13_m23, eye = _WorldSpaceCameraPos - mid;
                // A little towards the camera, out of the lamp itself.
                float3 seen = mul(UNITY_MATRIX_V, float4(mid + normalize(eye) * min(0.30, length(eye) * 0.5), 1.0)).xyz;
                o.at = vertex.xy * 2.0;
                o.pos = mul(UNITY_MATRIX_P, float4(seen + float3(o.at * _Shape.x, 0.0), 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float r = length(i.at), turn = atan2(i.at.y, i.at.x) + _Shape.z, w = max(fwidth(i.at.x) + fwidth(i.at.y), 1e-4);
                float k = abs(frac(turn * _Shape.y / 6.2832) - 0.5) * 2.0, edge = lerp(_Shape.w, 1.0, k * k) * 0.96;
                float star = saturate((edge - r) / w + 0.5), core = saturate((edge * 0.45 - r) / w + 0.5), ring = saturate((edge * 0.72 - r) / w + 0.5);
                return CauseOut(lerp(_Color.rgb, CREAM, core), star * lerp(0.40, 1.0, ring) * _Color.w);
            }
            ENDCG
        }
    }
    Fallback Off
}
