// Shared by Ace High's shaders: a bright afternoon, its light, and the haze. No Unity lights: a sun, the sky, and shade that
// was worked out beforehand (AcesLook.cs sets it all). All sums here are in linear light.
#ifndef ACE_INCLUDED
#define ACE_INCLUDED
#include "UnityCG.cginc"

float4 _AceSun;             // which way the sun is, and the time
sampler2D _AceClouds;       // the shade of the clouds, laid out flat at sea level along the sun's rays
sampler2D _AceShore;        // red: how far the nearest rock is. green: how much sun gets past the islands, at sea level
#define SPAN 2200.0         // metres across either of them

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return GammaToLinearSpace(c);
    #else
    return c;
    #endif
}

// A colour picked by eye, which Unity never converts: vertex colours, vectors.
half3 Pick(half3 c) { return GammaToLinearSpace(c); }

half4 Out(half3 c, half a)
{
    c = min(c, 8);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030) + float2(0.071, 0.113)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.31); }
float Noise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}
float Heaps(float2 p) { return Noise(p) * 0.5 + Noise(p * 2.13 + 7.1) * 0.27 + Noise(p * 4.31 + 3.7) * 0.15 + Noise(p * 8.9) * 0.08; }

// The same, with how steeply it climbs either way in yz.
float3 Slope(float2 p)
{
    float2 i = floor(p), f = p - i, u = f * f * (3 - 2 * f), d = 6 * f * (1 - f);
    float a = Hash(i), b = Hash(i + float2(1, 0)) - a, c = Hash(i + float2(0, 1)) - a, k = Hash(i + float2(1, 1)) - a - b - c;
    return float3(a + b * u.x + c * u.y + k * u.x * u.y, d * (float2(b, c) + k * u.yx));
}

// Noise on a rock face, seen square on from whichever side it faces most. xyz: which way it climbs, and how steeply. w: how high.
float4 Face(float3 p, float3 n, float2 size)
{
    float3 w = pow(abs(n), 4), v;
    w /= w.x + w.y + w.z;
    w *= step(0.05, w);
    float4 sum = 0;
    if (w.x > 0) { v = Slope(p.zy * size); sum += float4(0, v.z * size.y, v.y * size.x, v.x) * w.x; }
    if (w.z > 0) { v = Slope(p.xy * size + 17.3); sum += float4(v.y * size.x, v.z * size.y, 0, v.x) * w.z; }
    if (w.y > 0) { v = Slope(p.xz * size.x + 5.1); sum += float4(v.y * size.x, 0, v.z * size.x, v.x) * w.y; }
    return sum / (w.x + w.y + w.z);
}

static const half3 SUNLIGHT = half3(1.42, 1.22, 0.90);

// The sky without its clouds: what the haze and the water take their colour from.
half3 Day(float3 way)
{
    float up = saturate(way.y), close = saturate(dot(way, _AceSun.xyz));
    half3 c = lerp(half3(0.56, 0.75, 0.90), half3(0.20, 0.47, 0.84), smoothstep(0.0, 0.30, up));
    c = lerp(c, half3(0.045, 0.17, 0.52), smoothstep(0.16, 0.95, up));
    float side = saturate(dot(normalize(float3(way.x, 0.02, way.z)), normalize(float3(_AceSun.x, 0.02, _AceSun.z))) * 0.5 + 0.5);
    c += half3(0.30, 0.17, 0.04) * pow(side, 5) * (1 - smoothstep(0.0, 0.42, up));
    return c + half3(1.0, 0.82, 0.52) * (pow(close, 6) * 0.10 + pow(close, 42) * 0.20);
}

// How much of the sun gets past the clouds. They are higher than most things, so what flies above them is only half fooled.
half CloudShade(float3 p)
{
    float2 at = (p.xz - _AceSun.xz / _AceSun.y * p.y) / SPAN + 0.5;
    return lerp(1, tex2Dlod(_AceClouds, float4(at, 0, 0)).r, saturate((330 - p.y) / 160));
}

// Light from everywhere: blue from above, and green off the water.
half3 Around(half3 n) { return lerp(half3(0.13, 0.27, 0.28), half3(0.36, 0.47, 0.64), n.y * 0.5 + 0.5); }

half3 Haze(half3 c, float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    half thick = 1 - exp(-pow(far * 0.00052, 1.25) * lerp(1.15, 0.6, saturate(p.y / 300)));
    return lerp(c, Day(normalize(float3(way.x, max(way.y, 0) * 0.5 + 0.015, way.z))), thick);
}
#endif
