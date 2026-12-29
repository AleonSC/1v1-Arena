using System.Collections.Generic;
using UnityEngine;
using static WalkGraph;

/// <summary>
/// One player's skyscraper in Sniper Showdown: four open floors behind big windows, joined by stairs
/// and an elevator, with decoys and moving clutter inside. Built in local space: +Z faces the rival
/// tower, X runs along the facade, Y = 0 is the lowest open floor.
///
/// Every floor shares one skeleton, so the furniture can change without blocking anyone:
///   back strip (behind HallZ): stairs on the left, a hidden hallway, the elevator on the right
///   back aisle, front aisle (by the windows), and cross aisles at X = -10, 0 and 10.
/// Graph describes that skeleton for the bot and the decoys.
/// </summary>
public class SniperTower : MonoBehaviour
{
    public const int Floors = 4;
    public const float FloorHeight = 4f, HalfWidth = 11f, FrontZ = 6.5f, BackZ = -6.5f;
    public const float LiftX = 8.7f, LiftZ = -5.45f, LiftHalf = 1.1f, HallZ = -4.3f, DoorHeight = 2.6f, SillHeight = 0.7f;
    const float StairX0 = -9.4f, StairX1 = -3.8f, HoleX0 = -7.9f, StairZ1 = -4.4f, Top = Floors * FloorHeight;

    /// <summary>Glass and shades get layers of their own (Unity's built-in "Water" and "UI"), so sight lines and bullets can skip them.</summary>
    const int GlassLayer = 4, IgnoreRaycastLayer = 2;
    public const int ShadeLayer = 5;
    public const int GlassMask = 1 << GlassLayer, ShadeMask = 1 << ShadeLayer;
    /// <summary>What stops a bullet.</summary>
    public const int SolidMask = ~(GlassMask | ShadeMask | 1 << IgnoreRaycastLayer);
    /// <summary>What stops a look.</summary>
    public const int SightMask = SolidMask | ShadeMask;

