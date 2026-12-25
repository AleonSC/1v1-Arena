// Shared by the shaders of Taken: a farm by moonlight, a few warm lamps, and something overhead. The moon, the ship's beam and the
// torch are Unity lights, for their shadows; everything else comes from the _Taken... globals that TakenNight.cs sets. All sums here
// are in linear light. What the models carry in their vertices: see Art/Taken/yard.py.
#ifndef TAKEN_INCLUDED
#define TAKEN_INCLUDED
#include "UnityCG.cginc"

#define LAMPS 12

float4 _TakenMoon;               // xyz: where the light from the sky comes from, w: the time
float4 _TakenMoonLook;           // its colour
float4 _TakenSky;                // x: how near morning is, 0 to 1; y: whether the television is on
float4 _TakenEyes;               // for each camera anew. x: sees in the dark, y: sees heat
float4 _TakenLamp[LAMPS];        // xyz: where, w: how far it reaches
float4 _TakenLampLook[LAMPS];    // rgb: its light, w: 1 outdoors, where it doesn't get into the houses
float4 _TakenLampRoom[LAMPS];    // the room it is in: low x and z, high x and z
float4 _TakenShip;               // xyz: the middle of its belly, w: how bright it is
float4 _TakenShipLook;           // rgb: the colour of its lamps
float4 _TakenFlash;              // something bright for a moment
float4 _TakenFlashLook;
float4 _TakenPulse;              // xy: where a heat pulse started (x, z), z: how far it has got, w: how strong it is
float4 _TakenWalk[4];            // whoever bends the corn: x, z, how far, how much it shakes
sampler2D _TakenRoofs;           // the farm from above. r: there's a roof, g: it's inside a house

static const float2 FARM = float2(36.0, 30.0);
static const float3 MOON_AT = float3(-0.5174, 0.5736, -0.6350); // the disc itself; the same as in TakenNight.cs

