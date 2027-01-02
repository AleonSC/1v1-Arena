// Shared by Claim Jumpers' shaders: a sun, shade from every asteroid, the glow of the planet and the nebula, and up to eight lamps.
// No Unity lights: ClaimLook.cs sets it all. All sums here are in linear light.
#ifndef CLAIM_INCLUDED
#define CLAIM_INCLUDED
#include "UnityCG.cginc"

#define ROCKS 13
#define LAMPS 8
float4 _ClaimSun;               // which way the sun is, and the time
float4 _ClaimRocks[ROCKS];      // where each asteroid is, and how big
float4 _ClaimLampAt[LAMPS];     // where, and how far it reaches
float4 _ClaimLampColor[LAMPS];  // colour, and how bright
sampler2D _ClaimNebula;         // all the way round, laid out flat

static const half3 SUNLIGHT = half3(2.05, 1.86, 1.62);
static const float3 PLANET = float3(0.0, -0.2723, -0.9622); // which way it is; ClaimSky draws it there

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return GammaToLinearSpace(c);
    #else
    return c;
    #endif
}

// A colour picked by eye, which Unity never converts: vertex colours, vectors, textures that are imported as plain numbers.
half3 Pick(half3 c) { return GammaToLinearSpace(c); }

// Brings down what the sun, a lamp and a cutter light all at once, so that white still has a shape. Up to a half stays as it is.
half3 Tame(half3 c) { half top = max(c.r, max(c.g, c.b)); return c / (1 + max(top - 0.5, 0) * 0.95); }

half4 Out(half3 c, half a)
{
    c = min(c, 8);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030) + float2(0.071, 0.113)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.31); }
float Noise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}
float Heaps(float2 p) { return Noise(p) * 0.52 + Noise(p * 2.13 + 7.1) * 0.29 + Noise(p * 4.31 + 3.7) * 0.19; }

half3 Nebula(float3 way, float blur) { return Lin(tex2Dlod(_ClaimNebula, float4(atan2(way.x, way.z) * 0.159155 + 0.5, asin(clamp(way.y, -1, 1)) * 0.31831 + 0.5, 0, blur)).rgb); }

// How much of the sun gets past the asteroids. self: which of them this is part of, or -1: they know their own dark side.
half Sunny(float3 p, float self)
{
    half open = 1;
    for (int k = 0; k < ROCKS; k++)
    {
        float3 to = _ClaimRocks[k].xyz - p;
        float along = dot(to, _ClaimSun.xyz), size = _ClaimRocks[k].w, off = length(to - _ClaimSun.xyz * along);
        half lit = smoothstep(size * 0.86 - along * 0.012, size * 1.1 + along * 0.03, off);
        open *= (along < size * 0.3 || abs(self - k) < 0.5) ? 1 : lit;
    }
    return open;
}

// Light from everywhere else: the planet from its side, the nebula from above.
half3 Around(float3 n)
{
    half to = dot(n, PLANET) * 0.5 + 0.5, up = n.y * 0.5 + 0.5;
    return half3(0.40, 0.235, 0.13) * to * to + lerp(half3(0.055, 0.075, 0.12), half3(0.15, 0.21, 0.32), up);
}

// What the lamps add. Wrapped round a little, as they are bigger than points.
half3 Lamps(float3 p, float3 n)
{
    half3 sum = 0;
    for (int k = 0; k < LAMPS; k++)
    {
        float3 to = _ClaimLampAt[k].xyz - p;
        float far = length(to), fade = saturate(1 - far / _ClaimLampAt[k].w);
        sum += _ClaimLampColor[k].rgb * (_ClaimLampColor[k].w * fade * fade * saturate(dot(n, to / max(far, 0.01)) * 0.8 + 0.2));
    }
    return sum;
}

// Things shine: the sun as a spot, all the rest as a blurred picture of the sky.
half3 Shine(float3 n, float3 eye, half3 paint, half smooth, half metal, half sunny)
{
    float3 h = normalize(eye + _ClaimSun.xyz), back = reflect(-eye, n);
    float power = exp2(2 + smooth * 8), near = 1 - saturate(dot(n, eye)), edge = near * near * near * near;
    half3 own = lerp(half3(0.045, 0.045, 0.045), paint, metal);
    own += (1 - own) * edge * smooth * 0.7;
    half spot = pow(saturate(dot(n, h)), power) * (power + 2) * 0.10 * saturate(dot(n, _ClaimSun.xyz) * 4);
    half to = saturate(dot(back, PLANET));
    half3 sky = Nebula(back, (1 - smooth) * 7) * 1.5 + half3(0.62, 0.36, 0.19) * smoothstep(0.75 - 0.25 * smooth, 0.98, to) + half3(0.05, 0.065, 0.09);
    return own * (SUNLIGHT * spot * sunny + sky * (0.25 + 0.75 * smooth));
}

// There is dust between the rocks: whatever is far away sinks into it.
half3 Dust(half3 c, float3 p, float much)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 0.01);
    half thick = 1 - exp(-pow(far * 0.0031, 1.3) * much);
    half3 dust = Nebula(way, 5) * 0.55 + half3(0.10, 0.06, 0.035) * pow(saturate(dot(way, PLANET) * 0.5 + 0.5), 2) + half3(0.10, 0.09, 0.075) * pow(saturate(dot(way, _ClaimSun.xyz) * 0.5 + 0.5), 4);
    return lerp(c, dust, thick);
}

// A packed picture (Art/ClaimJumpers/textures.py) from whichever sides the face looks. xyz: which way it leans, w: how bright.
float4 Sides(sampler2D map, float3 p, float3 n)
{
    float3 w = pow(abs(n), 4);
    w /= w.x + w.y + w.z;
    half3 x = tex2D(map, p.zy).rgb, y = tex2D(map, p.xz + 0.37).rgb, z = tex2D(map, p.xy + 0.71).rgb;
    float2 a = x.rg * 2 - 1, b = y.rg * 2 - 1, c = z.rg * 2 - 1;
    return float4(float3(0, a.y, a.x) * w.x + float3(b.x, 0, b.y) * w.y + float3(c.x, c.y, 0) * w.z, x.b * w.x + y.b * w.y + z.b * w.z);
}
#endif
