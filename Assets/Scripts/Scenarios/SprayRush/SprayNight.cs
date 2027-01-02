using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>
/// The colours of Spray Rush, where it's midnight and paint is the brightest light, and everything around the town: sky, mist and
/// what stands far off in it. Paint and what throws you are the same everywhere, but each site has a neon, a sky and a distance of its
/// own (Palette). VoxelView puts it up along with the town, so the online joiner's machine makes its own.
/// </summary>
public sealed class SprayNight
{
    /// <summary>Glowing paint, and what it looks like where it's thick. These match Spray.cginc.</summary>
    public static readonly Color[] Paint = { Make.Hex("#ff2a30"), Make.Hex("#1668ff") }, Hot = { Make.Hex("#ff9a5c"), Make.Hex("#6ff0ff") };
    /// <summary>Paint as thin bright lines and lettering.</summary>
    public static readonly Color[] Neon = { Make.Hex("#ff8f7d"), Make.Hex("#8fc4ff") };
    public static readonly Color Gold = Make.Hex("#ffe14a"), Violet = Make.Hex("#9a4dff"), Mist = Make.Hex("#8a70c8"), Pad = Make.Hex("#c8ff2a");
    /// <summary>What a site looks like. All as numbers in linear light, for Spray.cginc and the shaders that use it.</summary>
    public sealed class Palette
    {
        /// <summary>The neon along the edges, windows with the light on and with the curtain drawn, and lamps.</summary>
        public Vector4 Edge, Lit, Curtain, Lamp;
        /// <summary>What lies below: its colour, and what it sheds on the walls. Then what the sky and the air do.</summary>
        public Vector4 Floor, Glow, Low, High, Haze;
        /// <summary>From straight down to straight up, at -1, -0.03, 0.03, 0.12, 0.35 and 1.</summary>
        public Vector4[] Sky;
        /// <summary>What stands in the distance.</summary>
        public Vector4 Far;
        /// <summary>Which way the moon is.</summary>
        public Vector3 Moon;
        /// <summary>Water below instead of mist, and searchlights in the sky: 0 or 1.</summary>
        public float Water, Beams;
        /// <summary>The colour of the air, for what Unity lights itself.</summary>
        public Color Air;
    }

    static Vector4 Hex(string hex) => Make.Hex(hex).linear;
    static Vector4 Lin(float r, float g, float b) => new Vector4(r, g, b, 1f);
    static Vector4[] Hexes(params string[] all) => Array.ConvertAll(all, Hex);
    /// <summary>way: degrees round, 0 is along z. up: over the horizon.</summary>
    static Vector3 To(float way, float up) => Quaternion.Euler(-up, way, 0f) * Vector3.forward;

