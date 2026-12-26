// The lights that only this game has, over the living room's own (../Den/Den.cginc): Mom's flashlight, the desk lamp, and whatever goes off.
#ifndef TOY_LIGHT_INCLUDED
#define TOY_LIGHT_INCLUDED
#include "../Den/Den.cginc"

// 0: her flashlight, 1: the desk lamp. A cone of light, given by where it comes from (w: how strong), and the circle that it makes on the floor (x, z, how far it reaches).
float4 _ToyFrom[2], _ToyPool[2];
half4 _ToyColor[2];
// Explosions: where, and how far they reach; and their colour.
float4 _ToyFlash[4];
half4 _ToyFlashColor[4];

half3 ToyLight(float3 p, half3 n)
{
    half3 c = 0;
    for (int i = 0; i < 2; i++)
    {
        float3 from = _ToyFrom[i].xyz, way = p - from;
        // Where on the floor this ray would end up.
        float2 at = from.xz + way.xz * (from.y / max(from.y - p.y, 0.05));
        half edge = smoothstep(1.02, 0.80, length(at - _ToyPool[i].xy) / max(_ToyPool[i].z, 0.01));
        half facing = saturate(dot(n, -normalize(way)) * 0.85 + 0.15);
        c += _ToyColor[i].rgb * (_ToyFrom[i].w * edge * facing);
    }
    for (int k = 0; k < 4; k++)
    {
        float3 to = _ToyFlash[k].xyz - p;
        float far = length(to);
        half near = saturate(1 - far / max(_ToyFlash[k].w, 0.01));
        c += _ToyFlashColor[k].rgb * (near * near * saturate(dot(n, to) / max(far, 0.001) * 0.7 + 0.3));
    }
    return c;
}
#endif
