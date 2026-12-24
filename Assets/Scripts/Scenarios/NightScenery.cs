using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Everything there is to see in the graveyard of Until Sunrise that stands still: walls, headstones, trees, grass, ivy,
/// the woods outside, and a few bats. Grown from a seed around the tables in Graveyard, into a handful of big meshes.
/// Nothing here can be touched: Graveyard has the solid part. Online only the seed is sent, and the joiner grows the
/// same place, so use Range() here and never Unity's Random.
/// </summary>
public class NightScenery : MonoBehaviour
{
    public int Seed { get; private set; }

    static readonly Color Rock = new Color(0.52f, 0.53f, 0.57f), Iron = new Color(0.17f, 0.17f, 0.2f), Oak = new Color(0.42f, 0.28f, 0.18f), Bark = new Color(0.26f, 0.21f, 0.18f);
    static readonly Color HedgeGreen = new Color(0.17f, 0.27f, 0.14f), Marble = new Color(0.68f, 0.69f, 0.72f), Wax = new Color(0.85f, 0.8f, 0.68f), Flame = new Color(1f, 0.68f, 0.32f);

    System.Random random;
    readonly Dictionary<int, Sculpt> parts = new Dictionary<int, Sculpt>();
    readonly List<Object> made = new List<Object>(); // meshes and materials, which Unity won't clean up by itself
    readonly List<(Transform t, float size)> flames = new List<(Transform, float)>();
    readonly List<(Transform t, Transform left, Transform right)> bats = new List<(Transform, Transform, Transform)>();
    Material woods;
    Mesh card;

    float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
    float Either(float a) => Range(-a, a);
    bool Chance(float p) => random.NextDouble() < p;
    Color Vary(Color c, float amount) => Make.Shade(c, 1f + Either(amount));
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public void Grow(int seed)
    {
        Seed = seed;
        random = new System.Random(seed);
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        card = Instantiate(cube.GetComponent<MeshFilter>().sharedMesh);
        card.name = "Night card"; // not a primitive's name, or the Mirror would send it
        DestroyImmediate(cube);
        made.Add(card);

        Ground();
        foreach (var b in Graveyard.Chapel) Masonry(b, Make.Shade(Rock, 1.15f));
        foreach (var b in Graveyard.Ruins) Masonry(b, Vary(Rock, 0.08f));
        ChapelStonework();
        ChapelInside();
        for (int i = 0; i < Graveyard.Crypts.Length; i++) Crypt(Graveyard.Crypts[i], i == 0 ? 180f : 0f);
        foreach (var b in Graveyard.Hedges) Hedge(b);
        int n = 0;
        foreach (var g in Graveyard.Graves(seed)) Grave(g, n++);
        foreach (var t in Graveyard.Trees) Tree(t.x, t.y);
        foreach (var l in Graveyard.Lanterns) Lantern(l.x, l.y);
        for (int side = 0; side < 4; side++) Fence(Quaternion.Euler(0, side * 90f, 0));
        Grass();
        Leaves();
        Finish();
        Woods();
        for (int i = 0; i < 9; i++) Bat();
        random = null;
        Update(); // ready for its first frame
    }

    // ---------------------------------------------------------------- the meshes

    /// <summary>The mesh for things of one kind around a point. The yard is cut into 5 x 5 so what's out of sight isn't drawn.</summary>
    Sculpt In(Looks.Kind kind, float x, float z)
    {
        int cx = Mathf.Clamp(Mathf.FloorToInt((x + 21f) / 8.4f), 0, 4), cz = Mathf.Clamp(Mathf.FloorToInt((z + 21f) / 8.4f), 0, 4), key = (int)kind * 32 + cx * 5 + cz;
        if (!parts.TryGetValue(key, out var s)) parts[key] = s = new Sculpt(Seed + key);
        return s;
    }

    void Finish()
    {
        var materials = new Dictionary<int, Material>();
        foreach (var part in parts)
        {
            var kind = (Looks.Kind)(part.Key / 32);
            if (!materials.TryGetValue((int)kind, out var m))
            {
                materials[(int)kind] = m = Looks.New(kind, new Color(1f, 1f, 1f, 0f));
                if (kind == Looks.Kind.Hide) { m.SetFloat("_Glossiness", 0.45f); m.SetFloat("_Metallic", 0.35f); } // ironwork
                made.Add(m);
            }
            var go = Show(part.Value.Build("Night yard"), m);
            if (kind == Looks.Kind.Plants || kind == Looks.Kind.Earth) go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        parts.Clear();
    }

    GameObject Show(Mesh mesh, Material m)
    {
        if (mesh != card) made.Add(mesh);
        var go = new GameObject("Scenery");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    void OnDestroy() { foreach (var o in made) Destroy(o); }

    // ---------------------------------------------------------------- ground

    /// <summary>Metres to the nearest thing that stands on the ground.</summary>
    static float Gap(float x, float z)
    {
        float gap = Mathf.Max(0f, Graveyard.Half - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)));
        foreach (var set in new[] { Graveyard.Chapel, Graveyard.Ruins, Graveyard.Hedges, Graveyard.Crypts, Graveyard.Pews })
            foreach (var b in set) gap = Mathf.Min(gap, b.Gap(x, z));
        gap = Mathf.Min(gap, Graveyard.Altar.Gap(x, z));
        foreach (var t in Graveyard.Trees) gap = Mathf.Min(gap, Mathf.Max(0f, new Vector2(x - t.x, z - t.y).magnitude - 0.3f));
        return gap;
    }

    static float ToPath(float x, float z)
    {
        float gap = Mathf.Max(0f, Mathf.Max(Mathf.Abs(x) - 6f, Mathf.Abs(z) - 4.5f)); // the chapel's floor counts
        foreach (var p in Graveyard.Paths) gap = Mathf.Min(gap, p.Gap(x, z));
        return gap;
    }

