using System.Collections.Generic;
using UnityEngine;
using static WalkGraph;

/// <summary>
/// One player's castle in Archery Duel. Built in local space: +Z faces the rival castle, X runs along the
/// wall, Y = 0 is the ground. Left and right halves are the same.
///
///   courtyard  behind the wall: out of sight, except through the gate and the windows
///   gallery    under the wall walk: a gate in the middle and two windows on either side
///   wall walk  on top of the wall, with gaps between the merlons to shoot through
///   towers     one at each end, a flight of stairs above the walk
/// </summary>
public class ArcheryFort : MonoBehaviour
{
    public const float HalfWidth = 14.2f, FrontZ = 5f, BackZ = -7f, WallTop = 4f, TowerTop = 7f;
    const float WalkZ = 2.2f, WallZ = 4.2f, ParapetZ = 4.5f, TowerX = 9f, TowerZ = 1f, SillHeight = 0.75f, MerlonHeight = 2.1f, GateHalf = 1.6f, GateTop = 3.2f;
    // Lower stairs: ground to wall walk. Upper stairs: wall walk to tower. Both climb outwards.
    const float LowX0 = 1.9f, LowX1 = 7.2f, LowZ0 = 0.9f, LowZ1 = WalkZ, HighX0 = TowerX, HighX1 = 12.9f, HighZ0 = -0.5f, HighZ1 = 0.9f;
    const float LowZ = (LowZ0 + LowZ1) / 2f, HighZ = (HighZ0 + HighZ1) / 2f;
    const int IgnoreRaycastLayer = 2;

    static readonly Color Stone = new Color(0.66f, 0.63f, 0.58f), DarkStone = new Color(0.47f, 0.45f, 0.43f), Dirt = new Color(0.55f, 0.45f, 0.33f);
    static readonly Color Wood = new Color(0.45f, 0.3f, 0.18f), Iron = new Color(0.25f, 0.26f, 0.29f), Straw = new Color(0.86f, 0.7f, 0.34f), Gold = new Color(0.95f, 0.75f, 0.25f);

    public readonly WalkGraph Graph = new WalkGraph();
    /// <summary>Everywhere with a view of the rival castle.</summary>
    public readonly List<Node> Spots = new List<Node>();
    public readonly List<ArcherySquire> Squires = new List<ArcherySquire>();
    Color accent;

    public void Build(int index)
    {
        accent = Make.PlayerColors[index];
        BuildWall();
        BuildGate();
        for (int s = -1; s <= 1; s += 2)
        {
            BuildStairs(s);
            BuildTower(s);
        }
        BuildYard();
        BuildKeep();
        BuildNodes();
        foreach (int spot in new[] { 0, 5, 9 }) SpawnSquire(Spots[(spot + Random.Range(0, 3)) % Spots.Count]);
    }

    /// <summary>A world position in this castle's local space.</summary>
    public Vector3 Local(Vector3 world) => transform.InverseTransformPoint(world);

    /// <summary>Whether a local position is somewhere the owner can walk up to.</summary>
    public static bool Holds(Vector3 local) => Mathf.Abs(local.x) < HalfWidth && local.z > BackZ - 0.1f && local.z < ParapetZ + 0.1f;

    // ---------------------------------------------------------------- building blocks

    /// <summary>A box given by its edges, in any order (so x can be mirrored).</summary>
    GameObject Block(float x0, float x1, float y0, float y1, float z0, float z1, Color c, string name, bool collider = true) =>
        Make.Look(Make.Prim(PrimitiveType.Cube, transform, new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2f, new Vector3(Mathf.Abs(x1 - x0), y1 - y0, z1 - z0), c, name, collider), 0.08f);

    /// <summary>Solid but unseen: what people really stand on and bump into around the stairs.</summary>
    void Hidden(float x0, float x1, float y0, float y1, float z0, float z1) =>
        Block(x0, x1, y0, y1, z0, z1, Stone, "Hidden").GetComponent<Renderer>().enabled = false;

