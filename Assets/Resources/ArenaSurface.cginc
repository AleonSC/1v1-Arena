// What the pixels of the Arena/Art shaders look like: solid surfaces, window glass, puffs of smoke and the
// sea of clouds. Needs ArenaArt.cginc and ArenaSky.cginc.
#ifndef ARENA_SURFACE_INCLUDED
#define ARENA_SURFACE_INCLUDED

sampler2D _MapA;  // rgb: colour (0.5 leaves the paint alone), a: roughness
sampler2D _MapB;  // rg: slopes, b: dirt in the hollows, a: holes
float4 _Skin;     // x: tiles per metre, y: how strong the bumps are, z: metal, w: how much light passes through
float4 _Look;     // x: kind (0 solid, 1 lamp, 2 tower block, 3 water, 4 leaves), y: roughness added, z: patchiness

/// Lamps and screens. anim: y seed, z strength, w kind (0 steady, 1 television, 2 row of LEDs, 3 flame, 4 colours).
float3 ArtLamp(float3 paint, float2 uv, float4 anim)
{
    float3 c = ArtLinear(paint);
    float t = _ArtWind.x + anim.y * 37.0;
    if (anim.w > 3.5) c = 0.25 + 0.75 * cos(t * 0.9 + float3(0.0, 2.1, 4.2)) * cos(t * 0.9 + float3(0.0, 2.1, 4.2));
    else if (anim.w > 2.5) c *= 0.75 + 0.5 * ArtNoise(float2(t * 7.0, anim.y));
    else if (anim.w > 1.5)
    {
        float2 q = float2(floor(uv.x * 14.0), floor(uv.y * 3.0));
        float h = ArtHash(q + anim.y * 91.0), on = step(0.35, ArtHash(q + floor(t * (1.0 + h * 5.0)) * 0.7 + 3.0));
        float2 f = frac(float2(uv.x * 14.0, uv.y * 3.0)) - 0.5;
        float3 led = h < 0.55 ? float3(0.1, 1.0, 0.35) : h < 0.85 ? float3(0.1, 0.5, 1.0) : float3(1.0, 0.4, 0.05);
        c = led * on * smoothstep(0.42, 0.25, max(abs(f.x), abs(f.y))) + 0.004;
    }
    else if (anim.w > 0.5)
    {
        // Shots of something or other: sky, ground and a figure, cutting every few seconds.
        float shot = floor(t * 0.31), cut = ArtHash(float2(shot, 5.0)), x = uv.x + t * 0.02 * (cut - 0.5);
        float3 warm = lerp(float3(0.2, 0.55, 1.0), float3(1.0, 0.45, 0.2), cut), low = lerp(float3(0.1, 0.35, 0.12), float3(0.3, 0.12, 0.25), ArtHash(float2(shot, 8.0)));
        float land = 0.3 + 0.3 * ArtNoise(float2(x * 5.0 + shot * 9.0, 1.0));
        c = lerp(low, warm * (0.6 + 0.6 * uv.y), smoothstep(land - 0.02, land + 0.02, uv.y));
        float2 d = float2((x - 0.3 - 0.4 * ArtHash(float2(shot, 2.0))) * 1.7, uv.y - 0.36);
        c = lerp(c, float3(0.05, 0.05, 0.07), smoothstep(0.02, 0.0, min(length(d) - 0.13, max(abs(d.x) - 0.2, d.y + 0.1))));
        c *= 0.92 + 0.08 * sin(uv.y * 420.0);
    }
    return c * anim.z;
}

/// A tall building seen from outside. uv counts window bays and storeys. Some of the windows are lit.
void ArtTowerBlock(inout ArtMatter m, float2 uv, float3 v, float3 t, float3 b, float3 n, float away)
{
    float2 id = floor(uv), f = frac(uv);
    float soft = 0.004 + away * 0.0011;
    float2 low = smoothstep(float2(0.05, 0.2) - soft, float2(0.05, 0.2) + soft, f), high = smoothstep(float2(0.95, 0.93) + soft, float2(0.95, 0.93) - soft, f);
    float glass = low.x * low.y * high.x * high.y;
    float mullion = 1.0 - smoothstep(0.012 + soft, 0.012, abs(f.x - 0.5));
    glass *= mullion;
    float h = ArtHash(id), storey = ArtHash(float2(id.y, 3.0)), lit = step(0.66 - storey * 0.18, h);

    // Look a little way into the room behind: a ceiling lamp, a far wall, blinds.
    float into = max(dot(v, n), 0.15);
    float2 deep = f - float2(dot(v, t), dot(v, b)) / into * 0.35;
    float lamp = smoothstep(0.12, 0.02, abs(deep.y - 0.86)) * (0.5 + 0.5 * smoothstep(0.2, 0.3, abs(frac(deep.x * 2.0) - 0.5)));
    float blind = smoothstep(0.0, 0.02, f.y - (1.0 - 0.75 * frac(h * 17.0)));
    float3 room = lerp(float3(1.0, 0.62, 0.3), float3(1.0, 0.85, 0.65), frac(h * 7.0)) * (0.1 + 0.9 * lamp + 0.25 * saturate(deep.y)) * lerp(1.0, 0.45, blind);
    m.albedo = lerp(m.albedo, float3(0.02, 0.028, 0.035), glass);
    m.rough = lerp(m.rough, 0.07, glass);
    m.metal = lerp(m.metal, 0.0, glass);
    m.glow += room * lit * glass * _ArtMist.w;
    // Each pane sits a hair out of true, so reflections break up from one to the next.
    m.normal = normalize(m.normal + (t * (frac(h * 31.0) - 0.5) + b * (frac(h * 13.0) - 0.5)) * 0.025 * glass);
}

