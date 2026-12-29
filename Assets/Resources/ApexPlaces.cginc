// What the light, the air and the sky are like at each of Apex Rush's circuits. Theme.cs names the keywords; without one it is the city.
#ifndef APEX_PLACES_INCLUDED
#define APEX_PLACES_INCLUDED

// ApexSunDir: where the sun or the moon is, the same as Theme.sun.  ApexSun: its light.
// ApexLeft, ApexRight: the neon along both barriers.                ApexNeonPower: how much of it.
// ApexLampLight: the street lamps.                                  ApexBeamPower: how much there is to see of headlights.
// ApexDown, ApexUp, ApexUpSun: light from below, from above, and from above on the sunny side.
// ApexMist: how much air there is, how much more near the ground, up to which height.
// ApexKerb: the coloured half of the kerbs.                         ApexTagLeft, ApexTagRight, ApexTagGlow: paint on the barriers.
// ApexSmokeDark, ApexSmokeLit: smoke, in and out of the light.      ApexExposure: how wide the camera's eye is open.
#if defined(APEX_HARBOUR) // midnight, a storm
static const float3 ApexSunDir = float3(0.42067, 0.62099, -0.66105), ApexSun = float3(0.16, 0.24, 0.34);
static const float3 ApexLeft = float3(1.0, 0.030, 0.020), ApexRight = float3(0.02, 1.0, 0.24), ApexLampLight = float3(0.90, 1.10, 1.25);
static const float3 ApexDown = float3(0.020, 0.028, 0.036), ApexUp = float3(0.050, 0.080, 0.105), ApexUpSun = float3(0.060, 0.092, 0.120), ApexMist = float3(0.00080, 0.0009, 70.0);
static const float3 ApexKerb = float3(0.62, 0.36, 0.02), ApexSmokeDark = float3(0.10, 0.13, 0.16), ApexSmokeLit = float3(0.16, 0.18, 0.22);
static const float ApexNeonPower = 1.1, ApexBeamPower = 1.3, ApexExposure = 1.15;
#elif defined(APEX_PASS) // the sun comes over the mountains
static const float3 ApexSunDir = float3(0.80029, 0.15006, 0.58021), ApexSun = float3(3.1, 1.30, 0.72);
static const float3 ApexLeft = float3(0.07, 0.48, 1.0), ApexRight = float3(1.0, 0.16, 0.012), ApexLampLight = float3(1.10, 0.682, 0.33);
static const float3 ApexDown = float3(0.075, 0.070, 0.120), ApexUp = float3(0.085, 0.130, 0.265), ApexUpSun = float3(0.240, 0.175, 0.245), ApexMist = float3(0.00058, 0.00030, 60.0);
static const float3 ApexKerb = float3(0.02, 0.20, 0.52), ApexSmokeDark = float3(0.20, 0.21, 0.34), ApexSmokeLit = float3(0.50, 0.30, 0.22);
static const float ApexNeonPower = 1.0, ApexBeamPower = 0.45, ApexExposure = 1.05;
#elif defined(APEX_MESA) // a hot afternoon
static const float3 ApexSunDir = float3(-0.62017, 0.40011, -0.67518), ApexSun = float3(4.3, 3.05, 1.85);
static const float3 ApexLeft = float3(0.0, 0.80, 0.70), ApexRight = float3(1.0, 0.030, 0.30), ApexLampLight = float3(0.0, 0.0, 0.0);
static const float3 ApexDown = float3(0.30, 0.19, 0.125), ApexUp = float3(0.34, 0.46, 0.68), ApexUpSun = float3(0.62, 0.56, 0.52), ApexMist = float3(0.00052, 0.00016, 60.0);
static const float3 ApexKerb = float3(0.60, 0.10, 0.02), ApexSmokeDark = float3(0.52, 0.46, 0.44), ApexSmokeLit = float3(1.10, 0.86, 0.62);
static const float ApexNeonPower = 1.5, ApexBeamPower = 0.12, ApexExposure = 0.56;
#elif defined(APEX_ORBIT) // first light round the edge of the Earth
static const float3 ApexSunDir = float3(0.49163, 0.06595, 0.86835), ApexSun = float3(3.4, 2.0, 1.15);
static const float3 ApexLeft = float3(0.16, 0.10, 1.0), ApexRight = float3(0.02, 1.0, 0.70), ApexLampLight = float3(1.20, 1.38, 1.50);
static const float3 ApexDown = float3(0.070, 0.090, 0.190), ApexUp = float3(0.075, 0.070, 0.135), ApexUpSun = float3(0.140, 0.100, 0.130), ApexMist = float3(0.0, 0.0, 60.0);
static const float3 ApexKerb = float3(0.62, 0.30, 0.01), ApexSmokeDark = float3(0.14, 0.15, 0.24), ApexSmokeLit = float3(0.42, 0.32, 0.26);
static const float ApexNeonPower = 1.1, ApexBeamPower = 0.8, ApexExposure = 1.12;
#else // the city at dusk
static const float3 ApexSunDir = float3(-0.6780, 0.2060, 0.7055), ApexSun = float3(3.6, 1.62, 0.62);
static const float3 ApexLeft = float3(0.03, 0.62, 1.0), ApexRight = float3(1.0, 0.045, 0.36), ApexLampLight = float3(1.0, 0.66, 0.36);
static const float3 ApexDown = float3(0.050, 0.036, 0.070), ApexUp = float3(0.13, 0.085, 0.21), ApexUpSun = float3(0.42, 0.17, 0.15), ApexMist = float3(0.00125, 0.0011, 60.0);
static const float3 ApexKerb = float3(0.55, 0.020, 0.030), ApexSmokeDark = float3(0.17, 0.12, 0.21), ApexSmokeLit = float3(0.55, 0.26, 0.12);
static const float ApexNeonPower = 1.0, ApexBeamPower = 1.0, ApexExposure = 1.0;
#endif

