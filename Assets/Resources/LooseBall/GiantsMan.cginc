// A footballer sixteen units tall. His shape comes from Art/LooseBall/man.py, how he moves from GiantsBody.cs. What he is made of is in his corners:
// 0 skin, 1 shirt, 2 shorts, 3 socks, 4 boots, 5 soles, 6 studs, 7 laces, 8 hair, 9 eyes, 10 teeth, 11 collar, 13 headband.
#pragma target 3.5
#include "UnityCG.cginc"
#include "AutoLight.cginc"
#include "GiantsAir.cginc"
#include "GiantsPitch.cginc"

float4 _Bones[39];  // 13 bones, three rows each: from how he stands at rest to how he is
float4 _Look;       // which team, his number, how much of him is there at all, something of his own
float4 _Skin;
sampler2D _Digits;

struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 bones : TEXCOORD0; };

/// By four bones at most. Which one is before the point, and how much after it.
void Move(appdata v, out float3 p, out float3 n)
{
    float4 r0 = 0.0, r1 = 0.0, r2 = 0.0, w = frac(v.bones);
    int4 b = int4(floor(v.bones)) * 3;
    w /= max(dot(w, 1.0), 0.001);
    r0 = _Bones[b.x] * w.x + _Bones[b.y] * w.y + _Bones[b.z] * w.z + _Bones[b.w] * w.w;
    r1 = _Bones[b.x + 1] * w.x + _Bones[b.y + 1] * w.y + _Bones[b.z + 1] * w.z + _Bones[b.w + 1] * w.w;
    r2 = _Bones[b.x + 2] * w.x + _Bones[b.y + 2] * w.y + _Bones[b.z + 2] * w.z + _Bones[b.w + 2] * w.w;
    float4 q = float4(v.vertex.xyz, 1.0);
    p = float3(dot(r0, q), dot(r1, q), dot(r2, q));
    n = normalize(float3(dot(r0.xyz, v.normal), dot(r1.xyz, v.normal), dot(r2.xyz, v.normal)));
}

// The shadow pass wants only how he moves. AutoLight has no SHADOW_COORDS there, so none of this may be in it.
#ifndef UNITY_PASS_SHADOWCASTER
struct v2f
{
    float4 pos : SV_POSITION;
    float3 world : TEXCOORD0;
    float3 normal : TEXCOORD1;
    float2 made : TEXCOORD2;
    float3 at : TEXCOORD3;
    SHADOW_COORDS(4)
};

v2f vert(appdata v)
{
    v2f o;
    o.at = v.vertex.xyz;
    Move(v, o.world, o.normal);
    v.vertex = float4(o.world, 1.0);
    o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
    o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
    o.made = v.color.rg;
    TRANSFER_SHADOW(o)
    return o;
}

/// Between two colours, without steps however far away it is.
float Band(float v, float wide) { float f = max(fwidth(v), 0.0001); return smoothstep(-f, f, wide - abs(v)); }

