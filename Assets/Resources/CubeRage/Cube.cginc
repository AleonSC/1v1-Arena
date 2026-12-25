// Shared by Cube Rage's shaders. All sums here are in linear light, whichever way the project is set.
#ifndef CUBE_INCLUDED
#define CUBE_INCLUDED
#include "UnityCG.cginc"

static const half3 WINDOW = half3(-0.18, 0.50, -0.847); // where most of the daylight comes from. The sun in CubeView.cs stands there, too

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

// The windows as something smooth mirrors them: a row of bright panes.
half Panes(half3 r)
{
    half up = r.y / max(0.05, -r.z), side = r.x / max(0.05, -r.z);
    half high = smoothstep(0.10, 0.20, up) * smoothstep(1.05, 0.90, up), wide = smoothstep(1.9, 1.6, abs(side));
    half bars = smoothstep(0.02, 0.07, abs(frac(side * 0.9 + 0.5) - 0.5)) * smoothstep(0.02, 0.06, abs(up - 0.58));
    return high * wide * bars * step(0.02, -r.z);
}

struct ShadowIn { V2F_SHADOW_CASTER; };
ShadowIn ShadowVert(appdata_base v) { ShadowIn o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
half4 ShadowFrag(ShadowIn i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
#endif