/// The light one point of a solid surface sends to the eye, haze included.
float3 ArtSurface(float3 p, float3 eye, float3 normal, float4 along, float2 uv, float4 anim, float4 paint, float front, float shadow)
{
    if (_Look.x > 0.5 && _Look.x < 1.5) return ArtHaze(ArtLamp(paint.rgb, uv, anim), p, eye);

    float3 to = eye - p;
    float away = length(to);
    float3 v = to / max(away, 0.0001);
    float3 n = normalize(_Look.x > 3.5 ? normal : normal * front);
    float3 t = normalize(along.xyz - n * dot(along.xyz, n) + float3(0.00001, 0.0, 0.0)), b = cross(n, t) * along.w;
    bool block = _Look.x > 1.5 && _Look.x < 2.5, water = _Look.x > 2.5 && _Look.x < 3.5;
    float2 at = block ? uv * float2(1.0, 1.0) : uv * _Skin.x;
    float4 a = tex2D(_MapA, at), k = tex2D(_MapB, at);
    if (water)
    {
        float2 flow = float2(0.013, 0.021) * _ArtWind.x;
        k.rg = tex2D(_MapB, at + flow).rg * 0.5 + tex2D(_MapB, at * 1.37 - flow * 1.3).rg * 0.5;
    }
    float2 slope = (k.rg * 2.0 - 1.0) * _Skin.y;

    ArtMatter m;
    m.normal = normalize(n + t * slope.x + b * slope.y);
    m.albedo = ArtLinear(paint.rgb) * a.rgb * 2.0;
    m.rough = clamp(a.a + _Look.y + (0.5 - paint.a) * 1.2, 0.04, 1.0);
    m.metal = _Skin.z;
    m.ao = k.b;
    m.glow = float3(0.0, 0.0, 0.0);
    m.thin = _Skin.w;
    if (_Look.z > 0.0) // weathering, so the tiles don't show
    {
        float2 q = float2(p.x + p.z * 0.8, p.y * 1.3 + p.z * 0.6 - p.x * 0.3) * 0.31;
        float worn = ArtFbm3(q) - 0.5;
        m.albedo *= 1.0 + worn * _Look.z * 1.6;
        m.rough = saturate(m.rough + worn * _Look.z * 0.3);
    }
    if (block) ArtTowerBlock(m, uv, v, t, b, n, away);
    return ArtHaze(ArtLight(m, p, v, shadow), p, eye);
}

/// Window glass: a reflection, a few smears, and the rest is see-through. a: how much it hides; rgb is already multiplied.
float4 ArtGlass(float3 p, float3 eye, float3 n, float2 uv, float4 paint)
{
    float3 v = normalize(eye - p);
    float open, reach, storey;
    float3 way;
    float inner = step(dot(n, v), 0.0); // n points out of the building
    n = lerp(n, -n, inner);
    n = normalize(n + (float3(ArtNoise(uv * 0.9), ArtNoise(uv * 0.9 + 9.0), ArtNoise(uv * 0.9 + 17.0)) - 0.5) * 0.02);
    float nv = saturate(dot(n, v)), mirror = 0.045 + 0.955 * pow(1.0 - nv, 5.0);
    float3 r = reflect(-v, n);
    float3 seen = lerp(ArtSkyFull(r), _ArtFill.rgb * 0.7, inner);
    float smear = smoothstep(0.45, 0.8, ArtFbm3(uv * float2(1.1, 0.5) + 3.0)) * 0.025 + 0.01;
    float cover = min(mirror, 0.55) + smear;
    float3 light = seen * min(mirror, 0.55) + (_ArtHorizon.rgb * 0.6 + _ArtSun.rgb * 0.15) * smear * ArtLinear(paint.rgb);
    return float4(ArtOut(light / cover) * cover, cover);
}

