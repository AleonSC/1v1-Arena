// What everything in Quiet Please is made of: print, which only shows where a sound is. All the light is worked out here: the rings that
// run out from every sound, and the lamps that the loudest of them are. QuietView.cs says where they are.
#ifndef QUIET_INCLUDED
#define QUIET_INCLUDED
#include "UnityCG.cginc"

#define WAVES 12
#define LAMPS 5
#define RODS 30

float4 _QuietWave[WAVES];    // x, z, how far it has got, how far it goes
float4 _QuietWaveInk[WAVES]; // colour, strength
float4 _QuietLamp[LAMPS];    // at, and how far it reaches. Only the first two throw shadows.
float4 _QuietLampInk[LAMPS]; // colour, how fast it falls off
float4 _QuietRodA[RODS];     // what throws the shadow of a person, ten rods each: from, and how thick it is there
float4 _QuietRodB[RODS];
float4 _QuietBody[3];        // x, z, how far round it, and 0 if there's nobody
float4 _QuietSky;            // the little light there is everywhere, and how much of it comes from below
sampler2D _Sheet;             // the print that this is made of
sampler2D _QuietWalls;       // seen from each of the first two lamps, all the way round: how far the next tall thing is and how tall, then the same for low things

/// From linear to what the project draws in.
float4 QuietOut(float3 c, float a)
{
#ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(saturate(c));
#endif
    return float4(c, a);
}

/// The sheet of print laid on from the three sides, by where this is on the thing itself.
float QuietInk(float3 at, float3 n, float per)
{
    float3 a = abs(n), q = at * per, dx = ddx(q), dy = ddy(q);
    float2 uv, u, v;
    if (a.y > a.x && a.y > a.z) { uv = -q.xz; u = -dx.xz; v = -dy.xz; }
    else if (a.x > a.z) { float s = n.x > 0.0 ? 1.0 : -1.0; uv = float2(q.z * s, q.y); u = float2(dx.z * s, dx.y); v = float2(dy.z * s, dy.y); }
    else { float s = n.z > 0.0 ? -1.0 : 1.0; uv = float2(q.x * s, q.y); u = float2(dx.x * s, dx.y); v = float2(dy.x * s, dy.y); }
    return tex2Dgrad(_Sheet, uv, u, v).r;
}

/// The rings of sound that are passing just here.
float3 QuietHeard(float3 p)
{
    float3 sum = 0.0;
    for (int i = 0; i < WAVES; i++)
    {
        float4 w = _QuietWave[i], c = _QuietWaveInk[i];
        float d = length((p - float3(w.x, 0.8, w.y)) * float3(1.0, 0.7, 1.0)), off = (d - w.z) / 0.3;
        float ring = exp(-off * off), trail = d < w.z ? 0.22 * smoothstep(w.z - 5.0, w.z - 1.0, d) * (1.0 - smoothstep(w.z - 3.5, w.z, d) * 0.5) : 0.0;
        sum += c.rgb * (c.w * (ring + trail) * saturate(1.0 - d / max(w.w, 0.01)));
    }
    return sum;
}

/// How much of a lamp gets past the shelves. They stand straight up, so that is a question of how far away they are on the floor, and how tall.
float QuietPast(int lamp, float3 from, float3 p)
{
    float2 off = p.xz - from.xz;
    float d = length(off), round = atan2(off.x, off.y) * 0.15915494 + 0.5, sum = 0.0;
    for (int k = -1; k < 2; k++)
    {
        float4 w = tex2Dlod(_QuietWalls, float4(frac(round + k * 0.0012), (lamp + 0.5) * 0.5, 0.0, 0.0));
        float2 gone = step(w.xz + 0.43, d.xx);                                  // behind it
        float2 over = from.y + (p.y - from.y) * (w.xz + 0.05) / max(d, 0.01);   // how high the light goes past it
        float2 dark = gone * (1.0 - smoothstep(w.yw - 0.03, w.yw + 0.03, over));
        sum += (1.0 - dark.x) * (1.0 - dark.y);
    }
    return sum / 3.0;
}

/// And past one rod: how near the light comes to it on its way.
float QuietRod(float3 p, float3 ray, float4 a, float4 b)
{
    float3 v = b.xyz - a.xyz, r = p - a.xyz;
    float rr = dot(ray, ray), vv = max(dot(v, v), 1e-5), rv = dot(ray, v), c = dot(ray, r), f = dot(v, r);
    float s = saturate((rv * f - c * vv) / max(rr * vv - rv * rv, 1e-5)), t = saturate((rv * s + f) / vv);
    s = saturate((rv * t - c) / rr);
    float near = length(r + ray * s - v * t), thick = lerp(a.w, b.w, t), soft = 0.015 + 0.05 * s;
    return smoothstep(thick - soft, thick + soft, near);
}

/// me: which of the three this is a part of, or -1. Nobody throws a shadow on themselves.
float3 QuietLit(float3 p, float3 n, float me)
{
    float3 sum = _QuietSky.rgb * lerp(_QuietSky.w, 1.0, n.y * 0.5 + 0.5);
    for (int i = 0; i < LAMPS; i++)
    {
        float4 l = _QuietLamp[i], c = _QuietLampInk[i];
        float3 ray = l.xyz - p;
        float d = length(ray), on = dot(n, ray) / max(d, 1e-3), edge = d / max(l.w, 0.01);
        edge = saturate(1.0 - edge * edge * edge * edge);
        float k = max(on, 0.0) * edge * edge * pow(max(d, 0.8), -c.w);
        [branch] if (i < 2 && k * max(c.r, max(c.g, c.b)) > 0.002)
        {
            k *= QuietPast(i, l.xyz, p + n * 0.03);
            for (int b = 0; b < 3; b++)
            {
                float4 body = _QuietBody[b];
                float2 to = ray.xz, r = p.xz - body.xy;
                float2 miss = r + to * saturate(-dot(r, to) / max(dot(to, to), 1e-4));
                [branch] if (body.w > 0.5 && abs(me - b) > 0.5 && dot(miss, miss) < body.z * body.z)
                    for (int j = 0; j < 10; j++) k *= QuietRod(p, ray, _QuietRodA[b * 10 + j], _QuietRodB[b * 10 + j]);
            }
        }
        sum += c.rgb * k;
    }
    return sum * 0.31831;
}

/// Black, with letters on it, and louder where a sound is just passing. grey: of the model. look: metres a sheet is wide (one over), how much shows between the letters, how much the grey counts, and how much it shines by itself.
float3 QuietPrint(float3 rest, float3 restN, float3 p, float3 n, float grey, float3 tint, float4 look, float me)
{
    float ink = QuietInk(rest, restN, look.x);
    float3 c = tint * ((1.0 - look.z + look.z * saturate(grey * 1.5)) * lerp(look.y, 1.0, ink));
    return c * (QuietLit(p, n, me) + QuietHeard(p) + look.w);
}
#endif