#ifdef APEX_COUNTRY
static const float3 ApexTagLeft = ApexLeft * 0.42 + 0.02, ApexTagRight = ApexRight * 0.42 + 0.02;
static const float3 ApexUnder = ApexDown * 0.5; // what a car's flanks see of the road
static const float ApexTagGlow = 0.30;
#else
static const float3 ApexTagLeft = float3(0.01, 0.16, 0.42), ApexTagRight = float3(0.50, 0.02, 0.10);
static const float3 ApexUnder = float3(0.020, 0.016, 0.026);
static const float ApexTagGlow = 0.22;
#endif

/// How much a direction points the way of another one, going by the compass only. 0 to 1.
float ApexHeading(float3 d, float2 way) { return saturate(dot(normalize(d.xz + 0.00001), normalize(way)) * 0.5 + 0.5); }

/// The clear sky in a direction, without clouds, stars or the sun's disc.
float3 ApexSky(float3 d)
{
    float up = saturate(d.y), side = saturate(dot(d, ApexSunDir) * 0.5 + 0.5);
    float s2 = side * side, s4 = s2 * s2;
#if defined(APEX_HARBOUR)
    // A town's lamps under low cloud on one side, the open sea on the other.
    float town = ApexHeading(d, float2(0.75, 0.66));
    town *= town;
    float3 c = lerp(lerp(float3(0.030, 0.052, 0.068), float3(0.150, 0.050, 0.128), town * town), float3(0.018, 0.034, 0.048), smoothstep(0.0, 0.34, up));
    c = lerp(c, float3(0.010, 0.017, 0.025), smoothstep(0.25, 1.0, up));
    return lerp(c, float3(0.010, 0.016, 0.022), smoothstep(0.01, -0.2, d.y));
#elif defined(APEX_PASS)
    float dawn = ApexHeading(d, ApexSunDir.xz);
    float3 low = lerp(float3(0.46, 0.30, 0.50), float3(1.60, 0.66, 0.34), dawn * dawn * dawn), mid = lerp(float3(0.15, 0.19, 0.46), float3(0.78, 0.40, 0.48), dawn * dawn);
    float3 c = lerp(lerp(float3(0.17, 0.22, 0.42), low, smoothstep(0.0, 0.07, up)), mid, smoothstep(0.03, 0.24, up)); // the Earth's own shadow, low in the west
    c = lerp(low, c, 1.0 - dawn * dawn * smoothstep(0.10, 0.0, up));
    c = lerp(c, float3(0.045, 0.095, 0.300), smoothstep(0.12, 0.80, up));
    c += float3(1.0, 0.50, 0.24) * (pow(side, 22.0) * 0.40 + pow(side, 160.0) * 1.3);
    return lerp(c, float3(0.12, 0.13, 0.22), smoothstep(0.01, -0.25, d.y));
#elif defined(APEX_MESA)
    float3 low = lerp(float3(0.74, 0.66, 0.62), float3(1.75, 1.22, 0.78), s4), high = lerp(float3(0.090, 0.215, 0.58), float3(0.24, 0.36, 0.66), s2);
    float3 c = lerp(low, high, pow(smoothstep(-0.03, 0.62, up), 0.62));
    c += float3(1.0, 0.72, 0.42) * (pow(side, 24.0) * 0.40 + pow(side, 220.0) * 1.6);
    return lerp(c, float3(0.50, 0.30, 0.20), smoothstep(0.0, -0.2, d.y));
#elif defined(APEX_ORBIT)
    return float3(0.0035, 0.0045, 0.009) + float3(1.0, 0.9, 0.75) * pow(side, 900.0) * 0.6;
#else
    float3 low = lerp(float3(0.17, 0.075, 0.26), float3(1.15, 0.36, 0.12), s4);
    float3 mid = lerp(float3(0.045, 0.036, 0.15), float3(0.42, 0.11, 0.20), s2);
    float3 c = lerp(low, mid, smoothstep(0.0, 0.24, up));
    c = lerp(c, float3(0.012, 0.018, 0.075), smoothstep(0.08, 0.7, up));
    c += float3(1.0, 0.42, 0.14) * (pow(side, 26.0) * 0.55 + pow(side, 180.0) * 1.4);
    return lerp(c, float3(0.030, 0.022, 0.050), smoothstep(0.01, -0.22, d.y));
#endif
}

