// Shared by Sold Separately's shaders. All sums here are in linear light, whichever way the project is set.
#ifndef FOAM_INCLUDED
#define FOAM_INCLUDED
#include "UnityCG.cginc"

static const half3 SUN = half3(0.76, 0.60, -0.25); // the way to it: the same in FoamLook.cs, Den/DenStage.cginc (InYard) and Art/SoldSeparately/menu.py
static const half3 SUNNY = half3(1.72, 1.50, 1.14);
#define LAWN -0.03 // how high the grass begins: see Art/SoldSeparately/base.py

float4 _FoamClock; // seconds, how hard the wind blows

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
    c /= 1 + max(c.r, max(c.g, c.b)) * 0.14; // softens what would burn out
    c = min(c, 6);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

// Blue from above, green from the grass below.
half3 Air(half3 n) { return lerp(half3(0.22, 0.24, 0.12), half3(0.42, 0.54, 0.72), n.y * 0.5 + 0.5); }

// The sky without its clouds.
half3 Blue(half up) { return lerp(half3(0.58, 0.80, 0.98), half3(0.085, 0.32, 0.80), smoothstep(0.0, 0.55, up)); }

// All round, as something smooth mirrors it.
half3 Around(half3 r)
{
    half3 sky = Blue(r.y) + 0.35 * smoothstep(0.35, 0.9, sin(r.x * 5 + r.z * 2) * 0.5 + 0.5) * smoothstep(0.05, 0.4, r.y);
    half3 fence = half3(0.42, 0.26, 0.13);
    return lerp(lerp(half3(0.09, 0.20, 0.03), fence, smoothstep(-0.10, -0.04, r.y)), sky, smoothstep(0.12, 0.17, r.y));
}

// What is far away gets a little paler.
half3 Far(half3 c, float3 at) { return lerp(half3(0.60, 0.78, 0.94), c, exp(-max(0, distance(at, _WorldSpaceCameraPos) - 9) * 0.013)); }

float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}

// Which way the mower went there, 0 or 1: FoamLook.cs paints the blades the same.
float Stripe(float x) { return smoothstep(-0.12, 0.12, sin((x + 9) * 5.0671)); }
#endif
