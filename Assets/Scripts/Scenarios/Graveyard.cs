using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The arena of Until Sunrise: a walled graveyard in the woods with a ruined chapel in the middle, crypts,
/// hedges and rows of headstones. Every wall is part of a loop, so there is always a way round.
/// Also knows which ground is open, for the bots and for scattering traps, and turns night into day.
/// </summary>
public class Graveyard : MonoBehaviour
{
    public const float Half = 19f;

    static readonly Color Rock = new Color(0.36f, 0.37f, 0.4f), Hedge = new Color(0.13f, 0.2f, 0.12f), Bark = new Color(0.17f, 0.14f, 0.12f);
    static readonly Color Iron = new Color(0.12f, 0.12f, 0.14f), Wood = new Color(0.3f, 0.2f, 0.13f), Flame = new Color(1f, 0.68f, 0.32f);

    static readonly Color NightFog = new Color(0.055f, 0.07f, 0.11f), DawnFog = new Color(0.93f, 0.6f, 0.42f);
    public static Color NightSky => NightFog;

    readonly List<GameObject> stars = new List<GameObject>();
    readonly List<Transform> mist = new List<Transform>();
    Light moonlight, sunlight;
    Transform moon, sun;

    public void Build()
    {
        moonlight = Make.Sun(transform, new Color(0.6f, 0.7f, 1f), 0.5f, new Vector3(42f, 70f, 0f));
        sunlight = Make.Sun(transform, new Color(1f, 0.7f, 0.42f), 0f, new Vector3(14f, -90f, 0f)); // from the east (+X)
        BuildSky();

        var yard = new GameObject("Yard").transform; // turned a random way each round
        yard.SetParent(transform, false);
        yard.localRotation = Quaternion.Euler(0, Random.Range(0, 4) * 90f, 0);
        BuildGround(yard);
        BuildFence(yard);
        BuildChapel(yard);
        BuildCrypts(yard);
        BuildWalls(yard);
        BuildGraves(yard);
        BuildTrees(yard);
        BuildLanterns(yard);

        SetDawn(0f);
        BuildMap();
    }

    // ---------------------------------------------------------------- building blocks

    static GameObject Box(Transform parent, float x, float y, float z, float w, float h, float d, Color c, string name, bool solid = true, float gloss = 0.1f) =>
        Make.Look(Make.Prim(PrimitiveType.Cube, parent, new Vector3(x, y, z), new Vector3(w, h, d), c, name, solid), gloss);

    /// <summary>A solid block standing on the ground.</summary>
    static GameObject Block(Transform parent, float x, float z, float w, float d, float h, Color c, string name) =>
        Box(parent, x, h / 2f, z, w, h, d, c, name);

    // ---------------------------------------------------------------- sky