#ifdef APEX_ORBIT
/// The noise laid round the Earth from three sides. m: where on it, w: how much of each side.
float4 ApexGlobe(float3 m, float3 w, float size, float2 off)
{
    return tex2Dlod(_ApexNoise, float4(m.yz * size + off, 0.0, 0.0)) * w.x + tex2Dlod(_ApexNoise, float4(m.zx * size + off, 0.0, 0.0)) * w.y + tex2Dlod(_ApexNoise, float4(m.xy * size + off, 0.0, 0.0)) * w.z;
}

/// The Earth, which fills the sky below. Its light, and how solid it is in a. `fine`: with land and clouds on it, for the sky itself.
float4 ApexEarth(float3 d, bool fine)
{
    const float3 middle = float3(-0.29997, -0.77493, 0.55595); // which way it is, one Earth's distance off
    const float radius = 0.905;
    float b = dot(d, middle), h = b * b - (1.0 - radius * radius), limb = sqrt(max(1.0 - b * b, 0.0)) - radius; // how far the ray passes by its edge
    float lit = saturate(dot(normalize(d * b - middle), ApexSunDir) * 1.6 + 0.55), before = step(0.0, b);
    float3 air = float3(0.096, 0.264, 0.6) * exp(-abs(limb) * 62.0) * before * (0.06 + 1.25 * lit) + float3(0.54, 0.72, 0.9) * exp(-abs(limb) * 260.0) * before * lit;
    if (h < 0.0 || b < 0.0) return float4(air, 0.0);
    float3 n = normalize(d * (b - sqrt(h)) - middle);
    float day = smoothstep(-0.10, 0.22, dot(n, ApexSunDir)), edge = 1.0 - saturate(dot(n, -d));
    float3 c = float3(0.10, 0.14, 0.22) * day;
    if (fine)
    {
        // Its own axes, so that the map isn't seen from the pole.
        float3 m = float3(dot(n, float3(0.8, 0.0, 0.6)), dot(n, float3(-0.36, 0.8, 0.48)), dot(n, float3(-0.48, -0.6, 0.64))), w = m * m;
        w *= w;
        w /= w.x + w.y + w.z;
        float land = ApexGlobe(m, w, 0.42, 0.13).b * 0.62 + ApexGlobe(m, w, 1.3, 0.51).b * 0.26 + ApexGlobe(m, w, 2.3, 0.3).g * 0.12, shore = smoothstep(0.515, 0.535, land);
        float cloudy = ApexGlobe(m, w, 0.62, 0.77 + _ApexTime * 0.0004).b * 0.42 + ApexGlobe(m, w, 1.9, 0.2).b * 0.32 + ApexGlobe(m, w, 2.9, 0.6).g * 0.26, cloud = smoothstep(0.50, 0.72, cloudy + 0.05 * sin(m.y * 14.0));
        float dry = ApexGlobe(m, w, 0.9, 0.35).b;
        float3 ground = lerp(float3(0.004, 0.022, 0.075), lerp(float3(0.030, 0.075, 0.022), float3(0.24, 0.155, 0.070), smoothstep(0.42, 0.60, dry)), shore);
        c = ground * 2.0 * day + (1.0 - shore) * float3(1.0, 0.85, 0.6) * pow(saturate(dot(n, normalize(ApexSunDir - d))), 90.0) * 1.6 * day;
        c = lerp(c, float3(0.72, 0.75, 0.80) * (0.02 + day) * (0.65 + 0.35 * cloudy), cloud * 0.92);
        float town = smoothstep(0.56, 0.90, ApexGlobe(m, w, 23.0, 0.1).r) * smoothstep(0.52, 0.66, ApexGlobe(m, w, 5.3, 0.8).g) * 1.6 * shore * (1.0 - cloud * 0.8);
        c += float3(1.0, 0.50, 0.16) * town * (1.0 - day) * 0.75;
    }
    c = lerp(c, float3(0.12, 0.32, 0.80) * (0.012 + day), edge * edge * edge * 0.80);
    return float4(c + air * 0.25, 1.0);
}
#endif

