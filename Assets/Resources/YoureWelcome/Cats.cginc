// Shared by the shaders of You're Welcome: a garden with the sun low in the south-west. The sun is a Unity light, for its shadows;
// everything else comes from the _Cats... globals that CatsLight.cs sets. All sums here are in linear light. What the models carry in
// their vertices: see Art/YoureWelcome/bench.py.
#ifndef CATS_INCLUDED
#define CATS_INCLUDED
#include "UnityCG.cginc"

float4 _CatsSun;                 // xyz: where the light comes from, w: the time
float4 _CatsSunLook;             // rgb: its light, w: how late it is, 0 to 1
float4 _CatsWalk[5];             // whoever goes through the grass: x, z, how far they push it, how much it shakes
float4 _CatsRing[8];             // rings on the pond: x, z, how old, how strong
sampler2D _CatsLawn;             // the garden from above. r: how long the grass is, g: how much of it there is, b: how dry
sampler2D _CatsShade;            // the garden from above: how much of the sky things leave open down there

static const float2 GARDEN = float2(16.0, 16.0); // how far those two pictures reach from the middle

// A colour picked by eye, which Unity never converts: vertex colours, vectors.
float3 Pick(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

float4 CatsOut(float3 c, float a)
{
    c = max(c, 0.0) * 0.92;
    c = (c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = pow(max(c, 0.0), 0.4545);
    #endif
    return float4(c, a);
}

float Hash(float3 p) { p = frac(p * 0.1031 + 0.071); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z * 5.17); }
float Hash2(float2 p) { float3 q = frac(p.xyx * 0.1031 + 0.013); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float Noise(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y);
    float b = lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z);
}
float Fbm(float3 p) { return Noise(p) * 0.55 + Noise(p * 2.13 + 7.1) * 0.29 + Noise(p * 4.31 + 3.7) * 0.16; }

// The sky without clouds: also what things mirror, and what the haze takes its colour from.
float3 CatsHeaven(float3 way)
{
    float up = saturate(way.y), late = _CatsSunLook.w, sun = saturate(dot(way, _CatsSun.xyz));
    float side = dot(normalize(float3(way.x, 0.02, way.z)), normalize(float3(_CatsSun.x, 0.0, _CatsSun.z))) * 0.5 + 0.5;
    float3 high = lerp(float3(0.17, 0.33, 0.70), float3(0.16, 0.25, 0.55), late), low = lerp(float3(0.72, 0.70, 0.66), float3(1.05, 0.62, 0.40), late);
    float3 c = lerp(high, low, pow(1.0 - up, lerp(4.2, 3.2, side)) * lerp(0.75, 1.0, side));
    c += float3(1.25, 0.70, 0.28) * (pow(sun, 6.0) * 0.22 + pow(sun, 60.0) * 0.55) * lerp(1.0, 1.3, late);
    return c;
}

// rgb: what the air adds on the way to p, a: how much of what's there gets through.
float4 CatsAir(float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    float thick = 1.0 - exp(-max(far - 3.0, 0.0) * 0.0062), sun = saturate(dot(way, _CatsSun.xyz));
    float3 air = CatsHeaven(normalize(float3(way.x, abs(way.y) * 0.25 + 0.06, way.z)));
    return float4(air * thick * (0.85 + 0.6 * pow(sun, 8.0)), 1.0 - thick);
}

struct Stuff { float3 color; float3 normal; float smooth; float metal; float open; float3 glow; float thin; float fuzz; };

float CatsGloss(float3 n, float3 v, float3 l, float rough)
{
    float3 h = normalize(v + l);
    float a = max(rough * rough, 0.004), a2 = a * a, nh = saturate(dot(n, h)), d = nh * nh * (a2 - 1.0) + 1.0, lh = saturate(dot(l, h));
    return min(a2 / (d * d * max(lh * lh, 0.1) * (rough * 4.0 + 2.0)) * 0.3183, 30.0);
}

// How much sky things leave open around a spot near the ground: under bushes, the table, the trees.
float CatsOpen(float3 p) { return lerp(tex2Dlod(_CatsShade, float4(p.xz / (2.0 * GARDEN) + 0.5, 0, 0)).r, 1.0, saturate(p.y * 0.55 - 0.1)); }

// What reaches a spot from everywhere but the sun: blue from above, green and gold from the lawn and the fences.
float3 CatsAround(float3 n)
{
    float up = n.y * 0.5 + 0.5, late = _CatsSunLook.w, side = dot(n, normalize(float3(_CatsSun.x, 0.15, _CatsSun.z)));
    float3 above = lerp(float3(0.42, 0.50, 0.68), float3(0.38, 0.39, 0.56), late), below = lerp(float3(0.23, 0.23, 0.11), float3(0.22, 0.17, 0.09), late);
    return lerp(below, above, up * up * 0.75 + up * 0.25) + float3(0.20, 0.13, 0.06) * saturate(0.35 + 0.65 * side);
}

