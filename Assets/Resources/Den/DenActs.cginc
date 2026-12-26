// What's around somebody whose entrance they picked themselves, before a match: see Entrances.cs, which sets the numbers and has the moments.
// Everything is written for red, who stands on the left of the picture: blue gets it in a mirror. Part of DenStage.shader.
#ifndef DEN_ACTS_INCLUDED
#define DEN_ACTS_INCLUDED

half4 _DenAct; // which entrance the left half of the picture is about and which the right (0: neither), its clock, and how strongly it shows: 1 while they're alone
half4 _DenCue; // four numbers that every entrance has its own use for
float4 _DenMan; // where they stand. w: -1 in the mirror

static const float BEAT = 0.46;

float Dice2(float2 p) { p = frac(p * float2(0.1031, 0.1130)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

float Hills(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Dice2(i), Dice2(i + float2(1, 0)), f.x), lerp(Dice2(i + float2(0, 1)), Dice2(i + 1), f.x), f.y);
}

// Smoke, clouds, dust: 0 to 1.
float Fluff(float2 p)
{
    float s = 0, k = 0.5;
    for (int i = 0; i < 4; i++) { s += Hills(p) * k; p = float2(p.x * 1.62 - p.y * 1.18, p.x * 1.18 + p.y * 1.62) + 11.3; k *= 0.5; }
    return s * 1.07;
}

float Within(float d, float px) { return smoothstep(px, -px, d); } // d: how far outside of a shape
float Bit(float2 p, float2 a, float2 b) { float2 w = b - a, v = p - a; return length(v - w * saturate(dot(v, w) / dot(w, w))); } // how far from a line
float2 Spun(float2 p, float a) { float s = sin(a), c = cos(a); return float2(p.x * c - p.y * s, p.x * s + p.y * c); }

// The numbers for the picture with both of them in it, when their own entrance is over.
half4 Cues(float act)
{
    if (_DenAct.w > 0.99) return _DenCue;
    float t = _DenShow.x;
    return act < 1.5 ? half4(2, 0, 0.25, 0) : act < 2.5 ? half4(t / BEAT, exp(-frac(t / BEAT) * 3.4), 0, 0) : act < 3.5 ? half4(0, 2, 0, 0) : act < 4.5 ? half4(0.8, 2, 0, 0) : act < 5.5 ? half4(9, 9, 9, 9) : half4(0, 2, exp(-frac(t / BEAT) * 3.4), 0);
}

// ---- what's far away. q: how far to the right and up it is, a metre ahead. px: how large a pixel is there

float Star(float2 q, float t)
{
    float2 g = q * 26, i = floor(g), at = float2(Dice2(i), Dice2(i + 71)) * 0.7 + 0.15;
    float on = Dice2(i + 19);
    return step(0.72, on) * smoothstep(0.10, 0.0, length(g - i - at)) * (0.55 + 0.45 * sin(t * 3 + on * 90));
}

// A moon with seas on it, and the light round it.
half3 Moon(float2 q, float2 at, float size, float px, half3 tint)
{
    float2 p = (q - at) / size;
    float far = length(p), seas = Fluff(p * 2.1 + 4.2);
    half3 c = tint * (0.95 - 0.42 * smoothstep(0.42, 0.66, seas)) * (0.80 + 0.20 * sqrt(saturate(1 - far * far)));
    return c * Within(far - 1, px / size) + tint * (0.20 * exp(-max(far - 1, 0) * 2.6) + 0.10 * exp(-max(far - 1, 0) * 0.8));
}

// One row of houses. rgb is their colour, a is whether there's one here.
half4 Houses(float2 q, float px, float wide, float low, float high, float seed, half3 wall, half3 lamp, float t)
{
    float x = q.x / wide + seed * 7.31, n = floor(x), f = x - n, d1 = Dice2(float2(n, seed)), d2 = Dice2(float2(n, seed + 5));
    float tall = low + high * d1 * d1, in_ = abs(f - 0.5) * wide;
    float d = max(q.y - tall, in_ - wide * (0.42 + 0.08 * d2));
    d = min(d, max(q.y - tall - high * 0.10, in_ - wide * 0.26 * step(0.4, d2))); // a step up on top
    d = min(d, max(q.y - tall - high * 0.32 * step(0.62, d2), in_ - 0.0022)); // a mast
    float on = Within(d, px);
    float2 g = float2(q.x / 0.0155, q.y / 0.021), cell = floor(g), w = abs(g - cell - 0.5);
    float lit = step(0.60, Dice2(cell + seed * 31)), life = 0.55 + 0.45 * Dice2(cell + 7);
    float near = saturate(1.6 - px * 90); // too far off to tell them apart
    float window = smoothstep(0.36, 0.24, w.x) * smoothstep(0.34, 0.22, w.y) * step(q.y, tall - 0.012) * step(in_, wide * 0.38);
    half3 c = wall * (0.55 + 0.45 * saturate(q.y / tall)) + lamp * lit * life * window * near;
    float blink = step(0.62, d2) * smoothstep(0.012, 0.0, length(float2(in_, q.y - tall - high * 0.32))) * step(0.5, frac(t * 0.9 + d1));
    return half4(c + half3(2.2, 0.10, 0.06) * blink, saturate(on + blink));
}

half3 City(float2 q, float2 dome, float px, half3 hot, half3 deep, float t)
{
    float up = max(q.y, 0);
    half3 c = half3(0.010, 0.014, 0.034) + deep * 0.35 + hot * 0.34 * exp(-up * 4.2) + hot * 0.05 * exp(-up * 1.1);
    c += half3(0.75, 0.82, 1) * Star(dome, t) * saturate(up * 2 - 0.3);
    c += Moon(q, float2(0.47, 0.47), 0.115, px, half3(0.74, 0.73, 0.68));
    float cloud = smoothstep(0.42, 0.80, Fluff(float2(dome.x * 2.2 + t * 0.05, dome.y * 5.2 + 3)));
    c = lerp(c, hot * (0.06 + 0.16 * exp(-up * 2.2)) + half3(0.05, 0.06, 0.09), cloud * 0.75 * saturate(up * 5));
    for (int i = 0; i < 2; i++) // searchlights
    {
        float2 from = float2(i == 0 ? -0.34 : 0.72, 0.02), p = q - from;
        float a = (i == 0 ? 0.30 : -0.35) + 0.30 * sin(t * (i == 0 ? 0.9 : 0.7) + i * 2.1), along = p.x * sin(a) + p.y * cos(a), away = abs(p.x * cos(a) - p.y * sin(a));
        c += (hot * 0.5 + 0.35) * 0.30 * smoothstep(0.012 + along * 0.075, 0, away) * step(0, along) * exp(-along * 1.5);
    }
    half3 lamp = half3(1.5, 1.05, 0.55);
    half4 h = Houses(q + float2(0.31, 0), px, 0.075, 0.10, 0.17, 1, hot * 0.075 + half3(0.020, 0.024, 0.045), lamp * 0.45, t);
    c = lerp(c, h.rgb, h.a);
    c += hot * 0.10 * exp(-up * 7);
    h = Houses(q + float2(0.13, 0.015), px, 0.125, 0.045, 0.20, 2, hot * 0.028 + half3(0.010, 0.012, 0.024), lamp * 0.85, t);
    c = lerp(c, h.rgb, h.a);
    return c;
}

