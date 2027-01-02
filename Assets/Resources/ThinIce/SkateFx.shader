// Everything that is only light or powder: the glow round lamps, chips of ice, snow thrown up, grooves in the ice, falling flakes.
// Colours come ready multiplied by their alpha: without alpha they are light, with it they are snow.
Shader "Arena/SkateFx"
{
    Properties
    {
        _Kind ("0 as it stands, 1 spots that face the viewer, 2 falling snow", Float) = 0
        _Flip ("Upside down, for the mirror", Float) = 1
        _Stencil ("1: only in the ice", Float) = 0
        _Comp ("How to compare it", Float) = 8
        _Test ("Depth test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest [_Test]
            Offset 0, -4
            Stencil { Ref [_Stencil] Comp [_Comp] }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Skate.cginc"

            float _Kind, _Flip;

            // uv: from corner to corner, -1 to 1. uv1: how big a spot is, and what shape (0 soft, 1 a glow with a bright middle, 2 a chip, 3 a flat strip).
            struct appdata { float4 vertex : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; half4 color : COLOR; float3 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 p = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                float3 eye = _WorldSpaceCameraPos;
                half4 c = v.color;
                c.rgb = Pick(c.rgb);
                float size = v.uv1.x;
                if (_Kind > 1.5)
                {
                    // One box of flakes, which goes wherever the viewer goes. Every flake keeps its place in the world until it falls out.
                    float3 box = float3(26, 13, 26);
                    p = v.vertex.xyz * box;
                    p.y -= _Time.y * (0.55 + 0.5 * v.uv1.y) * _SkateSide.w;
                    p.xz += float2(sin(_Time.y * 0.7 + v.vertex.x * 40), cos(_Time.y * 0.6 + v.vertex.z * 40)) * 0.35 + _Time.y * float2(0.35, -0.5);
                    p = eye + frac((p - eye) / box + 0.5) * box - box * 0.5;
                    float d = distance(p, eye);
                    c *= smoothstep(0.7, 2.2, d) * smoothstep(12.5, 8, d) * saturate(p.y * 4);
                }
                p.y *= _Flip;
                if (_Kind > 0.5)
                {
                    float3 to = p - eye;
                    float far = length(to);
                    c *= exp(-pow(far * THICK, 1.5) * 0.8);
                    size = max(size, far * 0.0011); // never thinner than a pixel or so: that would only flicker
                    float3 side = normalize(cross(float3(0, 1, 0), to)), up = normalize(cross(to, side));
                    p += (side * v.uv.x + up * v.uv.y) * size;
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.color = c;
                o.uv = float3(v.uv, v.uv1.y);
                if (_Kind > 1.5) o.uv.z = 0;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv.xy);
                half k;
                if (i.uv.z > 2.5) k = saturate(1.6 - 1.6 * abs(i.uv.x));
                else if (i.uv.z > 1.5) k = saturate((1 - abs(i.uv.x) - abs(i.uv.y)) * 5);
                else if (i.uv.z > 0.5) k = saturate(1 - r) * saturate(1 - r) * (0.35 + 0.65 * exp(-r * r * 14)) + exp(-r * r * 160) * 1.2;
                else k = smoothstep(1, 0.15, r);
                clip(k - 0.002);
                half4 c = i.color * k;
                #ifdef UNITY_COLORSPACE_GAMMA
                c.rgb = LinearToGammaSpace(c.rgb);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
