// Shared by the shaders of Spare Parts. Everything is worked out in linear light and turned into screen colours by ScrapOut, so the
// picture is the same whichever colour space the project uses. ScrapView.cs sets the _Scrap... globals.
#ifndef SCRAP_INCLUDED
#define SCRAP_INCLUDED

#include "UnityCG.cginc"

float4 _ScrapNow;       // seconds, how bright the house is, how far the pit is open, 1 in the workshop
float4 _ScrapSaws;      // which pair, how far up, how far through the warning
float4 _ScrapFlash[4];  // sparks and fire that light things up: where, how bright
float4 _ScrapFlashOf[4];
float4 _ScrapAt[2];     // the robots: where, w: half as wide
float4 _ScrapAhead[2];  // which way they face (x, z), half as long, how low they are

static const float3 KeyWay = normalize(float3(0.28, 0.93, -0.24)); // as the sun in ScrapView.cs
static const float3 KeyLight = float3(1.30, 1.23, 1.13);

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
float Hash3(float3 p) { p = frac(p * 0.1031); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }
float Value(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1.0, 0.0)), f.x), lerp(Hash(i + float2(0.0, 1.0)), Hash(i + float2(1.0, 1.0)), f.x), f.y);
}
float Value3(float3 p)
{
    float3 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(Hash3(i), Hash3(i + float3(1, 0, 0)), f.x), lerp(Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)), f.x), f.y);
    float b = lerp(lerp(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), f.x), lerp(Hash3(i + float3(0, 1, 1)), Hash3(i + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z);
}
/// 1 between a and b, with edges as soft as this.
float Band(float x, float a, float b, float soft) { return saturate((x - a) / soft + 0.5) * saturate((b - x) / soft + 0.5); }
float3 Linear(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

float3 ScrapOut(float3 light)
{
    float peak = max(light.r, max(light.g, light.b));
    float3 c = saturate(light * (2.51 * light + 0.03) / (light * (2.43 * light + 0.59) + 0.14));
    c *= 1.0 + saturate((peak - 1.6) * 0.12) * 1.4; // bloom sees more than white
    #ifdef UNITY_COLORSPACE_GAMMA
    return pow(max(c, 0.0), 0.4545);
    #else
    return c;
    #endif
}

/// The dark hall that metal mirrors: rows of lamps over the box, a red side and a blue one, and the crowd's phones.
float3 Around(float3 p, float3 r, float rough)
{
    float soft = 0.10 + rough * 1.6;
    float3 c = lerp(float3(0.012, 0.014, 0.022), float3(0.050, 0.058, 0.085), saturate(r.y * 0.5 + 0.5));
    if (r.y > 0.02)
    {
        float2 at = p.xz + r.xz * ((6.4 - p.y) / r.y);
        float fall = saturate(r.y * 5.0);
        float lamps = 0.0;
        for (int k = -1; k <= 1; k++) lamps += Band(abs(at.y - k * 3.1), -1.0, 0.34, soft * 1.6) * Band(abs(at.x), -1.0, 5.2, 0.6 + soft);
        c += float3(1.0, 0.97, 0.92) * lamps * fall * 1.5 / (1.0 + rough * 5.0);
    }
    float level = Band(r.y, -0.05, 0.34, 0.15 + rough * 0.6);
    c += float3(1.0, 0.16, 0.10) * level * pow(saturate(-r.x), 3.0) * 0.55 + float3(0.10, 0.34, 1.0) * level * pow(saturate(r.x), 3.0) * 0.65;
    c += float3(0.7, 0.75, 0.9) * level * Band(abs(r.x), -1.0, 0.45, 0.4) * 0.16;
    return c * lerp(_ScrapNow.y, 1.0, 0.25);
}

float Gloss(float3 n, float3 v, float3 l, float rough)
{
    float3 h = normalize(v + l);
    float a = max(rough * rough, 0.004), a2 = a * a, nh = saturate(dot(n, h)), d = nh * nh * (a2 - 1.0) + 1.0, lh = saturate(dot(l, h));
    return min(a2 / (d * d * max(lh * lh, 0.1) * (rough * 4.0 + 2.0)) * 0.3183, 40.0);
}

/// Sparks, fire and explosions.
float3 Flashes(float3 p, float3 n)
{
    float3 sum = 0.0;
    for (int k = 0; k < 4; k++)
    {
        float3 d = _ScrapFlash[k].xyz - p;
        float far = dot(d, d);
        sum += _ScrapFlashOf[k].rgb * (_ScrapFlash[k].w * (0.35 + 0.65 * saturate(dot(n, d) / sqrt(far + 0.01))) / (0.12 + far));
    }
    return sum;
}

/// How dark it is right under and beside the robots.
float Under(float3 p)
{
    float open = 1.0;
    for (int k = 0; k < 2; k++)
    {
        float2 d = p.xz - _ScrapAt[k].xz, f = _ScrapAhead[k].xy;
        float2 q = abs(float2(d.x * f.y - d.y * f.x, dot(d, f))) - float2(_ScrapAt[k].w, _ScrapAhead[k].z);
        float far = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0), high = max(_ScrapAhead[k].w - p.y, 0.0);
        open *= 1.0 - 0.80 * smoothstep(0.22 + high * 1.2, -0.14, far) / (1.0 + high * 9.0);
    }
    return open;
}

/// What a surface sends towards the eye.
float3 Lit(float3 p, float3 n, float3 v, float3 albedo, float metal, float rough, float shadow, float open)
{
    float house = _ScrapNow.y, nv = max(dot(n, v), 0.03), nl = saturate(dot(n, KeyWay));
    float3 f0 = lerp(0.04, albedo, metal), body = albedo * (1.0 - metal);
    float3 air = lerp(float3(0.045, 0.045, 0.060), float3(0.21, 0.225, 0.28), n.y * 0.5 + 0.5);
    air += float3(1.0, 0.18, 0.12) * saturate(-n.x) * 0.20 + float3(0.12, 0.36, 1.0) * saturate(n.x) * 0.24; // each side in its colour
    air += float3(0.9, 0.85, 0.75) * saturate(-n.z * 0.7 + 0.1) * 0.16;
    float3 key = KeyLight * house * shadow * nl, more = Flashes(p, n);
    float3 light = body * (air * lerp(house, 1.0, 0.3) * open + key + more);
    light += KeyLight * house * shadow * nl * f0 * Gloss(n, v, KeyWay, rough);
    float3 r = reflect(-v, n), edge = f0 + (max(1.0 - rough, f0) - f0) * pow(1.0 - nv, 5.0);
    return light + (Around(p, normalize(lerp(r, n, rough * rough * 0.6)), rough) * open + more * 0.35) * edge;
}

/// The hall is full of haze.
float3 Hazy(float3 c, float3 p)
{
    float far = length(p - _WorldSpaceCameraPos), out_ = max(abs(p.x), abs(p.z));
    float much = (1.0 - exp(-max(far - 5.0, 0.0) * 0.020)) * saturate((out_ - 5.0) * 0.3) * (1.0 - _ScrapNow.w);
    return lerp(c, lerp(float3(0.030, 0.034, 0.058), float3(0.055, 0.050, 0.075), saturate(p.y * 0.12)) * lerp(0.4, 1.0, _ScrapNow.y), much);
}

#endif