    void Ground()
    {
        Color grass = new Color(0.2f, 0.25f, 0.16f), dirt = new Color(0.24f, 0.19f, 0.145f), gravel = new Color(0.3f, 0.3f, 0.31f);
        Color Tint(float x, float z)
        {
            var c = Color.Lerp(gravel, Color.Lerp(dirt, grass, Mathf.Clamp01(ToPath(x, z) * 0.7f - 0.25f)), Mathf.Clamp01(ToPath(x, z) * 1.6f));
            return Make.Shade(c, Mathf.Lerp(0.5f, 1.1f, Mathf.Clamp01(Gap(x, z) * 1.1f + 0.15f))); // dark where walls meet it
        }
        const float tile = 8.4f;
        for (int i = 0; i < 5; i++)
            for (int j = 0; j < 5; j++)
            {
                float x = -21f + i * tile, z = -21f + j * tile;
                In(Looks.Kind.Earth, x + 4f, z + 4f).Sheet(x, z, tile, tile, 16, 16, (a, b) => 0f, Tint);
            }
        for (int side = 0; side < 4; side++) // the woods' floor, outside the fence
        {
            var turn = Quaternion.Euler(0, side * 90f, 0);
            Vector3 a = turn * V(-60f, 0, 60f), b = turn * V(60f, 0, 60f), c = turn * V(21f, 0, 21f), d = turn * V(-21f, 0, 21f), at = turn * V(0, 0, 20f);
            In(Looks.Kind.Earth, at.x, at.z).Face(a, b, c, d, Vector3.up, new Color(0.11f, 0.12f, 0.1f));
        }

        // Flagstones: worn flat, cracked and half of them missing. Lower than anything lying on the ground.
        void Flags(Graveyard.Block area, float size, float missing, Color stone)
        {
            for (float x = area.X - area.W / 2f + size / 2f; x < area.X + area.W / 2f; x += size)
                for (float z = area.Z - area.D / 2f + size / 2f; z < area.Z + area.D / 2f; z += size)
                {
                    if (Chance(missing) || Gap(x, z) < 0.05f) continue;
                    float w = size * Range(0.8f, 0.97f), d = size * Range(0.8f, 0.97f), top = Range(0.004f, 0.013f);
                    In(Looks.Kind.Stone, x, z).Box(V(x + Either(0.02f), top - 0.02f, z + Either(0.02f)), V(w, 0.04f, d), Vary(stone, 0.2f), Quaternion.Euler(Either(0.35f), Either(5f), Either(0.35f)), 0.96f);
                }
        }
        foreach (var p in Graveyard.Paths) Flags(p, 0.72f, 0.3f, Make.Shade(Rock, 0.85f));
        Flags(new Graveyard.Block(0, 0, 11.7f, 8.7f, 0), 0.9f, 0.14f, Make.Shade(Rock, 0.95f));
    }

    void Grass()
    {
        for (int i = 0; i < 7500; i++)
        {
            float x = Either(18.9f), z = Either(18.9f), gap = Gap(x, z), path = ToPath(x, z);
            if (gap < 0.05f || path < Range(0f, 0.35f) || !Chance(Mathf.Lerp(1f, 0.42f, gap * 0.9f))) continue;
            float tall = Mathf.Lerp(0.42f, 0.17f, Mathf.Clamp01(gap * 1.6f)) * Range(0.6f, 1.25f); // long against the walls, short where traps lie
            var green = Vary(Color.Lerp(new Color(0.3f, 0.38f, 0.18f), new Color(0.5f, 0.43f, 0.25f), Range(0f, 0.8f)), 0.25f);
            var s = In(Looks.Kind.Plants, x, z);
            int blades = random.Next(3, 7);
            for (int k = 0; k < blades; k++)
            {
                var root = V(x + Either(0.07f), 0, z + Either(0.07f));
                float a = Range(0f, 6.283f);
                var across = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                s.Leaf(root, root + V(Either(0.45f), 1f, Either(0.45f)) * tall, across * Range(0.014f, 0.03f), (Vector3.up * 1.4f + Vector3.Cross(across, Vector3.up)).normalized, green, tall * 2.6f, 0.4f);
            }
        }
    }

    /// <summary>Dead leaves blown against everything.</summary>
    void Leaves()
    {
        for (int i = 0; i < 1500; i++)
        {
            float x = Either(18.8f), z = Either(18.8f), gap = Gap(x, z);
            if (gap < 0.02f || !Chance(Mathf.Lerp(0.95f, 0.3f, gap))) continue;
            Leaf(V(x, Range(0.012f, 0.03f), z), (Vector3.up + V(Either(0.5f), 0, Either(0.5f))).normalized, Range(0.05f, 0.1f), Vary(Color.Lerp(new Color(0.3f, 0.17f, 0.08f), new Color(0.2f, 0.15f, 0.09f), Range(0f, 1f)), 0.3f));
        }
    }

    void Leaf(Vector3 at, Vector3 normal, float size, Color c, float sway = 0f)
    {
        var way = Vector3.Cross(normal, V(Either(1f), Either(1f), Either(1f))).normalized;
        In(Looks.Kind.Plants, at.x, at.z).Leaf(at - way * size * 0.5f, at + way * size * 0.5f, Vector3.Cross(way, normal) * size * 0.75f, normal, c, sway, 0.5f, 0.8f);
    }

    // ---------------------------------------------------------------- masonry

    const float Course = 0.42f; // as tall as a stone in the Blocks look

    /// <summary>A wall with a broken top and what fell off it lying at its foot.</summary>
    void Masonry(Graveyard.Block b, Color c)
    {
        float length = Mathf.Max(b.W, b.D);
        int n = Mathf.Max(1, Mathf.RoundToInt(length / Course));
        float step = length / n, rise = Range(0f, 0.3f);
        Vector3 Along(float t, float y, float off = 0f) => b.AlongX ? V(b.X + t, y, b.Z + off) : V(b.X + off, y, b.Z + t);
        for (int i = 0; i < n; i++)
        {
            if (Chance(0.6f)) rise = Mathf.Clamp(rise + Either(0.32f), -0.08f, 0.6f);
            float h = b.H + rise;
            var at = Along(-length / 2f + (i + 0.5f) * step, h / 2f);
            In(Looks.Kind.Blocks, at.x, at.z).Box(at, b.AlongX ? V(step, h, b.D) : V(b.W, h, step), c);
        }
        float side = Mathf.Min(b.W, b.D) / 2f;
        for (int i = 0; i < length * 1.3f; i++)
        {
            float size = Range(0.09f, 0.24f), off = side + size * Range(0.1f, 0.7f);
            var at = Along(Either(length / 2f), size * 0.25f, Chance(0.5f) ? off : -off);
            In(Looks.Kind.Stone, at.x, at.z).Box(at, V(size * Range(1f, 1.7f), size * 0.8f, size), Vary(c, 0.2f), Quaternion.Euler(Either(20f), Range(0f, 90f), Either(20f)), Range(0.75f, 1f));
        }
        for (int i = 0; i < length * 0.55f; i++) // ivy
            if (Chance(0.6f)) { int s = Chance(0.5f) ? 1 : -1; Ivy(Along(Either(length / 2f - 0.2f), 0f, side * s), b.AlongX ? V(0, 0, s) : V(s, 0, 0), b.H * Range(0.45f, 1f)); }
    }

    /// <summary>A vine that wanders up a wall. `outward`: away from the wall.</summary>
    void Ivy(Vector3 foot, Vector3 outward, float height)
    {
        var across = Vector3.Cross(Vector3.up, outward);
        var path = new List<Vector3> { foot + outward * 0.01f };
        float way = 0f;
        for (float y = 0f; y < height; y += 0.2f)
        {
            way = Mathf.Clamp(way + Either(0.11f), -0.14f, 0.14f);
            path.Add(path[path.Count - 1] + V(0, 0.2f, 0) + across * way);
        }
        var thick = new float[path.Count];
        for (int i = 0; i < thick.Length; i++) thick[i] = Mathf.Lerp(0.02f, 0.004f, i / (thick.Length - 1f));
        In(Looks.Kind.Wood, foot.x, foot.z).Tube(path.ToArray(), thick, Bark, 4);
        var green = Vary(new Color(0.16f, 0.27f, 0.12f), 0.3f);
        for (int i = 1; i < path.Count; i++)
            for (int k = 0; k < 6; k++)
            {
                var at = path[i] + across * Either(0.2f) + Vector3.up * Either(0.13f) + outward * Range(0.02f, 0.07f);
                Leaf(at, (outward + V(Either(0.5f), Range(0f, 0.6f), Either(0.5f))).normalized, Range(0.08f, 0.15f), Vary(green, 0.35f), 0.12f);
            }
    }

