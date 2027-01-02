// Shared by Drop Quiz's shaders. All sums here are in linear light, whichever way the project is set.
#ifndef QUIZ_INCLUDED
#define QUIZ_INCLUDED
#include "UnityCG.cginc"

static const half3 KEY = half3(0, 0.83, -0.558);   // the spotlights on the players. The light in QuizView.cs that throws shadows comes from there, too
#define SLIME -1.35 // how high it is: the same in QuizView.cs and Art/DropQuiz/base.py

half4 _QuizHouse; // rgb: how much of the studio's light is on. a: how brightly its lamps shine

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return GammaToLinearSpace(c);
    #else
    return c;
    #endif
}

// A vertex colour, which Unity never converts.
half3 Pick(half3 c) { return GammaToLinearSpace(c); }

half4 Out(half3 c, half a)
{
    c /= 1 + max(c.r, max(c.g, c.b)) * 0.12; // softens what would burn out
    c = min(c, 6);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

// The studio as something smooth mirrors it: teal on the left, pink on the right, spotlights above, slime below.
half3 Studio(half3 r)
{
    half side = smoothstep(-0.6, 0.6, r.x), up = r.y;
    half3 c = lerp(half3(0.03, 0.42, 0.55), half3(0.62, 0.10, 0.36), side) * smoothstep(-0.35, 0.15, up) * smoothstep(1.0, 0.25, up);
    half strips = smoothstep(0.16, 0.04, abs(frac(r.x * 3.2 + 0.5) - 0.5)) * smoothstep(0.0, 0.1, up) * smoothstep(0.75, 0.5, up);
    c += lerp(half3(0.1, 1.3, 1.4), half3(1.5, 0.3, 0.75), side) * strips * 0.7;
    half3 far = half3(abs(frac(r.x * 1.6 + 0.5) - 0.5) / 1.6, up - 0.80, 0);
    c += half3(5.0, 4.4, 3.4) * smoothstep(0.12, 0.05, length(far.xy)) * step(0, up);
    c += half3(0.12, 0.85, 0.03) * smoothstep(-0.05, -0.6, up);
    return c * _QuizHouse.rgb;
}

struct ShadowIn { V2F_SHADOW_CASTER; };
ShadowIn ShadowVert(appdata_base v) { ShadowIn o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
half4 ShadowFrag(ShadowIn i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
#endif
