// Everything in the haunted house, and the light in it. Needs ArenaArt.cginc. Plain enough to be read as GLSL as well.
//
// The lamps hang still: what each can see was worked out beforehand (Scripts/Scenarios/Curse/Shade.cs), as a map of the
// house from above. The two candles move: for those there's a picture of how far their light gets in every direction.
#ifndef CURSE_LIT_INCLUDED
#define CURSE_LIT_INCLUDED

#define CURSE_LAMPS 16
#define CURSE_TALL 3.3

sampler2D _CurseShade;          // r: how much of a lamp the floor sees, g: a metre up, a: above furniture, b: the door the light comes through
sampler2D _CurseRay;            // round each candle. r: 1 / distance to a wall, a and g: 1 / where something low starts and ends, b: its height
float4 _CurseLamp[CURSE_LAMPS];  // xyz: where, w: how far it reaches (0: there is none)
float4 _CurseLight[CURSE_LAMPS]; // rgb: its light at this moment, w: how high it burns
float4 _CurseRoom[CURSE_LAMPS];  // the room it's in: smallest x and z, largest x and z
float4 _CurseDoor[4];           // how open each door is, four to a row
float4 _CurseCandle[2];         // xyz: where, w: how far it reaches
float4 _CurseCandleLight[2];    // the same
float4 _CurseBody[3];           // whoever walks about. xy: where, z: how wide, w: how tall
float4 _CurseMoon;              // rgb: what comes in at the windows, w: lightning
float4 _CurseWindow[20];        // x: which wall, y: where along it, z: 1 if there is one
float4 _CurseAir;               // rgb: what the dark looks like far away, w: per metre
float4 _CurseTime;              // x: seconds, y: what the clock says (hours)

float4 _Haunt;                  // x: how far the curse has crept up, y: how much has faded away, z: a pale light of its own, w: 1 for hands held at half size

/// The colour of a flame, as bright as it burns at the moment.
float3 CurseBurn(float4 light) { return light.rgb / max(max(light.r, light.g), 0.001) * light.w; }

/// How bumpy a surface is, from its height at each pixel.
float3 CurseBump(float3 p, float3 n, float h)
{
    float3 px = ddx(p), py = ddy(p);
    float3 a = cross(py, n), b = cross(n, px);
    float d = dot(px, a);
    float3 g = (d < 0.0 ? -1.0 : 1.0) * (ddx(h) * a + ddy(h) * b);
    return normalize(abs(d) * n - g + n * 0.0000001);
}

/// Wood grain: x runs along it.
float CurseGrain(float2 at)
{
    float bend = ArtNoise(at * float2(0.9, 5.0)) * 0.5;
    return ArtNoise(float2(at.x * 1.6, at.y * 46.0 + bend * 9.0)) * 0.6 + ArtNoise(float2(at.x * 5.0, at.y * 130.0)) * 0.4;
}

/// Old damask: a flower in a frame of two waving stems, every other column half a step up. 0 to 1.
float CurseDamask(float2 at)
{
    float2 q = at / float2(0.40, 0.62);
    q.y += 0.5 * fmod(floor(q.x) + 64.0, 2.0);
    q = (frac(q) - 0.5) * 2.0;
    q.x = abs(q.x);
    // The frame.
    float wave = 0.80 - 0.42 * cos(q.y * 3.14159), rim = abs(q.x - (1.22 - wave));
    float frame = smoothstep(0.075, 0.045, rim) * smoothstep(0.012, 0.03, abs(rim - 0.026));
    // Petals that fan out from a stem, and a pair of leaves.
    float2 f = q - float2(0.0, 0.02);
    float turn = atan2(f.x, f.y), far = length(f * float2(1.25, 0.95));
    float petal = smoothstep(0.03, -0.03, far - (0.29 + 0.17 * abs(cos(turn * 3.5))) * smoothstep(3.3, 1.2, turn));
    float gap = smoothstep(0.02, 0.06, abs(frac(turn * 1.1141 + 0.5) - 0.5) * far * 2.0) * smoothstep(0.09, 0.12, far);
    float heart = smoothstep(0.075, 0.05, far);
    float2 l = q - float2(0.20, -0.52);
    l = float2(l.x * 0.6 + l.y * 0.8, l.y * 0.6 - l.x * 0.8);
    float leaf = smoothstep(0.03, -0.03, length(l * float2(1.0, 2.6)) - 0.22) * smoothstep(0.0, 0.03, abs(l.y) - 0.004);
    float stem = smoothstep(0.035, 0.015, q.x) * step(q.y, 0.0) * step(-0.82, q.y);
    return saturate(max(max(frame, petal * gap), max(heart, max(leaf, stem))));
}