    /// <summary>Stops people but not arrows.</summary>
    void InvisibleWall(float x0, float x1, float z0, float z1)
    {
        const float top = 14f;
        var go = new GameObject("InvisibleWall") { layer = IgnoreRaycastLayer };
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(x0 + x1, top, z0 + z1) / 2f;
        go.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, top, z1 - z0);
    }

    /// <summary>A few odd stones standing out of a wall that faces +Z.</summary>
    void Masonry(float x0, float x1, float y0, float y1, float z, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float w = Random.Range(0.35f, 0.7f), h = Random.Range(0.18f, 0.3f), x = Random.Range(x0 + w, x1 - w), y = Random.Range(y0 + h, y1 - h);
            Make.NoShadow(Block(x - w / 2f, x + w / 2f, y - h / 2f, y + h / 2f, z - 0.05f, z + 0.03f, Make.Vary(Stone, 0.22f), "Stone", false));
        }
    }

    /// <summary>Cloth in the player's colour with a gold device, hanging on a wall that faces +Z.</summary>
    void Banner(float x, float top, float z, float width, float length)
    {
        Block(x - width / 2f, x + width / 2f, top - length, top, z, z + 0.05f, accent, "Banner", false);
        Block(x - width / 2f - 0.1f, x + width / 2f + 0.1f, top - 0.05f, top + 0.05f, z - 0.02f, z + 0.1f, Wood, "Rod", false);
        var device = Block(x - width * 0.2f, x + width * 0.2f, top - length * 0.45f - width * 0.2f, top - length * 0.45f + width * 0.2f, z + 0.04f, z + 0.07f, Gold, "Device", false);
        device.transform.localRotation = Quaternion.Euler(0, 0, 45);
    }

    /// <summary>A row of teeth along X with a sill between them, on the front edge of a roof or walkway.</summary>
    void Battlement(float x0, float x1, float y, params float[] teeth)
    {
        Block(x0, x1, y, y + SillHeight, ParapetZ, FrontZ, Stone, "Sill");
        for (int i = 0; i < teeth.Length; i += 2)
        {
            Block(teeth[i], teeth[i + 1], y + SillHeight, y + MerlonHeight, ParapetZ, FrontZ, Make.Vary(Stone, 0.06f), "Merlon");
            Block(teeth[i] - 0.06f, teeth[i + 1] + 0.06f, y + MerlonHeight, y + MerlonHeight + 0.14f, ParapetZ - 0.06f, FrontZ + 0.06f, DarkStone, "Cap");
        }
    }

    // ---------------------------------------------------------------- front

    void BuildWall()
    {
        Block(-TowerX, TowerX, WallTop - 0.4f, WallTop, WalkZ, FrontZ, DarkStone, "Walk");
        Block(-TowerX, TowerX, WallTop - 0.14f, WallTop + 0.06f, FrontZ, FrontZ + 0.1f, DarkStone, "Ledge", false);
        for (int s = -1; s <= 1; s += 2)
        {
            // Ground level: a thick wall with two windows. The strips are split by the piers between them.
            Block(s * GateHalf, s * TowerX, 0, SillHeight, WallZ, FrontZ, Stone, "Wall");
            Block(s * GateHalf, s * TowerX, 2.5f, WallTop - 0.4f, WallZ, FrontZ, Stone, "Wall");
            Block(s * GateHalf, s * 3.3f, SillHeight, 2.5f, WallZ, FrontZ, Stone, "Pier");
            Block(s * 4.7f, s * 6.3f, SillHeight, 2.5f, WallZ, FrontZ, Stone, "Pier");
            Block(s * 7.7f, s * TowerX, SillHeight, 2.5f, WallZ, FrontZ, Stone, "Pier");
            Banner(s * 2.45f, 3.7f, FrontZ, 1f, 2.3f);
            Banner(s * 5.5f, 3.7f, FrontZ, 1f, 2.3f);
            Masonry(Mathf.Min(s * GateHalf, s * TowerX), Mathf.Max(s * GateHalf, s * TowerX), 0f, SillHeight, FrontZ, 5);
            Masonry(Mathf.Min(s * GateHalf, s * TowerX), Mathf.Max(s * GateHalf, s * TowerX), 2.6f, WallTop - 0.4f, FrontZ, 4);
            Torch(new Vector3(s * 5.5f, 1.7f, WallZ - 0.12f), s > 0);
        }
        Battlement(-TowerX, TowerX, WallTop, -9f, -7.75f, -6.25f, -4.95f, -3.45f, -2.15f, -0.65f, 0.65f, 2.15f, 3.45f, 4.95f, 6.25f, 7.75f, 9f);

        InvisibleWall(-HalfWidth, HalfWidth, ParapetZ, FrontZ);
        InvisibleWall(-HalfWidth, HalfWidth, BackZ - 0.4f, BackZ);
        for (int s = -1; s <= 1; s += 2)
            InvisibleWall(Mathf.Min(s * HalfWidth, s * (HalfWidth + 0.4f)), Mathf.Max(s * HalfWidth, s * (HalfWidth + 0.4f)), BackZ, FrontZ);
    }

    void Torch(Vector3 pos, bool lit)
    {
        Make.NoShadow(Block(pos.x - 0.05f, pos.x + 0.05f, pos.y - 0.4f, pos.y, pos.z - 0.05f, pos.z + 0.05f, Wood, "Torch", false));
        Make.Glow(PrimitiveType.Sphere, transform, pos + Vector3.up * 0.12f, new Vector3(0.16f, 0.3f, 0.16f), new Color(1f, 0.6f, 0.2f), "Flame").AddComponent<ArcheryFlame>();
        if (lit) Make.Lamp(transform, pos + new Vector3(0, 0.3f, -0.9f), new Color(1f, 0.62f, 0.3f), 9f, 0.8f);
    }

    void BuildGate()
    {
        Block(-GateHalf, GateHalf, GateTop, WallTop - 0.4f, WallZ, FrontZ, Stone, "Lintel");
        for (int s = -1; s <= 1; s += 2) Block(s * GateHalf, s * (GateHalf + 0.25f), 0, GateTop + 0.2f, FrontZ, FrontZ + 0.12f, DarkStone, "Jamb", false);
        Block(-GateHalf - 0.25f, GateHalf + 0.25f, GateTop, GateTop + 0.3f, FrontZ, FrontZ + 0.12f, DarkStone, "Jamb", false);

        var portcullis = new GameObject("Portcullis").AddComponent<ArcheryPortcullis>();
        portcullis.transform.SetParent(transform, false);
        portcullis.transform.localPosition = new Vector3(0, 0, 4.75f);
        portcullis.Build(GateHalf, GateTop, Iron);
    }

    // ---------------------------------------------------------------- stairs and towers

    void BuildStairs(int s)
    {
        Block(s * LowX1, s * TowerX, WallTop - 0.4f, WallTop, HighZ0, LowZ1, DarkStone, "Landing");
        Block(s * (LowX1 + 0.05f), s * (LowX1 + 0.3f), 0, WallTop - 0.4f, HighZ0 + 0.05f, HighZ0 + 0.3f, Wood, "Post");
        Flight(s, LowX0, LowX1, 0f, WallTop, 0f, LowZ0, LowZ1, 12);
        Block(s * HighX0, s * HalfWidth, 0, WallTop - 0.3f, HighZ0, TowerZ, Stone, "Buttress");
        Block(s * HighX1, s * HalfWidth, WallTop - 0.3f, TowerTop, HighZ0, TowerZ, Stone, "Landing");
        Flight(s, HighX0, HighX1, WallTop, TowerTop, WallTop - 0.3f, HighZ0, HighZ1, 9);
    }

    /// <summary>Visible steps, over one smooth hidden ramp to walk on, with hidden boxes filling the space under it.</summary>
    void Flight(int s, float x0, float x1, float y0, float y1, float bottom, float z0, float z1, int steps)
    {
        float run = x1 - x0, rise = y1 - y0;
        for (int i = 0; i < steps; i++)
        {
            float x = x0 + i * run / steps, top = y0 + (i + 0.5f) * rise / steps;
            Block(s * x, s * (x + run / steps), bottom, top, z0, z1, i % 2 == 0 ? Stone : Make.Shade(Stone, 0.88f), "Step", false);
        }
        for (int i = 1; i < 5; i++)
            Hidden(s * (x0 + i * run / 5f), s * (x0 + (i + 1) * run / 5f), bottom, y0 + i * rise / 5f - 0.1f, z0, z1);

        var slope = Quaternion.Euler(0, 0, s * Mathf.Atan2(rise, run) * Mathf.Rad2Deg);
        var ramp = Make.Prim(PrimitiveType.Cube, transform, new Vector3(s * (x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f) - slope * Vector3.up * 0.15f,
                             new Vector3(Mathf.Sqrt(run * run + rise * rise), 0.3f, z1 - z0), Stone, "Ramp");
        ramp.transform.localRotation = slope;
        ramp.GetComponent<Renderer>().enabled = false;
    }

    void BuildTower(int s)
    {
        float inner = s * TowerX, outer = s * HalfWidth;
        Block(inner, outer, 0, TowerTop, TowerZ, FrontZ, Stone, "Tower");
        Block(inner, outer, TowerTop - 0.25f, TowerTop - 0.05f, FrontZ, FrontZ + 0.1f, DarkStone, "Ledge", false);
        Masonry(Mathf.Min(inner, outer), Mathf.Max(inner, outer), 0f, TowerTop - 0.4f, FrontZ, 12);
        Banner(s * 11.6f, 6.3f, FrontZ, 1.5f, 3.4f);
        float a = Mathf.Min(inner, outer), m = s * 11.6f, b = Mathf.Max(inner, outer);
        Battlement(a, b, TowerTop, a, a + 0.8f, m - 0.5f, m + 0.5f, b - 0.8f, b);
        Block(outer, s * (HalfWidth - 0.3f), TowerTop, TowerTop + 1.1f, HighZ0, ParapetZ, Stone, "Parapet");
        Block(inner, s * (TowerX + 0.3f), TowerTop, TowerTop + 1f, TowerZ, ParapetZ, Stone, "Parapet");
        Block(inner, s * 12.6f, TowerTop, TowerTop + 1f, TowerZ, TowerZ + 0.25f, Stone, "Parapet");

        // A pointed roof in the player's colour, on four posts.
        for (int i = 0; i < 4; i++)
        {
            float x = s * (i % 2 == 0 ? TowerX + 0.2f : HalfWidth - 0.2f), z = i < 2 ? TowerZ + 0.2f : FrontZ - 0.3f;
            Block(x - 0.1f, x + 0.1f, TowerTop, TowerTop + 3f, z - 0.1f, z + 0.1f, Wood, "Post");
        }
        for (int i = 0; i < 6; i++)
        {
            float half = 3.1f * (1f - i / 6f);
            Block(m - half, m + half, TowerTop + 3f + i * 0.55f, TowerTop + 3.56f + i * 0.55f, 3f - half * 0.85f, 3f + half * 0.85f, Make.Shade(accent, i % 2 == 0 ? 0.62f : 0.54f), "Roof");
        }
        Flag(new Vector3(m, TowerTop + 6.2f, 3f), 1.8f);
    }

    void Flag(Vector3 foot, float height)
    {
        Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, foot + Vector3.up * height / 2f, new Vector3(0.08f, height / 2f, 0.08f), Wood, "Pole", false), 0.2f);
        var flag = new GameObject("Flag").AddComponent<ArcheryFlag>();
        flag.transform.SetParent(transform, false);
        flag.transform.localPosition = foot + Vector3.up * (height - 0.35f);
        flag.Build(accent);
    }

    // ---------------------------------------------------------------- behind the wall

    void BuildYard()
    {
        Block(-HalfWidth, HalfWidth, -0.3f, 0, BackZ, FrontZ, Dirt, "Ground");
        Block(-HalfWidth - 0.4f, HalfWidth + 0.4f, 0, 5f, BackZ - 0.4f, BackZ, Stone, "BackWall");
        for (int s = -1; s <= 1; s += 2)
        {
            Block(s * HalfWidth, s * (HalfWidth + 0.4f), 0, 5f, BackZ, TowerZ, Stone, "SideWall");
            Block(s * 9.8f, s * 11.4f, 0, 0.9f, -6.6f, -5.7f, Straw, "Hay");
            Block(s * 11.5f, s * 13.1f, 0, 0.9f, -6.7f, -5.8f, Make.Shade(Straw, 0.93f), "Hay");
            Block(s * 10.7f, s * 12.2f, 0.9f, 1.75f, -6.6f, -5.7f, Make.Shade(Straw, 1.05f), "Hay");
            for (int i = 0; i < 3; i++)
                Make.Prim(PrimitiveType.Cylinder, transform, new Vector3(s * (4.6f + i * 0.85f), 0.55f, i == 1 ? -5.9f : -6.3f), new Vector3(0.75f, 0.55f, 0.75f), Make.Vary(Wood, 0.15f), "Barrel");
            Block(s * 13.4f, s * 14f, 0, 1.1f, -3.6f, -1.6f, Wood, "Crate");
        }
        // A hay wagon parked across the way in, so nobody can shoot through both gates into the yard.
        Block(-2.4f, 2.4f, 0.75f, 0.95f, -1.6f, -0.5f, Wood, "Wagon");
        Block(-2.4f, 2.4f, 0.95f, 1.4f, -0.58f, -0.5f, Make.Shade(Wood, 0.85f), "Wagon");
        Block(-2.2f, 2.2f, 0.95f, 2.2f, -1.55f, -0.6f, Straw, "Hay");
        Block(-1.5f, 1.4f, 2.2f, 2.55f, -1.4f, -0.75f, Make.Shade(Straw, 0.94f), "Hay");
        Block(-2.3f, 2.3f, 0, 0.75f, -1.2f, -0.9f, Make.Shade(Wood, 0.6f), "Axles");
        for (int i = 0; i < 4; i++)
            Make.Prim(PrimitiveType.Cylinder, transform, new Vector3(i % 2 == 0 ? -1.6f : 1.6f, 0.5f, i < 2 ? -0.42f : -1.68f), new Vector3(1f, 0.05f, 1f), Make.Shade(Wood, 0.7f), "Wheel", false)
                .transform.localRotation = Quaternion.Euler(90, 0, 0);
        // Practice butt against the back wall.
        for (int i = 0; i < 4; i++)
        {
            float d = 1.9f - i * 0.5f;
            var ring = Make.Prim(PrimitiveType.Cylinder, transform, new Vector3(0, 1.6f, BackZ + 0.12f + i * 0.02f), new Vector3(d, 0.1f, d), i == 3 ? Gold : i % 2 == 0 ? Straw : accent, "Butt", false);
            ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
        }
    }

    /// <summary>The castle proper: only a backdrop.</summary>
    void BuildKeep()
    {
        const float front = BackZ - 1.4f, back = front - 8f;
        Block(-7f, 7f, 0, 12f, back, front, Make.Shade(Stone, 0.92f), "Keep");
        for (int i = 0; i < 6; i++) Block(-7f + i * 2.52f, -5.6f + i * 2.52f, 12f, 13.1f, front - 0.6f, front + 0.1f, Stone, "Merlon", false);
        for (int i = 0; i < 4; i++) Block(-5.1f + i * 3.2f, -4.5f + i * 3.2f, 8.4f, 10f, front, front + 0.05f, new Color(0.13f, 0.12f, 0.13f), "Window", false);
        Banner(0f, 8.2f, front, 2f, 3f);
        for (int s = -1; s <= 1; s += 2)
        {
            Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, new Vector3(s * 8.2f, 8f, front - 1.6f), new Vector3(4.2f, 8f, 4.2f), Stone, "Turret"), 0.08f);
            for (int i = 0; i < 5; i++)
            {
                float d = 5f * (1f - i / 5f);
                Make.Look(Make.Prim(PrimitiveType.Cylinder, transform, new Vector3(s * 8.2f, 16.4f + i * 0.8f, front - 1.6f), new Vector3(d, 0.41f, d), Make.Shade(accent, i % 2 == 0 ? 0.62f : 0.54f), "Roof", false), 0.08f);
            }
        }
        Flag(new Vector3(0, 12f, front - 3f), 6f);
    }

    void SpawnSquire(Node start)
    {
        var go = new GameObject("Squire");
        go.transform.SetParent(transform, false);
        var squire = go.AddComponent<ArcherySquire>();
        squire.Init(start, accent);
        Squires.Add(squire);
    }

    // ---------------------------------------------------------------- walk graph

    void BuildNodes()
    {
        var yard = Graph.Add(new Vector3(0, 0, -3f), 0);
        var arch = Graph.Add(new Vector3(0, 0, LowZ), 0);
        var gate = Spot(0f, 0f, 3.4f);
        Link(arch, gate);
        Node leftGap = null;
        for (int s = -1; s <= 1; s += 2)
        {
            // Courtyard, and the gallery behind the windows. They also join under the landing.
            var barrels = Graph.Add(new Vector3(s * 4.2f, 0, -3f), 0);
            var under = Graph.Add(new Vector3(s * 8.1f, 0, -3f), 0);
            var corner = Graph.Add(new Vector3(s * 11.5f, 0, -3f), 0);
            Node near = Spot(s * 4f, 0f, 3.3f), far = Spot(s * 7f, 0f, 3.3f);
            var end = Graph.Add(new Vector3(s * 8.1f, 0, 3.2f), 0);
            Link(yard, barrels); Link(barrels, under); Link(under, corner);
            // Round the wagon to the gate and the stairs.
            var behind = Graph.Add(new Vector3(s * 3.2f, 0, -3f), 0);
            var round = Graph.Add(new Vector3(s * 3.2f, 0, 0.2f), 0);
            var before = Graph.Add(new Vector3(s * 0.9f, 0, 0.3f), 0);
            Link(barrels, behind); Link(behind, round); Link(round, before); Link(before, arch);
            Link(gate, near); Link(near, far); Link(far, end); Link(end, under);

            // Up to the wall walk, and along its gaps.
            var foot = Graph.Add(new Vector3(s * LowX0, 0, LowZ), 0);
            var top = Graph.Add(new Vector3(s * LowX1, WallTop, LowZ), 1);
            var landing = Graph.Add(new Vector3(s * 8.1f, WallTop, LowZ), 1);
            Node gap1 = Spot(s * 1.4f, WallTop, 3.6f), gap2 = Spot(s * 4.2f, WallTop, 3.6f), gap3 = Spot(s * 7f, WallTop, 3.6f);
            Link(arch, foot); Link(foot, top); Link(top, landing); Link(landing, gap3); Link(gap3, gap2); Link(gap2, gap1);
            if (leftGap != null) Link(leftGap, gap1);
            leftGap = gap1;

            // Up to the tower.
            var turn = Graph.Add(new Vector3(s * 8.1f, WallTop, HighZ), 1);
            var highFoot = Graph.Add(new Vector3(s * HighX0, WallTop, HighZ), 1);
            var highTop = Graph.Add(new Vector3(s * HighX1, TowerTop, HighZ), 2);
            var door = Graph.Add(new Vector3(s * 13.25f, TowerTop, HighZ), 2);
            var inside = Graph.Add(new Vector3(s * 13.25f, TowerTop, 2.4f), 2);
            Node outer = Spot(s * 12.75f, TowerTop, 3.8f), inner = Spot(s * 10.45f, TowerTop, 3.8f);
            Link(landing, turn); Link(turn, highFoot); Link(highFoot, highTop); Link(highTop, door); Link(door, inside);
            Link(inside, outer); Link(outer, inner);
        }
    }

    /// <summary>A node with a view.</summary>
    Node Spot(float x, float y, float z)
    {
        var n = Graph.Add(new Vector3(x, y, z), y >= TowerTop ? 2 : y >= WallTop ? 1 : 0);
        Spots.Add(n);
        return n;
    }
}

