// Heaped clouds, smoke, and what comes out of the mountain: balls, painted in three tones as if each was a tuft of its own. The mesh is
// that of RipPuff.shader; here the red of a ball's colour says which of the three it is. See RipAir.cs.
Shader "Arena/Ripcord Cloud"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry-10" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Rip.cginc"

            #define PUFFS 64
            float4 _Puffs[PUFFS], _PuffTint[PUFFS];
            struct v2f { float4 pos : SV_POSITION; half3 normal : TEXCOORD0; half kind : TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o;
                int i = (int)(v.texcoord.x + 0.5);
                o.pos = _Puffs[i].w > 0.001 ? mul(UNITY_MATRIX_VP, float4(_Puffs[i].xyz + v.vertex.xyz * _Puffs[i].w, 1)) : float4(2, 2, 2, 1);
                o.normal = v.normal;
                o.kind = _PuffTint[i].r;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half up = dot(n, normalize(UNITY_MATRIX_V[0].xyz * 0.42 + UNITY_MATRIX_V[1].xyz * 0.55 + UNITY_MATRIX_V[2].xyz * 0.72));
                half3 light, mid, dark;
                if (i.kind < 0.3) { light = half3(1, 1, 1); mid = half3(0.894, 0.937, 0.980); dark = half3(0.725, 0.812, 0.910); }
                else if (i.kind < 0.7) { light = half3(0.416, 0.184, 0.369); mid = half3(0.290, 0.137, 0.314); dark = half3(0.200, 0.102, 0.251); }
                else { light = half3(1.0, 0.604, 0.333); mid = half3(0.753, 0.290, 0.298); dark = half3(0.369, 0.157, 0.314); }
                half3 c = lerp(dark, mid, Over(up, 0.42));
                c = lerp(c, light, Over(up, 0.72));
                return Out(c, 0);
            }
            ENDCG
        }
    }
    Fallback Off
}
