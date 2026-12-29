using System;
using Racing.Sim;
using UnityEngine;

/// <summary>What TrackMesh.cs needs to know to build a road that belongs somewhere else than in the city.</summary>
public sealed class Theme
{
    public static Theme Now;

    public string key;
    /// <summary>The neon along the left and the right barrier, and on signs.</summary>
    public Color left, right, amber = new Color(1f, 0.62f, 0.16f);
    public Color dark = new Color(0.17f, 0.17f, 0.20f), steel = new Color(0.42f, 0.43f, 0.47f), concrete = new Color(0.40f, 0.39f, 0.42f), lamp = new Color(1f, 0.83f, 0.62f);
    /// <summary>Where the rings of light over the road are, as parts of a lap.</summary>
    public float hoopFrom, hoopTo;
    public bool lamps = true, screens = true;
    /// <summary>The height of the ground under a place, and whether a pillar may stand there.</summary>
    public Func<Vector3, float> Foot = _ => 0;
    public Func<Vector3, bool> Pillar = _ => true;

    static Color C(float r, float g, float b) => new Color(r, g, b);

    public static readonly Theme[] All =
    {
        new Theme { key = "city", left = C(0.16f, 0.80f, 1f), right = C(1f, 0.22f, 0.62f), hoopFrom = 0.285f, hoopTo = 0.345f },
        // Port is red, starboard is green.
        new Theme { key = "harbour", left = C(1f, 0.16f, 0.12f), right = C(0.12f, 1f, 0.50f), amber = C(1f, 0.66f, 0.14f), lamp = C(0.86f, 0.94f, 1f), concrete = C(0.42f, 0.43f, 0.45f), hoopFrom = 0.225f, hoopTo = 0.275f, screens = false },
        new Theme { key = "pass", left = C(0.30f, 0.72f, 1f), right = C(1f, 0.44f, 0.10f), amber = C(1f, 0.70f, 0.24f), dark = C(0.20f, 0.17f, 0.16f), concrete = C(0.44f, 0.46f, 0.52f), hoopFrom = 0.47f, hoopTo = 0.51f, screens = false },
        new Theme { key = "mesa", left = C(0.05f, 0.92f, 0.86f), right = C(1f, 0.20f, 0.58f), amber = C(1f, 0.55f, 0.10f), dark = C(0.30f, 0.26f, 0.24f), steel = C(0.60f, 0.52f, 0.45f), concrete = C(0.74f, 0.66f, 0.56f), hoopFrom = 0.565f, hoopTo = 0.655f, lamps = false, screens = false },
        new Theme { key = "orbit", left = C(0.45f, 0.36f, 1f), right = C(0.16f, 1f, 0.86f), amber = C(1f, 0.70f, 0.20f), dark = C(0.32f, 0.33f, 0.37f), steel = C(0.70f, 0.71f, 0.75f), concrete = C(0.40f, 0.41f, 0.46f), lamp = C(0.92f, 0.96f, 1f), hoopFrom = 0.40f, hoopTo = 0.475f, screens = false },
    };
}