// shadow: 1 in the sun.
float3 CatsLit(Stuff s, float3 p, float shadow)
{
    float3 v = normalize(_WorldSpaceCameraPos - p), n = s.normal, l = _CatsSun.xyz;
    float nv = saturate(dot(n, v)), nl = dot(n, l), rough = clamp(1.0 - s.smooth, 0.08, 1.0), open = s.open * CatsOpen(p);
    float3 body = s.color * (1.0 - s.metal), f0 = lerp(float3(0.04, 0.04, 0.04), s.color, s.metal);
    // Some light finds its way into every corner, or nobody would see the rat in the shed.
    float3 c = body * CatsAround(n) * (open + 0.36 * (1.0 - open) * (1.0 - open)) * (1.0 + 0.25 * s.color * s.open);

    // The sun; through leaves, ears and wings it shines from behind as well.
    float sunny = shadow * smoothstep(0.0, 0.45, s.open), through = s.thin * saturate(0.25 - nl * 0.75) * (0.55 + 0.9 * pow(saturate(dot(v, -l) * 0.5 + 0.5), 4.0));
    c += (body * (saturate(lerp(nl, nl * 0.75 + 0.25, saturate(s.fuzz))) + through) + f0 * (CatsGloss(n, v, l, rough) * saturate(nl) * 2.6)) * _CatsSunLook.rgb * sunny;
    // Hair catches the light at its edges.
    c += s.color * _CatsSunLook.rgb * (s.fuzz * pow(1.0 - nv, 2.5) * saturate(0.55 + 0.65 * dot(-v, -l) * -1.0) * (0.25 + 0.75 * sunny) * 0.55);

    // Something to mirror.
    float3 r = reflect(-v, n), f = f0 + (max(1.0 - rough, f0) - f0) * pow(1.0 - nv, 5.0);
    float3 mirror = lerp(CatsHeaven(normalize(float3(r.x, max(r.y, 0.02), r.z))), float3(0.10, 0.11, 0.045), saturate(0.35 - r.y * 2.2));
    c += mirror * f * (lerp(0.30, 1.0, s.smooth) * open * open);
    return c + s.glow;
}

// Tilts n the way a surface with bumps `high` metres high would lie.
float3 Bumped(float3 n, float3 p, float high)
{
    float3 dx = ddx(p), dy = ddy(p), a = cross(dy, n), b = cross(n, dx);
    float d = dot(dx, a);
    float3 g = sign(d) * (ddx(high) * a + ddy(high) * b);
    return normalize(max(abs(d), 1e-9) * n - g);
}

// 1 or 0 by turns, every `wide` metres, without crawling far away.
float Stripe(float x, float wide)
{
    float w = max(fwidth(x) / wide, 1e-4), t = abs(frac(x / (2.0 * wide)) * 2.0 - 1.0);
    return lerp(saturate((t - 0.5) / w + 0.5), 0.5, saturate(w * 1.5 - 0.5));
}

// How the wind blows somewhere: gusts that run over the garden from the west.
float2 Wind(float2 p)
{
    float t = _CatsSun.w, gust = Noise(float3(p * 0.23 - t * float2(0.75, 0.20), t * 0.12));
    return float2(0.35 + 1.1 * gust * gust + 0.22 * sin(t * 1.9 + p.x * 0.8 + p.y * 1.3), 0.30 * sin(t * 1.4 + p.y * 1.7) * (0.4 + gust));
}

// Which way, and how hard, whoever is near pushes something that stands at p.
float3 Pushed(float2 p)
{
    float3 off = float3(0, 0, 0);
    [unroll] for (int i = 0; i < 5; i++)
    {
        float2 to = p - _CatsWalk[i].xy;
        float far = length(to), near = saturate(1.0 - far / max(_CatsWalk[i].z, 1e-3));
        near *= near * (3.0 - 2.0 * near);
        float shake = _CatsWalk[i].w * near;
        off += float3(to.x / max(far, 0.02) * near + sin(_CatsSun.w * 31.0 + p.y * 9.0) * 0.16 * shake, near, to.y / max(far, 0.02) * near + cos(_CatsSun.w * 27.0 + p.x * 9.0) * 0.16 * shake);
    }
    return off;
}

// The ground's own colours, the same for the lawn and the blades on it.
float3 Lawn(float2 p, float dry)
{
    float a = Fbm(float3(p.x * 0.42, 1.7, p.y * 0.42)), b = Noise(float3(p.x * 2.6, 5.1, p.y * 2.6));
    float3 c = lerp(float3(0.105, 0.200, 0.030), float3(0.205, 0.285, 0.050), saturate(a * 1.5 - 0.25));
    c = lerp(c, float3(0.33, 0.29, 0.095), saturate(dry + (b - 0.62) * 0.8));
    return c * (0.85 + 0.3 * b);
}
#endif