    static readonly Palette[] palettes =
    {
        new Palette // Rooftops: violet
        {
            Edge = Hex("#9a4dff"), Lit = Lin(0.3763f, 0.15f, 1f), Curtain = Lin(0.1022f, 0.0296f, 0.4342f), Lamp = Lin(0.3763f, 0.15f, 1f),
            Floor = Hex("#8a70c8"), Glow = Lin(0.42f, 0.12f, 1f), Low = Lin(0.066f, 0.032f, 0.17f), High = Lin(0.046f, 0.034f, 0.145f), Haze = Lin(0.05f, 0.022f, 0.125f),
            Sky = Hexes("#1a1036", "#3a1d6e", "#4b2480", "#2a1a5e", "#131238", "#0a0a22"), Far = Lin(0.0103f, 0.008f, 0.0369f), Moon = To(99f, 29f), Air = Make.Hex("#3f2a63"),
        },
        new Palette // Yard: amber
        {
            Edge = Hex("#ff9d1e"), Lit = Hex("#ffc46a"), Curtain = Hex("#a8641e"), Lamp = Hex("#ffb02a"),
            Floor = Hex("#6a68b8"), Glow = Lin(0.3f, 0.18f, 0.85f), Low = Lin(0.056f, 0.036f, 0.15f), High = Lin(0.046f, 0.036f, 0.14f), Haze = Lin(0.04f, 0.026f, 0.11f),
            Sky = Hexes("#141236", "#2c2468", "#4a2f7c", "#231c58", "#101236", "#080a20"), Far = Hex("#1b1838"), Moon = To(118f, 22f), Air = Make.Hex("#372c60"),
        },
        new Palette // Docks: green
        {
            Edge = Hex("#19ffb0"), Lit = Hex("#8affd8"), Curtain = Hex("#1f8a70"), Lamp = Hex("#8affd8"),
            Floor = Hex("#0a1c2c"), Glow = Lin(0.05f, 0.35f, 0.5f), Low = Lin(0.022f, 0.052f, 0.115f), High = Lin(0.028f, 0.046f, 0.12f), Haze = Lin(0.01f, 0.05f, 0.075f),
            Sky = Hexes("#06141e", "#0e3f50", "#12586a", "#0c2f48", "#081a34", "#050c1e"), Far = Hex("#0d2434"), Moon = To(62f, 20f), Water = 1f, Air = Make.Hex("#1a4150"),
        },
        new Palette // Funfair: pink
        {
            Edge = Hex("#ff4fe0"), Lit = Hex("#ffd84a"), Curtain = Hex("#a0701c"), Lamp = Hex("#ffd84a"),
            Floor = Hex("#8a4ab0"), Glow = Lin(0.7f, 0.1f, 0.85f), Low = Lin(0.08f, 0.026f, 0.15f), High = Lin(0.056f, 0.032f, 0.14f), Haze = Lin(0.075f, 0.018f, 0.11f),
            Sky = Hexes("#200c38", "#5a1a72", "#7a2488", "#3a1462", "#180e3a", "#0a0820"), Far = Hex("#24103c"), Moon = To(150f, 26f), Beams = 1f, Air = Make.Hex("#4d2560"),
        },
        new Palette // Factory: acid
        {
            Edge = Hex("#8cff3a"), Lit = Hex("#d4ff8a"), Curtain = Hex("#5c8a2a"), Lamp = Hex("#d8ffb0"),
            Floor = Hex("#4a7a60"), Glow = Lin(0.2f, 0.6f, 0.3f), Low = Lin(0.036f, 0.056f, 0.09f), High = Lin(0.034f, 0.046f, 0.105f), Haze = Lin(0.022f, 0.055f, 0.036f),
            Sky = Hexes("#0c1c18", "#1f4a38", "#2f6444", "#16382f", "#0c1c28", "#070c18"), Far = Hex("#122420"), Moon = To(75f, 24f), Air = Make.Hex("#28423a"),
        },
    };

    public static Palette Of(SpraySite site) => palettes[(int)site];

    readonly List<Object> made = new List<Object>(); // Unity won't clean these up by itself

    static readonly int size = Shader.PropertyToID("_SpraySize"), moon = Shader.PropertyToID("_SprayMoon"), noise = Shader.PropertyToID("_SprayNoise"), sky = Shader.PropertyToID("_SpraySky"),
        edge = Shader.PropertyToID("_SprayEdge"), lit = Shader.PropertyToID("_SprayLit"), curtain = Shader.PropertyToID("_SprayCurtain"), lamp = Shader.PropertyToID("_SprayLamp"),
        floor = Shader.PropertyToID("_SprayFloor"), glow = Shader.PropertyToID("_SprayGlow"), low = Shader.PropertyToID("_SprayLow"), high = Shader.PropertyToID("_SprayHigh"),
        haze = Shader.PropertyToID("_SprayHaze"), far = Shader.PropertyToID("_SprayFar"), site_ = Shader.PropertyToID("_SpraySite");

    /// <summary>A new material of one of the shaders in Resources/SprayRush. Whoever asks destroys it.</summary>
    public static Material Look(string shader, SpraySite site)
    {
        var s = Resources.Load<Shader>("SprayRush/" + shader);
        if (s == null) { Debug.LogError("Missing shader: Resources/SprayRush/" + shader); s = Make.LitBase.shader; }
        var m = new Material(s) { name = shader };
        var p = Of(site);
        m.SetVector(size, new Vector4(SprayMap.Size, SprayMap.Size, SprayMap.Tall, 1f));
        m.SetVector(moon, p.Moon);
        m.SetTexture(noise, Looks.Grain);
        m.SetVectorArray(sky, p.Sky);
        m.SetVector(edge, p.Edge); m.SetVector(lit, p.Lit); m.SetVector(curtain, p.Curtain); m.SetVector(lamp, p.Lamp);
        m.SetVector(floor, p.Floor); m.SetVector(glow, p.Glow); m.SetVector(low, p.Low); m.SetVector(high, p.High);
        m.SetVector(haze, p.Haze); m.SetVector(far, p.Far); m.SetVector(site_, new Vector4(p.Water, p.Beams, 0f, 0f));
        return m;
    }

    // What a point of the land is, in its colour. Red: what it's made of, green: a number of its own.
    static Color Misty(float own) => new Color(1f, own, 0f);
    static Color Built(float own) => new Color(0f, own, 0f);
    static readonly Color Plain = new Color(0f, 0f, 1f), Lamplit = new Color(0f, 1f, 1f); // no windows, and shining

