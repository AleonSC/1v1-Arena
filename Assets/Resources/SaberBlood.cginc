// What blood and flesh look like in Saber Duel's hard mode. Needs ArenaArt.cginc and SaberLit.cginc.
#ifndef SABER_BLOOD_INCLUDED
#define SABER_BLOOD_INCLUDED

float BloodHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1) * 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float BloodNoise(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    float4 low = float4(BloodHash(i), BloodHash(i + float3(1, 0, 0)), BloodHash(i + float3(0, 1, 0)), BloodHash(i + float3(1, 1, 0)));
    float4 high = float4(BloodHash(i + float3(0, 0, 1)), BloodHash(i + float3(1, 0, 1)), BloodHash(i + float3(0, 1, 1)), BloodHash(i + float3(1, 1, 1)));
    low = lerp(low, high, f.z);
    low.xy = lerp(low.xy, low.zw, f.y);
    return lerp(low.x, low.y, f.x);
}

float BloodFbm(float3 p) { return BloodNoise(p) * 0.55 + BloodNoise(p * 2.1 + 3.0) * 0.3 + BloodNoise(p * 4.3 + 7.0) * 0.15; }

/// Light that reaches something small in the air, from anywhere.
float3 BloodLight(float3 p)
{
    float3 light = float3(0.1, 0.09, 0.1);
    for (int i = 0; i < 2; i++)
    {
        float3 e = _SaberHigh[i].xyz - _SaberLow[i].xyz;
        float ee = max(dot(e, e), 0.0001);
        float3 to = _SaberLow[i].xyz + e * saturate(dot(p - _SaberLow[i].xyz, e) / ee) - p;
        light += _SaberLight[i].rgb * (0.42 * sqrt(ee) / (dot(to, to) + 0.18));
    }
    float3 to = _SaberFlash.xyz - p;
    light += _SaberFlashLight.rgb * (0.5 / (dot(to, to) + 0.2));
    return min(light, 1.5);
}

/// The end of a limb. q: metres from the bone, r: 0 there and 1 at the skin, kind: which limb (3 and up: a leg, 5: the neck).
float3 BloodFlesh(float2 q, float r, float kind)
{
    float n = BloodFbm(float3(q * 46.0, kind * 9.0)), m = BloodFbm(float3(q * 150.0, kind * 3.0 + 2.0));
    float3 c = lerp(float3(0.15, 0.005, 0.006), float3(0.27, 0.016, 0.014), smoothstep(0.3, 0.75, m)); // muscle
    c = lerp(c, float3(0.06, 0.0015, 0.003), smoothstep(0.42, 0.68, n));
    float2 middle = kind > 4.5 ? float2(0.0, 0.012) : float2(0.004, -0.006);
    float bone = length(q - middle) / (kind > 4.5 ? 0.019 : 0.0165) + (n - 0.5) * 0.25;
    if (kind < 2.5) c = lerp(c, float3(0.1, 0.0, 0.004), smoothstep(1.2, 0.8, length(q - float2(-0.03, 0.02)) / 0.006)); // an artery
    c = lerp(c, float3(0.4, 0.25, 0.16) * (0.55 + 0.7 * m), smoothstep(1.12, 0.9, bone));
    c = lerp(c, float3(0.13, 0.012, 0.01), smoothstep(0.66, 0.4, bone)); // and what is in it
    c = lerp(c, float3(0.26, 0.075, 0.04), smoothstep(0.86, 0.97, r + (n - 0.5) * 0.22) * 0.55); // skin all round
    return lerp(c, float3(0.075, 0.002, 0.003), smoothstep(0.5, 0.62, BloodFbm(float3(q * 23.0 + 5.0, kind))) * 0.75);
}

#endif
