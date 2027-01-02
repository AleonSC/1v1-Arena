// Streaks in the air, so that it shows how fast they fall. A box of them that goes along with each camera: every streak keeps its own
// place in the world until it leaves the box, and comes back in on the other side.
//   vertex = its place in the box (0..1).  uv = across (-1..1), along (0..1).  uv1 = how long, how bright, how wide
Shader "Arena/Chute Wind"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }
        Blend SrcAlpha One
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Chute.cginc"

            #define BOX 26.0
            float4 _Fall; // which way the wind goes past, and how much of it shows

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float3 more : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 eye = _WorldSpaceCameraPos, mid = eye - UNITY_MATRIX_V[2].xyz * BOX * 0.42;
                float3 p = (frac(v.vertex.xyz - mid / BOX) - 0.5) * BOX;
                float edge = saturate((0.5 - max(abs(p.x), max(abs(p.y), abs(p.z))) / BOX) * 8);
                p += mid;
                float3 way = normalize(_Fall.xyz + float3(0, 1e-3, 0)), side = normalize(cross(way, eye - p));
                float far = length(eye - p);
                p += way * (v.uv.y * v.more.x) + side * (v.uv.x * v.more.z * (0.4 + far * 0.10));
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.uv = float3(v.uv, _Fall.w * v.more.y * edge * smoothstep(1.2, 4.0, far));
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half a = (1 - i.uv.x * i.uv.x) * sin(saturate(i.uv.y) * 3.14159) * i.uv.z;
                return Out(half3(0.85, 0.93, 1.0), a);
            }
            ENDCG
        }
    }
    Fallback Off
}