/// <summary>
/// The gate's iron grille: starts down, then goes up and down by itself. Arrows fit through, with luck. There's a walkway
/// right above the gate, so whatever has gone up past the lintel is cut off rather than sticking out there.
/// </summary>
public class ArcheryPortcullis : MonoBehaviour
{
    const float Raised = 2.9f, Speed = 1.1f, Spacing = 0.8f, Lowest = 0.45f;
    readonly Transform[] uprights = new Transform[6], rungs = new Transform[4];
    float top, lift, timer;
    bool up;

    public void Build(float halfWidth, float gateTop, Color iron)
    {
        top = gateTop;
        Transform Bar(Vector3 pos, Vector3 size) => Make.Look(Make.Prim(PrimitiveType.Cube, transform, pos, size, iron, "Bar"), 0.4f, 0.5f).transform;
        for (int i = 0; i < uprights.Length; i++) uprights[i] = Bar(new Vector3(-1.4f + i * 0.56f, 0, 0), new Vector3(0.11f, 1f, 0.09f));
        for (int i = 0; i < rungs.Length; i++) rungs[i] = Bar(Vector3.zero, new Vector3(halfWidth * 2f, 0.1f, 0.07f));
        timer = Random.Range(6f, 12f);
        Refresh();
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer = Random.Range(8f, 15f);
            up = !up;
            Sfx.Play(Sound.Crumble, 0.15f, 0.7f);
        }
        float target = up ? Raised : 0f;
        if (lift == target) return;
        lift = Mathf.MoveTowards(lift, target, Speed * Time.deltaTime);
        Refresh();
    }

    void Refresh()
    {
        foreach (var bar in uprights)
        {
            bar.localPosition = new Vector3(bar.localPosition.x, (lift + top) / 2f, 0);
            bar.localScale = new Vector3(bar.localScale.x, top - lift, bar.localScale.z);
        }
        for (int i = 0; i < rungs.Length; i++)
        {
            float y = lift + Lowest + i * Spacing;
            rungs[i].localPosition = new Vector3(0, y, 0);
            rungs[i].gameObject.SetActive(y < top);
        }
    }

    /// <summary>An arrow hit a bar.</summary>
    public void Clang(Vector3 at, Vector3 normal)
    {
        Fx.Burst(GetComponentInParent<Scenario>().transform, at, new Color(1f, 0.8f, 0.4f), 10, 5f, 0.05f, 0.35f, 10f, glow: true, bias: normal);
        Sfx.Play(Sound.Clash, 0.3f, 1.8f);
    }
}

