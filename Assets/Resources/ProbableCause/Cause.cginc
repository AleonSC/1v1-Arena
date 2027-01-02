// Shared by the shaders of Probable Cause: the opening titles of a cop show, printed in a few flat inks. Nothing has a colour of its own until
// a light falls on it. The torch, the headlights and the lamps in the car show what it is, the strobes make it red or blue, and the rest is night.
// Every light is an amount, and wherever that gets over a threshold the next ink goes on, with some grit along the edge. No shades, no gloss.
// The moon, the cruiser's headlights and the torch are Unity lights, for their shadows; everything else comes from the _Cause... globals that
// CauseNight.cs sets. All colours in here are picked by eye; CauseOut turns them into what the screen wants. What the models carry in their
// vertices: see Art/ProbableCause/layby.py.
#ifndef CAUSE_INCLUDED
#define CAUSE_INCLUDED
#include "UnityCG.cginc"

#define LAMPS 12

float4 _CauseMoon;               // xyz: where the light from the sky comes from, w: the time
float4 _CauseStrobe;             // x: red, y: blue, z: whether the clocks on the dashboard are lit, w: the light in the car's roof
float4 _CauseLamp[LAMPS];        // xyz: where, w: how far it reaches
float4 _CauseLampLook[LAMPS];    // x: how much red, y: how much blue, z: how much light to see by, w: 0 anywhere, 1 outdoors and in through the windows, 2 inside the car and a little out
float4 _CauseLampWay[LAMPS];     // xyz: which way it points, w: the cosine of how wide it is, below -1 if it shines all round
float4 _CauseSpot[2];            // the torch and the cruiser's headlights. xyz: where, w: how far
float4 _CauseSpotWay[2];         // xyz: which way, w: the cosine of how wide
float4 _CauseSpotLook;           // x, y: how much light each of them gives
float4 _CauseCar;                // xyz: how far the car has got from where it stood

static const float3 MOON_AT = float3(0.2008, 0.2588, 0.9448); // the disc itself, low enough to be seen through the windscreen

static const float3 INK = float3(0.043, 0.047, 0.102), NIGHT = float3(0.082, 0.102, 0.220), DUSK = float3(0.137, 0.169, 0.361);
static const float3 SKY_TOP = float3(0.078, 0.102, 0.259), SKY = float3(0.102, 0.129, 0.314), SKY_LOW = float3(0.145, 0.188, 0.478);
static const float3 PALE = float3(0.663, 0.706, 0.902), PALE_DARK = float3(0.361, 0.412, 0.690); // what can always be seen: gloves, and the bridge
static const float3 CREAM = float3(1.0, 0.941, 0.812), YELLOW = float3(1.0, 0.761, 0.102);
static const float3 RED = float3(0.898, 0.196, 0.176), RED_DARK = float3(0.416, 0.075, 0.157), RED_PALE = float3(1.0, 0.416, 0.345);
static const float3 BLUE = float3(0.184, 0.420, 1.0), BLUE_DARK = float3(0.090, 0.188, 0.494), BLUE_PALE = float3(0.435, 0.612, 1.0);

// How much of each light it takes for the next ink.
#define COLOURED 0.42
#define SEEN 0.20
#define BRIGHT 0.62

float4 CauseOut(float3 c, float a)
{
    c = saturate(c);
    #ifndef UNITY_COLORSPACE_GAMMA
    c *= c * (c * 0.305306011 + 0.682171111) + 0.012522878;
    #endif
    return float4(c, a);
}

float Lum(float3 c) { return dot(c, float3(0.30, 0.55, 0.15)); }

float Hash(float3 p) { p = frac(p * 0.1031 + 0.071); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z * 5.17); }
float Noise(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y);
    float b = lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z);
}

// Grit that sticks to what it's on, p in that thing's own metres, but always looks about as fine. far: how far away that is.
float Grit(float3 p, float far)
{
    float size = log2(max(far, 0.05) * 4.4 / (abs(UNITY_MATRIX_P._m11) * max(_ScreenParams.y, 1.0))), whole = floor(size);
    return (lerp(Noise(p * exp2(-whole)), Noise(p * exp2(-whole - 1.0)), size - whole) - 0.5) * 0.21;
}

