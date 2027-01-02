// What the shaders of Hard Shoulder share: two kinds of weather, what lights the road in each, haze, and how light comes off things.
// Everything is counted in light; ShoulderFilm.shader puts it on film at the very end. The truck stands still at the world's middle and
// the road comes towards it: _ShNow.y is how far it has come.
#ifndef SHOULDER_INCLUDED
#define SHOULDER_INCLUDED

#include "UnityCG.cginc"

sampler2D _ShNoise;     // four sorts of noise, repeating
sampler2D _ShWall;      // the neon signs as they look from the road: along it, and up; the lower half is the left side
float4 _ShNow;          // seconds, metres driven (within 576), where the middle of the road is, how fast (0 to 1)
float4 _ShLook;         // 1 in the rain, 1 while the battery lasts, how hard the truck brakes, how far the city lies behind
float4 _ShLamps[4];     // flashes and fires: where, and 1 / how far each goes
float4 _ShGlows[4];     // their light

#define RAIN (_ShLook.x > 0.5)
static const float3 SunWay = float3(0.3993, 0.1908, 0.8968), SunLight = float3(1.0, 0.50, 0.19) * 9.5;
static const float Lane = 3.7, Every = 36.0;

float3 Paint(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float4 Noise(float2 p) { return tex2D(_ShNoise, p); }
float4 Noise0(float2 p) { return tex2Dlod(_ShNoise, float4(p, 0.0, 0.0)); }
float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1130)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13); }

/// The horizon's colour that way: far things fade into it.
float3 Horizon(float3 d)
{
    float near = smoothstep(-0.2, 1.0, dot(d, SunWay));
    if (RAIN) return lerp(float3(0.0125, 0.0165, 0.034), float3(0.013, 0.040, 0.050), near) * 1.5;
    return lerp(float3(0.50, 0.40, 0.335), float3(1.18, 0.62, 0.235), near) * 1.05;
}

/// The sky without its sun.
float3 Sky(float3 d, float soft)
{
    float up = max(d.y, 0.0);
    float3 mid = RAIN ? float3(0.0035, 0.0075, 0.0145) : float3(0.19, 0.38, 0.49), top = RAIN ? float3(0.0015, 0.0025, 0.005) : float3(0.024, 0.128, 0.24);
    float3 c = lerp(lerp(Horizon(d), mid, smoothstep(0.02, 0.34, up)), top, saturate((up - 0.25) / 0.65));
    float2 p = d.xz / (up + 0.12);
    float n = tex2Dlod(_ShNoise, float4(p * 0.062 + _ShNow.x * 0.0006, 0.0, soft * 4.0)).r * 0.68 + tex2Dlod(_ShNoise, float4(p * 0.21 + 0.3, 0.0, soft * 5.0)).g * 0.32;
    float cloud = smoothstep(0.47, 0.66, n) * saturate((up - 0.015) / 0.125) * 0.85;
    float3 lit = RAIN ? float3(0.020, 0.054, 0.068) : float3(1.15, 0.76, 0.45), dark = RAIN ? float3(0.002, 0.003, 0.006) : float3(0.29, 0.19, 0.175);
    return lerp(c, lerp(lit, dark, saturate((n - 0.52) / 0.26)), cloud);
}

float3 SunGlow(float3 d) { float s = max(dot(d, SunWay), 0.0); return RAIN ? 0.0 : float3(1.0, 0.47, 0.16) * (pow(s, 260.0) * 2.2 + pow(s, 24.0) * 0.36); }

/// What a surface at w sees that way, blurred by how rough it is: the sky, and in the rain the neon on both sides of the road.
float3 Around(float3 w, float3 d, float rough)
{
    float3 c = d.y >= 0.0 ? Sky(d, rough) + SunGlow(d) * (1.0 - rough) : lerp(Horizon(d), RAIN ? 0.006 : float3(0.11, 0.092, 0.08), saturate(-d.y * 5.0));
    if (!RAIN)
    {
        // The houses on both sides, those on the left in the sun: without them chrome is only another sky
        float way = d.x < 0.0 ? -1.0 : 1.0, off = (way * 32.0 + _ShNow.z - w.x) / (abs(d.x) < 0.001 ? way * 0.001 : d.x); float3 q = w + d * off; float along = (q.z + _ShNow.y) / 19.0, soft = 0.04 + rough * 0.45;
        float one = Hash(float2(floor(along), way)), two = Hash(float2(floor(along) + 1.0, way)), high = lerp(one, two, smoothstep(1.0 - soft, 1.0, frac(along))); high = way < 0.0 ? 6.0 + 30.0 * high * high : 2.0 + 6.0 * high;
        float rows = lerp(0.72, 1.0, smoothstep(0.35, 0.65, abs(frac(q.y / 3.6) - 0.5) * 2.0)); rows = lerp(rows, 0.86, saturate(off / 90.0 + rough * 1.5));
        float3 front = way < 0.0 ? float3(0.66, 0.40, 0.235) * (0.7 + 0.5 * one) : float3(0.15, 0.125, 0.125);
        float seen = smoothstep(high + 0.5 + soft * 14.0, high - soft * 14.0, q.y) * smoothstep(-0.10 - rough * 0.3, 0.0, d.y) * exp(-off / 240.0);
        return lerp(c, front * rows, seen);
    }
    float side = d.x < 0.0 ? -1.0 : 1.0, t = (side * 16.0 + _ShNow.z - w.x) / (abs(d.x) < 0.001 ? side * 0.001 : d.x);
    float3 at = w + d * t;
    float high = saturate(at.y / 20.0), in_ = smoothstep(0.0, 0.05, high) * smoothstep(1.0, 0.9, high);
    return c + tex2Dlod(_ShWall, float4((at.z + _ShNow.y) / 144.0, (high + (side > 0.0 ? 1.0 : 0.0)) * 0.5, 0.0, 0.5 + rough * 5.0)).rgb * (in_ * exp(-t / 90.0) * 3.2);
}

