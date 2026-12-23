using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One player's skyscraper in Sniper Showdown: four open floors behind big windows, joined by stairs
/// and an elevator, with decoys and moving clutter inside. Built in local space: +Z faces the rival
/// tower, X runs along the facade, Y = 0 is the lowest open floor.
///
/// Every floor shares one skeleton, so the furniture can change without blocking anyone:
///   back strip (behind HallZ): stairs on the left, a hidden hallway, the elevator on the right
///   back aisle, front aisle (by the windows), and cross aisles at X = -10, 0 and 10.
/// Nodes/FindPath describe that skeleton for the bot and the decoys.
/// </summary>
public class SniperTower : MonoBehaviour
{
    public const int Floors = 4;
    public const float FloorHeight = 4f, HalfWidth = 11f, FrontZ = 6.5f, BackZ = -6.5f;
    public const float LiftX = 8.7f, LiftZ = -5.45f, LiftHalf = 1.1f, HallZ = -4.3f, DoorHeight = 2.6f;
    const float StairX0 = -9.4f, StairX1 = -3.8f, HoleX0 = -7.9f, StairZ1 = -4.4f, SillHeight = 0.7f, Top = Floors * FloorHeight;

    /// <summary>Glass gets its own layer (Unity's built-in "Water"), so sight lines and bullets can skip it.</summary>
    const int GlassLayer = 4, IgnoreRaycastLayer = 2;
    public const int GlassMask = 1 << GlassLayer;
    public const int SolidMask = ~(GlassMask | 1 << IgnoreRaycastLayer);

    static readonly Color Wall = new Color(0.86f, 0.85f, 0.82f), Frame = new Color(0.2f, 0.22f, 0.26f), Slab = new Color(0.72f, 0.72f, 0.72f);
    static readonly Color Wood = new Color(0.5f, 0.34f, 0.22f), Metal = new Color(0.32f, 0.34f, 0.38f), Leaf = new Color(0.24f, 0.5f, 0.24f);

    enum Theme { Lounge, Office, Servers, Showroom }

    public int Index { get; private set; }
    public SniperLift Lift { get; private set; }
    public readonly List<SniperDecoy> Decoys = new List<SniperDecoy>();
    Color accent;

