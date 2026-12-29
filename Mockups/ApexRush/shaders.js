// The game's own shaders for Apex Rush (Assets/Resources/Apex*.shader), moved over to WebGL, with what each place changes about them.
'use strict';

const THEMES = {
  city: {
    kind: 0, name: 'Neon City', sun: [-0.6780, 0.2060, 0.7055], sunLight: [3.6, 1.62, 0.62],
    left: [0.03, 0.62, 1.0], right: [1.0, 0.045, 0.36], lamp: [1.0, 0.66, 0.36], lamps: 1, neon: 1,
    down: [0.050, 0.036, 0.070], up: [0.13, 0.085, 0.21], upSun: [0.42, 0.17, 0.15],
    haze: [0.00125, 0.0011, 60], beam: 1, exposure: 1, kerb: [0.55, 0.020, 0.030],
    post: { bloom: 0.55, threshold: 0.92, vignette: 0.28, saturation: 1.08, contrast: 0.14, shafts: 0.35, dark: [1, 1, 1], light: [1, 1, 1] },
  },
  harbour: {
    kind: 1, name: 'Breakwater', sun: [0.42, 0.62, -0.66], sunLight: [0.16, 0.24, 0.34],
    left: [1.0, 0.030, 0.020], right: [0.02, 1.0, 0.24], lamp: [0.72, 0.88, 1.0], lamps: 1.25, neon: 1.1,
    down: [0.020, 0.028, 0.036], up: [0.050, 0.080, 0.105], upSun: [0.060, 0.092, 0.120],
    haze: [0.00080, 0.0009, 70], beam: 1.3, exposure: 1.15, kerb: [0.62, 0.36, 0.02],
    post: { bloom: 0.80, threshold: 0.84, vignette: 0.30, saturation: 1.12, contrast: 0.18, shafts: 0, dark: [0.94, 1.0, 1.05], light: [1.02, 1.0, 0.98] },
    weather: { kind: 0, count: 9000, size: 0.010, light: [0.30, 0.38, 0.46], fall: [2.5, -26, 1.5] },
  },
  pass: {
    kind: 2, name: 'Switchback', sun: [0.80, 0.150, 0.58], sunLight: [3.1, 1.30, 0.72],
    left: [0.07, 0.48, 1.0], right: [1.0, 0.16, 0.012], lamp: [1.0, 0.62, 0.30], lamps: 1.1, neon: 1,
    down: [0.075, 0.070, 0.120], up: [0.085, 0.130, 0.265], upSun: [0.240, 0.175, 0.245],
    haze: [0.00058, 0.00030, 60], beam: 0.45, exposure: 1.05, kerb: [0.02, 0.20, 0.52],
    post: { bloom: 0.70, threshold: 0.90, vignette: 0.28, saturation: 1.10, contrast: 0.16, shafts: 0, dark: [0.97, 1, 1.05], light: [1.02, 1, 0.98] },
    weather: { kind: 1, count: 2600, size: 0.022, light: [0.75, 0.85, 1.0], fall: [3.5, -2.6, 1.0] },
  },
  mesa: {
    kind: 3, name: 'Red Mesa', sun: [-0.62, 0.40, -0.675], sunLight: [4.3, 3.05, 1.85],
    left: [0.0, 0.80, 0.70], right: [1.0, 0.030, 0.30], lamp: [1, 0.8, 0.6], lamps: 0, neon: 1.5,
    down: [0.30, 0.19, 0.125], up: [0.34, 0.46, 0.68], upSun: [0.62, 0.56, 0.52],
    haze: [0.00052, 0.00016, 60], beam: 0.12, exposure: 0.56, kerb: [0.60, 0.10, 0.02],
    post: { bloom: 0.42, threshold: 0.94, vignette: 0.24, saturation: 1.18, contrast: 0.22, shafts: 0.16, dark: [1.02, 0.99, 1.0], light: [1.03, 1.0, 0.96] },
    weather: { kind: 2, count: 260, size: 0.02, light: [1.0, 0.75, 0.5], fall: [6, 0.2, 3] },
  },
  orbit: {
    kind: 4, name: 'High Orbit', sun: [0.492, 0.066, 0.869], sunLight: [3.4, 2.0, 1.15],
    left: [0.16, 0.10, 1.0], right: [0.02, 1.0, 0.70], lamp: [0.80, 0.92, 1.0], lamps: 1.5, neon: 1.1,
    down: [0.070, 0.090, 0.190], up: [0.075, 0.070, 0.135], upSun: [0.140, 0.100, 0.130],
    haze: [0, 0, 60], beam: 0.8, exposure: 1.12, kerb: [0.62, 0.30, 0.01],
    post: { bloom: 0.78, threshold: 0.86, vignette: 0.26, saturation: 1.14, contrast: 0.20, shafts: 0, dark: [0.97, 0.99, 1.06], light: [1, 1, 1] },
  },
};

const f1 = v => { const s = String(v); return /[.e]/.test(s) ? s : s + '.0'; };
const v3 = v => `vec3(${v.map(f1).join(', ')})`;
const unit = v => { const l = Math.hypot(...v); return v.map(x => x / l); };