/// Light that comes from one spot.
void Spot_(float3 to, float reach, float3 glow, float3 n, float3 v, float a2, float3 f0, inout float3 all, inout float3 shine)
{
    float far = length(to), k = saturate(1.0 - pow(far * reach, 4.0));
    float3 l = to / max(far, 0.02), h = normalize(l + v), come = glow * (k * k / max(far * far, reach < 0.03 ? 75.0 : 0.05)); // a street lamp doesn't burn whoever stands on the roof
    float nl = dot(n, l), d = saturate(dot(n, h)), q = d * d * (a2 - 1.0) + 1.0;
    all += come * saturate(nl * 0.8 + 0.2);
    shine += come * saturate(nl) * f0 * min(a2 / (3.14159 * q * q * 0.35), reach < 0.03 ? 3.0 : 24.0);
}

/// All the light that comes off something towards v. open: how little lies in the way of the sky.
float3 Lit(float3 paint, float3 n, float3 v, float3 w, float shade, float rough, float metal, float coat, float open)
{
    float3 f0 = lerp(0.04, paint, metal), all, shine = 0.0;
    float a = max(rough * rough, 0.004), a2 = a * a, nv = saturate(dot(n, v));
    bool inside = abs(w.x) < 1.07 && w.y > 1.24 && w.y < 3.02 && w.z > -0.56 && w.z < 1.9;
    if (RAIN)
    {
        all = lerp(float3(0.050, 0.034, 0.050), float3(0.060, 0.105, 0.140), n.y * 0.5 + 0.5) * open;
        // the neon, as a wash of colour from either side
        float along = (w.z + _ShNow.y) / 144.0;
        float3 left = tex2Dlod(_ShWall, float4(along, 0.18, 0.0, 6.0)).rgb, right = tex2Dlod(_ShWall, float4(along + 0.013, 0.68, 0.0, 6.0)).rgb;
        all += (left * saturate(0.35 - n.x * 0.65) + right * saturate(0.35 + n.x * 0.65)) * (inside ? 1.6 : 6.5) * open;
        // street lamps over both edges of the road
        float z0 = floor((w.z + _ShNow.y) / Every + 0.5) * Every - _ShNow.y;
        for (int i = 0; i < 6; i++)
        {
            float3 lamp = float3((i < 3 ? -6.6 : 6.6) + _ShNow.z, 9.35, z0 + ((i % 3) - 1) * Every);
            Spot_(lamp - w, 1.0 / 44.0, float3(1.0, 0.42, 0.13) * (inside ? 22.0 : 85.0), n, v, a2, f0, all, shine);
        }
    }
    else
    {
        float3 l = SunWay, h = normalize(l + v), sun = SunLight * saturate(dot(n, l)) * shade;
        all = sun + (lerp(float3(0.80, 0.58, 0.42), float3(0.92, 1.14, 1.36), n.y * 0.5 + 0.5) + Horizon(float3(n.x, 0.0, n.z)) * 0.32 * (1.0 - abs(n.y))) * open;
        float d = saturate(dot(n, h)), q = d * d * (a2 - 1.0) + 1.0;
        shine = (f0 + (1.0 - f0) * pow(1.0 - saturate(dot(v, h)), 5.0)) * sun * min(a2 / (3.14159 * q * q * max(0.1, 4.0 * lerp(0.5 * a, 1.0, nv))), 14.0);
        if (coat > 0.05) { float c2 = 0.0004, cq = d * d * (c2 - 1.0) + 1.0; shine += sun * coat * 0.05 * min(c2 / (3.14159 * cq * cq * 0.2), 60.0); }
    }
    // Never quite dark behind the wheel, or what goes on there couldn't be seen
    if (inside) all += (RAIN ? lerp(float3(0.03, 0.26, 0.30), float3(0.52, 0.06, 0.12), saturate(n.x * 0.5 + 0.5)) * 1.1 : float3(0.86, 0.60, 0.41)) * (0.35 + 0.65 * open) * (0.6 + 0.4 * n.y);
    for (int k = 0; k < 4; k++) Spot_(_ShLamps[k].xyz - w, _ShLamps[k].w, _ShGlows[k].rgb, n, v, a2, f0, all, shine);
    float3 c = paint * (1.0 - metal) * all / 3.14159 + shine;
    float4 k4 = rough * float4(-1.0, -0.0275, -0.572, 0.022) + float4(1.0, 0.0425, 1.04, -0.04);
    float2 b = float2(-1.04, 1.04) * (min(k4.x * k4.x, exp2(-9.28 * nv)) * k4.x + k4.y) + k4.zw;
    float3 r = reflect(-v, n);
    float seen = open * open * (inside ? 0.45 : 1.0);
    c += (f0 * b.x + b.y) * Around(w, r, rough) * seen;
    if (coat > 0.05) c += Around(w, r, 0.06) * (coat * (0.04 + 0.7 * pow(1.0 - nv, 5.0)) * seen);
    return c;
}

/// The haze between here and there.
float3 Hazy(float3 c, float3 w)
{
    float3 d = w - _WorldSpaceCameraPos;
    float far = length(d), much = (1.0 - exp(-max(far - 25.0, 0.0) / (RAIN ? 210.0 : 520.0))) * 0.96;
    return lerp(c, Horizon(d / max(far, 0.01)), much);
}

/// Numbers that films can take: not too bright, and nothing that is no number.
float4 Out(float3 c, float a) { return float4(clamp(c, 0.0, 90.0), a); }

#endif