    /// <summary>Half the width of a pointed arch `y` above where it springs from the wall. Below 0: past the top.</summary>
    static float Arch(float half, float y)
    {
        if (y <= 0f) return half;
        float d = 4f * half * half - y * y;
        return d <= 0f ? -1f : Mathf.Sqrt(d) - half;
    }

    /// <summary>A gable across X with a pointed opening in it, both from `low` up.</summary>
    void Gable(float x0, float x1, float z, float thick, float low, float peakX, float peak, float slope, float openX, float half, float openLow, float spring, Color c)
    {
        const float step = 0.21f;
        for (float x = x0 + step / 2f; x < x1; x += step)
        {
            float top = peak - Mathf.Abs(x - peakX) * slope + Either(0.1f) + (Mathf.RoundToInt(x * 3f) % 2 == 0 ? 0.12f : 0f), off = Mathf.Abs(x - openX);
            if (top < low + 0.05f) continue;
            var s = In(Looks.Kind.Blocks, x, z);
            if (off >= half) { s.Box(V(x, (low + top) / 2f, z), V(step + 0.004f, top - low, thick), c); continue; }
            float arch = spring + Mathf.Sqrt(Mathf.Max(0f, 4f * half * half - (off + half) * (off + half)));
            if (openLow > low) s.Box(V(x, (low + openLow) / 2f, z), V(step + 0.004f, openLow - low, thick), c);
            if (top > arch) s.Box(V(x, (arch + top) / 2f, z), V(step + 0.004f, top - arch, thick), c);
        }
        // A moulding round the opening, front and back.
        var stone = Make.Shade(Rock, 1.4f);
        for (int side = -1; side <= 1; side += 2)
            for (int k = -1; k <= 1; k += 2)
            {
                var path = new List<Vector3> { V(openX + k * half, openLow, z + side * thick * 0.5f) };
                for (float y = 0f; y < half * 1.732f; y += half * 0.18f) path.Add(V(openX + k * Arch(half, y), spring + y, z + side * thick * 0.5f));
                path.Add(V(openX, spring + half * 1.732f, z + side * thick * 0.5f));
                In(Looks.Kind.Stone, openX, z).Tube(path.ToArray(), Fill(path.Count, 0.075f), stone, 6);
            }
    }

    static float[] Fill(int n, float value)
    {
        var a = new float[n];
        for (int i = 0; i < n; i++) a[i] = value;
        return a;
    }

    void ChapelStonework()
    {
        var c = Make.Shade(Rock, 1.15f);
        // The east window, still standing: the moon shines through what's left of its tracery.
        const float wx = -2.75f, wz = 4.7f, half = 1.25f, low = 4.75f, spring = 5.75f;
        Gable(-6.5f, 1f, wz, 0.6f, 4f, wx, 9.3f, 1.36f, wx, half, low, spring, c);
        var s = In(Looks.Kind.Stone, wx, wz);
        var stone = Make.Shade(Rock, 1.4f);
        s.Tube(new[] { V(wx, low, wz), V(wx, spring + 0.45f, wz) }, new[] { 0.06f, 0.055f }, stone, 6);
        for (int k = -1; k <= 1; k += 2) // two lancets and a ring above them
        {
            float at = wx + k * half / 2f;
            if (k > 0) s.Tube(new[] { V(at, low, wz), V(at, low + 0.55f, wz) }, new[] { 0.035f, 0.02f }, stone, 5); // snapped off
            for (int j = -1; j <= 1; j += 2)
            {
                var path = new List<Vector3>();
                for (float y = 0f; y < half * 0.866f; y += half * 0.1f) path.Add(V(at + j * Arch(half / 2f, y), spring - 0.1f + y, wz));
                path.Add(V(at, spring - 0.1f + half * 0.866f, wz));
                s.Tube(path.ToArray(), Fill(path.Count, 0.05f), stone, 5);
            }
        }
        var ring = new List<Vector3>();
        for (int i = 0; i <= 14; i++) ring.Add(V(wx + Mathf.Cos(i * 0.4488f) * 0.36f, spring + 1.33f + Mathf.Sin(i * 0.4488f) * 0.36f, wz));
        s.Tube(ring.ToArray(), Fill(ring.Count, 0.05f), stone, 5);
        for (int i = 0; i < 4; i++) s.Tube(new[] { V(wx, spring + 1.33f, wz), V(wx, spring + 1.33f, wz) + Quaternion.Euler(0, 0, i * 90f + 45f) * V(0.36f, 0, 0) }, new[] { 0.028f, 0.028f }, stone, 4);

        // The front door's arch with a cross on top.
        Gable(-3.5f, 3.6f, -4.7f, 0.6f, 3.1f, 0f, 7.7f, 1.2f, 0f, 1.5f, 3.1f, 3.1f, c);
        var iron = In(Looks.Kind.Hide, 0, -4.7f);
        iron.Box(V(0, 8.4f, -4.7f), V(0.13f, 1.7f, 0.13f), Iron).Box(V(0, 8.65f, -4.7f), V(0.85f, 0.13f, 0.13f), Iron);
        iron.Tube(Circle(V(0, 8.65f, -4.7f), 0.25f), Fill(13, 0.025f), Iron, 5);
        for (int k = -1; k <= 1; k += 2)
        {
            Angel(V(k * 4.9f, k < 0 ? 3.6f : 4f, -4.7f), 180f, 0.95f);
            In(Looks.Kind.Blocks, k * 4.9f, -4.7f).Box(V(k * 4.9f, k < 0 ? 1.8f : 2f, -4.7f), V(1f, k < 0 ? 3.62f : 4.02f, 0.72f), Make.Shade(c, 0.95f));
        }

        // Broken rafters.
        for (int i = 0; i < 4; i++)
        {
            float z = -3.1f + i * 2f + Either(0.2f);
            bool whole = i % 3 == 0;
            var a = V(-6.2f, 3.5f, z);
            var b = whole ? V(6.2f, 3.5f, z + Either(0.5f)) : V(Range(-3.5f, -1.5f), Range(3.1f, 3.4f), z + Either(0.4f));
            Beam(a, b);
            if (!whole && Chance(0.8f)) Beam(V(6.2f, 3.3f, z + Either(0.3f)), V(Range(2.6f, 4.4f), Range(2.7f, 3.1f), z + Either(0.4f)));
        }
    }

    static Vector3[] Circle(Vector3 centre, float radius)
    {
        var p = new Vector3[13];
        for (int i = 0; i < 13; i++) p[i] = centre + V(Mathf.Cos(i * Mathf.PI / 6f), Mathf.Sin(i * Mathf.PI / 6f), 0) * radius;
        return p;
    }

