// What NightFilm.shader does. Plain enough to be read as GLSL as well.
// Until Sunrise as a horror film from around 1930: film that hardly sees red, an old lens, a hundred years in a tin, and a
// projector that never quite holds the frame still. Everything is measured on a picture of 1080 lines.
#ifndef NIGHT_FILM_INCLUDED
#define NIGHT_FILM_INCLUDED

sampler2D _FilmInk;  // the words, over the whole screen. Red: white ink. Green, as far as there's more of it: black ink
sampler2D _FilmSoft1, _FilmSoft2, _FilmSoft3, _FilmSoft4; // ever smaller pictures. Red: the light, green: only what's bright, blue: white ink
float4 _Film;        // x: the frame it's on, y: how badly it runs (0 to 1), z: how much light it gets, w: width divided by height
float4 _FilmMood;    // x: fear, y: a jolt, z: speed, w: the flash of a splice
float4 _FilmPart;    // which part of the screen this is: left, bottom, width, height
float4 _FilmSource;  // where the moon or the sun is on the picture (xy), how strongly it streams (z)
float4 _FilmLeader;  // x: 1 on the strip before the film, y: how far round the hand is

float FilmHash(float2 p)
{
    float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float FilmNoise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(FilmHash(i), FilmHash(i + float2(1.0, 0.0)), f.x), lerp(FilmHash(i + float2(0.0, 1.0)), FilmHash(i + float2(1.0, 1.0)), f.x), f.y);
}

/// Where a spot of the picture is in what the camera saw, which may be upside down (see NightFilm.shader).
#ifndef FILM_LIGHT_AT
#define FILM_LIGHT_AT(at) (at)
#endif

/// Old film hardly sees red.
float FilmGrey(float3 c)
{
    c = min(max(c, 0.0), float3(30.0, 30.0, 30.0));
    #ifdef UNITY_COLORSPACE_GAMMA
    c = pow(c, float3(2.2, 2.2, 2.2));
    #endif
    return dot(c, float3(0.10, 0.50, 0.40));
}

float FilmLight(sampler2D light, float2 at) { return FilmGrey(tex2Dlod(light, float4(FILM_LIGHT_AT(at), 0.0, 0.0)).rgb); }

/// The film's own curve: black, then a long climb.
float FilmTone(float light)
{
    float t = smoothstep(-5.3, 0.75, log2(max(light, 0.0) + 0.004));
    return pow(max(t, 0.0001), 1.18);
}

/// A smooth look at a small picture: four looks, placed so that the squares don't show.
float4 FilmSoft(sampler2D from, float2 at, float2 size)
{
    float2 p = at * size - 0.5, i = floor(p), f = p - i, one = float2(1.0, 1.0);
    float2 a = (one - f) * (one - f) * (one - f) / 6.0, b = (4.0 - 6.0 * f * f + 3.0 * f * f * f) / 6.0, d = f * f * f / 6.0, c = one - a - b - d;
    float2 g = a + b, h = c + d, u = (i - 0.5 + b / g) / size, v = (i + 1.5 + d / h) / size;
    return (tex2Dlod(from, float4(u.x, u.y, 0.0, 0.0)) * g.x + tex2Dlod(from, float4(v.x, u.y, 0.0, 0.0)) * h.x) * g.y
         + (tex2Dlod(from, float4(u.x, v.y, 0.0, 0.0)) * g.x + tex2Dlod(from, float4(v.x, v.y, 0.0, 0.0)) * h.x) * h.y;
}

/// Where on the screen a spot of the picture is.
float4 FilmOnScreen(float2 at) { return float4(_FilmPart.xy + saturate(at) * _FilmPart.zw, 0.0, 0.0); }

/// The first of the smaller pictures, out of what the camera saw.
float4 FilmFirst(sampler2D light, float2 at, float2 texel)
{
    float r = 0.0;
    for (int y = 0; y < 2; y++)
        for (int x = 0; x < 2; x++) r += FilmLight(light, at + (float2(x, y) - 0.5) * texel * 1.2) * 0.25;
    r *= _Film.z;
    return float4(r, clamp(r - 0.55, 0.0, 1.2), tex2Dlod(_FilmInk, FilmOnScreen(at)).r, 1.0);
}