const ART = t => `
#define saturate(x) clamp(x, 0.0, 1.0)
#define THEME ${t.kind}
uniform float uTime;
uniform vec3 uEye;
uniform sampler2D uNoise;
uniform vec4 uCar[8], uCarWay[8], uCarGlow[8];
uniform vec4 uLampAt[20];
uniform vec3 uLampColor[20];
const vec3 SunDir = ${v3(unit(t.sun))}, Sun = ${v3(t.sunLight)}, Left = ${v3(t.left)}, Right = ${v3(t.right)}, LampLight = ${v3(t.lamp)} * ${f1(t.lamps)};
const vec3 AmbDown = ${v3(t.down)}, AmbUp = ${v3(t.up)}, AmbUpSun = ${v3(t.upSun)}, Kerb = ${v3(t.kerb)};
const float LampGap = 42.0, LampFirst = 20.0, LampHigh = 7.7, NeonPower = ${f1(t.neon)}, Exposure = ${f1(t.exposure)}, BeamPower = ${f1(t.beam)};

float Hash(vec2 p) { vec3 q = fract(vec3(p.x, p.y, p.x) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
vec2 Hash2(vec2 p) { vec3 q = fract(vec3(p.x, p.y, p.x) * vec3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return fract((q.xx + q.yz) * q.zy); }
float Value(vec2 p) { vec2 i = floor(p), f = p - i; f = f * f * (3.0 - 2.0 * f); return mix(mix(Hash(i), Hash(i + vec2(1, 0)), f.x), mix(Hash(i + vec2(0, 1)), Hash(i + vec2(1, 1)), f.x), f.y); }
float Band(float x, float a, float b, float soft) { return saturate((x - a) / soft + 0.5) * saturate((b - x) / soft + 0.5); }
vec3 Linear(vec3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float Grey(vec3 c) { return dot(c, vec3(0.3, 0.59, 0.11)); }
vec3 Out(vec3 light)
{
    light *= Exposure;
    float peak = max(light.r, max(light.g, light.b));
    vec3 c = saturate(light * (2.51 * light + 0.03) / (light * (2.43 * light + 0.59) + 0.14));
    c *= 1.0 + saturate((peak - 1.6) * 0.12) * 1.4;
    return pow(max(c, 0.0), vec3(0.4545));
}

// The clear sky in a direction, without clouds, stars or the sun's disc.
vec3 Sky(vec3 d)
{
    float up = saturate(d.y), side = saturate(dot(d, SunDir) * 0.5 + 0.5), s2 = side * side, s4 = s2 * s2;
#if THEME == 0
    vec3 low = mix(vec3(0.17, 0.075, 0.26), vec3(1.15, 0.36, 0.12), s4), mid = mix(vec3(0.045, 0.036, 0.15), vec3(0.42, 0.11, 0.20), s2);
    vec3 c = mix(low, mid, smoothstep(0.0, 0.24, up));
    c = mix(c, vec3(0.012, 0.018, 0.075), smoothstep(0.08, 0.7, up));
    c += vec3(1.0, 0.42, 0.14) * (pow(side, 26.0) * 0.55 + pow(side, 180.0) * 1.4);
    return mix(c, vec3(0.030, 0.022, 0.050), smoothstep(0.01, -0.22, d.y));
#elif THEME == 1
    // The town's lamps under low cloud on one side, the open sea on the other.
    float town = saturate(dot(normalize(vec3(d.x, 0.0, d.z) + 1e-5), normalize(vec3(0.75, 0.0, 0.66))) * 0.5 + 0.5);
    vec3 c = mix(mix(vec3(0.030, 0.052, 0.068), vec3(0.150, 0.050, 0.128), pow(town, 4.0)), vec3(0.018, 0.034, 0.048), smoothstep(0.0, 0.34, up));
    c = mix(c, vec3(0.010, 0.017, 0.025), smoothstep(0.25, 1.0, up));
    return mix(c, vec3(0.010, 0.016, 0.022), smoothstep(0.01, -0.2, d.y));
#elif THEME == 2
    float dawn = saturate(dot(normalize(vec3(d.x, 0.0, d.z) + 1e-5), normalize(vec3(SunDir.x, 0.0, SunDir.z))) * 0.5 + 0.5);
    vec3 low = mix(vec3(0.46, 0.30, 0.50), vec3(1.60, 0.66, 0.34), pow(dawn, 3.0)), mid = mix(vec3(0.15, 0.19, 0.46), vec3(0.78, 0.40, 0.48), dawn * dawn);
    vec3 c = mix(mix(vec3(0.17, 0.22, 0.42), low, smoothstep(0.0, 0.07, up)), mid, smoothstep(0.03, 0.24, up)); // the Earth's own shadow, low in the west
    c = mix(low, c, 1.0 - dawn * dawn * smoothstep(0.10, 0.0, up));
    c = mix(c, vec3(0.045, 0.095, 0.300), smoothstep(0.12, 0.80, up));
    c += vec3(1.0, 0.50, 0.24) * (pow(side, 22.0) * 0.40 + pow(side, 160.0) * 1.3);
    return mix(c, vec3(0.12, 0.13, 0.22), smoothstep(0.01, -0.25, d.y));
#elif THEME == 3
    vec3 low = mix(vec3(0.74, 0.66, 0.62), vec3(1.75, 1.22, 0.78), s4), high = mix(vec3(0.090, 0.215, 0.58), vec3(0.24, 0.36, 0.66), s2);
    vec3 c = mix(low, high, pow(smoothstep(-0.03, 0.62, up), 0.62));
    c += vec3(1.0, 0.72, 0.42) * (pow(side, 24.0) * 0.40 + pow(side, 220.0) * 1.6);
    return mix(c, vec3(0.50, 0.30, 0.20), smoothstep(0.0, -0.2, d.y));
#else
    return vec3(0.0035, 0.0045, 0.009) + vec3(1.0, 0.9, 0.75) * pow(side, 900.0) * 0.6;
#endif
}

#if THEME == 4
const vec3 EarthAt = vec3(-0.30, -0.775, 0.556);
const float EarthR = 0.905;
/// The Earth fills the sky below. Returns its light, and how solid it is in a.
vec4 Earth(vec3 d)
{
    vec3 c = normalize(EarthAt);
    float b = dot(d, c), h = b * b - (1.0 - EarthR * EarthR), miss = sqrt(max(1.0 - b * b, 0.0)); // how far from its middle the ray passes, 1 at R
    float limb = miss - EarthR;
    vec3 rimN = normalize(d * b - c);
    float day0 = saturate(dot(rimN, SunDir) * 1.6 + 0.55);
    vec3 air = 0.6 * vec3(0.16, 0.44, 1.0) * exp(-abs(limb) * 62.0) * step(0.0, b) * (0.06 + 1.25 * day0) + vec3(0.6, 0.8, 1.0) * exp(-abs(limb) * 260.0) * step(0.0, b) * day0 * 0.9;
    if (h < 0.0 || b < 0.0) return vec4(air, 0.0);
    vec3 n = normalize(d * (b - sqrt(h)) - c);
    float day = smoothstep(-0.10, 0.22, dot(n, SunDir)), edge = 1.0 - saturate(dot(n, -d));
    // Its own axes, so the map isn't seen from the pole.
    vec3 m = vec3(dot(n, vec3(0.8, 0.0, 0.6)), dot(n, vec3(-0.36, 0.8, 0.48)), dot(n, vec3(-0.48, -0.6, 0.64)));
    vec3 w = pow(abs(m), vec3(4.0)); w /= w.x + w.y + w.z;
#define TRI(ch, k, o) (textureLod(uNoise, m.yz * k + o, 0.0).ch * w.x + textureLod(uNoise, m.zx * k + o, 0.0).ch * w.y + textureLod(uNoise, m.xy * k + o, 0.0).ch * w.z)
    float land = TRI(b, 0.42, 0.13) * 0.62 + TRI(b, 1.3, 0.51) * 0.26 + TRI(g, 2.3, 0.3) * 0.12, shore = smoothstep(0.515, 0.535, land);
    float cloudy = TRI(b, 0.62, 0.77 + uTime * 0.0004) * 0.42 + TRI(b, 1.9, 0.2) * 0.32 + TRI(g, 2.9, 0.6) * 0.26, cloud = smoothstep(0.50, 0.72, cloudy + 0.05 * sin(m.y * 14.0));
    float dry = TRI(b, 0.9, 0.35);
    vec3 ground = mix(vec3(0.004, 0.022, 0.075), mix(vec3(0.030, 0.075, 0.022), vec3(0.24, 0.155, 0.070), smoothstep(0.42, 0.60, dry)), shore);
    vec3 half1 = normalize(SunDir - d);
    vec3 c2 = ground * 2.0 * day + (1.0 - shore) * vec3(1.0, 0.85, 0.6) * pow(saturate(dot(n, half1)), 90.0) * 1.6 * day;
    c2 = mix(c2, vec3(0.72, 0.75, 0.80) * (0.02 + day) * (0.65 + 0.35 * cloudy), cloud * 0.92);
    float town = smoothstep(0.56, 0.90, TRI(r, 23.0, 0.1)) * smoothstep(0.52, 0.66, TRI(g, 5.3, 0.8)) * 1.6 * shore * (1.0 - cloud * 0.8);
    c2 += vec3(1.0, 0.50, 0.16) * town * (1.0 - day) * 0.75;
    c2 = mix(c2, vec3(0.12, 0.32, 0.80) * (0.012 + 1.0 * day), pow(edge, 3.0) * 0.80);
    return vec4(c2 + air * 0.25, 1.0);
}
#endif

/// What a shiny thing sees around it.
vec3 Around(vec3 d, float blur)
{
    vec3 c = Sky(d);
#if THEME == 0
    float around = atan(d.x, d.z) * 12.0, cell = floor(around), roof = 0.05 + 0.16 * Hash(vec2(cell, 3.0)) * Hash(vec2(cell, 9.0));
    float city = smoothstep(roof + 0.02 + blur * 0.2, roof - blur * 0.2, d.y), lights = step(0.62, Hash(floor(vec2(around * 6.0, d.y * 90.0)))) * saturate(1.0 - blur * 4.0) * 0.5 + 0.12;
    return mix(c, vec3(0.028, 0.024, 0.045) + vec3(0.30, 0.19, 0.12) * lights * step(-0.01, d.y), city);
#elif THEME == 1
    float around = atan(d.x, d.z) * 9.0, lights = step(0.80, Hash(floor(vec2(around * 4.0, d.y * 40.0)))) * saturate(1.0 - blur * 4.0);
    return mix(c, vec3(0.020, 0.028, 0.034) + vec3(0.9, 0.8, 0.6) * lights * 0.35 * step(0.0, d.y), smoothstep(0.17 + blur * 0.2, 0.05 - blur * 0.2, d.y));
#elif THEME == 2
    return mix(c, vec3(0.10, 0.165, 0.28), smoothstep(0.16 + 0.1 * Value(vec2(atan(d.x, d.z) * 3.0, 1.0)) + blur * 0.2, 0.06 - blur * 0.2, d.y));
#elif THEME == 3
    return mix(c, vec3(0.62, 0.30, 0.16), smoothstep(0.10 + blur * 0.2, 0.0 - blur * 0.2, d.y) * 0.9);
#else
    vec4 e = Earth(d);
    return mix(c + e.rgb, e.rgb, e.a);
#endif
}

vec3 Haze(vec3 c, vec3 p)
{
    vec3 d = p - uEye;
    float far = length(d);
    d /= max(far, 0.001);
    vec3 air = Sky(normalize(vec3(d.x, max(d.y, 0.0) * 0.6 + 0.015, d.z)));
    float away = far * ${f1(t.haze[0])}, low = saturate(1.0 - p.y / ${f1(t.haze[2])});
    return mix(air * 0.92, c, exp(-away * away - far * ${f1(t.haze[1])} * low * low));
}

struct Matter { vec3 albedo; vec3 normal; float rough; float metal; float open; vec3 glow; };

float Gloss(vec3 n, vec3 v, vec3 l, float rough)
{
    vec3 h = normalize(v + l);
    float a = max(rough * rough, 0.002), a2 = a * a, nh = saturate(dot(n, h)), d = nh * nh * (a2 - 1.0) + 1.0, lh = saturate(dot(l, h));
    return min(a2 / (d * d * max(lh * lh, 0.1) * (rough * 4.0 + 2.0)) * 0.3183, 60.0);
}

vec3 CarLight(vec3 p, vec3 n, out float under)
{
    vec3 sum = vec3(0.0);
    under = 1.0;
    for (int i = 0; i < 8; i++)
    {
        vec3 d = p - uCar[i].xyz, f = uCarWay[i].xyz;
        float far = dot(d, d);
        if (far > 4900.0) continue;
        float ahead = dot(d, f);
        vec3 off = d - f * ahead;
        float rise = off.y, wide = length(off.xz);
        float reach = max(ahead - 2.2, 0.0), lobe = (wide - 0.5) / (0.45 + reach * 0.16);
        float beam = exp(-lobe * lobe) * saturate(reach * 0.5) / (1.0 + reach * reach * 0.0032) * saturate(1.0 - far / 4900.0);
        beam *= exp(-max(rise - 1.0, 0.0) * 0.9);
        sum += vec3(0.95, 0.92, 0.80) * beam * 0.55 * saturate(0.35 - dot(n, f) * 0.65);
        vec3 t = d + f * 2.6;
        float back = dot(t, t);
        sum += (vec3(1.0, 0.03, 0.02) * uCarWay[i].w * 0.5 + vec3(0.25, 0.5, 1.0) * uCar[i].w * 1.1) / (1.0 + back * 0.55) * step(ahead, 1.0);
        vec2 out2 = max(vec2(wide - 0.75, abs(ahead) - 2.0), 0.0);
        float near = dot(out2, out2), height = max(uCarGlow[i].w, 0.0);
        sum += uCarGlow[i].rgb * exp(-near * 1.1 - height * 0.8) * saturate(1.2 - rise) * 0.75;
        under *= 1.0 - 0.86 * exp(-near * 3.5) * saturate(1.0 - height * 0.7) * step(rise, 0.6);
    }
    return sum;
}

/// Floodlights, windows and whatever else shines on what is around it.
vec3 Floods(vec3 p, vec3 n)
{
    vec3 sum = vec3(0.0);
    for (int i = 0; i < 20; i++)
    {
        vec3 d = uLampAt[i].xyz - p;
        float far = dot(d, d), fade = saturate(1.0 - far / max(uLampAt[i].w * uLampAt[i].w, 0.01));
        sum += uLampColor[i] * fade * fade * saturate(dot(n, d) / sqrt(far + 0.01) * 0.7 + 0.3);
    }
    return sum;
}

float ToLamp(float s) { float gap = s - LampFirst; return gap - floor(gap / LampGap + 0.5) * LampGap; }

vec3 Lamps(vec3 at, vec3 n, float reach, float cover)
{
    float gap = ToLamp(at.z);
    vec3 sum = vec3(0.0);
    for (int i = 0; i < 2; i++)
    {
        vec3 d = vec3((i == 0 ? 0.5 - reach : reach - 0.5) - at.x, LampHigh - at.y, -gap);
        float far = dot(d, d);
        d *= inversesqrt(far);
        sum += saturate(dot(n, d)) * saturate(d.y) * 26.0 / (far + 5.0);
    }
    float ring = abs(fract(at.z / 14.0) - 0.5) * 2.0;
    return mix(LampLight * sum, vec3(0.45, 0.72, 1.0) * (0.10 + 0.42 * ring * ring) * (n.y * 0.4 + 0.6), cover);
}

vec3 LampGloss(vec3 at, vec3 r, float rough, float reach, float cover)
{
    if (r.y < 0.01) return vec3(0.0);
    float t = (mix(LampHigh, 6.0, cover) - at.y) / r.y;
    vec2 hit = vec2(at.x + r.x * t, at.z + r.z * t);
    float wide = 0.5 + rough * t * 0.16, deep = 0.22 + rough * t * (0.35 + 0.8 * (1.0 - r.y));
    float dx = (abs(hit.x) - reach + 0.5) / wide, dz = ToLamp(hit.y) / deep;
    vec3 lamps = LampLight * exp(-dx * dx - dz * dz) * 1.6 / (wide * deep + 0.06);
    float ring = (abs(fract(hit.y / 14.0) - 0.5) * 14.0 - 7.0) / deep;
    vec3 tubes = vec3(0.55, 0.85, 1.0) * exp(-ring * ring) * 1.6 / (deep + 0.2);
    return min(mix(lamps, tubes, cover), vec3(14.0));
}

vec3 NeonGloss(float left, float right, float y, vec3 r, float rough)
{
    float t = (r.x > 0.0 ? right : left) / max(abs(r.x), 0.02), h = y + r.y * t - 1.08, soft = 0.09 + rough * t * 0.22;
    float glow = exp(-h * h / (soft * soft)) * 0.24 / (soft + 0.03) * saturate(1.0 - t / 140.0);
    return (r.x > 0.0 ? Right : Left) * min(glow, 2.2) * NeonPower;
}

vec3 Neon(float left, float right, float y)
{
    vec2 d = vec2(left, right) + 0.42;
    d = d * d + (y - 1.08) * (y - 1.08);
    return (Left * 0.75 / (d.x + 0.55) + Right * 0.75 / (d.y + 0.55)) * NeonPower;
}

vec3 Lit(Matter m, vec3 v, float shadow, vec3 extra)
{
    vec3 n = m.normal;
    float nv = max(dot(n, v), 0.02), nl = saturate(dot(n, SunDir));
    vec3 f0 = mix(vec3(0.04), m.albedo, m.metal), body = m.albedo * (1.0 - m.metal);
    float up = n.y * 0.5 + 0.5, towards = saturate(dot(n, SunDir) * 0.5 + 0.5);
    vec3 sky = mix(AmbDown, mix(AmbUp, AmbUpSun, towards * towards), up) * m.open;
    vec3 light = body * (sky + extra + Sun * shadow * nl);
    light += Sun * shadow * nl * f0 * Gloss(n, v, SunDir, m.rough);
    vec3 r = reflect(-v, n);
    vec3 edge = f0 + (max(vec3(1.0 - m.rough), f0) - f0) * pow(1.0 - nv, 5.0);
    light += (Around(normalize(mix(r, n, m.rough * m.rough * 0.7)), m.rough) * m.open + extra * 0.25) * edge * mix(0.4, 1.0, 1.0 - m.rough);
    return light + m.glow;
}
`;

const HEAD = `#version 300 es
precision highp float;
precision highp int;
precision highp sampler2DShadow;
`;

const VERT = HEAD + `
layout(location = 0) in vec3 aPos;
layout(location = 1) in vec3 aNormal;
layout(location = 2) in vec4 aColor;
layout(location = 3) in vec4 aA;
layout(location = 4) in vec4 aB;
layout(location = 5) in vec4 aC;
uniform mat4 uView, uModel;
out vec3 world, normal, own, middle;
out vec4 color, A, B, C;
void main()
{
    world = (uModel * vec4(aPos, 1.0)).xyz;
    normal = mat3(uModel) * aNormal;
    own = aPos;
    middle = world - uModel[3].xyz;
    color = aColor; A = aA; B = aB; C = aC;
    gl_Position = uView * vec4(world, 1.0);
}`;