    /// <summary>The order of the themed floors: pass the same one to both towers to keep it fair.</summary>
    public static int[] ShuffledThemes()
    {
        var order = new[] { 0, 1, 2, 3 };
        for (int i = order.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1), tmp = order[i];
            order[i] = order[j]; order[j] = tmp;
        }
        return order;
    }

    public void Build(int index, int[] themes)
    {
        Index = index;
        accent = Make.PlayerColors[index];
        BuildShell();
        BuildExterior();
        BuildWindows();
        BuildStairs();
        BuildLift();
        BuildNodes();
        for (int f = 0; f < Floors; f++) Furnish(f, (Theme)themes[f]);
        for (int i = 0; i < 3; i++) SpawnDecoy((index + i) % Floors);
    }

    // ---------------------------------------------------------------- building blocks

    /// <summary>A box given by its edges.</summary>
    GameObject Block(float x0, float x1, float y0, float y1, float z0, float z1, Color c, string name, bool collider = true) =>
        Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2f, new Vector3(x1 - x0, y1 - y0, z1 - z0), c, name, collider), 0.15f);

    GameObject GlowBlock(float x0, float x1, float y0, float y1, float z0, float z1, Color c, string name) =>
        Make.Glow(PrimitiveType.Cube, transform, new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2f, new Vector3(x1 - x0, y1 - y0, z1 - z0), c, name);

    /// <summary>Stops people but not bullets.</summary>
    void InvisibleWall(float x0, float x1, float z0, float z1)
    {
        var go = new GameObject("InvisibleWall") { layer = IgnoreRaycastLayer };
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(x0 + x1, Top, z0 + z1) / 2f;
        go.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, Top, z1 - z0);
    }

    void BuildShell()
    {
        for (int f = 0; f <= Floors; f++)
        {
            float y = f * FloorHeight;
            Block(-HalfWidth, HalfWidth, y - 0.3f, y, HallZ, FrontZ - 0.06f, Slab, "Slab");
            if (f == Floors) { Block(-HalfWidth, HalfWidth, y - 0.3f, y, BackZ, HallZ, Slab, "Slab"); continue; }
            if (f == 0) Block(-HalfWidth, LiftX - LiftHalf, y - 0.3f, y, BackZ, HallZ, Slab, "Slab");
            else // leave a hole above each flight of stairs
            {
                Block(-HalfWidth, HoleX0, y - 0.3f, y, BackZ, HallZ, Slab, "Slab");
                Block(StairX1, LiftX - LiftHalf, y - 0.3f, y, BackZ, HallZ, Slab, "Slab");
            }
        }

        Block(-HalfWidth, HalfWidth, 0, Top, BackZ - 0.2f, BackZ, Wall, "BackWall");
        for (int s = -1; s <= 1; s += 2)
        {
            Block(Mathf.Min(s * HalfWidth, s * 11.2f), Mathf.Max(s * HalfWidth, s * 11.2f), -0.3f, Top, BackZ - 0.2f, -1.5f, Wall, "SideWall");
            InvisibleWall(Mathf.Min(s * HalfWidth, s * 11.2f), Mathf.Max(s * HalfWidth, s * 11.2f), BackZ, FrontZ);
        }
        InvisibleWall(-HalfWidth, HalfWidth, 6.25f, FrontZ);
        Block(0.9f, 5.6f, 0, Top, HallZ - 0.1f, HallZ + 0.1f, Wall, "HallWall"); // hides the hallway between stairs and elevator

        for (int i = 0; i < 6; i++) // front pillars, wide enough to hide behind
        {
            float x = -HalfWidth + i * 4.4f;
            Block(i == 0 ? -11.2f : x - 0.4f, i == 5 ? 11.2f : x + 0.4f, -0.3f, Top, 5.95f, FrontZ, Frame, "Pillar");
        }
    }

    /// <summary>The closed storeys below (sinking into the clouds) and above, with neon in the player's colour.</summary>
    void BuildExterior()
    {
        var glass = new Color(0.16f, 0.27f, 0.38f);
        Block(-11.2f, 11.2f, -70f, -0.3f, BackZ - 0.2f, FrontZ, Frame, "Base");
        for (int i = 1; i <= 7; i++)
            Make.Look(Block(-11.25f, 11.25f, -i * 4f + 0.6f, -i * 4f + 3.1f, BackZ - 0.25f, FrontZ + 0.05f, glass, "Band", false), 0.85f, 0.2f);
        Block(-11.4f, 11.4f, Top, Top + 0.6f, BackZ - 0.4f, FrontZ + 0.2f, Frame, "Cornice");
        Block(-9f, 9f, Top + 0.6f, Top + 9f, BackZ + 1f, FrontZ - 1.5f, Frame, "Crown");
        for (int i = 0; i < 2; i++)
            Make.Look(Block(-9.05f, 9.05f, Top + 1.3f + i * 4f, Top + 3.9f + i * 4f, BackZ + 0.95f, FrontZ - 1.45f, glass, "Band", false), 0.85f, 0.2f);
        Block(-5f, 5f, Top + 9f, Top + 12f, BackZ + 3f, FrontZ - 3.5f, Make.Shade(Frame, 0.8f), "Cap");
        Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, new Vector3(0, Top + 17f, 0), new Vector3(0.35f, 5f, 0.35f), Metal, "Mast", false), 0.6f, 0.6f);

        GlowBlock(-9.1f, 9.1f, Top + 8.75f, Top + 9.05f, BackZ + 0.9f, FrontZ - 1.4f, accent, "Neon");
        for (int s = -1; s <= 1; s += 2)
            GlowBlock(s * 11.2f - 0.06f, s * 11.2f + 0.06f, -34f, Top + 0.6f, FrontZ - 0.02f, FrontZ + 0.1f, accent, "Neon");
    }

    void BuildWindows()
    {
        for (int f = 0; f < Floors; f++)
        {
            float y = f * FloorHeight;
            Block(-HalfWidth, HalfWidth, y, y + SillHeight, 6.25f, FrontZ - 0.03f, Frame, "Sill");
            for (int i = 0; i < 5; i++) Pane(new Vector3(-8.8f + i * 4.4f, 0, 6.4f), new Vector3(3.6f, 0, 0.04f), y);
            for (int s = -1; s <= 1; s += 2)
            {
                Block(Mathf.Min(s * HalfWidth, s * 11.2f), Mathf.Max(s * HalfWidth, s * 11.2f), y, y + SillHeight, -1.5f, 5.95f, Frame, "Sill");
                Pane(new Vector3(s * 11.1f, 0, 2.225f), new Vector3(0.04f, 0, 7.45f), y);
            }
        }
    }

    void Pane(Vector3 centre, Vector3 size, float floorY)
    {
        centre.y = floorY + (SillHeight + 3.7f) / 2f;
        size.y = 3.7f - SillHeight;
        var pane = new GameObject("Window") { layer = GlassLayer };
        pane.transform.SetParent(transform, false);
        pane.transform.localPosition = centre;
        pane.AddComponent<BoxCollider>().size = size;
        pane.AddComponent<SniperGlass>().Size = size;
        Make.Glow(PrimitiveType.Cube, pane.transform, Vector3.zero, size, new Color(0.7f, 0.88f, 1f, 0.09f), "Glass");
        // A faint diagonal streak of sky, so an unbroken window reads as glass.
        if (size.x > 1f)
            Make.Glow(PrimitiveType.Cube, pane.transform, new Vector3(-0.5f, 0, 0), new Vector3(0.22f, 3.15f, 0.03f), new Color(1f, 1f, 1f, 0.035f), "Streak")
                .transform.localRotation = Quaternion.Euler(0, 0, -24f);
    }

    void BuildStairs()
    {
        const int steps = 12;
        const float run = StairX1 - StairX0, midZ = (BackZ + StairZ1) / 2f, width = StairZ1 - BackZ;
        float angle = Mathf.Atan2(FloorHeight, run) * Mathf.Rad2Deg, length = Mathf.Sqrt(run * run + FloorHeight * FloorHeight);
        for (int f = 0; f < Floors; f++)
        {
            float y = f * FloorHeight;
            Block(f == Floors - 1 ? HoleX0 : StairX0 + 0.2f, StairX1, y, y + 1f, StairZ1, StairZ1 + 0.1f, Frame, "Railing");
            if (f == Floors - 1) { Block(HoleX0 - 0.1f, HoleX0, y, y + 1f, BackZ, StairZ1 + 0.1f, Frame, "Railing"); break; }

            for (int i = 0; i < steps; i++)
            {
                float x = StairX0 + i * run / steps, top = y + (i + 0.5f) * FloorHeight / steps;
                Block(x, x + run / steps, top - 0.45f, top, BackZ, StairZ1, i % 2 == 0 ? Slab : Make.Shade(Slab, 0.88f), "Step", false);
            }
            // People walk (and bullets stop) on one smooth hidden ramp.
            var slope = Quaternion.Euler(0, 0, angle);
            var ramp = Make.Prim(PrimitiveType.Cube, transform, new Vector3((StairX0 + StairX1) / 2f, y + FloorHeight / 2f, midZ) - slope * Vector3.up * 0.15f, new Vector3(length, 0.3f, width), Slab, "Ramp");
            ramp.transform.localRotation = slope;
            ramp.GetComponent<Renderer>().enabled = false;
        }
    }

    void BuildLift()
    {
        Block(LiftX - LiftHalf - 0.3f, LiftX - LiftHalf, 0, Top, BackZ, HallZ, Wall, "Shaft");
        Block(LiftX + LiftHalf, HalfWidth, -0.3f, Top, BackZ, HallZ, Wall, "Shaft");
        Lift = new GameObject("Lift").AddComponent<SniperLift>();
        Lift.transform.SetParent(transform, false);
        Lift.transform.localPosition = new Vector3(LiftX, 0, LiftZ);
        Lift.Build(this);
    }

    // ---------------------------------------------------------------- floors

    void Furnish(int f, Theme theme)
    {
        float y = f * FloorHeight;
        var tint = theme == Theme.Lounge ? new Color(1f, 0.8f, 0.55f) : theme == Theme.Office ? new Color(1f, 0.97f, 0.9f)
                 : theme == Theme.Servers ? new Color(0.5f, 0.85f, 1f) : new Color(1f, 0.6f, 0.9f);
        Make.Lamp(transform, new Vector3(0, y + 3.1f, 0.5f), tint, 14f, 0.8f);
        for (int s = -1; s <= 1; s += 2)
        {
            GlowBlock(s * 5f - 3.4f, s * 5f + 3.4f, y + 3.64f, y + 3.7f, 0.9f, 1.3f, Color.Lerp(tint, Color.white, 0.5f), "CeilingLight");
            Make.NoShadow(Block(s * 5f - 4f, s * 5f + 4f, y, y + 0.02f, -2.6f, 4.4f, Color.Lerp(tint, Frame, 0.55f), "Rug", false));
        }
        // A picture on the hall wall, in the floor's colours.
        Block(2f, 4.5f, y + 1.2f, y + 2.9f, HallZ + 0.1f, HallZ + 0.16f, Frame, "Picture", false);
        Block(2.15f, 4.35f, y + 1.35f, y + 2.75f, HallZ + 0.16f, HallZ + 0.18f, Make.Vary(tint, 0.2f), "Picture", false);

        switch (theme)
        {
            case Theme.Lounge: Lounge(y); break;
            case Theme.Office: Office(y); break;
            case Theme.Servers: Servers(y); break;
            default: Showroom(y); break;
        }
    }

    void Plant(float x, float y, float z)
    {
        Block(x - 0.4f, x + 0.4f, y, y + 0.7f, z - 0.4f, z + 0.4f, new Color(0.85f, 0.84f, 0.8f), "Pot");
        Make.Prim(PrimitiveType.Sphere, transform, new Vector3(x, y + 1.35f, z), new Vector3(1.2f, 1.6f, 1.2f), Make.Vary(Leaf, 0.2f), "Leaves");
    }

    void Lounge(float y)
    {
        var cloth = new Color(0.36f, 0.4f, 0.5f);
        // Sofas with their backs to the windows, facing a TV that never stops flickering.
        Block(-7.2f, -2.8f, y, y + 0.45f, 1f, 2f, cloth, "Sofa");
        Block(-7.2f, -2.8f, y, y + 1.15f, 2f, 2.35f, cloth, "Sofa");
        Block(-6f, -4f, y + 0.3f, y + 0.42f, -0.8f, 0.2f, Wood, "Table");
        Block(-5.9f, -4.1f, y, y + 0.3f, -0.6f, 0f, Frame, "Table");
        Block(-6.7f, -3.3f, y, y + 2.5f, -2.4f, -2.15f, Frame, "TvWall");
        Screen(GlowBlock(-6.4f, -3.6f, y + 0.85f, y + 2.35f, -2.15f, -2.1f, Color.white, "Tv"), 0.12f, 0.9f,
               new Color(0.35f, 0.6f, 1f), new Color(1f, 0.55f, 0.3f), new Color(0.4f, 0.9f, 0.5f), new Color(0.9f, 0.9f, 1f), new Color(0.15f, 0.15f, 0.25f));
        // A bar, with bottles behind it.
        Block(2.4f, 7.6f, y, y + 1.1f, 1.2f, 1.9f, Wood, "Bar");
        Block(2.3f, 7.7f, y + 1.1f, y + 1.18f, 1.05f, 2.05f, Make.Shade(Wood, 0.6f), "Bar");
        Block(3f, 7f, y, y + 2.4f, -2.4f, -2f, Make.Shade(Wood, 0.7f), "Shelf");
        for (int i = 0; i < 6; i++)
            GlowBlock(3.3f + i * 0.6f, 3.5f + i * 0.6f, y + 1.3f, y + 1.8f, -2f, -1.9f, Color.HSVToRGB(i / 6f, 0.55f, 0.9f), "Bottle");
        for (int i = 0; i < 3; i++)
            Make.Prim(PrimitiveType.Cylinder, transform, new Vector3(3.4f + i * 1.6f, y + 0.4f, 2.8f), new Vector3(0.45f, 0.4f, 0.45f), Metal, "Stool");
        Plant(-8.4f, y, 3.7f);
        Plant(8.4f, y, 3.7f);
        Fan(new Vector3(0, y + 3.45f, 3.2f));
    }

    void Office(float y)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            for (int row = 0; row < 2; row++)
            {
                float x = s * 5f, z = row * 3.4f;
                Block(x - 2.6f, x + 2.6f, y, y + 1.45f, z - 0.87f, z - 0.75f, new Color(0.45f, 0.52f, 0.58f), "Partition");
                Block(x - 2.5f, x + 2.5f, y + 0.68f, y + 0.76f, z - 0.75f, z + 0.1f, Color.Lerp(Wood, Color.white, 0.35f), "Desk");
                Block(x - 2.5f, x + 2.5f, y, y + 0.68f, z - 0.75f, z - 0.6f, Wall, "Desk");
                for (int k = -1; k <= 1; k += 2)
                {
                    Block(x + k * 1.2f - 0.45f, x + k * 1.2f + 0.45f, y + 0.85f, y + 1.4f, z - 0.5f, z - 0.45f, Frame, "Monitor", false);
                    Screen(GlowBlock(x + k * 1.2f - 0.41f, x + k * 1.2f + 0.41f, y + 0.89f, y + 1.36f, z - 0.45f, z - 0.43f, Color.white, "Monitor"), 1.5f, 6f,
                           new Color(0.6f, 0.8f, 1f), new Color(0.85f, 0.9f, 0.95f), new Color(0.3f, 0.45f, 0.6f));
                }
                Block(x + s * 0.8f - 0.3f, x + s * 0.8f + 0.3f, y + 0.4f, y + 1.1f, z + 0.6f, z + 0.7f, Frame, "Chair", false);
                Block(x + s * 0.8f - 0.3f, x + s * 0.8f + 0.3f, y, y + 0.45f, z + 0.15f, z + 0.65f, Frame, "Chair");
            }
        }
        Block(-8.8f, -7.9f, y, y + 1.6f, -1.6f, -0.9f, Metal, "Cabinet");
        Block(7.9f, 8.8f, y, y + 1.6f, 2.6f, 3.3f, Metal, "Cabinet");
        Plant(-8.4f, y, 3.7f);
        Plant(8.4f, y, -1.6f);
        Fan(new Vector3(0, y + 3.45f, 0.5f));
    }

    void Servers(float y)
    {
        for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 3; i++)
            {
                float x = s * (2.4f + i * 2.6f), z = i % 2 == 0 ? -1f : 2.2f;
                Make.Look(Block(x - 0.75f, x + 0.75f, y, y + 2.3f, z - 0.55f, z + 0.55f, new Color(0.13f, 0.14f, 0.17f), "Rack"), 0.5f, 0.3f);
                for (int k = 0; k < 3; k++)
                    Screen(GlowBlock(x - 0.55f, x + 0.55f, y + 0.5f + k * 0.6f, y + 0.58f + k * 0.6f, z + 0.55f, z + 0.57f, Color.white, "Leds"), 0.08f, 0.7f,
                           new Color(0.2f, 1f, 0.5f), new Color(0.1f, 0.25f, 0.2f), new Color(0.2f, 0.7f, 1f), new Color(1f, 0.6f, 0.1f));
            }
        // Low crates for a crouched shot.
        Block(-5.9f, -4.1f, y, y + 0.9f, -0.7f, 0.4f, new Color(0.55f, 0.48f, 0.3f), "Crate");
        Block(4.1f, 5.9f, y, y + 0.9f, -0.7f, 0.4f, new Color(0.55f, 0.48f, 0.3f), "Crate");
    }

    void Showroom(float y)
    {
        // Mannequins dressed like both players. One of them turns.
        for (int i = 0; i < 4; i++)
        {
            float x = new[] { -7.2f, -3.2f, 3.2f, 7.2f }[i], z = i % 3 == 0 ? 2.8f : -0.6f;
            var stand = new GameObject("Mannequin").transform;
            stand.SetParent(transform, false);
            stand.localPosition = new Vector3(x, y, z);
            stand.localRotation = Quaternion.Euler(0, Random.Range(-50f, 50f), 0);
            Make.Prim(PrimitiveType.Cylinder, stand, new Vector3(0, 0.1f, 0), new Vector3(1.5f, 0.1f, 1.5f), new Color(0.9f, 0.9f, 0.92f), "Podium", false);
            var pale = new Color(0.86f, 0.8f, 0.74f);
            Make.Prim(PrimitiveType.Capsule, stand, new Vector3(0, 0.75f, 0), new Vector3(0.45f, 0.55f, 0.45f), new Color(0.2f, 0.21f, 0.25f), "Legs");
            Make.Prim(PrimitiveType.Capsule, stand, new Vector3(0, 1.4f, 0), new Vector3(0.74f, 0.5f, 0.5f), Make.PlayerColors[i % 2], "Shirt");
            Make.Prim(PrimitiveType.Sphere, stand, new Vector3(0, 1.98f, 0), Vector3.one * 0.44f, pale, "Head");
            if (i == 1 || i == 2) stand.gameObject.AddComponent<SniperSpinner>().DegreesPerSecond = i == 1 ? 40f : -40f;
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Block(s * 5.2f - 1.6f, s * 5.2f + 1.6f, y, y + 1.3f, 0.9f, 1.4f, new Color(0.85f, 0.83f, 0.86f), "Counter");
            Block(s * 5.2f - 1.2f, s * 5.2f + 1.2f, y, y + 2.4f, -2.4f, -2.2f, Frame, "Mirror");
            Make.Look(Block(s * 5.2f - 1.05f, s * 5.2f + 1.05f, y + 0.2f, y + 2.25f, -2.2f, -2.17f, new Color(0.75f, 0.8f, 0.86f), "Mirror", false), 0.95f, 0.8f);
        }
        // A party light nobody switched off.
        var ball = Make.Glow(PrimitiveType.Sphere, transform, new Vector3(0, y + 3.2f, 2f), Vector3.one * 0.55f, Color.white, "PartyLight");
        Screen(ball, 0.25f, 0.6f, new Color(1f, 0.35f, 0.7f), new Color(0.4f, 0.9f, 1f), new Color(1f, 0.85f, 0.3f), new Color(0.6f, 0.45f, 1f));
    }

    static void Screen(GameObject go, float min, float max, params Color[] colors)
    {
        var s = go.AddComponent<SniperBlinker>();
        s.Min = min; s.Max = max; s.Colors = colors;
    }

    void Fan(Vector3 pos)
    {
        var hub = new GameObject("Fan").transform;
        hub.SetParent(transform, false);
        hub.localPosition = pos;
        Make.Prim(PrimitiveType.Cylinder, hub, new Vector3(0, 0.05f, 0), new Vector3(0.3f, 0.12f, 0.3f), Metal, "Hub", false);
        for (int i = 0; i < 2; i++)
            Make.Prim(PrimitiveType.Cube, hub, Vector3.zero, new Vector3(i == 0 ? 2.6f : 0.24f, 0.03f, i == 0 ? 0.24f : 2.6f), Wood, "Blade", false);
        hub.gameObject.AddComponent<SniperSpinner>().DegreesPerSecond = 200f;
    }

    void SpawnDecoy(int floor)
    {
        var go = new GameObject("Decoy");
        go.transform.SetParent(transform, false);
        var spots = new[] { Spot(floor, 0f, FrontAisle), Spot(floor, 10f, BackAisle), Spot(floor, -4.4f, FrontAisle) };
        var decoy = go.AddComponent<SniperDecoy>();
        decoy.Init(this, spots[Random.Range(0, spots.Length)], accent);
        Decoys.Add(decoy);
    }

    // ---------------------------------------------------------------- walk graph

    public class Node
    {
        public Vector3 Pos;
        public int Floor;
        /// <summary>Inside the elevator shaft: only step here when the car is waiting.</summary>
        public bool Lift;
        public readonly List<Node> Links = new List<Node>();
    }

    public const float BackAisle = -3.4f, FrontAisle = 5.2f, Hall = LiftZ;
    public readonly List<Node> Nodes = new List<Node>();

    void BuildNodes()
    {
        Node below = null, liftBelow = null;
        for (int f = 0; f < Floors; f++)
        {
            Node[] Row(float z, params float[] xs)
            {
                var row = new Node[xs.Length];
                for (int i = 0; i < xs.Length; i++)
                {
                    row[i] = Add(xs[i], f, z);
                    if (i > 0) Link(row[i - 1], row[i]);
                }
                return row;
            }
            var back = Row(BackAisle, -10f, -3f, 0f, 6.45f, LiftX, 10f);
            var front = Row(FrontAisle, -10f, -4.4f, 0f, 4.4f, 10f);
            var hall = Row(Hall, -3f, 3f, 6.45f);
            Link(back[0], front[0]); Link(back[2], front[2]); Link(back[5], front[4]);
            Link(back[1], hall[0]); Link(back[3], hall[2]);

            if (below != null) // top of the flight from the floor below
            {
                var top = Add(StairX1, f, Hall);
                Link(below, top);
                Link(top, hall[0]);
            }
            if (f < Floors - 1)
            {
                var foot = Add(-10.2f, f, Hall);
                below = Add(StairX0, f, Hall);
                Link(back[0], foot);
                Link(foot, below);
            }

            var car = Add(LiftX, f, LiftZ);
            car.Lift = true;
            Link(back[4], car);
            if (liftBelow != null) Link(liftBelow, car);
            liftBelow = car;
        }
    }

    Node Add(float x, int floor, float z)
    {
        var n = new Node { Pos = new Vector3(x, floor * FloorHeight, z), Floor = floor };
        Nodes.Add(n);
        return n;
    }

    static void Link(Node a, Node b) { a.Links.Add(b); b.Links.Add(a); }

    /// <summary>The node closest to a local position (feet height). Height counts extra, so other floors never win.</summary>
    public Node Nearest(Vector3 local)
    {
        Node best = null; float bestD = float.MaxValue;
        foreach (var n in Nodes)
        {
            var d = n.Pos - local; d.y *= 2f;
            if (d.sqrMagnitude < bestD) { bestD = d.sqrMagnitude; best = n; }
        }
        return best;
    }

    public Node Spot(int floor, float x, float z) => Nearest(new Vector3(x, floor * FloorHeight, z));

    /// <summary>Shortest walk between two nodes, both included.</summary>
    public List<Node> FindPath(Node from, Node to, bool useLift)
    {
        var cost = new Dictionary<Node, float> { { from, 0f } };
        var via = new Dictionary<Node, Node>();
        var open = new List<Node> { from };
        while (open.Count > 0)
        {
            var n = open[0];
            foreach (var o in open) if (cost[o] < cost[n]) n = o;
            if (n == to) break;
            open.Remove(n);
            foreach (var next in n.Links)
            {
                if (next.Lift && !useLift && next != to) continue;
                float c = cost[n] + (n.Lift && next.Lift ? 1f : Vector3.Distance(n.Pos, next.Pos));
                if (cost.TryGetValue(next, out float known) && known <= c) continue;
                cost[next] = c;
                via[next] = n;
                if (!open.Contains(next)) open.Add(next);
            }
        }
        var path = new List<Node> { to };
        while (path[0] != from && via.TryGetValue(path[0], out var prev)) path.Insert(0, prev);
        return path;
    }

    /// <summary>A world position in this tower's local space, as feet.</summary>
    public Vector3 Local(Vector3 world) => transform.InverseTransformPoint(world);
}

