// The light in the wizards' hall. Needs ArenaArt.cginc.
//   What never changes (moon, candles) was worked out in Blender: Art/WizardDuel/hall.py, HallLight.png and HallAir.png.
//   Up to eight spells at once are lamps that move, with shadows of the pillars and of the two wizards.
//   Scripts/Scenarios/WizardDuel/SpellLight.cs sets the _Wiz... globals.
#ifndef WIZARD_LIT_INCLUDED
#define WIZARD_LIT_INCLUDED

#define WIZ_LAMPS 8
#define WIZ_LIMBS 6             // in half a wizard

sampler2D _MapA;                // rgb: colour (0.5 leaves the paint alone), a: roughness
sampler2D _MapB;                // rg: slopes, b: dirt in the hollows
sampler2D _LightMap;            // red: moon, green: candles, both as sqrt(light / 4), blue: how open it is there
float4 _Skin;                   // x: tiles per metre, y: how strong the bumps are, z: metal, w: how much light passes through
float4 _Look;                   // x: kind (1 lamp), y: roughness added, z: patchiness, w: 1 if it has a place on the light map
float4 _Tint;                   // rgb: laid over everything (frost, fire), w: how much

sampler2D _WizAir;              // the light at chest height all over the floor
float4 _WizAt[WIZ_LAMPS];       // xyz: a lamp, w: how big
float4 _WizLight[WIZ_LAMPS];    // rgb: how bright, w: how much of it the dust in the air shows
float4 _WizLimbA[24];           // xyz: one end of a limb, w: how thick it is there
float4 _WizLimbB[24];           // xyz, w: the other end
float4 _WizBody[4];             // a ball round each half of a wizard, to skip what the light misses anyway
float4 _WizMoon;                // rgb
float4 _WizMoonDir;             // xyz: towards it
float4 _WizCandle;              // rgb
float4 _WizDust;                // rgb: the colour of the air far away, w: how much of it a metre
float4 _WizInlay;               // rgb: what the brass circle in the floor glows in, w: how far its last wave has come

// The hall's measures, as in Spells.cs and hall.py.
static const float WizWall = 7.2, WizRow = 3.7, WizPillar = 0.46;

/// How much of the moonlight outside gets to p: through a window, and then through the row of arches.
float WizMoonlit(float3 p)
{
    float3 d = _WizMoonDir.xyz;
    float t = (-WizWall - p.x) / d.x;                       // the moon stands on the -x side
    float3 w = p + d * t;
    float bay = clamp(round(w.z / 4.0), -2.0, 2.0), middle = abs(bay) > 1.5 ? bay * 4.225 : bay * 4.0;
    float across = abs(w.z - middle), up = w.y - 4.95, r = 1.602;
    float edge = up < 0.0 ? 0.86 - across : r - length(float2(across + r - 0.86, up));
    edge = min(edge, w.y - 2.75);
    edge = min(edge, abs(across) - 0.045);                  // the bar in the middle
    float soft = 0.03 + abs(t) * 0.014;
    float lit = smoothstep(-soft, soft, edge) * step(0.0, t);
    if (p.x > -WizRow && lit > 0.0)
    {
        float3 a = p + d * ((-WizRow - p.x) / d.x);
        float b = clamp(round(a.z / 4.0), -2.0, 2.0), m = abs(b) > 1.5 ? b * 4.225 : b * 4.0, half_ = abs(b) > 1.5 ? 2.0 : 1.55;
        float high = max(a.y - 5.05, 0.0) / 1.95;
        lit *= smoothstep(-0.05, 0.05, half_ * sqrt(saturate(1.0 - high * high)) - abs(a.z - m));
    }
    return lit;
}