const FRAG = t => HEAD + ART(t) + `
in vec3 world, normal, own, middle;
in vec4 color, A, B, C;
out vec4 result;
uniform highp sampler2DShadow uShadow;
uniform mat4 uSunView;
uniform float uClip, uGrain;
float Shadow(vec3 n)
{
    vec4 q = uSunView * vec4(world + (n * 1.0 + SunDir * 0.5) * uGrain, 1.0);
    vec3 p = q.xyz * 0.5 + 0.5;
    if (p.x < 0.002 || p.y < 0.002 || p.x > 0.998 || p.y > 0.998 || p.z > 1.0) return 1.0;
    float sum = 0.0;
    const float e = 1.0 / 4096.0;
    for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) sum += texture(uShadow, vec3(p.xy + vec2(i, j) * e * 1.2, p.z - 0.00003));
    vec2 rim = abs(p.xy - 0.5) * 2.0;
    return mix(sum / 9.0, 1.0, smoothstep(0.85, 1.0, max(rim.x, rim.y)));
}
#define CLIP if (world.y < uClip) discard;
`;

const ROAD = `
void main()
{
    CLIP
    vec3 n = normalize(normal), f = normalize(C.xyz), r = normalize(cross(n, f));
    f = cross(r, n);
    float shadow = Shadow(n);
    float x = A.x, s = A.y, left = A.z, right = A.w, side = B.x, cover = B.w, reach = C.w;
    vec3 v = uEye - world;
    float far = length(v);
    v /= far;
    float px = fwidth(x), ps = fwidth(s), soft = max(px, 0.02), softS = max(ps, 0.05);
    vec2 grit = texture(uNoise, vec2(x, s) * 0.55).rg, coarse = texture(uNoise, vec2(s, x) * 0.137).rg;
    float patches = texture(uNoise, vec2(x * 0.055 + side * 0.4, s * 0.021)).b, streak = texture(uNoise, vec2(x * 0.21, s * 0.009)).a;
    float line1 = (abs(x) - mix(2.6, 1.0, side)) * 0.8;
    float tar = 0.058 + (grit.r - 0.5) * 0.050 + (coarse.g - 0.5) * 0.022 + (patches - 0.5) * 0.030;
    tar *= 1.0 - 0.30 * exp(-line1 * line1) - 0.30 * smoothstep(0.55, 0.8, streak);
    float seam = Band(fract(s / 38.0) * 38.0, 0.0, 0.10, softS) * (0.5 + 0.5 * step(0.5, fract(s / 76.0)));
    tar *= 1.0 - 0.5 * seam;
    float edge = min(left, right), snow = 0.0;
#if THEME == 1
    float wet = smoothstep(0.34, 0.56, patches + (coarse.r - 0.5) * 0.14) * (1.0 - cover);
#elif THEME == 2
    float wet = smoothstep(0.52, 0.64, patches + (coarse.r - 0.5) * 0.10) * (1.0 - cover) * 0.85;
    snow = smoothstep(0.42, 0.62, texture(uNoise, vec2(x * 0.10, s * 0.030)).g * 0.5 + grit.g * 0.25 + 0.55 * exp(-edge * 0.75) + 0.10 * exp(-x * x * 0.8)) * (1.0 - cover);
#elif THEME == 3
    float wet = 0.0;
    snow = smoothstep(0.46, 0.70, texture(uNoise, vec2(x * 0.07, s * 0.022)).g * 0.5 + grit.g * 0.22 + 0.50 * exp(-edge * 0.8)) * (1.0 - cover);
    tar = tar * 1.9 + 0.02;
#elif THEME == 4
    float wet = 0.45;
    vec2 q = vec2(x / 4.75, s / 7.0), cell = floor(q);
    float gap = min(Band(fract(q.x), 0.012, 0.988, max(px / 4.75, 0.004)), Band(fract(q.y), 0.010, 0.990, max(ps / 7.0, 0.004)));
    tar = (0.052 + 0.030 * Hash(cell) + (grit.r - 0.5) * 0.02) * mix(0.25, 1.0, gap) * (1.0 - 0.25 * exp(-line1 * line1));
#else
    float wet = smoothstep(0.50, 0.68, patches + (coarse.r - 0.5) * 0.10) * (1.0 - cover);
#endif
    vec3 albedo = vec3(tar, tar * 0.98, tar * 1.06) * (1.0 - 0.45 * wet);
#if THEME == 3
    albedo = vec3(tar * 1.08, tar * 0.98, tar * 0.90);
#endif
    float rough = mix(0.40 + grit.r * 0.16, 0.05, wet);
    float worn = saturate(1.25 - grit.g * 0.7 - 0.5 * smoothstep(0.5, 0.75, streak));
    float white = Band(abs(x), 3.08, 3.24, soft) * Band(fract(s / 12.0) * 12.0, 0.0, 5.0, softS) * (1.0 - side) * step(0.5, min(left, right));
    white = max(white, max(Band(left, 0.92, 1.08, soft), Band(right, 0.92, 1.08, soft)));
    float gore = B.z, past = B.y;
    if (gore > 0.0)
    {
        float within = saturate((gore - abs(past)) / soft + 0.5);
        float hatch = max(Band(abs(past), gore - 0.16, gore, soft), within * Band(fract((s - abs(past) * 1.5) / 3.0), 0.0, 0.42, softS / 3.0));
        white = max(white * (1.0 - within), hatch);
    }
    else if (gore < 0.0) white = max(white, Band(abs(past), -1.0, 0.09, soft) * Band(fract(s / 4.0) * 4.0, 0.0, 2.0, softS));
    float painted = white;
    white *= worn;
    float kerb = saturate((0.62 - edge) / soft + 0.5), block = Band(fract(s / 3.2) * 3.2, 0.0, 1.6, softS);
    vec3 kerbColor = mix(vec3(0.62, 0.62, 0.64), Kerb, block) * (0.55 + 0.45 * worn);
    albedo = mix(albedo, vec3(0.60, 0.60, 0.58), white * 0.85);
    albedo = mix(albedo, kerbColor, kerb);
    rough = mix(rough, 0.34, max(white, kerb));
#if THEME == 2
    albedo = mix(albedo, vec3(0.62, 0.68, 0.78), snow * 0.88); rough = mix(rough, 0.75, snow); wet *= 1.0 - snow;
#elif THEME == 3
    albedo = mix(albedo, vec3(0.46, 0.225, 0.115) * (0.8 + 0.4 * grit.r), snow * 0.8); rough = mix(rough, 0.9, snow);
#endif
    vec3 bumpy = normalize(n + (r * (grit.r - 0.5) + f * (grit.g - 0.5)) * (0.16 * (1.0 - wet * 0.92)) / (1.0 + far * 0.03));
#if THEME == 1
    // Rain in the puddles.
    vec2 drop = vec2(x, s) * 2.2, dc = floor(drop), dh = Hash2(dc + floor(uTime * 2.0 + Hash(dc) * 7.0) * 13.0);
    float ph = fract(uTime * 2.0 + Hash(dc) * 7.0), dd = length(fract(drop) - 0.25 - dh * 0.5), wave = sin((dd - ph * 0.45) * 60.0) * exp(-abs(dd - ph * 0.45) * 22.0) * (1.0 - ph);
    bumpy = normalize(bumpy + (r * (fract(drop.x) - 0.25 - dh.x * 0.5) + f * (fract(drop.y) - 0.25 - dh.y * 0.5)) * wave * 0.45 * wet * saturate(1.4 - far / 26.0));
#endif
    float under;
    vec3 at = vec3(x, 0.0, s), up = vec3(0.0, 1.0, 0.0);
    vec3 extra = CarLight(world, n, under) * BeamPower + Lamps(at, up, reach, cover) + Neon(left, right, 0.0) + Floods(world, n) * (1.0 - cover);
    Matter m;
    m.albedo = albedo; m.normal = bumpy; m.rough = max(rough, 0.3); m.metal = 0.0;
    m.open = (1.0 - cover) * (0.55 + 0.45 * saturate(edge * 0.4)) * under;
    m.glow = vec3(0.0);
#if THEME == 4
    // Lines of light instead of paint.
    m.glow = (mix(Left, Right, step(0.0, x)) * 0.5 + 0.5) * painted * 0.55 * (1.0 - side * 0.3) + mix(Left, Right, smoothstep(-4.0, 4.0, x)) * (1.0 - gap) * 0.55;
#endif
    vec3 light = Lit(m, v, shadow * (1.0 - cover), extra * under);
    float nv = saturate(dot(bumpy, v)), shine = (0.035 + 0.965 * pow(1.0 - nv, 5.0)) * mix(0.42, 1.0, wet) * (1.0 - 0.6 * max(white, kerb)) * (1.0 - 0.9 * snow);
#if THEME == 3
    shine *= 0.35;
#endif
    vec3 look = reflect(-v, bumpy), rl = vec3(dot(look, r), max(dot(look, n), 0.004), dot(look, f));
    float blur = mix(0.30, 0.035, wet);
    vec3 seen = mix(Around(look, max(blur, 0.25)), vec3(0.02, 0.03, 0.05), cover) * (0.35 + 0.65 * wet);
    seen += LampGloss(at, rl, blur, reach, cover) + NeonGloss(left + 0.42, right + 0.42, 0.0, rl, blur);
    for (int k = 0; k < 8; k++)
    {
        vec3 way = uCarWay[k].xyz, d = uCar[k].xyz - way * 2.3 - world;
        float towards = dot(look, way), ahead = dot(d, way) / max(towards, 0.001);
        if (towards < 0.08 || ahead < 0.0 || ahead > 90.0) continue;
        vec3 miss = look * ahead - d;
        float across = dot(miss, cross(n, way)), high = dot(miss, n) - 0.68;
        float wide = 0.85 + blur * ahead * 0.10, tall = 0.07 + blur * ahead * 0.55;
        float hit = exp(-pow(abs(across / wide), 4.0) - high * high / (tall * tall)) * 0.20 / (tall + 0.05);
        seen += (vec3(1.0, 0.02, 0.015) * (0.35 + uCarWay[k].w) + vec3(0.35, 0.65, 1.3) * uCar[k].w * 1.5) * hit;
    }
    light += seen * shine * (0.35 + 0.65 * under);
    result = vec4(Out(Haze(light, world)), 1.0);
}`;