half3 Disco(float2 q, float px, half3 hot, half3 deep, float t, half4 cue)
{
    half3 pink = half3(1.05, 0.10, 0.75), gold = half3(1.10, 0.62, 0.10);
    half3 c = deep * 0.55 + half3(0.012, 0.004, 0.022) + pink * 0.05 * exp(-abs(q.y - 0.2) * 3);
    // Bars that jump with the music.
    float x = q.x / 0.062, n = floor(x), f = x - n, beat = cue.x, b = floor(beat), k = frac(beat);
    float level = lerp(Dice2(float2(n, b)), Dice2(float2(n, b + 1)), smoothstep(0.55, 1, k)) * (0.62 + 0.38 * cue.y);
    float tall = 0.05 + 0.40 * level, rows = q.y / 0.026, lit = step(floor(rows) * 0.026, tall) * step(0, q.y);
    float brick = smoothstep(0.44, 0.36, abs(f - 0.5)) * smoothstep(0.42, 0.32, abs(frac(rows) - 0.5));
    c += lerp(hot, lerp(pink, gold, saturate(q.y * 3 - 0.4)), saturate(q.y * 3.2)) * brick * (lit * 0.36 + 0.012) * step(0, q.y);
    // The ball under the ceiling, and what it throws round the room.
    float2 at = float2(0.40, 0.66), p = q - at;
    float far = length(p), size = 0.125;
    float2 wall = Spun(q - float2(0.4, 0.9), 0.35) * 7.5 + float2(t * 1.5, t * 0.25), cell = floor(wall), in_ = wall - cell - 0.5;
    float on = step(0.45, Dice2(cell)), tone = Dice2(cell + 40);
    c += (tone < 0.35 ? hot : tone < 0.65 ? pink : tone < 0.85 ? gold * 0.8 : half3(0.8, 0.85, 1)) * on * smoothstep(0.24, 0.10, length(in_ * float2(1, 1.35) + 0.12 * (tone - 0.5))) * (0.30 + 0.25 * cue.y);
    float angle = atan2(p.x, -p.y);
    float ray = pow(saturate(Wander(angle * 6.5 + t * 0.9) * Wander(angle * 11 - t * 0.6 + 40) * 1.9), 2.2);
    c += lerp(pink, hot, saturate(0.5 + 0.8 * sin(angle * 3 + t))) * ray * 0.55 * smoothstep(size, size + 0.1, far) * exp(-far * 1.3);
    if (far < size + px)
    {
        float3 v = float3(p / size, 0); v.z = sqrt(saturate(1 - dot(v.xy, v.xy)));
        float lat = asin(clamp(v.y, -1, 1)) * 5.4, lon = atan2(v.x, v.z) * 5.4 * max(cos(floor(lat) / 5.4), 0.2) + t * 2.6;
        float2 tile = float2(floor(lon), floor(lat)), g = abs(frac(float2(lon, lat)) - 0.5);
        float glint = Dice2(tile + floor(t * 6 + Dice2(tile) * 4));
        half3 b_ = (half3(0.10, 0.11, 0.14) + (hot * 0.30 + pink * 0.25) * (0.5 + 0.5 * v.x) + half3(1, 0.95, 0.9) * 2.2 * smoothstep(0.80, 1, glint) + 0.25 * glint) * smoothstep(0.50, 0.42, max(g.x, g.y)) * (0.45 + 0.55 * v.z);
        c = lerp(c, b_, Within(far - size, px));
    }
    c = lerp(c, half3(0.02, 0.02, 0.03), Within(max(abs(p.x) - 0.0025, size - p.y), px));
    c += half3(1, 0.9, 1) * 0.05 * exp(-far * 9);
    return c;
}

// A palm, its foot at 0: how far it is from here.
float Palm(float2 p, float tall, float lean)
{
    float up = saturate(p.y / tall), reach = tall * 0.44;
    float d = max(abs(p.x - lean * up * up) - 0.022 * (1.5 - 0.7 * up) * (1 + 0.10 * sin(p.y * 40)), max(-p.y, p.y - tall));
    float2 top = p - float2(lean, tall);
    for (int i = 0; i < 8; i++)
    {
        // Out, a little up, and then down under its own weight.
        float a = (i < 4 ? -1 : 1) * (0.42 + 0.48 * (i % 4)), s = sin(a) * (1 - 0.10 * (i % 3)), k = top.x / (reach * s);
        if (k < 0 || k > 1) continue;
        float rib = reach * (cos(a) * k * 1.05 - (0.62 + 0.25 * abs(s)) * k * k), hangs = 0.115 * tall * sin(saturate(k * 1.08 - 0.02) * 3.0) * (0.72 + 0.28 * sin(k * 46 + i)), v = rib - top.y;
        d = min(d, max(-v - 0.012, v - hangs) * 0.7);
    }
    return min(d, length(top) - 0.045);
}

half3 Sunset(float2 q, float2 dome, float px, half3 hot, half3 deep, float t, float3 eye, float3 ray)
{
    float up = max(q.y, 0);
    half3 rose = half3(0.95, 0.10, 0.42), amber = half3(1.02, 0.44, 0.07);
    half3 c = lerp(half3(0.022, 0.005, 0.060) + deep * 0.5, rose * 0.22 + hot * 0.17, exp(-up * 3.8)) + amber * 0.10 * exp(-up * 11);
    c += half3(0.9, 0.85, 1) * Star(dome, t) * saturate(up * 2.4 - 0.5);
    float2 at = float2(0.36, 0.20), p = q - at;
    float size = 0.245, far = length(p), k = saturate((p.y + size) / (2 * size));
    float gap = 0.62 - 0.62 * k * 1.7, stripe = smoothstep(gap + 0.06, gap - 0.06, abs(frac(p.y / 0.047 - t * 0.35) - 0.5) * 2 + 0.0) * step(k, 0.60); // cut into slices, wider towards the bottom
    c += (rose * 0.20 + amber * 0.08) * exp(-max(far - size, 0) * 6);
    c = lerp(c, lerp(lerp(rose * 0.80, amber * 0.86, smoothstep(0.1, 0.9, k)), half3(0.10, 0.014, 0.090) + hot * 0.03, stripe), Within(far - size, px));
    // Hills, with a line of light along the top.
    for (int i = 0; i < 2; i++)
    {
        float x = q.x * (i == 0 ? 5.5 : 9) + i * 13.7, base = i == 0 ? 0.075 : 0.035;
        float high = base + (i == 0 ? 0.13 : 0.075) * abs(Wander(x) - 0.35) + 0.018 * Wander(x * 3.7) - (i == 0 ? 0.05 : 0.02) * exp(-(q.x - 0.36) * (q.x - 0.36) * 30);
        float d = q.y - high;
        c = lerp(c, half3(0.020, 0.004, 0.042) + (i == 0 ? rose * 0.05 : hot * 0.01), Within(d, px));
        c += (i == 0 ? rose * 0.7 : hot * 0.8 + 0.1) * 0.8 * smoothstep(px * 2.0 + 0.0016, 0, abs(d));
    }
    // Palms along the road.
    for (int j = 0; j < 2; j++)
    {
        float away = j == 0 ? 9 : 6;
        float2 on = (eye + ray * ((away - eye.z) / max(ray.z, 0.05))).xy;
        float cell = j == 0 ? 3.1 : 4.6, n = floor(on.x / cell + 0.5 * j), throwOf = Dice2(float2(n, j + 3));
        float2 foot = float2(on.x - (n + 0.5 - 0.5 * j) * cell - (throwOf - 0.5) * 0.9, on.y);
        c = lerp(c, half3(0.012, 0.002, 0.026) + rose * 0.02, Within(Palm(foot, 2.1 + 0.9 * throwOf, 0.5 * (throwOf - 0.4)), px * away));
    }
    return c;
}

