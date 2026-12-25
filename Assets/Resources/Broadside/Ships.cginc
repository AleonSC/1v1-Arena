// Shared by Broadside's shaders: the waves (the same as in Sim/Sea.cs), the shape of a ship (the same as in Sim/Hull.cs)
// and paint. Light, sky and haze come from ArenaArt.cginc; ShipSky.cs sets its globals.
#ifndef SHIPS_INCLUDED
#define SHIPS_INCLUDED
#include "UnityCG.cginc"
#ifndef UNITY_COLORSPACE_GAMMA
#define ARENA_LINEAR_TARGET
#endif
#include "../ArenaArt.cginc"

float4 _ShipsWaves[5];   // Sea.Waves: way and length, speed, height
float4 _ShipsSea;        // time, swell, squall
float4x4 _ShipsIn[2];    // from the world into each ship
float4 _ShipsState[2];   // how fast it goes (0..1), how full it is, how much sail is set, 1 while it's there
float4 _ShipsRocks[8];   // x, z, radius, height
float4 _ShipsRings[8];   // where something hit the sea: x, z, seconds since, how hard

sampler2D _ShipsRipples; // rg: slope, b: height, a: foam

// ---------------------------------------------------------------- the sea

float SeaWaves(float2 p, float foot, out float2 slope, out float lost)
{
    float h = 0.0;
    slope = float2(0.0, 0.0);
    lost = 0.0;
    for (int i = 0; i < 5; i++)
    {
        float4 w = _ShipsWaves[i];
        float a = dot(p, w.xy) - _ShipsSea.x * w.z, e = exp(sin(a) - 1.0);
        h += w.w * (e - 0.4658);
        // Waves too small to see from here only make it duller.
        float k = length(w.xy), seen = saturate(1.6 - foot * k * 0.45);
        slope += w.xy * (w.w * e * cos(a) * seen);
        lost += w.w * k * (1.0 - seen);
    }
    slope *= _ShipsSea.y;
    lost *= _ShipsSea.y;
    return h * _ShipsSea.y;
}

float SeaHeight(float2 p)
{
    float h = 0.0;
    for (int i = 0; i < 5; i++) h += _ShipsWaves[i].w * (exp(sin(dot(p, _ShipsWaves[i].xy) - _ShipsSea.x * _ShipsWaves[i].z) - 1.0) - 0.4658);
    return h * _ShipsSea.y;
}

// ---------------------------------------------------------------- the shape of a ship

float HullHalf(float z, float y)
{
    float bow = 6.56 + 0.56 * y;
    if (z <= -7.0 || z >= bow || y <= -1.25) return 0.0;
    float plan = z > 0.0 ? pow(max(1.0 - pow(max(z / bow, 0.0), 2.4), 0.0), 0.78) : 1.0 - 0.28 * pow(max(z / -7.0, 0.0), 2.2);
    float up = y >= 0.0 ? 1.0 + 0.03 * y : sqrt(max(1.0 - pow(max(y / -1.25, 0.0), 2.2), 0.0));
    return 2.42 * plan * up;
}

float HullRail(float z) { return z < -3.4 ? 1.85 : z > 3.6 ? 1.5 + 0.1 * (z - 3.6) : 1.2; }

/// Whether a point in a ship's own metres is where its hull keeps the sea out.
bool InHull(float3 q) { return q.y < HullRail(q.z) && abs(q.x) < HullHalf(q.z, q.y) - 0.04; }

// ---------------------------------------------------------------- paint

/// A colour from a texture, as light.
float3 ShipTex(float3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return ArtLinear(c);
    #else
    return c;
    #endif
}

/// Bumps without tangents: their axes come from how the texture runs across the screen.
float3 ShipBumps(sampler2D bumps, float3 p, float3 n, float2 uv, float strong)
{
    float3 b = tex2D(bumps, uv).xyz * 2.0 - 1.0;
    b.xy *= strong;
    float3 dx = ddx(p), dy = ddy(p);
    float2 ux = ddx(uv), uy = ddy(uv);
    float3 a = cross(dy, n), c = cross(n, dx);
    float3 t = a * ux.x + c * uy.x, s = a * ux.y + c * uy.y;
    float k = max(dot(t, t), dot(s, s));
    if (k < 1e-12) return n;
    k = rsqrt(k) * (dot(dx, a) < 0.0 ? -1.0 : 1.0); // some machines count the screen's rows from the bottom
    return normalize(t * k * b.x + s * k * b.y + n * b.z);
}

/// Where a shot tore through: x below 0 inside the hole, and how far out from its edge otherwise, as a share of its size.
float ShipTorn(float2 d, float size, float seed)
{
    float a = atan2(d.y, d.x) + seed;
    float rag = 1.0 + 0.16 * sin(a * 3.0 + seed * 5.0) + 0.13 * sin(a * 7.0 + seed * 2.0) + 0.08 * sin(a * 17.0 + seed);
    return length(d * float2(0.82, 1.0)) / (size * rag) - 1.0; // planks tear along their length
}

float4 ShipOut(float3 light, float3 p, float a) { return float4(ArtOut(ArtHaze(light, p, _WorldSpaceCameraPos)), a); }

#endif
