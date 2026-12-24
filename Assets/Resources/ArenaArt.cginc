// Shared by the Arena/Art shaders: noise, sky, haze and lighting. Backdrop.cs sets the _Art... globals.
// All light is worked out in linear light here and turned into screen colours by ArtOut, so the picture
// is the same whichever colour space the project uses. Nothing in here depends on Unity's own lighting.
#ifndef ARENA_ART_INCLUDED
#define ARENA_ART_INCLUDED

float4 _ArtSunDir;        // xyz: towards the sun
float4 _ArtSun;           // rgb: sunlight
float4 _ArtZenith;        // rgb: sky overhead
float4 _ArtHorizon;       // rgb: sky at the horizon, and the colour of the haze
float4 _ArtGround;        // rgb: light bounced up from below
float4 _ArtGlow;          // rgb: extra haze around the sun, w: how tight
float4 _ArtFog;           // x: haze per metre, y: height the low mist reaches up to, z: how fast it thickens below that, w: exposure
float4 _ArtMist;          // rgb: the low mist
float4 _ArtCloud;         // x: cover, y: size, z: softness, w: drift
float4 _ArtLampPos[8];    // xyz: position, w: 1 / range
float4 _ArtLampColor[8];  // rgb: light, w: half the height of the storey it hangs in, so it stays there (0 = shines everywhere)
float4 _ArtRoomMin[4];    // xyz: corner, w: storey height
float4 _ArtRoomMax[4];    // xyz: corner
float4 _ArtRoomOpen[4];   // xyz: the way to its big windows, w: how deep daylight reaches
float4 _ArtFill;          // rgb: light that bounces around indoors
float4 _ArtWind;          // x: time, y: strength, z: how hard the crowd is cheering

// ---------------------------------------------------------------- noise

float ArtHash(float2 p)
{
    float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float ArtNoise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(ArtHash(i), ArtHash(i + float2(1.0, 0.0)), f.x), lerp(ArtHash(i + float2(0.0, 1.0)), ArtHash(i + float2(1.0, 1.0)), f.x), f.y);
}

/// Turned as well as doubled between octaves, so the grid never shows.
float2 ArtTurn(float2 p) { return float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6); }

float ArtFbm3(float2 p)
{
    float s = ArtNoise(p) * 0.5; p = ArtTurn(p);
    s += ArtNoise(p) * 0.25; p = ArtTurn(p);
    return (s + ArtNoise(p) * 0.125) / 0.875;
}

float ArtFbm5(float2 p)
{
    float s = ArtNoise(p) * 0.5; p = ArtTurn(p);
    s += ArtNoise(p) * 0.25; p = ArtTurn(p);
    s += ArtNoise(p) * 0.125; p = ArtTurn(p);
    s += ArtNoise(p) * 0.0625; p = ArtTurn(p);
    return (s + ArtNoise(p) * 0.03125) / 0.96875;
}

// ---------------------------------------------------------------- colour

float3 ArtLinear(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

/// Filmic curve: rolls highlights off instead of clipping them.
float3 ArtTone(float3 c)
{
    c *= _ArtFog.w;
    return saturate(c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14));
}

/// Light to screen colour. Very bright things go past 1, which is what the bloom looks for.
float3 ArtOut(float3 light)
{
    float peak = max(light.r, max(light.g, light.b)) * _ArtFog.w;
    float3 c = ArtTone(light) * (1.0 + saturate((peak - 2.5) * 0.12));
    #if defined(ARENA_LINEAR_TARGET)
    return c;
    #else
    return pow(max(c, float3(0.0, 0.0, 0.0)), float3(0.4545, 0.4545, 0.4545));
    #endif
}

// ---------------------------------------------------------------- sky and haze

/// The clear sky in a direction, without clouds or the sun's disc.
float3 ArtSky(float3 d)
{
    float up = saturate(d.y);
    float3 c = lerp(_ArtHorizon.rgb, _ArtZenith.rgb, 1.0 - pow(1.0 - up, 3.5));
    c = lerp(c, _ArtGround.rgb, smoothstep(0.02, -0.35, d.y));
    float near = saturate(dot(d, _ArtSunDir.xyz) * 0.5 + 0.5);
    return c + _ArtGlow.rgb * (pow(near, _ArtGlow.w) * 0.75 + pow(near, _ArtGlow.w * 9.0));
}

