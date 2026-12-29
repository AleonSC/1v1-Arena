using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Materials beyond the plain lit and glowing ones in Make: soft lights, smoke, mist, beams, weathered stone, hide.
/// The Mirror sends which look a thing has, so they show up for the joiner too.
/// </summary>
public static class Looks
{
    /// <summary>What a primitive is made of. Sent over the network as a byte: only add to the end.</summary>
    public enum Kind : byte { Lit, Unlit, Glow, Smoke, Mist, Beam, Sky, Stone, Blocks, Earth, Wood, Hedge, Hide, Plants }

    static readonly string[] Files = { null, null, "SoftGlow", "SoftSmoke", "GroundMist", "LightBeam", "NightSky", "NightStone", "NightStone", "NightStone", "NightStone", "NightStone", "NightHide", "NightPlants" };
    static readonly Shader[] shaders = new Shader[Files.Length];
    static readonly Dictionary<Shader, Kind> kinds = new Dictionary<Shader, Kind>();
    static Texture2D noise;

    /// <summary>Lit by lamps and the sun, and casts shadows.</summary>
    public static bool Solid(Kind k) => k == Kind.Lit || k >= Kind.Stone;

    /// <summary>Null if this machine can't run it.</summary>
    static Shader ShaderFor(Kind k)
    {
        int i = (int)k;
        if (shaders[i] == null && Files[i] != null)
        {
            var s = Resources.Load<Shader>(Files[i]);
            if (s == null || !s.isSupported) return null;
            shaders[i] = s;
            if (!kinds.ContainsKey(s)) kinds[s] = k;
        }
        return shaders[i];
    }

    /// <summary>A new material. Falls back to a plain lit or glowing one if the shader won't run here.</summary>
    public static Material New(Kind k, Color color)
    {
        if (k == Kind.Unlit) return Make.Unlit(color);
        var shader = k == Kind.Lit ? null : ShaderFor(k);
        if (shader == null)
        {
            if (Solid(k)) return Make.Lit(UI.Alpha(color, 1f));
            // These fill the view or need to be soft, so a hard-edged stand-in would be worse than nothing.
            return Make.Unlit(k == Kind.Glow ? UI.Alpha(color, color.a * 0.15f) : Color.clear);
        }
        Shader.SetGlobalTexture("_NightNoise", Grain);
        var m = new Material(shader) { color = color };
        if (k >= Kind.Stone && k <= Kind.Hedge) m.SetFloat("_Kind", k - Kind.Stone);
        return m;
    }

    public static Kind Of(Material m)
    {
        if (m == null || m.shader == null) return Kind.Lit;
        if (Make.IsUnlit(m)) return Kind.Unlit;
        if (!kinds.TryGetValue(m.shader, out var k)) return Kind.Lit;
        return k >= Kind.Stone && k <= Kind.Hedge ? (Kind)((int)Kind.Stone + Mathf.RoundToInt(m.GetFloat("_Kind"))) : k;
    }

    /// <summary>What every look here gets its roughness from (see Noise). Made when it's first needed.</summary>
    public static Texture2D Grain => noise != null ? noise : (noise = Noise());

    /// <summary>Repaint something made with Make.Prim. Keeps its colour.</summary>
    public static GameObject Paint(GameObject go, Kind k, float gloss = 0.1f, float metallic = 0f)
    {
        var r = go.GetComponent<Renderer>();
        r.material = New(k, r.sharedMaterial.color);
        WhiteVertices(go);
        return Make.Look(go, gloss, metallic);
    }

    /// <summary>The looks multiply by vertex colour, which Unity's own primitives don't have.</summary>
    public static void WhiteVertices(GameObject go)
    {
        var mf = go.GetComponent<MeshFilter>();
        foreach (PrimitiveType t in System.Enum.GetValues(typeof(PrimitiveType)))
            if (mf.sharedMesh != null && mf.sharedMesh.name.StartsWith(t.ToString())) { mf.sharedMesh = Make.WhiteMesh(mf.sharedMesh, t); return; }
    }

    /// <summary>A soft round light with no hard edge. Alpha is how bright it is.</summary>
    public static GameObject Glow(Transform parent, Vector3 pos, float size, Color color, string name = "Glow") => Effect(Kind.Glow, parent, pos, Vector3.one * size, color, name);

    /// <summary>Glow, Smoke, Mist, Beam or Sky, on the cube they all use.</summary>
    public static GameObject Effect(Kind k, Transform parent, Vector3 pos, Vector3 scale, Color color, string name)
    {
        var go = Make.Prim(PrimitiveType.Cube, parent, pos, scale, color, name, collider: false);
        go.GetComponent<Renderer>().material = New(k, color);
        return Make.NoShadow(go);
    }

    /// <summary>
    /// The grain everything here is made from, tiling. Red: broad clouds. Green: fine grain. Blue and alpha: which way
    /// the broad ones slope.
    /// </summary>
    static Texture2D Noise()
    {
        const int size = 256;
        var broad = new float[size * size];
        var fine = new float[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                broad[x + y * size] = Octaves(u, v, 4, 5, 1);
                fine[x + y * size] = Octaves(u, v, 22, 3, 9);
            }
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float Tall(int dx, int dy) => broad[(x + dx + size) % size + (y + dy + size) % size * size] * 0.75f + fine[(x + dx + size) % size + (y + dy + size) % size * size] * 0.25f;
                float sx = (Tall(1, 0) - Tall(-1, 0)) * 4f, sy = (Tall(0, 1) - Tall(0, -1)) * 4f;
                int i = x + y * size;
                pixels[i] = new Color(broad[i], fine[i], Mathf.Clamp01(0.5f + sx), Mathf.Clamp01(0.5f + sy));
            }
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Repeat, name = "NightNoise", hideFlags = HideFlags.HideAndDontSave };
        t.SetPixels32(pixels);
        t.Apply(true, true);
        return t;
    }

    static float Octaves(float u, float v, int cells, int octaves, int seed)
    {
        float sum = 0f, weight = 0.5f, total = 0f;
        for (int o = 0; o < octaves; o++, cells *= 2, weight *= 0.5f)
        {
            float x = u * cells, y = v * cells;
            int ix = (int)x, iy = (int)y;
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float Corner(int dx, int dy) => Hash((ix + dx) % cells, (iy + dy) % cells, seed + o);
            sum += weight * Mathf.Lerp(Mathf.Lerp(Corner(0, 0), Corner(1, 0), fx), Mathf.Lerp(Corner(0, 1), Corner(1, 1), fx), fy);
            total += weight;
        }
        return sum / total;
    }

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ h >> 13) * 1274126177u;
            return ((h ^ h >> 16) & 0xFFFF) / 65535f;
        }
    }
}