/// A face in oils, so dark that there isn't much left of it. at: 0 to 1 both ways.
float3 CursePortrait(float2 at, float seed)
{
    float2 q = at - float2(0.5, 0.60);
    float3 c = lerp(float3(0.035, 0.026, 0.018), float3(0.11, 0.075, 0.04), saturate(1.0 - length(q) * 1.5) * (0.5 + ArtFbm3(at * 5.0 + seed * 9.0)));
    if (seed > 0.8)
    {
        // A house on a hill.
        float hill = 0.32 + 0.12 * sin(at.x * 3.0 + 1.0);
        c = lerp(float3(0.10, 0.10, 0.07), float3(0.22, 0.17, 0.08), saturate(at.y + 0.3 * ArtFbm3(at * 4.0)));
        float roof = step(abs(at.x - 0.5), 0.13) * step(at.y, 0.56 + 0.10 * (1.0 - abs(at.x - 0.5) * 7.0));
        c = lerp(c, float3(0.02, 0.017, 0.015), max(roof, smoothstep(0.01, -0.01, at.y - hill)));
        return c + float3(0.5, 0.35, 0.08) * step(length((at - float2(0.46, 0.50)) * float2(1.0, 0.6)), 0.014);
    }
    // Shoulders, neck, face, hair.
    float cloth = smoothstep(0.02, -0.02, length((at - float2(0.5, -0.12)) * float2(0.95, 1.0)) - 0.42);
    float3 dress = lerp(float3(0.05, 0.012, 0.014), float3(0.014, 0.022, 0.04), step(0.4, seed));
    c = lerp(c, dress * (0.6 + ArtNoise(at * 30.0)), cloth);
    float3 skin = lerp(float3(0.30, 0.22, 0.14), float3(0.09, 0.055, 0.035), smoothstep(-0.10, 0.13, q.x));
    c = lerp(c, skin * 0.7, smoothstep(0.01, -0.01, max(abs(q.x) - 0.045, max(q.y, -q.y - 0.33))));
    float hair = smoothstep(0.02, -0.02, length((q - float2(0.0, 0.035)) * float2(1.0, 0.82)) - 0.165);
    c = lerp(c, float3(0.018, 0.013, 0.010), hair);
    float face = smoothstep(0.012, -0.012, length(q * float2(1.25, 0.95)) - 0.135);
    c = lerp(c, skin, face);
    float2 e = float2(abs(q.x) - 0.046, q.y - 0.02);
    c = lerp(c, float3(0.012, 0.008, 0.006), smoothstep(0.036, 0.018, length(e * float2(0.9, 1.25)))); // no eyes left
    c = lerp(c, float3(0.012, 0.008, 0.006), 0.8 * smoothstep(0.010, 0.002, abs(e.x + 0.004 * sin(q.y * 60.0))) * step(e.y, 0.0) * smoothstep(-0.16, -0.02, e.y));
    c = lerp(c, skin * 0.45, smoothstep(0.004, 0.0, max(abs(q.x) - 0.030, abs(q.y + 0.075 + q.x * q.x * 5.0) - 0.003)));
    return c;
}