    public int Index { get; private set; }
    public SniperLift Lift { get; private set; }
    public readonly List<SniperDecoy> Decoys = new List<SniperDecoy>();
    /// <summary>Of the front windows, five a floor. The side windows never face the rival.</summary>
    readonly SniperShade[] shades = new SniperShade[Floors * WindowsPerFloor];
    const int WindowsPerFloor = 5;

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
        ArtModel.Add(transform, Art.Tower, index);
        BuildShell();
        BuildWindows();
        BuildStairs();
        BuildLift();
        BuildNodes();
        for (int f = 0; f < Floors; f++) Furnish(f, (SniperArt.Theme)themes[f]);
        for (int i = 0; i < 3; i++) SpawnDecoy((index + i) % Floors);
    }

    // ---------------------------------------------------------------- building blocks

    /// <summary>A solid box given by its edges. What it looks like is up to SniperArt.</summary>
    void Block(float x0, float x1, float y0, float y1, float z0, float z1, string name) =>
        Make.Solid(PrimitiveType.Cube, transform, new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2f, new Vector3(x1 - x0, y1 - y0, z1 - z0), name);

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
            Block(-HalfWidth, HalfWidth, y - 0.3f, y, HallZ, FrontZ - 0.06f, "Slab");
            if (f == Floors) { Block(-HalfWidth, HalfWidth, y - 0.3f, y, BackZ, HallZ, "Slab"); continue; }
            if (f == 0) Block(-HalfWidth, LiftX - LiftHalf, y - 0.3f, y, BackZ, HallZ, "Slab");
            else // leave a hole above each flight of stairs
            {
                Block(-HalfWidth, HoleX0, y - 0.3f, y, BackZ, HallZ, "Slab");
                Block(StairX1, LiftX - LiftHalf, y - 0.3f, y, BackZ, HallZ, "Slab");
            }
        }

        Block(-HalfWidth, HalfWidth, 0, Top, BackZ - 0.2f, BackZ, "BackWall");
        for (int s = -1; s <= 1; s += 2)
        {
            Block(Mathf.Min(s * HalfWidth, s * 11.2f), Mathf.Max(s * HalfWidth, s * 11.2f), -0.3f, Top, BackZ - 0.2f, -1.5f, "SideWall");
            InvisibleWall(Mathf.Min(s * HalfWidth, s * 11.2f), Mathf.Max(s * HalfWidth, s * 11.2f), BackZ, FrontZ);
        }
        InvisibleWall(-HalfWidth, HalfWidth, 6.25f, FrontZ);
        Block(0.9f, 5.6f, 0, Top, HallZ - 0.1f, HallZ + 0.1f, "HallWall"); // hides the hallway between stairs and elevator
        Block(-11.2f, 11.2f, -70f, -0.3f, BackZ - 0.2f, FrontZ, "Base"); // closed storeys below and above
        Block(-11.4f, 11.4f, Top, Top + 0.6f, BackZ - 0.4f, FrontZ + 0.2f, "Cornice");
        Block(-9f, 9f, Top + 0.6f, Top + 9f, BackZ + 1f, FrontZ - 1.5f, "Crown");
        Block(-5f, 5f, Top + 9f, Top + 12f, BackZ + 3f, FrontZ - 3.5f, "Cap");

        for (int i = 0; i < 6; i++) // front pillars, wide enough to hide behind
        {
            float x = -HalfWidth + i * 4.4f;
            Block(i == 0 ? -11.2f : x - 0.4f, i == 5 ? 11.2f : x + 0.4f, -0.3f, Top, 5.95f, FrontZ, "Pillar");
        }
    }

    void BuildWindows()
    {
        for (int f = 0; f < Floors; f++)
        {
            float y = f * FloorHeight;
            Block(-HalfWidth, HalfWidth, y, y + SillHeight, 6.25f, FrontZ - 0.03f, "Sill");
            for (int i = 0; i < WindowsPerFloor; i++)
            {
                Pane(new Vector3(-8.8f + i * 4.4f, 0, 6.4f), new Vector3(3.6f, 0, 0.04f), y, 0);
                shades[f * WindowsPerFloor + i] = SniperShade.Hang(transform, new Vector3(-8.8f + i * 4.4f, y + 3.6f, 6.315f), Index);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Block(Mathf.Min(s * HalfWidth, s * 11.2f), Mathf.Max(s * HalfWidth, s * 11.2f), y, y + SillHeight, -1.5f, 5.95f, "Sill");
                Pane(new Vector3(s * 11.1f, 0, 2.225f), new Vector3(0.04f, 0, 7.45f), y, s < 0 ? 1 : 2);
            }
        }
    }

    void Pane(Vector3 centre, Vector3 size, float floorY, int side)
    {
        centre.y = floorY + (SillHeight + 3.7f) / 2f;
        size.y = 3.7f - SillHeight;
        var pane = new GameObject("Window") { layer = GlassLayer };
        pane.transform.SetParent(transform, false);
        pane.transform.localPosition = centre;
        pane.AddComponent<BoxCollider>().size = size;
        pane.AddComponent<SniperGlass>().Size = size;
        ArtModel.Add(pane.transform, Art.Pane, side);
    }

    /// <summary>The shade someone could reach from here, given their feet and which way they look in the tower's own space. Null if none.</summary>
    public SniperShade ShadeAt(Vector3 feet, Vector3 look)
    {
        float away = 6.3f - feet.z;
        if (away > 2.2f || look.z < 0.2f) return null; // by the windows, and not facing the room
        // The one in front of their eyes, not the one at their shoulder.
        float ahead = feet.x + Mathf.Clamp(look.x / look.z * away, -1.8f, 1.8f);
        int i = Mathf.Clamp(Mathf.RoundToInt((ahead + 8.8f) / 4.4f), 0, WindowsPerFloor - 1), f = Mathf.RoundToInt(feet.y / FloorHeight);
        return f < 0 || f >= Floors || Mathf.Abs(feet.y - f * FloorHeight) > 1.5f ? null : shades[f * WindowsPerFloor + i];
    }

    public void OpenShades() { foreach (var s in shades) if (s.Down) s.Pull(false); }

    void BuildStairs()
    {
        const float run = StairX1 - StairX0, midZ = (BackZ + StairZ1) / 2f, width = StairZ1 - BackZ;
        float angle = Mathf.Atan2(FloorHeight, run) * Mathf.Rad2Deg, length = Mathf.Sqrt(run * run + FloorHeight * FloorHeight);
        for (int f = 0; f < Floors; f++)
        {
            float y = f * FloorHeight;
            Block(f == Floors - 1 ? HoleX0 : StairX0 + 0.2f, StairX1, y, y + 1f, StairZ1, StairZ1 + 0.1f, "Railing");
            if (f == Floors - 1) { Block(HoleX0 - 0.1f, HoleX0, y, y + 1f, BackZ, StairZ1 + 0.1f, "Railing"); break; }

            // People walk (and bullets stop) on one smooth ramp, not on the steps.
            var slope = Quaternion.Euler(0, 0, angle);
            var ramp = Make.Solid(PrimitiveType.Cube, transform, new Vector3((StairX0 + StairX1) / 2f, y + FloorHeight / 2f, midZ) - slope * Vector3.up * 0.15f, new Vector3(length, 0.3f, width), "Ramp");
            ramp.transform.localRotation = slope;
        }
    }

    void BuildLift()
    {
        Block(LiftX - LiftHalf - 0.3f, LiftX - LiftHalf, 0, Top, BackZ, HallZ, "Shaft");
        Block(LiftX + LiftHalf, HalfWidth, -0.3f, Top, BackZ, HallZ, "Shaft");
        Lift = new GameObject("Lift").AddComponent<SniperLift>();
        Lift.transform.SetParent(transform, false);
        Lift.transform.localPosition = new Vector3(LiftX, 0, LiftZ);
        Lift.Build(this);
    }

    // ---------------------------------------------------------------- floors

    /// <summary>What stops people and bullets on each floor. SniperArt dresses it up.</summary>
    void Furnish(int f, SniperArt.Theme theme)
    {
        float y = f * FloorHeight;
        ArtModel.Add(transform, Art.TowerFloor, SniperArt.FloorCode((int)theme, f, Index), new Vector3(0, y, 0));
        switch (theme)
        {
            case SniperArt.Theme.Lounge: Lounge(y); break;
            case SniperArt.Theme.Office: Office(y); break;
            case SniperArt.Theme.Servers: Servers(y); break;
            default: Showroom(y); break;
        }
    }

    void Plant(float x, float y, float z)
    {
        Block(x - 0.4f, x + 0.4f, y, y + 0.7f, z - 0.4f, z + 0.4f, "Pot");
        Make.Solid(PrimitiveType.Sphere, transform, new Vector3(x, y + 1.35f, z), new Vector3(1.2f, 1.6f, 1.2f), "Leaves");
    }

    void Lounge(float y)
    {
        Block(-7.2f, -2.8f, y, y + 0.45f, 1f, 2f, "Sofa");
        Block(-7.2f, -2.8f, y, y + 1.15f, 2f, 2.35f, "Sofa");
        Block(-6f, -4f, y + 0.3f, y + 0.42f, -0.8f, 0.2f, "Table");
        Block(-5.9f, -4.1f, y, y + 0.3f, -0.6f, 0f, "Table");
        Block(-6.7f, -3.3f, y, y + 2.5f, -2.4f, -2.15f, "TvWall");
        Block(2.4f, 7.6f, y, y + 1.1f, 1.2f, 1.9f, "Bar");
        Block(2.3f, 7.7f, y + 1.1f, y + 1.18f, 1.05f, 2.05f, "Bar");
        Block(3f, 7f, y, y + 2.4f, -2.4f, -2f, "Shelf");
        for (int i = 0; i < 3; i++)
            Make.Solid(PrimitiveType.Cylinder, transform, new Vector3(3.4f + i * 1.6f, y + 0.4f, 2.8f), new Vector3(0.45f, 0.4f, 0.45f), "Stool");
        Plant(-8.4f, y, 3.7f);
        Plant(8.4f, y, 3.7f);
        Fan(new Vector3(0, y + 3.45f, 3.2f));
    }

    void Office(float y)
    {
        for (int s = -1; s <= 1; s += 2)
            for (int row = 0; row < 2; row++)
            {
                float x = s * 5f, z = row * 3.4f;
                Block(x - 2.6f, x + 2.6f, y, y + 1.45f, z - 0.87f, z - 0.75f, "Partition");
                Block(x - 2.5f, x + 2.5f, y + 0.68f, y + 0.76f, z - 0.75f, z + 0.1f, "Desk");
                Block(x - 2.5f, x + 2.5f, y, y + 0.68f, z - 0.75f, z - 0.6f, "Desk");
                Block(x + s * 0.8f - 0.3f, x + s * 0.8f + 0.3f, y, y + 0.45f, z + 0.15f, z + 0.65f, "Chair");
            }
        Block(-8.8f, -7.9f, y, y + 1.6f, -1.6f, -0.9f, "Cabinet");
        Block(7.9f, 8.8f, y, y + 1.6f, 2.6f, 3.3f, "Cabinet");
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
                Block(x - 0.75f, x + 0.75f, y, y + 2.3f, z - 0.55f, z + 0.55f, "Rack");
            }
        // Low cases for a crouched shot.
        Block(-5.9f, -4.1f, y, y + 0.9f, -0.7f, 0.4f, "Crate");
        Block(4.1f, 5.9f, y, y + 0.9f, -0.7f, 0.4f, "Crate");
    }

    void Showroom(float y)
    {
        // Mannequins dressed like both players. Two of them turn.
        for (int i = 0; i < 4; i++)
        {
            float x = new[] { -7.2f, -3.2f, 3.2f, 7.2f }[i], z = i % 3 == 0 ? 2.8f : -0.6f;
            var stand = new GameObject("Mannequin").transform;
            stand.SetParent(transform, false);
            stand.localPosition = new Vector3(x, y, z);
            stand.localRotation = Quaternion.Euler(0, Random.Range(-50f, 50f), 0);
            ArtModel.Add(stand, Art.Mannequin, i % 2);
            Make.Solid(PrimitiveType.Capsule, stand, new Vector3(0, 0.75f, 0), new Vector3(0.45f, 0.55f, 0.45f), "Legs");
            Make.Solid(PrimitiveType.Capsule, stand, new Vector3(0, 1.4f, 0), new Vector3(0.74f, 0.5f, 0.5f), "Shirt");
            Make.Solid(PrimitiveType.Sphere, stand, new Vector3(0, 1.98f, 0), Vector3.one * 0.44f, "Head");
            if (i == 1 || i == 2) stand.gameObject.AddComponent<SniperSpinner>().DegreesPerSecond = i == 1 ? 40f : -40f;
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Block(s * 5.2f - 1.6f, s * 5.2f + 1.6f, y, y + 1.3f, 0.9f, 1.4f, "Counter");
            Block(s * 5.2f - 1.2f, s * 5.2f + 1.2f, y, y + 2.4f, -2.4f, -2.2f, "Mirror");
        }
    }

    void Fan(Vector3 pos) => ArtModel.Add(transform, Art.Fan, 0, pos).gameObject.AddComponent<SniperSpinner>().DegreesPerSecond = 200f;

    void SpawnDecoy(int floor)
    {
        var go = new GameObject("Decoy");
        go.transform.SetParent(transform, false);
        var spots = new[] { Spot(floor, 0f, FrontAisle), Spot(floor, 10f, BackAisle), Spot(floor, -4.4f, FrontAisle) };
        var decoy = go.AddComponent<SniperDecoy>();
        decoy.Init(spots[Random.Range(0, spots.Length)], Index);
        Decoys.Add(decoy);
    }

    // ---------------------------------------------------------------- walk graph

    public const float BackAisle = -3.4f, FrontAisle = 5.2f, Hall = LiftZ;
    public readonly WalkGraph Graph = new WalkGraph();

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

    Node Add(float x, int floor, float z) => Graph.Add(new Vector3(x, floor * FloorHeight, z), floor);

    public Node Spot(int floor, float x, float z) => Graph.Nearest(new Vector3(x, floor * FloorHeight, z));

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
    readonly ArtModel[] lamps = new ArtModel[SniperTower.Floors];

    public void Build(SniperTower t)
    {
        tower = t;
        const float half = SniperTower.LiftHalf;
        ArtModel.Add(transform, Art.LiftCar);
        Make.Solid(PrimitiveType.Cube, transform, new Vector3(0, -0.1f, 0), new Vector3(half * 2f - 0.02f, 0.2f, 2.1f), "CarFloor");
        Make.Solid(PrimitiveType.Cube, transform, new Vector3(0, 2.75f, 0), new Vector3(half * 2f - 0.02f, 0.1f, 2.1f), "CarRoof");

        const float x = SniperTower.LiftX, z = SniperTower.HallZ;
        for (int f = 0; f < SniperTower.Floors; f++)
        {
            float y = f * SniperTower.FloorHeight, head = SniperTower.FloorHeight - 0.3f - SniperTower.DoorHeight;
            var above = new Vector3(x, y + SniperTower.DoorHeight + head / 2f, z);
            Make.Solid(PrimitiveType.Cube, tower.transform, above, new Vector3(half * 2f, head, 0.2f), "Header");
            lamps[f] = ArtModel.Add(tower.transform, Art.LiftLamp, 0, above + new Vector3(0, -0.15f, 0.13f));
            for (int s = 0; s < 2; s++)
                leaves[f * 2 + s] = ArtModel.Add(tower.transform, Art.LiftDoor, 0, new Vector3(x, y + SniperTower.DoorHeight / 2f, z + 0.05f)).transform;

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
            int shows = f == Floor && target == Floor ? 1 : f == target ? 2 : 0; // here, coming, elsewhere
            if (lamps[f].Which != shows) lamps[f].Become(Art.LiftLamp, shows);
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
        for (int i = 0; i < 16; i++) // small ones: the shooter's own window breaks right in their face
            ArtFx.Shard(parent, at + Random.insideUnitSphere * 0.12f, (dir * 1.4f + Random.insideUnitSphere) * Random.Range(1.5f, 5f), Random.Range(0.03f, 0.08f), Random.Range(0.5f, 0.9f));
        for (int i = 0; i < 26; i++) // the rest of the pane drops where it stood
        {
            var spot = transform.TransformPoint(Vector3.Scale(Size, new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(-0.45f, 0.45f), Random.Range(-0.45f, 0.45f))));
            ArtFx.Shard(parent, spot, dir * Random.Range(0.2f, 1.2f) + Random.insideUnitSphere * 0.7f, Random.Range(0.08f, 0.26f), Random.Range(0.6f, 1f));
        }
        Sfx.Play(Sound.Glass, 0.6f);
        gameObject.SetActive(false); // at once, so the same frame's other shot doesn't break it again
        Destroy(gameObject);
    }
}

