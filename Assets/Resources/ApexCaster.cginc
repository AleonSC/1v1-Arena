// The ShadowCaster pass of Apex Rush's solid things: into the sun's shadows, and into the depth the light shafts use.
#ifndef APEX_CASTER_INCLUDED
#define APEX_CASTER_INCLUDED

#include "UnityCG.cginc"

struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
struct v2f { V2F_SHADOW_CASTER; };

v2f vert(appdata v)
{
    v2f o;
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    return o;
}

float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }

#endif
