// The first layer of the ice: the sky in it. It marks the ice, and as it writes the farthest depth there is, SkateMirror can then
// draw under it. SkateDepth and SkateIce go over both.
Shader "Arena/SkateDeep"
{
    SubShader
    {
        Tags { "RenderType" = "SkateDeep" "Queue" = "Geometry-20" }
        Pass
        {
            ZTest Always
            Stencil { Ref 1 Pass Replace }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Skate.cginc"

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
                float3 way = normalize(i.world - _WorldSpaceCameraPos);
                way.y = abs(way.y);
                half3 c = Sky(way, 1.5);
                // The moon would lie at the skaters' feet as bright as a lamp.
                c *= min(1, lerp(8, 0.45, smoothstep(0.08, 0.2, way.y)) / max(c.r, max(c.g, c.b)));
                return Out(Calm(c), 1);
            }
            ENDCG
        }
    }
}
