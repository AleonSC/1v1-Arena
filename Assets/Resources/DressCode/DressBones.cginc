// Puts a corner of a mannequin or its robe where its bones are, and gives a hand its shape. For what DressLook.Shape makes.
#ifndef DRESS_BONES_INCLUDED
#define DRESS_BONES_INCLUDED

float4 _Bones[87]; // three rows each
float4 _Hands;     // x, y: how open each hand is: 0 a fist, 0.5 a claw, 1 open

/// Which way a corner of a hand faces, out of one number (see DressLook.Shape).
float3 Faces(float v)
{
    float back = floor(v / 65536.0), y = floor((v - back * 65536.0) / 256.0), x = v - back * 65536.0 - y * 256.0;
    float2 p = (float2(x, y) - 128.0) / 127.0;
    return float3(p, sqrt(saturate(1.0 - dot(p, p))) * (1.0 - 2.0 * back));
}

void Posed(inout float3 at, inout float3 n, float4 uv, float4 bones, float4 hangs)
{
    float4 p = float4(at, 1.0), a, b, c;
    if (uv.z > 0.5) // a hand: one bone, and three shapes
    {
        float open = saturate(uv.z > 1.5 ? _Hands.y : _Hands.x) * 2.0, claw = 1.0 - abs(open - 1.0), wide = saturate(open - 1.0);
        p.xyz += bones.xyz * claw + hangs.xyz * wide;
        n = normalize(n * saturate(1.0 - open) + Faces(uv.x) * claw + Faces(uv.y) * wide);
        int i = (int)(bones.w + 0.5) * 3;
        a = _Bones[i]; b = _Bones[i + 1]; c = _Bones[i + 2];
    }
    else
    {
        int4 i = (int4)(bones + 0.5) * 3;
        a = _Bones[i.x] * hangs.x + _Bones[i.y] * hangs.y + _Bones[i.z] * hangs.z + _Bones[i.w] * hangs.w;
        b = _Bones[i.x + 1] * hangs.x + _Bones[i.y + 1] * hangs.y + _Bones[i.z + 1] * hangs.z + _Bones[i.w + 1] * hangs.w;
        c = _Bones[i.x + 2] * hangs.x + _Bones[i.y + 2] * hangs.y + _Bones[i.z + 2] * hangs.z + _Bones[i.w + 2] * hangs.w;
    }
    at = float3(dot(a, p), dot(b, p), dot(c, p));
    n = float3(dot(a.xyz, n), dot(b.xyz, n), dot(c.xyz, n));
}

#endif
