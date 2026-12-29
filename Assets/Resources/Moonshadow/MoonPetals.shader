// Cherry petals on the wind, or snow (_MoonMood.w). The mesh is a few hundred sheets or more, each with its own number; they fall through a box that goes
// along with the camera, and are nowhere indoors. None is ever smaller than a dot of the picture.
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

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                float t = _MoonWay.w, id = v.vertex.z;
                float3 h = float3(MoonHash(float2(id, 1.7)), MoonHash(float2(id, 5.1)), MoonHash(float2(id, 9.3)));
                float3 box = float3(26.0, 9.0, 26.0);
                bool snow = _MoonMood.w > 0.5;
                float3 p = h * box + t * (snow ? float3(0.3 + 0.35 * h.y, -0.85 - 0.5 * h.x, 0.2 * h.z) : float3(0.7 + 0.5 * h.y, -0.55 - 0.35 * h.x, 0.25 * h.z));
                p.xz += float2(sin(t * 0.9 + id), cos(t * 0.7 + id * 1.3)) * 0.5;
                float3 from = _WorldSpaceCameraPos - box * 0.5;
                p = from + frac((p - from) / box) * box;
                float a = t * (1.5 + 2.0 * h.x) + id, b = t * (1.0 + 1.7 * h.y) + id * 2.0;
                float3 x = float3(cos(a), sin(a) * sin(b), sin(a) * cos(b)), y = normalize(cross(x, float3(sin(b), 0.3, cos(b))));
                float size = snow ? 0.018 + 0.014 * h.z : 0.028 + 0.016 * h.z;
                size = max(size, 1.1 * mul(UNITY_MATRIX_VP, float4(p, 1.0)).w * _MoonPixel / (_ScreenParams.y * 0.5 * abs(UNITY_MATRIX_P[1][1])));
                if (p.y < _MoonMood.z || MoonRoom(p) >= 0) size = 0.0;
                o.world = p + (x * v.vertex.x + y * v.vertex.y) * size;
                o.normal = cross(x, y);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 light = (_MoonMood.w > 0.5 ? float3(1.1, 1.15, 1.2) : float3(1.0, 0.50, 0.66)) * (MoonShineColor * (0.45 + 0.55 * abs(dot(normalize(i.normal), _MoonWay.xyz))));
                return MoonEnd(light, i.world, 1.0);
            }
            ENDCG
        }
    }
}
