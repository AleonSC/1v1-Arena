using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Every sculpted model. Sent online as a number, so add new ones at the end of their group and bump NetSession's
/// SnapshotMagic. ModelShop says how each is made and drawn.
/// </summary>
public enum Shape : byte
{
    // Drawn with Grit.shader (solid, lit)
    ZombieTorso, ZombieHead, ZombieThigh, ZombieShin, ZombieArm, ZombieHand,
    SurvivorTorso, SurvivorHead, SurvivorThigh, SurvivorShin,
    Rifle, Magazine, Gloves, Casing,
    Ground, Wall, StreetLamp, Car, Crate, Drum, Barricade, Tree, Mound, Medkit, FireDrum,
    Splat, Gib, Spark,
    City,
    // Drawn with Haze.shader (soft, see-through)
    Halo, Beam, Smoke, Mist, Flame, Burst,
    // Drawn with CitySky.shader
    Sky,
}

/// <summary>
/// A sculpted model from code: Model.Add(shape, ...). The mesh for each shape and variant is made once and shared, and
/// so is its material, so crowds draw quickly. The Mirror sends these to the online joiner, who makes the same mesh.
/// </summary>
public class Model : MonoBehaviour
{
    static readonly int ColourId = Shader.PropertyToID("_Color"), FxId = Shader.PropertyToID("_Fx");
    static MaterialPropertyBlock block;

    public Shape Shape { get; private set; }
    public byte Variant { get; private set; }
    public MeshRenderer Renderer { get; private set; }

    Color tint = Color.white;
    Vector4 fx;
    MeshFilter filter;

    /// <summary>Colours the parts painted to take it. For see-through shapes: the colour, and alpha is how thick it is.</summary>
    public Color Tint { get => tint; set { if (tint == value) return; tint = value; Refresh(); } }
    /// <summary>0..1: lights up for a moment when hit. For see-through shapes: up to four times brighter.</summary>
    public float Flash { get => fx.x; set => SetFx(0, value); }
    /// <summary>0..1: rots away, holes first.</summary>
    public float Rot { get => fx.y; set => SetFx(1, value); }
    /// <summary>0..1: how much blood it's covered in.</summary>
    public float Blood { get => fx.z; set => SetFx(2, value); }
    /// <summary>0..1: shifts the surface detail so copies look different. For cards, how far they're turned.</summary>
    public float Seed { get => fx.w; set => SetFx(3, value); }

    public static Model Add(Shape shape, Transform parent, Vector3 pos, int variant = 0, Color? tint = null, float seed = 0f)
    {
        var go = new GameObject(shape.ToString());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var m = go.AddComponent<Model>();
        m.tint = tint ?? Color.white;
        m.fx.w = seed;
        m.Show(shape, (byte)variant);
        return m;
    }

