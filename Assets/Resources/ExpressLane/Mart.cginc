// Shared by the shop's shaders: its light, which was worked out in Blender (Art/ExpressLane/light.py).
// All sums here are in linear light, whichever way the project is set.
#ifndef MART_INCLUDED
#define MART_INCLUDED
#include "UnityCG.cginc"

sampler2D _MartLight;   // the light on what never moves, by its second texture coordinates
sampler2D _MartAir;     // the light at chest height, all over the shop: 20.8 x 23.4 m
sampler2D _MartAround;  // all round from (0, 1.5, 13.4)
float4 _MartBodies[16]; // whatever throws a shadow on the floor: x, z, how wide, how dark

static const float TOP = 6; // the brightest light the pictures hold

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
half3 Calm(half3 c) { return c / (1 + max(c.r, max(c.g, c.b)) * 0.18); }

half4 Out(half3 c, half a)
{
    c = min(c, 6);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

half3 Read(sampler2D map, float2 uv) { half3 c = tex2D(map, uv).rgb; return c * c * TOP; }

// The light on whoever and whatever moves, and on the goods: from the ceiling, and back up from the floor.
half3 AirLight(float3 p, half3 n)
{
    half3 c = tex2Dlod(_MartAir, float4(p.x / 20.8 + 0.5, p.z / 23.4, 0, 0)).rgb;
    c *= c * TOP;
    return c * (0.62 + 0.50 * n.y + 0.16 * n.y * n.y) + c * half3(0.20, 0.19, 0.16) * saturate(0.5 - n.y * 0.5);
}

// What everybody keeps from the floor.
half Shade(float3 p)
{
    half k = 1;
    for (int i = 0; i < 16; i++)
    {
        float2 d = p.xz - _MartBodies[i].xy;
        k *= 1 - _MartBodies[i].w * exp(-dot(d, d) / (_MartBodies[i].z * _MartBodies[i].z + 1e-4));
    }
    return k;
}

// What a mirror at p shows in direction r, blurrier the higher lod is. Nobody is in it.
half3 Around(float3 p, float3 r, float lod)
{
    float3 lo = float3(-10.4, 0, 0), hi = float3(10.4, 4.4, 23.4), eye = float3(0, 1.5, 13.4);
    p = clamp(p, lo + 0.02, hi - 0.02);
    float3 d = abs(r) < 1e-4 ? 1e-4 : r;
    float3 t = max((lo - p) / d, (hi - p) / d);
    r = normalize(p + d * min(min(t.x, t.y), t.z) - eye);
    half3 c = tex2Dlod(_MartAround, float4(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5, 0, lod)).rgb;
    return c * c * TOP;
}
#endif