    /// <summary>Puts it all up around the town. Returns the material of what the paint shines on.</summary>
    public Material Show(Transform parent, VoxelGrid grid, SpraySite site)
    {
        var random = new System.Random(4); // the same on both machines
        float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
        var middle = new Vector3(grid.W * 0.5f, 0f, grid.D * 0.5f);

        var sky = new Shape();
        sky.Ball(middle, Vector3.one * 1000f, 24, 12, default);
        Put(parent, "Sky", sky, Look("Sky", site));

        var land = new Shape();
        land.Box(middle + Vector3.down * 0.5f, new Vector3(1700f, 1f, 1700f), Misty(0f));
        for (int i = 0; i < 70 && Of(site).Water == 0f; i++) // billows, lower close in to stay under the net
        {
            float a = i * 2.399963f, d = 6f + 200f * Mathf.Sqrt((i + 0.5f) / 70f), s = Range(4f, 8f) + d * 0.16f;
            land.Ball(middle + new Vector3(Mathf.Cos(a) * d, -0.7f, Mathf.Sin(a) * d), new Vector3(s, 1.1f + Mathf.Max(0f, d - 46f) * 0.04f, s * Range(0.7f, 1f)), 28, 14, Misty(Range(0f, 1f)));
        }
        void Tower(Vector3 at, float w, float h, float d, Color c) => land.Box(at + Vector3.up * (h * 0.5f - 1f), new Vector3(w, h, d), c);

        int n = site == SpraySite.Docks ? 20 : site == SpraySite.Funfair ? 26 : site == SpraySite.Factory ? 28 : 34;
        for (int i = 0; i < n; i++)
        {
            float a = (i + Range(-0.35f, 0.35f)) * 2f * Mathf.PI / n, d = Range(75f, 170f);
            var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            var at = middle + way * d;
            if (site == SpraySite.Docks && i % 5 == 2) { Crane(land, at, Quaternion.LookRotation(-way)); continue; }
            if (site == SpraySite.Docks) { Tower(at, Range(14f, 30f), Range(6f, 15f), Range(10f, 20f), Built(Range(0f, 1f))); continue; }
            if (site == SpraySite.Funfair && i % 2 == 1) { float s = Range(18f, 40f); land.Ball(at * 1.1f + Vector3.down * 2f, new Vector3(s, s * Range(0.25f, 0.5f), s), 32, 14, Plain); continue; } // a hill
            if (site == SpraySite.Funfair) { Tower(at, Range(6f, 10f), Range(7f, 17f), Range(6f, 10f), Built(Range(0f, 1f))); continue; }
            if (site == SpraySite.Factory && i % 3 == 0) { Stack(land, at, Range(34f, 60f)); continue; }
            if (site == SpraySite.Factory) { Tower(at, Range(12f, 26f), Range(9f, 21f), Range(10f, 20f), Built(Range(0f, 1f))); continue; }
            if (site == SpraySite.Yard && Mathf.Min(Mathf.Abs(at.x - TrackX), Mathf.Abs(at.x - (SprayMap.Size - TrackX))) < 16f) continue; // not on the line
            float h = Range(10f, 46f), w = Range(8f, 16f);
            var c = Built(Range(0f, 1f));
            Tower(at, w, h, w, c);
            if (i % 2 == 0) land.Box(at + Vector3.up * (h + 1f), new Vector3(w * 0.55f, 4f, w * 0.55f), c);
        }
        if (site == SpraySite.Yard) foreach (float x in new[] { TrackX, SprayMap.Size - TrackX }) foreach (int side in new[] { -1, 1 }) Line(land, x, side);

        var material = Look("Yonder", site);
        Put(parent, "Yonder", land, material);
        return material;
    }

    const float TrackX = 12.5f;

    /// <summary>The railway goes on over its arches, into a tunnel. The trains wait in there (see SpraySites.cs).</summary>
    static void Line(Shape land, float x, int side)
    {
        const float half = SprayMap.Size * 0.5f, from = half + 14f, mouth = half + 34f, deep = 40f, wall = 3f;
        void Box(float dx, float y, float at, float w, float h, float d, Color c) => land.Box(new Vector3(x + dx, y, half + side * at), new Vector3(w, h, d), c);
        Box(0f, 5f, (from + mouth) * 0.5f, 5f, 2f, mouth - from, Plain);
        for (float at = from + 3f; at < mouth; at += 6f) Box(0f, 1.5f, at, 3f, 5f, 2f, Plain);
        foreach (int s in new[] { -1, 1 }) Box(s * (2.5f + wall * 0.5f), 7f, mouth + deep * 0.5f, wall, 18f, deep, Plain);
        Box(0f, 2f, mouth + deep * 0.5f, 5f, 8f, deep, Plain); Box(0f, 13.5f, mouth + deep * 0.5f, 5f, 5f, deep, Plain); Box(0f, 8f, mouth + deep, 5f, 6f, 1f, Plain);
        land.Ball(new Vector3(x, 0f, half + side * (mouth + deep * 0.5f + 3f)), new Vector3(24f, 21f, deep * 0.5f), 28, 14, Plain); // the hill it goes into
        foreach (int s in new[] { -1, 1 }) Box(s * 3.4f, 11.6f, mouth - 0.3f, 0.5f, 0.5f, 0.5f, Lamplit);
    }