float4 FilmLess(sampler2D from, float2 at, float2 texel)
{
    float4 c = float4(0.0, 0.0, 0.0, 0.0);
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++) c += tex2Dlod(from, float4(at + float2(x, y) * texel * 1.2, 0.0, 0.0)) * (x == 0 ? 2.0 : 1.0) * (y == 0 ? 2.0 : 1.0) / 16.0;
    return c;
}

/// The strip that comes before the film: a hand that goes round once for every number.
float FilmStrip(float2 q)
{
    float round1 = frac(atan2(q.x, q.y) / 6.2831853 + 1.0), r = length(q);
    float g = round1 < _FilmLeader.y ? 0.43 : 0.71;
    float rings = max(1.0 - smoothstep(4.0, 5.2, abs(r - 400.0)), 1.0 - smoothstep(4.0, 5.2, abs(r - 352.0)));
    g = lerp(g, 0.97, max(rings, 1.0 - smoothstep(2.0, 3.2, min(abs(q.x), abs(q.y)))));
    float hand = abs(frac(round1 - _FilmLeader.y + 0.5) - 0.5) * 6.2831853 * r;
    return lerp(g, 0.03, 1.0 - smoothstep(2.0, 3.4, hand));
}

/// A bit of dirt with a ragged edge: 1 in its middle, 0 outside.
float FilmDirt(float2 off, float size, float seed)
{
    float a = atan2(off.y, off.x), edge = size * (1.0 + 0.30 * sin(a * 2.0 + seed * 6.0) + 0.22 * sin(a * 3.0 + seed * 17.0) + 0.10 * sin(a * 5.0 + seed * 31.0));
    return 1.0 - smoothstep(edge - 0.7, edge + 0.7, length(off));
}

