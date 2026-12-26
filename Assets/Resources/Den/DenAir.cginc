// Written by Art/Den/light.py: where the room's lamps are, and how strong they are on something in the middle of it.
#define LAMPS_LOW float3(0.105, 0.007, 0.000)
#define LAMPS_HIGH float3(0.246, 0.137, 0.066)
#define FLOOR_LAMP float3(5.328, 3.443, 1.808)
#define TABLE_LAMP float3(5.409, 3.139, 1.495)
#define NOOK_LAMP float3(5.037, 3.283, 1.813)
#define KITCHEN_LAMP float3(20.210, 12.471, 6.320)
#define NIGHT_LOW float3(0.055, 0.035, 0.048)
#define NIGHT_HIGH float3(0.042, 0.032, 0.054)
#define ARCADE float3(1.514, 1.005, 1.254)
#define LAVA float3(0.103, 0.016, 0.111)
#define HOOD float3(0.329, 0.224, 0.067)
#define SCREEN 14.003
#define SCREEN_AIR 0.033
#define SMALL 3.045
#define PORCH_LAMP 11.061
#define FLOOR_LAMP_AT float3(1.820, 1.520, 2.180)
#define TABLE_LAMP_AT float3(-0.800, 0.900, -1.200)
#define NOOK_LAMP_AT float3(0.670, 1.760, -3.100)
#define KITCHEN_LAMP_AT float3(-4.120, 2.280, -0.300)
#define HOOD_AT float3(-4.960, 1.490, -0.130)
#define FRIDGE_AT float3(-4.680, 1.440, 0.860)
#define MICRO_AT float3(-4.800, 1.025, 0.240)
#define ARCADE_AT float3(2.180, 1.120, -2.020)
#define LAVA_AT float3(-1.470, 1.050, 2.190)
#define SCREEN_AT float3(0.750, 0.860, 1.890)
#define SMALL_AT float3(-3.070, 1.103, -1.504)
#define SMALL_WAY float3(0.993, 0.000, -0.122)
#define PORCH_AT float3(-2.300, 2.200, 3.250)
#define DOOR float3(-2.300, 0.000, 2.500)
#define PORCH half3(1.0, 0.72, 0.42)
#define NOOK float4(-0.500, 1.840, 2.060, -2.500) // the way into the nook: from where to where, how high, and at which z
#define BETWEEN -3.165 // the wall to the kitchen: what has a smaller x is in there
#define HATCH float4(-2.100, 0.320, 0.995, 1.980) // its two openings, over the bar and the doorway: from which z to which, and from how low to how high
#define WAY float4(0.560, 1.420, -1.000, 1.980)
#define FRIDGE_HOLE float4(0.860, 0.260, 1.550, -4.600) // what the open fridge shines out of: its middle along z, half as wide, how high, and at which x
#define MICRO_HOLE float4(0.240, 0.135, 1.100, -4.680)
