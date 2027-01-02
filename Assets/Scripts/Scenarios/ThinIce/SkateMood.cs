using UnityEngine;

namespace Skate
{
    /// <summary>
    /// The air on each map, by the order of Course.All: what colour it has, where the light comes from, and what falls through it.
    /// Art/ThinIce/maps.py reads these numbers for the baked light and the sky: after a change, make those again.
    /// </summary>
    public sealed class SkateMood
    {
        /// <summary>Which way the sun, or whatever is brightest in the sky, is: degrees to the right of the way the race begins, and how high.</summary>
        public float Sun, High;
        /// <summary>The air low down, as light: away from the sun, to the side of it, and towards it. See Haze in Skate.cginc.</summary>
        public Vector3 Cold, Side, Warm;
        /// <summary>How soon the air hides things.</summary>
        public float Thick = 0.0031f;
        /// <summary>The snow under the sky, in case there's a gap in it.</summary>
        public Vector3 Under;
        /// <summary>How much the northern lights flicker, 0 to 1.</summary>
        public float Flicker;
        /// <summary>How bright lamps, windows and bulbs look: by day hardly.</summary>
        public float Lamps = 1f;
        /// <summary>How many flakes fall, of 1100, and how fast they do.</summary>
        public int Flakes = 1100;
        public float Falls = 1f;
        /// <summary>What the camera makes of it: how much bright things bloom, how bright they have to be for that, and how dark the corners are.</summary>
        public float Bloom = 1f, BloomFrom = 0.86f, Corners = 0.36f;
        /// <summary>The background, where nothing is drawn.</summary>
        public Color Back;

        public static readonly SkateMood[] All =
        {
            // Dusk: the sun has just gone down behind the town.
            new SkateMood
            {
                Sun = 17.46f, High = 0f, Cold = new Vector3(0.105f, 0.135f, 0.25f), Side = new Vector3(0.42f, 0.24f, 0.27f), Warm = new Vector3(1.15f, 0.52f, 0.20f),
                Under = new Vector3(0.05f, 0.045f, 0.085f), Back = new Color(0.42f, 0.27f, 0.26f),
            },
            // Night, and the northern lights over the end of the fjord.
            new SkateMood
            {
                Sun = -14f, High = 0.35f, Cold = new Vector3(0.022f, 0.036f, 0.085f), Side = new Vector3(0.026f, 0.066f, 0.110f), Warm = new Vector3(0.042f, 0.185f, 0.165f),
                Thick = 0.0026f, Under = new Vector3(0.018f, 0.030f, 0.055f), Flicker = 0.35f, Lamps = 1.1f, Flakes = 500, Falls = 0.7f, Back = new Color(0.10f, 0.18f, 0.25f),
            },
            // A clear cold forenoon, the sun low over the sea.
            new SkateMood
            {
                Sun = 52f, High = 0.42f, Cold = new Vector3(0.42f, 0.62f, 0.92f), Side = new Vector3(0.62f, 0.76f, 0.95f), Warm = new Vector3(1.25f, 1.10f, 0.86f),
                Thick = 0.0022f, Under = new Vector3(0.55f, 0.66f, 0.82f), Lamps = 0.55f, Flakes = 260, Falls = 0.5f, Bloom = 0.6f, BloomFrom = 0.95f, Corners = 0.2f, Back = new Color(0.72f, 0.84f, 0.95f),
            },
            // First light, pink in the mist, with the palace against it.
            new SkateMood
            {
                Sun = 6f, High = 0.10f, Cold = new Vector3(0.24f, 0.27f, 0.47f), Side = new Vector3(0.66f, 0.42f, 0.52f), Warm = new Vector3(1.45f, 0.80f, 0.52f),
                Thick = 0.0040f, Under = new Vector3(0.22f, 0.18f, 0.27f), Lamps = 0.9f, Flakes = 800, Falls = 0.6f, Back = new Color(0.72f, 0.52f, 0.58f),
            },
        };

        static readonly int sun = Shader.PropertyToID("_SkateSun"), cold = Shader.PropertyToID("_SkateCold"), side = Shader.PropertyToID("_SkateSide"), warm = Shader.PropertyToID("_SkateWarm"), under = Shader.PropertyToID("_SkateUnder");

        /// <summary>Tells the shaders.</summary>
        public void Set()
        {
            float a = Sun * Mathf.Deg2Rad;
            Shader.SetGlobalVector(sun, new Vector4(Mathf.Sin(a), High, Mathf.Cos(a), Thick));
            Shader.SetGlobalVector(cold, new Vector4(Cold.x, Cold.y, Cold.z, Lamps));
            Shader.SetGlobalVector(side, new Vector4(Side.x, Side.y, Side.z, Falls));
            Shader.SetGlobalVector(warm, Warm);
            Shader.SetGlobalVector(under, new Vector4(Under.x, Under.y, Under.z, Flicker));
        }
    }
}