    void Awake()
    {
        filter = gameObject.AddComponent<MeshFilter>();
        Renderer = gameObject.AddComponent<MeshRenderer>();
        Renderer.lightProbeUsage = LightProbeUsage.Off;
        Renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    public void Show(Shape shape, byte variant)
    {
        Shape = shape;
        Variant = variant;
        filter.sharedMesh = ModelShop.MeshFor(shape, variant);
        Renderer.sharedMaterial = ModelShop.MaterialFor(shape);
        bool solid = ModelShop.CastsShadow(shape);
        Renderer.shadowCastingMode = solid ? ShadowCastingMode.On : ShadowCastingMode.Off;
        Refresh();
    }

    /// <summary>For pooled models: a new shape and colour, with no flash, rot, blood or seed left over.</summary>
    public void Reset(Shape shape, int variant, Color colour)
    {
        tint = colour;
        fx = Vector4.zero;
        Show(shape, (byte)variant);
    }

    void SetFx(int i, float value)
    {
        if (i == 0 ? fx.x == value : i == 1 ? fx.y == value : i == 2 ? fx.z == value : fx.w == value) return;
        if (i == 0) fx.x = value; else if (i == 1) fx.y = value; else if (i == 2) fx.z = value; else fx.w = value;
        Refresh();
    }

    void Refresh()
    {
        if (Renderer == null) return;
        if (block == null) block = new MaterialPropertyBlock();
        block.SetColor(ColourId, tint);
        block.SetVector(FxId, fx);
        Renderer.SetPropertyBlock(block);
    }

    // ---------------------------------------------------------------- online (see Mirror; the tint is sent with every entity)

    static byte Pack(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);

    public void Write(BinaryWriter w)
    {
        w.Write((byte)Shape); w.Write(Variant);
        w.Write(Pack(fx.x)); w.Write(Pack(fx.y)); w.Write(Pack(fx.z)); w.Write(Pack(fx.w));
        w.Write(Renderer.shadowCastingMode != ShadowCastingMode.Off);
    }

    public void Read(BinaryReader r, Color newTint)
    {
        var shape = (Shape)r.ReadByte();
        byte variant = r.ReadByte();
        var newFx = new Vector4(r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f);
        bool shadow = r.ReadBoolean(), first = filter.sharedMesh == null, same = shape == Shape && variant == Variant;
        if (!first && same && newFx == fx && newTint == tint) return;
        fx = newFx;
        tint = newTint;
        if (first || !same) Show(shape, variant); else Refresh();
        Renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
    }
}

/// <summary>Makes the meshes, materials and the noise texture behind Model, the first time each is needed.</summary>
public static class ModelShop
{
    static readonly Dictionary<int, Mesh> meshes = new Dictionary<int, Mesh>();
    static readonly Dictionary<Shape, Material> materials = new Dictionary<Shape, Material>();
    static Material grit;

    public static bool IsHaze(Shape s) => s >= Shape.Halo && s < Shape.Sky;
    public static bool CastsShadow(Shape s) => s < Shape.Splat && s != Shape.Ground && s != Shape.Casing;

    public static Mesh MeshFor(Shape shape, byte variant)
    {
        int key = (int)shape << 8 | variant;
        if (meshes.TryGetValue(key, out var mesh) && mesh != null) return mesh;
        mesh = Build(shape, variant);
        mesh.hideFlags = HideFlags.HideAndDontSave; // kept between rounds
        return meshes[key] = mesh;
    }

    static Mesh Build(Shape shape, int variant)
    {
        switch (shape)
        {
            case Shape.Halo: case Shape.Smoke: case Shape.Burst: return ModelBuilder.Card(shape.ToString());
            case Shape.Flame: return ModelBuilder.Card("Flame");
            case Shape.Mist: return ModelBuilder.Card("Mist", flat: true);
            case Shape.Beam: return StreetModels.Beam();
            case Shape.Sky:
                var sky = new ModelBuilder().Ball(Vector3.zero, Vector3.one, 24, 16).Bake("Sky");
                sky.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f); // it follows the camera, so it's always in view
                return sky;
            default: return shape < Shape.SurvivorTorso ? ZombieModels.Build(shape, variant) : shape < Shape.Ground ? SurvivorModels.Build(shape, variant) : StreetModels.Build(shape, variant);
        }
    }

    public static Material MaterialFor(Shape shape)
    {
        if (!IsHaze(shape) && shape != Shape.Sky)
        {
            if (grit == null) grit = NewMaterial("Grit");
            return grit;
        }
        if (materials.TryGetValue(shape, out var m) && m != null) return m;
        m = NewMaterial(shape == Shape.Sky ? "CitySky" : "Haze");
        switch (shape)
        {
            //                            mode  add   brightness  soft edge
            case Shape.Beam: SetHaze(m, 0f, 1f, 1.0f, 0.6f); break;
            case Shape.Halo: SetHaze(m, 1f, 1f, 1.5f, 0.5f); break;
            case Shape.Smoke: SetHaze(m, 2f, 0f, 1.0f, 0.6f); break;
            case Shape.Mist: SetHaze(m, 3f, 0f, 1.0f, 0.5f); break;
            case Shape.Flame: SetHaze(m, 4f, 0.8f, 2.2f, 0.15f); break;
            case Shape.Burst: SetHaze(m, 5f, 1f, 2.6f, 0.05f); break;
        }
        return materials[shape] = m;
    }

