// What Shotgun's two shaders share: the storm overhead. Everything is worked out in light; Out() makes a picture of it.
float4 _DibsSun;        // to where the cold light comes from; w: seconds
float4 _DibsSky;        // how bright the lightning is; how bright the shop's lights are; 1 on the way to the car, 0 in the shop; how hard the wind blows
float4 _DibsLamp[12];   // where, and how far it reaches
float4 _DibsHue[12];     // w: 1 it is a street lamp and shines down, 0 it shines all round
float4 _DibsAhead;      // which way the camera looks
float4 _DibsBeam;       // the searchlight's spot: x, z, how wide, how strong

float3 Linear(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
/// Like film: what is too bright goes pale before it goes white, and keeps its hue until then.
float3 Film(float3 c)
{
    c = max(c, 0.0) * 1.35;
    float most = max(max(c.r, c.g), max(c.b, 0.0001)), t = most * (2.51 * most + 0.03) / (most * (2.43 * most + 0.59) + 0.14);
    return lerp(c / most, 1.0, smoothstep(0.55, 1.05, t) * smoothstep(1.3, 7.0, most)) * min(t, 1.0) * lerp(1.0, 1.25, smoothstep(2.0, 8.0, most));
}
float4 Out(float3 c, float a)
{
    c = Film(c);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return float4(c, a);
}

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
float Noise(float2 p)
{
    float2 i = floor(p), f = p - i; f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}
float Clouds(float2 p) { return 0.5 * Noise(p) + 0.28 * Noise(p * 2.1 + 7.3) + 0.15 * Noise(p * 4.3 + 1.7) + 0.07 * Noise(p * 9.1 + 3.1); }

/// What one sees that way. cheap: only roughly, for what is wet.
float3 Storm(float3 d, float cheap)
{
    float up = saturate(d.y), t = _DibsSun.w;
    float3 c = lerp(float3(0.0035, 0.052, 0.076), float3(0.0025, 0.032, 0.050), smoothstep(0.0, 0.75, up));
    c += float3(0.002, 0.040, 0.060) * pow(saturate(d.z * 0.96 + d.x * 0.28), 5.0) * (1.0 - up); // ahead it is a little brighter
    c += float3(0.16, 0.030, 0.004) * pow(saturate(dot(normalize(float3(d.x, 0.0, d.z) + 0.0001), normalize(float3(-0.75, 0.0, 0.66)))), 9.0) * pow(1.0 - up, 5.0); // something burns
    if (cheap < 0.5)
    {
        float2 p = d.xz / (max(d.y, 0.0) + 0.20);
        float n = Clouds(p * 0.8 + float2(t * 0.05, t * 0.02)), m = Clouds(p * 0.4 - float2(t * 0.03, 0.0));
        c *= 0.30 + 1.15 * n * m;
        c += _DibsSky.x * float3(0.30, 0.55, 0.85) * smoothstep(0.38, 0.72, n) * 0.8;
    }
    return c + _DibsSky.x * float3(0.05, 0.11, 0.17);
}
float3 Mist(float3 c, float3 p, float3 eye)
{
    float3 d = p - eye; float far = length(d); d /= max(far, 0.001);
    float k = 1.0 - exp(-max(far - 14.0, 0.0) * 0.0052 * _DibsSky.z);
    return lerp(c, Storm(float3(d.x, 0.04, d.z), 1.0), k);
}

/// The cold light from behind the storm
static const float3 Cold = float3(0.20, 0.60, 0.92) * 1.55;

/// How much of a lamp gets there
float3 Lamp(int k, float3 p, out float3 d)
{
    float4 l = _DibsLamp[k];
    float3 to = l.xyz - p; float far = length(to), part = far / max(l.w, 0.01), s = saturate(1.0 - part * part);
    d = to / max(far, 0.01);
    float down = lerp(1.0, smoothstep(0.30, 0.62, d.y), _DibsHue[k].w);
    return _DibsHue[k].rgb * (s * s / (1.0 + 11.0 * part * part) * down * step(0.01, l.w));
}

/// The shop's own light: long tubes over the aisles, brightest right below them
float Tubes(float3 p, float3 n)
{
    float x = abs(p.x), row = abs(x - 4.65) < abs(x) ? (abs(x - 4.65) < abs(x - 8.4) ? x - 4.65 : x - 8.4) : x;
    float pool = exp(-row * row * 0.55) * (0.55 + 0.45 * smoothstep(-0.7, 0.4, cos(p.z * 1.9)));
    return 0.10 + 0.08 * n.x * n.x + (0.07 + 0.42 * pool) * saturate(n.y * 0.8 + 0.2) + 0.10 * saturate(-n.z);
}
float Inside(float3 p) { return step(p.z, 0.15) * step(abs(p.x), 10.2) * step(p.y, 3.7); }

/// What light falls on something solid, and what shines on it. shine: 0 dull to 1 polished
float3 Lit(float3 c, float3 p, float3 n, float3 look, float shade, float shine, float inside, float far)
{
    float open = 1.0 - inside;
    float3 up = lerp(float3(0.005, 0.012, 0.018), float3(0.014, 0.050, 0.075), saturate(n.y * 0.5 + 0.5));
    up += float3(0.060, 0.170, 0.230) * saturate(dot(n, float3(-0.49, 0.57, -0.66)) * 0.8 + 0.2) / (1.0 + far * far * 0.006); // a little from behind the camera
    up += _DibsSky.x * float3(0.40, 0.68, 1.0) * (0.55 + 0.45 * n.y);
    float3 light = up * open + inside * (float3(1.0, 0.78, 0.50) * 1.25 * Tubes(p, n) * _DibsSky.y + up * 0.4);
    float power = exp2(3.0 + 6.5 * shine), much = (power + 8.0) * 0.040 * shine;
    float3 s = _DibsSun.xyz, h = normalize(s - look), gleam;
    float3 cold = Cold * shade * lerp(1.0, 0.10, inside) * lerp(1.0, 0.12, smoothstep(79.0, 88.0, p.z)); // it stands over the lot, not behind the houses
    light += cold * saturate(dot(n, s));
    gleam = cold * saturate(dot(n, s) * 4.0) * pow(saturate(dot(n, h)), power) * much * (0.10 + 0.9 * pow(1.0 - saturate(dot(s, h)), 3.0));
    for (int k = 0; k < 12; k++)
    {
        float3 d, l = Lamp(k, p, d);
        light += l * saturate(dot(n, d) * 0.92 + 0.08);
        gleam += l * saturate(dot(n, d) * 3.0) * pow(saturate(dot(n, normalize(d - look))), power) * much * 0.13;
    }
    // The searchlight
    float2 spot = (p.xz - _DibsBeam.xy) / max(_DibsBeam.z, 0.01);
    light += float3(0.90, 0.97, 1.0) * _DibsBeam.w * smoothstep(1.0, 0.72, length(spot)) * open * (0.25 + 0.75 * saturate(n.y * 0.7 + n.x * 0.5 - n.z * 0.5));
    float edge = pow(1.0 - saturate(-dot(look, n)), 5.0); float3 r = reflect(look, n);
    float3 seen = Storm(float3(r.x, abs(r.y), r.z), 1.0) * 1.6 * open + inside * float3(0.40, 0.33, 0.24) * _DibsSky.y * smoothstep(0.2, 1.0, r.y);
    return c * light + gleam + seen * (0.05 + 0.65 * edge) * shine;
}

/// What metal and a car's paint mirror: the sky, the wet ground, and the lamps above
float3 Around(float3 p, float3 n, float3 look, float inside)
{
    float3 r = reflect(look, n); float edge = pow(1.0 - saturate(-dot(look, n)), 4.0);
    float3 sky = Storm(float3(r.x, abs(r.y), r.z), 1.0) * (1.6 + 1.4 * smoothstep(0.02, 0.25, r.y)) * (r.y > 0.0 ? 1.0 : 0.45), room = float3(0.55, 0.46, 0.34) * _DibsSky.y * (0.22 + 0.9 * smoothstep(0.1, 0.9, r.y));
    return lerp(sky, room, inside) * (0.45 + 0.55 * edge);
}

/// Something that burns: white-hot in the middle, where one looks straight into it, and orange where it is thin
float3 Burns(float3 c, float3 n, float3 look, float hot)
{
    float into = saturate(-dot(look, n)), heat = smoothstep(0.03, 0.22, c.g);
    float3 thin = lerp(float3(0.035, 0.018, 0.014), float3(0.62, 0.060, 0.006), smoothstep(0.004, 0.026, c.g)) * // soot, and what still glows
                       (0.30 + 0.70 * into) * (0.5 + 0.5 * saturate(n.y + 0.6));
    return lerp(thin * (1.0 + hot * 0.10), lerp(float3(1.0, 0.105, 0.020), float3(1.0, 0.19, 0.075), into) * (0.8 + hot * into * into), heat);
}