const SOLID = `
vec3 Crowd(vec2 uv, float blur, out float glow)
{
    vec3 c = vec3(0.016, 0.016, 0.026) + vec3(0.02, 0.012, 0.03) * step(0.12, fract(uv.x * 2.0)) * step(fract(uv.y), 0.35);
    glow = 0.0;
    for (int k = 0; k < 3; k++)
    {
        float across = uv.x / 0.56 + float(k) * 0.37, cell = floor(across);
        vec2 h = Hash2(vec2(cell, floor(uv.y) * 3.0 + float(k)));
        float jump = pow(abs(sin(uTime * (4.0 + h.x * 2.0) + h.y * 6.3)), 2.0) * 0.16 * step(0.35, h.y);
        vec2 q = vec2((fract(across) - 0.5) * 0.56, fract(uv.y) * 1.7 - 0.44 + float(k) * 0.24 - jump - h.x * 0.10);
        float head = saturate((0.115 - length(q - vec2(0.0, 1.08))) * 40.0);
        vec2 chest = abs(q - vec2(0.0, 0.42)) - vec2(0.11, 0.42);
        float body = saturate((0.11 - length(max(chest, 0.0))) * 40.0);
        vec2 arm = vec2(abs(q.x) - 0.17 - (q.y - 0.9) * 0.12, abs(q.y - 1.12) - 0.24);
        float arms = step(0.62, h.x) * saturate((0.045 - length(max(vec2(abs(arm.x), arm.y), 0.0))) * 40.0);
        vec3 shirt = 0.5 + 0.5 * cos(6.283 * (h.x * 3.0 + vec3(0.0, 0.33, 0.67)));
        float shade = 0.40 + float(k) * 0.30;
        c = mix(c, mix(shirt * shirt, vec3(0.5), 0.25) * 0.26 * shade * (0.5 + 0.5 * saturate(q.y)), body);
        c = mix(c, vec3(0.27, 0.15, 0.10) * (0.45 + h.y) * shade, max(head, arms));
        float flash = step(0.992, Hash(vec2(cell + 0.5, floor(uTime * 6.0 + h.x * 20.0) + float(k) * 9.0)));
        glow = max(glow, flash * saturate((0.09 - length(q - vec2(0.10, 1.05))) * 40.0));
    }
    vec3 mixed = vec3(0.070, 0.052, 0.060) * (0.6 + 0.8 * Value(uv * vec2(1.4, 3.0)));
    return mix(c, mixed, saturate(blur * 3.0 - 0.5));
}

vec3 Picture(vec2 uv, float seed)
{
    float t = uTime, kind = floor(seed * 4.0);
    vec3 a = 0.5 + 0.5 * cos(6.283 * (seed * 7.0 + vec3(0.0, 0.25, 0.55))), b = 0.5 + 0.5 * cos(6.283 * (seed * 13.0 + vec3(0.1, 0.45, 0.8)));
    vec2 p = uv - 0.5;
    vec3 c;
    if (kind < 1.0) { float bar = floor(uv.x * 14.0), high = 0.25 + 0.6 * abs(sin(t * (1.3 + Hash(vec2(bar, 1.0)) * 2.0) + bar)); c = mix(a * 0.10, mix(a, b, uv.y), step(uv.y, high) * step(0.18, fract(uv.x * 14.0)) * step(0.25, fract(uv.y * 18.0))); }
    else if (kind < 2.0) { float ring = sin(length(p * vec2(1.6, 1.0)) * 34.0 - t * 5.0); c = mix(b * 0.08, a, smoothstep(0.1, 0.5, ring)) + b * smoothstep(0.17, 0.15, length(p * vec2(1.6, 1.0))); }
    else if (kind < 3.0) { float move = fract(uv.x * 2.0 - abs(p.y) * 1.2 - t * 0.7); c = mix(a * 0.06, mix(a, b, uv.x), step(move, 0.5)); }
    else { float wave = 0.5 + 0.22 * sin(uv.x * 9.0 + t * 2.0) + 0.1 * sin(uv.x * 23.0 - t * 3.0); c = mix(a, b, uv.y) * (0.10 + 0.9 * smoothstep(0.05, 0.0, abs(uv.y - wave)) + 0.5 * step(uv.y, wave) * (0.4 + 0.6 * uv.y)); }
    return Linear(saturate(c)) * (0.75 + 0.25 * sin(uv.y * 260.0));
}

void main()
{
    CLIP
    vec3 n = normalize(normal), v = normalize(uEye - world), paint = Linear(color.rgb);
    float shadow = Shadow(n);
    float kind = floor(A.z + 0.5), glow = B.x, cover = B.w;
    vec2 uv = A.xy;
    Matter m;
    m.albedo = paint; m.normal = n; m.rough = A.w; m.metal = B.y; m.open = color.a; m.glow = vec3(0.0);
    float grime = texture(uNoise, vec2(world.x + world.z, world.y * 1.3) * 0.045).b;
    bool wall = kind == 2.0;
    float streak = texture(uNoise, wall ? vec2(uv.x * 0.55, uv.y * 0.012) : vec2((world.x + world.z) * 0.11, world.y * 0.013)).a;
    vec2 fine = max(fwidth(uv), 0.01);
    if (kind == 1.0) { float seed = B.z, bad = step(0.86, seed), on = 1.0 - bad * step(0.72, Hash(vec2(floor(uTime * 13.0), seed * 91.0))) * 0.85; m.glow = paint * glow * on; m.albedo = vec3(0.0);
#if THEME == 3
        m.albedo = paint * 0.4;
#endif
    }
    else if (wall)
    {
        float seam = Band(fract(uv.y / 6.0) * 6.0, 0.0, 0.07, max(fine.y, 0.03)), scuff = streak * smoothstep(0.75, 0.25, uv.x);
        m.albedo = paint * (0.75 + 0.5 * grime) * (1.0 - 0.55 * smoothstep(0.48, 0.75, scuff));
        float band = Band(uv.x, 0.46, 0.66, fine.x), cell = floor(uv.y / 12.0);
        vec3 tag = (B.z > 0.0 ? Right : Left) * 0.42 + 0.02;
        m.albedo = mix(m.albedo, tag, band * step(0.4, Hash(vec2(cell, B.z))) * 0.8);
        m.albedo *= 1.0 - 0.7 * seam;
        m.glow = (B.z > 0.0 ? Right : Left) * (0.02 + 0.30 * uv.x * uv.x * uv.x * uv.x) * NeonPower;
    }
    else if (kind == 3.0) { float move = fract(uv.x - abs(uv.y - 0.5) * 0.7 - uTime * 1.6 * B.z), on = Band(move, 0.0, 0.48, max(fine.x, 0.02)) * Band(uv.y, 0.08, 0.92, 0.03); m.glow = paint * glow * (0.04 + on); m.albedo = vec3(0.01); }
    else if (kind == 4.0) { vec2 q = floor(uv); m.albedo = vec3(mix(0.012, 0.62, fract((q.x + q.y) * 0.5) * 2.0)); m.glow = m.albedo * glow; }
    else if (kind == 5.0) { float flash; m.albedo = Crowd(uv, fine.x, flash) * (THEME == 3 ? 2.0 : 1.0); m.glow = flash * vec3(5.0, 5.5, 7.0) + m.albedo * 0.35; }
    else if (kind == 6.0) m.glow = Picture(uv, B.z) * glow;
    else if (kind == 7.0) { float seam = Band(fract(uv.y / 4.0) * 4.0, 0.0, 0.08, max(fine.y, 0.03)); m.albedo *= (0.62 + 0.6 * grime) * (1.0 - 0.4 * smoothstep(0.45, 0.8, streak)) * (1.0 - 0.5 * seam); }
    else if (kind == 8.0) // boxes: ribbed steel, rust, and a stripe with somebody's name
    {
        vec3 t = abs(n);
        vec2 q = t.y > 0.7 ? world.xz : vec2(t.x > t.z ? world.z : world.x, world.y);
        float rib = fract(uv.x / 0.42 + 0.1), far = saturate(fine.x * 3.0 - 0.3), groove = mix(smoothstep(0.0, 0.12, rib) * smoothstep(0.62, 0.50, rib), 0.45, far);
        m.albedo *= (0.60 + 0.45 * groove) * (0.70 + 0.55 * grime) * (1.0 - 0.30 * smoothstep(0.45, 0.8, streak));
        float frame = max(1.0 - Band(uv.y, 0.10, 2.44, 0.04), 1.0 - step(0.12, uv.x));
        m.albedo = mix(m.albedo, paint * 0.45, frame * (1.0 - far) * step(t.y, 0.7));
        float mark = Band(uv.x, 1.2, 1.2 + 4.4 * fract(B.z * 7.3), 0.06) * Band(uv.y, 1.35, 2.0, 0.05) * step(0.45, fract(B.z * 3.7)) * step(2.6, abs(uv.x) + 2.0) * step(t.y, 0.5);
        m.albedo = mix(m.albedo, vec3(0.55), mark * 0.75 * step(0.3, fract(uv.x * 1.9)));
        m.albedo = mix(m.albedo, vec3(0.10, 0.035, 0.012), smoothstep(0.62, 0.80, grime * 0.6 + streak * 0.5) * 0.7);
        m.normal = normalize(n + normalize(cross(n, vec3(0.0, 1.0, 0.001))) * (step(rib, 0.06) - Band(rib, 0.54, 0.62, 0.02)) * 0.8 * (1.0 - far) * step(t.y, 0.7));
    }
    else if (kind == 9.0) // walls with windows in them
    {
        vec2 size = vec2(2.7, 3.0), cell = floor(uv / size), q = fract(uv / size);
        vec2 e = max(fwidth(uv / size), 0.01);
        float pane = Band(q.x, 0.22, 0.78, e.x) * Band(q.y, 0.30, 0.80, e.y) * step(abs(n.y), 0.5), bar = Band(abs(q.x - 0.5), -1.0, 0.018, e.x) + Band(abs(q.y - 0.55), -1.0, 0.014, e.y);
        float on = step(THEME == 3 ? 0.7 : 0.38, Hash(cell + B.z * 91.0));
        m.albedo *= (0.72 + 0.5 * grime) * (THEME == 2 ? 0.8 + 0.2 * step(0.12, fract(uv.y * 2.6)) : 1.0);
        m.albedo = mix(m.albedo, vec3(0.012, 0.016, 0.022), pane);
        m.rough = mix(m.rough, 0.10, pane);
        m.glow = vec3(1.0, 0.56, 0.22) * pane * on * glow * (0.35 + 0.35 * q.y) * (1.0 - 0.8 * saturate(bar));
    }
    else if (kind == 10.0) // plates of a station's skin
    {
        vec2 q = uv * vec2(6.0, 0.36), cell = floor(q), e = max(fwidth(q), 0.004);
        if (abs(uv.x) > 1.01) { q = uv * vec2(0.36, 0.36); cell = floor(q); e = max(fwidth(q), 0.004); }
        float far = saturate(max(e.x, e.y) * 2.0), gap = Band(fract(q.x), 0.03, 0.97, e.x) * Band(fract(q.y), 0.03, 0.97, e.y), h = Hash(cell + B.z * 31.0);
        m.albedo *= mix((0.72 + 0.34 * h) * mix(0.35, 1.0, gap), 0.86, far) * (0.85 + 0.3 * grime);
        m.albedo = mix(m.albedo, vec3(0.10, 0.11, 0.13), step(0.90, h) * (1.0 - far) * 0.8);
        m.rough = 0.36 + 0.25 * h;
    }
    else if (kind == 11.0) // firs, with snow on whatever faces up
    {
        float lump = texture(uNoise, world.xz * 0.23).g * 0.5 + texture(uNoise, vec2(world.x - world.z, world.y * 1.3) * 0.31).g * 0.5;
        float cap = smoothstep(0.44, 0.58, lump * 0.9 + 0.20 * (0.5 - abs(uv.x - 0.55)) - B.z * 0.08 + 0.04);
        m.albedo = mix(paint * (0.5 + 0.9 * lump), vec3(0.66, 0.73, 0.84), cap * 0.92);
        m.open = 0.55 + 0.45 * uv.x;
    }
    else if (kind == 13.0) m.albedo *= 0.70 + 0.55 * abs(fract(uv.x * 9.0) - 0.5) * 2.0;
    else if (kind == 14.0) // solar cells
    {
        vec2 q = uv / vec2(1.05, 1.05), e = max(fwidth(q), 0.01);
        float far = saturate(max(e.x, e.y) * 1.6 - 0.2), gap = mix(Band(fract(q.x), 0.035, 0.965, e.x) * Band(fract(q.y), 0.035, 0.965, e.y), 0.9, far);
        m.albedo = mix(vec3(0.55, 0.42, 0.20), paint * (0.7 + 0.6 * Hash(floor(q))), gap);
        m.rough = mix(0.45, 0.16, gap); m.metal = 0.45;
    }
    else m.albedo *= 0.8 + 0.4 * grime;
#if THEME == 2
    if (kind != 1.0 && kind != 3.0 && kind != 6.0 && kind != 11.0 && kind != 4.0 && kind != 5.0 && cover < 0.5) { float lie = smoothstep(0.55, 0.85, n.y + (grime - 0.5) * 0.3); m.albedo = mix(m.albedo, vec3(0.66, 0.73, 0.84), lie * 0.9); m.rough = mix(m.rough, 0.8, lie); }
#elif THEME == 3
    if (kind == 0.0 || kind == 7.0 || wall) m.albedo = mix(m.albedo, vec3(0.42, 0.21, 0.11), (0.12 + 0.30 * saturate(n.y)) * grime);
#elif THEME == 1
    if (kind == 0.0 || kind == 7.0 || kind == 8.0) { m.rough = mix(m.rough, 0.22, 0.6 * saturate(n.y * 0.7 + 0.45)); m.albedo *= 0.82; }
#endif
    float under;
    vec3 extra = CarLight(world, n, under) * BeamPower * step(0.01, C.w) + Floods(world, m.normal) * (1.0 - cover);
    if (C.w > 0.0) { extra += Lamps(C.xyz, vec3(0.0, 1.0, 0.0), C.w, cover) * (0.55 + 0.45 * n.y); extra += Neon(C.w + C.x, C.w - C.x, C.y) * 0.45; }
#if THEME == 0
    else extra += LampLight * 0.10 * saturate(1.0 - world.y / 22.0);
#endif
    result = vec4(Out(Haze(Lit(m, v, shadow * (1.0 - cover), extra), world)), 1.0);
}`;

