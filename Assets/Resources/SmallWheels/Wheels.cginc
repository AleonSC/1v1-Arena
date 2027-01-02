// The light in the bedroom of Small Wheels, as in a cartoon: three steps of it and flat shade. All colours here are as they are on the screen;
// Shown makes them what the project's colour space wants. The pictures are read as plain numbers for that: see Assets/Editor/SmallWheels.
#include "UnityCG.cginc"

float3 Shown(float3 c)
{
    c = saturate(c);
#ifdef UNITY_COLORSPACE_GAMMA
    return c;
#else
    return GammaToLinearSpace(c);
#endif
}

/// n: which way it faces, l: to the sun, sun: 0 in the shade of something
float3 Lit(float3 c, float3 n, float3 l, float sun)
{
    float d = dot(normalize(n), l), into = d < -0.3333 ? 0.47 : d < 0.3333 ? 0.745 : 1.0;
    return c * (float3(1.0, 0.953, 0.839) * (0.72 * into * sun) + float3(0.804, 0.722, 1.0) * 0.5);
}

/// How hazy it is so far away
float Haze(float3 world) { return saturate((-mul(UNITY_MATRIX_V, float4(world, 1.0)).z - 80.0) / 180.0); }
float3 Hazy(float3 c, float haze) { return lerp(c, float3(1.0, 0.878, 0.69), haze); }