/// <summary>
/// The shade of one window. Pulled down it hides whoever is behind it, but it doesn't stop bullets: one through
/// it lets go of the spring, and it flies up again. Left alone it does so by itself after a while. The origin
/// is where it comes off its roller.
/// </summary>
public class SniperShade : MonoBehaviour
{
    public const float Width = 3.5f, Length = 2.87f;
    /// <summary>Seconds it stays all the way down before it goes up by itself.</summary>
    public const float StayTime = 10f;
    const float DownTime = 0.38f, UpTime = 0.22f;

    /// <summary>Pulled down, or on its way.</summary>
    public bool Down { get; private set; }

    Transform cloth, bar;
    BoxCollider sheet;
    float shown, stay;

    public static SniperShade Hang(Transform tower, Vector3 pos, int player)
    {
        var go = new GameObject("Shade") { layer = SniperTower.ShadeLayer };
        go.transform.SetParent(tower, false);
        go.transform.localPosition = pos;
        var s = go.AddComponent<SniperShade>();
        s.sheet = go.AddComponent<BoxCollider>();
        s.sheet.isTrigger = true; // seen and shot at, never bumped into
        s.cloth = ArtModel.Add(go.transform, Art.Shade, player).transform;
        s.bar = ArtModel.Add(go.transform, Art.Shade, player | 2).transform;
        s.Refresh();
        return s;
    }