/// Haze over distance, coloured like the sky behind.
float3 ArtAir(float3 c, float3 p, float3 eye, out float3 air)
{
    float3 d = p - eye;
    float far = length(d);
    d /= max(far, 0.001);
    float away = far * _ArtFog.x;
    air = ArtSky(normalize(float3(d.x, max(d.y, 0.0) * 0.6 + 0.02, d.z)));
    return lerp(air, c, exp(-away * away));
}

/// The same, plus mist that thickens below a height.
float3 ArtHaze(float3 c, float3 p, float3 eye)
{
    float3 air;
    c = ArtAir(c, p, eye, air);
    float low = saturate((_ArtFog.y - p.y) * _ArtFog.z);
    return lerp(c, lerp(_ArtMist.rgb, air, 1.0 - exp(-length(p - eye) * 0.004)), low * low * (3.0 - 2.0 * low));
}

// ---------------------------------------------------------------- light

struct ArtMatter
{
    float3 albedo;  // linear
    float3 normal;
    float rough;
    float metal;
    float ao;
    float3 glow;    // light it gives off
    float thin;     // 0..1: how much light passes through (cloth, leaves, skin)
};

/// How far inside a building p is (0..1), how much daylight gets that far, and the way it comes from.
float ArtIndoors(float3 p, out float open, out float3 way, out float reach, out float storey)
{
    float inside = 0.0;
    open = 1.0; way = float3(0.0, 1.0, 0.0); reach = 0.0; storey = 1.0;
    for (int i = 0; i < 4; i++)
    {
        float3 a = smoothstep(_ArtRoomMin[i].xyz - 0.06, _ArtRoomMin[i].xyz + 0.02, p);
        float3 b = smoothstep(_ArtRoomMax[i].xyz + 0.06, _ArtRoomMax[i].xyz - 0.02, p);
        float here = a.x * a.y * a.z * b.x * b.y * b.z * step(0.001, _ArtRoomOpen[i].w);
        if (here > inside)
        {
            inside = here;
            way = _ArtRoomOpen[i].xyz;
            float3 middle = (_ArtRoomMin[i].xyz + _ArtRoomMax[i].xyz) * 0.5, size = (_ArtRoomMax[i].xyz - _ArtRoomMin[i].xyz) * 0.5;
            reach = max(dot(middle - p, way) + dot(size, abs(way)), 0.0);
            open = exp(-reach / _ArtRoomOpen[i].w);
            storey = (p.y - _ArtRoomMin[i].y) / max(_ArtRoomMin[i].w, 0.01);
        }
    }
    return inside;
}

float ArtGloss(float3 n, float3 v, float3 l, float rough)
{
    float3 h = normalize(v + l);
    float a = max(rough * rough, 0.0025), a2 = a * a, nh = saturate(dot(n, h)), d = nh * nh * (a2 - 1.0) + 1.0;
    float lh = saturate(dot(l, h));
    return min(a2 / (d * d * max(lh * lh, 0.1) * (rough * 4.0 + 2.0)) * 0.3183, 40.0);
}

