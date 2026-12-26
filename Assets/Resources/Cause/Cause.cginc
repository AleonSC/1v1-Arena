// Shared by the shaders of Probable Cause: a country road after midnight, lit by two cars, a torch and somebody else's strobes. The moon, the
// cruiser's headlights and the torch are Unity lights, for their shadows; everything else comes from the _Cause... globals that
// CauseNight.cs sets. All sums here are in linear light. What the models carry in their vertices: see Art/Cause/layby.py.
#ifndef CAUSE_INCLUDED
#define CAUSE_INCLUDED
#include "UnityCG.cginc"

#define LAMPS 12

float4 _CauseMoon;               // xyz: where the light from the sky comes from, w: the time
float4 _CauseMoonLook;           // its colour
float4 _CauseStrobe;             // x: red, y: blue, z: how bright the clocks on the dashboard are, w: the light in the car's roof
float4 _CauseLamp[LAMPS];        // xyz: where, w: how far it reaches
float4 _CauseLampLook[LAMPS];    // rgb: its light, w: 0 anywhere, 1 outdoors and in through the windows, 2 inside the car and a little out
float4 _CauseLampWay[LAMPS];     // xyz: which way it points, w: the cosine of how wide it is, below -1 if it shines all round
float4 _CauseCar;                // xyz: how far the car has got from where it stood
float4 _CauseEyes;               // for each camera anew. x: how much they have got used to the dark, y: how blinded they are

static const float3 MOON_AT = float3(0.6124, 0.5000, 0.6124); // the disc itself; the same as in CauseNight.cs

