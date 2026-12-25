// Shared by Masquerade's shaders: the ballroom's light, which was worked out in Blender (Art/Masquerade/light.py).
// All sums here are in linear light, whichever way the project is set.
#ifndef MASKED_INCLUDED
#define MASKED_INCLUDED
#include "UnityCG.cginc"

sampler2D _MaskedLight;  // the light on everything that never moves, by its second texture coordinates
sampler2D _MaskedAir;    // the light at chest height: 24 x 14 m of floor
sampler2D _MaskedAround; // all round from the middle of the room: 1024 x 512

float4 _MaskedMood;      // x: how bright the candles are; y: how frightened the room is, 0 to 1
float4 _MaskedFlash;     // the shot: where, and how bright

static const float TOP = 6; // the brightest light the pictures hold
static const float3 CHANDELIER = float3(7, 4.3, 0); // one in the middle, and one this far to either side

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
half3 Calm(half3 c) { return c / (1 + max(c.r, max(c.g, c.b)) * 0.22); }

half4 Out(half3 c, half a)
{
    c = min(c, 6);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

// While a pistol is out the room goes cold and dim.
half3 Mood(half3 light)
{
    light *= half3(0.95, 1.13, 1.42); // the eye gets used to candlelight, and the costumes have to keep their colours
    half grey = dot(light, half3(0.3, 0.5, 0.2));
    return lerp(light, grey * half3(0.62, 0.66, 0.9), _MaskedMood.y * 0.55) * _MaskedMood.x;
}

half3 Shot(float3 p, half3 n)
{
    float3 to = _MaskedFlash.xyz - p;
    float d = dot(to, to);
    return half3(1, 0.72, 0.4) * _MaskedFlash.w * saturate(dot(n, to * rsqrt(max(d, 0.01))) * 0.7 + 0.3) / (0.6 + d);
}

// The light on something that never moves. High up and out in the passages it fades away, so that the eye stays on the floor.
half3 Baked(float2 uv, float3 p, half3 n)
{
    half3 c = tex2D(_MaskedLight, uv).rgb;
    return Mood(c * c * TOP) * lerp(1, 0.10, smoothstep(3.6, 7.2, p.y)) * lerp(1, 0.02, smoothstep(12.8, 14.8, abs(p.x))) + Shot(p, n);
}

// Which way the light comes from at p, all three chandeliers together.
float3 LightFrom(float3 p)
{
    float3 a = float3(-CHANDELIER.x, CHANDELIER.yz) - p, b = float3(0, CHANDELIER.yz) - p, c = CHANDELIER - p;
    float x = 1 / dot(a, a), y = 1 / dot(b, b), z = 1 / dot(c, c);
    return normalize(a * x * sqrt(x) + b * y * sqrt(y) + c * z * sqrt(z));
}

// The light on somebody who walks through the room.
half3 AirLight(float3 p, half3 n)
{
    half3 c = tex2Dlod(_MaskedAir, float4((p.x + 12) / 24, (p.z + 7.5) / 14, 0, 0)).rgb;
    c *= c * TOP;
    float3 from = LightFrom(p);
    half lamp = saturate(dot(n, from) * 0.75 + 0.25) / (from.y * 0.75 + 0.25);
    half3 light = c * (0.55 + 0.75 * lamp);
    light += c * half3(1, 0.62, 0.4) * 0.2 * saturate(0.5 - n.y * 0.5); // what the floor throws back
    light += half3(0.10, 0.16, 0.34) * saturate(n.z * 0.8 + 0.2) * smoothstep(-4, 6, p.z); // the moon, from the windows
    return Mood(light) + Shot(p, n);
}

// What a mirror at p shows in direction r, blurrier the higher lod is. Nobody and nothing on the floor is in it.
half3 Around(float3 p, float3 r, float lod)
{
    float3 lo = float3(-12, 0, -13.6), hi = float3(12, 8, 6.5);
    p = clamp(p, lo + 0.02, hi - 0.02);
    float3 d = abs(r) < 1e-4 ? 1e-4 : r;
    float3 t = max((lo - p) / d, (hi - p) / d);
    r = normalize(p + d * min(min(t.x, t.y), t.z) - float3(0, 1.6, 0));
    float2 uv = float2(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5);
    half3 c = tex2Dlod(_MaskedAround, float4(uv, 0, lod)).rgb;
    return Mood(c * c * TOP);
}
#endif
