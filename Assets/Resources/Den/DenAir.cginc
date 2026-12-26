// Written by Art/Den/light.py: where the room's lamps are, and how strong they are on something in the middle of it.
#define LAMPS_LOW float3(0.176, 0.035, 0.000)
#define LAMPS_HIGH float3(0.141, 0.073, 0.038)
#define FLOOR_LAMP float3(6.224, 4.018, 2.140)
#define TABLE_LAMP float3(4.770, 2.954, 1.421)
#define NOOK_LAMP float3(9.782, 6.378, 3.493)
#define KITCHEN_LAMP float3(11.692, 7.368, 3.770)
#define NIGHT_LOW float3(0.060, 0.036, 0.053)
#define NIGHT_HIGH float3(0.064, 0.049, 0.086)
#define ARCADE float3(1.632, 1.079, 1.321)
#define LAVA float3(0.097, 0.011, 0.092)
#define HOOD float3(0.314, 0.226, 0.037)
#define SCREEN 14.138
#define SCREEN_AIR 0.062
#define SMALL 3.418
#define PORCH_LAMP 10.371
#define FLOOR_LAMP_AT float3(1.820, 1.520, 2.180)
#define TABLE_LAMP_AT float3(-2.720, 0.900, 0.660)
#define NOOK_LAMP_AT float3(0.670, 1.760, -3.100)
#define KITCHEN_LAMP_AT float3(-1.590, 1.930, -3.120)
#define HOOD_AT float3(-1.260, 1.490, -3.950)
#define FRIDGE_AT float3(-2.250, 1.440, -3.670)
#define MICRO_AT float3(-1.630, 1.025, -3.790)
#define ARCADE_AT float3(2.180, 1.120, -2.020)
#define LAVA_AT float3(-1.470, 1.050, 2.190)
#define SCREEN_AT float3(0.750, 0.860, 1.890)
#define SMALL_AT float3(2.633, 0.440, -0.513)
#define SMALL_WAY float3(-0.906, 0.000, -0.423)
#define PORCH_AT float3(-2.300, 2.200, 3.250)
#define DOOR float3(-2.300, 0.000, 2.500)
#define PORCH half3(1.0, 0.72, 0.42)
#define NOOK float4(-0.500, 1.840, 2.060, -2.500) // the way into the nook: from where to where, how high, and at which z
#define KITCHEN float4(-2.560, -0.620, 2.060, -2.500) // the same for the kitchen; what is behind that wall is in there if its x is below SPLIT
#define SPLIT -0.560
#define FRIDGE_HOLE float4(-2.250, 0.260, 1.550, -3.590) // what the open fridge shines out of: its middle, half as wide, how high, and at which z
#define MICRO_HOLE float4(-1.630, 0.135, 1.100, -3.670)
