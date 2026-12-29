// What CurseTape.shader does. Plain enough to be read as GLSL as well.
// The colours were measured in a still from the film "Skinamarink": its black is (57, 37, 66), and its brightest carpet
// (72, 130, 220). Both ends are here: there's no black, and blue is what's left of most light.
#ifndef CURSE_TAPE_INCLUDED
#define CURSE_TAPE_INCLUDED

sampler2D _Glow1, _Glow2, _Glow3, _Glow4; // the bright parts, each softer than the one before
float4 _Tape;    // x: how near it is, y: a jolt, z: black (all 0 to 1), w: seconds
float _TapeWide; // the picture's width divided by its height

float TapeHash(float2 p)
{
    float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float TapeNoise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(TapeHash(i), TapeHash(i + float2(1.0, 0.0)), f.x), lerp(TapeHash(i + float2(0.0, 1.0)), TapeHash(i + float2(1.0, 1.0)), f.x), f.y);
}

float TapeCloud(float2 p)
{
    float s = 0.0, a = 0.5;
    for (int i = 0; i < 4; i++) { s += a * TapeNoise(p); p = p * 2.03 + 7.1; a *= 0.5; }
    return s / 0.9375;
}

/// Clumps, a little taller than wide, as on a tape that was copied too often. About -1 to 1.
float TapeGrain(float2 q, float seed)
{
    float a = TapeNoise(q * float2(0.40, 0.27) + seed * 337.0), b = TapeNoise(q * float2(0.55, 0.36) + 91.0 + seed * 153.0), c = TapeNoise(q * float2(0.95, 0.70) + seed * 219.0);
    return (a * 0.9 + b * 0.8 + c * 0.45 - 1.075) * 1.5;
}

float TapeGrey(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }

/// A smaller picture of `from`. texel: how big its pixels are, least: how bright something has to be to be kept (0: all of it is).
float3 TapeLess(sampler2D from, float2 at, float2 texel, float least)
{
    float3 c = float3(0.0, 0.0, 0.0);
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++)
            c += min(tex2Dlod(from, float4(at + float2(x, y) * texel * 1.2, 0.0, 0.0)).rgb, float3(40.0, 40.0, 40.0)) * (x == 0 ? 2.0 : 1.0) * (y == 0 ? 2.0 : 1.0) / 16.0;
    return c * (least > 0.0 ? smoothstep(least, least * 2.0, max(c.r, max(c.g, c.b))) : 1.0);
}

