// The inside of a wormhole: light streaming along the wall of a straight tube. For the tunnel itself, for what can be seen
// of it through a portal, and for what a car's paint mirrors of it.
#ifndef APEX_WORM_INCLUDED
#define APEX_WORM_INCLUDED

#include "ApexArt.cginc"

static const float ApexWormRadius = 8.5; // the same as Tunnel.Radius
static const float3 ApexWormCore = float3(0.20, 0.95, 0.62);

/// turn: how far round the wall, in whole turns. z: metres along it. away: metres from the eye, as things blur with distance.
/// Everything on the wall is long: at 330 m/s anything short would only flicker.
float3 ApexWorm(float turn, float z, float away)
{
    float lod = clamp(log2(1.0 + away * 0.045), 0.0, 5.0);
    float4 streaks = tex2Dlod(_ApexNoise, float4(turn + z * 0.00035, z / 340.0, 0.0, lod));
    float4 fine = tex2Dlod(_ApexNoise, float4(turn * 2.0 - z * 0.0005, z / 210.0 + 0.37, 0.0, lod));
    float clouds = tex2Dlod(_ApexNoise, float4(turn - z * 0.0011, z / 520.0 + _ApexTime * 0.03, 0.0, lod * 0.5)).b;
    float veil = tex2Dlod(_ApexNoise, float4(turn * 2.0 + z * 0.0016, z / 700.0 - _ApexTime * 0.04, 0.0, lod * 0.5)).b;

    float3 c = float3(0.004, 0.003, 0.020);
    c += float3(0.115, 0.012, 0.42) * clouds * clouds * clouds * 0.9;
    c += float3(0.002, 0.115, 0.105) * smoothstep(0.45, 0.95, veil);
    // Threads of light, white where they are thickest.
    float thread = smoothstep(0.70, 1.0, streaks.a), hair = smoothstep(0.72, 1.0, fine.a);
    c += float3(0.05, 0.95, 0.40) * thread * 0.75 + 1.3 * thread * thread * thread * thread;
    c += float3(0.42, 0.10, 1.05) * hair * (0.15 + 0.85 * clouds);
    // Seams that run dead straight, and hoops far apart.
    float across = away * 0.0012 + 0.035, seam = (0.5 - abs(frac(turn * 12.0) - 0.5)) / 12.0 * 6.2832 * ApexWormRadius;
    c += float3(0.05, 0.75, 0.62) * exp(-seam * seam / (across * across)) * 0.030 / (across + 0.02);
    float along = 0.8 + away * away * 0.00016, hoop = (0.5 - abs(frac(z / 110.0) - 0.5)) * 110.0;
    c += float3(0.10, 1.05, 0.60) * exp(-hoop * hoop / (along * along)) * 1.5 / along;
    // Light at the end of it.
    return lerp(c, ApexWormCore, 1.0 - exp(-away * 0.0010 - away * away * 0.0000060));
}

/// The wall as seen from a point inside, looking along d. Both measured from the axis, which runs along z.
float3 ApexWormFrom(float3 p, float3 d, float radius, float away)
{
    float a = max(dot(d.xy, d.xy), 0.00005), b = dot(p.xy, d.xy), c = dot(p.xy, p.xy) - radius * radius;
    float t = (sqrt(max(b * b - a * c, 0.0)) - b) / a, scale = ApexWormRadius / radius;
    float3 hit = p + d * t;
    return ApexWorm(atan2(hit.x, -hit.y) / 6.2832, hit.z * scale, away + t * scale);
}

#endif
