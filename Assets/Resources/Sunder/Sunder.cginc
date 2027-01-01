// Shared by Skysunder's shaders: the storm, its light, and the haze. No Unity lights: a pale low sun, the sky, and four lamps
// that the fight carries round with it (SunderLook.cs sets them all). All sums here are in linear light.
#ifndef SUNDER_INCLUDED
#define SUNDER_INCLUDED
#include "UnityCG.cginc"

#define COLUMNS 14
#define LAMPS 4

float4 _SunderSun;                  // which way the sun is, and the time
float4 _SunderColumn[COLUMNS];      // x, z, radius, height; height 0: it has fallen
float4 _SunderLampAt[LAMPS];        // where, and one over its reach
float4 _SunderLamp[LAMPS];          // its light
float4 _SunderBlast[2];             // where each fighter's energy is, and how strong
float4 _SunderFlare[2];             // its light
float4 _SunderDim;                  // rgb: tint of everything but the fighters while someone has the stage. w: how much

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
float Clouds(float2 p) { return Noise(p) * 0.5 + Noise(p * 2.13 + 7.1) * 0.27 + Noise(p * 4.31 + 3.7) * 0.15 + Noise(p * 8.9) * 0.08; }

// The sky without its clouds: what the haze and the water take their colour from. A storm, so there is hardly any light in it but
// what the fighters make.
half3 Dusk(float3 way)
{
    half3 c = lerp(half3(0.105, 0.082, 0.125), half3(0.022, 0.018, 0.040), smoothstep(-0.05, 0.75, way.y));
    for (int i = 0; i < 2; i++)
    {
        float near = saturate(dot(way, normalize(_SunderBlast[i].xyz - _WorldSpaceCameraPos)));
        c += _SunderFlare[i].rgb * (_SunderBlast[i].w * (pow(near, 5) * 0.07 + pow(near, 40) * 0.10));
    }
    return c;
}

// How much of the sun gets past the columns.
half Sunlit(float3 p)
{
    float3 d = _SunderSun.xyz;
    float a = max(dot(d.xz, d.xz), 1e-4);
    half lit = 1;
    for (int i = 0; i < COLUMNS; i++)
    {
        float4 c = _SunderColumn[i];
        float2 o = p.xz - c.xy;
        float t = -dot(o, d.xz) / a;
        if (t < 0.4 || p.y + d.y * t > c.w) continue;
        lit *= smoothstep(-0.25, 0.25, length(o + d.xz * t) - c.z * 0.94);
    }
    return lit;
}

half3 Lamps(float3 p, half3 n)
{
    half3 c = 0;
    for (int i = 0; i < LAMPS; i++)
    {
        float3 to = _SunderLampAt[i].xyz - p;
        float far = length(to), k = saturate(1 - far * _SunderLampAt[i].w);
        c += _SunderLamp[i].rgb * (k * k * (0.35 + 0.65 * saturate(dot(n, to / max(far, 1e-3)))));
    }
    return c;
}

// Light from everywhere: cool from above, a little warmer off the water. And what gets through the clouds.
half3 Around(half3 n) { return lerp(half3(0.10, 0.06, 0.10), half3(0.20, 0.17, 0.27), n.y * 0.5 + 0.5); }
static const half3 SUNLIGHT = half3(0.34, 0.28, 0.42);

half3 Haze(half3 c, float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    half thick = 1 - exp(-far * 0.0042 * lerp(1.25, 0.45, saturate(p.y / 60)));
    return lerp(c, Dusk(float3(way.x, max(way.y, 0) * 0.5, way.z)), thick);
}

// A fighter's outline: moved out by so many times the ink's width, which is the same on the screen however far off it is, but never more than `most` metres.
float4 Grown(float3 world, float3 outward, float wide, float most)
{
    float4 p = mul(UNITY_MATRIX_VP, float4(world, 1));
    float ink = lerp(2.4, 1.4, smoothstep(5, 15, p.w)) * wide * 0.002 / abs(UNITY_MATRIX_P[1][1]) * p.w;
    float far = length(outward);
    return far < 1e-5 ? p : mul(UNITY_MATRIX_VP, float4(world + outward / far * min(ink, most), 1));
}

// While someone goes up a form, the world steps back.
half3 Stage(half3 c) { return lerp(c, dot(c, half3(0.3, 0.5, 0.2)) * _SunderDim.rgb, _SunderDim.w); }
#endif
