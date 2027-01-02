// Shared by Buzz Off's shaders: the light in the house, worked out in Blender (Art/BuzzOff/light.py), and what the drones add to it.
// All sums here are in linear light, whichever way the project is set.
#ifndef BUZZ_INCLUDED
#define BUZZ_INCLUDED
#include "UnityCG.cginc"

sampler2D _BuzzAir;   // the light from six sides all along the course, then round the railway; alpha: how much of it is the fire's
sampler2D _BuzzShine; // what there is to see from twelve places: four across, three down, and all that three times, sharp to blurred
float4 _BuzzMood;     // x: how the fire flickers, about 1; y: seconds; z: how much haze there is, 1 in the house; w: how bright everything is
float4 _BuzzEye;      // x, y: which two of the twelve places this viewer is between, z: how far from the one to the other; w: its place in _BuzzAir
float4 _BuzzNose[2];  // which way each drone's headlights point; w: how bright
float4 _BuzzTeam[2];  // the light of its rings, in linear light; w: how bright
float4 _BuzzBall[10]; // round things that keep the light off what they are close to: where, and how big. The first two are the drones.

static const float TOP = 4;                 // the brightest light the pictures hold
static const float ALONG = 1024, ALL = 1088; // columns of Air.png along the course, and with the railway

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

half Bright(half3 c) { return dot(c, half3(0.30, 0.55, 0.15)); }

// Softens what would burn out, the way an eye would.
half3 Calm(half3 c) { return c / (1 + max(c.r, max(c.g, c.b)) * 0.26) * 1.12; }

half4 Out(half3 c, half a)
{
    c = min(c * _BuzzMood.w, 6);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

// From a picture of light to light.
half3 Light(half4 c) { return c.rgb * c.rgb * TOP * lerp(1, _BuzzMood.x, c.a); }

// The light on something that moves: u is its place in Air.png, n the way it faces.
half3 AirAt(float u, float3 n)
{
    float3 k = n * n;
    float3 v = (float3(n.x < 0 ? 1 : 0, n.y < 0 ? 3 : 2, n.z < 0 ? 5 : 4) + 0.5) / 6;
    return Light(tex2Dlod(_BuzzAir, float4(u, v.x, 0, 0))) * k.x + Light(tex2Dlod(_BuzzAir, float4(u, v.y, 0, 0))) * k.y + Light(tex2Dlod(_BuzzAir, float4(u, v.z, 0, 0))) * k.z;
}

half3 Place(float which, float level, float2 at)
{
    float2 uv = float2((fmod(which, 4) + clamp(at.x, 0.002, 0.998)) / 4, (level * 3 + floor(which / 4) + clamp(at.y, 0.004, 0.996)) / 9);
    half3 c = tex2Dlod(_BuzzShine, float4(uv, 0, 0)).rgb;
    return c * c * TOP;
}

// What the house looks like in that direction from round here. dull: 0 as in a mirror, 1 a blur.
half3 Shine(float3 way, half dull)
{
    float2 at = float2(atan2(way.x, way.z) * 0.15915494 + 0.5, asin(clamp(way.y, -1, 1)) * 0.31830989 + 0.5);
    float l = saturate(dull) * 2, a = floor(min(l, 1.999)), t = l - a;
    half3 here = lerp(Place(_BuzzEye.x, a, at), Place(_BuzzEye.x, a + 1, at), t);
    half3 there = lerp(Place(_BuzzEye.y, a, at), Place(_BuzzEye.y, a + 1, at), t);
    return lerp(here, there, _BuzzEye.z);
}

// How much light the drones and other round things leave: they are too close to things for shadows made any other way.
half Shade(float3 p, float3 n)
{
    half k = 1;
    for (int i = 0; i < 10; i++)
    {
        float3 to = _BuzzBall[i].xyz - p;
        float far = dot(to, to) + 1e-4, r = _BuzzBall[i].w;
        k *= 1 - saturate(dot(n, to) * rsqrt(far) + 0.15) * saturate(r * r / far * 0.9);
    }
    return k;
}

// The drones' own lights. shiny: x how smooth, y how much of it comes straight back.
half3 Lamps(float3 p, float3 n, float3 view, half2 shiny, out half3 glint)
{
    half3 sum = 0; glint = 0;
    float power = exp2(3 + shiny.x * 6);
    for (int i = 0; i < 2; i++)
    {
        float3 from = _BuzzBall[i].xyz + _BuzzNose[i].xyz * 0.2, to = from - p;
        float far = dot(to, to), near = rsqrt(far + 1e-5);
        to *= near;
        half beam = smoothstep(0.80, 0.985, dot(-to, _BuzzNose[i].xyz)) * _BuzzNose[i].w * far / ((far + 1.1) * (1 + far * 0.055)); // dimmer right in front of a wall, or that would burn out
        half3 c = half3(1, 0.90, 0.74) * beam * 0.8;
        sum += c * saturate(dot(n, to) * 0.85 + 0.15);
        float3 h = normalize(to + view);
        glint += c * pow(saturate(dot(n, h)), power) * power * 0.05 * shiny.y;
        // The rings' glow goes everywhere.
        to = _BuzzBall[i].xyz - p; far = dot(to, to);
        sum += _BuzzTeam[i].rgb * _BuzzTeam[i].w * saturate(dot(n, to * rsqrt(far + 1e-5)) * 0.7 + 0.3) / (1 + far * 5.5) * 0.9;
    }
    return sum;
}

// There's always a little dust in the air. fog: its light, worked out once for every corner.
half3 Fog(float3 way) { return AirAt(_BuzzEye.w, normalize(way + float3(0, 1e-3, 0))) * half3(0.34, 0.33, 0.36) + half3(0.004, 0.006, 0.012); }
half3 Air(half3 c, float3 p, half3 fog)
{
    float far = distance(p, _WorldSpaceCameraPos);
    return lerp(c, fog, (1 - exp(-pow(far * 0.021 * _BuzzMood.z, 1.4))) * 0.75);
}

// The bumps' own axes, worked out from how the texture runs across the screen.
half3 Bumped(half3 b, float3 p, half3 n, float2 uv)
{
    float3 dx = ddx(p), dy = ddy(p);
    float2 ux = ddx(uv), uy = ddy(uv);
    float3 a = cross(dy, n), c = cross(n, dx);
    float3 t = a * ux.x + c * uy.x, s = a * ux.y + c * uy.y;
    float k = max(dot(t, t), dot(s, s));
    if (k < 1e-14) return n;
    k = rsqrt(k) * (dot(dx, a) < 0 ? -1 : 1); // some machines count the screen's rows from the bottom
    return normalize(t * k * b.x + s * k * b.y + n * b.z);
}

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
#endif
