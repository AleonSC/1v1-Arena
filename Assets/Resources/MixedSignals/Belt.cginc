// Shared by the shaders of Mixed Signals: a white factory hall in soft daylight. Its light was worked out in Blender (Art/MixedSignals/hall.py):
// Light.png is what falls on everything that stands still, Around.png is what there is to see all round, six times over: sharp, four times
// blurrier, and what falls on something that faces that way. All sums are in linear light, whichever way the project is set. One Unity
// light only casts shadows.
#ifndef BELT_INCLUDED
#define BELT_INCLUDED
#include "UnityCG.cginc"

float4 _BeltClock;            // time, how much of the light is left (it goes down for the end), 0, 0
float4 _BeltSpot;             // where the lamp points once the slots are opened: x and z on a station, how wide, how bright
sampler2D _BeltLight, _BeltAround;

static const float3 ROOM = float3(9.0, 4.4, 6.2), EYE = float3(0, 1.5, 0); // as in hall.py
static const float STATION = 0.74, TOP = 4.0, EXPOSE = 1.0;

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

half4 Out(half3 c, half a)
{
    // Whites roll off softly instead of burning out
    c = c * (1 + c * 0.10) / (1 + c * 0.42) * 1.22;
    c = min(c, 6);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

half3 Bright(half3 c) { return c * c * TOP * EXPOSE; }

half3 Row(half3 r, half k)
{
    float2 uv = float2(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5);
    uv.x = clamp(uv.x, 0.001, 0.999);
    uv.y = (k + clamp(uv.y, 0.004, 0.996)) / 6;
    return Bright(tex2Dlod(_BeltAround, float4(uv, 0, 0)).rgb);
}

// What falls on something that faces n.
half3 Falls(half3 n) { return Row(n, 5); }

// What is seen from p in direction r. The walls are where they are, not endlessly far away.
half3 Seen(float3 p, half3 r, half rough)
{
    p = clamp(p, -ROOM * 0.98, ROOM * 0.98); p.y = max(p.y, 0.02);
    float3 far = max((ROOM - p) / (abs(r) + 1e-4) * step(0, r), 0) + (p - float3(-ROOM.x, 0, -ROOM.z)) / (abs(r) + 1e-4) * (1 - step(0, r));
    float3 hit = p + r * min(far.x, min(far.y, far.z));
    half3 d = normalize(lerp(hit - EYE, r, rough * 0.5));
    half k = rough < 0.28 ? rough < 0.12 ? rough / 0.12 : 1 + (rough - 0.12) / 0.16 : rough < 0.5 ? 2 + (rough - 0.28) / 0.22 : 3 + saturate((rough - 0.5) / 0.25);
    half a = floor(min(k, 3.999));
    return lerp(Row(d, a), Row(d, a + 1), k - a);
}

// How much a surface throws back at this angle, light from all round taken together.
half3 Shine(half3 spec, half rough, half facing)
{
    half4 r = rough * half4(-1, -0.0275, -0.572, 0.022) + half4(1, 0.0425, 1.04, -0.04);
    half a = min(r.x * r.x, exp2(-9.28 * facing)) * r.x + r.y;
    return spec * (-1.04 * a + r.z) + saturate(1.04 * a + r.w);
}

float Noise(float3 p)
{
    float3 i = floor(p), f = p - i; f = f * f * (3 - 2 * f);
    float4 h = i.x + i.y * 57 + 113 * i.z + float4(0, 57, 113, 170);
    float4 a = frac(sin(h) * 43758.5453), b = frac(sin(h + 1) * 43758.5453), c = lerp(a, b, f.x);
    float2 d = lerp(c.xz, c.yw, f.y);
    return lerp(d.x, d.y, f.z);
}

struct Stuff { half3 paint; half smooth, metal, open; };

// The lamp that points at a slot once they are opened: one over each station.
half Lamp(float3 p)
{
    float2 q = p.z < 0 ? p.xz : -p.xz;
    return _BeltSpot.w * smoothstep(_BeltSpot.z, _BeltSpot.z * 0.4, length(q - float2(_BeltSpot.x, _BeltSpot.y - STATION)));
}

// fall: the light that arrives. For what moves, that comes from Falls and the lamps overhead.
half3 Lit(Stuff s, float3 p, half3 n, half3 v, half3 fall)
{
    half rough = 1 - s.smooth, day = _BeltClock.y;
    half3 spec = lerp(half3(0.04, 0.04, 0.04), s.paint, s.metal);
    half shut = saturate(dot(fall, half3(0.35, 0.4, 0.25)) * 1.5 + 0.1);
    fall = fall * day + half3(1.0, 0.93, 0.8) * 1.3 * Lamp(p) * saturate(n.y * 0.7 + 0.45);
    half3 c = s.paint * (1 - s.metal) * fall;
    c += Seen(p, reflect(-v, n), rough) * Shine(spec, rough, saturate(dot(n, v))) * lerp(shut, 1, 0.12) * lerp(0.25, 1, day);
    return c;
}

// The light on something that moves: from the windows all round, and from the lamps, which others can stand in the way of.
half3 Moving(float3 p, half3 n, half open, half shade)
{
    half3 lamps = half3(1.0, 0.97, 0.92) * 0.62 * saturate(dot(n, normalize(half3(-0.30, 1, -0.22))) * 0.8 + 0.2);
    return (Falls(n) * lerp(0.62, 0.74, shade) + lamps * shade) * open;
}
#endif