/// Smoke, flashes and flames on squares that face the camera. q: -1..1 across the square.
/// anim: y seed, z strength, w kind (0 smoke, 1 flash, 2 soft glow, 3 flame). Colour is multiplied already; a: how much it hides.
float4 ArtPuff(float3 p, float3 eye, float2 q, float4 anim, float4 paint, float4 tint)
{
    float3 c = ArtLinear(paint.rgb) * ArtLinear(tint.rgb);
    float r = length(q), t = _ArtWind.x;
    float hide = 0.0;
    float3 light;
    if (anim.w < 0.5)
    {
        float lump = ArtFbm3(q * 1.6 + anim.y * 17.0 + float2(0.0, -t * 0.25));
        float body = smoothstep(1.0, 0.2, r + (lump - 0.5) * 0.9);
        hide = body * paint.a * tint.a;
        float open, reach, storey;
        float3 way;
        float inside = ArtIndoors(p, open, way, reach, storey);
        float lit = saturate(0.55 + 0.45 * (q.y * 0.6 + lump - 0.5));
        light = c * (lerp(_ArtHorizon.rgb + _ArtZenith.rgb, _ArtFill.rgb * 1.5 + _ArtHorizon.rgb * open, inside) * 0.5 + _ArtSun.rgb * 0.3 * lit * lerp(1.0, open * 0.5, inside));
        return float4(ArtOut(ArtHaze(light, p, eye)) * hide, hide);
    }
    if (anim.w < 1.5) // spikes round a hot core
    {
        float a = atan2(q.y, q.x) + anim.y * 6.28, spike = pow(abs(cos(a * 2.5)), 6.0) * 0.6 + pow(abs(cos(a * 3.5 + 1.0)), 10.0) * 0.4;
        float glow = smoothstep(0.35 + 0.65 * spike, 0.0, r);
        light = c * (glow * glow * 5.0 + smoothstep(0.4, 0.0, r) * 9.0);
    }
    else if (anim.w < 2.5) { float fall = saturate(1.0 - r); light = c * fall * fall * fall; }
    else
    {
        float h = q.y * 0.5 + 0.5, lick = (ArtFbm3(float2(q.x * 1.4 + anim.y * 9.0, q.y * 0.9 - t * 2.2)) - 0.5) * 1.1 * h;
        float wide = 0.62 * sqrt(saturate(h * 3.0)) * pow(saturate(1.02 - h), 0.8);
        float edge = saturate((wide - abs(q.x + lick * 0.6)) * 5.0) * smoothstep(1.0, 0.75, h + lick * 0.4);
        light = lerp(float3(1.0, 0.16, 0.01), float3(1.0, 0.72, 0.28), edge * (1.0 - h * 0.7)) * edge * 2.2;
        hide = edge * 0.5;
    }
    light *= anim.z * tint.a;
    return float4(ArtOut(light) * smoothstep(1.0, 0.85, max(abs(q.x), abs(q.y))), hide);
}

// ---------------------------------------------------------------- the sea of clouds

/// Height of the cloud tops, 0..1: heaps on heaps, slowly rolling.
float ArtSwell(float2 q, int fine)
{
    float t = _ArtWind.x * 0.006;
    q = q * 0.011 + float2(t, 0.0);
    float s = 0.0, a = 0.5;
    float2 lean = float2(ArtNoise(q * 0.7 + 3.0), ArtNoise(q * 0.7 + 11.0));
    q += lean * 0.9;
    for (int i = 0; i < fine; i++)
    {
        float n = ArtNoise(q + float2(0.0, t * float(i)));
        n = 1.0 - abs(n * 2.0 - 1.0);     // round tops, tight valleys
        s += a * (1.0 - n * n);
        q = ArtTurn(q);
        a *= 0.48;
    }
    return s;
}

float3 ArtCloudSea(float3 p, float3 eye, float deep)
{
    float away = length(eye - p);
    float2 q = p.xz;
    float e = 0.6 + away * 0.004;
    float h = ArtSwell(q, 6), hx = ArtSwell(q + float2(e, 0.0), 6), hz = ArtSwell(q + float2(0.0, e), 6);
    float3 n = normalize(float3((h - hx) * deep / e, 1.0, (h - hz) * deep / e)), l = _ArtSunDir.xyz, v = normalize(eye - p);
    float ahead = ArtSwell(q + normalize(l.xz + 0.0001) * 14.0, 3) - ArtSwell(q, 3); // something taller between here and the sun
    float lit = saturate(dot(n, l) * 0.6 + 0.42) * saturate(1.0 - ahead * 1.9);
    float pit = smoothstep(0.1, 0.75, h);
    float3 around = lerp(_ArtMist.rgb * 0.55, _ArtHorizon.rgb * 0.45 + _ArtZenith.rgb * 0.55, n.y * 0.5 + 0.5) * lerp(0.62, 1.0, pit);
    float3 c = around * 0.85 + _ArtSun.rgb * lit * lerp(0.2, 0.42, pit);
    c += _ArtGlow.rgb * pow(saturate(-dot(v, l)), 6.0) * saturate(1.0 - n.y * 0.6) * 0.9; // rims catch the light from behind
    float3 air;
    return ArtAir(c, p, eye, air);
}

#endif
