using System.Collections.Generic;
using UnityEngine;

/// <summary>What a surface is made of. The order of the first ones is the order of the paints in ArenaPaint.cginc.</summary>
public enum Skin
{
    Plain, Stone, Cobble, Planks, Wood, Grass, Sand, Dirt, RoofTiles, Cloth, Plaster, Concrete, Carpet, Parquet, Marble, Metal,
    Bark, Leaves, Straw, Leather, TechFloor, Ceiling, Water, Rock,
    /// <summary>Thin cloth out in the sun: awnings, flags, banners.</summary>
    Canvas,
    /// <summary>Gives off light. See Sculptor.Lamp.</summary>
    Lamp,
    /// <summary>A building with rows of windows. UVs count bays and storeys.</summary>
    TowerBlock,
    Glass, Puff, Sky, CloudSea,
}

/// <summary>
/// The materials of the art-directed scenarios. Their pictures are painted on the graphics card the first
/// time each is needed (ArenaPaint.shader), so there are no texture files.
/// </summary>
public static class Skins
{
    struct Recipe
    {
        public float Size, Relief, Bumps, Metal, Thin, Kind, Rough, Patchy;
        public int Pixels;
        public bool TwoSided;
        public Skin Paint;
    }

    static readonly Dictionary<Skin, Material> materials = new Dictionary<Skin, Material>();
    static readonly Dictionary<Skin, Texture2D[]> pictures = new Dictionary<Skin, Texture2D[]>();
    static Material painter;

    public static Material Of(Skin skin)
    {
        if (materials.TryGetValue(skin, out var m) && m != null) return m;
        switch (skin)
        {
            case Skin.Glass: m = Plain("ArenaGlass"); break;
            case Skin.Puff: m = Plain("ArenaPuff"); break;
            case Skin.Sky: m = Plain("ArenaSky"); break;
            case Skin.CloudSea: m = Plain("ArenaCloudSea"); break;
            default: m = Solid(RecipeFor(skin)); break;
        }
        m.name = skin.ToString();
        return materials[skin] = m;
    }

    /// <summary>size: metres per tile. relief: how tall the bumps are, in metres.</summary>
    static Recipe RecipeFor(Skin skin)
    {
        Recipe R(float size, float relief, float patchy = 0f, int pixels = 512) => new Recipe { Paint = skin, Size = size, Relief = relief, Bumps = 1f, Patchy = patchy, Pixels = pixels };
        Recipe r;
        switch (skin)
        {
            case Skin.Stone: return R(3.6f, 0.035f, 0.32f, 1024);
            case Skin.Cobble: return R(3f, 0.05f, 0.25f, 1024);
            case Skin.Planks: return R(2.4f, 0.014f, 0.2f, 1024);
            case Skin.Wood: return R(0.8f, 0.0016f);
            case Skin.Grass: return R(3.2f, 0.07f, 0.5f, 1024);
            case Skin.Sand: return R(3.4f, 0.05f, 0.24f, 1024);
            case Skin.Dirt: return R(3f, 0.07f, 0.4f, 1024);
            case Skin.RoofTiles: return R(2.6f, 0.05f, 0.25f, 1024);
            case Skin.Cloth: r = R(0.32f, 0.0012f); r.Thin = 0.15f; return r;
            case Skin.Plaster: return R(2f, 0.0022f, 0.06f);
            case Skin.Concrete: return R(3.2f, 0.008f, 0.12f, 1024);
            case Skin.Carpet: return R(1.2f, 0.003f, 0.06f);
            case Skin.Parquet: return R(1.3f, 0.0025f, 0.08f, 1024);
            case Skin.Marble: return R(2.4f, 0.002f, 0f, 1024);
            case Skin.Metal: r = R(0.7f, 0.0006f); r.Metal = 1f; return r;
            case Skin.Bark: return R(1.1f, 0.05f);
            case Skin.Leaves: r = R(1f, 0.02f); r.Kind = 4f; r.Thin = 0.9f; r.TwoSided = true; return r;
            case Skin.Straw: return R(0.9f, 0.02f, 0.2f);
            case Skin.Leather: return R(0.35f, 0.0015f);
            case Skin.TechFloor: return R(2.4f, 0.006f, 0.05f, 1024);
            case Skin.Ceiling: return R(2.4f, 0.008f, 0f, 1024);
            case Skin.Water: r = R(3.5f, 0.14f); r.Kind = 3f; return r;
            case Skin.Rock: return R(9f, 0.6f, 0.4f);
            case Skin.Canvas: r = R(0.9f, 0.003f); r.Paint = Skin.Cloth; r.Thin = 0.8f; r.TwoSided = true; return r;
            case Skin.Lamp: r = R(1f, 0f); r.Paint = Skin.Plain; r.Kind = 1f; r.TwoSided = true; return r;
            case Skin.TowerBlock: r = R(1f, 0.002f); r.Paint = Skin.Plaster; r.Kind = 2f; return r;
            default: return R(0.6f, 0.002f);
        }
    }

    static Material Plain(string shader) => new Material(Load(shader));

    static Shader Load(string name)
    {
        var s = Resources.Load<Shader>(name);
        return s != null && s.isSupported ? s : Resources.Load<Shader>("VertexColor");
    }

    static Material Solid(Recipe r)
    {
        var m = new Material(Load("ArenaSurface"));
        var maps = Picture(r);
        m.SetTexture("_MapA", maps[0]);
        m.SetTexture("_MapB", maps[1]);
        m.SetVector("_Skin", new Vector4(1f / r.Size, r.Bumps, r.Metal, r.Thin));
        m.SetVector("_Look", new Vector4(r.Kind, r.Rough, r.Patchy, 0f));
        m.SetFloat("_Cull", r.TwoSided ? 0f : 2f);
        return m;
    }

    static Texture2D[] Picture(Recipe r)
    {
        if (pictures.TryGetValue(r.Paint, out var made) && made[0] != null) return made;
        if (painter == null) painter = new Material(Load("ArenaPaint")) { hideFlags = HideFlags.HideAndDontSave };
        painter.SetFloat("_Kind", (int)r.Paint);
        painter.SetFloat("_Texel", 1f / r.Pixels);
        painter.SetFloat("_Relief", r.Relief / r.Size * r.Pixels);

        var canvas = RenderTexture.GetTemporary(r.Pixels, r.Pixels, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        var heights = RenderTexture.GetTemporary(r.Pixels, r.Pixels, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
        heights.wrapMode = TextureWrapMode.Repeat;
        var before = RenderTexture.active;
        Graphics.Blit(Texture2D.blackTexture, canvas, painter, 0);
        var tone = Keep(canvas);
        Graphics.Blit(Texture2D.blackTexture, heights, painter, 1);
        Graphics.Blit(heights, canvas, painter, 2);
        var bumps = Keep(canvas);
        RenderTexture.active = before;
        RenderTexture.ReleaseTemporary(canvas);
        RenderTexture.ReleaseTemporary(heights);
        return pictures[r.Paint] = new[] { tone, bumps };
    }

    /// <summary>Copies a painted canvas into a texture of its own, with smaller versions for the distance.</summary>
    static Texture2D Keep(RenderTexture canvas)
    {
        RenderTexture.active = canvas;
        var t = new Texture2D(canvas.width, canvas.height, TextureFormat.RGBA32, true, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
        t.ReadPixels(new Rect(0, 0, canvas.width, canvas.height), 0, 0, false);
        t.Apply(true, true);
        return t;
    }
}