/// What a surface is like, before any light falls on it. blur: how much uv changes from one pixel to the next.
void CurseStuff(float kind, float2 uv, float more, float3 p, inout ArtMatter m, inout float height, inout float wrap, float gloss, float blur)
{
    m.rough = lerp(0.95, 0.12, gloss);
    float dirt = ArtFbm3(p.xz * 0.9 + p.y * 0.7);
    if (kind < 0.5) // plain
    {
        m.albedo *= 0.8 + 0.4 * ArtNoise(uv * 9.0 + p.xz * 3.0);
    }
    else if (kind < 1.5) // wood
    {
        float g = CurseGrain(uv);
        m.albedo *= 0.55 + 0.75 * g;
        m.rough = saturate(m.rough + 0.16 * (0.5 - g));
        height = g * 0.0009;
    }
    else if (kind < 2.5) // floorboards
    {
        float row = floor(uv.y / 0.17), shift = ArtHash(float2(row, 3.0)) * 2.3;
        float2 board = float2(frac((uv.x + shift) / 2.3) * 2.3, frac(uv.y / 0.17) * 0.17);
        float which = ArtHash(float2(row, floor((uv.x + shift) / 2.3) + 7.0));
        float g = CurseGrain(float2(uv.x + which * 9.0, uv.y));
        float edge = min(min(board.y, 0.17 - board.y), min(board.x, 2.3 - board.x));
        float soft = blur + 0.0008;
        float gap = smoothstep(0.0012 + soft, 0.0012, edge) * saturate(0.0045 / soft);
        float worn = smoothstep(0.45, 0.75, dirt);
        m.albedo *= (0.55 + 0.6 * which) * (0.6 + 0.65 * g) * lerp(1.0, 0.62, worn);
        m.albedo *= 1.0 - 0.9 * gap;
        m.rough = saturate(m.rough + 0.38 * worn + 0.18 * (0.5 - g));
        height = g * 0.0009 + smoothstep(0.0, 0.012, edge) * 0.0022 + (which - 0.5) * 0.001;
    }
    else if (kind < 3.5) // wallpaper
    {
        float d = CurseDamask(uv);
        float old = ArtFbm5(p.xz * 0.8 + float2(p.y * 0.9, 3.1));
        float3 faded = lerp(m.albedo, dot(m.albedo, float3(0.33, 0.4, 0.27)) * float3(1.25, 1.0, 0.68), 0.35 + 0.4 * old);
        m.albedo = faded * lerp(0.72, 1.35, d) * (0.75 + 0.5 * old);
        m.rough = lerp(0.86, 0.6, d);
        height = d * 0.0012;
        // Water has come down from the ceiling.
        float run = ArtNoise(float2(uv.x * 7.0, uv.y * 0.35 + 4.0)) * 0.7 + ArtNoise(float2(uv.x * 23.0, uv.y * 0.8)) * 0.3;
        float wet = smoothstep(0.55, 0.85, run + (uv.y - 2.7) * 0.30);
        m.albedo *= lerp(float3(1.0, 1.0, 1.0), float3(0.42, 0.33, 0.22), wet);
        // Some of it has come off.
        float torn = ArtFbm5(float2(uv.x * 1.3, uv.y * 0.9) + 21.0);
        float off = smoothstep(0.655, 0.668, torn), curl = smoothstep(0.63, 0.66, torn) - off;
        m.albedo = lerp(m.albedo, float3(0.24, 0.21, 0.17) * (0.6 + 0.6 * ArtFbm3(uv * 7.0)), off);
        m.albedo *= 1.0 + 0.9 * curl;
        height += curl * 0.006 - off * 0.003;
    }
    else if (kind < 4.5) // plaster
    {
        float old = ArtFbm5(p.xz * 0.6 + p.y);
        float crack = abs(ArtFbm5(p.xz * 1.1 + 9.0) - 0.5);
        crack = smoothstep(0.012, 0.0, crack) * smoothstep(0.45, 0.6, ArtNoise(p.xz * 0.6 + 2.0));
        m.albedo *= (0.55 + 0.75 * old) * (1.0 - 0.8 * crack);
        m.albedo *= lerp(float3(1.0, 1.0, 1.0), float3(0.55, 0.42, 0.27), smoothstep(0.55, 0.72, ArtFbm3(p.xz * 0.55 + 14.0)));
        height = old * 0.004 - crack * 0.004;
    }
    else if (kind < 5.5) // a rug. uv from its middle, more: half as wide, gloss: half as deep / 4
    {
        float2 size = float2(more, gloss * 4.0), q = abs(uv);
        float edge = min(size.x - q.x, size.y - q.y);
        float band = step(0.09, edge) * step(edge, 0.30);
        float2 star = frac(uv / 0.42) - 0.5;
        float flower = smoothstep(0.20, 0.17, length(star)) - smoothstep(0.10, 0.07, length(star)) + smoothstep(0.05, 0.03, abs(abs(star.x) - abs(star.y))) * step(length(star), 0.36) * 0.6;
        float dots = step(0.5, frac((q.x + q.y) / 0.085)) * step(0.13, edge) * step(edge, 0.26);
        float middle = smoothstep(0.02, 0.0, abs(length(uv / size * 1.25) - 0.75) - 0.03);
        float3 dark = m.albedo * 0.35, gold = float3(0.30, 0.20, 0.08);
        m.albedo = lerp(m.albedo, dark, saturate(flower) * 0.8 * (1.0 - band));
        m.albedo = lerp(m.albedo, gold, middle * step(0.32, edge) * 0.8);
        m.albedo = lerp(m.albedo, dark, band);
        m.albedo = lerp(m.albedo, gold, dots * 0.8);
        m.albedo = lerp(m.albedo, gold * 0.7, step(edge, 0.03) * step(0.5, frac((q.x + q.y) / 0.02)));
        m.albedo *= 0.45 + 0.9 * ArtFbm3(uv * 2.0 + 5.0);
        float weave = ArtNoise(uv * float2(260.0, 160.0));
        m.albedo *= 0.75 + 0.5 * weave;
        height = weave * 0.0012;
        m.rough = 1.0; wrap = 0.25;
    }
    else if (kind < 6.5) // tiles. more: how big, below 0 if there are no black ones
    {
        float size = abs(more);
        float2 q = uv / size, c = floor(q), f = frac(q);
        float dark = more < 0.0 ? 0.0 : fmod(c.x + c.y + 400.0, 2.0), which = ArtHash(c + 3.0);
        float edge = min(min(f.x, 1.0 - f.x), min(f.y, 1.0 - f.y)) * size, soft = blur + 0.0006;
        float gap = smoothstep(0.002 + soft, 0.002, edge) * saturate(0.005 / soft);
        float2 v = uv * 2.4 + which * 17.0;
        float vein = smoothstep(0.05, 0.0, abs(ArtFbm5(v) - 0.5)) * 0.5;
        float3 pale = m.albedo * (0.8 + 0.25 * which - vein * 0.5), black = m.albedo * 0.085 + vein * 0.05;
        m.albedo = lerp(pale, black, dark) * lerp(1.0, 0.55, smoothstep(0.4, 0.8, dirt));
        m.albedo *= 1.0 - 0.75 * gap;
        m.rough = saturate(m.rough + 0.4 * smoothstep(0.4, 0.75, dirt) + 0.4 * gap);
        height = smoothstep(0.0, 0.006, edge) * 0.0015 + (which - 0.5) * 0.0006 * uv.x;
    }
    else if (kind < 7.5) // metal
    {
        float old = ArtFbm3(p.xy * 8.0 + p.z * 9.0);
        m.metal = 1.0 - 0.6 * smoothstep(0.5, 0.8, old);
        m.albedo *= 0.55 + 0.6 * old;
        m.rough = saturate(m.rough + 0.35 * old);
    }
    else if (kind < 8.5) // rows of books. uv.y: from the shelf up, more: a number for the row
    {
        float at = uv.x / 0.052 + more * 7.0, i = floor(at), x = frac(at);
        float r = ArtHash(float2(i, more * 13.0)), s = ArtHash(float2(i + 31.0, more * 5.0));
        float tall = 0.19 + 0.075 * r, lean = step(0.93, s);
        float3 c = lerp(float3(0.10, 0.028, 0.018), float3(0.03, 0.055, 0.035), step(0.3, r));
        c = lerp(c, float3(0.028, 0.030, 0.06), step(0.55, r));
        c = lerp(c, float3(0.12, 0.075, 0.035), step(0.72, r));
        float round2 = sqrt(saturate(1.0 - (x * 2.0 - 1.0) * (x * 2.0 - 1.0)));
        float gold = step(0.55, s) * (step(abs(uv.y - tall * 0.82), 0.004) + step(abs(uv.y - tall * 0.70), 0.003) + step(abs(uv.y - tall * 0.16), 0.004)) * step(0.15, round2);
        m.albedo = c * (0.55 + 0.8 * s) * (0.35 + 0.65 * round2);
        m.albedo = lerp(m.albedo, float3(0.45, 0.31, 0.10), saturate(gold));
        m.albedo *= lerp(0.6, 1.1, ArtFbm3(uv * 14.0));
        float none = max(step(tall, uv.y), lean);
        m.albedo *= 1.0 - 0.93 * none;
        height = round2 * 0.006 * (1.0 - none);
        m.rough = 0.62;
    }
    else if (kind < 9.5) // cloth. more: how much light gets through
    {
        float weave = ArtNoise(uv * 170.0);
        m.albedo *= (0.86 + 0.28 * weave) * (0.68 + 0.5 * ArtFbm3(uv * 3.0 + 2.0));
        m.rough = 1.0; wrap = 0.35;
        m.thin = more;
        height = weave * 0.0006;
    }
    else if (kind < 10.5) // skin. uv.x: how far from the fingertips, for what the curse does to it
    {
        wrap = 0.3; m.thin = 0.12;
        m.albedo *= 0.86 + 0.28 * ArtNoise(p.xy * 40.0 + p.z * 40.0);
        float raw = _Haunt.x * 1.25 - uv.x, crept = saturate(raw * 3.0) * step(0.001, _Haunt.x);
        if (crept > 0.0)
        {
            float2 v = float2(uv.x * 26.0, uv.y * 62.0);
            float net = abs(ArtFbm3(v) - 0.5);
            float vein = smoothstep(0.085, 0.01, net), ember = smoothstep(0.020, 0.0, net) * smoothstep(0.35, 0.65, ArtNoise(v * 0.35 + _CurseTime.x * 0.4));
            float3 ash = dot(m.albedo, float3(0.4, 0.4, 0.2)) * float3(0.55, 0.60, 0.56);
            m.albedo = lerp(m.albedo, lerp(ash, float3(0.010, 0.011, 0.012), saturate(vein * 0.9 + smoothstep(0.55, 1.05, raw))), crept);
            m.glow += float3(0.06, 0.60, 0.20) * ember * crept * (0.6 + 0.4 * sin(_CurseTime.x * 3.0 - uv.x * 9.0));
            height = -vein * 0.0012 * crept;
        }
    }
    else if (kind < 11.5) // a lamp's glass. more: which
    {
        m.glow = m.albedo * CurseBurn(_CurseLight[int(more + 0.5)]) * 2.2;
        m.albedo *= 0.5;
    }
    else if (kind < 12.5) // a window, and the night outside
    {
        float2 r = float2(uv.x * 62.0 + sin(uv.y * 5.0) * 0.3, uv.y * 2.2);
        float fall = floor(r.x), speed = 0.5 + ArtHash(float2(fall, 4.0));
        float drop = frac(r.y * 0.6 + _CurseTime.x * speed + ArtHash(float2(fall, 9.0)) * 7.0);
        float wet = step(0.72, ArtHash(float2(fall, 2.0))) * smoothstep(0.45, 0.1, abs(frac(r.x) - 0.5)) * smoothstep(0.0, 0.2, drop) * smoothstep(0.7, 0.2, drop);
        float cloud = ArtFbm3(uv * float2(1.7, 1.1) + float2(_CurseTime.x * 0.03 + p.x + p.z, 0.0));
        // Bare branches, that sway.
        float2 b = (uv + float2(p.x + p.z, 0.0)) * float2(2.1, 1.3) + 0.05 * sin(_CurseTime.x * 1.3 + uv.y * 2.0);
        float twig = smoothstep(0.035, 0.010, abs(ArtFbm3(b) - 0.5)) * smoothstep(1.5, 0.3, uv.y);
        m.glow = _CurseMoon.rgb * ((0.03 + 0.22 * cloud * cloud) * (0.6 + 0.4 * uv.y) * (1.0 - 0.8 * twig) + 0.10 * wet);
        m.albedo = float3(0.01, 0.012, 0.016);
        m.rough = 0.1 + 0.2 * wet;
    }
    else if (kind < 13.5) // a painting. uv: 0 to 1
    {
        m.albedo = CursePortrait(uv, more);
        height = ArtNoise(uv * 60.0) * 0.0004;
        m.rough = 0.35;
    }
    else if (kind < 14.5) // hair
    {
        float strand = ArtNoise(float2(uv.x * 2.0, uv.y * 420.0 + p.x * 90.0));
        m.albedo *= 0.35 + 1.1 * strand;
        m.rough = 0.42 + 0.3 * strand;
        height = strand * 0.0012;
    }
    else if (kind < 15.5) // wax. uv.y: from 0 at the bottom to 1 at the flame, more: which candle
    {
        float top = uv.y * uv.y * uv.y;
        m.glow = m.albedo * CurseBurn(_CurseCandleLight[int(more + 0.5)]) * (0.05 + 1.1 * top);
        wrap = 0.4;
    }
    else if (kind < 16.5) // a flame. uv.y: 0 to 1 upwards, more: which candle, or 2 + which lamp
    {
        float3 c = CurseBurn(more < 1.5 ? _CurseCandleLight[int(more + 0.5)] : _CurseLight[int(more - 1.5)]);
        float inner = smoothstep(0.06, 0.4, uv.y) * smoothstep(1.0, 0.45, uv.y);
        m.glow = c * 1.3 + (c * 0.8 + dot(c, float3(0.07, 0.07, 0.07))) * inner * 2.2;
        m.glow = lerp(m.glow, dot(c, float3(0.1, 0.1, 0.1)) * float3(0.4, 0.8, 2.4), smoothstep(0.12, 0.0, uv.y) * 0.6);
        m.albedo = float3(0.0, 0.0, 0.0);
    }
    else if (kind > 17.5) // an eye that shines by itself
    {
        m.glow = m.albedo * _Haunt.z;
        m.albedo *= 0.3; m.rough = 0.1;
    }
    else // the clock's face. uv: -1 to 1
    {
        float r = length(uv), turn = atan2(uv.x, uv.y) / 6.2831853;
        float hour = abs(frac(turn * 12.0 + 0.5) - 0.5) / 12.0 * 6.2831853 * r, minute = abs(frac(turn * 60.0 + 0.5) - 0.5) / 60.0 * 6.2831853 * r;
        float ink = max(step(hour, 0.028) * step(0.66, r) * step(r, 0.88), step(minute, 0.010) * step(0.90, r) * step(r, 0.95));
        ink = max(ink, step(abs(r - 0.96), 0.008));
        float2 big = float2(sin(_CurseTime.y * 6.2831853), cos(_CurseTime.y * 6.2831853)), small = float2(sin(_CurseTime.y * 0.5235988), cos(_CurseTime.y * 0.5235988));
        float along = dot(uv, big), off = abs(uv.x * big.y - uv.y * big.x);
        ink = max(ink, step(-0.08, along) * step(along, 0.86) * step(off, 0.026 * (1.05 - along)));
        along = dot(uv, small); off = abs(uv.x * small.y - uv.y * small.x);
        ink = max(ink, step(-0.08, along) * step(along, 0.56) * step(off, 0.045 * (0.85 - along)));
        ink = max(ink, step(r, 0.045));
        m.albedo = lerp(float3(0.62, 0.55, 0.40) * (0.75 + 0.4 * ArtFbm3(uv * 3.0)), float3(0.02, 0.018, 0.015), ink);
        m.rough = 0.3;
    }
}