const LAND = `
void main()
{
    CLIP
    vec3 n = normalize(normal), v = normalize(uEye - world);
    float far = length(uEye - world), shadow = Shadow(n), near = B.x, stone = B.y;
    if (stone > 0.5)
    {
        // A fold in the rock may lean towards the sun while its face does not.
        vec3 face = normalize(cross(dFdx(world), dFdy(world)));
        if (dot(face, v) < 0.0) face = -face;
        if (dot(n, face) < 0.0) n = -n;
        n = normalize(mix(face, n, smoothstep(0.0, 0.6, dot(n, face))));
        shadow *= smoothstep(0.0, 0.2, dot(face, SunDir));
    }
    vec3 w = pow(abs(n), vec3(5.0)); w /= w.x + w.y + w.z;
#define TX(ch, k) (texture(uNoise, world.zy * k).ch * w.x + texture(uNoise, world.xz * k).ch * w.y + texture(uNoise, world.xy * k).ch * w.z)
    float big = TX(b, 0.013), mid = TX(g, 0.047), fine = TX(g, 0.21), grit = TX(r, 0.6), steep = 1.0 - n.y;
    Matter m;
    m.metal = 0.0; m.open = 1.0; m.glow = vec3(0.0); m.rough = 0.9;
    vec3 e = vec3(dFdx(fine + grit * 0.3), dFdy(fine + grit * 0.3), 0.0);
#if THEME == 1
    vec2 p = world.xz, d = max(fwidth(p), 0.02);
    float soft = max(d.x, d.y), slab = 1.0 - max(Band(fract(p.x / 11.0) * 11.0, 0.0, 0.10, soft), Band(fract(p.y / 11.0) * 11.0, 0.0, 0.10, soft)) * 0.5;
    m.albedo = vec3(0.105, 0.108, 0.112) * (0.65 + 0.7 * big) * slab * (0.85 + 0.3 * grit);
    float wet = smoothstep(0.42, 0.58, mid * 0.6 + big * 0.5) * step(steep, 0.2);
    m.albedo *= 1.0 - 0.55 * wet;
    m.rough = mix(0.62, 0.10, wet);
    float lane = Band(abs(fract(p.x / 44.0) - 0.5) * 44.0, 21.4, 21.62, soft) + Band(abs(fract(p.y / 44.0) - 0.5) * 44.0, 21.4, 21.62, soft);
    m.albedo = mix(m.albedo, vec3(0.42, 0.29, 0.03), saturate(lane) * 0.7 * step(0.35, grit) * step(steep, 0.1));
    m.albedo = mix(m.albedo, vec3(0.05, 0.05, 0.045), smoothstep(6.4, 4.0, world.y));
    if (stone > 0.5) m.albedo = vec3(0.09, 0.09, 0.095) * (0.5 + mid);
#elif THEME == 2
    float lie = smoothstep(0.62, 0.40, steep * 1.55 + (mid - 0.5) * 0.55 + (fine - 0.5) * 0.30 - 0.10);
    if (stone > 0.5) lie = smoothstep(0.42, 0.72, n.y + (fine - 0.5) * 0.5);
    float layer = texture(uNoise, vec2(world.y * 0.05 + mid * 0.3, (world.x + world.z) * 0.004)).g;
    vec3 rock = mix(vec3(0.060, 0.064, 0.078), vec3(0.150, 0.140, 0.140), layer) * (0.5 + 0.9 * fine);
    vec3 snow = vec3(0.70, 0.77, 0.87) * (0.90 + 0.14 * big);
    m.albedo = mix(rock, snow, lie);
    m.rough = mix(0.8, 0.62, lie);
    float spark = step(0.9965, Hash(floor(world.xz * 14.0) + floor(world.y * 9.0))) * lie * saturate(1.0 - far / 45.0);
    m.glow = vec3(0.6, 0.8, 1.0) * spark * 0.5;
    n = normalize(n + vec3(mid - 0.5, 0.0, fine - 0.5) * 0.30 * (0.5 + 0.5 * lie));
#elif THEME == 3
    // Layers laid down one on the other, bent a little.
    float y = world.y + (big - 0.5) * 9.0 + (mid - 0.5) * 2.2;
    float a = texture(uNoise, vec2(0.37, y * 0.0163)).b, b = texture(uNoise, vec2(0.11, y * 0.071)).g, c = texture(uNoise, vec2(0.83, y * 0.21)).g;
    vec3 rock = mix(vec3(0.40, 0.095, 0.036), vec3(0.62, 0.230, 0.090), smoothstep(0.30, 0.70, a));
    rock = mix(rock, vec3(0.74, 0.44, 0.24), smoothstep(0.60, 0.70, b) * 0.75);
    rock = mix(rock, vec3(0.24, 0.050, 0.028), smoothstep(0.62, 0.72, c) * 0.55);
    rock *= 0.62 + 0.55 * fine + 0.25 * grit;
    float varnish = TX(a, 0.05);
    rock *= 1.0 - 0.45 * smoothstep(0.50, 0.75, texture(uNoise, vec2((world.x + world.z) * 0.045, world.y * 0.006)).a);
    vec3 sand = mix(vec3(0.60, 0.270, 0.125), vec3(0.72, 0.390, 0.205), big) * (0.80 + 0.30 * fine + 0.16 * grit);
    float ripple = sin((world.x * 0.8 + world.z * 0.6 + mid * 5.0) * 3.0) * saturate(1.0 - far / 70.0);
    float flat1 = smoothstep(0.30, 0.14, steep + (fine - 0.5) * 0.18);
    if (stone > 0.5) flat1 = smoothstep(0.80, 0.97, n.y) * 0.6;
    m.albedo = mix(rock, sand * (1.0 + 0.05 * ripple), flat1);
    n = normalize(n + vec3(fine - 0.5, (c - 0.5) * 1.6 * (1.0 - flat1), mid - 0.5) * 0.42);
    m.open = 0.75 + 0.25 * n.y;
#else
    m.albedo = vec3(0.11, 0.10, 0.10) * (0.4 + 0.9 * mid + 0.4 * grit);
    n = normalize(n + vec3(mid - 0.5, fine - 0.5, grit - 0.5) * 0.6);
#endif
    m.normal = n;
    float under;
    vec3 extra = CarLight(world, n, under) * BeamPower * step(near, 60.0) + Floods(world, n);
    if (A.w > 0.0) { extra += Lamps(A.xyz, vec3(0.0, 1.0, 0.0), A.w, 0.0) * (0.55 + 0.45 * n.y) * saturate(1.0 - (abs(A.x) - A.w) / 26.0); extra += Neon(A.w + A.x, A.w - A.x, A.y) * 0.45; }
    result = vec4(Out(Haze(Lit(m, v, shadow, extra), world)), 1.0);
}`;

const WATER = `
uniform sampler2D uMirror;
uniform vec2 uScreen;
void main()
{
    vec3 v = uEye - world;
    float far = length(v);
    v /= far;
    vec2 p = world.xz, t = vec2(uTime * 0.010, uTime * 0.007);
    vec2 a = texture(uNoise, p * 0.011 + t).gb - 0.5, b = texture(uNoise, p * 0.037 - t * 1.7).gr - 0.5, c = texture(uNoise, p.yx * 0.13 + t * 3.0).gr - 0.5;
    float calm = 1.0 / (1.0 + far * 0.004);
    vec3 n = normalize(vec3((a.x * 0.20 + b.x * 0.16 + c.x * 0.14 * calm), 1.0, (a.y * 0.20 + b.y * 0.16 + c.y * 0.14 * calm)));
    vec2 at = gl_FragCoord.xy / uScreen;
    vec2 push = n.xz * vec2(0.05, 0.22);
    vec3 seen = vec3(0.0);
    for (int i = 0; i < 5; i++) seen += texture(uMirror, clamp(at + push * (0.35 + 0.32 * float(i)), 0.002, 0.998)).rgb;
    seen /= 5.0;
    seen = pow(seen, vec3(2.2)) * 1.15;
    float fresnel = 0.03 + 0.97 * pow(1.0 - saturate(dot(n, v)), 5.0);
    vec3 deep = vec3(0.004, 0.012, 0.015) + Floods(world, vec3(0.0, 1.0, 0.0)) * vec3(0.010, 0.026, 0.028);
    float foam = smoothstep(0.70, 0.86, texture(uNoise, p * 0.05 + t * 2.0).g * 0.6 + texture(uNoise, p * 0.21 - t).g * 0.5) * calm;
    vec3 light = mix(deep, seen, saturate(fresnel * 1.5 + 0.10)) + foam * vec3(0.030, 0.040, 0.045);
    result = vec4(Out(Haze(light, world)), 1.0);
}`;