/// <summary>
/// The elevator. It comes when its player walks up to a closed door; inside, jump rides up a floor and
/// crouch rides down. The doors hide the rider, but the lamps over them show the rival where it is going.
/// Left alone, it wanders between floors by itself.
/// </summary>
public class SniperLift : MonoBehaviour
{
    enum State { Open, Closing, Moving, Opening }

    const float Speed = 4.5f, DoorTime = 0.4f;
    static readonly Color HereLamp = new Color(0.3f, 1f, 0.45f), ComingLamp = new Color(1f, 0.7f, 0.15f), OffLamp = new Color(0.3f, 0.08f, 0.06f);

    /// <summary>The only person who uses this elevator.</summary>
    public Sniper Player;
    public int Floor { get; private set; }
    /// <summary>Waiting at Floor with its doors open.</summary>
    public bool Ready => state == State.Open;

    SniperTower tower;
    State state = State.Open;
    int target;
    float open = 1f, idle = 6f;
    readonly Transform[] leaves = new Transform[SniperTower.Floors * 2];
    readonly Collider[] blockers = new Collider[SniperTower.Floors];
    readonly Renderer[] lamps = new Renderer[SniperTower.Floors];

    public void Build(SniperTower t)
    {
        tower = t;
        const float half = SniperTower.LiftHalf;
        var steel = new Color(0.55f, 0.57f, 0.6f);
        Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.1f, 0), new Vector3(half * 2f - 0.02f, 0.2f, 2.1f), new Color(0.3f, 0.3f, 0.34f), "CarFloor"), 0.3f);
        Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(0, 2.75f, 0), new Vector3(half * 2f - 0.02f, 0.1f, 2.1f), steel, "CarRoof"), 0.6f, 0.5f);
        Make.Glow(PrimitiveType.Cube, transform, new Vector3(0, 2.68f, 0), new Vector3(1.2f, 0.04f, 1.2f), new Color(1f, 0.95f, 0.85f), "CarLight");

        const float x = SniperTower.LiftX, z = SniperTower.HallZ;
        for (int f = 0; f < SniperTower.Floors; f++)
        {
            float y = f * SniperTower.FloorHeight, head = SniperTower.FloorHeight - 0.3f - SniperTower.DoorHeight;
            var above = new Vector3(x, y + SniperTower.DoorHeight + head / 2f, z);
            Make.Look(Make.Prim(PrimitiveType.Cube, tower.transform, above, new Vector3(half * 2f, head, 0.2f), new Color(0.86f, 0.85f, 0.82f), "Header"), 0.15f);
            lamps[f] = Make.Glow(PrimitiveType.Cube, tower.transform, above + new Vector3(0, -0.15f, 0.13f), new Vector3(0.9f, 0.22f, 0.06f), OffLamp, "FloorLamp").GetComponent<Renderer>();
            for (int s = 0; s < 2; s++)
                leaves[f * 2 + s] = Make.Look(Make.Prim(PrimitiveType.Cube, tower.transform, new Vector3(x, y + SniperTower.DoorHeight / 2f, z + 0.05f), new Vector3(half, SniperTower.DoorHeight, 0.08f), steel, "Door", collider: false), 0.6f, 0.4f).transform;

            var block = new GameObject("DoorBlock");
            block.transform.SetParent(tower.transform, false);
            block.transform.localPosition = new Vector3(x, y + SniperTower.DoorHeight / 2f, z + 0.05f);
            var box = block.AddComponent<BoxCollider>();
            box.size = new Vector3(half * 2f, SniperTower.DoorHeight, 0.1f);
            blockers[f] = box;
        }
        Refresh();
    }

    /// <summary>Fully inside the car. While the doors are open that means clear of the doorway too.</summary>
    public bool Holds(Sniper p)
    {
        var d = transform.InverseTransformPoint(p.Feet);
        return Mathf.Abs(d.x) < SniperTower.LiftHalf && Mathf.Abs(d.y) < 0.6f && d.z < (state == State.Open ? 0.64f : 1.1f);
    }

    /// <summary>The player is waiting at a door the car isn't behind.</summary>
    public bool Called { get; private set; }

    /// <summary>The rider pressed up (+1) or down (-1). More presses on the way go further.</summary>
    public void Ride(int direction)
    {
        if (state == State.Opening) return;
        int next = Mathf.Clamp(target + direction, 0, SniperTower.Floors - 1);
        if (state == State.Moving && (next * SniperTower.FloorHeight - transform.localPosition.y) * direction < 0f) return; // too late to turn round
        if (next != target) SetTarget(next);
    }

    void SetTarget(int floor)
    {
        target = floor;
        if (state == State.Open)
        {
            state = State.Closing;
            blockers[Floor].enabled = true;
        }
        Refresh();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        var at = tower.Local(Player.Feet) - new Vector3(SniperTower.LiftX, 0, SniperTower.HallZ);
        bool atDoor = Player.Alive && Mathf.Abs(at.x) < 1.5f && at.z > -0.6f && at.z < 1.9f;
        int playerFloor = Mathf.Clamp(Mathf.RoundToInt(at.y / SniperTower.FloorHeight), 0, SniperTower.Floors - 1);
        bool rider = Holds(Player);
        Called = atDoor && !(state == State.Open && Floor == playerFloor);

        switch (state)
        {
            case State.Open:
                if (rider || (atDoor && playerFloor == Floor)) { idle = Random.Range(7f, 14f); break; }
                if (atDoor) { SetTarget(playerFloor); break; }
                idle -= dt;
                if (idle <= 0f)
                {
                    idle = Random.Range(7f, 14f);
                    SetTarget((Floor + Random.Range(1, SniperTower.Floors)) % SniperTower.Floors);
                }
                break;

            case State.Closing:
                open = Mathf.Max(0f, open - dt / DoorTime);
                Refresh();
                if (open <= 0f) state = State.Moving;
                break;

            case State.Moving:
                float y = transform.localPosition.y, to = Mathf.MoveTowards(y, target * SniperTower.FloorHeight, Speed * dt);
                var step = Vector3.up * (to - y);
                // Lift the rider out of the way first when rising; lower the floor first when sinking.
                if (rider && to > y) Player.Carry(step);
                transform.localPosition += step;
                Physics.SyncTransforms();
                if (rider && to < y) Player.Carry(step);
                if (Mathf.Abs(to - target * SniperTower.FloorHeight) < 0.001f)
                {
                    Floor = target;
                    state = State.Opening;
                    Refresh();
                    Sfx.Play(Sound.Ding, 0.4f);
                }
                break;

            case State.Opening:
                open = Mathf.Min(1f, open + dt / DoorTime);
                Refresh();
                if (open < 1f) break;
                blockers[Floor].enabled = false;
                state = State.Open;
                break;
        }
    }

    /// <summary>Doors and lamps. Only the doors in front of the car ever open.</summary>
    void Refresh()
    {
        for (int f = 0; f < SniperTower.Floors; f++)
        {
            float shut = f == Floor ? 1f - open : 1f, width = Mathf.Max(0.04f, SniperTower.LiftHalf * shut);
            for (int s = 0; s < 2; s++)
            {
                var leaf = leaves[f * 2 + s];
                float side = s == 0 ? -1f : 1f;
                leaf.localPosition = new Vector3(SniperTower.LiftX + side * (SniperTower.LiftHalf - width / 2f), leaf.localPosition.y, leaf.localPosition.z);
                leaf.localScale = new Vector3(width, leaf.localScale.y, leaf.localScale.z);
            }
            blockers[f].enabled = f != Floor || state != State.Open;
            lamps[f].material.color = f == Floor && target == Floor ? HereLamp : f == target ? ComingLamp : OffLamp;
        }
    }
}

