// Shared by Golden Parachute's shaders: a clear morning high up, its light, and the haze between you and the ground. No Unity
// lights but the shadows of the sun. All sums here are in linear light.
#ifndef CHUTE_INCLUDED
#define CHUTE_INCLUDED
#include "UnityCG.cginc"

static const float3 SUN = float3(-0.408, 0.816, -0.408); // the light in ChuteView.cs comes from there, too
static const half3 SUNLIGHT = half3(1.45, 1.30, 1.05);
#define TILE 2400.0 // metres across Ground.jpg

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
    c /= 1 + max(0, max(c.r, max(c.g, c.b)) - 0.75) * 0.45; // softens what would burn out
    c = min(c, 4);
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
float Heaps(float2 p) { return Noise(p) * 0.52 + Noise(p * 2.13 + 7.1) * 0.27 + Noise(p * 4.31 + 3.7) * 0.14 + Noise(p * 8.9) * 0.07; }

// The sky without clouds: what the haze takes its colour from.
half3 Day(float3 way)
{
    float up = saturate(way.y), close = saturate(dot(way, SUN));
    half3 c = lerp(half3(0.62, 0.79, 0.92), half3(0.19, 0.46, 0.86), smoothstep(0.0, 0.32, up));
    c = lerp(c, half3(0.035, 0.15, 0.52), smoothstep(0.18, 0.95, up));
    return c + half3(1.0, 0.86, 0.62) * (pow(close, 7) * 0.10 + pow(close, 60) * 0.25);
}

half3 Around(half3 n) { return lerp(half3(0.30, 0.34, 0.24), half3(0.42, 0.55, 0.78), n.y * 0.5 + 0.5); }

// How much air lies between here and there: it is thinner higher up.
half Thick(float far, float low, float high)
{
    float mean = exp(-low / 2600) - exp(-high / 2600), tall = max(high - low, 1) / 2600;
    return 1 - exp(-pow(far * 0.00021 * mean / tall, 1.15));
}

half3 Haze(half3 c, float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    half thick = Thick(far, min(p.y, _WorldSpaceCameraPos.y), max(p.y, _WorldSpaceCameraPos.y) + 1);
    return lerp(c, Day(normalize(float3(way.x, max(way.y, 0) * 0.5 + 0.015, way.z))), thick);
}

struct ShadowIn { V2F_SHADOW_CASTER; };
ShadowIn ShadowVert(appdata_base v) { ShadowIn o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
half4 ShadowFrag(ShadowIn i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
#endif