    public void Pull(bool down)
    {
        if (Down == down) return;
        Down = down;
        stay = StayTime;
        Sfx.Play(Sound.Shade, 0.5f, down ? 1f : 1.35f);
    }

    /// <summary>A bullet came through.</summary>
    public void Shot(Vector3 at, Vector3 dir)
    {
        var parent = GetComponentInParent<Scenario>().transform;
        Fx.Burst(parent, at, new Color(0.9f, 0.87f, 0.81f), 14, 3.5f, 0.06f, 0.8f, 5f, bias: dir);
        Pull(false);
    }

    void Update()
    {
        float to = Down ? 1f : 0f;
        if (shown == to)
        {
            if (Down && (stay -= Time.deltaTime) <= 0f) Pull(false);
            return;
        }
        shown = Mathf.MoveTowards(shown, to, Time.deltaTime / (Down ? DownTime : UpTime));
        Refresh();
    }

    void Refresh()
    {
        bool any = shown > 0f; // wound up, there is nothing to draw or to hit
        cloth.gameObject.SetActive(any);
        bar.gameObject.SetActive(any);
        sheet.enabled = any;
        float part = Mathf.Max(0.01f, 1f - (1f - shown) * (1f - shown)), length = Length * part;
        cloth.localScale = new Vector3(1f, part, 1f);
        bar.localPosition = Vector3.down * length;
        sheet.size = new Vector3(Width, length, 0.02f);
        sheet.center = Vector3.down * (length / 2f);
    }
}