const TOWER = `
uniform float uStreets;
uniform vec4 uGrid;
vec3 Room(vec2 at, vec2 size, vec3 into, vec2 h)
{
    vec3 p = vec3(at * size, 0.0), box = vec3(size, 4.6);
    into = vec3(abs(into.x) < 0.001 ? 0.001 : into.x, abs(into.y) < 0.001 ? 0.001 : into.y, max(into.z, 0.02));
    vec3 t = (step(0.0, into) * box - p) / into;
    float near = min(t.x, min(t.y, t.z));
    vec3 hit = p + into * near, c, wall = mix(vec3(0.50, 0.42, 0.34), vec3(0.40, 0.46, 0.52), step(0.5, h.y)) * (0.45 + 0.55 * h.x);
    if (near == t.y) c = into.y > 0.0 ? wall * 1.1 + 2.4 * Band(fract(hit.x / 1.3), 0.35, 0.65, 0.1) * Band(fract(hit.z / 2.0), 0.2, 0.8, 0.1) : wall * 0.25;
    else if (near == t.z) c = wall * (0.75 + 0.3 * hit.y / size.y) * (1.0 - 0.7 * step(hit.y, 1.0) * step(0.45, Hash(vec2(floor(hit.x * 1.1), h.x * 50.0))));
    else c = wall * 0.6;
    return c * (1.0 - 0.09 * hit.z);
}
vec3 Tower(vec3 n, vec3 v, float shadow, float far)
{
    float seed = A.z, style = floor(A.w + 0.5);
    vec2 uv = A.xy;
    Matter m;
    m.albedo = Linear(color.rgb); m.normal = n; m.rough = 0.55; m.metal = 0.0; m.open = 0.55 + 0.45 * saturate(world.y / 60.0); m.glow = vec3(0.0);
    float grime = texture(uNoise, vec2(world.x + world.z, world.y) * 0.021).b;
    m.albedo *= 0.7 + 0.6 * grime;
    if (B.x < 0.5)
    {
        vec2 size = style < 0.5 ? vec2(2.6, 3.4) : style < 1.5 ? vec2(4.2, 3.8) : style < 2.5 ? vec2(1.9, 3.9) : vec2(3.2, 6.0);
        vec2 cell = floor(uv / size), f = uv / size - cell, w = max(fwidth(uv / size), 0.004);
        vec4 frame = style < 0.5 ? vec4(0.17, 0.83, 0.24, 0.82) : style < 1.5 ? vec4(0.02, 0.98, 0.30, 0.90) : style < 2.5 ? vec4(0.07, 0.93, 0.05, 0.93) : vec4(0.30, 0.70, 0.08, 0.92);
        float glass = Band(f.x, frame.x, frame.y, w.x) * Band(f.y, frame.z, frame.w, w.y);
        float blur = saturate(max(w.x, w.y) * 1.8 - 0.55), share = (frame.y - frame.x) * (frame.w - frame.z);
        glass = mix(glass, share, blur);
        vec2 h = Hash2(cell + seed * 173.0);
        float busy = Hash(vec2(cell.y, seed * 91.0)), chance = (style < 0.5 ? 0.36 : style < 1.5 ? 0.45 : 0.30) * (busy < 0.25 ? 0.25 : 1.0) * (0.6 + 0.8 * fract(seed * 7.7));
        float lit = mix(step(h.x, chance), chance, blur), warm = style < 0.5 ? step(h.y, 0.85) : step(h.y, 0.25 + 0.5 * step(0.6, fract(seed * 5.3)));
        vec3 tint = mix(vec3(0.42, 0.72, 1.0), vec3(1.0, 0.60, 0.26), warm), along = normalize(cross(n, vec3(0.0, 1.0, 0.0))), look = vec3(dot(-v, along), -v.y, dot(v, n));
        vec2 in2 = saturate((f - frame.xz) / (frame.yw - frame.xz));
        vec3 room = mix(Room(in2, size * (frame.yw - frame.xz), look, h), vec3(0.42, 0.40, 0.38), saturate(blur + far / 420.0 - 0.3));
        m.albedo = mix(m.albedo, vec3(0.012, 0.016, 0.024), glass); m.rough = mix(m.rough, 0.10, glass); m.metal = glass * 0.25;
        m.glow = room * tint * lit * glass * 2.3;
        if (style > 2.5) { vec3 neon = fract(seed * 3.1) < 0.5 ? Left : Right; float strip = Band(abs(fract(uv.x / 9.6) - 0.5) * 9.6, -1.0, 0.10, max(w.x * 3.2, 0.05)); m.glow += neon * strip * 2.6 * (0.55 + 0.45 * step(fract(uv.y / 60.0 - uTime * 0.35 + seed), 0.5)); }
    }
    else m.albedo *= 0.35;
    float sunny = smoothstep(18.0, 70.0, world.y + 26.0 * grime);
    return Lit(m, v, shadow * sunny, vec3(0.55, 0.26, 0.10) * exp(-world.y * 0.09));
}
vec3 Streets(float far)
{
    vec2 p = world.xz - uGrid.xy, size = uGrid.zz, line1 = floor(p / size + 0.5), d = p - line1 * size, a = abs(d);
    float w = max(fwidth(p.x), fwidth(p.y)), blur = saturate(w * 0.5 - 0.4);
    float road = 1.0 - smoothstep(6.6, 6.6 + max(w, 0.1), min(a.x, a.y)), curb = 1.0 - smoothstep(9.2, 9.2 + max(w, 0.1), min(a.x, a.y));
    float n = texture(uNoise, p * 0.02).b, fine = texture(uNoise, p * 0.11).g;
    vec3 c = vec3(0.010, 0.011, 0.018) * (0.5 + n);
    c = mix(c, vec3(0.020, 0.018, 0.020), curb);
    c = mix(c, vec3(0.012, 0.012, 0.015) * (0.7 + fine * 0.6), road);
    float across = step(a.x, a.y), s = mix(p.x, p.y, across), x = mix(d.y, d.x, across);
    vec2 lamp = vec2(abs(x) - 7.4, (fract(s / 20.6) - 0.5) * 20.6);
    vec3 pools = vec3(1.0, 0.50, 0.17) * (0.30 / (1.0 + dot(lamp, lamp) * 0.09) + 2.6 * exp(-dot(lamp, lamp) * 9.0));
    return c + mix(pools * curb * (0.6 + road), vec3(0.23, 0.11, 0.045) * curb, blur) * 0.55;
}
void main()
{
    vec3 v = uEye - world, n = normalize(normal);
    float far = length(v), shadow = Shadow(n);
    v /= far;
    result = vec4(Out(Haze(uStreets > 0.5 ? Streets(far) : Tower(n, v, shadow, far), world)), 1.0);
}`;

const CAR = `
uniform vec4 uPaint, uSecond, uGlow, uAt, uRight, uAhead, uState;
uniform float uLivery;
float Stripes(vec3 p, float w)
{
    float k = floor(uLivery + 0.5), x = abs(p.x);
    if (k == 1.0) return Band(x, 0.09, 0.30, w) * step(0.4, p.y);
    if (k == 2.0) return Band(p.y - 0.10 * p.z, -1.0, 0.46, w);
    if (k == 3.0) return Band(p.z * 0.8 + p.y * 1.6 + x * 0.5, 0.15, 0.55, w) + Band(p.z * 0.8 + p.y * 1.6 + x * 0.5, 0.72, 0.84, w);
    if (k == 4.0) return Band(p.z + x * 0.35, -9.0, -0.95, w);
    return 0.0;
}
void main()
{
    CLIP
    float kind = floor(A.z + 0.5), cover = uRight.w;
    vec3 n = normalize(normal), v = normalize(uEye - world);
    float shadow = Shadow(n), nv = saturate(dot(n, v)), coat = 0.0;
    Matter m;
    m.albedo = Linear(color.rgb); m.normal = n; m.rough = A.w; m.metal = B.x; m.open = B.y; m.glow = vec3(0.0);
    if (kind == 0.0)
    {
        float stripes = saturate(Stripes(own, max(fwidth(own.x) + fwidth(own.z), 0.006)));
        vec3 paint = Linear(mix(uPaint.rgb, uSecond.rgb, stripes)), q = own * 190.0;
        float flake = Hash(floor(q.xz) + floor(q.y) * 17.0) * saturate(1.0 - fwidth(q.x) * 0.6);
        m.albedo = paint * (0.55 + 0.45 * nv + 0.35 * flake * flake); m.metal = 0.35; m.rough = 0.36; coat = 1.0;
    }
    else if (kind == 1.0) { m.albedo = vec3(0.006, 0.008, 0.012); m.rough = 0.05; coat = 1.0; }
    else if (kind == 3.0) { float bars = Band(fract(A.x * 3.0), 0.14, 0.86, 0.1); m.glow = vec3(3.0, 3.2, 3.6) * (0.35 + 0.9 * bars); coat = 0.5; }
    else if (kind == 4.0) { float line1 = Band(A.y, 0.30, 0.70, 0.12); m.glow = vec3(1.0, 0.018, 0.012) * (0.55 + 2.2 * line1 + uAhead.w * (2.6 + 3.0 * line1)); coat = 0.5; }
    else if (kind == 5.0) m.glow = Linear(uGlow.rgb) * 4.2;
    else if (kind == 6.0) m.glow = mix(vec3(0.012, 0.004, 0.002), vec3(2.2, 3.4, 7.0), uState.x) * A.x;
    else if (kind == 7.0)
    {
        vec2 p = A.xy;
        float r = length(p), angle = atan(p.y, p.x) / 6.2832, spokes = Band(abs(fract(angle * 5.0) - 0.5), 0.0, mix(0.30, 0.16, saturate(r)), 0.05);
        float disc = mix(max(spokes, max(step(0.86, r), step(r, 0.22))), 0.42 + 0.4 * step(0.86, r), uState.y);
        m.albedo = mix(vec3(0.015, 0.015, 0.017), m.albedo, disc); m.rough = mix(0.5, 0.26, disc); m.metal = 0.9 * disc;
        m.glow = vec3(2.6, 0.55, 0.10) * uAhead.w * uState.y * Band(r, 0.45, 0.80, 0.06) * (1.0 - spokes * 0.8) * 0.5;
    }
    else if (kind == 8.0) m.glow = m.albedo * A.x;
    vec3 off = middle, at = uAt.xyz + vec3(dot(off, uRight.xyz), 0.0, dot(off, uAhead.xyz)), roadUp = normalize(cross(uAhead.xyz, uRight.xyz));
    at.y += dot(off, roadUp);
    vec3 rn = vec3(dot(n, uRight.xyz), dot(n, roadUp), dot(n, uAhead.xyz));
    vec3 extra = Lamps(at, rn, uAt.w, cover) + Neon(uAt.w + at.x, uAt.w - at.x, at.y) * (0.25 + 0.5 * abs(rn.x)) + Floods(world, n) * (1.0 - cover);
    extra += Linear(uGlow.rgb) * exp(-max(at.y - uAt.y, 0.0) * 5.0) * 0.30;
    for (int k = 0; k < 8; k++)
    {
        vec3 d = world - uCar[k].xyz, f = uCarWay[k].xyz;
        float far = dot(d, d), ahead = dot(d, f);
        if (far > 1600.0 || ahead < 3.2) continue;
        float wide = length(d - f * ahead) / (0.8 + ahead * 0.18);
        extra += vec3(0.95, 0.92, 0.80) * exp(-wide * wide) * saturate(-dot(n, f)) * 0.7 / (1.0 + ahead * ahead * 0.004) * BeamPower;
    }
    vec3 light = Lit(m, v, shadow * (1.0 - cover), extra);
    if (coat > 0.0)
    {
        vec3 look = reflect(-v, n), rl = vec3(dot(look, uRight.xyz), dot(look, roadUp), dot(look, uAhead.xyz));
        float fresnel = (0.045 + 0.955 * pow(1.0 - nv, 5.0)) * coat, below = smoothstep(0.02, -0.12, rl.y);
        vec3 seen = Around(look, 0.02) * m.open * (1.0 - cover);
        seen = mix(seen, AmbDown * 0.5 + Neon(uAt.w + at.x, uAt.w - at.x, 0.0) * 0.05, below);
        seen += LampGloss(at, rl, 0.03, uAt.w, cover) * 1.5 + NeonGloss(uAt.w + 0.42 + at.x, uAt.w + 0.42 - at.x, at.y, rl, 0.04) * 1.2;
        light = light * (1.0 - fresnel) + seen * fresnel;
        light += Sun * shadow * (1.0 - cover) * saturate(dot(n, SunDir)) * Gloss(n, v, SunDir, 0.07) * 0.05 * coat;
    }
    result = vec4(Out(Haze(light, world)), 1.0);
}`;

const GLOW_VERT = HEAD + `
layout(location = 0) in vec3 aPos;
layout(location = 1) in vec3 aNormal;
layout(location = 2) in vec4 aColor;
layout(location = 3) in vec4 aA;
layout(location = 4) in vec4 aB;
uniform mat4 uView, uModel;
uniform vec3 uEye;
uniform float uKind, uTime;
out vec3 world, normal, own;
out vec4 color, A;
void main()
{
    vec3 p = aPos, n = aNormal;
    if (uKind == 4.0) { vec3 c = uModel[3].xyz; float a = uTime * 1.7 + c.x + c.z, s = sin(a), k = cos(a); p.xz = vec2(p.x * k + p.z * s, p.z * k - p.x * s); n.xz = vec2(n.x * k + n.z * s, n.z * k - n.x * s); p.y += sin(uTime * 2.3 + c.x) * 0.10; }
    world = (uModel * vec4(p, 1.0)).xyz;
    normal = mat3(uModel) * n;
    if (uKind == 6.0)
    {
        vec3 to = uEye - world;
        float far = length(to);
        to /= far;
        vec3 right = normalize(cross(to, vec3(0.0, 1.0, 0.0))), up = cross(right, to);
        world += to * min(aB.y, far * 0.5) + (right * aA.x + up * aA.y) * aB.x * (1.0 + far * 0.006);
    }
    own = aPos; color = aColor; A = aA;
    gl_Position = uView * vec4(world, 1.0);
}`;

