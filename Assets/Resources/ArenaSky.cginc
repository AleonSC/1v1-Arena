// The whole sky, clouds and sun included. Needs ArenaArt.cginc.
#ifndef ARENA_SKY_INCLUDED
#define ARENA_SKY_INCLUDED

/// How much cloud there is at a point of the cloud layer.
float ArtCloudAt(float2 q)
{
    float body = ArtFbm5(q), gaps = ArtNoise(q * 0.27 + 7.3);
    return body * 0.8 + gaps * 0.2;
}

float3 ArtSkyFull(float3 d)
{
    float3 c = ArtSky(d), l = _ArtSunDir.xyz;
    float near = saturate(dot(d, l));
    c += _ArtSun.rgb * (smoothstep(0.99965, 0.99985, near) * 14.0 + pow(near, 900.0) * 1.2);

    // A flat layer of cloud high up, curving away towards the horizon.
    float rise = max(d.y, 0.0) + 0.09;
    float2 q = d.xz / rise * _ArtCloud.y + float2(_ArtWind.x * _ArtCloud.w, 0.0);
    float cover = 1.0 - _ArtCloud.x, body = ArtCloudAt(q);
    float thick = smoothstep(cover, cover + _ArtCloud.z, body);
    if (thick > 0.0 && d.y > -0.02)
    {
        // Compare with a point nearer the sun: where that is thinner, the light gets in.
        float2 towards = normalize(l.xz + float2(0.0001, 0.0)) * 0.16;
        float lit = saturate(0.5 + (body - ArtCloudAt(q + towards)) * 3.2);
        float3 shade = lerp(_ArtZenith.rgb, _ArtHorizon.rgb, 0.65) * 0.8 + _ArtSun.rgb * 0.05;
        float3 bright = _ArtSun.rgb * 0.34 + _ArtHorizon.rgb * 0.45;
        float3 cloud = lerp(shade, bright, lit * (1.0 - thick * 0.35) + 0.15);
        cloud += _ArtGlow.rgb * pow(near, 6.0) * (1.0 - thick * 0.6) * 1.5;
        float fade = smoothstep(-0.01, 0.16, d.y);
        c = lerp(c, cloud, thick * fade * 0.94);
    }
    return c;
}

#endif