/// <summary>
/// An office robot in the player's colours: from across the gap it passes for the player, but through a
/// scope the square head gives it away. Shooting one only wastes a bullet. It gets back up.
/// </summary>
public class SniperDecoy : WalkingDecoy
{
    protected override void Dress(int player) => Figure.Build(Rig, Figure.Costume.Robot, player);

    protected override void Struck(Vector3 at, Vector3 dir)
    {
        var parent = GetComponentInParent<Scenario>().transform;
        Fx.Burst(parent, at, new Color(1f, 0.85f, 0.4f), 22, 8f, 0.035f, 0.55f, 10f, glow: true, bias: -dir * 0.5f);
        Fx.Burst(parent, at, new Color(0.5f, 0.52f, 0.56f), 8, 4f, 0.06f, 0.8f, 14f, bias: dir);
        for (int i = 0; i < 4; i++) ArtFx.Smoke(parent, at, Random.insideUnitSphere + Vector3.up, 0.15f, 0.7f, 1.1f, new Color(0.3f, 0.3f, 0.32f, 0.5f));
        ArtFx.Glow(parent, at, new Color(1f, 0.8f, 0.4f), 1.2f, 0.15f);
        Sfx.Play(Sound.Clash, 0.35f, 1.6f);
    }
}

/// <summary>Turns: fans and mannequins.</summary>
public class SniperSpinner : MonoBehaviour
{
    public float DegreesPerSecond = 90f;
    void Update() => transform.Rotate(0f, DegreesPerSecond * Time.deltaTime, 0f);
}