    void BuildSky()
    {
        var sky = new GameObject("Stars").transform;
        sky.SetParent(transform, false);
        Make.Stars(sky, 60, 160f);
        foreach (Transform s in sky) stars.Add(s.gameObject);

        moon = new GameObject("MoonRoot").transform;
        moon.SetParent(transform, false);
        Make.Moon(moon, new Vector3(-95f, 62f, 30f), 15f, new Color(0.84f, 0.89f, 1f));

        // Waits below the horizon.
        sun = new GameObject("SunRoot").transform;
        sun.SetParent(transform, false);
        var gold = new Color(1f, 0.72f, 0.36f);
        Make.Glow(PrimitiveType.Sphere, sun, new Vector3(148f, 0, 0), Vector3.one * 120f, UI.Alpha(gold, 0.12f), "SunHalo");
        Make.Glow(PrimitiveType.Sphere, sun, new Vector3(146f, 0, 0), Vector3.one * 62f, UI.Alpha(gold, 0.2f), "SunHalo");
        Make.Glow(PrimitiveType.Sphere, sun, new Vector3(140f, 0, 0), Vector3.one * 26f, new Color(1f, 0.93f, 0.72f), "Sun");

        // Black pines all around, behind the fence. They stay dark when the sky lights up behind them.
        for (int i = 0; i < 34; i++)
        {
            float a = (i + Random.Range(-0.35f, 0.35f)) * Mathf.PI * 2f / 34f, d = Random.Range(31f, 46f), h = Random.Range(9f, 17f);
            var at = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
            var dark = Make.Shade(new Color(0.024f, 0.032f, 0.045f), Random.Range(0.7f, 1.3f));
            for (int k = 0; k < 6; k++) // overlapping diamonds: only their pointed tops show
            {
                float size = h * (0.31f - k * 0.048f);
                var tier = Make.Glow(PrimitiveType.Cube, transform, at + Vector3.up * h * (0.16f + k * 0.135f), new Vector3(size, size, 0.3f), dark, "Pine");
                tier.transform.localRotation = Quaternion.LookRotation(at) * Quaternion.Euler(0, 0, 45f);
            }
            Make.Glow(PrimitiveType.Cube, transform, at + Vector3.up * h * 0.1f, new Vector3(0.7f, h * 0.4f, 0.3f), dark, "Pine").transform.localRotation = Quaternion.LookRotation(at);
        }

        for (int i = 0; i < 7; i++) // low sheets of mist
        {
            var sheet = Make.Glow(PrimitiveType.Cylinder, transform, new Vector3(Random.Range(-16f, 16f), Random.Range(0.25f, 0.7f), Random.Range(-16f, 16f)),
                                  new Vector3(Random.Range(8f, 14f), 0.01f, Random.Range(8f, 14f)), new Color(0.6f, 0.7f, 0.9f, 0.035f), "Mist");
            mist.Add(sheet.transform);
        }
    }

