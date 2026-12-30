// What all of Big Crunch's shaders share: noise, and how round things are read without a seam. The numbers are those of the Deep field
// mock-up (Mockups/BigCrunch/looks.js). Colours are worked out as they look on a screen, whatever the project's colour space: the film they
// go to only keeps numbers (CrunchEye.cs).
#ifndef CRUNCH
#define CRUNCH
#include "UnityCG.cginc"

float _Clock; // seconds

float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Hash3(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }

float Noise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}
float Noise3(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(Hash3(i), Hash3(i + float3(1, 0, 0)), f.x), lerp(Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)), f.x), f.y);
    float b = lerp(lerp(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), f.x), lerp(Hash3(i + float3(0, 1, 1)), Hash3(i + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z);
}
float Clouds(float2 p) { float s = 0.0, a = 0.5; for (int i = 0; i < 6; i++) { s += a * Noise(p); p = p * 2.03 + 17.1; a *= 0.5; } return s; }
float Clouds3(float3 p) { float s = 0.0, a = 0.5; for (int i = 0; i < 4; i++) { s += a * Noise3(p); p = p * 2.03 + 7.1; a *= 0.5; } return s; }
#endif
