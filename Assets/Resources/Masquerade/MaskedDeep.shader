// The first layer of the floor: what the room looks like in it. It marks the floor, and as it writes the farthest depth there is,
// MaskedMirror can then draw under the floor. MaskedDepth and MaskedFloor go over both.
Shader "Arena/MaskedDeep"
{
    SubShader
    {
        Tags { "RenderType" = "MaskedDeep" "Queue" = "Geometry-20" }
        Pass
        {
            ZTest Always
            Stencil { Ref 1 Pass Replace }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Masked.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                #if defined(UNITY_REVERSED_Z)
                o.pos.z = o.pos.w * 0.00001;
                #else
                o.pos.z = o.pos.w * 0.99999;
                #endif
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 way = reflect(-normalize(_WorldSpaceCameraPos - i.world), float3(0, 1, 0));
                half3 c = Around(i.world, way, 2.2);
                // The chandeliers' candles: the picture is taken from below them, where their dishes hide the flames.
                float2 at = i.world.xz + way.xz * (5 / max(way.y, 0.05));
                at.x -= clamp(round(at.x / CHANDELIER.x), -1, 1) * CHANDELIER.x;
                float r = length(at), turn = atan2(at.y, at.x) * 0.15915494;
                float2 big = float2((frac(turn * 14) - 0.5) * 0.561, r - 1.25), small = float2((frac(turn * 8) - 0.5) * 0.55, r - 0.7);
                float d = min(dot(big, big), dot(small, small));
                c += half3(1, 0.62, 0.3) * (2.6 * exp(-d * 420) + 0.35 * exp(-d * 45) + 0.12 * exp(-r * r * 0.5)) * _MaskedMood.x;
                return Out(c, 1);
            }
            ENDCG
        }
    }
}
