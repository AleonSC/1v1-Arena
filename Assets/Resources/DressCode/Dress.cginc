// What the shaders of Dress Code share: the light in there, and small tools. Everything is worked out as light; DressFilm puts it on the screen.
#ifndef DRESS_INCLUDED
#define DRESS_INCLUDED

#include "UnityCG.cginc"

float4 _DressNow;    // x: seconds, y: half as many lines as the screen has, over 360
float4 _DressAt[7];  // the lamps round the stage, as sheets of light: the middle, and how large they seem
float4 _DressWide[7], _DressTall[7]; // their own right and up, over half their size
float4 _DressLamp[7];  // their colour
float4 _DressRims[2]; // from where light grazes the two

static const float2 Stage = float2(7.2, 4.5); // half of it

float Any(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
/// A colour from a picture, as light. Pictures are read as they are, whatever the project does with colours.
float3 Paint(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

/// From green over blue and purple to orange: whoever is on that side.
float3 Hue(float x)
{
    x = saturate(x) * 3.0;
    float3 a = float3(0.03, 0.95, 0.38), b = float3(0.05, 0.62, 1.0), c = float3(0.55, 0.12, 1.0), d = float3(1.0, 0.42, 0.05);
    return x < 1.0 ? lerp(a, b, x) : x < 2.0 ? lerp(b, c, x - 1.0) : lerp(c, d, x - 2.0);
}

/// The void all around.
float Blot(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(Any(i), Any(i + float2(1.0, 0.0)), f.x), lerp(Any(i + float2(0.0, 1.0)), Any(i + 1.0), f.x), f.y); }
float3 Sky(float3 v)
{
    float t = _DressNow.x, a = atan2(v.x, -v.z);
    float3 hue = Hue(0.5 + 0.5 * sin(a + 0.35)), c = lerp(float3(0.010, 0.014, 0.034), float3(0.002, 0.003, 0.010), smoothstep(-0.05, 0.6, v.y));
    c += hue * 0.10 * exp(-abs(v.y - 0.02) * 9.0);
    c += hue * Blot(float2(a * 3.0, v.y * 5.0 - t * 0.03)) * Blot(float2(a * 7.0 + t * 0.02, v.y * 2.0)) * 0.16 * smoothstep(-0.02, 0.2, v.y) * (1.0 - smoothstep(0.3, 0.95, v.y));
    float2 g = float2(a * 64.0, v.y * 90.0);
    float row = Any(float2(floor(g.x), 3.0)), drop = frac(g.y / 40.0 + t * (0.02 + 0.05 * row) + row * 9.0);
    c += hue * step(0.90, row) * step(0.3, frac(g.x)) * step(0.35, frac(g.y)) * pow(drop, 9.0) * 0.35 * smoothstep(0.0, 0.1, v.y);
    float2 s = float2(a, v.y) * 180.0;
    return c + float3(0.7, 0.85, 1.0) * step(0.997, Any(floor(s))) * (1.0 - smoothstep(0.05, 0.22, length(frac(s) - 0.5))) * 0.35;
}

/// What a polished thing sees that way: the lamps, on a dark, striped ground.
float3 Around(float3 d, float rough)
{
    float lines = smoothstep(0.92, 1.0, abs(frac(d.y * 7.0) - 0.5) * 2.0) * saturate(1.0 - rough * 3.0);
    float3 c = lerp(float3(0.03, 0.035, 0.06), float3(0.10, 0.13, 0.22), smoothstep(-0.3, 0.9, d.y)) + float3(0.05, 0.12, 0.25) * lines;
    for (int i = 0; i < 7; i++)
    {
        float3 at = _DressAt[i].xyz, n = cross(_DressWide[i].xyz, _DressTall[i].xyz);
        float t = dot(at, n) / (dot(d, n) + 0.00001);
        float3 p = d * max(t, 0.0) - at;
        float far = length(at) * rough * 1.5 + 0.08;
        float2 soft = far * float2(length(_DressWide[i].xyz), length(_DressTall[i].xyz)), q = abs(float2(dot(p, _DressWide[i].xyz), dot(p, _DressTall[i].xyz)));
        q = saturate((1.0 + soft - q) / (2.0 * soft));
        c += _DressLamp[i].rgb * (step(0.0001, t) * q.x * q.x * (3.0 - 2.0 * q.x) * q.y * q.y * (3.0 - 2.0 * q.y) / ((1.0 + soft.x * 0.6) * (1.0 + soft.y * 0.6)));
    }
    return c;
}

/// How much of it falls on something dull that faces n.
float3 Soft(float3 n)
{
    float3 c = lerp(float3(0.05, 0.055, 0.09), float3(0.10, 0.13, 0.21), n.y * 0.5 + 0.5);
    for (int i = 0; i < 7; i++) c += _DressLamp[i].rgb * (_DressAt[i].w * saturate(dot(n, normalize(_DressAt[i].xyz)) * 0.85 + 0.15));
    return c;
}

float3 Shine(float3 n, float3 v, float3 l, float3 light, float3 paint, float3 f0, float rough)
{
    float a = rough * rough;
    float3 h = normalize(l + v);
    float d = saturate(dot(n, h)), nl = saturate(dot(n, l)), nv = saturate(dot(n, v)), q = d * d * (a * a - 1.0) + 1.0;
    float3 f = f0 + (1.0 - f0) * pow(1.0 - saturate(dot(v, h)), 5.0);
    return light * nl * (paint / 3.14159 + f * min(a * a / (3.14159 * q * q * max(0.12, 4.0 * lerp(0.5 * a, 1.0, nv))), 14.0));
}

/// All the light that comes off something towards v. ambient: how much of what is around counts.
float3 Lit(float3 paint, float3 n, float3 v, float shade, float rough, float metal, float ambient)
{
    float3 f0 = lerp(0.04, paint, metal), dull = paint * (1.0 - metal), c = 0.0;
    c += Shine(n, v, _WorldSpaceLightPos0.xyz, float3(0.738, 0.807, 1.0) * 2.3 * shade, dull, f0, rough);
    c += Shine(n, v, _DressRims[0].xyz, float3(0.0395, 0.479, 1.0) * 2.4, dull, f0, rough);
    c += Shine(n, v, _DressRims[1].xyz, float3(0.527, 0.0802, 1.0) * 2.4, dull, f0, rough);
    float nv = saturate(dot(n, v));
    float4 k = rough * float4(-1.0, -0.0275, -0.572, 0.022) + float4(1.0, 0.0425, 1.04, -0.04);
    float2 b = float2(-1.04, 1.04) * (min(k.x * k.x, exp2(-9.28 * nv)) * k.x + k.y) + k.zw;
    c += dull * (Soft(n) * ambient + lerp(float3(0.0021, 0.0016, 0.0044), float3(0.0166, 0.0265, 0.0704), n.y * 0.5 + 0.5) * 1.6);
    return c + (f0 * b.x + b.y) * Around(reflect(-v, n), rough) * ambient;
}

/// Where the eye is for the picture in the floor, and whether that spot is seen through the stage at all.
float3 Eye(float flip) { return _WorldSpaceCameraPos * float3(1.0, flip, 1.0); }
void OnlyInFloor(float3 world, float flip)
{
    if (flip > 0.0) return;
    float3 e = Eye(flip);
    float2 at = lerp(world, e, world.y / max(world.y - e.y, 0.001)).xz;
    clip(min(min(Stage.x - abs(at.x), Stage.y - abs(at.y)), world.y + 0.01));
}
/// The floor is not a perfect mirror: what stands higher above it is fainter in it.
float Dim(float3 world, float flip) { return flip > 0.0 ? 1.0 : exp(-max(world.y, 0.0) * 0.55); }

#endif