/// How much light gets past whoever stands between p and a lamp. skip: someone who doesn't count, or -1.
float CurseBodies(float3 p, float3 lamp, float wide, float skip)
{
    float left = 1.0;
    float2 d = lamp.xz - p.xz;
    float dd = max(dot(d, d), 0.0001), far = sqrt(dd);
    for (int k = 0; k < 3; k++)
    {
        float4 body = _CurseBody[k];
        if (body.w <= 0.0 || abs(float(k) - skip) < 0.5) continue;
        float t = dot(body.xy - p.xz, d) / dd;
        if (t <= 0.0 || t >= 1.0) continue;
        float off = length(body.xy - p.xz - d * t), y = p.y + (lamp.y - p.y) * t;
        float soft = 0.05 + wide * t * far * 0.35;
        float slim = body.z * (y > body.w - 0.35 ? 0.55 : 1.0); // a head on top
        float here = smoothstep(slim - soft, slim + soft, off);
        here = max(here, smoothstep(body.w - soft, body.w + soft, y));
        // Not on themselves.
        here = lerp(1.0, here, smoothstep(body.z * 0.9, body.z * 1.7, t * far));
        left = min(left, here);
    }
    return left;
}

/// Corners are darker.
float CurseCorner(float3 p, float3 n, float4 room)
{
    float3 low = float3(p.x - room.x, p.y, p.z - room.y), high = float3(room.z - p.x, CURSE_TALL - p.y, room.w - p.z);
    float3 near = max(min(low, high) - float3(0.12, 0.0, 0.12), 0.0);
    float3 dark = exp(-near * 3.2) * 0.42 * (1.0 - abs(n));
    return (1.0 - dark.x) * (1.0 - dark.y) * (1.0 - dark.z);
}

