// Shared by Redline's shaders: the evening over the strip, and the light worked out in Blender (Art/Strip/light.py).
// All sums here are in linear light, whichever way the project is set.
#ifndef STRIP_INCLUDED
#define STRIP_INCLUDED
#include "UnityCG.cginc"

sampler2D _StripLight;  // the light on the ground, all along the strip: see Lit
float4 _StripCars[2];   // both cars: x and z of the nose, how bright their headlights are, how bright their tail lights
float4 _StripGlow[2];   // the light under each car (rgb), and the flash of its exhausts
float4 _StripTree;      // what the start lights throw on everything near (rgb)

static const float TOP = 4;                                   // the brightest light the pictures and vertices hold
static const float3 SUN = float3(0.0349, 0, 0.99939);         // nearly at the end of the road, half gone
static const float4 ALONG = float4(-72, 768, 64, 0);          // Light.png: from z, over so many metres, how wide
static const float4 LAMPS = float4(8.2, 7.7, 12, 42);         // the street lamps: how far from the middle, how high, the first one and the next
static const half3 DUSK = half3(0.064, 0.047, 0.088);         // light on the ground where there's no lamp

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
half3 Calm(half3 c) { return c / (1 + max(c.r, max(c.g, c.b)) * 0.30) * 1.12; }

half4 Out(half3 c, half a)
{
    c = min(c, 6);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
}

// The sky without the sun itself. Art/Strip/base.py has the same.
half3 Sky(float3 d)
{
    float flat = max(length(d.xz), 1e-4), k = dot(d.xz, SUN.xz) / flat * 0.5 + 0.5, h = max(d.y, 0);
    half3 low = lerp(half3(0.050, 0.044, 0.125), half3(0.62, 0.135, 0.20), smoothstep(0.30, 0.92, k));
    half b = saturate((k - 0.80) / 0.20);
    low = lerp(low, half3(2.1, 0.66, 0.15), b * b);
    half3 mid = lerp(half3(0.032, 0.030, 0.115), half3(0.25, 0.062, 0.215), smoothstep(0.25, 1.0, k));
    half3 c = lerp(low, mid, smoothstep(0.0, 0.20, h));
    return lerp(c, half3(0.010, 0.013, 0.048), smoothstep(0.10, 0.70, h));
}

half3 SunGlow(float3 d) { return half3(1.0, 0.32, 0.07) * pow(saturate(dot(d, SUN)), 90) * 1.6; }

// What the air does to a colour on its way from p. Most of it lies low.
half3 Air(half3 c, float3 p)
{
    float3 to = p - _WorldSpaceCameraPos;
    float far = length(to), k = 1 - exp(-pow(far * 0.0008, 1.2));
    k *= lerp(1, 0.6, saturate(p.y / 260));
    float3 d = to / max(far, 1e-3);
    return lerp(c, Sky(float3(d.x, 0, d.z)) * 0.85 + SunGlow(d) * 0.4, k);
}

// The light on the ground there. blur: 0 for the ground itself, 4 or so for what stands on it.
half3 LitAt(float2 xz, float blur)
{
    float2 uv = float2((xz.y - ALONG.x) / ALONG.y, xz.x / ALONG.z + 0.5);
    half3 c = tex2Dlod(_StripLight, float4(uv, 0, blur)).rgb;
    float2 edge = min(uv, 1 - uv) * float2(40, 10);
    return lerp(DUSK, c * c * TOP, saturate(min(edge.x, edge.y)));
}

// A street lamp in a mirror: r is the way the look bounces off at p, rough how blurred it is.
half LampGlint(float3 p, float3 r, float2 rough)
{
    if (r.y < 0.012 || p.y > LAMPS.y - 0.5) return 0;
    float t = (LAMPS.y - p.y) / r.y;
    float2 hit = p.xz + r.xz * t, size = 0.32 + t * rough;
    float z = hit.y - LAMPS.z, n = clamp(round(z / LAMPS.w), -2, 15);
    float2 d = float2(abs(hit.x) - LAMPS.x, z - n * LAMPS.w) / size;
    return exp(-dot(d, d)) / (1 + (size.x * size.y - 0.1) * 1.4);
}
static const half3 SODIUM = half3(1.0, 0.56, 0.22);

// Light that moves: the cars' headlights and tail lights, their exhausts, and the start lights.
half3 Moving(float3 p, float3 n)
{
    half3 sum = 0;
    for (int i = 0; i < 2; i++)
    {
        float4 car = _StripCars[i];
        float3 d = p - float3(car.x, 0.46, car.y);
        if (d.z > 0.05)
        {
            float far = length(d); float3 w = d / far;
            half cone = smoothstep(0.50, 0.03, abs(w.x)) * smoothstep(0.045, -0.015, w.y);
            sum += half3(1.0, 0.86, 0.66) * (car.z * 2.4 * cone * saturate(dot(n, -w) * 7) / (1 + far * far * 0.0035));
        }
        d.z += 4.6; // the back
        float r2 = dot(d, d);
        half behind = saturate(0.35 - d.z * 0.6), lit = saturate(dot(n, -d) / sqrt(r2 + 0.01) + 0.25);
        sum += half3(1.0, 0.055, 0.03) * (car.w * 0.85 * behind * lit / (0.6 + r2 * 0.55));
        sum += half3(1.0, 0.45, 0.13) * (_StripGlow[i].w * 5 * saturate(0.6 - d.z * 0.6) * lit / (0.5 + r2 * 0.35));
    }
    float3 t = p - float3(0, 2.4, 8);
    sum += _StripTree.rgb * saturate(dot(n, -t) / length(t) + 0.3) * 9 / (3 + dot(t, t));
    return sum;
}

// Something shiny: what it mirrors of the sky, the lamps and the ground. smooth: 0 to 1.
half3 Mirrored(float3 p, float3 r, half smooth, half3 air)
{
    half rough = 1 - smooth;
    float3 up = normalize(float3(r.x, max(r.y, 0.0) + rough * 0.25, r.z));
    half3 sky = Sky(up) + SunGlow(up) * (1 + 1.5 * smooth);
    half3 ground = LitAt(p.xz + r.xz / max(-r.y, 0.18) * max(p.y, 0.05), 2) * half3(0.10, 0.085, 0.08);
    half3 c = lerp(ground, sky, smoothstep(-0.10 - rough * 0.4, 0.06 + rough * 0.4, r.y));
    return c + SODIUM * (LampGlint(p, r, 0.02 + rough * rough * 0.5) * (3 + 9 * smooth * smooth));
}
#endif