// 1 where x is over the threshold, with a clean edge but for the grit.
float Cut(float x, float over, float grit) { return saturate((x + grit - over) / max(fwidth(x), 0.012) + 0.5); }

// 1 inside the car, 0 outside, with soft edges.
float Cabin(float3 p)
{
    p -= _CauseCar.xyz;
    float front = 1.17 - max(p.y - 1.04, 0.0) * 1.22;
    float3 low = float3(-0.850, 0.340, -2.41), high = float3(0.850, 1.480, front);
    float3 in0 = smoothstep(low - 0.012, low + 0.012, p), in1 = smoothstep(high + 0.012, high - 0.012, p);
    return in0.x * in0.y * in0.z * in1.x * in1.y * in1.z;
}

// How much red, blue and plain light all the lamps together leave there; the torch and the headlights come on top.
float3 CauseLamps(float3 p, float3 n, float open)
{
    float inside = Cabin(p + n * 0.02), high = saturate((p.y - 0.75) * 2.0);
    float3 sum = float3(0, 0, 0);
    [loop] for (int i = 0; i < LAMPS; i++)
    {
        float4 lamp = _CauseLamp[i], aim = _CauseLampWay[i];
        float3 to = lamp.xyz - p;
        float far = dot(to, to), near = saturate(1.0 - far / max(lamp.w * lamp.w, 1e-4));
        if (near <= 0.0) continue;
        float kind = _CauseLampLook[i].w, gets = near * near;
        to /= sqrt(max(far, 1e-3));
        // A beam looks cut out of paper: as bright all over, and gone at its end.
        if (aim.w > -1.0) gets *= smoothstep(aim.w, lerp(aim.w, 1.0, 0.30), dot(-to, aim.xyz)) * saturate(dot(n, to) * 3.0 + 0.10);
        else gets *= saturate(dot(n, to) * 1.10 + 0.05) / (1.0 + far * 0.55);
        gets *= kind < 0.5 ? 1.0 : kind < 1.5 ? 1.0 - inside * (0.76 - 0.42 * high) : lerp(0.07 + 0.10 * high, 1.0, inside);
        sum += _CauseLampLook[i].xyz * gets;
    }
    return sum * lerp(0.35, 1.0, open);
}

// What the torch (0) or the cruiser's headlights (1) add to that, if nothing is in the way.
float CauseBeam(int which, float3 p, float3 n, float open)
{
    float3 to = _CauseSpot[which].xyz - p;
    float far = dot(to, to), near = saturate(1.0 - far / max(_CauseSpot[which].w * _CauseSpot[which].w, 1e-4)), wide = _CauseSpotWay[which].w;
    to /= sqrt(max(far, 1e-3));
    // The headlights only just come in at the back window.
    return (which == 0 ? _CauseSpotLook.x : _CauseSpotLook.y * (1.0 - 0.62 * Cabin(p))) * near * near * saturate((dot(-to, _CauseSpotWay[which].xyz) - wide) / (1.0 - wide) * 2.4) * saturate(dot(n, to) * 1.7 + 0.08) * lerp(0.5, 1.0, open);
}

// Grass and leaves in the wind, and in the draught of whatever passes. All in the world's metres.
float3 Swayed(float3 p, float foot)
{
    float t = _CauseMoon.w, high = saturate((p.y - foot) * 1.4);
    float gust = Noise(float3(p.xz * 0.14 - t * float2(0.45, 0.30), t * 0.1)), k = high * high * (0.02 + 0.10 * gust * gust);
    float4 by = _CauseLamp[8];
    float rush = _CauseLampLook[8].z > 0.01 ? saturate(1.0 - abs(p.z - by.z) / 12.0) * saturate(1.0 - abs(p.x - by.x) / 14.0) : 0.0;
    return p + float3(sin(t * 1.7 + p.x * 0.9 + p.z * 0.6) * 0.6 + gust + rush * 4.0, 0.0, sin(t * 1.3 + p.z * 1.1) * 0.5 + gust * 0.4 + rush * sin(t * 17.0 + p.x * 3.0)) * k;
}
#endif
