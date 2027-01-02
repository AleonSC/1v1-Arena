// Shared by Small Gods' shaders. Everything is worked out per corner and in the numbers the screen gets, as in 1998: no gamma, no
// smooth anything. The light in the hallway was worked out in Blender (Art/SmallGods/room.py); what moves gets the same lamps from here.
#ifndef GODS_INCLUDED
#define GODS_INCLUDED
#include "UnityCG.cginc"

float4 _GodsGrid;    // how many of the big pixels there are across and up: corners jump from one to the next. See GodsFilm.cs
float4 _GodsGlow;    // how bright the bulbs on the walls, the light from both ends and the lamp over the table are
float4 _GodsLong;    // x: how much longer the hallway has become, y: how it sways, z: the time
float4 _GodsBulb0, _GodsBulb1; // the suns the two gods hold: where, and how bright

static const half3 WARM = half3(1.30, 0.70, 0.24), COOL = half3(0.60, 0.62, 0.42), LAMP = half3(1.12, 0.88, 0.50), DARK = half3(0.070, 0.068, 0.030);

half3 Old(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return c;
    #else
    return LinearToGammaSpace(c);
    #endif
}

half4 Out(half3 c, half a)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return half4(c, a);
    #else
    return half4(GammaToLinearSpace(max(c, 0)), a);
    #endif
}

// Far from the table the hallway stretches, and it isn't quite straight either.
float3 Stretch(float3 p)
{
    float far = max(0, abs(p.z) - 2.6), way = p.z < 0 ? -1 : 1;
    p.z += way * far * _GodsLong.x;
    p.x += _GodsLong.y * far * far * 0.004;
    return p;
}

// To the nearest big pixel. Corners behind the eye stay where they are.
float4 Snap(float4 pos)
{
    if (pos.w > 0.06 && _GodsGrid.x > 1)
    {
        float2 half_ = _GodsGrid.xy * 0.5;
        pos.xy = floor(pos.xy / pos.w * half_ + 0.5) / half_ * pos.w;
    }
    return pos;
}

// Textures slide a bit over their triangles, for they are drawn without regard to depth. z is what to divide by.
float3 Slide(float2 uv, float w, float much) { float q = lerp(1, max(w, 0.02), much); return float3(uv * q, q); }

half One(float3 p, half3 n, float3 at, half reach, half soft)
{
    float3 to = at - p;
    float d = length(to);
    half f = max(0, dot(n, to / max(d, 0.001)) + soft) / (1 + soft);
    return sqrt(f / (1 + (d / reach) * (d / reach)));
}

half3 Suns(float3 p, half3 n)
{
    half s = _GodsBulb0.w * One(p, n, _GodsBulb0.xyz, 0.13, 0.15) + _GodsBulb1.w * One(p, n, _GodsBulb1.xyz, 0.13, 0.15);
    return half3(1.5, 1.22, 0.62) * s;
}

// The same lamps as in room.py, for whatever moves. Nothing casts a shadow.
half3 Lamps(float3 p, half3 n)
{
    half warm = One(p, n, float3(0.76, 1.82, 1.78), 0.75, 0.25) + One(p, n, float3(-2.01, 1.82, -3.1), 0.75, 0.25);
    float far = 0.5 + p.z * 0.045;
    half cool = (0.42 + 0.35 * abs(n.z)) * (n.z > 0 ? far : 0.8 * (1 - far));
    half lamp = 1.05 * One(p, n, float3(0, 1.98, 0), 1.05, 0.22) * saturate(1.3 - (p.y - 1.55) * 1.4);
    return WARM * (warm * 0.95 * _GodsGlow.x) + COOL * (cool * _GodsGlow.y) + LAMP * (lamp * _GodsGlow.z);
}
#endif
