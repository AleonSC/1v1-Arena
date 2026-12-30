// The walls between the house and what was built on to it: the yard and the garage. All of it is always there, but from one of them you only see as much of the others as there is behind
// a door: the camera looks into the living room from where walls are missing, and over them.
#ifndef DEN_DOOR_INCLUDED
#define DEN_DOOR_INCLUDED
#include "DenYard.cginc"
#include "DenGarage.cginc"

float _DenGarage; // 1 for a camera that looks at the garage, from in there or through its near wall, which is missing then (DenGarage.cs)

bool Garaged(float3 p) { return p.x < GARAGE_DOOR.x && p.z > GARAGE_NEAR && p.z < GARAGE_STREET.z + 0.06; }

// Whether the way from the camera to p misses the hole in the wall at door.x, with p on the other side of it than the camera.
bool Missed(float3 p, float4 door)
{
    float3 eye = _WorldSpaceCameraPos;
    p.x = eye.x > door.x ? min(p.x, door.x - 0.001) : max(p.x, door.x + 0.001); // a door frame reaches into the wall
    float2 at = (eye + (p - eye) * ((door.x - eye.x) / (p.x - eye.x))).zy;
    return at.x < door.y - 0.03 || at.x > door.z + 0.03 || at.y > door.w + 0.02;
}

// Whether one of those walls is between the camera and p. still: which model p is part of (_Still in Den.shader).
bool Walled(float3 p, float still)
{
    float3 eye = _WorldSpaceCameraPos;
    bool parked = still > 2.5 || Garaged(p), from = _DenGarage > 0.5;
    if (parked != from && ((eye.x < GARAGE_DOOR.x) != from || Missed(p, GARAGE_DOOR))) return true;
    bool yard = still > 1.5 && still < 2.5 || p.x > YARD_DOOR.x;
    return yard != (eye.x > YARD_DOOR.x) && Missed(p, YARD_DOOR);
}
#endif
