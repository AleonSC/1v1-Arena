// Shared by Updraft's shaders: the evening over the town. No Unity lights: a low sun, a sky, and haze (see FoldLook.cs).
// All sums here are in linear light.
#ifndef FOLD_INCLUDED
#define FOLD_INCLUDED
#include "UnityCG.cginc"

float4 _FoldTime;            // the time, where the wind blows to (x, z), how hard
float _FoldClear;            // 0: as hazy as it is. 1: the air is clear, for a look at the whole town
sampler2D _FoldShade;        // how high the shadows of the town reach, in metres, seen from above
float4 _FoldShadeAt;         // where that picture begins (x, z), and one over its size

static const float3 SUN = float3(0.5353, 0.2588, 0.8040); // towards it; FoldLook.Sun is the same
static const half3 SUNLIGHT = half3(2.35, 1.30, 0.62);
static const half3 HORIZON = half3(0.98, 0.50, 0.24), FARSIDE = half3(0.40, 0.29, 0.36), ZENITH = half3(0.055, 0.115, 0.27);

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
    // Bright things bend over towards white instead of being cut off.
    c = min(c, 12);
    c = c * (1 + c * 0.055) / (1 + c * 0.42);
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
float Clouds(float2 p) { return Noise(p) * 0.5 + Noise(p * 2.13 + 7.1) * 0.27 + Noise(p * 4.31 + 3.7) * 0.15 + Noise(p * 8.9) * 0.08; }

// The sky without its clouds: what glass and water reflect, and what haze looks like.
half3 Sky(float3 d)
{
    float s = dot(d, SUN), flat = saturate(dot(normalize(d.xz + 1e-5), normalize(SUN.xz)) * 0.5 + 0.5);
    half3 low = lerp(FARSIDE, HORIZON, flat * flat);
    float up = saturate(d.y);
    half3 c = lerp(low, ZENITH, 1 - exp(-up * 3.4));
    c = lerp(c, half3(0.62, 0.30, 0.27), 0.30 * exp(-abs(up - 0.17) * 9) * flat); // a rosy band
    c += HORIZON * (0.55 * pow(saturate(s), 10) + 0.9 * pow(saturate(s), 90));
    return c;
}

// Light that is lost on the way to the eye, and what comes instead. It lies thickest over the streets.
half3 Haze(half3 c, float3 p)
{
    float3 to = p - _WorldSpaceCameraPos;
    float far = length(to);
    to /= max(far, 1e-3);
    float low = 0.5 + 0.9 * exp(-max(min(p.y, _WorldSpaceCameraPos.y), 0) * 0.022);
    float k = 1 - exp(-pow(far * 0.00125 * low * (1 - 0.72 * _FoldClear), 1.15));
    half3 air = Sky(normalize(float3(to.x, 0.035, to.z)));
    return lerp(c, air * 0.86, k * 0.94);
}

// 1: the sun gets here.
half Sunny(float3 p, float3 n)
{
    float2 at = (p.xz + n.xz * 1.6 + SUN.xz * 0.9 - _FoldShadeAt.xy) * _FoldShadeAt.zw;
    if (any(at < 0.002) || any(at > 0.998)) return 1;
    float high = tex2Dlod(_FoldShade, float4(at, 0, 0)).r;
    return smoothstep(high - 0.8, high + 1.8, p.y + n.y * 0.5);
}

// The sky from all around: cold from above, warm from the horizon, little of it down between the houses.
half3 Ambient(float3 p, half3 n)
{
    half3 up = half3(0.21, 0.27, 0.42), side = lerp(half3(0.20, 0.17, 0.23), half3(0.46, 0.27, 0.17), saturate(dot(n.xz, normalize(SUN.xz)) * 0.5 + 0.5)), down = half3(0.12, 0.08, 0.07);
    return n.y > 0 ? lerp(side, up, n.y) : lerp(side, down, -n.y);
}

half3 Lit(half3 base, float3 p, half3 n, half sun, half open) { return base * (SUNLIGHT * (saturate(dot(n, SUN)) * sun) + Ambient(p, n) * open); }

// How much of the stretch of w around x lies between a and b, in a row of ones: stripes that stay calm however small they get.
float Cover(float x, float a, float b, float w)
{
    w = max(w, 1e-4);
    float2 e = x + float2(-0.5, 0.5) * w, i = floor(e) * (b - a) + clamp(frac(e) - a, 0, b - a);
    return (i.y - i.x) / w;
}
#endif
