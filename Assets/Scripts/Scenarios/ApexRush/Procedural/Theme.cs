using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>
    /// The colours of a circuit's road and lights, and how its picture is graded. What its sunlight, sky and air are like
    /// is in ApexPlaces.cginc, for shaders that are told where they are by <see cref="keyword"/>.
    /// </summary>
    public sealed class Theme
    {
        /// <summary>What the shaders know it by. The city goes without.</summary>
        public string keyword;
        /// <summary>The neon along the left and the right barrier, and on signs.</summary>
        public Color left, right, amber = C(1f, 0.62f, 0.16f);
        public Color dark = C(0.17f, 0.17f, 0.20f), steel = C(0.42f, 0.43f, 0.47f), concrete = C(0.40f, 0.39f, 0.42f);
        /// <summary>Street lamps, the glare round them, and the light in the air under them.</summary>
        public Color lamp = C(1f, 0.83f, 0.62f), glare = C(1f, 0.72f, 0.42f), cone = C(1f, 0.75f, 0.5f);
        public bool lamps = true, screens;
        /// <summary>Where the rings of light over the road are, as parts of a lap.</summary>
        public float hoopFrom, hoopTo;

        /// <summary>Where the sun or the moon is. The same as in ApexPlaces.cginc.</summary>
        public Vector3 sun;
        /// <summary>See PostFx.</summary>
        public float bloom, threshold, vignette, saturation, contrast, shafts;
        public Color shade = Color.white, tint = Color.white;
        /// <summary>What falls or blows past the cameras.</summary>
        public Weather weather;

        static Color C(float r, float g, float b) => new Color(r, g, b);

        public static Theme Of(Track track) => All[track.Which];

        /// <summary>In the order of Layout.All.</summary>
        static readonly Theme[] All =
        {
            new Theme
            {
                left = C(0.16f, 0.80f, 1f), right = C(1f, 0.22f, 0.62f), hoopFrom = 0.285f, hoopTo = 0.345f, screens = true,
                sun = new Vector3(-0.6780f, 0.2060f, 0.7055f), bloom = 0.55f, threshold = 0.92f, vignette = 0.28f, saturation = 1.08f, contrast = 0.14f, shafts = 0.35f,
            },
            new Theme
            {
                // Port is red, starboard is green.
                keyword = "APEX_HARBOUR", left = C(1f, 0.16f, 0.12f), right = C(0.12f, 1f, 0.50f), amber = C(1f, 0.66f, 0.14f), concrete = C(0.42f, 0.43f, 0.45f),
                lamp = C(0.86f, 0.94f, 1f), glare = C(0.72f, 0.88f, 1f), cone = C(0.86f, 0.94f, 1f), hoopFrom = 0.225f, hoopTo = 0.275f,
                sun = new Vector3(0.42f, 0.62f, -0.66f), bloom = 0.80f, threshold = 0.84f, vignette = 0.30f, saturation = 1.12f, contrast = 0.18f, shade = C(0.94f, 1f, 1.05f), tint = C(1.02f, 1f, 0.98f),
                weather = new Weather { kind = 0, count = 7000, size = 0.010f, light = C(0.30f, 0.38f, 0.46f), fall = new Vector3(2.5f, -26f, 1.5f), lightning = true },
            },
            new Theme
            {
                keyword = "APEX_PASS", left = C(0.30f, 0.72f, 1f), right = C(1f, 0.44f, 0.10f), amber = C(1f, 0.70f, 0.24f), dark = C(0.20f, 0.17f, 0.16f), concrete = C(0.44f, 0.46f, 0.52f),
                hoopFrom = 0.47f, hoopTo = 0.51f,
                sun = new Vector3(0.80f, 0.150f, 0.58f), bloom = 0.70f, threshold = 0.90f, vignette = 0.28f, saturation = 1.10f, contrast = 0.16f, shade = C(0.97f, 1f, 1.05f), tint = C(1.02f, 1f, 0.98f),
                weather = new Weather { kind = 1, count = 2600, size = 0.022f, light = C(0.75f, 0.85f, 1f), fall = new Vector3(3.5f, -2.6f, 1f) },
            },
            new Theme
            {
                keyword = "APEX_MESA", left = C(0.05f, 0.92f, 0.86f), right = C(1f, 0.20f, 0.58f), amber = C(1f, 0.55f, 0.10f), dark = C(0.30f, 0.26f, 0.24f), steel = C(0.60f, 0.52f, 0.45f), concrete = C(0.74f, 0.66f, 0.56f),
                hoopFrom = 0.565f, hoopTo = 0.655f, lamps = false,
                sun = new Vector3(-0.62f, 0.40f, -0.675f), bloom = 0.42f, threshold = 0.94f, vignette = 0.24f, saturation = 1.18f, contrast = 0.22f, shafts = 0.16f, shade = C(1.02f, 0.99f, 1f), tint = C(1.03f, 1f, 0.96f),
                weather = new Weather { kind = 2, count = 260, size = 0.02f, light = C(1f, 0.75f, 0.5f), fall = new Vector3(6f, 0.2f, 3f) },
            },
            new Theme
            {
                keyword = "APEX_ORBIT", left = C(0.45f, 0.36f, 1f), right = C(0.16f, 1f, 0.86f), amber = C(1f, 0.70f, 0.20f), dark = C(0.32f, 0.33f, 0.37f), steel = C(0.70f, 0.71f, 0.75f), concrete = C(0.40f, 0.41f, 0.46f),
                lamp = C(0.92f, 0.96f, 1f), glare = C(0.80f, 0.92f, 1f), cone = C(0.92f, 0.96f, 1f), hoopFrom = 0.40f, hoopTo = 0.475f,
                sun = new Vector3(0.492f, 0.066f, 0.869f), bloom = 0.78f, threshold = 0.86f, vignette = 0.26f, saturation = 1.14f, contrast = 0.20f, shade = C(0.97f, 0.99f, 1.06f),
            },
        };
    }

    /// <summary>What is in the air, for ApexWeather.shader.</summary>
    public struct Weather
    {
        /// <summary>0 rain, 1 snow, 2 dust: the same numbers as in there.</summary>
        public int kind;
        public int count;
        public float size;
        public Color light;
        /// <summary>Metres a second.</summary>
        public Vector3 fall;
        public bool lightning;
    }
}