/// <summary>A pennant of short cloths hinged one after the other, rippling in the wind.</summary>
public class ArcheryFlag : MonoBehaviour
{
    readonly Transform[] hinges = new Transform[4];
    float phase;

    public void Build(Color c)
    {
        phase = Random.value * 10f;
        var parent = transform;
        for (int i = 0; i < hinges.Length; i++)
        {
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(parent, false);
            hinge.localPosition = new Vector3(i == 0 ? 0f : 0.42f, 0, 0);
            Make.Prim(PrimitiveType.Cube, hinge, new Vector3(0.21f, 0, 0), new Vector3(0.43f, 0.66f - i * 0.13f, 0.03f), i % 2 == 0 ? c : Color.Lerp(c, Color.white, 0.75f), "Cloth", false);
            hinges[i] = parent = hinge;
        }
    }

    void Update()
    {
        for (int i = 0; i < hinges.Length; i++)
            hinges[i].localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 5f - i * 1.1f + phase) * (8f + i * 7f), 0);
    }
}

/// <summary>Makes a flame lick up and down.</summary>
public class ArcheryFlame : MonoBehaviour
{
    Vector3 full;
    float seed;

    void Start() { full = transform.localScale; seed = Random.value * 100f; }

    void Update()
    {
        float n = Mathf.PerlinNoise(seed, Time.time * 7f);
        transform.localScale = new Vector3(full.x * (1.15f - n * 0.3f), full.y * (0.7f + n * 0.6f), full.z * (1.15f - n * 0.3f));
    }
}