/// How much of a lamp is left at p with the pillars and the wizards in between.
float WizShade(float3 p, float3 lamp, float wide, bool still)
{
    float3 d = lamp - p;
    float dd = max(dot(d, d), 0.0001), far = sqrt(dd), left = 1.0;
    // Pillars: circles, seen from above. Only those in the two rows the light can cross.
    float flat2 = max(dot(d.xz, d.xz), 0.0001);
    for (int s = 0; s < 2; s++)
    {
        float x = s == 0 ? -WizRow : WizRow;
        for (int i = 0; i < 4; i++)
        {
            float2 m = float2(x, -6.0 + i * 4.0) - p.xz;
            float t = saturate(dot(m, d.xz) / flat2);
            float clear = length(m - d.xz * t) - WizPillar;
            float soft = 0.02 + wide * t * 0.7, here = smoothstep(-soft, soft, clear);
            here = lerp(1.0, here, smoothstep(0.02, 0.3, t * far) * smoothstep(0.0, 0.2, (1.0 - t) * far));
            left = min(left, here);
        }
    }
    if (left < 0.01) return 0.0;
    for (int k = 0; k < 4; k++)
    {
        float3 m = _WizBody[k].xyz - p;
        float3 off = m - d * saturate(dot(m, d) / dd);
        if (dot(off, off) > _WizBody[k].w * _WizBody[k].w) continue;
        for (int j = 0; j < WIZ_LIMBS; j++)
        {
            float4 a = _WizLimbA[k * WIZ_LIMBS + j], b = _WizLimbB[k * WIZ_LIMBS + j];
            float3 e = b.xyz - a.xyz, r = p - a.xyz;
            float ee = max(dot(e, e), 0.0001), f = dot(e, r), c = dot(d, r), g = dot(d, e);
            float u = saturate((g * f - c * ee) / max(dd * ee - g * g, 0.00001));
            float t = saturate((g * u + f) / ee);
            u = saturate((g * t - c) / dd);
            float clear = length(r + d * u - e * t) - lerp(a.w, b.w, t);
            float soft = 0.012 + wide * u, here = smoothstep(-soft, soft, clear);
            // Neither what p is on itself nor what holds the lamp counts.
            here = lerp(1.0, here, smoothstep(0.03, still ? 0.06 : 0.2, u * far) * smoothstep(0.05, 0.3, (1.0 - u) * far));
            left = min(left, here);
        }
    }
    return left;
}

/// Light from spells on a surface.
float3 WizSpells(ArtMatter m, float3 p, float3 v, float3 f0, float3 body, bool still)
{
    float3 light = float3(0.0, 0.0, 0.0), n = m.normal;
    for (int i = 0; i < WIZ_LAMPS; i++)
    {
        float3 power = _WizLight[i].rgb, to = _WizAt[i].xyz - p;
        float d2 = dot(to, to), fall = 1.0 / (d2 + 0.3 + _WizAt[i].w);
        if (max(power.r, max(power.g, power.b)) * fall < 0.004) continue;
        to *= rsqrt(max(d2, 0.0001));
        float facing = dot(n, to), front = saturate(facing * 0.92 + 0.08) + m.thin * 0.35 * saturate(-facing);
        if (front <= 0.0) continue;
        float shade = WizShade(p + n * 0.012, _WizAt[i].xyz, 0.10 + _WizAt[i].w * 0.35, still);
        light += power * fall * shade * (body * front * m.ao + f0 * saturate(facing * 4.0) * saturate(facing) * ArtGloss(n, v, to, max(m.rough, 0.17)));
    }
    return light;
}

/// What the air between the eye and p adds and takes: dust in the moonbeams, and round every spell.
float3 WizAir(float3 light, float3 p, float3 eye, float2 pixel)
{
    float3 d = p - eye;
    float far = length(d);
    d /= max(far, 0.001);
    light = lerp(_WizDust.rgb, light, exp(-far * _WizDust.w));

    float jitter = frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715))));
    float beam = 0.0, len = min(far, 22.0);
    for (int s = 0; s < 10; s++) beam += WizMoonlit(eye + d * (len * (s + jitter) / 10.0));
    float toward = saturate(dot(d, _WizMoonDir.xyz) * 0.5 + 0.5);
    light += _WizMoon.rgb * (beam * 0.1 * len * 0.0115 * (0.6 + 1.6 * toward * toward));

    for (int i = 0; i < WIZ_LAMPS; i++)
    {
        float3 power = _WizLight[i].rgb * _WizLight[i].w;
        if (max(power.r, max(power.g, power.b)) < 0.0004) continue;
        float3 to = _WizAt[i].xyz - eye;
        float along = dot(to, d), h = sqrt(max(dot(to, to) - along * along, 0.0) + 0.02 + _WizAt[i].w * 0.3);
        light += power * (atan((far - along) / h) + atan(along / h)) / h;
    }
    return light;
}

/// The circle in the middle of the floor is brass, and magic runs through it: more when somebody casts.
float3 WizInlay(float3 p, float time)
{
    if (_Skin.z < 0.5 || p.y > 0.03) return float3(0.0, 0.0, 0.0);
    float r = length(p.xz), a = atan2(p.x, p.z);
    if (r > 2.7) return float3(0.0, 0.0, 0.0);
    float run = 0.5 + 0.5 * sin(a * 3.0 - time * 1.1 + r * 2.0), wave = (r - _WizInlay.w) * 2.6;
    return _WizInlay.rgb * (0.35 + 0.65 * run * run + 2.5 * exp(-wave * wave));
}

