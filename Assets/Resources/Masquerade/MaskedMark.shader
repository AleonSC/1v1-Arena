// Marks of light on the floor, each on a quad: 0 = an errand can be done here, 1 = whoever a pistol is aimed at, 2 = this was a player,
// 3 = a chime, spreading.
Shader "Arena/MaskedMark"
{
    Properties
    {
        _Color ("Colour, strength in alpha", Color) = (1, 0.8, 0.35, 1)
        _Kind ("Kind", Float) = 0
        _Fill ("How far along, 0 to 1", Float) = 0
        _Wide ("How wide the quad is, in metres", Float) = 5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Masked.cginc"

            half4 _Color;
            float _Kind, _Fill, _Wide;

            struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, mul(unity_ObjectToWorld, float4(vertex.xyz, 1)));
                o.at = (uv - 0.5) * _Wide;
                return o;
            }

            half Stripe(float d, float wide, float soft) { return smoothstep(wide + soft, wide - soft, abs(d)); }

            half4 frag (v2f i) : SV_Target
            {
                float r = length(i.at), a = atan2(i.at.y, i.at.x) / 6.2831853, edge = _Wide * 0.5 - 0.12;
                float soft = max(fwidth(i.at.x), fwidth(i.at.y)) * 0.8 + 0.001;
                half3 c = Lin(_Color.rgb);
                half light, cover;
                if (_Kind < 0.5)
                {
                    float turn = a * 24 + _Time.y * 0.12;
                    float petal = Stripe(length(float2((frac(turn) - 0.5) * 6.2831853 * edge / 24, r - edge + 0.26)) , 0.055, soft);
                    light = Stripe(r - edge, 0.035, soft) + 0.8 * Stripe(r - edge + 0.13, 0.012, soft) + 0.8 * Stripe(r - edge + 0.39, 0.012, soft) + petal;
                    light = min(light, 1) * 0.6 + 0.10 * smoothstep(edge * 0.35, edge, r) * step(r, edge) + 0.12 * exp(-abs(r - edge) * 7);
                    light *= 0.88 + 0.12 * sin(_Time.y * 2.2);
                    cover = 0.35;
                }
                else if (_Kind < 1.5)
                {
                    float dash = smoothstep(0.30, 0.34, abs(frac(a * 4 + _Time.y * 0.35 * (1 - _Fill)) - 0.5));
                    float ring = lerp(edge, edge * 0.5, _Fill);
                    light = Stripe(r - ring, 0.045, soft) * lerp(dash, 1, step(0.999, _Fill)) + 0.16 * step(r, ring) + 0.22 * exp(-abs(r - ring) * 7);
                    cover = 0.55;
                }
                else if (_Kind > 2.5)
                {
                    float ring = edge * _Fill;
                    light = (Stripe(r - ring, 0.05, soft + 0.05) + 0.6 * exp(-max(ring - r, 0) * 2.2) * step(r, ring)) * (1 - _Fill) * (1 - _Fill) * 1.6;
                    cover = 0.2;
                }
                else
                {
                    light = Stripe(r - edge * 0.8, 0.05, soft) + 0.25 * step(r, edge * 0.8) + 0.3 * exp(-abs(r - edge * 0.8) * 5);
                    cover = 0.6;
                }
                light *= _Color.a * smoothstep(edge + 0.12, edge, r);
                #ifdef UNITY_COLORSPACE_GAMMA
                light *= 0.5; // adding up is brighter there
                #endif
                return Out(c * light * 1.5, saturate(light * cover));
            }
            ENDCG
        }
    }
}
