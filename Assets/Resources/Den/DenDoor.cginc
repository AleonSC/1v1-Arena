// The wall between the house and the yard. Both are always there, but from one of them you only see as much of the other as there is behind the sliding door:
// the camera looks into the living room from where walls are missing, and over them.
#ifndef DEN_DOOR_INCLUDED
#define DEN_DOOR_INCLUDED
#include "DenYard.cginc"

// Whether that wall is between the camera and p. yard: p is part of the yard's own model, whose door frame reaches into the wall.
bool Walled(float3 p, bool yard)
{
    float3 eye = _WorldSpaceCameraPos;
    bool beyond = yard || p.x > YARD_DOOR.x;
    if (beyond == (eye.x > YARD_DOOR.x)) return false;
    p.x = beyond ? max(p.x, YARD_DOOR.x + 0.001) : min(p.x, YARD_DOOR.x - 0.001);
    float2 at = (eye + (p - eye) * ((YARD_DOOR.x - eye.x) / (p.x - eye.x))).zy;
    return at.x < YARD_DOOR.y - 0.03 || at.x > YARD_DOOR.z + 0.03 || at.y > YARD_DOOR.w + 0.02;
}
#endif