/// The light one point sends to the eye.
float3 WizSurface(float3 p, float3 eye, float3 normal, float4 along, float2 uv, float2 spot, float4 paint, float front)
{
    if (_Look.x > 0.5) return ArtLinear(paint.rgb) * 2.2;

    float3 v = normalize(eye - p), n = normalize(normal * front);
    float3 t = normalize(along.xyz - n * dot(along.xyz, n) + float3(0.00001, 0.0, 0.0)), b = cross(n, t) * along.w;
    float2 at = uv * _Skin.x;
    float4 a = tex2D(_MapA, at), k = tex2D(_MapB, at);
    float2 slope = (k.rg * 2.0 - 1.0) * _Skin.y;

    ArtMatter m;
    m.normal = normalize(n + t * slope.x + b * slope.y);
    m.albedo = ArtLinear(paint.rgb) * a.rgb * 2.0;
    m.rough = clamp(a.a + _Look.y + (0.5 - paint.a) * 1.2, 0.08, 1.0);
    m.metal = _Skin.z;
    m.ao = k.b;
    m.glow = float3(0.0, 0.0, 0.0);
    m.thin = _Skin.w;
    if (_Look.z > 0.0)
    {
        float worn = ArtFbm3(uv * 0.9 + 3.0) - 0.5;
        m.albedo *= 1.0 + worn * _Look.z * 1.6;
        m.rough = saturate(m.rough + worn * _Look.z * 0.5);
    }
    m.albedo = lerp(m.albedo, _Tint.rgb, _Tint.w * (0.55 + 0.45 * saturate(m.normal.y + 0.3)));

    float nv = max(dot(m.normal, v), 0.02);
    float3 f0 = lerp(float3(0.04, 0.04, 0.04), m.albedo, m.metal), body = m.albedo * (1.0 - m.metal * 0.6);
    f0 += (max(float3(1.0 - m.rough, 1.0 - m.rough, 1.0 - m.rough), f0) - f0) * pow(1.0 - nv, 5.0) * 0.6;

    // What was there before anyone cast a spell.
    float3 rest, light;
    bool still = _Look.w > 0.5;
    if (still)
    {
        rest = tex2D(_LightMap, spot).rgb;
        rest.rg *= rest.rg * 4.0;
        m.ao *= rest.b;
        light = body * (_WizMoon.rgb * rest.r + _WizCandle.rgb * rest.g) * lerp(1.0, k.b, 0.6);
        light += f0 * (_WizMoon.rgb * rest.r + _WizCandle.rgb * rest.g) * (1.0 - m.rough) * 1.5;
    }
    else
    {
        rest = tex2D(_WizAir, float2(p.x / (WizWall * 2.0) + 0.5, p.z / 23.2 + 0.5)).rgb;
        rest.rg *= rest.rg * 4.0;
        float moon = WizMoonlit(p + n * 0.02), lit = dot(m.normal, _WizMoonDir.xyz);
        // Candles are overhead and all round, so what shows most is the rim of things.
        light = body * (_WizMoon.rgb * (moon * saturate(lit) * 1.1 + rest.r * 0.25) + _WizCandle.rgb * rest.g * (0.75 + 0.55 * m.normal.y)) * m.ao;
        light += (_WizCandle.rgb * rest.g * 1.6 + _WizMoon.rgb * (rest.r * 0.4 + moon * saturate(lit + 0.4))) * (f0 * 1.5 + 0.14) * pow(1.0 - nv, 3.0) * m.ao;
        light += body * float3(0.15, 0.16, 0.20) * m.ao;    // nobody is ever just a black shape
    }
    light += body * lerp(_ArtGround.rgb, _ArtZenith.rgb, m.normal.y * 0.5 + 0.5) * m.ao;
    light += WizSpells(m, p, v, f0, body, still);
    // The inside of a robe seen edge-on, or its outline would sparkle.
    return front > 0.0 ? light : light * smoothstep(0.05, 0.4, dot(n, v));
}

struct WizVertex
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float4 tangent : TANGENT;
    float2 uv : TEXCOORD0;
    float2 spot : TEXCOORD1;
    float4 color : COLOR;
};

struct WizPoint
{
    float4 pos : SV_POSITION;
    float3 world : TEXCOORD0;
    float3 normal : TEXCOORD1;
    float4 along : TEXCOORD2;
    float4 uv : TEXCOORD3;
    float4 color : COLOR;
};

WizPoint WizPlace(WizVertex v)
{
    WizPoint o;
    o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
    o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
    o.normal = UnityObjectToWorldNormal(v.normal);
    o.along = float4(UnityObjectToWorldDir(v.tangent.xyz), v.tangent.w * unity_WorldTransformParams.w);
    o.uv = float4(v.uv, v.spot);
    o.color = v.color;
    return o;
}

#endif