    /// <summary>0 = dead of night, 1 = the sun is up.</summary>
    public void SetDawn(float t)
    {
        float late = t * t; // the light comes slowly, then all at once
        Make.Atmosphere(Color.Lerp(new Color(0.21f, 0.25f, 0.38f), new Color(0.78f, 0.66f, 0.68f), late),
                        Color.Lerp(new Color(0.13f, 0.15f, 0.21f), new Color(0.8f, 0.54f, 0.42f), late),
                        Color.Lerp(new Color(0.05f, 0.05f, 0.06f), new Color(0.32f, 0.25f, 0.21f), late),
                        Color.Lerp(NightFog, DawnFog, late), Mathf.Lerp(0.045f, 0.014f, t));
        moonlight.intensity = 0.5f * (1f - t);
        moonlight.enabled = t < 1f;
        sunlight.intensity = 1.25f * late;
        sunlight.enabled = t > 0f;
        sunlight.transform.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 16f, t), -90f, 0);
        moon.localPosition = Vector3.down * 90f * t;
        sun.localPosition = Vector3.up * Mathf.Lerp(-75f, 17f, t);
        for (int i = 0; i < stars.Count; i++)
        {
            bool on = t * stars.Count * 1.4f <= i;
            if (stars[i].activeSelf != on) stars[i].SetActive(on);
        }
    }

    public static Color Horizon(float t) => Color.Lerp(NightFog, DawnFog, t * t);

    void Update()
    {
        for (int i = 0; i < mist.Count; i++)
        {
            var p = mist[i].localPosition;
            p.x += (0.25f + i * 0.05f) * Time.deltaTime;
            if (p.x > 22f) p.x = -22f;
            mist[i].localPosition = p;
        }
    }

    // ---------------------------------------------------------------- scenery

    static void BuildGround(Transform yard)
    {
        Box(yard, 0, -0.5f, 0, 100f, 1f, 100f, new Color(0.15f, 0.18f, 0.13f), "Ground", true, 0.05f);
        for (int i = 0; i < 26; i++) // patches of dead grass and mud
        {
            float s = Random.Range(2f, 5f);
            Make.NoShadow(Box(yard, Random.Range(-17f, 17f), 0.003f, Random.Range(-17f, 17f), s, 0.01f, s * Random.Range(0.6f, 1.4f),
                Make.Vary(i % 3 == 0 ? new Color(0.16f, 0.13f, 0.1f) : new Color(0.17f, 0.22f, 0.13f), 0.2f), "Patch", false)).transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 90f), 0);
        }
        var gravel = new Color(0.27f, 0.27f, 0.28f);
        Make.NoShadow(Box(yard, 0, 0.008f, -12f, 2.6f, 0.012f, 14f, gravel, "Path", false));
        Make.NoShadow(Box(yard, 2.5f, 0.008f, 12f, 2.4f, 0.012f, 14f, gravel, "Path", false));
        Make.NoShadow(Box(yard, -12.5f, 0.009f, 0.4f, 13f, 0.012f, 2.2f, gravel, "Path", false));
    }

    static void BuildFence(Transform yard)
    {
        for (int side = 0; side < 4; side++)
        {
            var edge = new GameObject("Fence").transform;
            edge.SetParent(yard, false);
            edge.localRotation = Quaternion.Euler(0, side * 90f, 0);
            Box(edge, 0, 0.4f, Half + 0.25f, Half * 2f + 1f, 0.8f, 0.5f, Rock, "Plinth", false);
            for (int r = 0; r < 2; r++) Box(edge, 0, 1.25f + r * 1.35f, Half + 0.25f, Half * 2f, 0.07f, 0.07f, Iron, "Rail", false, 0.5f);
            for (float x = -Half + 1.6f; x < Half; x += 1.6f) Box(edge, x, 1.85f, Half + 0.25f, 0.07f, 2.2f, 0.07f, Iron, "Bar", false, 0.5f);
            for (int k = 0; k < 4; k++)
            {
                float x = -Half - 0.25f + k * (Half * 2f + 0.5f) / 4f;
                Box(edge, x, 1.6f, Half + 0.25f, 0.9f, 3.2f, 0.9f, Make.Shade(Rock, 0.85f), "Post", false);
                Box(edge, x, 3.3f, Half + 0.25f, 1.15f, 0.22f, 1.15f, Rock, "Cap", false);
            }
            var wall = new GameObject("Edge"); // taller than anyone can leap
            wall.transform.SetParent(edge, false);
            wall.transform.localPosition = new Vector3(0, 4f, Half + 0.5f);
            wall.AddComponent<BoxCollider>().size = new Vector3(Half * 2f + 2f, 8f, 1f);
        }
    }

    /// <summary>13 x 10 metres, roofless, with an opening on every side.</summary>
    static void BuildChapel(Transform yard)
    {
        var stone = Make.Shade(Rock, 1.15f);
        void Wall(float x0, float x1, float z0, float z1, float h)
        {
            Block(yard, (x0 + x1) / 2f, (z0 + z1) / 2f, x1 - x0, z1 - z0, h, stone, "ChapelWall");
            bool alongX = x1 - x0 > z1 - z0; // crumbled top
            for (int i = 0; i < 2; i++)
            {
                float along = Random.Range(-0.35f, 0.35f), size = Random.Range(0.5f, 1.3f);
                Box(yard, (x0 + x1) / 2f + (alongX ? along * (x1 - x0) : 0f), h + 0.2f, (z0 + z1) / 2f + (alongX ? 0f : along * (z1 - z0)), alongX ? size : 0.56f, 0.4f, alongX ? 0.56f : size, Make.Vary(stone, 0.1f), "Rubble", false);
            }
        }
        Wall(-6.5f, -1.5f, -5f, -4.4f, 3.4f);
        Wall(1.5f, 6.5f, -5f, -4.4f, 3.8f);
        Wall(-6.5f, 1f, 4.4f, 5f, 4.2f);
        Wall(4f, 6.5f, 4.4f, 5f, 3f);
        Wall(-6.5f, -5.9f, -4.4f, -1.2f, 3.6f);
        Wall(-6.5f, -5.9f, 1.8f, 4.4f, 3.4f);
        Wall(5.9f, 6.5f, -4.4f, -0.6f, 3.2f);
        Wall(5.9f, 6.5f, 2.2f, 4.4f, 3f);

        // An arch over the front door, and a cross still standing on it.
        Box(yard, 0, 3.55f, -4.7f, 3.4f, 0.5f, 0.6f, stone, "Lintel", false);
        Box(yard, 0, 4.7f, -4.7f, 0.18f, 1.8f, 0.18f, Iron, "Cross", false, 0.5f);
        Box(yard, 0, 4.95f, -4.7f, 0.9f, 0.18f, 0.18f, Iron, "Cross", false, 0.5f);
        for (int i = 0; i < 3; i++) // what's left of the roof
            Box(yard, Random.Range(-1f, 1f), 3.5f + i * 0.15f, -2.6f + i * 2.6f, 13f, 0.22f, 0.22f, Wood, "Beam", false).transform.localRotation = Quaternion.Euler(0, Random.Range(-6f, 6f), Random.Range(-3f, 3f));

        for (int i = 0; i < 3; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                float z = -2.7f + i * 1.9f;
                Block(yard, s * 2.7f, z, 2.2f, 0.5f, 0.5f, Wood, "Pew");
                Box(yard, s * 2.7f, 0.65f, z - 0.25f, 2.2f, 0.7f, 0.1f, Wood, "PewBack", false);
            }
        Block(yard, -1.6f, 3.4f, 2.4f, 0.9f, 1f, stone, "Altar");
        for (int i = 0; i < 5; i++)
        {
            float x = -2.6f + i * 0.5f, h = 0.12f + 0.1f * (i % 3);
            Make.NoShadow(Make.Prim(PrimitiveType.Cylinder, yard, new Vector3(x, 1f + h, 3.4f), new Vector3(0.09f, h, 0.09f), new Color(0.85f, 0.8f, 0.68f), "Candle", false));
            Make.Glow(PrimitiveType.Sphere, yard, new Vector3(x, 1.09f + h * 2f, 3.4f), new Vector3(0.07f, 0.14f, 0.07f), Flame, "Flame");
        }
        Make.Lamp(yard, new Vector3(-1.6f, 2f, 3f), Flame, 9f, 1.5f).gameObject.AddComponent<Gutter>();
    }

    static void BuildCrypts(Transform yard)
    {
        Crypt(yard, 12.4f, 12.2f, 4.6f, 4.2f, 180f);
        Crypt(yard, -12.4f, -12.2f, 4.2f, 4.6f, 0f);
    }

    static void Crypt(Transform yard, float x, float z, float w, float d, float face)
    {
        Block(yard, x, z, w, d, 3f, Rock, "Crypt");
        Box(yard, x, 0.15f, z, w + 0.5f, 0.3f, d + 0.5f, Make.Shade(Rock, 0.8f), "Step", false);
        Box(yard, x, 3.12f, z, w + 0.6f, 0.26f, d + 0.6f, Make.Shade(Rock, 1.15f), "Cornice", false);
        Box(yard, x, 3.5f, z, w * 0.72f, 0.6f, d * 0.72f, Rock, "Roof", false);
        var front = new GameObject("Front").transform;
        front.SetParent(yard, false);
        front.localPosition = new Vector3(x, 0, z);
        front.localRotation = Quaternion.Euler(0, face, 0);
        Box(front, 0, 1.25f, d / 2f, 1.5f, 2.3f, 0.12f, new Color(0.05f, 0.05f, 0.06f), "Doorway", false);
        for (int i = -2; i <= 2; i++) Box(front, i * 0.3f, 1.25f, d / 2f + 0.1f, 0.05f, 2.3f, 0.05f, Iron, "Grille", false, 0.5f);
        for (int s = -1; s <= 1; s += 2)
            Make.Look(Make.Prim(PrimitiveType.Cylinder, front, new Vector3(s * 1.15f, 1.5f, d / 2f + 0.12f), new Vector3(0.34f, 1.5f, 0.34f), Make.Shade(Rock, 1.2f), "Column", false), 0.1f);
        Box(front, 0, 2.65f, d / 2f + 0.06f, 1.4f, 0.3f, 0.1f, Make.Shade(Rock, 0.6f), "Name", false);
    }

    /// <summary>Hedges and broken walls that cut up the open ground.</summary>
    static void BuildWalls(Transform yard)
    {
        void Shrub(float x, float z, float w, float d)
        {
            Block(yard, x, z, w, d, 2.2f, Make.Vary(Hedge, 0.12f), "Hedge");
            float along = Mathf.Max(w, d);
            for (float t = -along / 2f + 0.6f; t < along / 2f; t += 1.5f)
                Box(yard, x + (w > d ? t : 0f), 2.05f + Random.Range(-0.1f, 0.15f), z + (w > d ? 0f : t), 1.25f, 0.7f, 1.25f, Make.Vary(Hedge, 0.2f), "Leaves", false, 0f).transform.localRotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 90f), Random.Range(-12f, 12f));
        }
        void Ruin(float x, float z, float w, float d, float h)
        {
            Block(yard, x, z, w, d, h, Make.Vary(Rock, 0.08f), "Ruin");
            bool alongX = w > d;
            Box(yard, x + (alongX ? w * 0.28f : 0f), h + 0.2f, z + (alongX ? 0f : d * 0.28f), alongX ? w * 0.42f : w, 0.42f, alongX ? d : d * 0.42f, Rock, "Rubble", false);
        }
        Shrub(-12.6f, 13.6f, 6.4f, 1f);
        Shrub(-15.4f, 8f, 1f, 5.4f);
        Shrub(-10.4f, 8.2f, 4.2f, 1f);
        Shrub(-5f, 11.4f, 1f, 5.6f);
        Shrub(15.2f, 5.2f, 3.6f, 1f);
        Shrub(10.6f, 3.4f, 1f, 6f);
        Shrub(7f, 10.4f, 1f, 5f);

        Ruin(-10.6f, -3.6f, 0.8f, 6.4f, 2.4f);
        Ruin(-15.4f, -4.4f, 3f, 0.8f, 2.3f);
        Ruin(-5.2f, -10.6f, 6.4f, 0.8f, 2.3f);
        Ruin(4.2f, -11.6f, 0.8f, 5.6f, 2.4f);
        Ruin(11.8f, -4.6f, 6f, 0.8f, 2.3f);
        Ruin(-13.4f, 2.8f, 4.4f, 0.8f, 2.3f);
        Ruin(-1.4f, 15.2f, 3.6f, 0.8f, 2.3f);
    }

    /// <summary>Two plots of headstones: just high enough to hide behind when sneaking.</summary>
    static void BuildGraves(Transform yard)
    {
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 4; i++) Grave(yard, 7.8f + i * 2.8f, -8f - row * 3.6f);
        for (int i = 0; i < 4; i++) Grave(yard, -16f + i * 2.7f, -7.4f);
        Grave(yard, 0.6f, 10f);
        Grave(yard, -8.6f, 16.6f);
        Grave(yard, 17f, 8.8f);
    }

    static void Grave(Transform yard, float x, float z)
    {
        var grave = new GameObject("Grave").transform;
        grave.SetParent(yard, false);
        grave.localPosition = new Vector3(x + Random.Range(-0.15f, 0.15f), 0, z);
        var stone = Make.Vary(new Color(0.42f, 0.43f, 0.46f), 0.15f);
        var slab = new GameObject("Slab").transform;
        slab.SetParent(grave, false);
        slab.localRotation = Quaternion.Euler(Random.Range(-7f, 7f), Random.Range(-8f, 8f), Random.Range(-5f, 5f));
        Box(slab, 0, 0.6f, 0, 1f, 1.2f, 0.26f, stone, "Headstone");
        if (Random.value < 0.6f)
        {
            var top = Make.Look(Make.Prim(PrimitiveType.Cylinder, slab, new Vector3(0, 1.2f, 0), new Vector3(1f, 0.13f, 1f), stone, "Arch", false), 0.1f);
            top.transform.localRotation = Quaternion.Euler(90, 0, 0);
        }
        else
        {
            Box(slab, 0, 1.55f, 0, 0.16f, 0.8f, 0.16f, stone, "Cross", false);
            Box(slab, 0, 1.65f, 0, 0.55f, 0.16f, 0.16f, stone, "Cross", false);
        }
        Make.NoShadow(Box(grave, 0, 0.05f, 1.05f, 0.95f, 0.12f, 1.7f, Make.Vary(new Color(0.15f, 0.11f, 0.08f), 0.2f), "Mound", false));
    }

    static void BuildTrees(Transform yard)
    {
        var spots = new[] { new Vector2(9.6f, 16.4f), new Vector2(-9f, 4.6f), new Vector2(16.8f, 0.6f), new Vector2(1f, -16.6f), new Vector2(-7.4f, -15.8f), new Vector2(-17f, 0.2f), new Vector2(8.4f, -1.4f) };
        foreach (var s in spots)
        {
            float h = Random.Range(2.2f, 3.2f);
            Make.Prim(PrimitiveType.Cylinder, yard, new Vector3(s.x, h, s.y), new Vector3(0.5f, h, 0.5f), Bark, "Trunk");
            for (int i = 0; i < 6; i++) // bare, clawing branches
            {
                var rot = Quaternion.Euler(Random.Range(30f, 70f), i * 60f + Random.Range(-25f, 25f), 0);
                float len = Random.Range(0.7f, 1.5f);
                var from = new Vector3(s.x, h * Random.Range(1.25f, 1.95f), s.y);
                Make.Prim(PrimitiveType.Cylinder, yard, from + rot * Vector3.up * len, new Vector3(0.13f, len, 0.13f), Bark, "Branch", false).transform.localRotation = rot;
                var tip = from + rot * Vector3.up * len * 1.9f;
                var bend = Quaternion.Euler(Random.Range(0f, 40f), i * 60f + Random.Range(-60f, 60f), 0);
                Make.Prim(PrimitiveType.Cylinder, yard, tip + bend * Vector3.up * len * 0.4f, new Vector3(0.07f, len * 0.45f, 0.07f), Bark, "Twig", false).transform.localRotation = bend;
            }
        }
    }

    /// <summary>Few and far between: landmarks to steer by, with plenty of dark in the gaps.</summary>
    static void BuildLanterns(Transform yard)
    {
        var spots = new[] { new Vector2(2.6f, -7f), new Vector2(-8.6f, 11.2f), new Vector2(14f, 8.8f), new Vector2(-13.6f, -9.2f), new Vector2(16.6f, -6.4f) };
        for (int i = 0; i < spots.Length; i++)
        {
            var glow = i % 2 == 0 ? Flame : new Color(0.55f, 1f, 0.72f); // some burn a sickly green
            var p = new Vector3(spots[i].x, 0, spots[i].y);
            Make.Look(Make.Prim(PrimitiveType.Cylinder, yard, p + Vector3.up * 1.2f, new Vector3(0.12f, 1.2f, 0.12f), Iron, "Pole"), 0.5f, 0.5f);
            Box(yard, p.x, 2.42f, p.z, 0.42f, 0.06f, 0.42f, Iron, "Tray", false, 0.5f);
            Box(yard, p.x, 2.95f, p.z, 0.46f, 0.1f, 0.46f, Iron, "Lid", false, 0.5f);
            var bulb = Make.Glow(PrimitiveType.Sphere, yard, p + Vector3.up * 2.66f, new Vector3(0.24f, 0.34f, 0.24f), glow, "Flame");
            var halo = Make.Glow(PrimitiveType.Sphere, yard, p + Vector3.up * 2.66f, Vector3.one * 1.1f, UI.Alpha(glow, 0.12f), "Halo");
            var lamp = Make.Lamp(yard, p + Vector3.up * 2.7f, glow, 9.5f, 1.35f);
            if (i != 3) { lamp.gameObject.AddComponent<Gutter>(); continue; }
            var flicker = lamp.gameObject.AddComponent<Flicker>();
            flicker.Lamp = lamp;
            flicker.Glows = new[] { bulb, halo };
        }
    }

    // ---------------------------------------------------------------- map of open ground

    const float Cell = 0.75f, Clearance = 0.55f;
    const int N = 51; // cells per side
    const float Far = 1e6f;
    public const int Cells = N * N;

    readonly bool[] open = new bool[Cells];
    readonly List<int> openCells = new List<int>();
    readonly Queue<int> frontier = new Queue<int>();
    readonly bool[] queued = new bool[Cells];

    static Vector3 Centre(int cell) => new Vector3((cell % N - (N - 1) / 2f) * Cell, 0, (cell / N - (N - 1) / 2f) * Cell);

    static int CellAt(Vector3 p) =>
        Mathf.Clamp(Mathf.RoundToInt(p.x / Cell + (N - 1) / 2f), 0, N - 1) + N * Mathf.Clamp(Mathf.RoundToInt(p.z / Cell + (N - 1) / 2f), 0, N - 1);

    void BuildMap()
    {
        Physics.SyncTransforms();
        for (int c = 0; c < Cells; c++)
        {
            var p = Centre(c);
            open[c] = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) < Half - Clearance;
            if (!open[c]) continue;
            foreach (var col in Physics.OverlapCapsule(p + Vector3.up * (Clearance + 0.1f), p + Vector3.up * 1.6f, Clearance))
                if (col.transform.IsChildOf(transform)) { open[c] = false; break; } // the last round's walls may still be here
        }

        // Only count ground that connects to the front door.
        var reach = new float[Cells];
        Measure(new Vector3(0, 0, 0), reach);
        openCells.Clear();
        for (int c = 0; c < Cells; c++)
        {
            open[c] &= reach[c] < Far;
            if (open[c]) openCells.Add(c);
        }
    }

    public Vector3 RandomSpot() => Centre(openCells[Random.Range(0, openCells.Count)]);

    /// <summary>`count` open spots, spread out over the whole yard.</summary>
    public List<Vector3> Scatter(int count)
    {
        var spots = new List<Vector3>();
        for (int i = 0; i < count; i++)
        {
            Vector3 best = RandomSpot();
            float bestGap = -1f;
            for (int k = 0; k < 24; k++) // best of a few tries: far from the others
            {
                var p = RandomSpot();
                float gap = Half;
                foreach (var s in spots) gap = Mathf.Min(gap, (s - p).magnitude);
                if (gap > bestGap) { bestGap = gap; best = p; }
            }
            spots.Add(best);
        }
        return spots;
    }

    /// <summary>The open cell nearest to a point, which may be right up against a wall.</summary>
    int Nearest(Vector3 p)
    {
        int c = CellAt(p);
        if (open[c]) return c;
        int cx = c % N, cz = c / N, best = c;
        float bestD = float.MaxValue;
        for (int z = Mathf.Max(0, cz - 3); z <= Mathf.Min(N - 1, cz + 3); z++)
            for (int x = Mathf.Max(0, cx - 3); x <= Mathf.Min(N - 1, cx + 3); x++)
            {
                if (!open[z * N + x]) continue;
                float d = (Centre(z * N + x) - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = z * N + x; }
            }
        return best;
    }

    /// <summary>
    /// Walking distance in metres from a point to every cell. `extra` (optional) adds a cost to cells to be avoided.
    /// </summary>
    public void Measure(Vector3 from, float[] dist, float[] extra = null)
    {
        for (int i = 0; i < Cells; i++) dist[i] = Far;
        int start = Nearest(from);
        dist[start] = 0f;
        frontier.Clear();
        frontier.Enqueue(start);
        while (frontier.Count > 0)
        {
            int c = frontier.Dequeue();
            queued[c] = false;
            int cx = c % N, cz = c / N;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if ((dx == 0 && dz == 0) || x < 0 || z < 0 || x >= N || z >= N) continue;
                    int n = z * N + x;
                    if (!open[n]) continue;
                    if (dx != 0 && dz != 0 && (!open[cz * N + x] || !open[z * N + cx])) continue; // don't cut corners
                    float d = dist[c] + (dx != 0 && dz != 0 ? 1.4142f : 1f) * Cell + (extra != null ? extra[n] : 0f);
                    if (d >= dist[n] - 0.0001f) continue;
                    dist[n] = d;
                    if (!queued[n]) { queued[n] = true; frontier.Enqueue(n); }
                }
        }
    }

    public float At(float[] dist, Vector3 p) => dist[Nearest(p)];

    /// <summary>
    /// Follow a distance map downhill from `from` toward where it was measured from. Returns a point a few
    /// steps along that can be walked to in a straight line. `visit` (optional) sees every cell on the way.
    /// Pass the same `extra` costs the map was measured with, so the straight line avoids those cells too.
    /// </summary>
    public Vector3 Downhill(float[] dist, Vector3 from, System.Action<int> visit = null, float[] extra = null)
    {
        int c = Nearest(from);
        var target = Centre(c);
        bool straight = true;
        for (int steps = 0; steps < 200 && dist[c] > 0f; steps++)
        {
            int best = c, cx = c % N, cz = c / N;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if (x < 0 || z < 0 || x >= N || z >= N) continue;
                    if (dx != 0 && dz != 0 && (!open[cz * N + x] || !open[z * N + cx])) continue;
                    if (open[z * N + x] && dist[z * N + x] < dist[best]) best = z * N + x;
                }
            if (best == c) break;
            c = best;
            visit?.Invoke(c);
            if (straight && steps < 10 && (steps == 0 || Clear(from, Centre(c), extra))) target = Centre(c);
            else straight = false;
            if (!straight && visit == null) break;
        }
        return target;
    }

    /// <summary>Can someone walk straight from a to b, without crossing any cell with an `extra` cost?</summary>
    public bool Clear(Vector3 a, Vector3 b, float[] extra = null)
    {
        var d = b - a; d.y = 0f;
        int steps = Mathf.CeilToInt(d.magnitude / 0.3f);
        for (int i = 1; i <= steps; i++)
        {
            int c = CellAt(a + d * i / steps);
            if (!open[c] || (extra != null && extra[c] > 0f)) return false;
        }
        return true;
    }

    /// <summary>Make the cells around a point costlier to walk through (see Measure).</summary>
    public void AddCost(float[] extra, Vector3 at, float radius, float cost)
    {
        foreach (int c in openCells)
        {
            var d = Centre(c) - at; d.y = 0f;
            if (d.sqrMagnitude < radius * radius) extra[c] += cost;
        }
    }

    /// <summary>A gap you have to pass through: walls close by on two opposite sides.</summary>
    public bool Narrow(Vector3 p)
    {
        bool Shut(float x, float z) => !open[CellAt(p + new Vector3(x, 0, z) * 1.7f)];
        return (Shut(1, 0) && Shut(-1, 0)) || (Shut(0, 1) && Shut(0, -1));
    }

    /// <summary>Nothing solid between two points (people don't count).</summary>
    public static bool Sight(Vector3 a, Vector3 b)
    {
        var d = b - a;
        return !Physics.Raycast(a, d, out var hit, d.magnitude) || hit.collider is CharacterController;
    }
}

/// <summary>A candle flame's restless light.</summary>
public class Gutter : MonoBehaviour
{
    Light lamp;
    float full, seed;

    void Start() { lamp = GetComponent<Light>(); full = lamp.intensity; seed = Random.value * 100f; }

    void Update() => lamp.intensity = full * (0.75f + 0.5f * Mathf.PerlinNoise(seed, Time.time * 5f));
}