// A colour picked by eye, which Unity never converts: vertex colours, vectors.
float3 Pick(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

float4 TakenOut(float3 c, float a)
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

// The sky without stars or clouds: also what things mirror, and what the haze takes its colour from. Morning comes in the east.
float3 TakenHeaven(float3 way)
{
    float up = saturate(way.y), east = dot(normalize(float3(way.x, 0.02, way.z)), float3(0.97, 0.0, 0.24)) * 0.5 + 0.5, dawn = _TakenSky.x;
    float3 c = lerp(float3(0.040, 0.066, 0.112), float3(0.0065, 0.0125, 0.034), 1.0 - pow(1.0 - up, 3.0));
    float moon = saturate(dot(way, MOON_AT));
    c += float3(0.10, 0.14, 0.21) * (pow(moon, 5.0) * 0.18 + pow(moon, 48.0) * 0.55) * (1.0 - dawn);
    float low = exp(-up * lerp(9.0, 3.2, dawn));
    float3 red = lerp(float3(0.10, 0.11, 0.17), float3(1.35, 0.52, 0.20), east * east);
    c += red * (low * pow(east, lerp(6.0, 1.6, dawn)) * dawn * 1.15);
    c += float3(0.16, 0.25, 0.42) * (dawn * dawn * (0.5 + 0.5 * up));
    return c;
}

// The light that a lamp leaves in misty air between the eye and what is behind it.
float Halo(float3 lamp, float3 way, float far)
{
    float3 to = lamp - _WorldSpaceCameraPos;
    float along = dot(to, way), off = sqrt(max(dot(to, to) - along * along, 0.0025));
    return (atan((far - along) / off) + atan(along / off)) / off;
}

// rgb: what the air adds on the way to p, a: how much of what's there gets through.
float4 TakenAir(float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    float low = exp(-max(p.y, 0.0) * 0.45) * 0.6 + 0.4 * exp(-max(_WorldSpaceCameraPos.y, 0.0) * 0.35);
    float thick = 1.0 - exp(-max(far - 2.0, 0.0) * (0.0055 + 0.0115 * low));
    float3 air = TakenHeaven(normalize(float3(way.x, abs(way.y) * 0.3 + 0.02, way.z))) * 1.15;
    float3 lamps = _TakenShipLook.rgb * (_TakenShip.w * 0.016 * Halo(_TakenShip.xyz, way, far));
    [unroll] for (int i = 0; i < 2; i++) lamps += _TakenLampLook[i].rgb * (0.0065 * Halo(_TakenLamp[i].xyz, way, far));
    return float4(air * thick + lamps, 1.0 - thick);
}

struct Stuff { float3 color; float3 normal; float smooth; float metal; float open; float3 glow; float thin; float heat; };

float TakenGloss(float3 n, float3 v, float3 l, float rough)
{
    float3 h = normalize(v + l);
    float a = max(rough * rough, 0.004), a2 = a * a, nh = saturate(dot(n, h)), d = nh * nh * (a2 - 1.0) + 1.0, lh = saturate(dot(l, h));
    return min(a2 / (d * d * max(lh * lh, 0.1) * (rough * 4.0 + 2.0)) * 0.3183, 30.0);
}

// What one light sends on to the eye.
float3 Shone(Stuff s, float3 v, float3 l)
{
    float nl = dot(s.normal, l), rough = clamp(1.0 - s.smooth, 0.08, 1.0);
    float3 f0 = lerp(float3(0.04, 0.04, 0.04), s.color, s.metal);
    return s.color * ((1.0 - s.metal) * (saturate(nl) + s.thin * saturate(0.3 - nl * 0.7))) + f0 * (TakenGloss(s.normal, v, l, rough) * saturate(nl) * 2.4);
}

// Everything but the beam and the torch. shadow: 1 in the light of the moon.
float3 TakenLight(Stuff s, float3 p, float shadow)
{
    float3 v = normalize(_WorldSpaceCameraPos - p), n = s.normal;
    float nv = saturate(dot(n, v)), up = n.y * 0.5 + 0.5, dawn = _TakenSky.x, rough = 1.0 - s.smooth;
    float3 body = s.color * (1.0 - s.metal), f0 = lerp(float3(0.04, 0.04, 0.04), s.color, s.metal);

    // Under a roof there's next to no sky. Walls belong to the side they face.
    float2 plan = tex2Dlod(_TakenRoofs, float4((p.xz + n.xz * 0.55 + FARM) / (2.0 * FARM), 0, 0)).rg;
    float cover = plan.r * (1.0 - saturate(n.y * 3.0) * saturate((p.y - 2.75) * 4.0));
    float3 night = lerp(float3(0.034, 0.046, 0.064), float3(0.108, 0.158, 0.262), up * up);
    float3 day = lerp(float3(0.30, 0.22, 0.18), float3(0.42, 0.44, 0.62), up);
    float3 around = night + day * (dawn * dawn);
    around = lerp(around, float3(0.040, 0.044, 0.055) + day * (dawn * 0.10), cover * 0.94) * lerp(s.open, 1.0, 0.12);
    // Eyes made for the dark.
    around += float3(0.040, 0.105, 0.092) * (_TakenEyes.x * (0.45 + 0.55 * nv) * lerp(s.open, 1.0, 0.3));
    float3 c = body * around;

    c += Shone(s, v, _TakenMoon.xyz) * _TakenMoonLook.rgb * (shadow * smoothstep(0.0, 0.4, s.open));

    // Something to mirror.
    float3 r = reflect(-v, n), f = f0 + (max(1.0 - rough, f0) - f0) * pow(1.0 - nv, 5.0);
    float3 mirror = lerp(TakenHeaven(normalize(float3(r.x, max(r.y, 0.02), r.z))) * 2.2, float3(0.012, 0.014, 0.016), saturate(0.3 - r.y * 2.0));
    c += mirror * f * (lerp(0.25, 1.0, s.smooth) * s.open * s.open * (1.0 - 0.85 * cover));

    [loop] for (int i = 0; i < LAMPS; i++)
    {
        float4 lamp = _TakenLamp[i], room = _TakenLampRoom[i];
        float3 to = lamp.xyz - p;
        float far = dot(to, to), near = saturate(1.0 - far / max(lamp.w * lamp.w, 1e-4));
        if (near <= 0.0) continue;
        float2 in0 = smoothstep(room.xy - 0.08, room.xy + 0.10, p.xz), in1 = smoothstep(room.zw + 0.08, room.zw - 0.10, p.xz);
        float gets = in0.x * in0.y * in1.x * in1.y * (1.0 - _TakenLampLook[i].w * plan.g) * near * near / (1.0 + far * 0.55);
        if (gets <= 0.0) continue;
        c += Shone(s, v, to / sqrt(max(far, 1e-3))) * _TakenLampLook[i].rgb * (gets * lerp(0.35, 1.0, s.open)) + body * _TakenLampLook[i].rgb * (gets * 0.10 * s.open);
    }

    // The lamps all round the ship. Its own hull is lit by the paint, not by this.
    if (_TakenShip.w > 0.01)
    {
        float3 to = _TakenShip.xyz - p;
        float far = dot(to, to), wide = saturate(1.0 - far / 324.0);
        to /= sqrt(max(far, 1e-3));
        c += (body * (saturate(dot(n, to)) * 0.8 + 0.2) + f0 * (TakenGloss(n, v, to, max(rough, 0.25)) * saturate(dot(n, to)))) * _TakenShipLook.rgb * (_TakenShip.w * wide * wide * 2.4 / (1.0 + far * 0.10) * (1.0 - 0.96 * cover) * s.open);
    }
    if (_TakenFlash.w > 0.01)
    {
        float3 to = _TakenFlash.xyz - p;
        float far = dot(to, to);
        c += body * _TakenFlashLook.rgb * (_TakenFlash.w * saturate(dot(n, to / sqrt(max(far, 1e-3))) * 0.8 + 0.2) / (1.0 + far * 0.22));
    }
    return c + s.glow;
}

// How warm something is, 0 to 1, as seen from the ship: cold blue, violet, red, yellow, white.
float3 Thermal(float v)
{
    float3 c = lerp(float3(0.008, 0.010, 0.045), float3(0.055, 0.035, 0.24), saturate(v * 5.0));
    c = lerp(c, float3(0.42, 0.03, 0.34), saturate(v * 5.0 - 1.0));
    c = lerp(c, float3(1.5, 0.17, 0.05), saturate(v * 4.0 - 1.4));
    c = lerp(c, float3(2.6, 1.3, 0.12), saturate(v * 4.0 - 2.2));
    return lerp(c, float3(3.2, 3.0, 2.3), saturate(v * 5.0 - 4.0));
}

// Turns what a surface would look like into what this camera makes of it.
float3 TakenSeen(float3 c, Stuff s, float3 p)
{
    // The ring of a heat pulse runs over everything.
    if (_TakenPulse.w > 0.001)
    {
        float gap = length(p.xz - _TakenPulse.xy) - _TakenPulse.z, ring = exp(-gap * gap * 5.0) + 0.30 * exp(min(gap, 0.0) * 0.9) * step(gap, 0.0);
        c += float3(1.0, 0.26, 0.62) * (ring * _TakenPulse.w * (0.25 + 0.75 * saturate(s.normal.y * 0.5 + 0.6)));
    }
    if (_TakenEyes.y < 0.001) return c;
    float facing = saturate(dot(s.normal, normalize(_WorldSpaceCameraPos - p))), lum = dot(c, float3(0.3, 0.5, 0.2));
    float cold = 0.02 + 0.17 * saturate(lum * 1.6 / (0.25 + lum)) + 0.05 * facing + 0.10 * dot(s.color, float3(0.3, 0.4, 0.3)), hot = s.heat * (0.62 + 0.40 * facing);
    return lerp(c, Thermal(max(cold, hot)), _TakenEyes.y);
}

// Leaves move with the wind, and out of the way of whoever comes through. All in the world's metres.
float3 Swayed(float3 p)
{
    float t = _TakenMoon.w, high = saturate(p.y / 2.3);
    float gust = Noise(float3(p.xz * 0.11 - t * float2(0.50, 0.22), t * 0.1)), k = high * high * (0.05 + 0.22 * gust * gust);
    float3 off = float3(sin(t * 1.7 + p.x * 0.9 + p.z * 0.6) * 0.6 + gust, 0.0, sin(t * 1.3 + p.z * 1.1) * 0.5 + gust * 0.4) * k;
    if (p.y < 3.2)
        [unroll] for (int i = 0; i < 4; i++)
        {
            float2 to = p.xz - _TakenWalk[i].xy;
            float far = length(to), wide = max(_TakenWalk[i].z, 1e-3), near = saturate(1.0 - far / wide);
            near *= near;
            float2 push = to / max(far, 0.05) * (near * high * min(wide, 1.6) * 0.62);
            float shake = _TakenWalk[i].w * near * high;
            off += float3(push.x + sin(t * 23.0 + p.z * 5.0) * 0.07 * shake, -near * high * 0.28 * min(wide, 1.6), push.y + cos(t * 19.0 + p.x * 5.0) * 0.07 * shake);
        }
    return p + off;
}
#endif