/// What one light does to a surface. l: towards it, light: what arrives.
float3 CurseLit(ArtMatter m, float3 v, float3 l, float3 light, float wrap)
{
    float nl = dot(m.normal, l), lit = saturate((nl + wrap) / (1.0 + wrap)), through = saturate(-nl * 0.7 + 0.3) * m.thin;
    float3 h = normalize(l + v);
    float nh = saturate(dot(m.normal, h)), sharp = 2.0 / max(m.rough * m.rough * m.rough * m.rough, 0.0004);
    float f = 0.04 + 0.96 * pow(1.0 - saturate(dot(h, v)), 5.0);
    float3 mirror = lerp(float3(f, f, f), m.albedo, m.metal);
    float shine = pow(nh, sharp) * (sharp + 2.0) * 0.12 * saturate(nl * 4.0);
    return light * (m.albedo * (1.0 - m.metal * 0.85) * (lit + through) + mirror * min(shine, 14.0) * saturate(nl));
}

/// Moonlight that falls in at the windows. It comes from the north west.
float CurseMoonlight(float3 p)
{
    float3 d = float3(-0.506, 0.590, 0.629); // towards the moon
    float north = (9.88 - p.z) / d.z, west = (-13.88 - p.x) / d.x, t = min(north, west);
    float wall = north < west ? 0.0 : 3.0;
    float3 at = p + d * t;
    if (t < 0.0 || at.y < 0.85 || at.y > 2.65) return 0.0;
    float along = north < west ? at.x : at.z, lit = 0.0, soft = 0.015 + t * 0.012;
    for (int i = 0; i < 20; i++)
    {
        float4 w = _CurseWindow[i];
        if (w.z < 0.5 || abs(w.x - wall) > 0.5) continue;
        float x = along - w.y;
        if (abs(x) > 0.7) continue;
        float2 pane = float2(frac(x / 0.55 + 1.0) - 0.5, frac((at.y - 0.95) / 0.533) - 0.5); // the bars between them
        float bars = smoothstep(0.5, 0.5 - (0.035 + soft) / 0.55, abs(pane.x)) * smoothstep(0.5, 0.5 - (0.035 + soft) / 0.533, abs(pane.y));
        lit += smoothstep(0.55 + soft, 0.55 - soft, abs(x)) * smoothstep(0.95 - soft, 0.95 + soft, at.y) * smoothstep(2.55 + soft, 2.55 - soft, at.y) * bars;
    }
    return lit;
}