/// The picture, as a screen shows it.
float3 TapeFilm(sampler2D light, float2 at)
{
    float tick = floor(_Tape.w * 24.0), aspect = _TapeWide, near = _Tape.x;
    float seed = TapeHash(float2(tick, 1.0)), other = TapeHash(float2(tick, 2.0));
    float2 q = at * float2(aspect, 1.0) * 720.0; // everything is measured on a picture of 720 lines
    float2 weave = (float2(TapeNoise(float2(tick * 0.31, 1.0)), TapeNoise(float2(tick * 0.27, 5.0))) - 0.5) * float2(0.0022, 0.0034) * (1.0 + 7.0 * _Tape.y);
    float2 d = at + weave - 0.5, p = 0.5 + d * (0.97 + 0.05 * dot(d, d));

    // Out of focus.
    float2 dot1 = float2(1.0 / aspect, 1.0) / 720.0;
    float3 c = float3(0.0, 0.0, 0.0);
    float all = 0.0;
    for (int y = -2; y <= 2; y++)
        for (int x = -2; x <= 2; x++)
        {
            float w = exp(-float(x * x + y * y) * 0.34);
            c += min(tex2Dlod(light, float4(p + float2(x, y) * dot1 * 1.15, 0.0, 0.0)).rgb, float3(30.0, 30.0, 30.0)) * w;
            all += w;
        }
    c /= all;

    // The chip can only take so much. Whatever is bright burns out to white, and smears up, down and sideways.
    float4 at4 = float4(p, 0.0, 0.0);
    c += tex2Dlod(_Glow1, at4).rgb * 0.06 + tex2Dlod(_Glow2, at4).rgb * 0.10 + tex2Dlod(_Glow3, at4).rgb * 0.16 + tex2Dlod(_Glow4, at4).rgb * 0.22;
    for (int i = -6; i <= 6; i++)
    {
        float w = exp(-abs(float(i)) * 0.42);
        c += tex2Dlod(_Glow1, float4(p + float2(0.0, float(i) * 0.012), 0.0, 0.0)).rgb * w * 0.10 + tex2Dlod(_Glow1, float4(p + float2(float(i) * 0.0107 / aspect, 0.0), 0.0, 0.0)).rgb * w * w * 0.05;
    }
    c *= 1.0 + 0.06 * (TapeNoise(float2(tick * 0.7, 3.0)) - 0.5) - 0.10 * step(0.988, TapeHash(float2(tick, 8.0)));

    float grey = TapeGrey(c), most = max(c.r, max(c.g, c.b));
    float3 one = float3(1.0, 1.0, 1.0), hue = lerp(pow(max(c, 0.0) / max(most, 0.0001), 0.4545 * one), one, 0.04);
    float t = pow(1.0 - exp(-max(most, 0.0) * 2.6), 0.95), hot = smoothstep(1.1, 4.0, grey);
    // Grain is thickest where it's nearly dark, and closes in when the thing is near.
    float n = TapeGrain(q, seed), much = lerp(1.0, 0.62, smoothstep(0.2, 0.9, t)) * (1.0 - 0.8 * hot);
    t = saturate(t + n * 0.085 * much * (0.35 + 1.5 * t) * (1.0 + 0.8 * near));
    // The black isn't black: wine red at the top and to the right, violet to the left and below.
    float3 black = lerp(float3(0.205, 0.150, 0.290), float3(0.262, 0.138, 0.232), smoothstep(0.25, 1.15, at.y * 0.55 + at.x * 0.55 + 0.35 * (TapeCloud(at * 2.2 + tick * 0.004) - 0.5)));
    float3 film = lerp(black * 0.90, lerp(hue * float3(0.98, 0.98, 0.90), float3(1.0, 1.0, 0.97), hot), t);
    film *= 1.0 + n * 0.20 * much * (1.0 + 0.5 * near);
    film += float3(TapeGrain(q * 0.7, other), TapeGrain(q * 0.7 + 40.0, other) * 0.6, TapeGrain(q * 0.7 + 80.0, other)) * 0.020 * much;
    // Sparks: single grains that got more light than the rest.
    float2 s = q * float2(0.52, 0.40), cell = floor(s), off = s - cell - 0.5;
    float spark = smoothstep(0.93, 1.0, TapeHash(cell + seed * 311.0)) * exp(-dot(off, off) * 7.0) * TapeHash(cell + 7.0 + other * 97.0) * (0.45 + 0.9 * TapeNoise(q * 0.02 + 9.0 + other * 5.0));
    film += spark * float3(0.25, 0.20, 0.27) * much * (1.0 + 0.6 * near);
    film = lerp(film, float3(0.045, 0.030, 0.055) * (1.0 + 0.8 * n), _Tape.z);
    // Blocks, and a line where the tape is worn.
    film += (TapeHash(floor(q / 16.0) + floor(tick / 5.0)) - 0.5) * 0.010;
    float when = floor(tick / 9.0);
    film += 0.06 * step(0.86, TapeHash(float2(when, 4.0))) * smoothstep(1.4, 0.0, abs(q.x - TapeHash(float2(when, 6.0)) * aspect * 720.0 - 2.0 * TapeNoise(float2(q.y * 0.02, tick))));
    float2 v = at - 0.5;
    film *= 1.0 - smoothstep(0.20, 0.60, dot(v, v)) * 0.40;
    return max(film, 0.0);
}

#endif
