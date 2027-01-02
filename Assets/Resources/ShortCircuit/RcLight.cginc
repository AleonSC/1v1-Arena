// What the shaders of Short Circuit share: where the sun gets to, and how what is worked out in light becomes a picture. The places are
// pictures from Blender (Art/ShortCircuit/shoot.py); whatever moves is lit here so that it looks as if it had been in there.
#ifndef RC_LIGHT
#define RC_LIGHT
float4 _RcSun;      // to where the light comes from; w: seconds
float4 _RcSunLook;  // its light on something white; w: 1 if the project works in linear colours
float4 _RcSky;      // the same from above; w: 1 for the backyard's film, 0 for the others'
float4 _RcGround;   // and from below; w: how long the film is exposed
float4 _RcShade;    // what is left of the ground's colour in the shade
float4 _RcSpan;     // from where to where _RcSunny goes: x, x, z, z
sampler2D _RcSunny;

float Sunny(float3 p) { return tex2Dlod(_RcSunny, float4((p.x - _RcSpan.x) / (_RcSpan.y - _RcSpan.x), (p.z - _RcSpan.z) / (_RcSpan.w - _RcSpan.z), 0, 0)).r; }

float3 Shown(float3 c) { return _RcSunLook.w > 0.5 ? GammaToLinearSpace(c) : c; }
float3 Read(float3 c) { return _RcSunLook.w > 0.5 ? LinearToGammaSpace(c) : c; }

// Khronos' PBR Neutral
float3 Neutral(float3 c)
{
    float x = min(c.r, min(c.g, c.b)), off = x < 0.08 ? x - 6.25 * x * x : 0.04;
    c -= off;
    float peak = max(c.r, max(c.g, c.b)), start = 0.76;
    if (peak >= start)
    {
        float d = 1.0 - start, now = 1.0 - d * d / (peak + d - start);
        c *= now / peak;
        float g = 1.0 - 1.0 / (0.15 * (peak - now) + 1.0);
        c = lerp(c, now.xxx, g);
    }
    return LinearToGammaSpace(saturate(c));
}

// AgX, nearly, with the contrast that the backyard's picture has
float3 Agx(float3 c)
{
    float3 v = float3(dot(c, float3(0.842479, 0.0784336, 0.0792237)), dot(c, float3(0.0423283, 0.878469, 0.0791661)), dot(c, float3(0.0423757, 0.0784336, 0.879143)));
    v = saturate((log2(max(v, 1e-6)) + 12.47393) / 16.5);
    float3 v2 = v * v, v4 = v2 * v2;
    v = 15.5 * v4 * v2 - 40.14 * v4 * v + 31.96 * v4 - 6.868 * v2 * v + 0.4298 * v2 + 0.1191 * v - 0.00232;
    v = pow(max(v, 0.0), 1.22);
    float grey = dot(v, float3(0.2126, 0.7152, 0.0722));
    v = grey + (v - grey) * 1.22;
    return saturate(float3(dot(v, float3(1.19688, -0.0980209, -0.0990297)), dot(v, float3(-0.0528969, 1.1519, -0.0989612)), dot(v, float3(-0.0529716, -0.0980435, 1.15107))));
}

float3 Film(float3 c) { c *= _RcGround.w; return _RcSky.w > 0.5 ? Agx(c) : Neutral(c); }
#endif
