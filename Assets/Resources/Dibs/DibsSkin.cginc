// A corner of a model, and how bones move it.
float4 _Own; float _Glow, _Skin, _Hot;
float4 _Bone[51];
struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 bones : TEXCOORD0; float4 much : TEXCOORD1; };
void Bend(inout appdata v)
{
    if (_Skin < 0.5) return;
    float4 a = 0, b = 0, c = 0;
    for (int i = 0; i < 4; i++) { int k = (int)(v.bones[i] + 0.5) * 3; a += _Bone[k] * v.much[i]; b += _Bone[k + 1] * v.much[i]; c += _Bone[k + 2] * v.much[i]; }
    float4 p = float4(v.vertex.xyz, 1.0);
    v.vertex.xyz = float3(dot(a, p), dot(b, p), dot(c, p));
    v.normal = normalize(float3(dot(a.xyz, v.normal), dot(b.xyz, v.normal), dot(c.xyz, v.normal)));
}