    /// <summary>A harbour crane like the ones over the town, far away.</summary>
    static void Crane(Shape land, Vector3 at, Quaternion turn)
    {
        void Box(float x, float y, float z, float w, float h, float d, Color c) => land.Box(at + turn * new Vector3(x, y, z), new Vector3(w, h, d), c, turn);
        foreach (int x in new[] { -5, 5 }) foreach (int z in new[] { -6, 6 }) Box(x, 16f, z, 1.4f, 34f, 1.4f, Plain);
        Box(0f, 34f, 12f, 3f, 2.4f, 54f, Plain);
        Box(0f, 42f, 0f, 2f, 16f, 2f, Plain);
        Box(0f, 50.5f, 0f, 1f, 1f, 1f, Lamplit); Box(0f, 35.8f, 38.5f, 1f, 1f, 1f, Lamplit);
    }

    /// <summary>A smoking chimney.</summary>
    static void Stack(Shape land, Vector3 at, float h)
    {
        land.Box(at + Vector3.up * (h * 0.25f - 1f), new Vector3(6f, h * 0.5f, 6f), Plain);
        land.Box(at + Vector3.up * (h * 0.5f), new Vector3(4.4f, h, 4.4f), Plain);
        land.Box(at + Vector3.up * (h - 0.3f), new Vector3(5.2f, 0.8f, 5.2f), Lamplit);
        for (int k = 0; k < 7; k++)
        {
            float s = 2.6f + k * 1.3f;
            land.Ball(at + new Vector3(k * 4.4f, h + 2.5f + k * 1.7f, k * 1.2f), new Vector3(s * 1.3f, s, s), 18, 10, new Color(0.5f, k / 7f, 0f));
        }
    }

    public void Drop()
    {
        foreach (var o in made) Object.Destroy(o);
        made.Clear();
    }

    void Put(Transform parent, string name, Shape shape, Material material)
    {
        var mesh = shape.Done("Spray " + name); // not a primitive's name, or the Mirror would send it
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        made.Add(mesh); made.Add(material); made.Add(go);
    }

    /// <summary>Boxes and balls gathered into one mesh.</summary>
    sealed class Shape
    {
        readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> corners = new List<int>();

        void Point(Vector3 p, Vector3 n, Color c) { at.Add(p); normals.Add(n); colors.Add(c); }

        public void Box(Vector3 middle, Vector3 size, Color c) => Box(middle, size, c, Quaternion.identity);

        public void Box(Vector3 middle, Vector3 size, Color c, Quaternion turn)
        {
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = Vector3.zero, a = Vector3.zero;
                n[f / 2] = f % 2 == 0 ? 1f : -1f; a[(f / 2 + 1) % 3] = 1f;
                var b = Vector3.Cross(n, a);
                int first = at.Count;
                for (int k = 0; k < 4; k++) Point(middle + turn * Vector3.Scale(n + a * (k == 0 || k == 3 ? -1f : 1f) + b * (k < 2 ? -1f : 1f), size * 0.5f), turn * n, c);
                corners.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
        }

        public void Ball(Vector3 middle, Vector3 radius, int round, int high, Color c)
        {
            int first = at.Count;
            for (int y = 0; y <= high; y++)
                for (int x = 0; x <= round; x++)
                {
                    float a = x * Mathf.PI * 2f / round, b = (y / (float)high - 0.5f) * Mathf.PI;
                    var way = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
                    Point(middle + Vector3.Scale(way, radius), new Vector3(way.x / radius.x, way.y / radius.y, way.z / radius.z).normalized, c);
                    if (y == high || x == round) continue;
                    int i = first + y * (round + 1) + x;
                    corners.AddRange(new[] { i, i + round + 1, i + 1, i + 1, i + round + 1, i + round + 2 });
                }
        }

        public Mesh Done(string name)
        {
            var m = new Mesh { name = name };
            if (at.Count > 65535) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(at); m.SetNormals(normals); m.SetColors(colors); m.SetTriangles(corners, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