half3 Storm(float2 q, float px, half3 hot, half3 deep, float t, half4 cue)
{
    float up = max(q.y, 0), on = max(cue.x * 0.8, saturate(cue.y * 6 + 1) * 0.85);
    // Clouds that turn round what's right above them.
    float2 p = q - float2(-0.02, 1.15);
    float far = length(p * float2(1, 1.7)), turn = 2.2 / (far + 0.35) + t * 0.30 * (0.6 + on);
    float2 s = Spun(p * float2(1, 1.7), turn);
    float cloud = Fluff(s * 2.5 + 7), fine = Fluff(s * 6.5 + 2 + cloud * 2);
    half3 c = half3(0.014, 0.014, 0.024) + deep * 0.4 + (hot * 0.55 + 0.05) * smoothstep(0.34, 0.86, cloud) * (0.18 + 0.50 * on) * (0.6 + 0.6 * fine);
    c += hot * exp(-far * 2.4) * (0.10 + 0.95 * on) + hot * 0.22 * exp(-up * 6);
    float strike = floor(t * 7), lit = step(0.66, Dice(strike + 3)) * exp(-frac(t * 7) * 3.2) * (0.35 + 0.65 * on), where_ = (Dice(strike) - 0.5) * 1.3 + 0.15;
    c += (hot * 0.4 + half3(0.45, 0.5, 0.65)) * lit * 0.55 * smoothstep(0.35, 0.8, cloud) * exp(-abs(q.x - where_) * 2.6);
    float bolt = abs(q.x - where_ + Jag(q.y * 4, strike) * 0.16);
    c += half3(1, 0.96, 1) * lit * min(0.0022 / (bolt + 0.0012), 1.7) * step(0.03, q.y);
    // Rocks on the horizon.
    for (int i = 0; i < 3; i++)
    {
        float x = q.x * (3.4 + i * 1.8) + i * 5.3, n = floor(x), f = abs(x - n - 0.5) * 2, d1 = Dice2(float2(n, i + 2.0));
        float high = (0.05 + 0.24 * d1 * d1) * (1 - i * 0.24) * saturate(1.25 - pow(f, 1.7) * 1.25) + 0.016 * Wander(q.x * 40 + i * 9) + 0.02;
        c = lerp(c, hot * (0.060 - 0.022 * i) * (0.4 + on) + half3(0.010, 0.010, 0.016), Within(q.y - high, px));
    }
    return c;
}

half3 Bamboo(float2 q, float2 dome, float px, half3 hot, half3 deep, float t, float3 eye, float3 ray)
{
    float up = max(q.y, 0);
    half3 pale = half3(0.60, 0.60, 0.56) + hot * 0.10;
    half3 c = half3(0.008, 0.020, 0.034) + deep * 0.22 + (hot * 0.045 + half3(0.018, 0.045, 0.062)) * exp(-up * 3);
    c += half3(0.7, 0.8, 1) * Star(dome, t) * saturate(up * 2 - 0.5) * 0.7;
    c += Moon(q, float2(0.32, 0.38), 0.275, px, pale);
    float wisp = smoothstep(0.46, 0.78, Fluff(float2(q.x * 1.5 - t * 0.05, q.y * 9 + 5)));
    c = lerp(c, hot * 0.022 + half3(0.030, 0.052, 0.072), wisp * 0.62 * saturate(1.3 - abs(q.y - 0.32) * 3));
    // A temple's roofs, far off.
    float2 r = (q - float2(-0.42, 0.055)) / 0.30;
    float roof = 9;
    for (int i = 0; i < 3; i++)
    {
        float2 v = r - float2(0, 0.10 + i * 0.27); float wide = 0.36 - i * 0.085, x = abs(v.x);
        roof = min(roof, max(x - wide, abs(v.y - 0.10 * x * x / wide + 0.02 * i) - 0.075 * saturate(1.15 - x / wide) - 0.012));
        roof = min(roof, max(x - wide * 0.55, abs(v.y - 0.13) - 0.13));
    }
    roof = min(roof, max(abs(r.x) - 0.012, abs(r.y - 0.90) - 0.16));
    c = lerp(c, half3(0.012, 0.022, 0.032) + hot * 0.035, Within(roof * 0.30, px));
    c += (hot * 0.05 + half3(0.035, 0.060, 0.070)) * exp(-up * 9) * (0.6 + 0.6 * Fluff(float2(q.x * 3 + t * 0.10, q.y * 8)));
    // Bamboo in three rows, the nearest the darkest.
    for (int j = 0; j < 3; j++)
    {
        float away = 7 - j * 2.1, cell = 0.62 + 0.24 * j;
        float2 on = (eye + ray * ((away - eye.z) / max(ray.z, 0.05))).xy;
        on.x += 0.030 * on.y * sin(t * 1.1 + j * 2 + floor(on.x / cell)) + j * 0.31;
        float n = floor(on.x / cell), throwOf = Dice2(float2(n, j + 9)), x = on.x - (n + 0.25 + 0.5 * throwOf) * cell - (throwOf - 0.5) * 0.05 * on.y;
        float thick = 0.034 + 0.022 * throwOf, knot = frac(on.y / 0.46 + throwOf * 3), gap = smoothstep(0.024, 0.010, abs(knot - 0.5) * 0.46);
        float open = smoothstep(0.35, 0.75, abs(on.x - 1.15) - 0.55 + 0.25 * j) ; // a clearing round the moon
        float stalk = Within(abs(x) - thick * (1 + 0.16 * gap), px * away) * step(0.30, throwOf) * open;
        half3 wood = (half3(0.020, 0.050, 0.040) + hot * 0.020) * (1.5 - 0.5 * j);
        wood += (pale * 0.20) * smoothstep(0.3, 0.95, x / thick) * (1 - gap * 0.7);
        c = lerp(c, wood * (0.35 + 0.65 * saturate(on.y)), stalk);
        // Leaves: long ones that hang, in bunches.
        for (int k = 0; k < 3; k++)
        {
            float2 g = (on + float2(k * 0.171 + 0.04 * sin(t * 0.9 + on.y * 2), k * 0.237 + j * 0.7)) * 3.1, cl = floor(g);
            float who = Dice2(cl + j * 17 + k * 5), bunch = smoothstep(0.46, 0.70, Hills(on * 1.05 + j * 7)) * smoothstep(1.0, 2.1, on.y) * (0.25 + 0.75 * open);
            float2 v = Spun(g - cl - 0.5 - 0.10 * float2(who - 0.5, 0.5 - frac(who * 9)), (frac(who * 5.3) < 0.5 ? 1 : -1) * (0.45 + 0.75 * frac(who * 3.7)));
            float leaf = abs(v.y + 0.10 * v.x * v.x) - 0.085 * (1 - v.x * v.x / 0.16) * smoothstep(-0.42, -0.1, v.x);
            c = lerp(c, (half3(0.012, 0.034, 0.030) + hot * 0.012) * (1.3 - 0.4 * j) + pale * 0.06 * who, Within(leaf, px * away * 3.1) * step(abs(v.x), 0.4) * step(1 - bunch * 0.9, frac(who * 13.1)));
        }
    }
    return c;
}

