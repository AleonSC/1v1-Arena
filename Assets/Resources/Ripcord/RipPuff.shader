// Dust and smoke, as they're drawn: puffy heaps with a line round them. One mesh has all of them; uv.x says which ball a corner
// belongs to, and RipPuffs.cs where that is and how large. A ball without a size isn't there.
Shader "Arena/Ripcord Puff"
{
    CGINCLUDE
    #include "Rip.cginc"
    #define PUFFS 64
    float4 _Puffs[PUFFS];    // where, and how large
    float4 _PuffTint[PUFFS]; // its colour
    // Every ball has six more stuck to it, each heap in its own way. n: which way it faces there.
    float3 Place(float3 v, float which, out float3 n)
    {
        int i = (int)(which + 0.5);
        float far = 0.74;
        n = v;
        [unroll] for (int k = 0; k < 6; k++)
        {
            float2 h = Hash2(float2(i * 7.3 + 1, k * 3.1 + 2));
            float turn = (k + h.x) * 1.0472, up = h.y * 1.5 - 0.55, wide = sqrt(saturate(1 - up * up)), size = 0.46 + 0.18 * frac(h.x * 7);
            float3 m = float3(cos(turn) * wide, up, sin(turn) * wide) * 0.58;
            float d = dot(v, m), q = d * d - dot(m, m) + size * size, r = d + sqrt(max(q, 0));
            if (q > 0 && r > far) { far = r; n = (v * r - m) / size; }
        }
        return _Puffs[i].xyz + v * (far * max(_Puffs[i].w, 0));
    }
    ENDCG
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityLightingCommon.cginc"
            struct v2f { float4 pos : SV_POSITION; half3 normal : TEXCOORD0; float3 world : TEXCOORD1; half4 tint : COLOR; };
            v2f vert(appdata_base v)
            {
                v2f o;
                float3 n;
                o.world = Place(v.vertex.xyz, v.texcoord.x, n);
                o.pos = _Puffs[(int)(v.texcoord.x + 0.5)].w > 0.001 ? mul(UNITY_MATRIX_VP, float4(o.world, 1)) : float4(2, 2, 2, 1);
                o.normal = n;
                o.tint = _PuffTint[(int)(v.texcoord.x + 0.5)];
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half lit = smoothstep(0.24, 0.27, dot(n, _WorldSpaceLightPos0.xyz) * 0.75 + n.y * 0.25);
                half3 c = lerp(i.tint.rgb * lerp(_RipShade.rgb, half3(1, 1, 1), 0.45), i.tint.rgb, lit);
                return Out(Lamps(c, i.tint.rgb, i.world, n), i.tint.a);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata_base v)
            {
                v2f o;
                bool here = _Puffs[(int)(v.texcoord.x + 0.5)].w > 0.001;
                float3 n;
                v.vertex = mul(unity_WorldToObject, float4(Place(v.vertex.xyz, v.texcoord.x, n), 1));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                if (!here) o.pos = float4(2, 2, 2, 1);
                return o;
            }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