    void Beam(Vector3 a, Vector3 b)
    {
        var mid = (a + b) / 2f;
        In(Looks.Kind.Wood, mid.x, mid.z).Box(mid, V(0.2f, 0.24f, (b - a).magnitude), Vary(Oak, 0.15f), Quaternion.LookRotation(b - a) * Quaternion.Euler(0, 0, Either(12f)));
        for (int i = 0; i < 3; i++) // rags of ivy
        {
            var at = Vector3.Lerp(a, b, Range(0.1f, 0.9f));
            for (int k = 0; k < 9; k++) Leaf(at + V(Either(0.12f), -k * 0.06f, Either(0.12f)), V(Either(1f), 0.3f, Either(1f)).normalized, 0.11f, Vary(new Color(0.1f, 0.17f, 0.08f), 0.3f), 0.2f + k * 0.08f);
        }
    }

    void ChapelInside()
    {
        foreach (var p in Graveyard.Pews)
        {
            var wood = Vary(Oak, 0.15f);
            var s = In(Looks.Kind.Wood, p.X, p.Z);
            s.Box(V(p.X, 0.46f, p.Z), V(p.W, 0.07f, p.D), wood);
            s.Box(V(p.X, 0.72f, p.Z - 0.24f), V(p.W, 0.56f, 0.06f), wood, Quaternion.Euler(-6f, 0, 0));
            s.Box(V(p.X, 0.22f, p.Z - 0.18f), V(p.W, 0.42f, 0.05f), Make.Shade(wood, 0.6f));
            for (int k = -1; k <= 1; k += 2)
            {
                s.Box(V(p.X + k * (p.W / 2f - 0.04f), 0.36f, p.Z), V(0.09f, 0.72f, p.D + 0.06f), Make.Shade(wood, 0.8f));
                s.Blob(V(p.X + k * (p.W / 2f - 0.04f), 0.78f, p.Z - 0.02f), V(0.06f, 0.1f, 0.14f), Make.Shade(wood, 0.9f), null, 7, 5);
            }
        }

        var a = Graveyard.Altar;
        var stone = Make.Shade(Rock, 1.3f);
        In(Looks.Kind.Blocks, a.X, a.Z).Box(V(a.X, a.H / 2f - 0.05f, a.Z), V(a.W - 0.16f, a.H - 0.1f, a.D - 0.12f), stone);
        var top = In(Looks.Kind.Stone, a.X, a.Z);
        top.Box(V(a.X, a.H - 0.06f, a.Z), V(a.W, 0.12f, a.D), stone).Box(V(a.X, 0.07f, a.Z), V(a.W, 0.14f, a.D), stone);
        top.Box(V(a.X, a.H + 0.004f, a.Z - 0.05f), V(0.7f, 0.012f, a.D + 0.06f), new Color(0.3f, 0.04f, 0.05f)).Box(V(a.X, a.H - 0.3f, a.Z - a.D / 2f - 0.008f), V(0.7f, 0.6f, 0.012f), new Color(0.3f, 0.04f, 0.05f)); // a red cloth
        Skull(V(a.X, a.H + 0.1f, a.Z), 190f, 1.15f);
        for (int i = 0; i < 11; i++)
        {
            float x = a.X + (i - 5) * 0.21f + Either(0.03f);
            if (Mathf.Abs(x - a.X) < 0.17f) continue;
            Candle(V(x, a.H, a.Z + Either(0.24f)), Range(0.12f, 0.42f), 0.9f);
        }
        for (int i = 0; i < 9; i++) Candle(V(a.X + Either(1.3f), 0f, a.Z - a.D / 2f - Range(0.08f, 0.3f)), Range(0.08f, 0.25f), 0.6f);
    }

    /// <summary>A candle standing in its own spilt wax. It gives no light of its own, only a glow.</summary>
    void Candle(Vector3 at, float tall, float glow)
    {
        var s = In(Looks.Kind.Hide, at.x, at.z);
        s.Tube(new[] { at, at + V(0, 0.015f, 0), at + V(0, 0.03f, 0), at + V(0, tall, 0) }, new[] { 0.055f, 0.045f, 0.032f, 0.027f }, Wax, 7);
        for (int k = 0; k < 2; k++) s.Tube(new[] { at + V(Either(0.03f), tall * 0.95f, Either(0.03f)), at + V(Either(0.04f), tall * Range(0.2f, 0.6f), Either(0.04f)) }, new[] { 0.01f, 0.006f }, Wax, 4);
        var tip = at + V(0, tall + 0.045f, 0);
        var flame = Show(card, CandleLight(new Color(1f, 0.85f, 0.55f, 1f)));
        flame.transform.localPosition = tip;
        flame.transform.localScale = V(0.09f, 0.15f, 0.09f);
        flames.Add((flame.transform, 0.09f));
        if (glow < 0.5f) return;
        var halo = Show(card, CandleLight(UI.Alpha(Flame, 0.22f)));
        halo.transform.localPosition = tip;
        halo.transform.localScale = Vector3.one * glow;
        flames.Add((halo.transform, glow));
    }

    readonly Dictionary<Color, Material> glows = new Dictionary<Color, Material>();
    Material CandleLight(Color c)
    {
        if (!glows.TryGetValue(c, out var m)) { glows[c] = m = Looks.New(Looks.Kind.Glow, c); made.Add(m); }
        return m;
    }

    // ---------------------------------------------------------------- the dead