half3 Concert(float2 q, float px, half3 hot, half3 deep, float t, half4 cue)
{
    half3 pink = half3(1.10, 0.10, 0.85), white = half3(1.1, 1.0, 0.9);
    float up = max(q.y, 0), pow_ = cue.w;
    half3 c = half3(0.008, 0.006, 0.014) + deep * 0.35;
    // A wall of lamps, on which rings go out from the middle with every beat.
    float2 g = q / 0.027, cell = floor(g), mid = (cell + 0.5) * 0.027 - float2(0.12, 0.30);
    float lamp = smoothstep(0.36, 0.24, length(g - cell - 0.5)), far = length(mid * float2(1, 1.25));
    float ring = pow(saturate(0.5 + 0.5 * sin(far * 26 - t / BEAT * 6.2831853)), 3) * (0.35 + 0.65 * cue.z) + pow_ * 0.8 * exp(-abs(far - cue.y * 1.5) * 9);
    float panel = step(abs(mid.x - 0.02) , 0.60) * step(0.06, q.y) * step(q.y, 0.70);
    c += lerp(hot, pink, saturate(far * 1.6 + 0.2 * sin(t * 1.7))) * lamp * (0.045 + 0.62 * ring) * panel;
    c += lerp(hot, pink, 0.4) * 0.10 * ring * panel;
    // The truss and its lamps, whose beams sweep through the haze.
    for (int i = 0; i < 6; i++)
    {
        float2 from = float2(-0.85 + i * 0.36, 0.80);
        float a = 0.55 * sin(t * (1.1 + 0.13 * i) + i * 1.9) + (from.x - 0.1) * -0.35;
        float2 way = float2(sin(a), -cos(a)), p = q - from;
        float along = dot(p, way), off = abs(p.x * way.y - p.y * way.x), wide = 0.010 + along * 0.075;
        half3 tone = i % 3 == 0 ? white * 0.8 : i % 3 == 1 ? hot * 1.2 : pink;
        c += tone * (0.42 + 0.35 * cue.z + 0.9 * pow_) * smoothstep(wide, wide * 0.25, off) * step(0, along) * exp(-along * 1.7) * (0.65 + 0.7 * Fluff(q * 4 + float2(t * 0.25, i)));
        c += tone * 0.0022 / (dot(p, p) + 0.0006);
    }
    float bar = max(abs(q.y - 0.845) - 0.040, 0), web = min(abs(frac(q.x / 0.08 + (q.y - 0.845) / 0.08) - 0.5), abs(frac(q.x / 0.08 - (q.y - 0.845) / 0.08) - 0.5));
    c = lerp(c, half3(0.030, 0.030, 0.038), step(bar, 0) * saturate(smoothstep(0.10, 0.05, web) + step(0.032, abs(q.y - 0.845))));
    // Walls of speakers on either side.
    for (int s = 0; s < 2; s++)
    {
        float2 p = q - float2(s == 0 ? -0.62 : 0.88, 0);
        float wide = 0.20, tall = 0.47, d = max(abs(p.x) - wide, max(p.y - tall, -p.y - 1));
        if (d > px) continue;
        float2 b = float2(p.x / 0.20 + 1, p.y / 0.157), n = floor(b), v = (b - n - 0.5) * float2(0.20, 0.157);
        float cone = length(v), jump = 1 + 0.07 * cue.z;
        half3 box = half3(0.016, 0.015, 0.020) + lerp(hot, pink, s) * 0.030;
        box = lerp(box, half3(0.006, 0.006, 0.008), Within(cone - 0.064 * jump, px));
        box += (lerp(hot, pink, s) * 0.35 + 0.05) * smoothstep(px * 1.6 + 0.002, 0, abs(cone - 0.064 * jump)) * (0.5 + 0.5 * v.y / 0.06);
        box += half3(0.10, 0.10, 0.12) * Within(cone - 0.022, px) * (0.6 + v.y * 20);
        box *= smoothstep(0, 0.006, min(0.10 - abs(v.x), 0.0785 - abs(v.y)));
        c = lerp(c, box, Within(d, px));
    }
    return c;
}

// ---- the floor. p: where, in metres. wide: how much of it a pixel covers. far: how far from them

half3 Lines(float2 p, float2 wide, float size, half3 tone, float bright)
{
    float2 g = abs(frac(p / size + 0.5) - 0.5) * size, w = wide * 1.1 + 0.006, on = smoothstep(w, 0, g) * saturate(0.09 / (wide + 0.02)), soft = 0.0016 / (g * g + 0.006);
    return tone * bright * (max(on.x, on.y) + (soft.x + soft.y) * 0.28);
}

// How far a crack is, where stones or dried mud meet; and which stone this is.
float2 Cracks(float2 p)
{
    float2 i = floor(p), f = p - i;
    float one = 9, two = 9, who = 0;
    for (int y = -1; y < 2; y++)
        for (int x = -1; x < 2; x++)
        {
            float2 c = float2(x, y), at = c + float2(Dice2(i + c), Dice2(i + c + 57)) * 0.8 + 0.1 - f;
            float d = dot(at, at);
            if (d < one) { two = one; one = d; who = Dice2(i + c + 23); } else two = min(two, d);
        }
    return float2(sqrt(two) - sqrt(one), who);
}

