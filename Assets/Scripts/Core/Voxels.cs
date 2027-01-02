using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

/// <summary>What a voxel is made of. Air is empty space. The numbers are the same in Resources/SprayRush/Town.shader.</summary>
public enum Block : byte
{
    Air, Concrete, Plaster, Brick, Window, Wood, Metal, Trim, Leaves, Pad,
    /// <summary>Ribbed metal, in three colours: containers and carriages.</summary>
    Rib, Rib2, Rib3,
    /// <summary>A carriage's windows, a railway line, lamps.</summary>
    Car, Rail, Bulb,
    /// <summary>The two stripes of a tent.</summary>
    Cloth, Cloth2,
    /// <summary>A conveyor, a pipe, and what blows you up when it puffs.</summary>
    Belt, Pipe, Vent,
    Clock, Tube,
}

/// <summary>What a ray through a VoxelGrid ran into.</summary>
public struct VoxelHit
{
    public int X, Y, Z, Index;
    public Vector3 Point, Normal;
    public float Distance;
}

/// <summary>
/// A box of 1-unit blocks, corner at the origin. Each cell is one byte: the block in the low six bits, who
/// painted it in the top two (0 = nobody). Has its own ray and box collision, so the world needs no colliders.
/// </summary>
public class VoxelGrid
{
    const int BlockMask = 63, OwnerShift = 6;
    /// <summary>Gap kept between a moving box and whatever it rests against.</summary>
    public const float Skin = 0.001f;

    public readonly int W, H, D;
    public readonly byte[] Cells;
    /// <summary>How many blocks each player owns.</summary>
    public readonly int[] Painted = new int[2];

    public VoxelGrid(int w, int h, int d) { W = w; H = h; D = d; Cells = new byte[w * h * d]; }

    public bool Inside(int x, int y, int z) => x >= 0 && y >= 0 && z >= 0 && x < W && y < H && z < D;
    public int Index(int x, int y, int z) => x + W * (z + D * y);
    public static Block BlockOf(byte cell) => (Block)(cell & BlockMask);
    /// <summary>0 / 1 = that player's colour, -1 = unpainted.</summary>
    public static int OwnerOf(byte cell) => (cell >> OwnerShift) - 1;
    public static bool SameBlock(byte a, byte b) => ((a ^ b) & BlockMask) == 0;

    public Block At(int x, int y, int z) => Inside(x, y, z) ? BlockOf(Cells[Index(x, y, z)]) : Block.Air;
    public bool Solid(int x, int y, int z) => At(x, y, z) != Block.Air;
    public int Owner(int index) => OwnerOf(Cells[index]);
    public bool Paintable(int index) { var b = BlockOf(Cells[index]); return b != Block.Air && b != Block.Pad && b != Block.Vent; }

    public void Set(int x, int y, int z, Block block) { if (Inside(x, y, z)) Cells[Index(x, y, z)] = (byte)block; }

    /// <summary>Give a block to a player. False if it can't be painted or is already theirs.</summary>
    public bool Paint(int index, int player)
    {
        int before = Owner(index);
        if (!Paintable(index) || before == player) return false;
        if (before >= 0) Painted[before]--;
        Painted[player]++;
        Cells[index] = (byte)(Cells[index] & BlockMask | (player + 1) << OwnerShift);
        return true;
    }

    // ---------------------------------------------------------------- collision