/// The picture, as a screen shows it.
float3 FilmPicture(sampler2D light, float2 at)
{
    float tick = _Film.x, worn = _Film.y, held = floor(tick / lerp(60.0, 9.0, worn)), all = _Film.w;
    float2 seed = float2(frac(tick * 0.0731) * 97.0, frac(tick * 0.0457) * 89.0); // a new roll of the dice for every frame
    float r1 = FilmHash(seed), r2 = FilmHash(seed + 11.0), r3 = FilmHash(seed + 23.0), r4 = FilmHash(seed + 37.0);
    float2 lines = float2(1080.0 * all, 1080.0), q = (at - 0.5) * lines, P = q / float2(960.0, 540.0);

    // It never sits quite still in the gate, and now and then a frame slips.
    float2 weave = float2(1.6 * sin(tick * 0.9) + (r1 - 0.5) * 2.4, (r2 - 0.5) * 4.0 + (r3 < 0.05 ? 7.0 : 0.0)) * worn + float2(0.0, _FilmMood.y * 26.0 * (r4 - 0.5));
    float2 p = at + weave / lines;

    float g;
    if (_FilmLeader.x > 0.5) g = FilmStrip(q + weave);
    else
    {
        // An old lens: sharp in the middle, soft at the sides.
        float2 from = at * 2.0 - 1.0;
        float side = smoothstep(0.45, 1.25, length(from * float2(1.0, 0.8)));
        float2 blur = lerp(0.95, 3.0, side) / lines;
        float r = 0.0;
        for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++) r += FilmLight(light, p + float2(x, y) * blur) * (x == 0 ? 2.0 : 1.0) * (y == 0 ? 2.0 : 1.0) / 16.0;
        r *= _Film.z;
        if (_FilmMood.z > 0.01) // rushing on: the edges smear outwards
        {
            float s = 0.0;
            for (int i = 0; i < 8; i++) s += tex2Dlod(_FilmSoft1, float4(0.5 + (p - 0.5) * (1.0 - (float(i) + 0.5) * 0.022 * _FilmMood.z), 0.0, 0.0)).r * 0.125;
            r = lerp(r, s, saturate(_FilmMood.z * 1.6) * smoothstep(0.12, 0.75, length(from)));
        }
        if (_FilmMood.y > 0.01) r = lerp(r, tex2Dlod(_FilmSoft1, float4(p + float2(r3 - 0.5, r1 - 0.5) * 0.05 * _FilmMood.y, 0.0, 0.0)).r, 0.45 * saturate(_FilmMood.y)); // knocked: two pictures at once
        // Whatever is bright, glows.
        float4 at4 = float4(p, 0.0, 0.0);
        float2 tall = float2(all, 1.0);
        r = r * 0.93 + FilmSoft(_FilmSoft3, p, tall * 68.0).r * 0.07 + FilmSoft(_FilmSoft3, p, tall * 68.0).g * 0.38 + FilmSoft(_FilmSoft4, p, tall * 17.0).g * 0.36;
        if (_FilmSource.z > 0.0) // the moon and the sun stream past what's in front of them
        {
            float s = 0.0, w = 1.0, sum = 0.0, start = FilmNoise(q * 0.7 + seed);
            float2 way = (_FilmSource.xy - p) * 0.82;
            for (int i = 0; i < 18; i++) { s += tex2Dlod(_FilmSoft2, float4(p + way * (float(i) + start) / 18.0, 0.0, 0.0)).g * w; sum += w; w *= 0.95; }
            r += s / sum * _FilmSource.z;
        }
        r *= 1.0 + 1.6 * _FilmMood.w;
        g = FilmTone(r);
        g *= 1.0 - (0.10 + 0.55 * _FilmMood.x) * smoothstep(0.45, 1.35, length(from)); // afraid, you see less and less at the sides
    }

    // The words were painted on every frame by hand, with a shade behind them.
    float hand = floor(tick / 2.0);
    float2 shiver = (float2(FilmNoise(q * 0.035 + hand * 7.3), FilmNoise(q * 0.035 + 40.0 + hand * 5.9)) - 0.5) * lerp(2.0, 5.0, worn) / lines;
    float4 ink = tex2Dlod(_FilmInk, FilmOnScreen(p + shiver));
    float shade = saturate(FilmSoft(_FilmSoft3, p, float2(all, 1.0) * 68.0).b * 3.4 + FilmSoft(_FilmSoft2, p, float2(all, 1.0) * 270.0).b * 1.8) * 0.84;
    g = lerp(g * (1.0 - shade), 0.94, saturate(ink.r * 1.05));
    g = lerp(g, 0.02, saturate(ink.g - ink.r));

    // Silver: clumps, strongest in the greys.
    float2 roll = float2(r1, r2) * 611.0;
    float grain = (FilmNoise(q / 1.5 + roll) - 0.5) * 2.2 + (FilmNoise(q / 3.6 + roll.yx) - 0.5) * 1.7 + (FilmHash(floor(q / 1.1) + roll) - 0.5) * 0.9;
    g += grain * (0.020 + 0.075 * sqrt(saturate(g * (1.0 - g)))) * lerp(0.62, 1.0, worn) * (1.0 + 0.6 * _FilmMood.x);
    g *= 1.0 + worn * (0.10 * (FilmNoise(q / 260.0 + seed) - 0.5) + 0.13 * (r4 - 0.5));

    // Scratches run on for a while, dirt lasts one frame.
    float white = 0.0, black = 0.0;
    for (int k = 0; k < 4; k++)
    {
        float2 one = float2(held * 1.7 + float(k) * 13.0, float(k) + 3.0);
        float x = (FilmHash(one) - 0.5) * lines.x + (r1 - 0.5) * 3.0 * worn + 2.5 * sin(q.y / 210.0 + tick * 0.4 * worn + float(k)), thick = 0.4 + 0.6 * FilmHash(one + 5.0);
        float low = FilmHash(one + 7.0) < 0.6 ? -600.0 : (FilmHash(one + 9.0) - 0.7) * 1080.0;
        float line1 = (1.0 - smoothstep(thick, thick + 1.0, abs(q.x - x))) * smoothstep(low - 4.0, low + 4.0, q.y) * (0.14 + 0.40 * FilmHash(one + 3.0));
        if (FilmHash(one + 1.0) < 0.7) white = max(white, line1); else black = max(black, line1);
    }
    if (worn > 0.0)
    {
        float2 cell = floor(q / 210.0), way = float2(FilmHash(cell + roll), FilmHash(cell + roll.yx + 3.0)), off = q - (cell + 0.06 + 0.88 * way) * 210.0;
        float big = FilmHash(cell + roll + 5.0), speck = FilmDirt(off * float2(1.0, 1.0 + way.x), 0.9 + 4.2 * big * big * big * big, way.y) * 0.85;
        if (FilmHash(cell + roll + 9.0) < 0.62) white = max(white, speck); else black = max(black, speck);
        if (r1 < 0.22) // a blot
        {
            float blot = FilmDirt(q - (float2(r2, r3) - 0.5) * lines, 14.0 + 26.0 * r4, r1 * 4.0) * 0.5;
            if (r3 < 0.5) white = max(white, blot); else black = max(black, blot);
        }
        float2 curl = q - (float2(r3, r4) - 0.5) * lines; // a hair, for one frame
        float bend = frac(atan2(curl.y, curl.x) / 6.2831853 + r2 + 1.0), wide = 20.0 + 14.0 * r1;
        black = max(black, (1.0 - smoothstep(0.6, 1.5, abs(length(curl * float2(1.0, 0.7 + 0.5 * r2)) - wide))) * step(bend, 0.55) * 0.8);
        g = lerp(lerp(g, 0.97, white * worn), 0.02, black * worn);
    }
    else g = lerp(lerp(g, 0.97, white * 0.5), 0.02, black * 0.5);

    // Another hair has been stuck in the gate since the first reel.
    float2 corner = float2(q.x - lines.x * 0.5 + 528.0, 532.0 + q.y);
    if (corner.x > -8.0 && corner.x < 170.0 && corner.y < 90.0)
    {
        float near = 100.0;
        float2 last = float2(0.0, 0.0);
        for (int n = 0; n <= 12; n++)
        {
            float k = float(n) / 6.0;
            float2 now = float2(60.0 * sin(k * 2.2) + 46.0 * k, 74.0 * sin(k * 1.5) + sin(tick * worn + k));
            if (n > 0) { float2 a = corner - last, b = now - last; near = min(near, length(a - b * saturate(dot(a, b) / dot(b, b)))); }
            last = now;
        }
        g *= 1.0 - 0.92 * (1.0 - smoothstep(0.8, 2.2, near));
    }

    // The lamp: brightest in the middle. Black is only ever as dark as the room.
    float2 L = float2(P.x * 960.0 / (lines.x * 0.5), P.y);
    g = (0.022 + 0.978 * clamp(g, 0.0, 1.05)) * (1.05 - 0.30 * smoothstep(0.30, 1.38, length(float2((L.x - 0.02) * 0.86, (L.y - 0.03) * 0.92))));
    // The gate's edge, out of focus and a little askew, and the glow it leaves on the wall.
    float2 out1 = max((abs(q + float2(0.002 * q.y, 0.003 * q.x)) - lines * 0.5 + float2(23.0 + 0.003 * q.y, 18.0) + 34.0) / 34.0, 0.0);
    float rough = 0.10 * FilmNoise(float2(q.x / 21.0, sign(q.y) * 3.0)) + 0.05 * FilmNoise(float2(sign(q.x) * 5.0, q.y / 30.0));
    float gate = 1.0 - smoothstep(0.93, 1.10, length(out1) + rough);
    g = g * gate + (0.008 + 0.09 * FilmTone(FilmSoft(_FilmSoft4, at, float2(all, 1.0) * 17.0).r)) * (1.0 - gate);
    return saturate(g) * float3(1.0, 0.992, 0.968); // white, as an old lamp has it
}

#endif
