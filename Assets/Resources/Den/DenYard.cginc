// Written by Art/Den/yard.py: the light in the backyard, for whatever moves about in it.
#define YARD_LAMPS 13
#define YARD_DOOR float4(4.730, -0.450, 1.050, 2.060) // the wall between the house and the yard, and the hole in it: from where to where along it, and how high
#define YARD_GAIN 0.5625
#define YARD_DARK half3(0.090, 0.081, 0.099)
#define YARD_SKY half3(0.153, 0.144, 0.270)
// w: it only lights what's higher than that (and below the treehouse's roof), or if it's less than 0, what's lower than -w.
static const float4 YARD_LAMP_AT[13] = { float4(8.431, 3.149, -0.205, -99.00), float4(6.450, 2.461, -2.562, -99.00), float4(7.290, 2.688, 4.147, -99.00), float4(9.300, 2.412, -2.693, -99.00), float4(6.280, 2.831, -0.290, -99.00), float4(4.940, 1.840, 1.500, -99.00), float4(4.170, 1.400, 0.300, -99.00), float4(5.450, 0.800, 2.350, -99.00), float4(10.400, 3.680, 1.400, 2.18), float4(8.610, 3.220, 3.350, -99.00), float4(8.610, 3.220, 0.330, -99.00), float4(9.800, 1.820, 1.400, -2.24), float4(10.800, 2.600, 0.600, 2.18) };
static const half4 YARD_LAMP[13] = { half4(1.083, 0.736, 0.368, 0), half4(0.866, 0.589, 0.295, 0), half4(1.949, 1.325, 0.663, 0), half4(1.733, 1.178, 0.589, 0), half4(0.866, 0.589, 0.295, 0), half4(0.798, 0.574, 0.335, 0), half4(1.596, 1.117, 0.670, 0), half4(0.182, 0.066, 0.018, 0), half4(1.049, 0.755, 0.440, 0), half4(0.125, 0.085, 0.043, 0), half4(0.125, 0.085, 0.043, 0), half4(0.205, 0.144, 0.078, 0), half4(0.048, 0.017, 0.005, 0) };