    /// <summary>Walks the ray cell by cell. A ray that starts inside a block ignores that block.</summary>
    public bool Raycast(Vector3 from, Vector3 dir, float range, out VoxelHit hit)
    {
        hit = default;
        dir.Normalize();
        int x = Mathf.FloorToInt(from.x), y = Mathf.FloorToInt(from.y), z = Mathf.FloorToInt(from.z);
        int sx = dir.x < 0f ? -1 : 1, sy = dir.y < 0f ? -1 : 1, sz = dir.z < 0f ? -1 : 1;
        float dx = Reach(dir.x), dy = Reach(dir.y), dz = Reach(dir.z);
        float tx = dx * (sx > 0 ? x + 1 - from.x : from.x - x), ty = dy * (sy > 0 ? y + 1 - from.y : from.y - y), tz = dz * (sz > 0 ? z + 1 - from.z : from.z - z);
        while (true)
        {
            float t;
            Vector3 normal;
            if (tx <= ty && tx <= tz) { t = tx; tx += dx; x += sx; normal = new Vector3(-sx, 0, 0); }
            else if (ty <= tz) { t = ty; ty += dy; y += sy; normal = new Vector3(0, -sy, 0); }
            else { t = tz; tz += dz; z += sz; normal = new Vector3(0, 0, -sz); }
            if (t > range) return false;
            if (!Solid(x, y, z)) continue;
            hit = new VoxelHit { X = x, Y = y, Z = z, Index = Index(x, y, z), Point = from + dir * t, Normal = normal, Distance = t };
            return true;
        }
    }

    /// <summary>Distance along the ray between two cell walls on one axis.</summary>
    static float Reach(float d) => Mathf.Abs(d) < 1e-6f ? 1e6f : 1f / Mathf.Abs(d);

    /// <summary>Is anything solid inside this upright box? `feet` is the middle of its underside.</summary>
    public bool Blocked(Vector3 feet, float half, float height) =>
        AnySolid(feet - new Vector3(half, 0, half), feet + new Vector3(half, height, half));

    bool AnySolid(Vector3 min, Vector3 max)
    {
        const float e = Skin * 0.5f;
        int x1 = Mathf.FloorToInt(max.x - e), y1 = Mathf.FloorToInt(max.y - e), z1 = Mathf.FloorToInt(max.z - e);
        for (int y = Mathf.FloorToInt(min.y + e); y <= y1; y++)
            for (int z = Mathf.FloorToInt(min.z + e); z <= z1; z++)
                for (int x = Mathf.FloorToInt(min.x + e); x <= x1; x++)
                    if (Solid(x, y, z)) return true;
        return false;
    }

    /// <summary>Slide an upright box along one axis (0 = x, 1 = y, 2 = z) until something stops it. True if it was stopped.</summary>
    public bool Slide(ref Vector3 feet, int axis, float move, float half, float height)
    {
        if (move == 0f) return false;
        Vector3 min = feet - new Vector3(half, 0, half), max = feet + new Vector3(half, height, half);
        int step = move > 0f ? 1 : -1;
        float edge = step > 0 ? max[axis] : min[axis];
        int last = Mathf.FloorToInt(edge + move + Skin * step);
        for (int c = Mathf.FloorToInt(edge - Skin * step) + step; step > 0 ? c <= last : c >= last; c += step)
        {
            min[axis] = c + 0.25f; max[axis] = c + 0.75f; // just this layer of cells
            if (!AnySolid(min, max)) continue;
            feet[axis] += (step > 0 ? c - Skin : c + 1 + Skin) - edge;
            return true;
        }
        feet[axis] += move;
        return false;
    }
}

/// <summary>
/// Draws a VoxelGrid at night, with everything around it (SprayNight) and the net below it (SprayNet): one mesh per 16x16 column of blocks that never changes. What is
/// painted, and the light it gives (SprayGlow), goes to Resources/SprayRush/Town.shader in small 3D textures with a pixel for each block, which
/// draws the rest. The online Mirror sends the grid itself. What moves about in the town (SprayMover) has a view of its own, which is
/// just the blocks: the light on them is the town's.
/// </summary>
public class VoxelView : MonoBehaviour
{
    const int ChunkSize = 16;

