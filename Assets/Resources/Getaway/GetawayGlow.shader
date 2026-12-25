// Everything made of light: halos round lamps, beams, rings and arrows on the street, sparks. The mesh says what: uv across it from -1 to 1,
// uv2.x which sort it is, uv2.y a number of its own; the colour is what it adds. Halos and sparks turn to the camera: their normal is how
// big they are (see Facing and Streak in Getaway.cginc), and all four corners are in the middle.
Shader "Getaway/Glow"
{
    Properties
    {
        _Tint ("Colour", Vector) = (1, 1, 1, 1)
        _More ("0 to 1: how full a ring is; unused; how much of it shows through walls", Vector) = (1, 0, 0, 0)
        [Enum(UnityEngine.Rendering.CompareFunction)] _Test ("Drawn when", Float) = 4
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One
        Cull Off
        ZWrite Off
        ZTest [_Test]
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Getaway.cginc"

            float4 _Tint, _More;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 made : TEXCOORD1; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 uv : TEXCOORD1; float4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                if (v.made.x < 0.5) o.world = Facing(o.world, v.normal, v.uv);
                else if (v.made.x > 4.5 && v.made.x < 5.5) o.world = Streak(o.world, v.normal, v.made.y, v.uv);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.uv = float4(v.uv, v.made);
                o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 q = i.uv.xy;
                float kind = floor(i.uv.z + 0.5), t = _GetTime.x, r = length(q), far = length(i.world - _WorldSpaceCameraPos), k = 0.0;
                float3 c = Pick(i.color.rgb) * Pick(_Tint.rgb);
                if (kind < 0.5) { float g = saturate(1.0 - r); k = g * g * (0.35 + 1.3 * g * g) + 0.6 * exp(-r * r * 60.0); }                      // a halo
                else if (kind < 1.5) k = saturate(1.0 - abs(q.x)) * saturate(1.0 - q.y) * (0.4 + 0.6 * saturate(1.0 - q.y));                       // a beam: from q.y 0 on
                else if (kind < 2.5)                                                                                                               // a ring that fills up
                {
                    float w = fwidth(r), edge = smoothstep(0.86 - w, 0.86 + w, r) * smoothstep(1.0 + w, 1.0 - w, r), turn = frac(atan2(q.x, q.y) / 6.28318 + 1.0);
                    float full = step(turn, _More.x), dash = step(0.35, frac(turn * 24.0 - t * 0.4));
                    k = edge * lerp(0.35 * dash, 1.6, full) + (0.10 + 0.30 * full * (0.6 + 0.4 * sin(t * 9.0))) * smoothstep(0.0, 1.0, r) * step(r, 0.86);
                    k += 0.25 * smoothstep(0.04, 0.0, abs(r - frac(t * 0.6) * 0.86)) * (1.0 - frac(t * 0.6));
                }
                else if (kind < 3.5) { float w = fwidth(q.y) + 1e-4, a = frac(q.y * 0.5 + abs(q.x) * 0.45 - t * 0.9); k = smoothstep(0.5, 0.5 + 0.2, a) * smoothstep(1.0, 0.94, a) * step(abs(q.x), 1.0) * (1.0 - smoothstep(0.75, 1.0, abs(q.x))); } // arrows that run along
                else if (kind < 4.5) { k = saturate(1.0 - abs(q.x)) * (1.0 - smoothstep(0.0, 1.0, q.y)) * (0.7 + 0.3 * sin(q.y * 30.0 - t * 5.0)); k *= k * 1.4; }  // a column of light that goes up
                else if (kind < 5.5) { float g = saturate(1.0 - abs(q.x)), h = saturate(1.0 - abs(q.y)); k = g * g * h; }                           // a spark or a flame
                else { float2 d = q * float2(1.0, 1.0); float a = saturate(1.0 - length(float2(d.x * 1.0, max(d.y, 0.0)))); k = a * a * saturate((d.y + 1.0) * 3.0); } // light on the road before a car
                float near = saturate((far - 0.6) * 0.8);
                return float4(GetOut(c * (k * i.color.a * _Tint.a * near), 1.0).rgb * exp(-far * 0.0022), 0.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
