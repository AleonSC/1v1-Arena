// Shared by the Dead Air shaders: the ship's light, which was worked out in Blender (Art/DeadAir/light.py).
// Three pictures hold it, each with the rooms' lamps in red, the alarm in green and what glows by itself in blue. Every
// room has a colour and a strength for each of them right now. All sums are in linear light, whichever way the project is set.
#ifndef DEADAIR_INCLUDED
#define DEADAIR_INCLUDED
#include "UnityCG.cginc"

sampler2D _ShipLight; // on everything that never moves, by its second texture coordinates
sampler2D _ShipAir;   // at chest height, by where it is on the deck
sampler2D _ShipRooms; // all round from the middle of each room: 4 x 4 panoramas of 512 x 256, the 13th a control room

float4 _ShipLamp[18];  // twelve rooms, then the six control rooms
float4 _ShipAlarm[18];
float4 _ShipGlow[18];
float4 _ShipBox[18];   // each room's walls: x and z from, x and z to
float4 _ShipEye[18];   // where its panorama was taken from; w: -1 if it's the same room turned round
float4 _ShipFog[18];   // steam: its colour, and how thick it is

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

// The same rooms as Ship.cs.
int RoomOf(float3 p)
{
    float z = abs(p.z);
    if (p.x < -16) return z > 7 ? (p.z > 0 ? 12 : 13) : 0;
    if (p.x > 16) return z > 6 ? (p.z > 0 ? 14 : 15) : 3;
    if (z > 10.3) return p.z > 0 ? 16 : 17;
    if (z < 1.5) return p.x < 0 ? 1 : 2;
    return (int)clamp(floor((p.x + 16) / 8), 0, 3) + (p.z > 0 ? 4 : 8);
}

half3 Mix(half3 stored, int room)
{
    half3 l = stored * stored * 4;
    return l.r * _ShipLamp[room].rgb + l.g * _ShipAlarm[room].rgb + l.b * _ShipGlow[room].rgb;
}

half3 AirLight(float3 p, half3 n, int room)
{
    // A little way out from the surface: what stands against a wall, or round a screen, isn't lit by what is inside it.
    half3 stored = tex2Dlod(_ShipAir, float4((p.xz + n.xz * 0.35 + float2(25, 13)) / float2(50, 26), 0, 0)).rgb;
    stored.b = min(stored.b, room > 11 ? 0.25 : 0.7);
    half3 l = Mix(stored, room);
    return l * (0.62 + 0.38 * n.y) + dot(l, 0.05);
}

// What a mirror at p shows in direction r, blurrier the higher lod is.
half3 Around(float3 p, float3 r, int room, float lod)
{
    float4 eye = _ShipEye[room], box = _ShipBox[room];
    float3 lo = float3(box.x, 0, box.y), hi = float3(box.z, 2.8, box.w);
    p = clamp(p, lo + 0.02, hi - 0.02);
    float3 d = abs(r) < 1e-4 ? 1e-4 : r;
    float3 t = max((lo - p) / d, (hi - p) / d);
    r = normalize(p + d * min(min(t.x, t.y), t.z) - eye.xyz);
    r.xz *= eye.w;
    float2 uv = float2(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5);
    float edge = exp2(lod) * 0.5;
    uv = clamp(uv, float2(edge / 512, edge / 256), 1 - float2(edge / 512, edge / 256));
    int n = min(room, 12);
    return Mix(tex2Dlod(_ShipRooms, float4((uv + float2(n % 4, n / 4)) / 4, 0, lod)).rgb, room);
}

// Steam between the eye and p, which hangs in the room it was let into.
half3 Steamed(half3 c, float3 p, int room)
{
    int mine = RoomOf(_WorldSpaceCameraPos);
    float far = distance(p, _WorldSpaceCameraPos), most = max(_ShipFog[room].a, _ShipFog[mine].a);
    half3 white = lerp(_ShipFog[room].rgb, _ShipFog[mine].rgb, step(_ShipFog[room].a, _ShipFog[mine].a));
    float swirl = 0.75 + 0.25 * sin(p.x * 1.7 + _Time.y * 1.3) * sin(p.y * 2.3 - _Time.y * 2.1) * sin(p.z * 1.9 + _Time.y);
    return lerp(white, c, exp(-far * most * swirl));
}
#endif
