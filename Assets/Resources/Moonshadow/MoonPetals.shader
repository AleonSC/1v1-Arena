// Cherry petals on the wind. The mesh is a few hundred sheets, each with its own number; they fall through a box that goes
// along with the camera, and are nowhere indoors.
Shader "Moonshadow/Petals"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "AlphaTest" }
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Moon.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                float t = _MoonWay.w, id = v.vertex.z;
                float3 h = float3(MoonHash(float2(id, 1.7)), MoonHash(float2(id, 5.1)), MoonHash(float2(id, 9.3)));
                float3 box = float3(26.0, 9.0, 26.0);
                float3 p = h * box + float3(t * (0.7 + 0.5 * h.y), -t * (0.55 + 0.35 * h.x), t * (0.25 * h.z));
                p.xz += float2(sin(t * 0.9 + id), cos(t * 0.7 + id * 1.3)) * 0.5;
                float3 from = _WorldSpaceCameraPos - box * 0.5;
                p = from + frac((p - from) / box) * box;
                float a = t * (1.5 + 2.0 * h.x) + id, b = t * (1.0 + 1.7 * h.y) + id * 2.0;
                float3 x = float3(cos(a), sin(a) * sin(b), sin(a) * cos(b)), y = normalize(cross(x, float3(sin(b), 0.3, cos(b))));
                float size = 0.028 + 0.016 * h.z;
                if (p.y < 0.03 || MoonRoom(p) >= 0) size = 0.0;
                o.world = p + (x * v.vertex.x + y * v.vertex.y) * size;
                o.normal = cross(x, y);
                o.uv = v.uv;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 q = i.uv * 2.0 - 1.0;
                clip(1.0 - length(float2(q.x * 1.25, q.y)) - 0.25 * step(0.55, q.y) * (1.0 - abs(q.x) * 4.0));
                float3 light = float3(0.80, 0.46, 0.55) * (MoonShineColor * (0.18 + 0.55 * abs(dot(normalize(i.normal), _MoonWay.xyz))));
                return MoonEnd(light, i.world, 1.0);
            }
            ENDCG
        }
    }
}