    static void SetHaze(Material m, float mode, float add, float boost, float soft)
    {
        m.SetFloat("_Mode", mode); m.SetFloat("_Add", add); m.SetFloat("_Boost", boost); m.SetFloat("_Soft", soft);
    }

    static Material NewMaterial(string shaderName)
    {
        MakeNoise();
        var shader = Resources.Load<Shader>(shaderName);
        return new Material(shader != null ? shader : Shader.Find("Standard")) { name = shaderName, enableInstancing = true, hideFlags = HideFlags.HideAndDontSave };
    }

    // ---------------------------------------------------------------- noise

    const int NoiseSize = 256;
    static Texture2D noise;

    /// <summary>The one texture everything is weathered with. r: grain, g: blotches, b: cracks, a: long fibres. Tiles.</summary>
    static void MakeNoise()
    {
        if (noise != null) return;
        noise = new Texture2D(NoiseSize, NoiseSize, TextureFormat.RGBA32, true, true) { name = "Grit noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave };
        var cells = new Vector2[10, 10]; // one point in each cell; cracks run along the borders between them
        for (int y = 0; y < 10; y++)
            for (int x = 0; x < 10; x++) cells[x, y] = new Vector2(x + Hash(x, y, 71), y + Hash(x, y, 72));

        var pixels = new Color32[NoiseSize * NoiseSize];
        for (int y = 0; y < NoiseSize; y++)
            for (int x = 0; x < NoiseSize; x++)
            {
                float u = (x + 0.5f) / NoiseSize, v = (y + 0.5f) / NoiseSize;
                float warpU = (Layers(u, v, 6, 6, 3, 5) - 0.5f) * 0.32f, warpV = (Layers(u, v, 6, 6, 3, 6) - 0.5f) * 0.32f; // or the blotches' edges would line up with the axes
                float grain = Layers(u, v, 24, 24, 3, 1), blotch = Layers(u + 1f + warpU, v + 1f + warpV, 4, 4, 5, 2), fibre = Layers(u, v, 5, 56, 2, 3);
                float bend = (Layers(u, v, 14, 14, 2, 4) - 0.5f) * 0.7f;
                pixels[y * NoiseSize + x] = new Color(Stretch(grain, 1.7f), Stretch(blotch, 2.1f), Border(cells, u * 10f + bend, v * 10f - bend), Stretch(fibre, 1.6f));
            }
        noise.SetPixels32(pixels);
        noise.Apply(true, true);
        Shader.SetGlobalTexture("_GritTex", noise);
    }

    static float Stretch(float v, float k) => Mathf.Clamp01((v - 0.5f) * k + 0.5f);

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }

    /// <summary>Smooth noise that repeats after 0..1, with finer and fainter layers added on top.</summary>
    static float Layers(float u, float v, int across, int up, int layers, int seed)
    {
        float sum = 0f, total = 0f, weight = 1f;
        for (int l = 0; l < layers; l++, across *= 2, up *= 2, weight *= 0.5f)
        {
            float x = u * across, y = v * up;
            int x0 = (int)x, y0 = (int)y;
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int x1 = (x0 + 1) % across, y1 = (y0 + 1) % up, s = seed * 16 + l;
            x0 %= across; y0 %= up;
            sum += weight * Mathf.Lerp(Mathf.Lerp(Hash(x0, y0, s), Hash(x1, y0, s), fx), Mathf.Lerp(Hash(x0, y1, s), Hash(x1, y1, s), fx), fy);
            total += weight;
        }
        return sum / total;
    }

    /// <summary>0 on the border between two cells, rising to 1 inside them.</summary>
    static float Border(Vector2[,] cells, float x, float y)
    {
        int n = cells.GetLength(0), cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
        float nearest = 9f, second = 9f;
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int wx = ((cx + i) % n + n) % n, wy = ((cy + j) % n + n) % n;
                var p = cells[wx, wy] + new Vector2(cx + i - wx, cy + j - wy);
                float d = (p - new Vector2(x, y)).magnitude;
                if (d < nearest) { second = nearest; nearest = d; } else if (d < second) second = d;
            }
        return Mathf.Clamp01((second - nearest) * 1.6f);
    }
}
