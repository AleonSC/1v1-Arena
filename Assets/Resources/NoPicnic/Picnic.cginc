// What the paint of No Picnic has in common: paper that isn't quite even, and a light that only knows sun and shade.
// A cloud's shadow is worked out here, not thrown by anything. Made in linear light; PicnicFilm.shader makes a picture of it.
#include "UnityCG.cginc"

float4 _PicnicCloud; // where its shadow is on the ground: x, z

static const float3 Sun = float3(-0.4217, 0.8110, -0.4055);

float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
float Hash3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}
float Noise3(float3 p)
{
    float3 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(Hash3(i), Hash3(i + float3(1, 0, 0)), f.x), lerp(Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), f.x), lerp(Hash3(i + float3(0, 1, 1)), Hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
}
float3 Real(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

/// 1 in the sun, 0 in the shade of the cloud.
float Cloud(float3 p)
{
    float2 at = p.xz - Sun.xz / Sun.y * p.y - _PicnicCloud.xy;
    float d = length(at) - 2.5;
    d = min(d, length(at - float2(2.1, -0.3)) - 1.8);
    d = min(d, length(at - float2(-2.1, -0.2)) - 1.9);
    d = min(d, length(at - float2(0.8, 1.1)) - 1.9);
    d = min(d, length(at - float2(-0.9, -1.0)) - 1.8);
    return smoothstep(-0.05, 0.09, d);
}

/// How much light there is, all told. shade: 1 where the sun gets to.
float Lit(float3 n, float3 p, float shade)
{
    float sun = saturate(dot(n, Sun)) * 1.511 * shade * Cloud(p);
    float sky = lerp(0.817, 1.3, n.y * 0.5 + 0.5);
    return (sun + sky + 0.169 * saturate(dot(n, float3(0.5947, 0.4460, 0.6690)))) / 3.14159265;
}

/// Paint on figures and on the ground: two washes, one for the sun and a violet one for the shade.
float3 Wash(float3 c, float lit) { return c * lerp(float3(0.62, 0.58, 0.72), float3(0.98, 0.98, 0.98), smoothstep(0.3, 0.95, lit)); }
float3 WashGround(float3 c, float lit) { return c * lerp(float3(0.62, 0.64, 0.78), float3(0.9, 0.9, 0.9), smoothstep(0.3, 0.9, lit)); }

/// It gets lighter far away.
float3 Haze(float3 c, float3 p)
{
    float away = dot(p - _WorldSpaceCameraPos, -UNITY_MATRIX_V[2].xyz);
    return lerp(c, float3(0.8148, 0.8388, 0.6308), smoothstep(48.0, 92.0, abs(away)));
}