float3 Dressed(v2f i, float shade)
{
    float3 at = i.at, n = normalize(i.normal), p = i.world, c = _Skin.rgb;
    float kind = floor(i.made.x * 255.0 / 8.0 + 0.5), open = i.made.y, white = _Look.x, glow = 0.0;
    float3 first = lerp(float3(0.82, 0.42, 0.012), float3(0.74, 0.70, 0.60), white), second = lerp(float3(0.011, 0.011, 0.014), float3(0.115, 0.012, 0.085), white);
    float near = saturate(1.5 - length(_WorldSpaceCameraPos - p) / 45.0);
    Stuff s; s.gloss = 0.42; s.wet = 0.35; s.sheen = 0.0;
    float2 skinAt = float2(at.x + at.z * 0.7, at.y + at.z * 0.45);
    if (kind < 0.5)
    {
        c *= 0.90 + 0.20 * Noise(skinAt * 1.7 + _Look.w * 9.0);
        c = lerp(c, c * float3(1.25, 0.72, 0.66), 0.35 * smoothstep(0.35, 0.0, length(float2(abs(at.x) - 0.55, at.y - 14.15)))); // red in the face
        s.gloss = 0.42 + 0.18 * Noise(skinAt * 5.0);
    }
    else if (kind < 1.5)
    {
        float hoop = Band(frac((at.y - 7.25) / 1.72) - 0.5, 0.25), sash = Band(at.x * 0.70 + (at.y - 10.1) * 0.62, 0.62);
        c = lerp(first, second, white > 0.5 ? sash : hoop);
        // His number, on a patch
        if (n.y < 2.0 && at.z < -0.3 && abs(at.x) < 1.35 && abs(at.y - 10.45) < 1.35)
        {
            float two = step(9.5, _Look.y), one = 1.0 - two;
            float2 q = float2(at.x, (at.y - 10.45) / 2.2 + 0.5);
            float which = two > 0.5 ? (q.x < 0.0 ? 1.0 : _Look.y - 10.0) : _Look.y;
            float u = two > 0.5 ? (q.x < 0.0 ? q.x + 0.52 : q.x - 0.52) : q.x;
            u = u / 1.34 + 0.5;
            float ink = q.y > 0.0 && q.y < 1.0 && u > 0.02 && u < 0.98 ? tex2Dlod(_Digits, float4((which + u) / 10.0, q.y, 0.0, near > 0.4 ? 0.0 : 1.0)).r : 0.0;
            c = lerp(c, white > 0.5 ? first : second, Band(at.x, two > 0.5 ? 1.24 : 0.85) * Band(at.y - 10.45, 1.24));
            c = lerp(c, white > 0.5 ? second : float3(0.90, 0.86, 0.74), smoothstep(0.3, 0.7, ink));
        }
        n = normalize(n + 0.16 * near * float3(sin(at.x * 70.0), 0.0, sin(at.y * 70.0)) * 0.35);
        s.gloss = 0.16; s.wet = 0.10; s.sheen = 0.9;
    }
    else if (kind < 2.5)
    {
        c = lerp(second, first, Band(abs(at.x) - 2.1 - (7.0 - at.y) * 0.16, 0.13) * step(abs(at.z), 0.55) + (at.y < 4.98 ? 1.0 : 0.0));
        s.gloss = 0.20; s.wet = 0.12; s.sheen = 0.9;
    }
    else if (kind < 3.5)
    {
        c = lerp(first, second, saturate(Band(at.y - 3.18, 0.27) + Band(at.y - 2.62, 0.13)));
        n = normalize(n + 0.30 * near * float3(sin(atan2(at.z, abs(at.x) - 1.05) * 34.0), 0.0, 0.0));
        s.gloss = 0.12; s.wet = 0.06; s.sheen = 0.8;
    }
    else if (kind < 4.5)
    {
        float side = abs(abs(at.x) - 1.05);
        c = lerp(float3(0.011, 0.011, 0.013), lerp(float3(0.80, 0.42, 0.02), float3(0.75, 0.72, 0.68), white), smoothstep(0.34, 0.40, side) * Band(frac((at.z + at.y * 0.55) * 1.75) - 0.5, 0.20) * step(-0.35, at.z + at.y * 0.55) * step(at.z + at.y * 0.55, 1.36) * step(0.36, at.y));
        s.gloss = 0.74; s.wet = 0.85;
    }
    else if (kind < 5.5) { c = float3(0.74, 0.71, 0.64); s.gloss = 0.45; }
    else if (kind < 6.5) { c = float3(0.42, 0.44, 0.47); s.gloss = 0.8; s.wet = 1.6; }
    else if (kind < 7.5) { c = float3(0.82, 0.81, 0.77); s.gloss = 0.1; }
    else if (kind < 8.5) { c = lerp(float3(0.013, 0.009, 0.007), float3(0.065, 0.028, 0.010), step(0.7, _Look.w)) * (0.7 + 0.6 * Noise(skinAt * float2(16.0, 5.0))); s.gloss = 0.5; s.wet = 0.35; s.sheen = 0.4; }
    else if (kind < 9.5) { c = float3(0.95, 0.90, 0.78); glow = 0.55; open = 1.0; s.gloss = 0.9; }
    else if (kind < 10.5) { c = float3(0.80, 0.74, 0.58); s.gloss = 0.7; }
    else if (kind < 11.5) c = lerp(second, second, white);
    else { c = float3(0.60, 0.03, 0.03); s.sheen = 0.6; s.gloss = 0.12; }

    // Mud: up to the knees, and higher here and there
    if (glow < 0.5)
    {
        float mud = smoothstep(0.50, 0.62, Noise(skinAt * 2.6 + _Look.w * 31.0) * 0.55 + Noise(skinAt * 8.3) * 0.25 + 0.42 * exp(-max(at.y - 0.3, 0.0) * 0.42) - 0.02);
        c = lerp(c, float3(0.060, 0.034, 0.016), mud * 0.88);
        s.gloss = lerp(s.gloss, 0.45, mud); s.sheen *= 1.0 - mud;
    }
    s.colour = c;
    return Lit(s, p, n, shade, open * open * 0.85 + 0.15) + glow * c;
}
#endif