half3 ActFloor(float act, float2 p, float2 wide, half3 hot, float t, half4 cue)
{
    float far = length(p - _DenMan.xz * step(0.99, _DenAct.w)), away = length(p);
    half3 c;
    if (act < 1.5) // a roof, and what the landing did to it
    {
        float stain = Fluff(p * 1.7 + 3), grit = Hills(p * 46);
        c = half3(0.030, 0.034, 0.046) * (0.55 + 0.8 * stain) * (0.85 + 0.3 * grit) + hot * 0.020;
        float2 seam = abs(frac(p / 1.6 + 0.37) - 0.5) * 1.6;
        c *= 0.55 + 0.45 * smoothstep(0.008 + wide.x, 0.020 + wide.x * 2, min(seam.x, seam.y));
        float since = cue.x, grown = 1 - exp(-max(since, 0) * 15), angle = atan2(p.y + 0.10, p.x - 0.02), r = length(p + float2(-0.02, 0.10));
        float glow = 0;
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.698 + 0.5 * (Dice(i + 0.7) - 0.5), reach = (0.55 + 0.95 * Dice(i * 3.1 + 2)) * grown, off = angle - a;
            off -= 6.2831853 * floor(off / 6.2831853 + 0.5);
            float side = off * r + Jag(r * 2.2, i * 5.3) * 0.12 * saturate(r * 4), left = saturate(1 - r / max(reach, 0.01));
            glow = max(glow, smoothstep(0.016 * left + 0.004 + wide.x, 0, abs(side)) * step(0.001, left) * (0.35 + 0.65 * left));
            float twig = off * r - 0.16 + 0.0 * i, k = saturate(r - reach * 0.45); // a smaller one leaves it further out
            glow = max(glow, smoothstep(0.007 + wide.x, 0, abs(side - k * (Dice(i + 9.1) - 0.5) * 1.5)) * step(reach * 0.45, r) * step(r, reach * 0.92) * 0.6);
        }
        glow *= step(0, since);
        c = lerp(c, half3(0.004, 0.004, 0.006), glow * 0.9);
        c += (hot * 1.7 + half3(0.35, 0.22, 0.12)) * glow * (0.22 + 1.5 * cue.z) * exp(-r * 0.7);
        c += (hot * 0.55 + 0.10) * cue.z * exp(-r * r * 2.2);
        float wave = since * 5.2 * exp(-since * 0.9), rim = smoothstep(0.24, 0, abs(r - wave)) * exp(-max(since, 0) * 5.5) * step(0, since);
        c += (hot + 0.5) * rim * 0.9;
    }
    else if (act < 2.5) // glass tiles with lamps under them
    {
        const float size = 0.46;
        float2 g = p / size + 0.5, cell = floor(g), in_ = abs(g - cell - 0.5);
        float beat = floor(cue.x), who = Dice2(cell + beat * 3.7), was = Dice2(cell + (beat - 1) * 3.7), tone = lerp(was, who, smoothstep(0, 0.16, frac(cue.x)));
        half3 pink = half3(1.05, 0.10, 0.75), gold = half3(1.10, 0.62, 0.10);
        half3 lamp = tone < 0.34 ? hot : tone < 0.58 ? pink : tone < 0.76 ? gold * 0.85 : hot * 0.10 + 0.02;
        float edge = smoothstep(0.49, 0.43 - wide.x, max(in_.x, in_.y)), soft = 1 - dot(in_, in_) * 1.7;
        c = lamp * edge * soft * (0.16 + 0.40 * cue.y) * exp(-away * 0.20) + half3(0.010, 0.008, 0.016);
        c += half3(1, 0.95, 0.90) * 0.30 * exp(-far * far * 5) * edge; // the spotlight on them
        c += (hot * 0.6 + pink * 0.4) * 0.6 * cue.z * smoothstep(0.10, 0, abs(far - 0.42)) ;
    }
    else if (act < 3.5) // a road of light
    {
        c = half3(0.012, 0.004, 0.026) + hot * 0.022 + half3(1.05, 0.12, 0.48) * 0.05 * exp(-abs(p.x - 0.9) * 1.1) * saturate(p.y * 0.3 + 0.4);
        c += Lines(p, wide, 0.50, lerp(half3(1.05, 0.12, 0.62), hot, 0.45), 0.62 * exp(-away * 0.13));
        // What the wheels leave behind.
        float2 track = p - _DenMan.xz;
        c += half3(1.4, 0.62, 0.20) * cue.z * exp(-track.y * track.y * 60) * smoothstep(-1.1, -0.1, track.x) * step(track.x, 0.15) * 0.9;
        float wave = cue.y * 3.4, rim = smoothstep(0.12, 0, abs(far - wave)) * exp(-max(cue.y, 0) * 7) * step(0, cue.y);
        c += (hot + 0.4) * rim * 0.7;
    }
    else if (act < 4.5) // dry ground that comes apart
    {
        float2 k = Cracks(p * 3.1), fine = Cracks(p * 9.5 + 3);
        float on = max(cue.x * 0.85, step(0, cue.y) * 0.9), gap = 0.025 + 0.055 * on * exp(-far * 0.55);
        c = (half3(0.060, 0.048, 0.044) + hot * 0.030) * (0.55 + 0.6 * k.y) * (0.75 + 0.35 * Hills(p * 30)) * (0.6 + 0.4 * smoothstep(0.02, 0.07, fine.x));
        float open = smoothstep(gap + wide.x * 3, gap * 0.4, k.x);
        c = lerp(c, half3(0.006, 0.004, 0.005), open);
        c += (hot * 2.0 + half3(0.25, 0.22, 0.20)) * open * on * exp(-far * 0.95) * (0.75 + 0.25 * sin(t * 17 + k.y * 30));
        c += hot * on * 0.32 * exp(-far * far * 1.3) * (0.9 + 0.1 * sin(t * 31));
        float wave = cue.y * 5.5, rim = smoothstep(0.35, 0, abs(far - wave)) * exp(-max(cue.y, 0) * 4.5) * step(0, cue.y);
        c += (hot * 1.3 + 0.5) * rim;
    }
    else if (act < 5.5) // moss and flat stones, in the mist
    {
        float2 k = Cracks(p * 1.55 + 1.3);
        float stone = smoothstep(0.05, 0.12, k.x) * step(0.35, k.y), rough = Fluff(p * 7);
        c = lerp(half3(0.010, 0.024, 0.018) * (0.5 + rough), half3(0.050, 0.060, 0.070) * (0.55 + 0.6 * rough), stone) + hot * 0.012;
        c += half3(0.10, 0.11, 0.11) * stone * smoothstep(0.45, 0.8, rough) * exp(-abs(p.x - 0.9) * 0.9); // moonlight on what's wet
        float mist = Fluff(p * 0.9 + float2(t * 0.14, t * 0.05)) * saturate(away * 0.30 - 0.10);
        c = lerp(c, half3(0.075, 0.095, 0.110) + hot * 0.05, mist * 0.8);
        float wave = cue.w * 2.6, rim = smoothstep(0.20, 0, abs(far - wave)) * exp(-max(cue.w, 0) * 5) * step(0, cue.w);
        c += half3(0.5, 0.55, 0.6) * rim * 0.35;
    }
    else // a stage, black and shiny
    {
        half3 pink = half3(1.10, 0.10, 0.85);
        float2 board = p / float2(1.15, 0.30);
        float gap = min(abs(frac(board.x + 0.5 * step(0.5, frac(floor(board.y) * 0.5))) - 0.5) * 1.15, abs(frac(board.y) - 0.5) * 0.30);
        c = half3(0.012, 0.011, 0.015);
        for (int i = 0; i < 4; i++)
        {
            float2 at = float2(1.5 * sin(t * (0.8 + 0.17 * i) + i * 1.7), 0.7 + 0.9 * cos(t * (0.6 + 0.13 * i) + i * 2.3)) , v = (p - at) * float2(1, 0.55);
            c += (i % 2 == 0 ? hot : pink) * (0.24 + 0.25 * cue.z) * smoothstep(0.62, 0.20, length(v));
        }
        c += half3(1.1, 0.98, 0.85) * (0.24 + 0.20 * cue.z) * smoothstep(0.75, 0.30, far);
        c *= 0.70 + 0.30 * smoothstep(0.002, 0.012 + wide.y, gap - 0.0) * 1.0;
        c += half3(1.6, 0.80, 0.25) * cue.w * 0.12 * exp(-abs(p.y - 0.75) * 2.2);
    }
    return c;
}

// What's behind one half of the picture. ray: which way we look there.
half3 ActBehind(float act, float3 ray, float px, half3 hot, half3 deep, float way)
{
    float t = _DenAct.z;
    float3 eye = _WorldSpaceCameraPos;
    eye.x *= way; ray.x *= way;
    half4 cue = Cues(act);
    float2 q = ray.xy / max(ray.z, 0.05), dome = ray.xy * 2 / (1 + ray.z); // the same as q at the horizon, but it doesn't run away right above
    half3 c = act < 1.5 ? City(q, dome, px, hot, deep, t) : act < 2.5 ? Disco(q, px, hot, deep, t, cue) : act < 3.5 ? Sunset(q, dome, px, hot, deep, t, eye, ray)
            : act < 4.5 ? Storm(q, px, hot, deep, t, cue) : act < 5.5 ? Bamboo(q, dome, px, hot, deep, t, eye, ray) : Concert(q, px, hot, deep, t, cue);
    // The floor goes on to the horizon.
    float down = max(-q.y, 1e-4), far = eye.y / down;
    float2 p = eye.xz + float2(q.x, 1) * far;
    half3 rim = act < 1.5 ? hot * 0.10 + half3(0.012, 0.014, 0.026) : act < 2.5 ? deep * 0.5 : act < 3.5 ? half3(0.20, 0.028, 0.10) + hot * 0.07 : act < 4.5 ? hot * 0.10 + 0.012 : act < 5.5 ? half3(0.040, 0.062, 0.076) + hot * 0.035 : deep * 0.4;
    half3 ground = lerp(rim, ActFloor(act, p, float2(px * far, px * far * far / max(eye.y, 0.1)), hot, t, cue), exp(-max(far - 1.5, 0) * 0.13));
    return lerp(c, ground, smoothstep(px, -px, q.y));
}