/// <summary>A window pane: bullets go straight through, and it bursts.</summary>
public class SniperGlass : MonoBehaviour
{
    public Vector3 Size;

    public void Shatter(Vector3 at, Vector3 dir)
    {
        var parent = GetComponentInParent<Scenario>().transform;
        var shard = new Color(0.72f, 0.86f, 0.95f, 0.45f); // small and faint: the shooter's own window breaks right in their face
        Fx.Burst(parent, at, shard, 14, 6f, 0.06f, 0.8f, 14f, glow: true, bias: dir);
        for (int i = 0; i < 16; i++) // the rest of the pane drops where it stood
        {
            var spot = transform.TransformPoint(Vector3.Scale(Size, new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(-0.45f, 0.45f), Random.Range(-0.45f, 0.45f))));
            Fx.Burst(parent, spot, shard, 1, 1.5f, 0.1f, 1f, 14f, glow: true, bias: dir * 0.5f);
        }
        Sfx.Play(Sound.Glass, 0.6f);
        gameObject.SetActive(false); // at once, so the same frame's other shot doesn't break it again
        Destroy(gameObject);
    }
}

/// <summary>
/// An office robot in the player's colours: from across the gap it passes for the player, but through a
/// scope the square head gives it away. Shooting one only wastes a bullet. It gets back up.
/// </summary>
public class SniperDecoy : MonoBehaviour
{
    const float WalkSpeed = 1.9f, DownTime = 7f;

