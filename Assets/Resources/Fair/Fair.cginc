// What Pop 'Em's shaders share. They don't draw a picture yet, only what the page (FairPage.shader) needs to draw one:
//   r  how light it is
//   g  whose colour it has: 0 nobody's, 0.5 red's, 1 blue's
//   b  how thick a line round it would be
//   a  a key. Where it jumps from one pixel to the next there's a line: a bold one round a thing, a thin one along its creases, which are up to 4 apart.
//      0 never gets a line, and 1 is the canvas at the back.
#include "UnityCG.cginc"

float4 _FairSun;  // where the light comes from; w: seconds
float4 _FairAir;  // how far away things begin to fade, and where they've faded; how high the water stands; 1 / tan of half the field of view

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return c;
    #else
    return GammaToLinearSpace(c);
    #endif
}

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}
float Wash(float2 p) { return Noise(p) * 0.55 + Noise(p * 2.1 + 7) * 0.30 + Noise(p * 4.3 + 3) * 0.15 - 0.5; }

struct ink
{
    float4 pos : SV_POSITION;
    float4 look : TEXCOORD0;    // light, paint, line, key
    float3 normal : TEXCOORD1;
    float4 world : TEXCOORD2;   // w: how far away
};

// own: what DYED surfaces get: how light, whose colour; how much lighter all of it is; how far its key is shifted
ink Ink(float3 world, float3 normal, half4 color, float4 own)
{
    ink o;
    o.world = float4(world, 0); o.normal = normal;
    o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
    float far = o.pos.w, paint = floor(color.g * 255 + 0.5), key = floor(color.b * 255 + 0.5), light = color.r;
    if (paint > 2.5) { light = own.x; paint = own.y; }
    // Another one of the same gets another key, or two of them side by side would run together
    if (key > 9.5) { float ten = floor(key / 10); key = (fmod(ten - 1 + own.w, 24) + 1) * 10 + (key - ten * 10); }
    o.world.w = far;
    o.look = float4(light + own.z, paint * 0.5, color.a * lerp(0.36, 1, saturate((9.5 - far * 1.66 / _FairAir.w) / 6.2)), key);
    return o;
}

half4 Draw(ink i, half3 face)
{
    float3 n = normalize(i.normal) * face;
    float lit = dot(n, _FairSun.xyz), key = floor(i.look.w + 0.5), t = i.look.x;
    // Three tones, like cels: light, half, shadow
    float cel = 0.62 + 0.23 * smoothstep(-0.10, -0.06, lit) + 0.17 * smoothstep(0.33, 0.37, lit), soft = 0.90 + 0.14 * saturate(lit * 0.6 + 0.4), away = smoothstep(_FairAir.x, _FairAir.y, i.world.w);
    if (key == 1)
    {
        // Watercolour, done by somebody else in another room
        float2 p = abs(n.y) > 0.7 ? i.world.xz : float2(i.world.x + i.world.z, i.world.y * 1.3);
        t = (0.5 + (t - 0.5) * 0.62 + 0.12) * soft * (1 + 0.16 * Wash(p * 0.45) + 0.06 * Wash(p * 2.3));
    }
    else if (key == 0) t *= 0.985;
    else t *= lerp(cel, 0.88, away * 0.5);
    t = lerp(t, 0.42 + 0.42 * t, key == 1 ? away * 0.35 : away);
    return half4(saturate(t), i.look.y, i.look.z * (1 - away * 0.9), key / 255);
}