// ---- in the air. p: x and y in metres, on a pane behind them or in front. rgb is added, a is how much of what's behind it goes

half4 Over(half4 a, half4 b) { return a + b * (1 - a.a); }

// Smoke that was let go `age` seconds ago, all at once: lit from above.
half4 Puffed(float2 p, float age, float size, float seed, half3 dark, half3 light, float lasts)
{
    if (age <= 0) return 0;
    float grown = size * (0.35 + 0.65 * (1 - exp(-age * 9))) * (1 + age * 0.45);
    float2 q = p / grown, drift = float2(seed, seed * 1.7 - age * 0.55);
    float curl = Fluff(q * 1.9 + drift), fine = Fluff(q * 4.6 + drift * 1.3 + curl * 1.3), r = length(q) + (curl - 0.5) * 0.85 + (fine - 0.5) * 0.35;
    float gone = saturate(age / lasts), thick = smoothstep(1.0, 0.45, r + gone * 0.75) * (1 - gone * gone);
    half3 c = lerp(dark, light, saturate(0.42 + 0.55 * q.y + (fine - 0.5) * 1.7));
    return half4(c * thick, thick);
}

// Dust that rolls away over the floor to both sides.
half4 Rolling(float2 p, float age, float speed, float high, half3 tone, float seed)
{
    if (age <= 0 || age > 1.6) return 0;
    float out_ = speed * (1 - exp(-age * 3.4)), x = abs(p.x), front = x / max(out_, 0.05);
    float n = Fluff(float2(p.x * 3.1 - sign(p.x) * age * 1.2, p.y * 4.2 - age * 0.7) + seed), top = high * (0.35 + 0.65 * saturate(front)) * (0.5 + 1.1 * n) * (0.6 + age);
    float thick = smoothstep(top, top * 0.25, p.y) * smoothstep(1.12, 0.80, front + (n - 0.5) * 0.4) * smoothstep(0.05, 0.75, front) * exp(-age * 2.3) * smoothstep(0, 0.05, age);
    return half4(tone * (0.45 + 0.9 * n) * thick, thick) * 0.85;
}

// Bits that fly up and fall down again, `n` of them.
half3 Flung(float2 p, float age, float n, float fast, float size, half3 tone)
{
    half3 c = 0;
    if (age <= 0 || age > 1.4) return c;
    for (int i = 0; i < 16; i++)
    {
        if (i >= n) break;
        float a = 0.35 + 2.45 * Dice(i * 1.7 + 0.3), v = fast * (0.45 + 0.75 * Dice(i * 2.9 + 4));
        float2 at = float2(cos(a), sin(a)) * v * age + float2(0, 0.05 - 3.6 * age * age), way = normalize(float2(cos(a), sin(a)) * v + float2(0, -7.2 * age));
        at.y = max(at.y, 0.01);
        float2 d = p - at; float along = dot(d, way), off = dot(d, float2(-way.y, way.x));
        c += tone * smoothstep(size, size * 0.2, length(float2(along * 0.35, off))) * saturate(1.3 - age * 1.1);
    }
    return c;
}

// One sheet of petals, leaves or paper that comes down. g: how many across a metre.
half4 Flutter(float2 p, float t, float g, float fall, float side, float seed, float many, half3 one, half3 two)
{
    float2 q = float2(p.x * g + side * t + 0.35 * sin(t * 1.3 + p.y * 2 + seed), p.y * g + fall * t), cell = floor(q);
    float who = Dice2(cell + seed), turn = t * (2.2 + 3 * who) + who * 40;
    float2 at = 0.5 + 0.26 * float2(sin(turn * 0.7), cos(turn * 0.9 + who * 9)), v = Spun(q - cell - at, turn * 0.6 + who * 6);
    v.y /= max(abs(cos(turn)), 0.18); // it turns over
    float on = Within(length(v * float2(0.62, 1.35)) - 0.105, 0.035) * step(1 - many, who);
    return half4(lerp(one, two, frac(who * 7.3)) * (0.55 + 0.45 * abs(cos(turn))) * on, on);
}

// Where the pane is seen through at a depth: things are next to somebody who isn't on it.
float2 AtDepth(float2 p, float pane, float z)
{
    float3 eye = _WorldSpaceCameraPos; eye.x *= _DenMan.w;
    return eye.xy + (p - eye.xy) * ((z - eye.z) / (pane - eye.z));
}