    public bool Down => down > 0f;
    /// <summary>Chest height, for anyone fooled into aiming at it.</summary>
    public Vector3 Chest => transform.position + Vector3.up * 1.2f;

    SniperTower.Node from, to;
    Transform rig, legL, legR;
    Collider target;
    float along, pause, down, phase, fall;

    public void Init(SniperTower tower, SniperTower.Node start, Color shirt)
    {
        from = to = start;
        transform.localPosition = start.Pos;
        var trigger = gameObject.AddComponent<CapsuleCollider>();
        trigger.isTrigger = true; // can be shot, but never blocks anyone's way
        target = trigger;
        trigger.height = 1.95f; trigger.radius = 0.36f; trigger.center = new Vector3(0, 0.98f, 0);

        rig = new GameObject("Rig").transform;
        rig.SetParent(transform, false);
        var dark = new Color(0.18f, 0.2f, 0.24f);
        legL = Leg(-0.14f, dark);
        legR = Leg(0.14f, dark);
        Make.Look(Make.Prim(PrimitiveType.Capsule, rig, new Vector3(0, 1.2f, 0), new Vector3(0.74f, 0.5f, 0.56f), shirt, "Torso", false), 0.3f);
        Make.Look(Make.Prim(PrimitiveType.Cube, rig, new Vector3(0, 1.76f, 0), new Vector3(0.46f, 0.36f, 0.4f), new Color(0.8f, 0.82f, 0.85f), "Head", false), 0.6f, 0.4f);
        Make.Glow(PrimitiveType.Cube, rig, new Vector3(0, 1.78f, 0.2f), new Vector3(0.34f, 0.12f, 0.03f), new Color(0.3f, 1f, 0.9f), "Eyes");
        Make.Prim(PrimitiveType.Cylinder, rig, new Vector3(0, 2.05f, 0), new Vector3(0.03f, 0.12f, 0.03f), dark, "Antenna", false);
    }