/// What a surface sends towards the eye. v: towards the eye, shadow: 1 = in the sun.
float3 ArtLight(ArtMatter m, float3 p, float3 v, float shadow)
{
    float3 n = m.normal, l = _ArtSunDir.xyz;
    float nv = max(dot(n, v), 0.02), nl = dot(n, l);
    float3 f0 = lerp(float3(0.04, 0.04, 0.04), m.albedo, m.metal), body = m.albedo * (1.0 - m.metal);

    float open, reach, storey;
    float3 way;
    float inside = ArtIndoors(p, open, way, reach, storey);

    // Daylight from all around.
    float up = n.y * 0.5 + 0.5;
    float3 sky = lerp(_ArtGround.rgb, lerp(_ArtHorizon.rgb, _ArtZenith.rgb, saturate(n.y) * 0.7), smoothstep(0.0, 1.0, up));
    sky += _ArtGlow.rgb * 0.35 * saturate(nl * 0.5 + 0.5);
    float3 room = _ArtHorizon.rgb * open * (0.18 + 0.82 * saturate(dot(n, way) * 0.6 + 0.4)) + _ArtFill.rgb * (0.7 + 0.3 * up);
    float3 around = lerp(sky, room, inside);
    float3 light = body * around * m.ao;

    // The sun. Thin things also glow when it is behind them.
    float3 sun = _ArtSun.rgb * shadow;
    float front = saturate(lerp(nl, nl * 0.6 + 0.4, m.thin * 0.6));
    light += body * sun * (front + m.thin * 0.45 * saturate(-nl));
    float3 edge = f0 + (max(float3(1.0 - m.rough, 1.0 - m.rough, 1.0 - m.rough), f0) - f0) * pow(1.0 - nv, 5.0);
    light += sun * saturate(nl) * f0 * ArtGloss(n, v, l, m.rough);

    // What it mirrors: the sky, or indoors the windows and the walls between them.
    float3 r = reflect(-v, n);
    float3 seen = ArtSky(lerp(r, n, m.rough * m.rough * 0.6));
    seen += (dot(seen, float3(0.3, 0.45, 0.25)) - seen) * 0.5 * m.metal; // steel shows more than just the sky
    if (inside > 0.01)
    {
        float ahead = dot(r, way), blur = 0.02 + m.rough * 0.5;
        float hit = frac(storey) + r.y * (reach / max(ahead, 0.05)) / 4.0;
        float window = smoothstep(0.0, 0.15, ahead) * smoothstep(0.175 - blur, 0.175 + blur, hit) * smoothstep(0.925 + blur, 0.925 - blur, hit);
        seen = lerp(seen, lerp(_ArtFill.rgb * 0.8, seen, window * 0.9), inside);
    }
    float shine = 1.0 - m.rough;
    light += seen * edge * m.ao * lerp(0.35, 1.0, shine);

    // Lamps.
    for (int i = 0; i < 8; i++)
    {
        float3 to = _ArtLampPos[i].xyz - p;
        float d2 = dot(to, to), far = d2 * _ArtLampPos[i].w * _ArtLampPos[i].w;
        if (far >= 1.0) continue;
        float fade = saturate(1.0 - far * far);
        float span = _ArtLampColor[i].w;
        if (span > 0.0) fade *= inside * smoothstep(span + 0.05, span - 0.05, abs(to.y - span + 0.65));
        fade *= fade / (d2 + 1.0);
        to *= rsqrt(max(d2, 0.0001));
        float facing = dot(n, to);
        light += _ArtLampColor[i].rgb * fade * (body * saturate(facing * 0.75 + 0.25) * m.ao + f0 * saturate(facing) * ArtGloss(n, v, to, max(m.rough, 0.15)));
    }
    return light + m.glow;
}

// ---------------------------------------------------------------- movement

/// anim: x how far (m), y phase, z how fast the wave runs along the tangent, w speed. A speed below 0 means
/// someone in the crowd, who hops when it cheers. Returns the moved point; `slope` tilts the normal to match.
float3 ArtMove(float3 p, float3 n, float4 anim, out float slope)
{
    slope = 0.0;
    if (anim.x == 0.0) return p;
    if (anim.w < 0.0)
    {
        float idle = sin(_ArtWind.x * 1.3 + anim.y) * 0.012;
        p.y += abs(sin(_ArtWind.x * -anim.w + anim.y)) * anim.x * _ArtWind.z + idle;
        return p;
    }
    float t = _ArtWind.x * anim.w - anim.y, gust = 0.75 + 0.25 * sin(_ArtWind.x * 0.7 + p.x * 0.05 + p.z * 0.07);
    slope = cos(t) * anim.x * anim.z * gust * _ArtWind.y;
    return p + n * (sin(t) + 0.3 * sin(t * 2.3 + 1.0)) * anim.x * gust * _ArtWind.y;
}

#endif