half4 ActAir(float act, float3 world, bool front, half3 hot)
{
    float2 p = world.xy;
    float t = _DenAct.z;
    half4 cue = _DenCue, c = 0;
    float2 man = _DenMan.xy, here = AtDepth(p, world.z, _DenMan.z), q = here - man;
    float seed = front ? 3.7 : 0;
    if (act < 1.5)
    {
        float since = cue.x, before = saturate(-since * 9);
        // Air that rushes past, and what glows round them on the way down.
        float lane = floor(p.x * 13 + seed), throwOf = Dice(lane + 0.3), run = frac(p.y * (0.16 + 0.10 * throwOf) + t * (3.1 + 1.8 * throwOf) + throwOf * 7);
        float streak = smoothstep(0.30, 0.0, abs(frac(p.x * 13 + seed) - 0.5)) * smoothstep(0, 0.6, run) * smoothstep(1, 0.92, run) * step(0.62, throwOf);
        c.rgb += (hot * 0.6 + half3(0.45, 0.50, 0.60)) * streak * before * (front ? 0.55 : 0.8);
        if (!front)
        {
            float trail = max(q.y - 0.3, 0), wide = (0.20 + 0.05 * trail) * sqrt(saturate(q.y * 1.6 + 0.16)) + 0.001, flame = Fluff(float2(q.x * 6, q.y * 1.6 - t * 9)) * 1.3;
            c.rgb += (hot * 1.5 + half3(0.55, 0.32, 0.12)) * smoothstep(wide, 0, abs(q.x) - 0.10 * flame) * exp(-trail * 0.75) * smoothstep(-0.10, 0.55, q.y) * before * (0.35 + 0.9 * flame);
        }
        half3 dust = half3(0.17, 0.17, 0.19) + hot * 0.10;
        c = Over(c, Rolling(here - float2(0.02, 0), since, front ? 1.25 : 1.9, front ? 0.16 : 0.42, dust * (front ? 0.75 : 1.1), 2 + seed));
        c.rgb += Flung(here, since, front ? 9 : 16, front ? 2.7 : 3.3, front ? 0.020 : 0.017, front ? half3(0.05, 0.05, 0.06) + hot * 0.35 : hot * 1.6 + half3(0.5, 0.3, 0.12));
        // Glowing dust that goes on hanging about.
        for (int i = 0; i < 7; i++)
        {
            float life = t * 0.42 + Dice(i * 3.3 + seed), k = frac(life), n = floor(life);
            float2 at = float2((Dice(i + n * 7.7 + seed) - 0.5) * 2.4 + 0.10 * sin(t * 1.7 + i), 0.05 + 1.1 * k);
            c.rgb += (hot * 1.3 + 0.2) * smoothstep(0.012, 0.002, length(p - at)) * sin(k * 3.14) * step(0.05, since);
        }
    }
    else if (act < 2.5)
    {
        if (!front) // a light from right above
        {
            float up = max(2.9 - p.y, 0), wide = 0.10 + up * 0.17, off = abs(here.x - man.x * saturate(up / 2.9));
            c.rgb += half3(1, 0.93, 0.86) * 0.085 * smoothstep(wide, wide * 0.45, off) * step(0, p.y) * (0.8 + 0.5 * Fluff(p * 2.4 + float2(t * 0.2, t * 0.1)));
            // Rings of light round the spin.
            for (int i = 0; i < 3; i++)
            {
                float2 e = (q - float2(0, 0.22 + 0.33 * i + 0.04 * sin(t * 9 + i))) * float2(1, 5.5);
                float turn = atan2(e.y, e.x) + t * (15 - i * 2) + i * 2;
                c.rgb += (i == 1 ? half3(1.05, 0.62, 0.10) : hot + 0.15) * smoothstep(0.050, 0, abs(length(e) - 0.40 + 0.04 * i)) * (0.35 + 0.65 * frac(turn * 0.15915494)) * cue.z;
            }
        }
        // Glitter, and twinkles where the shoes are.
        for (int i = 0; i < 9; i++)
        {
            float life = t * (0.7 + 0.5 * Dice(i + 2.2)) + Dice(i * 5.1 + seed), k = frac(life), n = floor(life);
            float2 at = float2((Dice(n * 3.1 + i + seed) - 0.42) * 2.6, 0.15 + 1.5 * Dice(n + i * 7.7)), d = abs(p - at);
            float star = 0.0016 / (d.x * d.y * 26 + 0.004 + dot(d, d) * 2.2) * sin(k * 3.14159);
            c.rgb += (Dice(i + 0.9) < 0.5 ? half3(1, 0.85, 0.6) : hot * 0.6 + 0.5) * min(star, 1.2) * smoothstep(0.12, 0.0, max(d.x, d.y)) * 0.8;
        }
        for (int f = 0; f < 2 && front; f++)
        {
            float2 d = abs(q - float2(f == 0 ? -0.05 : 0.06, 0.05));
            c.rgb += half3(1, 0.92, 0.75) * cue.w * min(0.0012 / (d.x * d.y * 30 + 0.0022 + dot(d, d) * 1.5), 1.6) * smoothstep(0.34, 0, max(d.x, d.y));
        }
    }
    else if (act < 3.5)
    {
        float lane = floor(p.y * 21 + seed), throwOf = Dice(lane + 0.6), run = frac(p.x * (0.24 + 0.14 * throwOf) + t * (2.2 + 1.5 * throwOf) + throwOf * 5);
        float streak = smoothstep(0.42, 0.0, abs(frac(p.y * 21 + seed) - 0.5)) * smoothstep(1, 0.4, run) * smoothstep(0, 0.07, run) * step(0.70, throwOf);
        c.rgb += (throwOf > 0.86 ? half3(1.1, 0.25, 0.65) : hot + 0.25) * streak * cue.x * (front ? 0.26 : 0.42) * step(0.05, p.y);
        // Dust where they come down, and sparks off the wheels as they slide.
        c = Over(c, Rolling(q * float2(1, 1) + float2(0, man.y), cue.y, 0.95, 0.20, half3(0.22, 0.12, 0.18) + hot * 0.08, 5 + seed));
        for (int i = 0; i < 12; i++)
        {
            float life = t * 5.5 + Dice(i * 2.3 + seed), k = frac(life), n = floor(life), a = 0.12 + 0.75 * Dice(n + i * 3.7);
            float2 at = float2(0.10, 0.02) + float2(cos(a), sin(a)) * (0.5 + 0.7 * Dice(n * 1.3 + i)) * k + float2(0, -0.55 * k * k);
            float2 way = normalize(float2(cos(a), sin(a) - 1.1 * k)), d = q - at;
            c.rgb += half3(1.6, 0.85, 0.30) * 1.6 * cue.z * smoothstep(0.011, 0.002, length(float2(dot(d, way) * 0.25, dot(d, float2(-way.y, way.x))))) * (1 - k);
        }
float2 nose = abs(q - float2(0.40, 0.98)); // it's in their hand
        c.rgb += half3(1.3, 0.9, 0.7) * cue.w * min(0.0016 / (nose.x * nose.y * 30 + 0.002 + dot(nose, nose) * 2), 1.4) * smoothstep(0.4, 0, length(nose));
    }
    else if (act < 4.5)
    {
        float charge = cue.x, since = cue.y, after = step(0, since), on = lerp(charge, 1 - 0.45 * smoothstep(0.7, 1.2, since), after), wide = lerp(0.30 + 0.12 * charge, 0.42 + 0.30 * cue.z, after);
        // Flames of light, all round them: tongues that climb.
        float2 v = q - float2(0, 0.05);
        float high = lerp(0.9 + 0.35 * charge, 1.75, after), k = saturate(v.y / high), body = wide * (0.62 + 0.75 * sin(saturate(k * 0.9 + 0.12) * 3.1)) * (1 - 0.45 * k);
        float lick = Fluff(float2(v.x * 4.6 + 0.6 * sin(t * 3 + v.y * 3) + seed, v.y * 1.9 - t * 4.4)), fine = Fluff(float2(v.x * 10 - seed, v.y * 3.6 - t * 7.5));
        float edge = abs(v.x) + (lick - 0.5) * (0.34 + 0.30 * k) + (fine - 0.5) * 0.14 - body, flame = smoothstep(0.12, -0.16, edge) * smoothstep(1.05, 0.55, k + (lick - 0.5) * 0.6) * smoothstep(-0.10, 0.06, v.y);
        float rim = exp(-edge * edge * 90) * smoothstep(1.0, 0.4, k) * smoothstep(-0.10, 0.06, v.y);
        half3 fire = hot * 1.25 + half3(0.20, 0.17, 0.15), core = hot * 0.7 + half3(0.95, 0.90, 0.80);
        c.rgb += (front ? fire * rim * 0.09 : fire * flame * (0.13 + 0.17 * fine) + core * rim * 0.30) * on * (0.88 + 0.12 * sin(t * 53));
        if (!front) c.rgb += fire * 0.09 * on * exp(-dot(v - float2(0, 0.6), v - float2(0, 0.6)) * 1.4) + core * 0.16 * cue.z * smoothstep(0.42, 0.0, abs(v.x)) * smoothstep(-0.05, 0.1, p.y); // a pillar
        // Flashes that crawl over it.
        for (int i = 0; i < 3; i++)
        {
            float beat = floor(t * 13 + i * 0.37), a = (Dice(beat + i * 7.7) - 0.5) * 1.7, y0 = 0.15 + 0.85 * Dice(beat * 1.7 + i + seed), off = v.x * cos(a) - (v.y - y0) * sin(a), along = v.x * sin(a) + (v.y - y0) * cos(a);
            float bolt = abs(off - (i - 1) * 0.30 + Jag(along * 4 + seed, beat + i) * 0.24);
            c.rgb += (hot * 0.45 + half3(0.80, 0.82, 0.95)) * min(0.0022 / (bolt + 0.0018), 0.9) * smoothstep(0.42, 0.20, abs(along)) * step(0.52, Dice(beat * 2.3 + i * 3.1)) * smoothstep(0.35, 0.8, on) * (front ? 0.7 : 1);
        }
        // Dirt that's drawn up, and thrown out.
        for (int j = 0; j < 10; j++)
        {
            float life = t * (0.8 + 0.8 * Dice(j + 1.3)) + Dice(j * 3.9 + seed), m = frac(life), n = floor(life);
            float2 at = float2((Dice(n * 5.3 + j + seed) - 0.5) * 1.7, m * 1.5);
            c.rgb += (hot * 1.5 + 0.35) * smoothstep(0.013, 0.003, length((p - at) * float2(1, 0.45))) * sin(m * 3.14159) * on;
        }
        c = Over(c, Rolling(here, since, 2.3, front ? 0.20 : 0.50, half3(0.20, 0.16, 0.15) + hot * 0.22, 8 + seed));
        c.rgb += Flung(here, since, 14, 3.9, 0.018, hot * 1.4 + half3(0.4, 0.3, 0.2));
        float ring = length(v - float2(0, 0.55)), out_ = since * 5.0;
        c.rgb += core * after * smoothstep(0.16, 0, abs(ring - out_)) * exp(-since * 6) * 0.20;
    }
    else if (act < 5.5)
    {
        half3 dark = half3(0.050, 0.052, 0.075) + hot * 0.06, light = half3(0.52, 0.54, 0.60) + hot * 0.12;
        float2 first = float2(-0.42, 0.55), last = float2(-0.06, 1.15), off = AtDepth(p, world.z, 1.15); // that's where they are the first time
        // Something small falls, and there's smoke. The first two times that's further back, behind the pane in front.
        if (!front)
        {
            float k = saturate((cue.x + 0.24) / 0.24);
            c.rgb += half3(1.2, 1.0, 0.8) * smoothstep(0.022, 0.008, length(off - float2(-0.42, 1.9 - 1.85 * k * k))) * step(cue.x, 0) * step(0.02, k);
        }
        else
        {
            c = Puffed(off - first - float2(0, 0.02), cue.x, 1.10, 2.1, dark, light, 0.75);
            c = Over(Puffed(off - first, cue.y, 1.20, 6.4, dark, light, 0.80), c);
        }
        c = Over(Puffed(AtDepth(p, world.z, 0) - last, cue.z, front ? 0.50 : 0.80, front ? 11.2 : 14.9, dark, light, front ? 0.42 : 0.95), c);
        c.rgb += (hot + half3(0.9, 0.85, 0.8)) * 0.8 * exp(-max(cue.x, 0) * 22) * step(0, cue.x) * exp(-dot(off - first, off - first) * 7);
        c.rgb += (hot + half3(0.9, 0.85, 0.8)) * 0.8 * exp(-max(cue.z, 0) * 22) * step(0, cue.z) * exp(-dot(p - last, p - last) * 7);
        c = Over(Rolling(here, cue.w, 1.15, front ? 0.12 : 0.26, light * 0.55, 4 + seed), c);
        // Petals.
        half3 petal = half3(1.0, 0.42, 0.52), leaf = lerp(petal, hot * 0.8 + 0.15, 0.45);
        c = Over(Flutter(p, t, front ? 2.8 : 4.6, front ? 0.95 : 1.5, front ? 1.25 : 1.7, 5 + seed, front ? 0.24 : 0.36, petal * 0.85, leaf * 0.85), c);
        // Their eyes, for a moment.
        c.rgb += half3(1, 0.96, 0.9) * (front ? 1 : 0) * exp(-abs(cue.w - 0.52) * 11) * min(0.0010 / (abs(q.x - 0.075) * abs(q.y - 0.845) * 34 + 0.0016 + dot(q - float2(0.075, 0.845), q - float2(0.075, 0.845)) * 2.6), 1.5) * smoothstep(0.30, 0, length((q - float2(0.075, 0.845)) * float2(1, 2)));
    }
    else
    {
        float since = cue.y;
        if (!front) // jets of sparks at the back of the stage
            for (int i = 0; i < 4; i++)
            {
                float2 v = p - float2(-1.15 + i * 0.83, 0.02);
                float on = step(0, since) * smoothstep(0, 0.10, since) * (0.30 + 0.70 * exp(-max(since - 0.35, 0) * 1.5)), high = 1.75 * on * smoothstep(0, 0.16, since) + 0.001, k = v.y / high;
                float wide = 0.045 + 0.24 * saturate(k) * saturate(k), n = Fluff(float2(v.x * 13, v.y * 5 - t * 13) + i * 3), grain = Hills(float2(v.x * 70, v.y * 24 - t * 42) + i * 9);
                float jet = smoothstep(wide, wide * 0.15, abs(v.x + (n - 0.5) * 0.08)) * smoothstep(1.05, 0.15, k + (n - 0.5) * 0.5) * step(0, v.y);
                c.rgb += (half3(1.6, 0.80, 0.24) * (0.45 + 1.4 * smoothstep(0.62, 0.85, grain)) + half3(0.8, 0.6, 0.35) * smoothstep(0.4, 0, k)) * jet * on * 1.15;
                c.rgb += half3(1.5, 0.75, 0.25) * 0.16 * on * exp(-dot(v - float2(0, 0.35), v - float2(0, 0.35)) * 4);
            }
        for (int m = 0; m < 12; m++) // their knees strike sparks
        {
            float life = t * 4.6 + Dice(m * 2.9 + seed), k = frac(life), n = floor(life), a = 2.0 + 0.9 * Dice(n + m * 3.3);
            float2 at = float2(0.02, 0.03) + float2(cos(a), sin(a) * 0.8) * (0.5 + 0.9 * Dice(n * 1.9 + m)) * k + float2(0, -0.6 * k * k), way = normalize(float2(cos(a), sin(a) * 0.8 - 1.2 * k)), d = q - at;
            c.rgb += half3(1.6, 0.90, 0.35) * 1.5 * cue.x * step(0.05, t) * smoothstep(0.011, 0.002, length(float2(dot(d, way) * 0.25, dot(d, float2(-way.y, way.x))))) * (1 - k);
        }
        // What the chord does to the air.
        float2 v2 = q - float2(-0.02, 0.68);
        for (int r = 0; r < 3; r++)
        {
            float age = since - r * 0.10, ring = length(v2);
            c.rgb += (r == 1 ? half3(1.1, 0.10, 0.85) : hot + 0.25) * smoothstep(0.035, 0, abs(ring - age * 2.9)) * exp(-max(age, 0) * 5.5) * step(0, age) * (front ? 0 : 0.9);
        }
        // Paper, once it's loud.
        float rain = smoothstep(0.05, 0.4, since), top = 2.6 - 1.9 * (since - 0.05);
        half4 paper = Flutter(p, t, front ? 3.1 : 5.2, front ? 1.9 : 2.8, 0.35, 21 + seed, 0.34, hot * 0.9 + 0.12, half3(1.05, 0.85, 0.35));
        c = Over(paper * rain * smoothstep(top - 0.2, top + 0.2, p.y), c);
        if (front) // hands of whoever is at the front, on the beat
        {
            float x = p.x / 0.27 + 0.4, n = floor(x), f = (x - n - 0.5) * 0.27, who = Dice2(float2(n, 4)), hop = 0.030 * cue.z * step(0, since) + 0.012 * sin(t * 5 + who * 20), high = 0.02 + 0.13 * who + hop, lean = f - 0.05 * (who - 0.5) - 0.12 * (who - 0.5) * p.y;
            float arm = max(abs(lean) - 0.019 - 0.05 * saturate(high - p.y), p.y - high), hand = length((float2(lean, p.y - high - 0.018)) * float2(1, 0.85)) - 0.034;
            float d = min(arm, hand);
            for (int j = 0; j < 4; j++) { if (j == 1 && who > 0.5 || j == 2 && who > 0.5) continue; float s = (j - 1.5) * 0.017; d = min(d, Bit(float2(lean, p.y - high), float2(s, 0.03), float2(s * 1.5, 0.092)) - 0.0082); }
            float on = Within(d, 0.004) * step(0.28, frac(who * 5.7));
            c = Over(half4((half3(0.004, 0.003, 0.006) + (hot * 0.12 + 0.02) * smoothstep(0.007, 0.0, abs(d + 0.003))) * on, on), c);
        }
    }
    return c;
}
#endif
