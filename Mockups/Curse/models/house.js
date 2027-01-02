// Made by build.js from CurseLit.cginc. Not to be edited.
const HOUSE = "#define saturate(x) clamp(x, 0.0, 1.0)\n\
uniform int look;\n\
float ArtHash(vec2 p)\n\
{\n\
    vec3 q = fract(vec3(p.x, p.y, p.x) * 0.1031);\n\
    q += dot(q, q.yzx + 33.33);\n\
    return fract((q.x + q.y) * q.z);\n\
}\n\
\n\
float ArtNoise(vec2 p)\n\
{\n\
    vec2 i = floor(p), f = p - i;\n\
    f = f * f * (3.0 - 2.0 * f);\n\
    return mix(mix(ArtHash(i), ArtHash(i + vec2(1.0, 0.0)), f.x), mix(ArtHash(i + vec2(0.0, 1.0)), ArtHash(i + vec2(1.0, 1.0)), f.x), f.y);\n\
}\n\
\n\
/// Turned as well as doubled between octaves, so the grid never shows.\n\
vec2 ArtTurn(vec2 p) { return vec2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6); }\n\
\n\
float ArtFbm3(vec2 p)\n\
{\n\
    float s = ArtNoise(p) * 0.5; p = ArtTurn(p);\n\
    s += ArtNoise(p) * 0.25; p = ArtTurn(p);\n\
    return (s + ArtNoise(p) * 0.125) / 0.875;\n\
}\n\
\n\
float ArtFbm5(vec2 p)\n\
{\n\
    float s = ArtNoise(p) * 0.5; p = ArtTurn(p);\n\
    s += ArtNoise(p) * 0.25; p = ArtTurn(p);\n\
    s += ArtNoise(p) * 0.125; p = ArtTurn(p);\n\
    s += ArtNoise(p) * 0.0625; p = ArtTurn(p);\n\
    return (s + ArtNoise(p) * 0.03125) / 0.96875;\n\
}\n\
\n\
\n\
vec3 ArtLinear(vec3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }\n\
\n\
\n\
struct ArtMatter\n\
{\n\
    vec3 albedo;  // linear\n\
    vec3 normal;\n\
    float rough;\n\
    float metal;\n\
    float ao;\n\
    vec3 glow;    // light it gives off\n\
    float thin;     // 0..1: how much light passes through (cloth, leaves, skin)\n\
};\n\
\n\
\n\
// Everything in the haunted house, and the light in it. Needs ArenaArt.cginc. Plain enough to be read as GLSL as well.\n\
//\n\
// The lamps hang still: what each can see was worked out beforehand (Scripts/Scenarios/TheCurse/Shade.cs), as a map of the\n\
// house from above. The two candles move: for those there's a picture of how far their light gets in every direction.\n\
\n\
\n\
\n\
#define CURSE_LAMPS 16\n\
#define CURSE_TALL 3.3\n\
\n\
uniform sampler2D _CurseShade;          // r: how much of a lamp the floor sees, g: a metre up, a: above furniture, b: the door the light comes through\n\
uniform sampler2D _CurseRay;            // round each candle. r: 1 / distance to a wall, a and g: 1 / where something low starts and ends, b: its height\n\
uniform vec4 _CurseLamp[CURSE_LAMPS];  // xyz: where, w: how far it reaches (0: there is none)\n\
uniform vec4 _CurseLight[CURSE_LAMPS]; // rgb: its light at this moment, w: how high it burns\n\
uniform vec4 _CurseRoom[CURSE_LAMPS];  // the room it's in: smallest x and z, largest x and z\n\
uniform vec4 _CurseDoor[4];           // how open each door is, four to a row\n\
uniform vec4 _CurseCandle[2];         // xyz: where, w: how far it reaches\n\
uniform vec4 _CurseCandleLight[2];    // the same\n\
uniform vec4 _CurseBody[3];           // whoever walks about. xy: where, z: how wide, w: how tall\n\
uniform vec4 _CurseMoon;              // rgb: what comes in at the windows, w: lightning\n\
uniform vec4 _CurseWindow[20];        // x: which wall, y: where along it, z: 1 if there is one\n\
uniform vec4 _CurseAir;               // rgb: what the dark looks like far away, w: per metre\n\
uniform vec4 _CurseTime;              // x: seconds, y: what the clock says (hours)\n\
\n\
uniform vec4 _Haunt;                  // x: how far the curse has crept up, y: how much has faded away, z: a pale light of its own, w: 1 for hands held at half size\n\
\n\
/// The colour of a flame, as bright as it burns at the moment.\n\
vec3 CurseBurn(vec4 light) { return light.rgb / max(max(light.r, light.g), 0.001) * light.w; }\n\
\n\
/// How bumpy a surface is, from its height at each pixel.\n\
vec3 CurseBump(vec3 p, vec3 n, float h)\n\
{\n\
    vec3 px = dFdx(p), py = dFdy(p);\n\
    vec3 a = cross(py, n), b = cross(n, px);\n\
    float d = dot(px, a);\n\
    vec3 g = (d < 0.0 ? -1.0 : 1.0) * (dFdx(h) * a + dFdy(h) * b);\n\
    return normalize(abs(d) * n - g + n * 0.0000001);\n\
}\n\
\n\
/// Wood grain: x runs along it.\n\
float CurseGrain(vec2 at)\n\
{\n\
    float bend = ArtNoise(at * vec2(0.9, 5.0)) * 0.5;\n\
    return ArtNoise(vec2(at.x * 1.6, at.y * 46.0 + bend * 9.0)) * 0.6 + ArtNoise(vec2(at.x * 5.0, at.y * 130.0)) * 0.4;\n\
}\n\
\n\
/// Old damask: a flower in a frame of two waving stems, every other column half a step up. 0 to 1.\n\
float CurseDamask(vec2 at)\n\
{\n\
    vec2 q = at / vec2(0.40, 0.62);\n\
    q.y += 0.5 * mod(floor(q.x) + 64.0, 2.0);\n\
    q = (fract(q) - 0.5) * 2.0;\n\
    q.x = abs(q.x);\n\
    // The frame.\n\
    float wave = 0.80 - 0.42 * cos(q.y * 3.14159), rim = abs(q.x - (1.22 - wave));\n\
    float frame = smoothstep(0.075, 0.045, rim) * smoothstep(0.012, 0.03, abs(rim - 0.026));\n\
    // Petals that fan out from a stem, and a pair of leaves.\n\
    vec2 f = q - vec2(0.0, 0.02);\n\
    float turn = atan(f.x, f.y), far = length(f * vec2(1.25, 0.95));\n\
    float petal = smoothstep(0.03, -0.03, far - (0.29 + 0.17 * abs(cos(turn * 3.5))) * smoothstep(3.3, 1.2, turn));\n\
    float gap = smoothstep(0.02, 0.06, abs(fract(turn * 1.1141 + 0.5) - 0.5) * far * 2.0) * smoothstep(0.09, 0.12, far);\n\
    float heart = smoothstep(0.075, 0.05, far);\n\
    vec2 l = q - vec2(0.20, -0.52);\n\
    l = vec2(l.x * 0.6 + l.y * 0.8, l.y * 0.6 - l.x * 0.8);\n\
    float leaf = smoothstep(0.03, -0.03, length(l * vec2(1.0, 2.6)) - 0.22) * smoothstep(0.0, 0.03, abs(l.y) - 0.004);\n\
    float stem = smoothstep(0.035, 0.015, q.x) * step(q.y, 0.0) * step(-0.82, q.y);\n\
    return saturate(max(max(frame, petal * gap), max(heart, max(leaf, stem))));\n\
}\n\
\n\
/// A face in oils, so dark that there isn't much left of it. at: 0 to 1 both ways.\n\
vec3 CursePortrait(vec2 at, float seed)\n\
{\n\
    vec2 q = at - vec2(0.5, 0.60);\n\
    vec3 c = mix(vec3(0.035, 0.026, 0.018), vec3(0.11, 0.075, 0.04), saturate(1.0 - length(q) * 1.5) * (0.5 + ArtFbm3(at * 5.0 + seed * 9.0)));\n\
    if (seed > 0.8)\n\
    {\n\
        // A house on a hill.\n\
        float hill = 0.32 + 0.12 * sin(at.x * 3.0 + 1.0);\n\
        c = mix(vec3(0.10, 0.10, 0.07), vec3(0.22, 0.17, 0.08), saturate(at.y + 0.3 * ArtFbm3(at * 4.0)));\n\
        float roof = step(abs(at.x - 0.5), 0.13) * step(at.y, 0.56 + 0.10 * (1.0 - abs(at.x - 0.5) * 7.0));\n\
        c = mix(c, vec3(0.02, 0.017, 0.015), max(roof, smoothstep(0.01, -0.01, at.y - hill)));\n\
        return c + vec3(0.5, 0.35, 0.08) * step(length((at - vec2(0.46, 0.50)) * vec2(1.0, 0.6)), 0.014);\n\
    }\n\
    // Shoulders, neck, face, hair.\n\
    float cloth = smoothstep(0.02, -0.02, length((at - vec2(0.5, -0.12)) * vec2(0.95, 1.0)) - 0.42);\n\
    vec3 dress = mix(vec3(0.05, 0.012, 0.014), vec3(0.014, 0.022, 0.04), step(0.4, seed));\n\
    c = mix(c, dress * (0.6 + ArtNoise(at * 30.0)), cloth);\n\
    vec3 skin = mix(vec3(0.30, 0.22, 0.14), vec3(0.09, 0.055, 0.035), smoothstep(-0.10, 0.13, q.x));\n\
    c = mix(c, skin * 0.7, smoothstep(0.01, -0.01, max(abs(q.x) - 0.045, max(q.y, -q.y - 0.33))));\n\
    float hair = smoothstep(0.02, -0.02, length((q - vec2(0.0, 0.035)) * vec2(1.0, 0.82)) - 0.165);\n\
    c = mix(c, vec3(0.018, 0.013, 0.010), hair);\n\
    float face = smoothstep(0.012, -0.012, length(q * vec2(1.25, 0.95)) - 0.135);\n\
    c = mix(c, skin, face);\n\
    vec2 e = vec2(abs(q.x) - 0.046, q.y - 0.02);\n\
    c = mix(c, vec3(0.012, 0.008, 0.006), smoothstep(0.036, 0.018, length(e * vec2(0.9, 1.25)))); // no eyes left\n\
    c = mix(c, vec3(0.012, 0.008, 0.006), 0.8 * smoothstep(0.010, 0.002, abs(e.x + 0.004 * sin(q.y * 60.0))) * step(e.y, 0.0) * smoothstep(-0.16, -0.02, e.y));\n\
    c = mix(c, skin * 0.45, smoothstep(0.004, 0.0, max(abs(q.x) - 0.030, abs(q.y + 0.075 + q.x * q.x * 5.0) - 0.003)));\n\
    return c;\n\
}\n\
\n\
/// What a surface is like, before any light falls on it. blur: how much uv changes from one pixel to the next.\n\
void CurseStuff(float kind, vec2 uv, float more, vec3 p, inout ArtMatter m, inout float height, inout float wrap, float gloss, float blur)\n\
{\n\
    m.rough = mix(0.95, 0.12, gloss);\n\
    float dirt = ArtFbm3(p.xz * 0.9 + p.y * 0.7);\n\
    if (kind < 0.5) // plain\n\
    {\n\
        m.albedo *= 0.8 + 0.4 * ArtNoise(uv * 9.0 + p.xz * 3.0);\n\
    }\n\
    else if (kind < 1.5) // wood\n\
    {\n\
        float g = CurseGrain(uv);\n\
        m.albedo *= 0.55 + 0.75 * g;\n\
        m.rough = saturate(m.rough + 0.16 * (0.5 - g));\n\
        height = g * 0.0009;\n\
    }\n\
    else if (kind < 2.5) // floorboards\n\
    {\n\
        float row = floor(uv.y / 0.17), shift = ArtHash(vec2(row, 3.0)) * 2.3;\n\
        vec2 board = vec2(fract((uv.x + shift) / 2.3) * 2.3, fract(uv.y / 0.17) * 0.17);\n\
        float which = ArtHash(vec2(row, floor((uv.x + shift) / 2.3) + 7.0));\n\
        float g = CurseGrain(vec2(uv.x + which * 9.0, uv.y));\n\
        float edge = min(min(board.y, 0.17 - board.y), min(board.x, 2.3 - board.x));\n\
        float soft = blur + 0.0008;\n\
        float gap = smoothstep(0.0012 + soft, 0.0012, edge) * saturate(0.0045 / soft);\n\
        float worn = smoothstep(0.45, 0.75, dirt);\n\
        m.albedo *= (0.55 + 0.6 * which) * (0.6 + 0.65 * g) * mix(1.0, 0.62, worn);\n\
        m.albedo *= 1.0 - 0.9 * gap;\n\
        m.rough = saturate(m.rough + 0.38 * worn + 0.18 * (0.5 - g));\n\
        height = g * 0.0009 + smoothstep(0.0, 0.012, edge) * 0.0022 + (which - 0.5) * 0.001;\n\
    }\n\
    else if (kind < 3.5) // wallpaper\n\
    {\n\
        float d = CurseDamask(uv);\n\
        float old = ArtFbm5(p.xz * 0.8 + vec2(p.y * 0.9, 3.1));\n\
        vec3 faded = mix(m.albedo, dot(m.albedo, vec3(0.33, 0.4, 0.27)) * vec3(1.25, 1.0, 0.68), 0.35 + 0.4 * old);\n\
        m.albedo = faded * mix(0.72, 1.35, d) * (0.75 + 0.5 * old);\n\
        m.rough = mix(0.86, 0.6, d);\n\
        height = d * 0.0012;\n\
        // Water has come down from the ceiling.\n\
        float run = ArtNoise(vec2(uv.x * 7.0, uv.y * 0.35 + 4.0)) * 0.7 + ArtNoise(vec2(uv.x * 23.0, uv.y * 0.8)) * 0.3;\n\
        float wet = smoothstep(0.55, 0.85, run + (uv.y - 2.7) * 0.30);\n\
        m.albedo *= mix(vec3(1.0, 1.0, 1.0), vec3(0.42, 0.33, 0.22), wet);\n\
        // Some of it has come off.\n\
        float torn = ArtFbm5(vec2(uv.x * 1.3, uv.y * 0.9) + 21.0);\n\
        float off = smoothstep(0.655, 0.668, torn), curl = smoothstep(0.63, 0.66, torn) - off;\n\
        m.albedo = mix(m.albedo, vec3(0.24, 0.21, 0.17) * (0.6 + 0.6 * ArtFbm3(uv * 7.0)), off);\n\
        m.albedo *= 1.0 + 0.9 * curl;\n\
        height += curl * 0.006 - off * 0.003;\n\
    }\n\
    else if (kind < 4.5) // plaster\n\
    {\n\
        float old = ArtFbm5(p.xz * 0.6 + p.y);\n\
        float crack = abs(ArtFbm5(p.xz * 1.1 + 9.0) - 0.5);\n\
        crack = smoothstep(0.012, 0.0, crack) * smoothstep(0.45, 0.6, ArtNoise(p.xz * 0.6 + 2.0));\n\
        m.albedo *= (0.55 + 0.75 * old) * (1.0 - 0.8 * crack);\n\
        m.albedo *= mix(vec3(1.0, 1.0, 1.0), vec3(0.55, 0.42, 0.27), smoothstep(0.55, 0.72, ArtFbm3(p.xz * 0.55 + 14.0)));\n\
        height = old * 0.004 - crack * 0.004;\n\
    }\n\
    else if (kind < 5.5) // a rug. uv from its middle, more: half as wide, gloss: half as deep / 4\n\
    {\n\
        vec2 size = vec2(more, gloss * 4.0), q = abs(uv);\n\
        float edge = min(size.x - q.x, size.y - q.y);\n\
        float band = step(0.09, edge) * step(edge, 0.30);\n\
        vec2 star = fract(uv / 0.42) - 0.5;\n\
        float flower = smoothstep(0.20, 0.17, length(star)) - smoothstep(0.10, 0.07, length(star)) + smoothstep(0.05, 0.03, abs(abs(star.x) - abs(star.y))) * step(length(star), 0.36) * 0.6;\n\
        float dots = step(0.5, fract((q.x + q.y) / 0.085)) * step(0.13, edge) * step(edge, 0.26);\n\
        float middle = smoothstep(0.02, 0.0, abs(length(uv / size * 1.25) - 0.75) - 0.03);\n\
        vec3 dark = m.albedo * 0.35, gold = vec3(0.30, 0.20, 0.08);\n\
        m.albedo = mix(m.albedo, dark, saturate(flower) * 0.8 * (1.0 - band));\n\
        m.albedo = mix(m.albedo, gold, middle * step(0.32, edge) * 0.8);\n\
        m.albedo = mix(m.albedo, dark, band);\n\
        m.albedo = mix(m.albedo, gold, dots * 0.8);\n\
        m.albedo = mix(m.albedo, gold * 0.7, step(edge, 0.03) * step(0.5, fract((q.x + q.y) / 0.02)));\n\
        m.albedo *= 0.45 + 0.9 * ArtFbm3(uv * 2.0 + 5.0);\n\
        float weave = ArtNoise(uv * vec2(260.0, 160.0));\n\
        m.albedo *= 0.75 + 0.5 * weave;\n\
        height = weave * 0.0012;\n\
        m.rough = 1.0; wrap = 0.25;\n\
    }\n\
    else if (kind < 6.5) // tiles. more: how big, below 0 if there are no black ones\n\
    {\n\
        float size = abs(more);\n\
        vec2 q = uv / size, c = floor(q), f = fract(q);\n\
        float dark = more < 0.0 ? 0.0 : mod(c.x + c.y + 400.0, 2.0), which = ArtHash(c + 3.0);\n\
        float edge = min(min(f.x, 1.0 - f.x), min(f.y, 1.0 - f.y)) * size, soft = blur + 0.0006;\n\
        float gap = smoothstep(0.002 + soft, 0.002, edge) * saturate(0.005 / soft);\n\
        vec2 v = uv * 2.4 + which * 17.0;\n\
        float vein = smoothstep(0.05, 0.0, abs(ArtFbm5(v) - 0.5)) * 0.5;\n\
        vec3 pale = m.albedo * (0.8 + 0.25 * which - vein * 0.5), black = m.albedo * 0.085 + vein * 0.05;\n\
        m.albedo = mix(pale, black, dark) * mix(1.0, 0.55, smoothstep(0.4, 0.8, dirt));\n\
        m.albedo *= 1.0 - 0.75 * gap;\n\
        m.rough = saturate(m.rough + 0.4 * smoothstep(0.4, 0.75, dirt) + 0.4 * gap);\n\
        height = smoothstep(0.0, 0.006, edge) * 0.0015 + (which - 0.5) * 0.0006 * uv.x;\n\
    }\n\
    else if (kind < 7.5) // metal\n\
    {\n\
        float old = ArtFbm3(p.xy * 8.0 + p.z * 9.0);\n\
        m.metal = 1.0 - 0.6 * smoothstep(0.5, 0.8, old);\n\
        m.albedo *= 0.55 + 0.6 * old;\n\
        m.rough = saturate(m.rough + 0.35 * old);\n\
    }\n\
    else if (kind < 8.5) // rows of books. uv.y: from the shelf up, more: a number for the row\n\
    {\n\
        float at = uv.x / 0.052 + more * 7.0, i = floor(at), x = fract(at);\n\
        float r = ArtHash(vec2(i, more * 13.0)), s = ArtHash(vec2(i + 31.0, more * 5.0));\n\
        float tall = 0.19 + 0.075 * r, lean = step(0.93, s);\n\
        vec3 c = mix(vec3(0.10, 0.028, 0.018), vec3(0.03, 0.055, 0.035), step(0.3, r));\n\
        c = mix(c, vec3(0.028, 0.030, 0.06), step(0.55, r));\n\
        c = mix(c, vec3(0.12, 0.075, 0.035), step(0.72, r));\n\
        float round2 = sqrt(saturate(1.0 - (x * 2.0 - 1.0) * (x * 2.0 - 1.0)));\n\
        float gold = step(0.55, s) * (step(abs(uv.y - tall * 0.82), 0.004) + step(abs(uv.y - tall * 0.70), 0.003) + step(abs(uv.y - tall * 0.16), 0.004)) * step(0.15, round2);\n\
        m.albedo = c * (0.55 + 0.8 * s) * (0.35 + 0.65 * round2);\n\
        m.albedo = mix(m.albedo, vec3(0.45, 0.31, 0.10), saturate(gold));\n\
        m.albedo *= mix(0.6, 1.1, ArtFbm3(uv * 14.0));\n\
        float none = max(step(tall, uv.y), lean);\n\
        m.albedo *= 1.0 - 0.93 * none;\n\
        height = round2 * 0.006 * (1.0 - none);\n\
        m.rough = 0.62;\n\
    }\n\
    else if (kind < 9.5) // cloth. more: how much light gets through\n\
    {\n\
        float weave = ArtNoise(uv * 170.0);\n\
        m.albedo *= (0.86 + 0.28 * weave) * (0.68 + 0.5 * ArtFbm3(uv * 3.0 + 2.0));\n\
        m.rough = 1.0; wrap = 0.35;\n\
        m.thin = more;\n\
        height = weave * 0.0006;\n\
    }\n\
    else if (kind < 10.5) // skin. uv.x: how far from the fingertips, for what the curse does to it\n\
    {\n\
        wrap = 0.3; m.thin = 0.12;\n\
        m.albedo *= 0.86 + 0.28 * ArtNoise(p.xy * 40.0 + p.z * 40.0);\n\
        float raw = _Haunt.x * 1.25 - uv.x, crept = saturate(raw * 3.0) * step(0.001, _Haunt.x);\n\
        if (crept > 0.0)\n\
        {\n\
            vec2 v = vec2(uv.x * 26.0, uv.y * 62.0);\n\
            float net = abs(ArtFbm3(v) - 0.5);\n\
            float vein = smoothstep(0.085, 0.01, net), ember = smoothstep(0.020, 0.0, net) * smoothstep(0.35, 0.65, ArtNoise(v * 0.35 + _CurseTime.x * 0.4));\n\
            vec3 ash = dot(m.albedo, vec3(0.4, 0.4, 0.2)) * vec3(0.55, 0.60, 0.56);\n\
            m.albedo = mix(m.albedo, mix(ash, vec3(0.010, 0.011, 0.012), saturate(vein * 0.9 + smoothstep(0.55, 1.05, raw))), crept);\n\
            m.glow += vec3(0.06, 0.60, 0.20) * ember * crept * (0.6 + 0.4 * sin(_CurseTime.x * 3.0 - uv.x * 9.0));\n\
            height = -vein * 0.0012 * crept;\n\
        }\n\
    }\n\
    else if (kind < 11.5) // a lamp's glass. more: which\n\
    {\n\
        m.glow = m.albedo * CurseBurn(_CurseLight[int(more + 0.5)]) * 2.2;\n\
        m.albedo *= 0.5;\n\
    }\n\
    else if (kind < 12.5) // a window, and the night outside\n\
    {\n\
        vec2 r = vec2(uv.x * 62.0 + sin(uv.y * 5.0) * 0.3, uv.y * 2.2);\n\
        float fall = floor(r.x), speed = 0.5 + ArtHash(vec2(fall, 4.0));\n\
        float drop = fract(r.y * 0.6 + _CurseTime.x * speed + ArtHash(vec2(fall, 9.0)) * 7.0);\n\
        float wet = step(0.72, ArtHash(vec2(fall, 2.0))) * smoothstep(0.45, 0.1, abs(fract(r.x) - 0.5)) * smoothstep(0.0, 0.2, drop) * smoothstep(0.7, 0.2, drop);\n\
        float cloud = ArtFbm3(uv * vec2(1.7, 1.1) + vec2(_CurseTime.x * 0.03 + p.x + p.z, 0.0));\n\
        // Bare branches, that sway.\n\
        vec2 b = (uv + vec2(p.x + p.z, 0.0)) * vec2(2.1, 1.3) + 0.05 * sin(_CurseTime.x * 1.3 + uv.y * 2.0);\n\
        float twig = smoothstep(0.035, 0.010, abs(ArtFbm3(b) - 0.5)) * smoothstep(1.5, 0.3, uv.y);\n\
        m.glow = _CurseMoon.rgb * ((0.03 + 0.22 * cloud * cloud) * (0.6 + 0.4 * uv.y) * (1.0 - 0.8 * twig) + 0.10 * wet);\n\
        m.albedo = vec3(0.01, 0.012, 0.016);\n\
        m.rough = 0.1 + 0.2 * wet;\n\
    }\n\
    else if (kind < 13.5) // a painting. uv: 0 to 1\n\
    {\n\
        m.albedo = CursePortrait(uv, more);\n\
        height = ArtNoise(uv * 60.0) * 0.0004;\n\
        m.rough = 0.35;\n\
    }\n\
    else if (kind < 14.5) // hair\n\
    {\n\
        float strand = ArtNoise(vec2(uv.x * 2.0, uv.y * 420.0 + p.x * 90.0));\n\
        m.albedo *= 0.35 + 1.1 * strand;\n\
        m.rough = 0.42 + 0.3 * strand;\n\
        height = strand * 0.0012;\n\
    }\n\
    else if (kind < 15.5) // wax. uv.y: from 0 at the bottom to 1 at the flame, more: which candle\n\
    {\n\
        float top = uv.y * uv.y * uv.y;\n\
        m.glow = m.albedo * CurseBurn(_CurseCandleLight[int(more + 0.5)]) * (0.05 + 1.1 * top);\n\
        wrap = 0.4;\n\
    }\n\
    else if (kind < 16.5) // a flame. uv.y: 0 to 1 upwards, more: which candle, or 2 + which lamp\n\
    {\n\
        vec3 c = CurseBurn(more < 1.5 ? _CurseCandleLight[int(more + 0.5)] : _CurseLight[int(more - 1.5)]);\n\
        float inner = smoothstep(0.06, 0.4, uv.y) * smoothstep(1.0, 0.45, uv.y);\n\
        m.glow = c * 1.3 + (c * 0.8 + dot(c, vec3(0.07, 0.07, 0.07))) * inner * 2.2;\n\
        m.glow = mix(m.glow, dot(c, vec3(0.1, 0.1, 0.1)) * vec3(0.4, 0.8, 2.4), smoothstep(0.12, 0.0, uv.y) * 0.6);\n\
        m.albedo = vec3(0.0, 0.0, 0.0);\n\
    }\n\
    else if (kind > 17.5) // an eye that shines by itself\n\
    {\n\
        m.glow = m.albedo * _Haunt.z;\n\
        m.albedo *= 0.3; m.rough = 0.1;\n\
    }\n\
    else // the clock's face. uv: -1 to 1\n\
    {\n\
        float r = length(uv), turn = atan(uv.x, uv.y) / 6.2831853;\n\
        float hour = abs(fract(turn * 12.0 + 0.5) - 0.5) / 12.0 * 6.2831853 * r, minute = abs(fract(turn * 60.0 + 0.5) - 0.5) / 60.0 * 6.2831853 * r;\n\
        float ink = max(step(hour, 0.028) * step(0.66, r) * step(r, 0.88), step(minute, 0.010) * step(0.90, r) * step(r, 0.95));\n\
        ink = max(ink, step(abs(r - 0.96), 0.008));\n\
        vec2 big = vec2(sin(_CurseTime.y * 6.2831853), cos(_CurseTime.y * 6.2831853)), small = vec2(sin(_CurseTime.y * 0.5235988), cos(_CurseTime.y * 0.5235988));\n\
        float along = dot(uv, big), off = abs(uv.x * big.y - uv.y * big.x);\n\
        ink = max(ink, step(-0.08, along) * step(along, 0.86) * step(off, 0.026 * (1.05 - along)));\n\
        along = dot(uv, small); off = abs(uv.x * small.y - uv.y * small.x);\n\
        ink = max(ink, step(-0.08, along) * step(along, 0.56) * step(off, 0.045 * (0.85 - along)));\n\
        ink = max(ink, step(r, 0.045));\n\
        m.albedo = mix(vec3(0.62, 0.55, 0.40) * (0.75 + 0.4 * ArtFbm3(uv * 3.0)), vec3(0.02, 0.018, 0.015), ink);\n\
        m.rough = 0.3;\n\
    }\n\
}\n\
\n\
/// How much light gets past whoever stands between p and a lamp. skip: someone who doesn't count, or -1.\n\
float CurseBodies(vec3 p, vec3 lamp, float wide, float skip)\n\
{\n\
    float left = 1.0;\n\
    vec2 d = lamp.xz - p.xz;\n\
    float dd = max(dot(d, d), 0.0001), far = sqrt(dd);\n\
    for (int k = 0; k < 3; k++)\n\
    {\n\
        vec4 body = _CurseBody[k];\n\
        if (body.w <= 0.0 || abs(float(k) - skip) < 0.5) continue;\n\
        float t = dot(body.xy - p.xz, d) / dd;\n\
        if (t <= 0.0 || t >= 1.0) continue;\n\
        float off = length(body.xy - p.xz - d * t), y = p.y + (lamp.y - p.y) * t;\n\
        float soft = 0.05 + wide * t * far * 0.35;\n\
        float slim = body.z * (y > body.w - 0.35 ? 0.55 : 1.0); // a head on top\n\
        float here = smoothstep(slim - soft, slim + soft, off);\n\
        here = max(here, smoothstep(body.w - soft, body.w + soft, y));\n\
        // Not on themselves.\n\
        here = mix(1.0, here, smoothstep(body.z * 0.9, body.z * 1.7, t * far));\n\
        left = min(left, here);\n\
    }\n\
    return left;\n\
}\n\
\n\
/// Corners are darker.\n\
float CurseCorner(vec3 p, vec3 n, vec4 room)\n\
{\n\
    vec3 low = vec3(p.x - room.x, p.y, p.z - room.y), high = vec3(room.z - p.x, CURSE_TALL - p.y, room.w - p.z);\n\
    vec3 near = max(min(low, high) - vec3(0.12, 0.0, 0.12), 0.0);\n\
    vec3 dark = exp(-near * 3.2) * 0.42 * (1.0 - abs(n));\n\
    return (1.0 - dark.x) * (1.0 - dark.y) * (1.0 - dark.z);\n\
}\n\
\n\
/// What one light does to a surface. l: towards it, light: what arrives.\n\
vec3 CurseLit(ArtMatter m, vec3 v, vec3 l, vec3 light, float wrap)\n\
{\n\
    float nl = dot(m.normal, l), lit = saturate((nl + wrap) / (1.0 + wrap)), through = saturate(-nl * 0.7 + 0.3) * m.thin;\n\
    vec3 h = normalize(l + v);\n\
    float nh = saturate(dot(m.normal, h)), sharp = 2.0 / max(m.rough * m.rough * m.rough * m.rough, 0.0004);\n\
    float f = 0.04 + 0.96 * pow(1.0 - saturate(dot(h, v)), 5.0);\n\
    vec3 mirror = mix(vec3(f, f, f), m.albedo, m.metal);\n\
    float shine = pow(nh, sharp) * (sharp + 2.0) * 0.12 * saturate(nl * 4.0);\n\
    return light * (m.albedo * (1.0 - m.metal * 0.85) * (lit + through) + mirror * min(shine, 14.0) * saturate(nl));\n\
}\n\
\n\
/// Moonlight that falls in at the windows. It comes from the north west.\n\
float CurseMoonlight(vec3 p)\n\
{\n\
    vec3 d = vec3(-0.506, 0.590, 0.629); // towards the moon\n\
    float north = (9.88 - p.z) / d.z, west = (-13.88 - p.x) / d.x, t = min(north, west);\n\
    float wall = north < west ? 0.0 : 3.0;\n\
    vec3 at = p + d * t;\n\
    if (t < 0.0 || at.y < 0.85 || at.y > 2.65) return 0.0;\n\
    float along = north < west ? at.x : at.z, lit = 0.0, soft = 0.015 + t * 0.012;\n\
    for (int i = 0; i < 20; i++)\n\
    {\n\
        vec4 w = _CurseWindow[i];\n\
        if (w.z < 0.5 || abs(w.x - wall) > 0.5) continue;\n\
        float x = along - w.y;\n\
        if (abs(x) > 0.7) continue;\n\
        vec2 pane = vec2(fract(x / 0.55 + 1.0) - 0.5, fract((at.y - 0.95) / 0.533) - 0.5); // the bars between them\n\
        float bars = smoothstep(0.5, 0.5 - (0.035 + soft) / 0.55, abs(pane.x)) * smoothstep(0.5, 0.5 - (0.035 + soft) / 0.533, abs(pane.y));\n\
        lit += smoothstep(0.55 + soft, 0.55 - soft, abs(x)) * smoothstep(0.95 - soft, 0.95 + soft, at.y) * smoothstep(2.55 + soft, 2.55 - soft, at.y) * bars;\n\
    }\n\
    return lit;\n\
}\n\
\n\
//HOME\n\
/// The light one point sends to the eye.\n\
vec3 CurseSurface(vec3 p, vec3 eye, vec3 normal, vec4 uv, vec4 paint, float front)\n\
{\n\
    vec3 v = normalize(eye - p), n = normalize(normal) * front;\n\
    ArtMatter m;\n\
    m.albedo = ArtLinear(paint.rgb);\n\
    m.normal = n; m.rough = 0.8; m.metal = 0.0; m.ao = 1.0; m.glow = vec3(0.0, 0.0, 0.0); m.thin = 0.0;\n\
    float height = 0.0, wrap = 0.0;\n\
    if (look == 1) HomeStuff(uv.z, uv.xy, uv.w, p, m, wrap); else CurseStuff(uv.z, uv.xy, uv.w, p, m, height, wrap, paint.a, fwidth(uv.x) + fwidth(uv.y));\n\
    float far = length(eye - p);\n\
    m.normal = CurseBump(p, n, height * saturate(1.6 - far * 0.14));\n\
\n\
    vec3 light = m.glow, bounce = vec3(0.0, 0.0, 0.0);\n\
    float corner = 1.0, level = smoothstep(0.02, 0.6, p.y);\n\
    vec2 out2 = p.xz + n.xz * 0.14;\n\
    for (int i = 0; i < CURSE_LAMPS; i++)\n\
    {\n\
        vec4 lamp = _CurseLamp[i];\n\
        vec3 d = lamp.xyz - p;\n\
        float dd = dot(d, d);\n\
        if (lamp.w <= 0.0) continue;\n\
        vec4 room = _CurseRoom[i];\n\
        vec2 a = smoothstep(room.xy - 0.02, room.xy + 0.1, out2), b = smoothstep(room.zw + 0.02, room.zw - 0.1, out2);\n\
        float inside = a.x * a.y * b.x * b.y;\n\
        vec3 power = _CurseLight[i].rgb;\n\
        if (inside > 0.5) corner = min(corner, CurseCorner(p, n, room));\n\
        // What the walls send back.\n\
        bounce += power * inside * (0.028 + 0.06 / (1.0 + dd * 0.12));\n\
        if (dd > lamp.w * lamp.w) continue;\n\
\n\
        vec2 cell = (out2 - lamp.xz) / 16.0 + 0.5;\n\
        cell = clamp(cell * 128.0, 0.5, 127.5);\n\
        vec2 corner2 = vec2(mod(float(i), 4.0), floor(float(i) / 4.0)) * 128.0;\n\
        vec4 seen = textureLod(_CurseShade, vec2((corner2 + cell) / 512.0), 0.0);\n\
        float sees = mix(mix(seen.r, seen.g, level), seen.a, smoothstep(1.0, 2.0, p.y));\n\
        if (sees <= 0.003) continue;\n\
        if (inside < 0.5)\n\
        {\n\
            float door = textureLod(_CurseShade, vec2((corner2 + floor(cell) + 0.5) / 512.0), 0.0).b * 17.0 - 1.0;\n\
            if (door < -0.5 || p.y > 2.5) continue;\n\
            int which = int(door + 0.5);\n\
            vec4 row = _CurseDoor[which / 4];\n\
            int col = which - which / 4 * 4;\n\
            sees *= col == 0 ? row.x : col == 1 ? row.y : col == 2 ? row.z : row.w;\n\
        }\n\
        float r = sqrt(dd), edge = saturate(1.0 - dd / (lamp.w * lamp.w));\n\
        sees *= CurseBodies(p, lamp.xyz, 0.4, -1.0);\n\
        light += CurseLit(m, v, d / r, power * (sees * edge * edge / (dd + 0.35)), wrap);\n\
    }\n\
\n\
    for (int c = 0; c < 2; c++)\n\
    {\n\
        vec3 candle = _CurseCandle[c].xyz, d = candle - p;\n\
        float dd = dot(d, d), reach = _CurseCandle[c].w;\n\
        if (dd > reach * reach) continue;\n\
        vec2 q = p.xz + n.xz * 0.05 - candle.xz;\n\
        float flat2 = length(q), turn = fract(atan(q.y, q.x) / 6.2831853 + 1.0);\n\
        vec4 ray = texelFetch(_CurseRay, ivec2(int(turn * 1024.0) & 1023, c), 0);\n\
        float wall = 1.0 / max(ray.r, 0.001), sees = mix(1.0 - smoothstep(wall + 0.03, wall + 0.13, flat2), 1.0, _Haunt.w);\n\
        if (ray.g > 0.0001 && _Haunt.w < 0.5)\n\
        {\n\
            float end = 1.0 / ray.g;\n\
            float y = candle.y + (p.y - candle.y) * end / max(flat2, 0.001);\n\
            sees *= mix(1.0, smoothstep(ray.b - 0.05, ray.b + 0.05, y), smoothstep(end - 0.02, end + 0.05, flat2));\n\
            // Under it, too.\n\
            sees *= 1.0 - smoothstep(1.0 / max(ray.a, 0.001), end, flat2) * smoothstep(0.35, 0.12, p.y) * 0.85;\n\
        }\n\
        if (sees <= 0.0) continue;\n\
        float r = sqrt(dd), edge = saturate(1.0 - dd / (reach * reach));\n\
        sees *= CurseBodies(p, candle, 0.15, float(c));\n\
        light += CurseLit(m, v, d / max(r, 0.01), _CurseCandleLight[c].rgb * (sees * edge * edge / (dd + 1.0)), wrap);\n\
        bounce += _CurseCandleLight[c].rgb * 0.018 * edge * edge / (1.0 + dd);\n\
    }\n\
\n\
    float moon = CurseMoonlight(p);\n\
    light += CurseLit(m, v, vec3(-0.506, 0.590, 0.629), _CurseMoon.rgb * moon * 0.85, wrap);\n\
    bounce += _CurseMoon.rgb * 0.010 * (0.7 + 0.5 * n.y);\n\
    light += m.albedo * bounce * (0.75 + 0.25 * n.y) * (1.0 - m.metal * 0.5);\n\
    light *= corner;\n\
    // Eyes see less colour in the dark, and that little is blue.\n\
    float bright = dot(light, vec3(0.25, 0.65, 0.10));\n\
    light = mix(bright * vec3(0.80, 0.98, 1.22), light, look == 1 ? 1.0 : 0.60 + 0.40 * saturate(bright * 3.0));\n\
    light += m.glow * (1.0 - corner);\n\
    // At the edges, a trace of cold light, so that it can be made out in the dark.\n\
    light += vec3(0.42, 0.62, 1.0) * m.albedo * _Haunt.z * 0.35 * pow(1.0 - saturate(dot(n, v)), 3.0);\n\
    return mix(_CurseAir.rgb, light, exp(-far * _CurseAir.w));\n\
}\n\
\n\
\n\
";