/// The light one point sends to the eye.
float3 CurseSurface(float3 p, float3 eye, float3 normal, float4 uv, float4 paint, float front)
{
    float3 v = normalize(eye - p), n = normalize(normal) * front;
    ArtMatter m;
    m.albedo = ArtLinear(paint.rgb);
    m.normal = n; m.rough = 0.8; m.metal = 0.0; m.ao = 1.0; m.glow = float3(0.0, 0.0, 0.0); m.thin = 0.0;
    float height = 0.0, wrap = 0.0;
    CurseStuff(uv.z, uv.xy, uv.w, p, m, height, wrap, paint.a, fwidth(uv.x) + fwidth(uv.y));
    float far = length(eye - p);
    m.normal = CurseBump(p, n, height * saturate(1.6 - far * 0.14));

    float3 light = m.glow, bounce = float3(0.0, 0.0, 0.0);
    float corner = 1.0, level = smoothstep(0.02, 0.6, p.y);
    float2 out2 = p.xz + n.xz * 0.14;
    for (int i = 0; i < CURSE_LAMPS; i++)
    {
        float4 lamp = _CurseLamp[i];
        float3 d = lamp.xyz - p;
        float dd = dot(d, d);
        if (lamp.w <= 0.0) continue;
        float4 room = _CurseRoom[i];
        float2 a = smoothstep(room.xy - 0.02, room.xy + 0.1, out2), b = smoothstep(room.zw + 0.02, room.zw - 0.1, out2);
        float inside = a.x * a.y * b.x * b.y;
        float3 power = _CurseLight[i].rgb;
        if (inside > 0.5) corner = min(corner, CurseCorner(p, n, room));
        // What the walls send back.
        bounce += power * inside * (0.028 + 0.06 / (1.0 + dd * 0.12));
        if (dd > lamp.w * lamp.w) continue;

        float2 cell = (out2 - lamp.xz) / 16.0 + 0.5;
        cell = clamp(cell * 128.0, 0.5, 127.5);
        float2 corner2 = float2(fmod(float(i), 4.0), floor(float(i) / 4.0)) * 128.0;
        float4 seen = tex2Dlod(_CurseShade, float4((corner2 + cell) / 512.0, 0.0, 0.0));
        float sees = lerp(lerp(seen.r, seen.g, level), seen.a, smoothstep(1.0, 2.0, p.y));
        if (sees <= 0.003) continue;
        if (inside < 0.5)
        {
            float door = tex2Dlod(_CurseShade, float4((corner2 + floor(cell) + 0.5) / 512.0, 0.0, 0.0)).b * 17.0 - 1.0;
            if (door < -0.5 || p.y > 2.5) continue;
            int which = int(door + 0.5);
            float4 row = _CurseDoor[which / 4];
            int col = which - which / 4 * 4;
            sees *= col == 0 ? row.x : col == 1 ? row.y : col == 2 ? row.z : row.w;
        }
        float r = sqrt(dd), edge = saturate(1.0 - dd / (lamp.w * lamp.w));
        sees *= CurseBodies(p, lamp.xyz, 0.4, -1.0);
        light += CurseLit(m, v, d / r, power * (sees * edge * edge / (dd + 0.35)), wrap);
    }

    for (int c = 0; c < 2; c++)
    {
        float3 candle = _CurseCandle[c].xyz, d = candle - p;
        float dd = dot(d, d), reach = _CurseCandle[c].w;
        if (dd > reach * reach) continue;
        float2 q = p.xz + n.xz * 0.05 - candle.xz;
        float flat2 = length(q), turn = frac(atan2(q.y, q.x) / 6.2831853 + 1.0);
        float4 ray = tex2Dlod(_CurseRay, float4(turn, (float(c) + 0.5) / 2.0, 0.0, 0.0));
        float wall = 1.0 / max(ray.r, 0.001), sees = lerp(1.0 - smoothstep(wall + 0.03, wall + 0.13, flat2), 1.0, _Haunt.w);
        if (ray.g > 0.0001 && _Haunt.w < 0.5)
        {
            float end = 1.0 / ray.g;
            float y = candle.y + (p.y - candle.y) * end / max(flat2, 0.001);
            sees *= lerp(1.0, smoothstep(ray.b - 0.05, ray.b + 0.05, y), smoothstep(end - 0.02, end + 0.05, flat2));
            // Under it, too.
            sees *= 1.0 - smoothstep(1.0 / max(ray.a, 0.001), end, flat2) * smoothstep(0.35, 0.12, p.y) * 0.85;
        }
        if (sees <= 0.0) continue;
        float r = sqrt(dd), edge = saturate(1.0 - dd / (reach * reach));
        sees *= CurseBodies(p, candle, 0.15, float(c));
        light += CurseLit(m, v, d / max(r, 0.01), _CurseCandleLight[c].rgb * (sees * edge * edge / (dd + 1.0)), wrap);
        bounce += _CurseCandleLight[c].rgb * 0.018 * edge * edge / (1.0 + dd);
    }

    float moon = CurseMoonlight(p);
    light += CurseLit(m, v, float3(-0.506, 0.590, 0.629), _CurseMoon.rgb * moon * 0.85, wrap);
    bounce += _CurseMoon.rgb * 0.010 * (0.7 + 0.5 * n.y);
    light += m.albedo * bounce * (0.75 + 0.25 * n.y) * (1.0 - m.metal * 0.5);
    light *= corner;
    // Eyes see less colour in the dark, and that little is blue.
    float bright = dot(light, float3(0.25, 0.65, 0.10));
    light = lerp(bright * float3(0.80, 0.98, 1.22), light, 0.60 + 0.40 * saturate(bright * 3.0));
    light += m.glow * (1.0 - corner);
    // At the edges, a trace of cold light, so that it can be made out in the dark.
    light += float3(0.42, 0.62, 1.0) * m.albedo * _Haunt.z * 0.35 * pow(1.0 - saturate(dot(n, v)), 3.0);
    return lerp(_CurseAir.rgb, light, exp(-far * _CurseAir.w));
}

#endif
