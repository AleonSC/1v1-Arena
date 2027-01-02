// What the shaders of Hang Time share: noise, the night's haze, and how grey goes to the screen.
#ifndef HANG_INCLUDED
#define HANG_INCLUDED

#include "UnityCG.cginc"

float4 _HangNow; // seconds, how much the lights may flicker

float Hash1(float n) { return frac(sin(n) * 43758.5453); }
float Hash2(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), f.x), lerp(Hash2(i + float2(0, 1)), Hash2(i + float2(1, 1)), f.x), f.y);
}
float Cloud(float2 p)
{
    float a = 0.5, s = 0.0;
    for (int i = 0; i < 5; i++) { s += a * Noise(p); p = p * 2.03 + 17.1; a *= 0.5; }
    return s;
}
float Grey(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }

/// All of it is worked out as it looks on the screen. alpha: 0 for the two of them, 1 for everything else (HangFilm.shader draws light round them).
float4 HangOut(float3 c, float alpha)
{
    #ifndef UNITY_COLORSPACE_GAMMA
    c = GammaToLinearSpace(c);
    #endif
    return float4(c, alpha);
}

float Haze(float light, float3 world, float dist)
{
    float fog = 1.0 - exp(-dist / 170.0);
    float haze = lerp(0.54, 0.24, saturate(world.y / 120.0)) + 0.16 * exp(-abs(world.y - 6.0) / 14.0);
    return lerp(light, haze, fog * fog * 0.96);
}

#endif
