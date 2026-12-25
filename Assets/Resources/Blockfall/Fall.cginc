// Shared by the shaders of Blockfall: a concrete shaft with strip lights in its walls, open to a bright haze that everything comes
// out of. No Unity lights but the shadow map of a sun straight above: FallAir.cs sets the _Fall... globals. All sums here are in
// linear light. What the models carry in their vertices: see Art/Blockfall/stuff.py.
#ifndef FALL_INCLUDED
#define FALL_INCLUDED
#include "UnityCG.cginc"

float4 _FallTime;   // x: seconds, y: how far through the beat (0 to 1), z: how long a beat is, w: how wild it has got (0 to 1)
float4 _FallLamp;   // rgb: the strip lights, a: how bright
float4 _FallAir;    // x: how high up the haze begins, y: how much of the end is over (1: the colours go)
float4 _FallFlash;  // xyz: something bright for a moment, w: how bright
float4 _FallFlashColor;
float4 _FallSun;    // xyz: which way it is

sampler3D _FallPile; // where there are blocks, with one more all round for the walls and the floor
sampler2D _FallOver; // how close the next thing is above each column

static const float3 SUNLIGHT = float3(2.10, 1.82, 1.50);

// A colour picked by eye, which Unity never converts: vertex colours, vectors.
float3 Pick(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

float4 FallOut(float3 c, float a)
{
    // Filmic: bright parts bend off softly instead of being cut.
    c = max(c, 0.0) * 0.90;
    c = (c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14);
    c = lerp(c, dot(c, float3(0.25, 0.6, 0.15)), _FallAir.y);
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
float Fbm(float3 p) { return Noise(p) * 0.55 + Noise(p * 2.13 + 7.1) * 0.29 + Noise(p * 4.31 + 3.7) * 0.16; }

// The haze up there, brightest where the sun is behind it. It goes red with the lamps.
float3 FallGlow(float3 way)
{
    float up = saturate(way.y);
    float3 c = lerp(float3(0.30, 0.36, 0.47), float3(0.86, 0.93, 1.05), smoothstep(0.0, 0.9, up));
    c = lerp(c, float3(0.95, 0.52, 0.34) * (0.35 + 0.65 * up), _FallTime.w * 0.62);
    float close = saturate(dot(way, _FallSun.xyz));
    return c + float3(1.0, 0.86, 0.66) * (pow(close, 9.0) * 0.35 + pow(close, 70.0) * 0.6);
}

// Thin air between here and there, and the thick of it above _FallAir.x.
float3 FallHaze(float3 c, float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    float a = max(_WorldSpaceCameraPos.y - _FallAir.x, 0.0), b = max(p.y - _FallAir.x, 0.0), rise = p.y - _WorldSpaceCameraPos.y;
    float thick = abs(rise) > 0.05 ? 0.5 * (b * b - a * a) / rise : b;
    float seen = exp(-far * (0.0045 + 0.16 * max(thick, 0.0)));
    return lerp(FallGlow(way), c, seen);
}

// The strip lights: a bright spot runs down them with every beat.
float LampPulse(float y)
{
    float wave = frac(_FallTime.y + y / 24.0);
    return 0.50 + 0.9 * exp(-wave * 5.0) + 0.35 * exp(-_FallTime.y * _FallTime.z * 6.0);
}

float FallFull(float3 p) { return tex3Dlod(_FallPile, float4((p.x + 10.0) / 20.0, (p.y + 2.0) / 56.0, (p.z + 10.0) / 20.0, 0.0)).r; }

struct Stuff { float3 color; float3 normal; float smooth; float metal; float open; float3 glow; float thin; };

float FallGloss(float3 n, float3 v, float3 l, float rough)
{
    float3 h = normalize(v + l);
    float a = max(rough * rough, 0.004), a2 = a * a, nh = saturate(dot(n, h)), d = nh * nh * (a2 - 1.0) + 1.0, lh = saturate(dot(l, h));
    return min(a2 / (d * d * max(lh * lh, 0.1) * (rough * 4.0 + 2.0)) * 0.3183, 30.0);
}

// What a surface sends towards the eye. shadow: 1 in the sun.
float3 FallLight(Stuff s, float3 p, float shadow)
{
    float3 v = normalize(_WorldSpaceCameraPos - p), n = s.normal, l = _FallSun.xyz;
    float rough = clamp(1.0 - s.smooth, 0.08, 1.0), nl = dot(n, l), nv = saturate(dot(n, v));
    float3 f0 = lerp(float3(0.04, 0.04, 0.04), s.color, s.metal), body = s.color * (1.0 - s.metal);

    // How much of the open sky gets here: blocks beside it, blocks over it, and whatever is on its way down.
    float3 q = p + n * 0.95;
    float beside = FallFull(q), over = FallFull(p + n * 0.55 + float3(0, 1.7, 0)) * 0.55 + FallFull(p + n * 0.55 + float3(0, 3.8, 0)) * 0.30 + FallFull(p + n * 0.55 + float3(0, 7.0, 0)) * 0.15;
    float falling = tex2Dlod(_FallOver, float4((q.x + 10.0) / 20.0, (q.z + 10.0) / 20.0, 0.0, 0.0)).r;
    float open = s.open * (1.0 - 0.80 * beside), sky = open * (1.0 - 0.72 * over) * (1.0 - 0.72 * falling * falling);

    float up = n.y * 0.5 + 0.5;
    float3 above = lerp(float3(0.78, 0.86, 1.0), float3(1.05, 0.70, 0.50), _FallTime.w * 0.55), below = lerp(float3(0.22, 0.215, 0.23), float3(0.26, 0.17, 0.14), _FallTime.w * 0.6);
    float3 around = below * lerp(open, 1.0, 0.25) + above * (0.86 * sky * lerp(0.26, 1.0, up * up));
    float lit = saturate(nl) * shadow * smoothstep(0.0, 0.4, s.open);
    float3 c = body * (around + SUNLIGHT * (lit + s.thin * 0.3 * shadow));

    // Shine, and something to mirror: bright above, dark below.
    float3 f = f0 + (max(1.0 - rough, f0) - f0) * pow(1.0 - nv, 5.0), r = reflect(-v, n);
    float3 mirror = lerp(float3(0.16, 0.165, 0.18), FallGlow(r) * 0.9, smoothstep(-0.1, 0.75, r.y));
    c += mirror * f * lerp(0.3, 1.0, s.smooth) * sky;
    c += SUNLIGHT * f0 * (FallGloss(n, v, l, rough) * lit * 2.5);

    // Two strips of light in each of the four walls.
    float3 strips = float3(0, 0, 0);
    for (int i = 0; i < 8; i++)
    {
        float k = i % 2 == 0 ? 4.0 : -4.0, w = i % 4 < 2 ? 8.35 : -8.35;
        float2 to = (i < 4 ? float2(w, k) : float2(k, w)) - p.xz;
        float d = dot(to, to);
        to /= sqrt(max(d, 1e-3));
        float3 way = float3(to.x, 0.0, to.y);
        float hit = saturate(dot(n, way) * 0.75 + 0.25);
        strips += (body * hit + f0 * (FallGloss(n, v, normalize(way + float3(0, clamp(-r.y, -1.0, 1.0), 0) * -1.0), max(rough, 0.25)) * hit * 0.8)) / (0.8 + d * 0.30);
    }
    c += strips * Pick(_FallLamp.rgb) * (_FallLamp.a * LampPulse(p.y) * lerp(open, 1.0, 0.1));

    if (_FallFlash.w > 0.01)
    {
        float3 to = _FallFlash.xyz - p;
        c += body * Pick(_FallFlashColor.rgb) * (_FallFlash.w * saturate(dot(n, normalize(to)) * 0.7 + 0.3) / (0.6 + dot(to, to) * 0.35));
    }
    return c + s.glow;
}
#endif
