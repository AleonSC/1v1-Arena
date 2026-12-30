// Written by Art/Den/garage.py: the garage's door, and the light in there for whatever moves about in it.
#define GARAGE_DOOR float4(-5.230, -2.320, -1.460, 2.040) // the wall between the kitchen and the garage, and the hole in it: from where to where along it, and how high
#define GARAGE_NEAR -2.560 // what has a smaller z is in the bedroom, which goes on past that wall
#define GARAGE_STREET float3(-7.900, 1.050, 2.700) // what you look out through, under the big door
#define GARAGE_LAMP_LOW half3(0.081, 0.006, 0.000)
#define GARAGE_LAMP_HIGH half3(0.311, 0.166, 0.093)
#define GARAGE_BULB half3(2.033, 1.772, 1.118) // each of the three over the table
#define GARAGE_CEILING half3(7.310, 4.465, 2.749) // and what comes back from the ceiling
#define GARAGE_CEILING_AT float3(-7.850, 2.450, 0.050)
#define GARAGE_NIGHT_LOW half3(0.068, 0.015, 0.010)
#define GARAGE_NIGHT_HIGH half3(0.112, 0.048, 0.055)
#define GARAGE_SIGN half3(1.953, 0.606, 0.413)
#define GARAGE_SIGN_AT float3(-10.150, 1.860, -1.500)
#define GARAGE_EVENING half3(1.984, 1.197, 1.743)
#define GARAGE_EVENING_AT float3(-7.900, 0.600, 3.200)
#define GARAGE_TABLE float4(-7.850, 0.050, 1.140, 0.645) // the table that flips over: its middle, and half its size
#define GARAGE_AXLE 0.590 // how high the axle is that it turns on
static const float3 GARAGE_BULB_AT[3] = { float3(-8.470, 1.630, 0.050), float3(-7.850, 1.630, 0.050), float3(-7.230, 1.630, 0.050) };