/// <summary>
/// A squire in the player's colours: easy to mistake for the archer, but for the steel helmet and the
/// shield. Hitting one only wastes an arrow. They get back up.
/// </summary>
public class ArcherySquire : WalkingDecoy
{
    protected override void Dress(Color shirt)
    {
        var steel = new Color(0.72f, 0.74f, 0.78f);
        Make.Look(Make.Prim(PrimitiveType.Capsule, Rig, new Vector3(0, 1.2f, 0), new Vector3(0.74f, 0.5f, 0.56f), shirt, "Tabard", false), 0.1f);
        Make.Look(Make.Prim(PrimitiveType.Cylinder, Rig, new Vector3(0, 1.8f, 0), new Vector3(0.42f, 0.2f, 0.42f), steel, "Helmet", false), 0.6f, 0.5f);
        Make.Prim(PrimitiveType.Cube, Rig, new Vector3(0, 1.84f, 0.2f), new Vector3(0.3f, 0.05f, 0.05f), new Color(0.05f, 0.05f, 0.06f), "Slit", false);
        Make.Look(Make.Prim(PrimitiveType.Cube, Rig, new Vector3(-0.42f, 1.15f, 0.14f), new Vector3(0.08f, 0.8f, 0.55f), Color.Lerp(shirt, Color.white, 0.8f), "Shield", false), 0.3f);
        Make.Look(Make.Prim(PrimitiveType.Cube, Rig, new Vector3(-0.47f, 1.15f, 0.14f), new Vector3(0.03f, 0.8f, 0.14f), shirt, "Stripe", false), 0.3f);
    }

    protected override void Struck(Vector3 at, Vector3 dir)
    {
        Fx.Burst(GetComponentInParent<Scenario>().transform, at, new Color(1f, 0.85f, 0.4f), 12, 6f, 0.06f, 0.4f, 10f, glow: true, bias: -dir * 0.5f);
        Sfx.Play(Sound.Clash, 0.35f, 1.5f);
    }
}