/// What a shiny thing sees around it: the sky, with whatever stands on the horizon cutting into the bottom of it.
float3 ApexAround(float3 d, float blur)
{
    float3 c = ApexSky(d);
#if defined(APEX_HARBOUR)
    float lights = step(0.80, ApexHash(floor(float2(atan2(d.x, d.z) * 36.0, d.y * 40.0)))) * saturate(1.0 - blur * 4.0);
    return lerp(c, float3(0.020, 0.028, 0.034) + float3(0.9, 0.8, 0.6) * lights * 0.35 * step(0.0, d.y), smoothstep(0.17 + blur * 0.2, 0.05 - blur * 0.2, d.y));
#elif defined(APEX_PASS)
    return lerp(c, float3(0.10, 0.165, 0.28), smoothstep(0.16 + 0.1 * ApexValue(float2(atan2(d.x, d.z) * 3.0, 1.0)) + blur * 0.2, 0.06 - blur * 0.2, d.y));
#elif defined(APEX_MESA)
    return lerp(c, float3(0.62, 0.30, 0.16), smoothstep(0.10 + blur * 0.2, -blur * 0.2, d.y) * 0.9);
#elif defined(APEX_ORBIT)
    float4 earth = ApexEarth(d, false);
    return c * (1.0 - earth.a) + earth.rgb;
#else
    float around = atan2(d.x, d.z) * 12.0, cell = floor(around);
    float roof = 0.05 + 0.16 * ApexHash(float2(cell, 3.0)) * ApexHash(float2(cell, 9.0));
    float city = smoothstep(roof + 0.02 + blur * 0.2, roof - blur * 0.2, d.y);
    float lights = step(0.62, ApexHash(floor(float2(around * 6.0, d.y * 90.0)))) * saturate(1.0 - blur * 4.0) * 0.5 + 0.12;
    return lerp(c, float3(0.028, 0.024, 0.045) + float3(0.30, 0.19, 0.12) * lights * step(-0.01, d.y), city);
#endif
}

#endif