    // Faces: +X, -X, +Y, -Y, +Z, -Z. Right and Up are the face's axes as seen from outside.
    static readonly Vector3Int[] Normal = { new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0), new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
    static readonly Vector3Int[] Right = { new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1), new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(1, 0, 0) };
    static readonly Vector3Int[] Up = { new Vector3Int(0, 1, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, 0, 1), new Vector3Int(0, 0, 1), new Vector3Int(0, 1, 0), new Vector3Int(0, 1, 0) };

    public VoxelGrid Grid { get; private set; }
    public SprayGlow Glow { get; private set; }
    public SprayNet Net { get; private set; }

    static VoxelView around; // the town that is being shown now
    static readonly int openId = Shader.PropertyToID("_SprayOpen"), redId = Shader.PropertyToID("_SprayRed"), blueId = Shader.PropertyToID("_SprayBlue"), ownId = Shader.PropertyToID("_SprayOwn");

    SpraySite site;
    bool moves;
    VoxelView lit; // whose light we've got

    readonly List<Object> made = new List<Object>(); // Unity won't clean these up by itself
    readonly Texture3D[] lights = new Texture3D[2];
    Texture3D cells, open;
    Material material;
    SprayNight night;
    bool repainted;

    /// <summary>Build the meshes for a town, and all that lies around it. After this only its paint may change (call Repaint).</summary>
    /// <param name="apart">Not the round's: what moves about there goes by the light of the other one.</param>
    public void Show(VoxelGrid grid, SpraySite site, bool apart = false)
    {
        Begin(grid, site, false);
        if (!apart) around = this;
        Glow = new SprayGlow(grid);
        night = new SprayNight();
        var land = night.Show(transform, grid, site);
        Net = new SprayNet(transform, grid, site);

        open = Pixels("Open", GraphicsFormat.R8G8_UNorm, FilterMode.Bilinear);
        open.SetPixelData(Glow.Open, 0);
        open.Apply(false);
        for (int p = 0; p < 2; p++) lights[p] = Pixels("Light", GraphicsFormat.R16G16B16A16_SFloat, FilterMode.Bilinear);
        foreach (var m in new[] { material, land, Net.Material }) Light(m);
        LateUpdate();
    }

    /// <summary>The same for something that moves about in the town. Whoever has made it puts this object where it is.</summary>
    public void ShowMoving(VoxelGrid grid, SpraySite site)
    {
        Begin(grid, site, true);
        LateUpdate();
    }

    void Begin(VoxelGrid grid, SpraySite where, bool moving)
    {
        Clear();
        Grid = grid;
        site = where;
        moves = moving;
        material = SprayNight.Look("Town", site);
        material.SetVector(ownId, new Vector4(grid.W, grid.D, grid.H, moving ? 1f : 0f));
        made.Add(material);
        cells = Pixels("Town", GraphicsFormat.R8_UNorm, FilterMode.Point);
        material.SetTexture("_SprayCells", cells);
        for (int z = 0; z < grid.D; z += ChunkSize)
            for (int x = 0; x < grid.W; x += ChunkSize) Build(x, z);
        repainted = true;
    }

    /// <summary>Have the paint in this town shine on something.</summary>
    public void Light(Material m)
    {
        m.SetTexture(openId, open);
        m.SetTexture(redId, lights[0]);
        m.SetTexture(blueId, lights[1]);
    }

    /// <summary>Show that a block has a new owner.</summary>
    public void Repaint(int index)
    {
        Glow?.Repaint(index);
        repainted = true;
    }

    void LateUpdate()
    {
        Net?.Tick(Time.deltaTime);
        if (moves && lit != around && around != null) { lit = around; around.Light(material); } // the joiner may get to know us before the town
        Send();
    }

    /// <summary>Send off what has been painted, once per frame however many blocks changed. By itself, but for whoever can't wait until the end of the frame.</summary>
    public void Send()
    {
        if (!repainted) return;
        repainted = false;
        cells.SetPixelData(Grid.Cells, 0);
        cells.Apply(false);
        if (moves) return;
        for (int p = 0; p < 2; p++)
        {
            if (!Glow.Changed[p]) continue;
            Glow.Changed[p] = false;
            lights[p].SetPixelData(Glow.Halves[p], 0);
            lights[p].Apply(false);
        }
    }

    void OnDestroy() => Clear();

    void Clear()
    {
        foreach (var o in made) Destroy(o);
        made.Clear();
        night?.Drop();
        Net?.Drop();
        night = null;
        Net = null;
        Glow = null;
        lit = null;
        if (around == this) around = null;
        repainted = false;
    }

    /// <summary>A pixel for each block, in the order of Grid.Cells: x, then z, then y.</summary>
    Texture3D Pixels(string name, GraphicsFormat format, FilterMode filter)
    {
        var t = new Texture3D(Grid.W, Grid.D, Grid.H, format, TextureCreationFlags.None) { name = name, filterMode = filter, wrapMode = TextureWrapMode.Clamp };
        made.Add(t);
        return t;
    }

    void Build(int x0, int z0)
    {
        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var whose = new List<Vector3>();
        var shades = new List<Vector4>();
        var tris = new List<int>();
        for (int y = 0; y < Grid.H; y++)
            for (int z = z0; z < Mathf.Min(z0 + ChunkSize, Grid.D); z++)
                for (int x = x0; x < Mathf.Min(x0 + ChunkSize, Grid.W); x++)
                {
                    if (!Grid.Solid(x, y, z)) continue;
                    for (int f = 0; f < 6; f++)
                    {
                        Vector3Int n = Normal[f], front = new Vector3Int(x, y, z) + n;
                        if (Solid(front) || front.y < 0 && !moves) continue;
                        Vector3 out_ = n, right = Right[f], up = Up[f], at = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) + (out_ - right - up) * 0.5f;
                        int q = verts.Count;
                        verts.Add(at); verts.Add(at + right); verts.Add(at + right + up); verts.Add(at + up);
                        uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
                        var shade = Shade(front, Right[f], Up[f]);
                        for (int k = 0; k < 4; k++) { normals.Add(out_); whose.Add(new Vector3(x, y, z)); shades.Add(shade); }
                        tris.Add(q); tris.Add(q + 3); tris.Add(q + 2); tris.Add(q); tris.Add(q + 2); tris.Add(q + 1);
                    }
                }
        if (verts.Count == 0) return;

        var mesh = new Mesh { name = "Voxels" }; // not a name Mirror knows, so it isn't sent as a primitive
        if (verts.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetUVs(1, whose);
        mesh.SetUVs(2, shades);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        var go = new GameObject("Voxels");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        made.Add(mesh); made.Add(go);
    }

    /// <summary>How bright each corner of a face is: darker tucked in between other blocks. Low left, low right, high left, high right.</summary>
    Vector4 Shade(Vector3Int front, Vector3Int right, Vector3Int up)
    {
        var corner = new Vector4();
        for (int k = 0; k < 4; k++)
        {
            Vector3Int side = k % 2 == 0 ? -right : right, over = k < 2 ? -up : up;
            bool a = Solid(front + side), b = Solid(front + over);
            int near = a && b ? 3 : (a ? 1 : 0) + (b ? 1 : 0) + (Solid(front + side + over) ? 1 : 0);
            corner[k] = 1f - near * 0.16f;
        }
        return corner;
    }

    bool Solid(Vector3Int c) => Grid.Solid(c.x, c.y, c.z);

    // ---------------------------------------------------------------- network

    public void Write(BinaryWriter w)
    {
        w.Write((byte)site);
        w.Write(moves);
        w.Write((byte)Grid.W); w.Write((byte)Grid.H); w.Write((byte)Grid.D);
        w.Write(Grid.Cells); // mostly runs of the same byte: snapshots are compressed
        if (!moves) Net.Write(w);
    }

    public void Read(BinaryReader r)
    {
        var where = (SpraySite)r.ReadByte();
        bool moving = r.ReadBoolean();
        int w = r.ReadByte(), h = r.ReadByte(), d = r.ReadByte();
        var now = r.ReadBytes(w * h * d);
        bool same = Grid != null && site == where && moves == moving && Grid.W == w && Grid.H == h && Grid.D == d;
        for (int i = 0; same && i < now.Length; i++) same = VoxelGrid.SameBlock(now[i], Grid.Cells[i]);
        if (!same)
        {
            var grid = new VoxelGrid(w, h, d);
            System.Array.Copy(now, grid.Cells, now.Length);
            if (moving) ShowMoving(grid, where); else Show(grid, where);
        }
        for (int i = 0; same && i < now.Length; i++)
        {
            if (now[i] == Grid.Cells[i]) continue;
            Grid.Cells[i] = now[i];
            Repaint(i);
        }
        if (!moving) Net.Read(r);
    }
}
