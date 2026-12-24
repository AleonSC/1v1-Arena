// Shared by Heist.shader and HeistGlass.shader: the museum's light, which was worked out in Blender (Art/Heist/bake.py).
// Three pictures hold it, each with moonlight in red, the lamps in green and the alarm in blue; how much of each there is
// right now is in _HeistPower. All sums here are in linear light, whichever way the project is set.
#ifndef HEIST_INCLUDED
#define HEIST_INCLUDED
#include "UnityCG.cginc"

sampler2D _HeistLight; // on everything that never moves, by its second texture coordinates
sampler2D _HeistAir;   // at chest height, by where it is on the floor
sampler2D _HeistRooms; // all round from the middle of each room: 3 x 3 panoramas of 512 x 256

float4 _HeistPower;     // moon, lamps, alarm; w: how much the goggles of whoever is looking add
half4 _HeistMoon, _HeistAlarm;
half4 _HeistLamps[9];   // the colour of each room's lamps
float4 _HeistEyes[9];   // where each panorama was taken from
float4 _HeistWatch[9];  // each room's security camera: x, z, and which way it looks
half4 _HeistWatched[9]; // the colour of what it sees; black = no camera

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

// For light that is added to what's on screen already, without knowing what that is. With gamma, plain adding would
// make faint light far too strong: this adds what it would come to on something as bright as `on`.
half4 Over(half3 c, half a, half on)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return half4(Out(c + on, 0).rgb - Out(on, 0).rgb, a);
    #else
    return Out(c, a);
    #endif
}

int RoomOf(float3 p) { return (int)(step(-6, p.x) + step(6, p.x) + 3 * (step(-6, p.z) + step(6, p.z)) + 0.5); }

half3 Mix(half3 stored, int room)
{
    half3 l = stored * stored * 4 * _HeistPower.xyz;
    return l.r * _HeistMoon.rgb + l.g * _HeistLamps[room].rgb + l.b * _HeistAlarm.rgb;
}

half3 AirLight(float3 p, half3 n, int room)
{
    half3 l = Mix(tex2Dlod(_HeistAir, float4((p.xz + float2(21, 16)) / float2(42, 32), 0, 0)).rgb, room);
    return l * (0.62 + 0.38 * n.y) + dot(l, 0.05);
}

// What a mirror at p shows in direction r, blurrier the higher lod is.
half3 Around(float3 p, float3 r, int room, float lod)
{
    float3 at = _HeistEyes[room].xyz;
    int cx = room % 3, cz = room / 3;
    float3 lo = float3(cx == 0 ? -20.75 : cx == 1 ? -5.75 : 6.25, 0, cz == 0 ? -15.75 : cz == 1 ? -5.75 : 6.25);
    float3 hi = float3(cx == 0 ? -6.25 : cx == 1 ? 5.75 : 20.75, room == 4 ? 7.6 : 5, cz == 0 ? -6.25 : cz == 1 ? 5.75 : 15.75);
    p = clamp(p, lo + 0.02, hi - 0.02);
    float3 d = abs(r) < 1e-4 ? 1e-4 : r;
    float3 t = max((lo - p) / d, (hi - p) / d);
    r = normalize(p + d * min(min(t.x, t.y), t.z) - at);
    float2 uv = float2(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5);
    float edge = exp2(lod) * 0.5;
    uv = clamp(uv, float2(edge / 512, edge / 256), 1 - float2(edge / 512, edge / 256));
    return Mix(tex2Dlod(_HeistRooms, float4((uv + float2(cx, cz)) / 3, 0, lod)).rgb, room);
}

// The patch of floor and wall that a security camera is looking at, with a grid that slides over it.
half3 Watched(float3 p, half3 n, int room)
{
    half4 c = _HeistWatched[room];
    float2 to = p.xz - _HeistWatch[room].xy;
    float away = length(to);
    float along = dot(to / max(away, 0.001), _HeistWatch[room].zw);
    float in_ = smoothstep(0.899, 0.912, along) * step(away, 10.5) * smoothstep(3.0, 1.9, p.y);
    float edge = in_ * (1 - smoothstep(0.912, 0.93, along)) + in_ * smoothstep(10.3, 10.42, away);
    float sweep = smoothstep(0.93, 1.0, frac(away * 0.25 - _Time.y * 0.55));
    return c.rgb * in_ * (0.1 + 0.3 * sweep) + c.rgb * saturate(edge) * 0.8 * c.a;
}
#endif
