// A corner of a model, how bones move it, and what is painted on it.
float4 _Own, _Paint; float _Glow, _Skin, _Hot, _Painted;
sampler2D _Main, _Bumps;
float4 _Bone[51];
struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 bones : TEXCOORD0; float4 much : TEXCOORD1; float4 paint : TEXCOORD2; };
void Bend(inout appdata v)
{
    if (_Skin < 0.5) return;
    float4 a = 0, b = 0, c = 0;
    for (int i = 0; i < 4; i++) { int k = (int)(v.bones[i] + 0.5) * 3; a += _Bone[k] * v.much[i]; b += _Bone[k + 1] * v.much[i]; c += _Bone[k + 2] * v.much[i]; }
    float4 p = float4(v.vertex.xyz, 1.0);
    v.vertex.xyz = float3(dot(a, p), dot(b, p), dot(c, p));
    v.normal = normalize(float3(dot(a.xyz, v.normal), dot(b.xyz, v.normal), dot(c.xyz, v.normal)));
}
/// Three numbers that came as one
float3 Tint(float all) { float r = floor(all / 65536.0), g = floor((all - r * 65536.0) / 256.0); return float3(r, g, all - r * 65536.0 - g * 256.0) / 255.0; }
/// What the picture says there. Where it is see-through, the colour behind it stays away.
float3 Picture(float2 uv, float3 tint)
{
    float4 t = tex2D(_Main, uv);
    #ifdef UNITY_COLORSPACE_GAMMA
    t.rgb = Linear(t.rgb);
    #endif
    return t.rgb * lerp(1.0, Linear(tint), t.a);
}
/// Which way a surface faces once its folds are on it. Its sides follow from how the picture lies on the screen.
float3 Folds(float3 p, float3 n, float2 uv)
{
    float3 b = UnpackNormal(tex2D(_Bumps, uv));
    float3 dx = ddx(p), dy = ddy(p); float2 ux = ddx(uv), uy = ddy(uv);
    float3 a = cross(dy, n), c = cross(n, dx), t = a * ux.x + c * uy.x, s = a * ux.y + c * uy.y;
    float k = max(dot(t, t), dot(s, s));
    if (k < 1e-12) return n;
    k = rsqrt(k) * (dot(dx, a) < 0.0 ? -1.0 : 1.0); // some machines count the screen's rows from the bottom
    return normalize(t * k * b.x + s * k * b.y + n * b.z);
}
