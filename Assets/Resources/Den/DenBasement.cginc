// Written by Art/Den/basement.py: where the basement and its stairs are, and the light in there for whatever moves about in it.
#define CELLAR float4(-10.400, -5.300, -2.500, 2.700) // the basement: from which x to which, and the same for z
#define CELLAR_FLOOR -2.620
#define CELLAR_ROOF -0.240 // what's lower than this is down there
#define CELLAR_STAIRS float4(-8.680, -4.000, -3.570, -2.560) // and the stairs the same, up to the middle of the wall between
#define CELLAR_DOOR float4(-4.860, -4.060, -1.000, 2.020) // the door from the kitchen, in the wall at the last of those
#define CELLAR_OPEN -5.900 // left of this there's no wall between them
#define CELLAR_LAMP_LOW half3(0.059, 0.035, 0.014)
#define CELLAR_LAMP_HIGH half3(0.158, 0.084, 0.040)
#define CELLAR_STAIRS_LOW half3(0.000, 0.000, 0.000)
#define CELLAR_STAIRS_HIGH half3(0.000, 0.000, 0.000)
#define CELLAR_BULB half3(4.097, 2.869, 1.736) // each of the two down there
#define CELLAR_STAIRS_BULB half3(7.888, 5.372, 2.724) // and of those over the stairs, times w
#define CELLAR_NIGHT_LOW half3(0.000, 0.000, 0.000)
#define CELLAR_NIGHT_HIGH half3(0.016, 0.021, 0.042)
#define CELLAR_MOON half3(0.271, 0.371, 0.736)
#define CELLAR_MOON_AT float3(-10.340, -0.660, 1.050)
#define CELLAR_FIRE half3(0.430, 0.198, 0.112)
#define CELLAR_FIRE_AT float3(-9.980, -2.120, 1.750)
#define CELLAR_RACKS float4(-7.720, 2.660, -5.340, 1.240) // the shelves: the middle of the back of those at the far wall, and of those on the right
static const float4 CELLAR_BULB_AT[4] = { float4(-6.750, -0.780, -0.950, 1.000), float4(-7.850, -0.780, 1.050, 1.000), float4(-5.050, 1.934, -3.095, 0.500), float4(-8.250, -0.550, -3.095, 0.409) };
