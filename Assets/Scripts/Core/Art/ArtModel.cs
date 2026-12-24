using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Everything that can be sculpted. The Mirror sends these numbers, so both machines need the same list.</summary>
public enum Art : byte
{
    // Both duels: people, by parts. Argument: see Figure.
    Limb,
    // Sniper Showdown.
    SniperWorld, Tower, TowerFloor, LiftCar, LiftDoor, LiftLamp, Fan, Mannequin, Pane, Shade, Rifle, RifleBolt, RifleHands, Glint,
    // Archery Duel.
    ArcheryWorld, Castle, Grille, BowGrip, BowLimb, BowTip, BowString, BowHand, Arrow,
    // Castle Siege.
    SiegeWorld, SiegeWall, SiegeRoom, SiegePart, SiegeMan, SiegeShot,
    // Effects.
    Smoke, Flash, Glow, Shard, Chip, Hole,
}

/// <summary>
/// One sculpted object: a kind and a number that says which version of it. Both machines sculpt it
/// themselves from those two, so the Mirror sends a few bytes instead of the shape.
/// </summary>
public class ArtModel : MonoBehaviour
{
    class Cast { public Mesh Mesh; public Material[] Materials; }

    static readonly Dictionary<int, Cast> casts = new Dictionary<int, Cast>();

    public Art Art { get; private set; }
    public int Which { get; private set; }
    /// <summary>Any one number that both machines should see, such as how loudly the crowd cheers.</summary>
    public float Live;
    public Renderer Renderer { get; private set; }
    Color tint = Color.white;
    MaterialPropertyBlock block;
    MeshFilter filter;

    /// <summary>Colours smoke, flashes and glows.</summary>
    public Color Tint
    {
        get => tint;
        set
        {
            tint = value;
            if (Renderer == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            block.SetColor("_Color", value);
            Renderer.SetPropertyBlock(block);
        }
    }

    public ShadowCastingMode Shadows { get => Renderer.shadowCastingMode; set => Renderer.shadowCastingMode = value; }

    public static ArtModel Add(Transform parent, Art art, int which = 0, Vector3 pos = default, Quaternion? rot = null, int layer = 0)
    {
        var m = new GameObject(art.ToString()) { layer = layer }.AddComponent<ArtModel>();
        m.transform.SetParent(parent, false);
        m.transform.localPosition = pos;
        m.transform.localRotation = rot ?? Quaternion.identity;
        m.Become(art, which);
        return m;
    }

    /// <summary>Things too small or too thin to cast a useful shadow.</summary>
    public ArtModel NoShadow() { Shadows = ShadowCastingMode.Off; return this; }

    public void Become(Art art, int which)
    {
        if (Renderer == null)
        {
            filter = gameObject.AddComponent<MeshFilter>();
            Renderer = gameObject.AddComponent<MeshRenderer>();
        }
        Art = art; Which = which;
        var cast = Find(art, which);
        filter.sharedMesh = cast.Mesh;
        Renderer.sharedMaterials = cast.Materials;
        if (tint != Color.white) Tint = tint; // set before there was anything to colour
        if (art >= Art.Smoke && art <= Art.Glow || art == Art.Pane || art == Art.Glint) Shadows = ShadowCastingMode.Off;
        if (art == Art.SniperWorld || art == Art.ArcheryWorld || art == Art.SiegeWorld) gameObject.AddComponent<Backdrop>().Source = this;
    }

    /// <summary>Sculpts it in advance, so it doesn't cost a moment when it is first needed.</summary>
    public static void Prepare(Art art, int which) => Find(art, which);

    static Cast Find(Art art, int which)
    {
        int key = (int)art << 24 | which & 0xFFFFFF;
        if (casts.TryGetValue(key, out var c) && c.Mesh != null) return c;
        // Shapes are partly random, but the same number must always give the same shape.
        var luck = UnityEngine.Random.state;
        UnityEngine.Random.InitState(key * 7919 + 17);
        var s = new Sculptor();
        try { Sculpt(art, which, s); }
        finally { UnityEngine.Random.state = luck; }
        c = new Cast();
        c.Mesh = s.Bake("Art " + art, out c.Materials);
        c.Mesh.hideFlags = HideFlags.DontSave;
        return casts[key] = c;
    }

    static void Sculpt(Art art, int which, Sculptor s)
    {
        if (art == Art.Limb) FigureArt.Sculpt(which, s);
        else if (art >= Art.Smoke) EffectArt.Sculpt(art, which, s);
        else if (art >= Art.SiegeWorld) SiegeArt.Sculpt(art, which, s);
        else if (art >= Art.ArcheryWorld) ArcheryArt.Sculpt(art, which, s);
        else SniperArt.Sculpt(art, which, s);
    }
}
