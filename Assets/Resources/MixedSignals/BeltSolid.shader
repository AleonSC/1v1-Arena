// Everything that isn't a person or the floor. Paint and shine come with each corner (Art/Pushover/mesh.py):
//   colour = paint, and how open it is there; uv1 = smooth, metal, shines by itself, how much of the player's colour it takes, or what
//   it is made of (Art/MixedSignals/things.py)
Shader "Belt/Solid"
{
    Properties
    {
        _Main ("Picture", 2D) = "white" {}
        _Tint ("Whose colour, and how much of it there is", Color) = (1, 1, 1, 0)
        _Kind ("0 plain, 1 the belt, 2 a plate with a word on it, 3 stands still", Float) = 0
        _Run ("How far the belt has run; which word", Float) = 0
        _Glow ("How much it lights up", Float) = 0
        _Mirror ("1: it is what the floor reflects", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    CGINCLUDE
    #pragma target 3.0
    #include "Belt.cginc"
    #include "AutoLight.cginc"
    sampler2D _Main;
    half4 _Tint;
    float _Kind, _Run, _Glow, _Mirror;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float4 look : TEXCOORD1; };
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 look : TEXCOORD3;
                float3 own : TEXCOORD5;
                half4 color : COLOR;
                SHADOW_COORDS(4)
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv; o.look = v.look; o.own = v.vertex.xyz;
                o.color = half4(Pick(v.color.rgb), v.color.a);
                TRANSFER_SHADOW(o)
                return o;
            }

            // What cloth, wood and so on look like from close by. own: where on the thing.
            void Made(inout Stuff s, inout half3 n, float3 p, float3 own, half kind)
            {
                half broad = Noise(own * 9 + 3), mid = Noise(own * 34), high = 0;
                half near = saturate(1.6 - fwidth(own.x + own.y + own.z) * 260); // from afar it would only flicker
                if (kind < 0.5) { s.paint *= 0.95 + 0.08 * broad; s.smooth -= 0.10 * mid * mid; return; }
                if (kind < 1.5)
                {
                    float3 k = own * 520; half knit = sin(k.x) * sin(k.z + k.y * 0.7);
                    high = knit * 0.00035 + mid * 0.004; s.paint *= 0.86 + 0.10 * knit * near + 0.20 * broad; s.smooth = 0.08;
                }
                else if (kind < 2.5)
                {
                    half ring = frac(Noise(own * float3(2.2, 13, 13)) * 7), line_ = Noise(own * float3(14, 190, 190));
                    s.paint *= lerp(half3(0.62, 0.52, 0.44), half3(1.12, 1.10, 1.06), smoothstep(0.0, 0.75, ring) * 0.75 + 0.25 * line_); high = line_ * 0.0004;
                }
                else if (kind < 3.5)
                {
                    half spots = smoothstep(0.80, 0.90, Noise(own * 105)), blush = smoothstep(0.3, 0.8, broad);
                    s.paint = lerp(s.paint, s.paint * half3(1.15, 1.45, 1.2), blush * 0.45); s.paint *= 1 - 0.32 * spots * near; s.smooth -= 0.15 * mid; high = mid * 0.0012;
                }
                else if (kind < 4.5)
                {
                    s.paint *= 0.90 + 0.10 * Noise(own * float3(60, 240, 60)) + 0.05 * broad; high = Noise(own * 60) * 0.0012;
                }
                else if (kind < 5.5)
                {
                    half fold = Noise(own * 150); high = fold * 0.0009; s.paint *= 0.88 + 0.16 * broad; s.smooth -= 0.12 * mid;
                }
                else { s.paint *= half3(0.96, 0.95, 0.92) + 0.08 * broad; high = mid * 0.0010; s.paint += s.paint * s.open * 0.06; }
                // Bumps, from how the height changes across the picture
                float3 dx = ddx(p), dy = ddy(p), a = cross(dy, n), b = cross(n, dx); float d = dot(dx, a);
                float3 g = (ddx(high) * a + ddy(high) * b) * sign(d);
                if (abs(d) > 1e-14) n = normalize(n - g / abs(d) * 0.58 * near);
            }

            half4 frag (v2f i) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION(shade, i, i.world);
                // What the floor shows is the thing itself, seen from as far below the floor as the eye is above it
                float3 p = i.world, eye = _WorldSpaceCameraPos; half3 n = normalize(i.normal);
                if (_Mirror > 0.5) { clip(-p.y); p.y = -p.y; n.y = -n.y; eye.y = -eye.y; }
                half3 v = normalize(eye - p);
                Stuff s;
                s.paint = i.color.rgb; s.smooth = i.look.x; s.metal = i.look.y; s.open = i.color.a;
                if (_Tint.a > 0.5) s.paint *= lerp(half3(1, 1, 1), Lin(_Tint.rgb), i.look.w);
                half3 glow = s.paint * i.look.z, fall;

                if (_Kind > 2.5)
                {
                    // Steel is brushed along its length
                    half fine = saturate(1 - fwidth(p.y + p.z) * 150);
                    half grain = (Noise(float3(p.x * 5, p.y * 240, p.z * 240)) - 0.5) * fine * (1 - abs(n.x)), spots = Noise(p * 5) - 0.5;
                    s.smooth = saturate(s.smooth + s.metal * (grain * 0.10 + spots * 0.05));
                    s.paint *= 1 + s.metal * grain * 0.08;
                    fall = Bright(tex2D(_BeltLight, i.uv).rgb) * lerp(0.55, 1, shade);
                    glow *= 3.2 * lerp(0.25, 1, _BeltClock.y);
                    return Out(Lit(s, p, n, v, fall) + glow, 1);
                }
                fall = Moving(p, n, s.open, shade);
                if (_Kind > 0.5 && _Kind < 1.5)
                {
                    // White food belt: a fine weave, a welded seam now and then, and arrows printed on it. uv.y runs along it in metres
                    float at = i.uv.y - _Run, x = i.uv.x * 0.52; float2 soft = saturate(fwidth(float2(at, x)) * 260);
                    half weave = (sin(at * 800) * (1 - soft.x) + sin(x * 800) * (1 - soft.y)) * 0.02;
                    half seam = abs(frac(at / 1.32) - 0.5) * 1.32, wide = 0.0025 + fwidth(at) * 0.7;
                    float a = frac(at / 0.33 + abs(i.uv.x - 0.5) * 0.34) * 0.33; half arrow = smoothstep(0.012 + wide, 0.012, abs(a - 0.1)) * step(abs(i.uv.x - 0.5), 0.13);
                    s.paint *= 1 + weave - 0.10 * Noise(float3(at * 9, x * 9, 3)) * Noise(float3(at * 2.1, x * 3, 1));
                    s.paint = lerp(s.paint, half3(0.36, 0.45, 0.54), arrow * 0.42);
                    s.paint *= 1 - 0.45 * smoothstep(wide * 1.6, 0, seam);
                    half2 edge = saturate(half2(i.uv.x, 1 - i.uv.x) * 11);
                    fall *= lerp(0.55, 1, edge.x * edge.y);
                    // Inside the housing it is dark
                    fall *= lerp(0.12, 1, smoothstep(-4.25, -3.72, p.z < 0 ? p.x : -p.x));
                }
                else if (_Kind > 1.5)
                {
                    // Three words across and three down, the first at the top left
                    float k = floor(_Run + 0.5);
                    half3 c = Lin(tex2D(_Main, (float2(fmod(k, 3), 2 - floor(k / 3)) + saturate(i.uv)) / 3).rgb);
                    s.paint = c;
                    glow = c * (0.12 + _Glow);
                }
                else
                {
                    if (_Tint.a < 0.5) Made(s, n, p, i.own, floor(i.look.w * 8 + 0.5));
                    glow += s.paint * _Glow;
                }
                return Out(Lit(s, p, n, v, fall) + glow, 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            struct v2s { V2F_SHADOW_CASTER; };
            v2s vertShadow (appdata v) { v2s o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            half4 fragShadow (v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
