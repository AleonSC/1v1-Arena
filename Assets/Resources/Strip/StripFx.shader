// Smoke, flames, sparks and paper: loose quads that face the viewer. Each is a flat shape with an outline like everything else, and goes
// by being eaten away from its edges. Only the light round a lamp is printed on top of what's there, in dots, and so are snow and petals, without.
Shader "Arena/StripFx"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        CGINCLUDE
        #include "Strip.cginc"

        // color: as picked; alpha: how much of it is left. uv: from corner to corner, -1 to 1. uv1: how big it is, and its shape: 0 spark, 1 light round a lamp,
        // 2 a chip, 3 and on flames, 4 and on smoke, 5 and on a star, 6 and on a snowflake, 7 and on a petal. What's behind the point is which of its many outlines.
        struct appdata { float4 vertex : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
        struct v2f { float4 pos : SV_POSITION; half4 color : TEXCOORD0; float3 uv : TEXCOORD1; float3 world : TEXCOORD2; float lit : TEXCOORD3; };

        v2f vert (appdata v)
        {
            v2f o;
            float3 p = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz, to = p - _WorldSpaceCameraPos;
            float far = length(to), size = max(v.uv1.x, far * 0.0014);
            o.color = v.color; o.world = p; o.lit = LitAt(p.xz, 3);
            if (v.uv1.y > 2.99) o.color.a *= saturate((far - size * 0.5) / (size + 0.3)); // never a wall right in front of the lens
            float3 side = normalize(cross(float3(0, 1, 0), to)), up = normalize(cross(to, side));
            p += (side * v.uv.x + up * v.uv.y) * size;
            o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
            o.uv = float3(v.uv, v.uv1.y);
            return o;
        }
        ENDCG

        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            half4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv.xy), kind = floor(i.uv.z + 0.002), each = saturate(i.uv.z - kind), turn = atan2(i.uv.y, i.uv.x) / 6.2832;
                clip(min(abs(kind - 1) - 0.5, 5.5 - kind));
                half3 c = i.color.rgb;
                float k; // how far inside its outline: 0 there, 1 in the middle
                if (kind > 4.5) k = 1 - r / lerp(0.46, 1, abs(frac(turn * 5 + each) * 2 - 1));
                else if (kind > 3.5) k = 1 - r / (0.80 + 0.20 * abs(sin((turn * (5 + floor(each * 4)) + each) * 3.1416)));
                else if (kind > 2.5) k = 1 - r / lerp(0.58, 1, abs(frac(turn * 9 + each * 5) * 2 - 1));
                else if (kind > 1.5) k = 1 - max(abs(i.uv.x), abs(i.uv.y) * 1.8);
                else k = 1 - abs(i.uv.x) - abs(i.uv.y);
                k -= 1 - i.color.a;
                clip(k);
                if (kind > 3.5 && kind < 4.5)
                {
                    // A round bit of cloud, lit from the upper left.
                    half light = 0.44 + 0.34 * dot(i.uv.xy, float2(-0.6, 0.8)) + 0.30 * saturate(i.lit);
                    c = Air(Cel(c, light, i.pos.xy), i.world);
                }
                else if (kind > 2.5 && kind < 3.5) c = lerp(c, lerp(half3(1.0, 0.82, 0.16), half3(1, 1, 0.86), step(0.58, k)), step(0.26, k));
                return Print(c, 0.02 + 0.80 * saturate(log2(1 + length(i.world - _WorldSpaceCameraPos)) / 9.6) + 0.13 * frac(each * 7.3 + 0.2));
            }
            ENDCG
        }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            half4 frag (v2f i) : SV_Target
            {
                float kind = floor(i.uv.z + 0.002), r = length(i.uv.xy);
                clip(kind > 5.5 ? 1 : 0.5 - abs(kind - 1));
                if (kind > 5.5)
                {
                    // Too small for an outline: that would be all there is of it.
                    float each = (i.uv.z - kind) * 40, s = sin(each), c = cos(each);
                    if (kind > 6.5) r = length(float2(i.uv.x * c - i.uv.y * s, (i.uv.x * s + i.uv.y * c) * 2.1));
                    clip(1 - r);
                    return half4(Lin(i.color.rgb), 1);
                }
                half k = saturate(1 - r) * i.color.a;
                return half4(Lin(i.color.rgb), Dots(i.pos.xy, saturate(k * 1.25)));
            }
            ENDCG
        }
    }
}