    Transform Leg(float x, Color c)
    {
        var hip = new GameObject("Hip").transform;
        hip.SetParent(rig, false);
        hip.localPosition = new Vector3(x, 0.85f, 0);
        Make.Prim(PrimitiveType.Cube, hip, new Vector3(0, -0.42f, 0), new Vector3(0.2f, 0.85f, 0.24f), c, "Leg", false);
        return hip;
    }

    public void Shot(Vector3 at, Vector3 dir)
    {
        var parent = GetComponentInParent<Scenario>().transform;
        Fx.Burst(parent, at, new Color(1f, 0.85f, 0.4f), 16, 7f, 0.07f, 0.5f, 10f, glow: true, bias: -dir * 0.5f);
        Fx.Burst(parent, at, new Color(0.5f, 0.52f, 0.56f), 6, 4f, 0.12f, 0.8f, 14f, bias: dir);
        Sfx.Play(Sound.Clash, 0.35f, 1.6f);
        down = DownTime;
        target.enabled = false; // later bullets fly over it
    }

    void Update()
    {
        float dt = Time.deltaTime;
        down -= dt;
        fall = Mathf.MoveTowards(fall, Down ? 1f : 0f, dt * (Down ? 3.5f : 1.2f));
        rig.localRotation = Quaternion.Euler(-88f * fall * fall, 0, 0);
        if (fall > 0f) return;
        target.enabled = true;

        pause -= dt;
        bool walking = pause <= 0f;
        if (walking)
        {
            along += WalkSpeed * dt;
            float length = Vector3.Distance(from.Pos, to.Pos);
            if (along >= length) Next();
            else
            {
                transform.localPosition = Vector3.Lerp(from.Pos, to.Pos, along / length);
                var d = to.Pos - from.Pos; d.y = 0f;
                transform.localRotation = Quaternion.RotateTowards(transform.localRotation, Quaternion.LookRotation(d), 300f * dt);
            }
        }
        phase += dt * 7f;
        float swing = walking ? Mathf.Sin(phase) * 28f : 0f;
        legL.localRotation = Quaternion.Euler(swing, 0, 0);
        legR.localRotation = Quaternion.Euler(-swing, 0, 0);
    }

    void Next()
    {
        var previous = from;
        from = to;
        transform.localPosition = from.Pos;
        along = 0f;
        // Wander, turning back only at dead ends. Robots take the stairs, never the elevator.
        int options = 0;
        foreach (var n in from.Links)
            if (!n.Lift && n != previous && Random.Range(0, ++options) == 0) to = n;
        if (options == 0) to = previous;
        if (Random.value < 0.3f) pause = Random.Range(0.6f, 3f);
    }
}

/// <summary>Jumps between colours at random: TV screens, monitors, server lights.</summary>
public class SniperBlinker : MonoBehaviour
{
    public Color[] Colors;
    public float Min = 0.2f, Max = 1f;
    Renderer rend;
    float timer;

    void Start() => rend = GetComponent<Renderer>();

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Random.Range(Min, Max);
        rend.material.color = Colors[Random.Range(0, Colors.Length)];
    }
}

public class SniperSpinner : MonoBehaviour
{
    public float DegreesPerSecond = 90f;
    void Update() => transform.Rotate(0f, DegreesPerSecond * Time.deltaTime, 0f);
}
