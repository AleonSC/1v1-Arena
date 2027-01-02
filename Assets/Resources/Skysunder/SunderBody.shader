// The fighters, as if drawn: flat paint in two tones with a hard edge between them, and ink round every part. A vertex doesn't
// carry a colour but says which of four paints it takes (see Art/Skysunder/base.py), so that one model can be in any form, or half
// way between two. SunderLine.shader draws the light round the outside.
Shader "Arena/Sunder Body"
{
    Properties
    {
        _Paint0 ("Plate", Color) = (1, 1, 1, 1)
        _Paint1 ("Trim", Color) = (1, 1, 1, 1)
        _Paint2 ("Under", Color) = (0, 0, 0, 1)
        _Paint3 ("Accent", Color) = (1, 1, 1, 1)
        _Shine ("What shines, and how strong", Color) = (1, 1, 1, 1)
        _Core ("The middle of what shines", Color) = (1, 1, 1, 1)
        _Flash ("Light over all of it", Color) = (1, 1, 1, 0)
        _Edge ("Light from behind", Color) = (1, 1, 1, 1)
        _Toward ("Which way its own energy is, and how strong", Vector) = (0, 1, 0, 0)
        _Who ("1 or 2: marks where it is in the stencil", Float) = 1
    }

    CGINCLUDE
    #include "Sunder.cginc"

    half4 _Paint0, _Paint1, _Paint2, _Paint3, _Shine, _Core, _Flash, _Edge;
    float4 _Toward;

    // tangent: the way out at this spot, the same for all corners that meet there (SunderImport.cs).
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; half4 color : COLOR; };
    struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 color : COLOR; };

    half3 Paint(half4 color)
    {
        half slot = color.r * 4;
        return Lin(slot < 1 ? _Paint0.rgb : slot < 2 ? _Paint1.rgb : slot < 3 ? _Paint2.rgb : _Paint3.rgb);
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Stencil { Ref [_Who] Pass Replace }

        Pass
        {
            Cull Off // the fins are thin

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }

            half Edge(half x, half at) { half w = max(fwidth(x), 0.004); return smoothstep(at - w, at + w, x); }

            // Darker, richer, and a little towards the violet of the sky.
            half3 Shadow(half3 c) { half grey = dot(c, half3(0.3, 0.55, 0.15)); return max(lerp(half3(grey, grey, grey), c, 1.18), 0) * half3(0.50, 0.40, 0.56) + half3(0.004, 0.003, 0.012); }

            half4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                half3 paint = Paint(i.color);
                half shade = i.color.g * 2, polish = i.color.a, glow = i.color.b;
                half3 n = normalize(i.normal) * (facing > 0 ? 1 : -1), view = normalize(_WorldSpaceCameraPos - i.world);
                half away = 1 - saturate(dot(n, view));
                half3 c;
                if (glow > 0.62) // fire, eyes, lamps: brightest in the middle
                {
                    c = lerp(Lin(_Shine.rgb) * (shade > 1.1 ? 1.25 : shade < 0.95 ? 0.8 : 1), Lin(_Core.rgb), Edge(1 - away, 0.62) * (shade > 0.95 ? 1 : 0.25)) * (0.8 + 0.32 * _Shine.a);
                }
                else if (i.color.g < 0.09) c = paint * 0.07 + half3(0.004, 0.002, 0.006); // a pen stroke
                else
                {
                    half open = saturate((shade - 0.55) / 0.45), tint = max(shade / max(open * 0.45 + 0.55, 0.01), 1);
                    half3 base = paint * min(tint, 1.6);
                    // The main light goes along with the eye, so that a fighter reads the same from every side, and leans towards its own fire.
                    half3 key = normalize(UNITY_MATRIX_V[1].xyz * 0.66 + UNITY_MATRIX_V[0].xyz * 0.5 + UNITY_MATRIX_V[2].xyz * 0.34 + _Toward.xyz * 0.9 * _Toward.w);
                    half s = dot(n, key), on = Edge(s, 0.17), high = Edge(s, 0.80) * (0.35 + 0.65 * polish);
                    c = lerp(Shadow(base), base, on);
                    c = lerp(c, base * 1.16 + 0.035, high * 0.55);
                    c *= lerp(0.86, 1, smoothstep(-0.7, 0.5, s)) * lerp(0.72, 1, open);
                    half gleam = Edge(dot(n, normalize(view + key)), lerp(0.999, 0.974, polish)) * step(0.5, polish) * on;
                    c = lerp(c, base * 0.55 + 0.62, gleam * polish * 0.8);
                    float3 sun = Key(i.world);
                    half rim = Edge(away + 0.16 * dot(n, sun) + 0.06 * n.y, 0.82) * Edge(dot(n, sun) * 0.5 + dot(n, UNITY_MATRIX_V[0].xyz) * 0.5 + 0.22 * n.y, 0.05);
                    c = lerp(c, lerp(Lin(_Edge.rgb), base, 0.3), rim * 0.75 * saturate(0.45 + 0.55 * _Edge.a));
                    c *= half3(0.80, 0.68, 0.84);
                    // A hard patch of each fire's light on the side that is turned to it.
                    for (int k = 0; k < 2; k++)
                    {
                        float3 to = _SunderBlast[k].xyz - i.world;
                        float far = length(to);
                        half turned = dot(n, to / max(far, 0.05)), strong = _SunderBlast[k].w * saturate(1.4 - far * 0.04);
                        c += _SunderFlare[k].rgb * (base * 0.9 + 0.10) * ((Edge(turned, 0.30) * 1.5 + saturate(turned * 0.5 + 0.5) * 0.28) * strong);
                        c = lerp(c, _SunderFlare[k].rgb * 0.4 + 0.7, Edge(away + 0.30 * turned, 0.93) * saturate(strong));
                    }
                    c += base * Lamps(i.world, n) * 0.35;
                }
                c = lerp(lerp(c, Haze(c, i.world), 0.35), Lin(_Flash.rgb) * 1.3, _Flash.a * (0.55 + 0.45 * away));
                return Out(c, 1);
            }
            ENDCG
        }

        Pass // the ink: the same again, a little bigger, and only what is turned away
        {
            Cull Front

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = Grown(o.world, mul((float3x3)unity_ObjectToWorld, v.tangent.xyz), 1, 0.02);
                o.normal = 0;
                o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 c = i.color.b > 0.62 ? Lin(_Shine.rgb) * half3(0.42, 0.22, 0.2) : Paint(i.color) * 0.06 + half3(0.004, 0.002, 0.006);
                return Out(lerp(c, Lin(_Flash.rgb), _Flash.a * 0.5), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
