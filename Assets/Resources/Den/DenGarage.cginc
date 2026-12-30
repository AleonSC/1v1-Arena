// Written by Art/Den/garage.py: the garage's door, and the light in there for whatever moves about in it.
#define GARAGE_DOOR float4(-5.230, -2.320, -1.460, 2.040) // the wall between the kitchen and the garage, and the hole in it: from where to where along it, and how high
#define GARAGE_NEAR -2.560 // what has a smaller z is in the bedroom, which goes on past that wall
#define GARAGE_STREET float3(-7.900, 1.050, 2.700) // what you look out through, under the big door
#define GARAGE_LAMP_LOW half3(0.080, 0.005, 0.000)
#define GARAGE_LAMP_HIGH half3(0.332, 0.178, 0.098)
#define GARAGE_BULB half3(1.991, 1.728, 1.098) // each of the three over the table
#define GARAGE_CEILING half3(7.159, 4.396, 2.701) // and what comes back from the ceiling
#define GARAGE_CEILING_AT float3(-7.850, 2.450, 0.050)
#define GARAGE_NIGHT_LOW half3(0.065, 0.014, 0.009)
#define GARAGE_NIGHT_HIGH half3(0.122, 0.051, 0.058)
#define GARAGE_SIGN half3(1.736, 0.534, 0.351)
#define GARAGE_SIGN_AT float3(-10.150, 1.860, -1.200)
#define GARAGE_EVENING half3(2.100, 1.258, 1.821)
#define GARAGE_EVENING_AT float3(-7.900, 0.600, 3.200)
#define GARAGE_TABLE float4(-7.850, 0.050, 1.140, 0.645) // the pool table: its middle, and half its size
static const float3 GARAGE_BULB_AT[3] = { float3(-8.470, 1.630, 0.050), float3(-7.850, 1.630, 0.050), float3(-7.230, 1.630, 0.050) };
