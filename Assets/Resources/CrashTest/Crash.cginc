// Shared by the lab's shaders: its light, which was worked out in Blender (Art/CrashTest/light.py).
// All sums here are in linear light, whichever way the project is set.
#ifndef CRASH_INCLUDED
#define CRASH_INCLUDED
#include "UnityCG.cginc"

sampler2D _CrashLight;  // on everything that never moves, by its second texture coordinates
sampler2D _CrashAround; // the room all round, from head height in the middle: 1024 x 512
float4 _CrashPower;     // x: how strong the light is; y: how strongly the one real light, and its shadows, count

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return GammaToLinearSpace(c);
    #else
    return c;
    #endif
}

// A colour picked by eye, such as a vertex colour, which Unity never converts.
half3 Pick(half3 c) { return GammaToLinearSpace(c); }

// Softens what would burn out, the way an eye would.
half3 Calm(half3 c) { return c / (1 + max(c.r, max(c.g, c.b)) * 0.2); }

half4 Out(half3 c, half a)
{
    c = min(c, 6);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

// For light that is added to what's on screen already: see Heist.cginc.
half4 Over(half3 c, half a, half on)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return half4(Out(c + on, 0).rgb - Out(on, 0).rgb, a);
    #else
    return Out(c, a);
    #endif
}

half3 Stored(half3 s) { return s * s * 4 * _CrashPower.x; }

// The light in the air, for whatever moves: bright from the panels above, and what the pale floor throws back.
half3 AirLight(float3 p, half3 n)
{
    half up = n.y * 0.5 + 0.5;
    half3 l = lerp(half3(0.36, 0.36, 0.35), half3(0.8, 0.79, 0.76), up * up * (3 - 2 * up));
    // A little darker towards the walls, where there are no panels.
    float2 off = saturate(abs(p.xz) / float2(8.4, 6.4) - 0.45);
    return l * (1 - 0.5 * dot(off, off)) * _CrashPower.x;
}

// What a mirror at p shows in direction r, blurrier the higher lod is.
half3 Around(float3 p, float3 r, float lod)
{
    const float3 at = float3(0, 1.45, 0), lo = float3(-8.4, 0, -6.4), hi = float3(8.4, 3.75, 6.4);
    p = clamp(p, lo + 0.02, hi - 0.02);
    float3 d = abs(r) < 1e-4 ? 1e-4 : r;
    float3 t = max((lo - p) / d, (hi - p) / d);
    r = normalize(p + d * min(min(t.x, t.y), t.z) - at);
    float2 uv = float2(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5);
    float edge = exp2(lod) * 0.5;
    uv.y = clamp(uv.y, edge / 512, 1 - edge / 512);
    return Stored(tex2Dlod(_CrashAround, float4(uv, 0, lod)).rgb);
}
#endif
