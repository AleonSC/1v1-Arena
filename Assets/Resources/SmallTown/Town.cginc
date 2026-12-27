// Shared by the shaders of Small Town: a model town on a table, on a sunny afternoon. The sun through the window is a Unity light, for its
// shadows; everything else comes from the _Town... globals that TownView.cs sets. All sums here are in linear light. What the models
// carry in their vertices: see Art/SmallTown/bench.py.
#ifndef TOWN_INCLUDED
#define TOWN_INCLUDED
#include "UnityCG.cginc"

float4 _TownEye;      // for each camera anew. x: 1 for the tiny one, y: how thick the air is, z: the time
float4 _TownBeam;     // xyz: where the giant's laser lands, w: how hot it is there
float4 _TownOpen;     // the house without its roof: low x and z, high x and z
float4 _TownState;    // x: how far off that roof is, y: how late it is, 0 to 1, z: a flash of light

static const float3 WINDOW = float3(0.18, 0.42, 0.89); // where the daylight comes from

float3 Pick(float3 c) // a colour as picked by eye, for reckoning with
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return pow(max(c, 0.0), 2.2);
    #else
    return GammaToLinearSpace(c);
    #endif
}

float4 TownOut(float3 c, float a)
{
    // Filmic: bright parts bend off softly instead of being cut.
    c = max(c, 0.0) * 0.92;
    c = (c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = pow(max(c, 0.0), 0.4545);
    #endif
    return float4(c, a);
}

float Hash(float3 p) { p = frac(p * 0.1031 + 0.071); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z * 5.17); }
float Noise(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y);
    float b = lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z);
}

// The room as things mirror it, and as it fades into the distance.
float3 TownRoom(float3 way)
{
    float up = way.y * 0.5 + 0.5, late = _TownState.y;
    float3 c = lerp(float3(0.17, 0.10, 0.06), float3(0.42, 0.40, 0.36), smoothstep(0.25, 0.9, up));
    float bright = saturate(dot(way, WINDOW));
    c += lerp(float3(0.85, 0.95, 1.05), float3(1.1, 0.72, 0.42), late) * (0.35 * pow(bright, 3.0) + 1.1 * smoothstep(0.90, 0.96, bright));
    return c;
}

float3 TownAir(float3 c, float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way), thick = 1.0 - exp(-max(far - 10.0, 0.0) * _TownEye.y);
    return lerp(c, TownRoom(way / max(far, 1e-3)) * 0.8, thick * 0.75);
}

struct Stuff { float3 color; float3 normal; float smooth; float metal; float open; float3 glow; float thin; };

float TownGloss(float3 n, float3 v, float3 l, float rough)
{
    float3 h = normalize(v + l);
    float a = max(rough * rough, 0.004), a2 = a * a, nh = saturate(dot(n, h)), d = nh * nh * (a2 - 1.0) + 1.0, lh = saturate(dot(l, h));
    return min(a2 / (d * d * max(lh * lh, 0.1) * (rough * 4.0 + 2.0)) * 0.3183, 30.0);
}

// room: low x and z, high x and z of the house this belongs to; lamp: what hangs from its ceiling, and how bright that is.
float3 TownLight(Stuff s, float3 p, float shadow, float3 l, float3 sun, float4 room, float4 lamp)
{
    float3 v = normalize(_WorldSpaceCameraPos - p), n = s.normal;
    float nv = saturate(dot(n, v)), up = n.y * 0.5 + 0.5, rough = clamp(1.0 - s.smooth, 0.08, 1.0), late = _TownState.y;
    float3 body = s.color * (1.0 - s.metal), f0 = lerp(float3(0.04, 0.04, 0.04), s.color, s.metal);

    // Indoors there is a lamp instead of the sky, for as long as the roof is on. A wall belongs to the side it faces.
    float3 q = p + n * 0.12;
    float2 in0 = step(room.xy, q.xz), in1 = step(q.xz, room.zw);
    float inside = in0.x * in0.y * in1.x * in1.y * step(q.y, lamp.y + 1.0) * step(0.001, lamp.w);
    float2 mid = (room.xy + room.zw) * 0.5;
    float2 off = step(_TownOpen.xy, mid) * step(mid, _TownOpen.zw);
    float lit = inside * (1.0 - off.x * off.y * _TownState.x);

    float3 sky = lerp(float3(0.50, 0.55, 0.64), float3(0.52, 0.42, 0.38), late), low = float3(0.24, 0.17, 0.11);
    float side = saturate(dot(n, WINDOW) * 0.5 + 0.5);
    float3 around = (lerp(low, sky, up * up * 0.6 + up * 0.4) * (0.62 + 0.55 * side)) * lerp(s.open, 1.0, 0.08);
    around = lerp(around, around * 0.34 + float3(0.09, 0.065, 0.04) * s.open, lit);
    float3 c = body * around;

    float nl = dot(n, l);
    c += (body * (saturate(nl) + s.thin * saturate(0.35 - nl * 0.65)) + f0 * (TownGloss(n, v, l, rough) * saturate(nl) * 2.2)) * sun * (shadow * smoothstep(0.0, 0.35, s.open));

    if (inside > 0.0)
    {
        float3 to = lamp.xyz - p;
        float far = dot(to, to), gets = lamp.w * lerp(0.25, 1.0, lit) / (1.0 + far * 0.075);
        to /= sqrt(max(far, 1e-3));
        c += (body * (saturate(dot(n, to)) * 0.8 + 0.2) + f0 * (TownGloss(n, v, to, max(rough, 0.2)) * saturate(dot(n, to)))) * float3(1.0, 0.76, 0.46) * (gets * s.open);
    }

    if (_TownBeam.w > 0.0) // white-hot in the middle, and orange on all that's near
    {
        float3 to = _TownBeam.xyz + float3(0.0, 0.25, 0.0) - p;
        float far = length(to);
        c += body * float3(6.0, 1.5, 0.3) * (_TownBeam.w * (exp(-far * 5.0) * 8.0 + 0.35 * (saturate(dot(n, to / max(far, 1e-3))) * 0.8 + 0.2) / (1.0 + far * far * 1.2)));
    }

    float3 r = reflect(-v, n), f = f0 + (max(1.0 - rough, f0) - f0) * pow(1.0 - nv, 5.0);
    c += TownRoom(r) * f * (lerp(0.3, 1.0, s.smooth) * s.open * lerp(1.0, 0.35, lit));
    return c + s.glow + body * _TownState.z;
}
#endif
