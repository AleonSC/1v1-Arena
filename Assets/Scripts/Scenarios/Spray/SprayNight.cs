using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The colours of Spray Rush, where it's midnight and paint is the brightest light, and everything around the rooftops: sky, mist and
/// far-off towers. VoxelView puts it up along with the town, so the online joiner's machine makes its own.
/// </summary>
public sealed class SprayNight
{
    /// <summary>Glowing paint, and what it looks like where it's thick. These match Spray.cginc.</summary>
    public static readonly Color[] Paint = { Make.Hex("#ff2a30"), Make.Hex("#1668ff") }, Hot = { Make.Hex("#ff9a5c"), Make.Hex("#6ff0ff") };
    /// <summary>Paint as thin bright lines and lettering.</summary>
    public static readonly Color[] Neon = { Make.Hex("#ff8f7d"), Make.Hex("#8fc4ff") };
    public static readonly Color Gold = Make.Hex("#ffe14a"), Violet = Make.Hex("#9a4dff"), Mist = Make.Hex("#8a70c8"), Air = Make.Hex("#3f2a63"), Pad = Make.Hex("#c8ff2a");
    /// <summary>Which way the moon is.</summary>
    public static readonly Vector3 Moon = Quaternion.Euler(-29f, 99f, 0f) * Vector3.forward;

    readonly List<Object> made = new List<Object>(); // Unity won't clean these up by itself

    static readonly int size = Shader.PropertyToID("_SpraySize"), moon = Shader.PropertyToID("_SprayMoon"), noise = Shader.PropertyToID("_SprayNoise");

    /// <summary>A new material of one of the shaders in Resources/Spray. Whoever asks destroys it.</summary>
    public static Material Look(string shader, VoxelGrid grid)
    {
        var s = Resources.Load<Shader>("Spray/" + shader);
        if (s == null) { Debug.LogError("Missing shader: Resources/Spray/" + shader); s = Make.LitBase.shader; }
        var m = new Material(s) { name = shader };
        m.SetVector(size, new Vector4(grid.W, grid.D, grid.H, 1f));
        m.SetVector(moon, Moon);
        m.SetTexture(noise, Looks.Grain);
        return m;
    }

    /// <summary>Puts it all up around the town. Returns the material of what the paint shines on.</summary>
    public Material Show(Transform parent, VoxelGrid grid)
    {
        var random = new System.Random(4); // the same on both machines
        float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
        var middle = new Vector3(grid.W * 0.5f, 0f, grid.D * 0.5f);

        var sky = new Shape();
        sky.Ball(middle, Vector3.one * 1000f, 24, 12, default);
        Put(parent, "Sky", sky, Look("Sky", grid));

        var land = new Shape();
        land.Box(middle + Vector3.down * 0.5f, new Vector3(1700f, 1f, 1700f), new Color(1f, 0f, 0f));
        for (int i = 0; i < 70; i++) // billows, lower close in to stay under the net
        {
            float a = i * 2.399963f, d = 6f + 200f * Mathf.Sqrt((i + 0.5f) / 70f), s = Range(4f, 8f) + d * 0.16f;
            land.Ball(middle + new Vector3(Mathf.Cos(a) * d, -0.7f, Mathf.Sin(a) * d), new Vector3(s, 1.1f + Mathf.Max(0f, d - 46f) * 0.04f, s * Range(0.7f, 1f)), 28, 14, new Color(1f, Range(0f, 1f), 0f));
        }
        for (int i = 0; i < 34; i++)
        {
            float a = (i + Range(-0.35f, 0.35f)) * Mathf.PI / 17f, d = Range(75f, 170f), h = Range(10f, 46f), w = Range(8f, 16f);
            var at = middle + new Vector3(Mathf.Cos(a) * d, h * 0.5f - 1f, Mathf.Sin(a) * d);
            var c = new Color(0f, Range(0f, 1f), 0f);
            land.Box(at, new Vector3(w, h, w), c);
            if (i % 2 == 0) land.Box(at + Vector3.up * (h * 0.5f + 2f), new Vector3(w * 0.55f, 4f, w * 0.55f), c);
        }
        var material = Look("Yonder", grid);
        Put(parent, "Yonder", land, material);
        return material;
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

        public void Box(Vector3 middle, Vector3 size, Color c)
        {
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = Vector3.zero, a = Vector3.zero;
                n[f / 2] = f % 2 == 0 ? 1f : -1f; a[(f / 2 + 1) % 3] = 1f;
                var b = Vector3.Cross(n, a);
                int first = at.Count;
                for (int k = 0; k < 4; k++) Point(middle + Vector3.Scale(n + a * (k == 0 || k == 3 ? -1f : 1f) + b * (k < 2 ? -1f : 1f), size * 0.5f), n, c);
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