const GLOW = t => HEAD + ART(t) + `
in vec3 world, normal, own;
in vec4 color, A;
out vec4 result;
uniform vec3 uTint;
uniform float uKind, uPower, uClip;
void main()
{
    if (world.y < uClip) discard;
    vec3 v = uEye - world, light = uTint * Linear(color.rgb);
    float far = length(v), mask = color.a * uPower, solid = 0.0;
    v /= far;
    float facing = abs(dot(normalize(normal), v));
    vec2 uv = A.xy;
    if (uKind == 1.0)
    {
        float lick = textureLod(uNoise, vec2(uv.x * 0.5, uv.y * 0.35 - uTime * 1.9), 1.0).g, burn = saturate(1.25 - uv.y * 1.25 + (lick - 0.5) * 1.1), rings = 0.75 + 0.45 * sin(uv.y * 26.0) * (1.0 - uv.y);
        light = mix(light * 0.8, light * 0.9 + 0.55, saturate(burn * 1.4 - 0.75) * facing);
        mask *= burn * smoothstep(0.0, 0.55, facing) * rings;
    }
    else if (uKind == 2.0) mask *= pow(1.0 - uv.y, 1.6) * facing * facing * smoothstep(0.0, 0.06, uv.y);
    else if (uKind == 4.0)
    {
        if (A.z > 0.5) light *= 1.3;
        else
        {
            vec2 e = 0.5 - abs(uv - 0.5);
            float edge = min(e.x, e.y), frame = smoothstep(0.075, 0.05, edge) + 0.35 * smoothstep(0.2, 0.0, edge);
            vec3 rainbow = 0.5 + 0.5 * cos(6.283 * (vec3(0.0, 0.33, 0.67) + own.y * 0.35 + uTime * 0.22 + world.x * 0.01));
            light *= rainbow * rainbow * rainbow + 0.015;
            mask *= frame * 0.8 + 0.10 + 0.10 * step(0.5, fract(uv.y * 9.0 - uTime * 1.2));
        }
    }
    else if (uKind == 6.0)
    {
        float r = length(uv), near = saturate(far * 0.12 - 0.5);
        mask *= (pow(saturate(1.0 - r), 3.0) * 0.55 + pow(saturate(1.0 - abs(uv.y) * 14.0), 2.0) * pow(saturate(1.0 - abs(uv.x)), 3.0) * 0.30) * near;
    }
    else if (uKind == 7.0)
    {
        float move = fract(uv.y * 0.5 + abs(uv.x - 0.5) * 0.8 - uTime * 1.7), rim = min(min(uv.x, 1.0 - uv.x) * 4.0, 1.0);
        float arrow = smoothstep(0.0, 0.06, move) * smoothstep(0.52, 0.10, move);
        mask *= arrow * 0.95 + 0.10 + 0.8 * smoothstep(0.93, 0.98, abs(uv.x * 2.0 - 1.0));
        solid = 0.4;
        light *= 0.5 + rim;
    }
    float air = exp(-far * far * 0.0000016 * ${t.kind === 0 ? '1.0' : '0.35'} - far * 0.0004);
    mask = saturate(mask) * air;
    result = vec4(Out(light) * mask, solid * mask);
}`;

const SKY_VERT = HEAD + `
uniform mat4 uUnview;
out vec3 dir;
void main() { vec2 p = vec2(float(gl_VertexID % 2) * 4.0 - 1.0, float(gl_VertexID / 2) * 4.0 - 1.0); vec4 a = uUnview * vec4(p, 0.0, 1.0), b = uUnview * vec4(p, 0.9, 1.0); dir = b.xyz / b.w - a.xyz / a.w; gl_Position = vec4(p, 0.999999, 1.0); }`;

const SKY = t => HEAD + ART(t) + `
in vec3 dir;
out vec4 result;
float N(vec2 p, int ch) { vec4 v = textureLod(uNoise, p, 0.0); return ch == 0 ? v.b : v.g; }
float Cloud(vec2 p)
{
    vec2 q = p + uTime * vec2(0.0016, 0.0007);
    return textureLod(uNoise, q * 0.9, 1.0).b * 0.55 + N(q * 2.3 + 0.31, 0) * 0.3 + N(q * 5.1 + 0.77, 1) * 0.15;
}
float Skyline(float around, float up, float wide, float tall, float seed, out float lit)
{
    float at = around * wide, cell = floor(at), within = at - cell;
    vec2 h = Hash2(vec2(cell, seed));
    float roof = tall * (0.25 + 0.75 * h.x * h.x), girth = 0.30 + 0.2 * h.y, shoulder = abs(within - 0.5) > girth * 0.55 ? 0.78 : 1.0;
    float inside = step(abs(within - 0.5), girth) * step(up, roof * shoulder), low = step(up, tall * (0.16 + 0.1 * Hash(vec2(floor(at * 2.3), seed + 5.0))));
    vec2 w = floor(vec2(at * 9.0, up / tall * 60.0));
    lit = step(0.66, Hash(w + seed * 7.0)) * inside * step(0.0, up) * step(0.35, fract(at * 9.0)) * step(0.4, fract(up / tall * 60.0));
    return max(inside, low);
}
vec3 Stars(vec3 d, float amount)
{
    vec3 cell = floor(d * 190.0), within = fract(d * 190.0) - 0.5;
    float star = Hash(cell.xy + cell.z * 37.0);
    return mix(vec3(0.7, 0.85, 1.0), vec3(1.0, 0.85, 0.65), Hash(cell.yz)) * step(1.0 - 0.015 * amount, star) * saturate(1.0 - dot(within, within) * 9.0) * (0.35 + 1.6 * pow(Hash(cell.zx), 4.0)) * (0.75 + 0.25 * sin(uTime * 2.0 + star * 900.0));
}
void main()
{
    vec3 d = normalize(dir), c = Sky(d);
    float up = max(d.y, 0.0), toward = dot(d, SunDir), side = saturate(toward * 0.5 + 0.5), around = atan(d.x, d.z);
#if THEME == 0
    c += Stars(d, 1.0) * smoothstep(0.16, 0.6, up) * (1.0 - side * 0.8) * 1.1;
    float disc = smoothstep(0.99925, 0.99955, toward);
    vec2 sheet = d.xz / (up + 0.11);
    float thick = Cloud(sheet * 0.11), beyond = Cloud(sheet * 0.11 + SunDir.xz * 0.012);
    float cover = smoothstep(0.50, 0.70, thick) * smoothstep(0.015, 0.10, up) * (1.0 - smoothstep(0.55, 0.95, up) * 0.6), edge = saturate((thick - beyond) * 9.0 + 0.45);
    vec3 lit = mix(vec3(0.30, 0.095, 0.24), vec3(2.3, 0.74, 0.28), side * side * side) * (0.25 + 0.95 * edge), shade = mix(vec3(0.040, 0.028, 0.085), vec3(0.30, 0.085, 0.13), side * side);
    c += vec3(9.0, 4.6, 1.9) * disc * (1.0 - cover * 0.6);
    c = mix(c, mix(lit, shade, smoothstep(0.56, 0.80, thick)), cover * 0.88);
    float w1, w2, back = Skyline(around, d.y + 0.004, 30.0, 0.125, 1.0, w1);
    vec3 haze = Sky(normalize(vec3(d.x, 0.03, d.z)));
    c = mix(c, haze * 0.60 + vec3(0.012, 0.010, 0.03) + vec3(0.9, 0.52, 0.26) * w1 * 0.16, back);
    float front = Skyline(around + 0.7, d.y + 0.006, 21.0, 0.085, 2.0, w2);
    c = mix(c, haze * 0.30 + vec3(0.014, 0.011, 0.03) + mix(vec3(0.9, 0.55, 0.28), vec3(0.3, 0.6, 1.0), step(0.6, Hash(vec2(floor(around * 21.0))))) * w2 * 0.34, front);
    c = mix(c, haze * 0.55, smoothstep(0.035, -0.03, d.y) * 0.75);
#elif THEME == 1
    vec2 sheet = d.xz / (up + 0.16);
    float thick = Cloud(sheet * 0.10), roll = Cloud(sheet * 0.23 + 0.4);
    vec3 town = Sky(normalize(vec3(d.x, 0.02, d.z)));
    c = mix(c, c * 0.45 + mix(vec3(0.030, 0.052, 0.068), town, 0.55 * smoothstep(0.75, 0.05, up)) * 0.62 * (1.0 - smoothstep(0.40, 0.62, thick)), smoothstep(0.02, 0.16, up) * 0.85);
    c *= 0.65 + 0.75 * roll;
    // Lightning inside the cloud, out at sea.
    float bolt = exp(-pow((d.x + 0.35) * 3.0, 2.0) - pow((d.y - 0.27) * 4.6, 2.0)) * step(0.0, d.z);
    c += vec3(0.42, 0.50, 0.72) * bolt * (0.35 + 1.0 * smoothstep(0.40, 0.70, roll)) * uFlash;
    float zig = d.x + 0.33 + 0.035 * (textureLod(uNoise, vec2(d.y * 0.9, 0.3), 0.0).g - 0.5) * 6.0 * 0.45 + 0.05 * (textureLod(uNoise, vec2(d.y * 3.1, 0.7), 0.0).g - 0.5);
    c += vec3(5.0, 5.6, 7.5) * smoothstep(0.0032, 0.0008, abs(zig)) * step(0.0, d.y) * step(d.y, 0.30) * step(0.0, d.z) * uFlash;
    float w1, shore = Skyline(around, d.y + 0.002, 26.0, 0.060, 4.0, w1), here = smoothstep(0.35, 0.75, dot(normalize(vec3(d.x, 0.0, d.z)), normalize(vec3(0.75, 0.0, 0.66))) * 0.5 + 0.5);
    c = mix(c, town * 0.35 + mix(mix(vec3(1.0, 0.62, 0.30), vec3(1.0, 0.12, 0.55), step(0.4, Hash(vec2(floor(around * 26.0))))), vec3(0.2, 0.9, 1.0), step(0.7, Hash(vec2(floor(around * 26.0))))) * w1 * 0.55, shore * here);
#elif THEME == 2
    float dawn = saturate(dot(normalize(vec3(d.x, 0.0, d.z) + 1e-5), normalize(vec3(SunDir.x, 0.0, SunDir.z))) * 0.5 + 0.5);
    c += Stars(d, 1.2) * smoothstep(0.25, 0.7, up) * (1.0 - dawn) * 0.8; // the last ones
    vec3 moon = normalize(vec3(-0.62, 0.30, -0.42)); float full = dot(d, moon);
    c += vec3(0.75, 0.78, 0.85) * smoothstep(0.99950, 0.99966, full) * (0.45 + 0.75 * textureLod(uNoise, d.xy * 9.0, 0.0).b) * 0.7;
    c += vec3(22.0, 11.0, 5.0) * smoothstep(0.99925, 0.99960, toward);
    vec2 sheet = vec2(dot(d.xz, vec2(0.90, 0.44)), dot(d.xz, vec2(-0.44, 0.90)) * 0.42) / (up + 0.10);
    float thick = Cloud(sheet * 0.13), beyond = Cloud(sheet * 0.13 + vec2(0.012, 0.0)), cover = smoothstep(0.50, 0.70, thick) * smoothstep(0.03, 0.12, up) * (1.0 - smoothstep(0.55, 0.95, up) * 0.7), edge = saturate((thick - beyond) * 9.0 + 0.5);
    vec3 lit = mix(vec3(0.85, 0.36, 0.52), vec3(2.6, 1.05, 0.50), side * side) * (0.35 + 0.9 * edge), shade = mix(vec3(0.20, 0.17, 0.38), vec3(0.70, 0.30, 0.36), side * side);
    c = mix(c, mix(lit, shade, smoothstep(0.58, 0.82, thick)), cover * 0.85);
    // Range behind range.
    vec3 low = Sky(normalize(vec3(d.x, 0.04, d.z)));
    for (int k = 0; k < 3; k++)
    {
        float q = around * (2.2 + float(k) * 1.3) + float(k) * 3.7, ridge = (0.155 - 0.036 * float(k)) * (0.35 + 0.65 * textureLod(uNoise, vec2(q * 0.060, 0.17 + float(k) * 0.3), 0.0).b + 0.35 * abs(fract(q * 1.3 + textureLod(uNoise, vec2(q * 0.3, 0.6), 0.0).g * 0.6) - 0.5));
        float snow = smoothstep(0.35, 0.65, textureLod(uNoise, vec2(q * 0.35 + d.y * 1.5, d.y * 3.0), 0.0).g);
        c = mix(c, mix(low * 0.72, mix(vec3(0.150, 0.165, 0.330), vec3(0.95, 0.42, 0.36), (1.0 - dawn) * smoothstep(0.35, 0.9, d.y / max(ridge, 0.01)) * 0.8) + 0.06 * snow, 0.40 + 0.2 * float(k)), smoothstep(ridge + 0.0015, ridge - 0.0015, d.y));
    }
#elif THEME == 3
    vec2 sheet = d.xz / (up + 0.13);
    float thick = Cloud(sheet * 0.17 + 0.2), beyond = Cloud(sheet * 0.17 + 0.2 + SunDir.xz * 0.016);
    float cover = smoothstep(0.545, 0.66, thick) * smoothstep(0.02, 0.12, up), edge = saturate((thick - beyond) * 8.0 + 0.55);
    c += vec3(26.0, 20.0, 12.0) * smoothstep(0.99930, 0.99965, toward);
    c = mix(c, mix(vec3(0.62, 0.62, 0.72), vec3(2.1, 1.78, 1.42), edge), cover * 0.86);
    vec3 low = Sky(normalize(vec3(d.x, 0.03, d.z)));
    for (int k = 0; k < 2; k++)
    {
        float q = around * (3.0 + float(k) * 1.9) + float(k) * 5.1, a = textureLod(uNoise, vec2(q * 0.05, 0.31 + float(k) * 0.23), 0.0).b;
        float ridge = (0.050 - 0.016 * float(k)) * (0.25 + 0.95 * smoothstep(0.48, 0.53, a) + 0.45 * smoothstep(0.60, 0.63, a) + 0.1 * textureLod(uNoise, vec2(q * 0.4, 0.8), 0.0).g);
        c = mix(c, mix(low, vec3(0.46, 0.20, 0.17), 0.42 + 0.25 * float(k)), smoothstep(ridge + 0.001, ridge - 0.001, d.y));
    }
#else
    vec3 axis = normalize(vec3(0.35, 0.62, 0.70));
    float band = exp(-pow(dot(d, axis) * 3.4, 2.0)), dust = textureLod(uNoise, vec2(atan(d.x, d.z) * 0.32, d.y * 0.6), 0.0).b * 0.6 + textureLod(uNoise, vec2(d.x * 1.1 + d.z, d.y * 1.7) * 0.9, 0.0).g * 0.4;
    c += mix(vec3(0.030, 0.040, 0.075), vec3(0.120, 0.085, 0.080), dust) * band * smoothstep(0.30, 0.75, dust) * 1.3;
    c += Stars(d, 2.2 + 5.0 * band) * 1.7;
    vec4 e = Earth(d);
    c = mix(c + e.rgb, e.rgb, e.a);
    c += vec3(60.0, 56.0, 50.0) * smoothstep(0.99955, 0.99975, toward) + vec3(1.0, 0.92, 0.8) * (pow(side, 5000.0) * 3.0);
#endif
    result = vec4(Out(c), 1.0);
}`.replace('in vec3 dir;', 'in vec3 dir;\nuniform float uFlash;');

