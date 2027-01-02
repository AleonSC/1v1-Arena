// What the shaders of Double Time share: the time and the beat, noise, the sky and the haze. All of it is worked out as it looks on the screen.
#ifndef SECTOR_INCLUDED
#define SECTOR_INCLUDED

#include "UnityCG.cginc"

float4 _SectorNow; // seconds, beats of the song, how bright a beat is just now, how much there is of the music

float Hash1(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
float Hash2(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), f.x), lerp(Hash2(i + float2(0, 1)), Hash2(i + float2(1, 1)), f.x), f.y);
}
float Cloud(float2 p) { return Noise(p) * 0.55 + Noise(p * 2.1 + 7.3) * 0.3 + Noise(p * 4.3 + 3.1) * 0.15; }

static const float3 Cyan = float3(0.10, 0.94, 1.0), Pink = float3(1.0, 0.165, 0.427), Amber = float3(1.0, 0.745, 0.10), Violet = float3(0.545, 0.24, 1.0), White = float3(0.91, 0.98, 1.0), Ink = float3(0.027, 0.024, 0.059);
float3 Neon(float k) { k = frac(k) * 4.0; return k < 1.0 ? Cyan : k < 2.0 ? Pink : k < 3.0 ? Amber : Violet; }

/// up: 0 at the horizon. Dusk behind a city that never goes dark.
float3 SkyAt(float up)
{
    float t = saturate(1.0 - up / 0.62);
    float3 c = lerp(float3(0.027, 0.02, 0.086), float3(0.11, 0.047, 0.27), smoothstep(0.0, 0.42, t));
    c = lerp(c, float3(0.416, 0.078, 0.408), smoothstep(0.38, 0.78, t));
    c = lerp(c, float3(0.86, 0.15, 0.37), smoothstep(0.76, 0.95, t));
    return lerp(c, float3(1.0, 0.45, 0.24), smoothstep(0.93, 1.0, t));
}

float3 Haze(float3 c, float3 world)
{
    float far = length(world - _WorldSpaceCameraPos), f = 1.0 - exp(-pow(far / 105.0, 1.7));
    float3 mist = lerp(float3(0.33, 0.07, 0.34), float3(0.12, 0.05, 0.26), saturate((world.y - _WorldSpaceCameraPos.y) / 45.0));
    return lerp(c, mist, f * 0.93);
}

float4 Shown(float3 c, float alpha)
{
    #ifndef UNITY_COLORSPACE_GAMMA
    c = GammaToLinearSpace(c);
    #endif
    return float4(c, alpha);
}

#endif