// A colour picked by eye, which Unity never converts: vertex colours, vectors.
float3 Pick(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

float4 CauseOut(float3 c, float a)
{
    // Filmic: bright parts bend off softly instead of being cut.
    c = max(c, 0.0) * 1.05;
    c = (c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14);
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

// The sky without stars or clouds: also what things mirror, and what the haze takes its colour from. Over there is a town.
float3 CauseHeaven(float3 way)
{
    float up = saturate(way.y);
    float3 c = lerp(float3(0.034, 0.046, 0.078), float3(0.0050, 0.0090, 0.024), 1.0 - pow(1.0 - up, 3.0));
    float moon = saturate(dot(way, MOON_AT));
    c += float3(0.10, 0.13, 0.19) * (pow(moon, 5.0) * 0.16 + pow(moon, 48.0) * 0.50);
    float town = saturate(dot(normalize(float3(way.x, 0.0, way.z) + 1e-4), float3(0.10, 0.0, 0.995)));
    c += float3(0.24, 0.13, 0.055) * (pow(town, 14.0) * exp(-up * 11.0) * 0.75);
    return c;
}

// 1 inside the car, 0 outside, with soft edges.
float Cabin(float3 p)
{
    p -= _CauseCar.xyz;
    float front = 1.17 - max(p.y - 1.04, 0.0) * 1.22;
    float3 low = float3(-0.850, 0.340, -2.41), high = float3(0.850, 1.480, front);
    float3 in0 = smoothstep(low - 0.012, low + 0.012, p), in1 = smoothstep(high + 0.012, high - 0.012, p);
    return in0.x * in0.y * in0.z * in1.x * in1.y * in1.z;
}

// The light that a lamp leaves in misty air between the eye and what is behind it.
float Halo(float3 lamp, float3 way, float far)
{
    float3 to = lamp - _WorldSpaceCameraPos;
    float along = dot(to, way), off = sqrt(max(dot(to, to) - along * along, 0.010));
    return (atan((far - along) / off) + atan(along / off)) / off;
}

// rgb: what the air adds on the way to p, a: how much of what's there gets through.
float4 CauseAir(float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    float low = exp(-max(p.y, 0.0) * 0.40) * 0.6 + 0.4 * exp(-max(_WorldSpaceCameraPos.y, 0.0) * 0.35);
    float thick = 1.0 - exp(-max(far - 2.5, 0.0) * (0.0040 + 0.0105 * low));
    float3 air = CauseHeaven(normalize(float3(way.x, abs(way.y) * 0.3 + 0.02, way.z))) * 1.1, lamps = float3(0, 0, 0);
    [unroll] for (int i = 2; i < 4; i++) lamps += _CauseLampLook[i].rgb * (0.0042 * Halo(_CauseLamp[i].xyz, way, far)); // the strobes
    lamps += _CauseLampLook[8].rgb * (0.0050 * Halo(_CauseLamp[8].xyz, way, far)); // whoever comes by
    return float4(air * thick + lamps, 1.0 - thick);
}

struct Stuff { float3 color; float3 normal; float smooth; float metal; float open; float3 glow; float thin; float clear; };

float CauseGloss(float3 n, float3 v, float3 l, float rough)
{
    float3 h = normalize(v + l);
    float a = max(rough * rough, 0.004), a2 = a * a, nh = saturate(dot(n, h)), d = nh * nh * (a2 - 1.0) + 1.0, lh = saturate(dot(l, h));
    return min(a2 / (d * d * max(lh * lh, 0.1) * (rough * 4.0 + 2.0)) * 0.3183, 30.0);
}

// What one light sends on to the eye. clear: a coat of lacquer over it all.
float3 Shone(Stuff s, float3 v, float3 l)
{
    float nl = dot(s.normal, l), rough = clamp(1.0 - s.smooth, 0.08, 1.0);
    float3 f0 = lerp(float3(0.04, 0.04, 0.04), s.color, s.metal);
    return s.color * ((1.0 - s.metal) * (saturate(nl) + s.thin * saturate(0.3 - nl * 0.7))) + (f0 * CauseGloss(s.normal, v, l, rough) + s.clear * 0.05 * CauseGloss(s.normal, v, l, 0.10)) * (saturate(nl) * 2.4);
}

// Everything but the torch and the cruiser's headlights. shadow: 1 in the light of the moon.
float3 CauseLight(Stuff s, float3 p, float shadow)
{
    float3 v = normalize(_WorldSpaceCameraPos - p), n = s.normal;
    float nv = saturate(dot(n, v)), up = n.y * 0.5 + 0.5, rough = 1.0 - s.smooth, inside = Cabin(p + n * 0.02);
    float3 body = s.color * (1.0 - s.metal), f0 = lerp(float3(0.04, 0.04, 0.04), s.color, s.metal);

    float3 around = lerp(lerp(float3(0.026, 0.034, 0.048), float3(0.082, 0.118, 0.196), up * up), float3(0.026, 0.026, 0.032), inside);
    around = around * lerp(s.open, 1.0, 0.12) + float3(0.034, 0.036, 0.046) * (_CauseEyes.x * (0.45 + 0.55 * nv) * lerp(s.open, 1.0, 0.3));
    float3 c = body * around;
    c += Shone(s, v, _CauseMoon.xyz) * _CauseMoonLook.rgb * (shadow * smoothstep(0.0, 0.4, s.open));

    // Something to mirror: the sky, a dark road, and the red and blue of what stands behind.
    float3 r = reflect(-v, n), f = f0 + (max(1.0 - rough, f0) - f0) * pow(1.0 - nv, 5.0) + s.clear * (0.04 + 0.5 * pow(1.0 - nv, 5.0));
    float3 mirror = lerp(CauseHeaven(normalize(float3(r.x, max(r.y, 0.02), r.z))) * 2.2, float3(0.010, 0.011, 0.013), saturate(0.3 - r.y * 2.0));
    mirror += (_CauseLampLook[2].rgb + _CauseLampLook[3].rgb) * (0.05 * pow(saturate(0.5 - 0.5 * r.z), 6.0));
    mirror = lerp(mirror, _CauseLampLook[0].rgb * (0.05 * saturate(r.y + 0.3)), inside * 0.9);
    c += mirror * f * (lerp(0.25, 1.0, s.smooth) * s.open * s.open);

    [loop] for (int i = 0; i < LAMPS; i++)
    {
        float4 lamp = _CauseLamp[i], aim = _CauseLampWay[i];
        float3 to = lamp.xyz - p;
        float far = dot(to, to), near = saturate(1.0 - far / max(lamp.w * lamp.w, 1e-4));
        if (near <= 0.0) continue;
        float kind = _CauseLampLook[i].w, high = saturate((p.y - 0.75) * 2.0);
        float gets = near * near / (1.0 + far * 0.55);
        gets *= kind < 0.5 ? 1.0 : kind < 1.5 ? 1.0 - inside * (1.0 - 0.38 * high) : lerp(0.07 + 0.10 * high, 1.0, inside);
        to /= sqrt(max(far, 1e-3));
        if (aim.w > -1.0) gets *= smoothstep(aim.w, lerp(aim.w, 1.0, 0.55), dot(-to, aim.xyz));
        if (gets <= 0.0) continue;
        c += Shone(s, v, to) * _CauseLampLook[i].rgb * (gets * lerp(0.35, 1.0, s.open)) + body * _CauseLampLook[i].rgb * (gets * 0.10 * s.open);
    }
    return c + s.glow;
}

// Grass and leaves in the wind, and in the draught of whatever passes. All in the world's metres.
float3 Swayed(float3 p, float foot)
{
    float t = _CauseMoon.w, high = saturate((p.y - foot) * 1.4);
    float gust = Noise(float3(p.xz * 0.14 - t * float2(0.45, 0.30), t * 0.1)), k = high * high * (0.02 + 0.10 * gust * gust);
    float4 by = _CauseLamp[8];
    float rush = _CauseLampLook[8].r > 0.01 ? saturate(1.0 - abs(p.z - by.z) / 12.0) * saturate(1.0 - abs(p.x - by.x) / 14.0) : 0.0;
    return p + float3(sin(t * 1.7 + p.x * 0.9 + p.z * 0.6) * 0.6 + gust + rush * 4.0, 0.0, sin(t * 1.3 + p.z * 1.1) * 0.5 + gust * 0.4 + rush * sin(t * 17.0 + p.x * 3.0)) * k;
}
#endif