    void Crypt(Graveyard.Block b, float face)
    {
        var turn = Quaternion.Euler(0, face, 0);
        Vector3 P(float x, float y, float z) => V(b.X, 0, b.Z) + turn * V(x, y, z);
        float front = b.D / 2f;
        var walls = In(Looks.Kind.Blocks, b.X, b.Z);
        var s = In(Looks.Kind.Stone, b.X, b.Z);
        var pale = Make.Shade(Rock, 1.3f);
        walls.Box(P(0, 1.5f, 0), V(b.W, 3f, b.D), Rock);
        s.Box(P(0, 0.08f, 0), V(b.W + 0.5f, 0.16f, b.D + 0.5f), Make.Shade(Rock, 0.8f)).Box(P(0, 0.2f, 0), V(b.W + 0.25f, 0.1f, b.D + 0.25f), Make.Shade(Rock, 0.9f));
        s.Box(P(0, 3.06f, 0), V(b.W + 0.35f, 0.16f, b.D + 0.35f), pale).Box(P(0, 3.2f, 0), V(b.W + 0.6f, 0.14f, b.D + 0.6f), pale);
        s.Box(P(0, 3.75f, 0), V(b.W + 0.3f, 0.95f, b.D + 0.3f), Rock, turn, 0.35f);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Tube(new[] { P(k * 1.2f, 0.25f, front + 0.1f), P(k * 1.2f, 0.4f, front + 0.1f), P(k * 1.2f, 0.45f, front + 0.1f), P(k * 1.2f, 2.6f, front + 0.1f), P(k * 1.2f, 2.7f, front + 0.1f), P(k * 1.2f, 2.95f, front + 0.1f) }, new[] { 0.22f, 0.22f, 0.15f, 0.13f, 0.14f, 0.24f }, pale, 12);
            Urn(P(k * (b.W / 2f - 0.1f), 3.27f, front - 0.15f), 0.75f);
        }
        // The door: black, barred, and not quite shut.
        var iron = In(Looks.Kind.Hide, b.X, b.Z);
        s.Box(P(0, 1.3f, front + 0.02f), V(1.75f, 2.5f, 0.12f), pale, turn).Box(P(0, 1.28f, front + 0.05f), V(1.4f, 2.2f, 0.12f), new Color(0.015f, 0.015f, 0.02f), turn);
        for (int i = -3; i <= 3; i++) iron.Spike(P(i * 0.2f, 0.25f, front + 0.14f), P(i * 0.2f, 2.45f, front + 0.14f), 0.022f, Iron, 5);
        for (int i = 0; i < 2; i++) iron.Box(P(0, 0.7f + i * 1.1f, front + 0.14f), V(1.38f, 0.05f, 0.035f), Iron, turn);
        s.Box(P(0, 2.72f, front + 0.08f), V(1.7f, 0.3f, 0.14f), Make.Shade(Rock, 0.7f), turn);
        Angel(P(0, 4.2f, 0.2f), face, 1.15f);
        Ivy(P(b.W / 2f - 0.35f, 0, front + 0.01f), turn * Vector3.forward, 2.9f);
        Ivy(P(-b.W / 2f + 0.2f, 0, front + 0.01f), turn * Vector3.forward, 2.2f);
        Ivy(P(b.W / 2f, 0, 0.4f), turn * Vector3.right, 2.8f);
        Ivy(P(-b.W / 2f, 0, -0.5f), turn * Vector3.left, 2.6f);
        for (int i = 0; i < 4; i++) Candle(P(Either(0.6f), 0.25f, front + Range(0.17f, 0.22f)), Range(0.06f, 0.16f), 0.5f);
        for (int i = 0; i < 3; i++) Skull(P(0.8f + i * 0.2f, 0.3f, front + 0.18f), face + Either(40f), 0.8f);
    }

    void Urn(Vector3 at, float k)
    {
        var profile = new[] { 0.16f, 0.16f, 0.06f, 0.07f, 0.17f, 0.21f, 0.17f, 0.1f, 0.13f, 0.08f, 0.02f };
        var heights = new[] { 0f, 0.05f, 0.09f, 0.14f, 0.26f, 0.38f, 0.5f, 0.55f, 0.59f, 0.68f, 0.78f };
        var path = new Vector3[profile.Length];
        for (int i = 0; i < path.Length; i++) { path[i] = at + Vector3.up * heights[i] * k; profile[i] *= k; }
        In(Looks.Kind.Stone, at.x, at.z).Tube(path, profile, Marble, 12);
    }

    /// <summary>A mourning angel, head bowed over folded hands, wings half open.</summary>
    void Angel(Vector3 at, float yaw, float k)
    {
        var turn = Quaternion.Euler(0, yaw, 0);
        Vector3 P(float x, float y, float z) => at + turn * V(x, y, z) * k;
        var s = In(Looks.Kind.Stone, at.x, at.z);
        s.Box(P(0, 0.06f, 0), V(0.62f, 0.12f, 0.56f) * k, Marble, turn);
        s.Tube(new[] { P(0, 0.12f, 0), P(0, 0.3f, 0), P(0, 0.75f, 0.01f), P(0, 1.0f, 0), P(0, 1.2f, -0.01f), P(0, 1.38f, 0), P(0, 1.46f, 0.03f) }, new[] { 0.29f * k, 0.24f * k, 0.17f * k, 0.14f * k, 0.17f * k, 0.12f * k, 0.05f * k }, Marble, 11, 0.8f, turn * Vector3.forward);
        for (int i = 0; i < 9; i++) // folds of the robe
        {
            float a = i * 0.698f;
            s.Tube(new[] { P(Mathf.Sin(a) * 0.29f, 0.12f, Mathf.Cos(a) * 0.24f), P(Mathf.Sin(a) * 0.2f, 0.5f, Mathf.Cos(a) * 0.17f), P(Mathf.Sin(a) * 0.12f, 0.98f, Mathf.Cos(a) * 0.1f) }, new[] { 0.04f * k, 0.03f * k, 0.015f * k }, Marble, 5);
        }
        s.Blob(P(0, 1.56f, 0.08f), V(0.095f, 0.125f, 0.11f) * k, Marble, turn * Quaternion.Euler(28f, 0, 0), 9, 7);
        s.Blob(P(0, 1.6f, 0.03f), V(0.12f, 0.13f, 0.12f) * k, Make.Shade(Marble, 0.85f), turn, 9, 6);
        for (int w = -1; w <= 1; w += 2)
        {
            s.Tube(new[] { P(w * 0.15f, 1.32f, 0), P(w * 0.23f, 1.08f, 0.05f), P(w * 0.03f, 1.2f, 0.2f) }, new[] { 0.06f * k, 0.055f * k, 0.035f * k }, Marble, 6);
            s.Tube(new[] { P(w * 0.05f, 1.25f, -0.12f), P(w * 0.3f, 1.62f, -0.2f), P(w * 0.52f, 1.72f, -0.24f) }, new[] { 0.05f * k, 0.05f * k, 0.025f * k }, Marble, 6);
            for (int i = 0; i < 8; i++) // feathers
            {
                float t = i / 7f;
                var root = Vector3.Lerp(P(w * 0.08f, 1.32f, -0.13f), P(w * 0.52f, 1.72f, -0.24f), t);
                var tip = Vector3.Lerp(P(w * 0.16f, 0.62f, -0.2f), P(w * 0.74f, 0.98f, -0.3f), t);
                s.Tube(new[] { root, Vector3.Lerp(root, tip, 0.6f), tip }, new[] { 0.045f * k, 0.05f * k, 0.008f * k }, Vary(Marble, 0.08f), 4, 0.35f, turn * Vector3.forward);
            }
        }
    }

    void Skull(Vector3 at, float yaw, float k)
    {
        var turn = Quaternion.Euler(Either(8f), yaw, Either(8f));
        var bone = Vary(new Color(0.62f, 0.57f, 0.46f), 0.15f);
        var s = In(Looks.Kind.Hide, at.x, at.z);
        s.Blob(at, V(0.085f, 0.08f, 0.1f) * k, bone, turn, 10, 7).Box(at + turn * V(0, -0.07f, 0.055f) * k, V(0.085f, 0.07f, 0.07f) * k, bone, turn);
        for (int e = -1; e <= 1; e += 2) s.Blob(at + turn * V(e * 0.034f, -0.008f, 0.084f) * k, V(0.024f, 0.026f, 0.02f) * k, Color.black, turn, 7, 5);
        s.Blob(at + turn * V(0, -0.045f, 0.094f) * k, V(0.01f, 0.018f, 0.01f) * k, Color.black, turn, 5, 4);
    }

    void Grave(Graveyard.Grave g, int number)
    {
        var stone = Vary(new Color(0.6f, 0.61f, 0.64f), 0.18f);
        var s = In(Looks.Kind.Stone, g.At.x, g.At.z);
        Vector3 P(float x, float y, float z) => g.At + g.Lean * V(x, y, z);
        int kind = random.Next(0, 4);
        s.Box(P(0, 0.07f, 0), V(1.12f, 0.2f, 0.4f), Make.Shade(stone, 0.85f), g.Lean);
        float body = kind == 3 ? 1f : 1.2f;
        if (kind == 0) // rounded, with a raised edge
        {
            Vector2[] Outline(float half, float foot, float spring)
            {
                var o = new Vector2[15];
                o[0] = new Vector2(half, foot);
                for (int i = 0; i < 13; i++) o[i + 1] = new Vector2(Mathf.Cos(i * Mathf.PI / 12f) * half, spring + Mathf.Sin(i * Mathf.PI / 12f) * half);
                o[14] = new Vector2(-half, foot);
                return o;
            }
            s.Plate(g.At, g.Lean, Outline(0.5f, 0f, 1.15f), 0.2f, stone).Plate(g.At, g.Lean, Outline(0.42f, 0.2f, 1.15f), 0.235f, Make.Shade(stone, 0.8f));
        }
        else s.Box(P(0, body / 2f, 0), V(1f, body, 0.24f), stone, g.Lean, kind == 3 ? 0.86f : 1f);
        if (kind == 1) // pointed, with shoulders
        {
            s.Box(P(0, 1.36f, 0), V(0.72f, 0.36f, 0.24f), stone, g.Lean, 0.45f);
            for (int k = -1; k <= 1; k += 2) s.Blob(P(k * 0.42f, 1.24f, 0), V(0.09f, 0.09f, 0.11f), stone, g.Lean, 8, 6);
        }
        if (kind >= 2) // a cross, some with a ring
        {
            s.Box(P(0, body + 0.42f, 0), V(0.17f, 0.9f, 0.15f), stone, g.Lean, 0.88f).Box(P(0, body + 0.52f, 0), V(0.62f, 0.16f, 0.15f), stone, g.Lean);
            if (kind == 3)
            {
                var ring = Circle(Vector3.zero, 0.21f);
                for (int i = 0; i < ring.Length; i++) ring[i] = P(ring[i].x, body + 0.52f + ring[i].y, 0);
                s.Tube(ring, Fill(13, 0.04f), stone, 5);
            }
        }
        // Its inscription, too worn to read.
        for (int i = 0; i < 3; i++) s.Box(P(Either(0.03f), 0.92f - i * 0.15f, 0.122f), V(Range(0.35f, 0.66f), 0.035f, 0.01f), Make.Shade(stone, 0.35f), g.Lean);

        In(Looks.Kind.Earth, g.At.x, g.At.z).Sheet(g.At.x - 0.55f, g.At.z + 0.18f, 1.1f, 1.8f, 6, 9, (x, z) =>
        {
            float u = (x - g.At.x) / 0.55f, v = (z - g.At.z - 1.08f) / 0.9f;
            return 0.15f * Mathf.Max(0f, 1f - u * u) * Mathf.Max(0f, 1f - v * v * v * v) - 0.01f;
        }, (x, z) => new Color(0.18f, 0.135f, 0.1f));

        if (number % 3 == 0) for (int i = 0; i < 3; i++) Candle(V(g.At.x + Either(0.42f), 0.05f, g.At.z + Range(0.3f, 0.45f)), Range(0.05f, 0.13f), i == 0 ? 0.6f : 0f);
        if (number % 4 == 1) Skull(V(g.At.x + Either(0.3f), 0.2f, g.At.z + Range(0.6f, 1.2f)), Range(0f, 360f), 0.9f);
        if (number % 2 == 1) // dead flowers
            for (int i = 0; i < 7; i++)
            {
                var root = V(g.At.x + Either(0.1f), 0.06f, g.At.z + 0.34f);
                var head = root + V(Either(0.22f), Range(0.14f, 0.3f), Range(0f, 0.2f));
                In(Looks.Kind.Plants, root.x, root.z).Leaf(root, head, V(0.012f, 0, 0), Vector3.up, new Color(0.2f, 0.2f, 0.1f), 0.1f);
                for (int k = 0; k < 4; k++) Leaf(head, V(Either(1f), 1f, Either(1f)).normalized, 0.07f, Vary(new Color(0.36f, 0.09f, 0.09f), 0.4f), 0.1f);
            }
        if (number == 2 || number == 9 || number == 14) Crow(P(Either(0.3f), kind >= 2 ? body : 1.62f, 0), Range(0f, 360f));
    }

    void Crow(Vector3 at, float yaw)
    {
        var turn = Quaternion.Euler(0, yaw, 0);
        Vector3 P(float x, float y, float z) => at + turn * V(x, y, z);
        var black = new Color(0.03f, 0.032f, 0.04f);
        var s = In(Looks.Kind.Hide, at.x, at.z);
        s.Blob(P(0, 0.15f, 0), V(0.07f, 0.08f, 0.14f), black, turn * Quaternion.Euler(-22f, 0, 0), 9, 7);
        s.Blob(P(0, 0.27f, 0.11f), V(0.05f, 0.05f, 0.058f), black, turn, 8, 6).Spike(P(0, 0.265f, 0.15f), P(0, 0.245f, 0.24f), 0.02f, new Color(0.08f, 0.08f, 0.08f));
        s.Tube(new[] { P(0, 0.11f, -0.1f), P(0, 0.04f, -0.27f) }, new[] { 0.045f, 0.055f }, black, 5, 0.3f, turn * Vector3.up);
        for (int k = -1; k <= 1; k += 2) s.Tube(new[] { P(k * 0.025f, 0.09f, 0.02f), P(k * 0.03f, 0, 0.03f) }, new[] { 0.008f, 0.008f }, black, 4);
    }

    // ---------------------------------------------------------------- what grows

    void Hedge(Graveyard.Block b)
    {
        In(Looks.Kind.Hedge, b.X, b.Z).Box(V(b.X, b.H / 2f, b.Z), V(b.W - 0.06f, b.H, b.D - 0.06f), Make.Shade(HedgeGreen, 0.55f));
        var green = Vary(HedgeGreen, 0.15f);
        float along = Mathf.Max(b.W, b.D);
        void Bunch(Vector3 at, Vector3 outward, float reach)
        {
            float bright = Range(0.75f, 1.4f) * Mathf.Lerp(0.6f, 1.15f, at.y / 2.4f);
            for (int k = 0; k < 9; k++)
                Leaf(at + outward * Range(0f, reach) + V(Either(0.14f), Either(0.14f), Either(0.14f)), (outward + V(Either(0.8f), Range(-0.1f, 0.9f), Either(0.8f))).normalized, Range(0.09f, 0.16f), Vary(Make.Shade(green, bright), 0.25f), 0.12f);
        }
        for (int i = 0; i < along * 46f; i++)
        {
            float t = Either(along / 2f), y = Range(0.05f, b.H);
            int s = Chance(0.5f) ? 1 : -1;
            float wide = Mathf.Min(b.W, b.D) / 2f - 0.03f;
            Bunch(b.AlongX ? V(b.X + t, y, b.Z + s * wide) : V(b.X + s * wide, y, b.Z + t), b.AlongX ? V(0, 0, s) : V(s, 0, 0), 0.1f);
        }
        for (int i = 0; i < along * 24f; i++) // a ragged top
        {
            float t = Either(along / 2f), u = Either(0.46f);
            Bunch(b.AlongX ? V(b.X + t, b.H, b.Z + u) : V(b.X + u, b.H, b.Z + t), Vector3.up, 0.12f + 0.32f * Mathf.PerlinNoise(t * 0.9f + b.X, b.Z));
        }
        for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 40; i++)
            {
                float u = Either(0.46f), y = Range(0.05f, b.H);
                Bunch(b.AlongX ? V(b.X + s * (b.W / 2f - 0.03f), y, b.Z + u) : V(b.X + u, y, b.Z + s * (b.D / 2f - 0.03f)), b.AlongX ? V(s, 0, 0) : V(0, 0, s), 0.1f);
            }
    }

    /// <summary>Dead and twisted, clawing at the sky.</summary>
    void Tree(float x, float z)
    {
        var s = In(Looks.Kind.Wood, x, z);
        var bark = Vary(Bark, 0.12f);
        float tall = Range(3.4f, 4.4f);
        var lean = V(Either(0.35f), 0, Either(0.35f));
        Vector3 Trunk(float t) => V(x, tall * t, z) + lean * t * t + V(Mathf.Sin(t * 5f + x) * 0.07f, 0, Mathf.Cos(t * 4f + z) * 0.07f) * t;
        var path = new Vector3[8];
        var thick = new float[8];
        for (int i = 0; i < 8; i++) { float t = i / 7f; path[i] = Trunk(t); thick[i] = Mathf.Lerp(0.27f, 0.13f, Mathf.Sqrt(t)) + (i == 0 ? 0.08f : 0f); }
        s.Tube(path, thick, bark, 9);
        for (int i = 0; i < 6; i++) // roots
        {
            float a = i * 1.047f + Either(0.3f), far = Range(0.5f, 0.95f);
            var d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
            s.Tube(new[] { V(x, 0.42f, z) + d * 0.16f, V(x, 0.14f, z) + d * 0.36f, V(x, -0.02f, z) + d * far }, new[] { 0.12f, 0.085f, 0.02f }, bark, 6);
        }
        void Branch(Vector3 from, Vector3 way, float length, float radius, int depth)
        {
            int n = depth == 0 ? 3 : 5;
            var p = new Vector3[n];
            var r = new float[n];
            var at = from;
            for (int i = 0; i < n; i++)
            {
                p[i] = at;
                r[i] = Mathf.Lerp(radius, depth == 0 ? 0f : radius * 0.35f, i / (n - 1f));
                way = (way + V(Either(0.42f), Either(0.3f) + 0.08f, Either(0.42f))).normalized;
                at += way * length / (n - 1f);
            }
            s.Tube(p, r, bark, depth > 1 ? 6 : 4);
            if (depth == 0) return;
            for (int k = 0; k < 4; k++) Branch(p[n - 1 - k / 2] + (k == 3 ? (p[n - 3] - p[n - 2]) * 0.5f : Vector3.zero), (way + V(Either(1f), Range(-0.25f, 0.6f), Either(1f))).normalized, length * Range(0.5f, 0.75f), r[n - 1 - k / 2] * 0.75f, depth - 1);
        }
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.047f + Either(0.4f);
            Branch(Trunk(i < 2 ? 1f : Range(0.62f, 0.95f)), V(Mathf.Cos(a), Range(0.35f, 1.1f), Mathf.Sin(a)).normalized, Range(1.2f, 2f), 0.095f, 2);
        }
        if (Chance(0.6f)) Crow(Trunk(1f) + V(0, 0.12f, 0), Range(0f, 360f));
    }

    // ---------------------------------------------------------------- ironwork

    void Lantern(float x, float z)
    {
        var s = In(Looks.Kind.Hide, x, z);
        var at = V(x, 0, z);
        s.Tube(new[] { at, at + V(0, 0.12f, 0), at + V(0, 0.2f, 0), at + V(0, 1.1f, 0), at + V(0, 1.18f, 0), at + V(0, 1.26f, 0), at + V(0, 2.3f, 0) }, new[] { 0.16f, 0.14f, 0.055f, 0.05f, 0.085f, 0.05f, 0.042f }, Iron, 10);
        s.Tube(new[] { at + V(0, 2.3f, 0), at + V(0, 2.38f, 0), at + V(0, 2.42f, 0) }, new[] { 0.05f, 0.17f, 0.19f }, Iron, 8);
        s.Tube(new[] { at + V(0, 2.92f, 0), at + V(0, 2.96f, 0), at + V(0, 3.1f, 0), at + V(0, 3.16f, 0), at + V(0, 3.32f, 0) }, new[] { 0.25f, 0.24f, 0.09f, 0.035f, 0f }, Iron, 8);
        for (int i = 0; i < 4; i++)
        {
            var d = Quaternion.Euler(0, 45f + i * 90f, 0) * Vector3.forward;
            s.Tube(new[] { at + d * 0.16f + V(0, 2.4f, 0), at + d * 0.2f + V(0, 2.94f, 0) }, new[] { 0.012f, 0.012f }, Iron, 4);
            s.Tube(new[] { at + d * 0.04f + V(0, 1.95f, 0), at + d * 0.2f + V(0, 2.05f, 0), at + d * 0.2f + V(0, 2.2f, 0), at + d * 0.12f + V(0, 2.33f, 0) }, new[] { 0.014f, 0.014f, 0.014f, 0.01f }, Iron, 4); // scrolls
        }
    }

    void Fence(Quaternion turn)
    {
        const float line = Graveyard.Half + 0.25f, span = Graveyard.Half * 2f + 0.5f;
        Vector3 P(float x, float y, float off = 0f) => turn * V(x, y, line + off);
        for (int i = 0; i < 24; i++)
        {
            var at = P(-span / 2f + (i + 0.5f) * span / 24f, 0.4f);
            In(Looks.Kind.Blocks, at.x, at.z).Box(at, V(span / 24f, 0.8f, 0.5f), Rock, turn);
            at.y = 0.84f;
            In(Looks.Kind.Stone, at.x, at.z).Box(at, V(span / 24f * 0.985f, 0.1f, 0.6f), Vary(Rock, 0.12f), turn);
        }
        for (int k = 0; k < 4; k++)
        {
            float x = -span / 2f + k * span / 4f;
            var at = P(x, 0);
            In(Looks.Kind.Blocks, at.x, at.z).Box(P(x, 1.6f), V(0.9f, 3.2f, 0.9f), Make.Shade(Rock, 0.9f), turn);
            var s = In(Looks.Kind.Stone, at.x, at.z);
            s.Box(P(x, 3.28f), V(1.15f, 0.18f, 1.15f), Rock, turn).Box(P(x, 3.5f), V(0.95f, 0.28f, 0.95f), Rock, turn, 0.5f).Box(P(x, 0.45f), V(1.04f, 0.9f, 1.04f), Make.Shade(Rock, 0.85f), turn);
            if (k % 2 == 0) Urn(P(x, 3.6f), 1.15f); else s.Blob(P(x, 3.86f), Vector3.one * 0.25f, Rock, null, 12, 8);
            if (Chance(0.4f)) Ivy(P(x + Either(0.25f), 0, -0.45f), turn * Vector3.back, Range(1.4f, 3f));
            for (float t = 0.75f; t < span / 4f - 0.6f; t += 0.31f) // bars, each with a spear's tip
            {
                bool bent = Chance(0.06f);
                float b = x + t, top = 2.75f + (Mathf.RoundToInt(t / 0.31f) % 2) * 0.18f, tilt = bent ? Either(0.2f) : 0f;
                var iron = In(Looks.Kind.Hide, P(b, 0).x, P(b, 0).z);
                iron.Tube(new[] { P(b, 0.85f), P(b + tilt * 0.4f, 1.8f, tilt * 0.3f), P(b + tilt, top, tilt) }, new[] { 0.024f, 0.022f, 0.02f }, Iron, 4);
                iron.Tube(new[] { P(b + tilt, top, tilt), P(b + tilt, top + 0.07f, tilt), P(b + tilt, top + 0.26f, tilt) }, new[] { 0.018f, 0.052f, 0f }, Iron, 4);
            }
            for (int r = 0; r < 2; r++)
                for (int half = 0; half < 2; half++)
                {
                    var rail = P(x + span / 8f * (half + 0.5f), 1.15f + r * 1.4f);
                    In(Looks.Kind.Hide, rail.x, rail.z).Box(rail, V(span / 8f + 0.02f, 0.06f, 0.045f), Iron, turn);
                }
        }
    }

    // ---------------------------------------------------------------- beyond the fence

    /// <summary>Two rows of pines, cut out against the sky, their feet lost in the fog. Lower towards the sunrise.</summary>
    void Woods()
    {
        var s = new Sculpt();
        var toYard = Quaternion.Inverse(transform.rotation);
        for (int row = 1; row >= 0; row--)
            for (int i = 0; i < 64; i++)
            {
                float a = (i + Either(0.4f)) * Mathf.PI * 2f / 64f, far = row == 0 ? Range(31f, 40f) : Range(48f, 60f);
                float east = Mathf.Clamp01((Mathf.Cos(a) - 0.55f) * 3f), h = (row == 0 ? Range(8f, 16f) : Range(15f, 23f)) * Mathf.Lerp(1f, 0.42f, east);
                var foot = toYard * V(Mathf.Cos(a), 0, Mathf.Sin(a)) * far;
                var side = toYard * V(-Mathf.Sin(a), 0, Mathf.Cos(a));
                float shade = (row == 0 ? 0.34f : 0.7f) * Range(0.9f, 1.1f);
                Color At(float y) => new Color(shade, shade, shade, Mathf.SmoothStep(0f, 1f, y / (h * 0.45f)));
                void Tri(Vector3 p, Vector3 q, Vector3 r) => s.Fan(p, q, r, At(p.y), At(q.y), At(r.y), -foot);
                float girth = h * 0.012f + 0.05f;
                Tri(foot - side * girth, foot + side * girth, foot + V(0, h, 0));
                for (float y = h * 0.1f; y < h * 0.97f; y += h * 0.043f)
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float reach = (h - y) * 0.27f * Range(0.6f, 1.15f) + 0.12f, thick = h * 0.06f;
                        Tri(foot + V(0, y + thick, 0), foot + V(0, y - thick * 0.3f, 0), foot + side * k * reach + V(0, y - reach * Range(0.15f, 0.5f), 0));
                    }
            }
        woods = Looks.New(Looks.Kind.Unlit, Color.white);
        woods.renderQueue = 2600; // before anything glowing
        made.Add(woods);
        Make.NoShadow(Show(s.Build("Night woods"), woods));
    }

    void Bat()
    {
        var black = Looks.New(Looks.Kind.Hide, new Color(1f, 1f, 1f, 0f));
        made.Add(black);
        var body = Show(card, black).transform;
        body.GetComponent<MeshFilter>().sharedMesh = Shared(NightModels.Id.BatBody);
        Transform Wing(NightModels.Id id)
        {
            var w = Show(card, black);
            w.GetComponent<MeshFilter>().sharedMesh = Shared(id);
            Make.NoShadow(w).transform.SetParent(body, false);
            return w.transform;
        }
        bats.Add((body, Wing(NightModels.Id.BatLeft), Wing(NightModels.Id.BatRight)));
    }

    readonly Dictionary<NightModels.Id, Mesh> copies = new Dictionary<NightModels.Id, Mesh>();

    /// <summary>A copy under another name, so the Mirror leaves it alone.</summary>
    Mesh Shared(NightModels.Id id)
    {
        if (copies.TryGetValue(id, out var m)) return m;
        copies[id] = m = Instantiate(NightModels.Get(id));
        m.name = "Night bat";
        made.Add(m);
        return m;
    }

    // ---------------------------------------------------------------- what moves

    void Update()
    {
        var fog = RenderSettings.fogColor;
        if (woods != null) woods.color = UI.Alpha(Make.Shade(fog, Mathf.Lerp(1f, 0.5f, fog.r)), 1f); // silhouettes, dark against the dawn

        for (int i = 0; i < flames.Count; i++)
        {
            float lick = 0.8f + 0.4f * Mathf.PerlinNoise(i * 7.3f, Time.time * 6f), size = flames[i].size;
            flames[i].t.localScale = size < 0.1f ? new Vector3(size, size * 1.7f * lick, size) : Vector3.one * size * lick;
        }

        // The bats wheel about over the chapel, and are gone by daylight.
        for (int i = 0; i < bats.Count; i++)
        {
            float t = Time.time * (0.5f + i * 0.021f) + i * 1.9f, wide = 7f + 4f * Mathf.Sin(i * 2.3f + Time.time * 0.13f);
            Vector3 Where(float at) => new Vector3(Mathf.Cos(at) * wide, 8.6f + Mathf.Sin(at * 1.7f + i) * 1.8f + i * 0.2f, Mathf.Sin(at) * wide * 0.8f + Mathf.Sin(at * 2.3f) * 1.5f);
            var here = Where(t);
            var bat = bats[i];
            bat.t.localPosition = here;
            bat.t.localRotation = Quaternion.LookRotation(Where(t + 0.05f) - here) * Quaternion.Euler(0, 0, Mathf.Sin(t * 2f) * 20f);
            bat.t.localScale = Vector3.one * (fog.r > 0.45f ? 0f : 1.25f);
            float flap = Mathf.Sin(Time.time * 17f + i * 2f) * 48f;
            bat.left.localRotation = Quaternion.Euler(0, 0, -flap);
            bat.right.localRotation = Quaternion.Euler(0, 0, flap);
        }
    }
}