// Rain, snow and dust: a box of drops that goes along with the camera.
const WEATHER_VERT = HEAD + `
uniform mat4 uView;
uniform vec3 uEye, uFall, uDrift;
uniform float uTime, uSize, uKind;
out vec2 uv;
out float fade;
float H(float n) { return fract(sin(n * 12.9898) * 43758.5453); }
void main()
{
    float id = float(gl_InstanceID);
    vec3 box = vec3(uKind == 0.0 ? 46.0 : 60.0), p = vec3(H(id + 0.1), H(id + 0.37), H(id + 0.71)) * box + uFall * uTime;
    if (uKind > 0.5) p += vec3(sin(uTime * 1.3 + id), 0.0, cos(uTime * 1.1 + id * 1.7)) * 0.6;
    p = mod(p - uEye, box) - box * 0.5 + uEye;
    vec3 way = uKind == 0.0 ? (uFall - uDrift) * 0.016 : uKind == 1.0 ? -uDrift * 0.0045 + uFall * 0.002 : -uDrift * 0.004;
    float size = uSize * (0.6 + 0.8 * H(id + 0.9));
    float off = length(p - uEye); size = max(size, off * 0.0011);
    vec3 to = normalize(uEye - p), across = normalize(cross(length(way) > 0.001 ? way : vec3(0.0, 1.0, 0.0), to));
    vec2 c = vec2(float(gl_VertexID % 2), float(gl_VertexID / 2));
    if (length(way) < size * 2.0) way = normalize(way + vec3(0.0, 0.0001, 0.0)) * size * 2.0;
    vec3 world = p + across * (c.x * 2.0 - 1.0) * size + way * (c.y - 0.5);
    uv = c;
    fade = smoothstep(2.5, 6.0, off) * (1.0 - smoothstep(box.x * 0.3, box.x * 0.5, off));
    gl_Position = uView * vec4(world, 1.0);
}`;
const WEATHER = HEAD + `
in vec2 uv;
in float fade;
uniform vec3 uTint;
out vec4 result;
void main() { vec2 e = clamp(uv * 2.0 - 1.0, -1.0, 1.0); float a = (1.0 - e.x * e.x) * (1.0 - e.y * e.y) * fade; result = vec4(uTint * a, a * 0.25); }`;

const DEPTH_FRAG = HEAD + `void main() {}`;

const FULL_VERT = HEAD + `out vec2 uv; void main() { vec2 p = vec2(float(gl_VertexID % 2) * 2.0, float(gl_VertexID / 2) * 2.0); uv = p; gl_Position = vec4(p * 2.0 - 1.0, 0.0, 1.0); }`;
const POST = {
  head: HEAD + `in vec2 uv; out vec4 result; uniform sampler2D uTex, uDepth, uBloomTex, uShade, uRays; uniform vec2 uPixel; uniform vec4 uA, uB, uC; uniform vec3 uDark, uLight; uniform float uTime;
#define saturate(x) clamp(x, 0.0, 1.0)
vec3 Box(vec2 uv, float r) { vec2 d = uPixel * r; return (texture(uTex, uv + vec2(-d.x, -d.y)).rgb + texture(uTex, uv + vec2(d.x, -d.y)).rgb + texture(uTex, uv + vec2(-d.x, d.y)).rgb + texture(uTex, uv + d).rgb) * 0.25; }
float Ahead(vec2 uv) { float z = texture(uDepth, uv).r * 2.0 - 1.0; return 2.0 * 0.3 * 4500.0 / (4500.3 - z * 4499.7); }
`,
  bright: `void main() { vec3 c = min(Box(uv, 1.0), 4.0); float peak = max(c.r, max(c.g, c.b)); result = vec4(c * saturate((peak - uA.x) / max(1.0 - uA.x, 0.001)), 1.0); }`,
  down: `void main() { result = vec4(Box(uv, 1.0), 1.0); }`,
  up: `void main() { result = vec4(Box(uv, 0.5) * 0.75, 1.0); }`,
  occlude: `
vec3 Spot(vec2 uv, float z) { return vec3((uv * 2.0 - 1.0) * uA.xy * z, z); }
void main()
{
    float z = Ahead(uv);
    if (z > 90.0) { result = vec4(1.0); return; }
    vec3 p = Spot(uv, z); vec2 e = uA.zw;
    float zl = Ahead(uv - vec2(e.x, 0.0)), zr = Ahead(uv + vec2(e.x, 0.0)), zd = Ahead(uv - vec2(0.0, e.y)), zu = Ahead(uv + vec2(0.0, e.y));
    vec3 across = abs(zr - z) < abs(z - zl) ? Spot(uv + vec2(e.x, 0.0), zr) - p : p - Spot(uv - vec2(e.x, 0.0), zl), up = abs(zu - z) < abs(z - zd) ? Spot(uv + vec2(0.0, e.y), zu) - p : p - Spot(uv - vec2(0.0, e.y), zd);
    vec3 n = normalize(cross(up, across));
    if (dot(n, p) > 0.0) n = -n;
    float turn = fract(52.9829189 * fract(dot(floor(uv / e * 0.5), vec2(0.06711056, 0.00583715)))) * 6.2831853, reach = min(0.6 / (z * uA.y * 2.0), 0.16), sum = 0.0;
    for (int k = 0; k < 12; k++)
    {
        float a = turn + float(k) * 2.39996, r = (float(k) + 0.6) / 12.0;
        vec2 at = uv + vec2(cos(a) * uA.y / uA.x, sin(a)) * r * reach;
        vec3 v = Spot(at, Ahead(at)) - p;
        float far2 = dot(v, v);
        sum += max(0.0, dot(v, n) - 0.012 - z * 0.0015) / (far2 + 0.02) * saturate(1.0 - far2 / 0.6);
    }
    float open = saturate(1.0 - sum * 0.095);
    result = vec4(vec3(mix(open * open, 1.0, saturate(z / 60.0 - 0.35))), 1.0);
}`,
  smooth: `void main() { float z = Ahead(uv), sum = texture(uTex, uv).r, all = 1.0; for (int k = 1; k < 4; k++) for (int s = -1; s < 2; s += 2) { vec2 at = uv + uA.xy * float(k * s); float w = saturate(1.0 - abs(Ahead(at) - z) / (0.02 + z * 0.025)); sum += texture(uTex, at).r * w; all += w; } result = vec4(vec3(sum / all), 1.0); }`,
  sky: `void main() { float open = texture(uDepth, uv).r > 0.99999 ? 1.0 : 0.0; vec2 away = (uv - uA.xy) * vec2(uA.w, 1.0), rim = saturate(min(uv, 1.0 - uv) * 12.0); result = vec4(min(Box(uv, 1.0), 2.0) * open * saturate(1.0 - length(away) * 1.1) * rim.x * rim.y, 1.0); }`,
  shafts: `void main() { vec2 d = (uA.xy - uv) * uB.x; vec3 c = vec3(0.0); float w = 1.0, sum = 0.0; for (int k = 0; k < 8; k++) { c += texture(uTex, uv + d * float(k)).rgb * w; sum += w; w *= 0.9; } result = vec4(c / sum, 1.0); }`,
  final: `
// uA: bloom, vignette, saturation, contrast. uB: rush, occlusion, shafts, grain. uC: fringe
void main()
{
    vec3 c = texture(uTex, uv).rgb;
    vec2 off = uv - 0.5;
    if (uC.x > 0.0) { vec2 split = off * dot(off, off) * uC.x * 0.06; c.r = texture(uTex, uv + split).r; c.b = texture(uTex, uv - split).b; }
    if (uB.x > 0.0) { vec2 pull = off * dot(off, off) * uB.x * 0.045; for (int k = 1; k < 5; k++) c += texture(uTex, uv - pull * float(k)).rgb; c *= 0.2; }
    float lit = dot(c, vec3(0.299, 0.587, 0.114));
    c *= mix(1.0, texture(uShade, uv).r, uB.y * (1.0 - 0.45 * saturate(lit * 1.3)));
    c += texture(uBloomTex, uv).rgb * uA.x * (1.0 - saturate(c) * 0.6);
    c += texture(uRays, uv).rgb * uB.z * (1.0 - saturate(c) * 0.7);
    c = mix(vec3(dot(c, vec3(0.299, 0.587, 0.114))), c, uA.z);
    vec3 s = saturate(c);
    c = mix(c, s * s * (3.0 - 2.0 * s), uA.w);
    c *= mix(uDark, uLight, smoothstep(0.0, 0.55, dot(saturate(c), vec3(0.299, 0.587, 0.114))));
    c *= 1.0 - uA.y * smoothstep(0.12, 0.62, dot(off, off) * 1.3);
    c += (fract(sin(dot(floor(gl_FragCoord.xy * 0.75) + fract(uTime * 7.0) * 61.0, vec2(12.9898, 78.233))) * 43758.5453) - 0.5) * uB.w * 0.075 * (1.0 - saturate(c) * 0.7);
    result = vec4(c, 1.0);
}`,
};

if (typeof module !== 'undefined') module.exports = { THEMES };
