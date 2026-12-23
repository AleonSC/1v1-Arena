using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>What a voxel is made of. Air is empty space.</summary>
public enum Block : byte { Air, Concrete, Plaster, Brick, Window, Wood, Metal, Trim, Leaves, Pad }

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
    public bool Paintable(int index) { var b = BlockOf(Cells[index]); return b != Block.Air && b != Block.Pad; }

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
/// Draws a VoxelGrid: one mesh per 16x16 column of blocks, each with a texture that holds a private 16x16-pixel
/// tile for every visible face. Painting a block just redraws its few tiles. The online Mirror sends the grid itself.
/// </summary>
public class VoxelView : MonoBehaviour
{
    const int ChunkSize = 16, TileSize = 16, TilesPerRow = 32, TileMips = 5; // 16 px down to 1

    // Faces: +X, -X, +Y, -Y, +Z, -Z. Right and Up are the tile's axes as seen from outside.
    static readonly Vector3Int[] Normal = { new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0), new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
    static readonly Vector3Int[] Right = { new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1), new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(1, 0, 0) };
    static readonly Vector3Int[] Up = { new Vector3Int(0, 1, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, 0, 1), new Vector3Int(0, 0, 1), new Vector3Int(0, 1, 0), new Vector3Int(0, 1, 0) };

    class Chunk
    {
        public Texture2D Texture;
        public Mesh Mesh;
        public Material Material;
        public GameObject Object;
        public bool Dirty;
    }

    public VoxelGrid Grid { get; private set; }

    readonly List<Chunk> chunks = new List<Chunk>();
    readonly Color32[] tile = new Color32[TileSize * TileSize];
    readonly float[] corner = new float[4];
    int[] firstTile; // per cell; its visible faces have consecutive tiles in face order
    byte[] faces;    // per cell: bit per visible face
    int chunksAcross;

    /// <summary>Build the meshes for a grid. After this only its paint may change (call Repaint).</summary>
    public void Show(VoxelGrid grid)
    {
        Clear();
        Grid = grid;
        firstTile = new int[grid.Cells.Length];
        faces = new byte[grid.Cells.Length];
        chunksAcross = (grid.W + ChunkSize - 1) / ChunkSize;
        for (int z = 0; z < grid.D; z += ChunkSize)
            for (int x = 0; x < grid.W; x += ChunkSize)
                chunks.Add(Build(x, z));
        LateUpdate();
    }

    /// <summary>Redraw one block after its owner changed.</summary>
    public void Repaint(int index)
    {
        if (faces[index] == 0) return;
        int x = index % Grid.W, z = index / Grid.W % Grid.D, y = index / (Grid.W * Grid.D);
        var chunk = chunks[z / ChunkSize * chunksAcross + x / ChunkSize];
        DrawTiles(chunk, x, y, z);
        chunk.Dirty = true;
    }

    /// <summary>Upload repainted textures once per frame, however many blocks changed.</summary>
    void LateUpdate()
    {
        foreach (var c in chunks)
        {
            if (!c.Dirty) continue;
            c.Dirty = false;
            c.Texture.Apply(true);
        }
    }

    void OnDestroy() => Clear();

    void Clear()
    {
        foreach (var c in chunks) { Destroy(c.Object); Destroy(c.Texture); Destroy(c.Mesh); Destroy(c.Material); }
        chunks.Clear();
    }

    Chunk Build(int x0, int z0)
    {
        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var cells = new List<Vector3Int>();
        int count = 0;
        for (int y = 0; y < Grid.H; y++)
            for (int z = z0; z < Mathf.Min(z0 + ChunkSize, Grid.D); z++)
                for (int x = x0; x < Mathf.Min(x0 + ChunkSize, Grid.W); x++)
                {
                    if (!Grid.Solid(x, y, z)) continue;
                    int i = Grid.Index(x, y, z);
                    firstTile[i] = count;
                    for (int f = 0; f < 6; f++)
                    {
                        var n = Normal[f];
                        if (Grid.Solid(x + n.x, y + n.y, z + n.z) || y + n.y < 0) continue;
                        faces[i] |= (byte)(1 << f);
                        count++;
                        Vector3 out_ = n, right = Right[f], up = Up[f], at = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) + (out_ - right - up) * 0.5f;
                        verts.Add(at); verts.Add(at + right); verts.Add(at + right + up); verts.Add(at + up);
                        for (int k = 0; k < 4; k++) normals.Add(out_);
                    }
                    if (faces[i] != 0) cells.Add(new Vector3Int(x, y, z));
                }

        int width = TilesPerRow * TileSize, height = Mathf.NextPowerOfTwo(Mathf.Max(1, (count + TilesPerRow - 1) / TilesPerRow) * TileSize);
        var uvs = new List<Vector2>(count * 4);
        var tris = new List<int>(count * 6);
        for (int i = 0; i < count; i++)
        {
            // Pulled in a hair from the tile's edge so a neighbouring tile never shows through.
            const float inset = 0.02f;
            float u = i % TilesPerRow * TileSize, v = i / TilesPerRow * TileSize, a = inset, b = TileSize - inset;
            uvs.Add(new Vector2((u + a) / width, (v + a) / height)); uvs.Add(new Vector2((u + b) / width, (v + a) / height));
            uvs.Add(new Vector2((u + b) / width, (v + b) / height)); uvs.Add(new Vector2((u + a) / width, (v + b) / height));
            int q = i * 4;
            tris.Add(q); tris.Add(q + 3); tris.Add(q + 2); tris.Add(q); tris.Add(q + 2); tris.Add(q + 1);
        }

        var chunk = new Chunk { Dirty = true };
        chunk.Mesh = new Mesh { name = "Voxels" }; // not a name Mirror knows, so it isn't sent as a primitive
        if (verts.Count > 65535) chunk.Mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        chunk.Mesh.SetVertices(verts);
        chunk.Mesh.SetNormals(normals);
        chunk.Mesh.SetUVs(0, uvs);
        chunk.Mesh.SetTriangles(tris, 0);
        chunk.Texture = new Texture2D(width, height, TextureFormat.RGBA32, TileMips, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        chunk.Material = new Material(Shader.Find("Standard")) { mainTexture = chunk.Texture };
        chunk.Material.SetFloat("_Glossiness", 0.12f);
        chunk.Object = new GameObject("Voxels");
        chunk.Object.transform.SetParent(transform, false);
        chunk.Object.AddComponent<MeshFilter>().sharedMesh = chunk.Mesh;
        chunk.Object.AddComponent<MeshRenderer>().sharedMaterial = chunk.Material;
        foreach (var c in cells) DrawTiles(chunk, c.x, c.y, c.z);
        return chunk;
    }

    // ---------------------------------------------------------------- network

    public void Write(BinaryWriter w)
    {
        w.Write((byte)Grid.W); w.Write((byte)Grid.H); w.Write((byte)Grid.D);
        w.Write(Grid.Cells); // mostly runs of the same byte: snapshots are compressed
    }

    public void Read(BinaryReader r)
    {
        int w = r.ReadByte(), h = r.ReadByte(), d = r.ReadByte();
        var cells = r.ReadBytes(w * h * d);
        bool same = Grid != null && Grid.W == w && Grid.H == h && Grid.D == d;
        for (int i = 0; same && i < cells.Length; i++) same = VoxelGrid.SameBlock(cells[i], Grid.Cells[i]);
        if (!same)
        {
            var grid = new VoxelGrid(w, h, d);
            System.Array.Copy(cells, grid.Cells, cells.Length);
            Show(grid);
            return;
        }
        for (int i = 0; i < cells.Length; i++)
        {
            if (cells[i] == Grid.Cells[i]) continue;
            Grid.Cells[i] = cells[i];
            Repaint(i);
        }
    }

    // ---------------------------------------------------------------- tiles

    void DrawTiles(Chunk chunk, int x, int y, int z)
    {
        int index = Grid.Index(x, y, z), t = firstTile[index];
        byte cell = Grid.Cells[index];
        for (int f = 0; f < 6; f++)
        {
            if ((faces[index] & 1 << f) == 0) continue;
            Vector3Int n = Normal[f], r = Right[f], u = Up[f], front = new Vector3Int(x, y, z) + n;

            // Corners tucked in between other blocks are darker.
            for (int k = 0; k < 4; k++)
            {
                Vector3Int side = k % 2 == 0 ? -r : r, over = k < 2 ? -u : u;
                bool a = Solid(front + side), b = Solid(front + over);
                int near = a && b ? 3 : (a ? 1 : 0) + (b ? 1 : 0) + (Solid(front + side + over) ? 1 : 0);
                corner[k] = 1f - near * 0.16f;
            }
            var self = front - n;
            int rims = (Solid(self - r) ? 0 : 1) | (Solid(self + r) ? 0 : 2) | (Solid(self - u) ? 0 : 4) | (Solid(self + u) ? 0 : 8);
            DrawTile(VoxelGrid.BlockOf(cell), VoxelGrid.OwnerOf(cell), f, Hash((uint)(index * 6 + f)), rims);
            chunk.Texture.SetPixels32(t % TilesPerRow * TileSize, t / TilesPerRow * TileSize, TileSize, TileSize, tile);
            t++;
        }
    }

    bool Solid(Vector3Int c) => Grid.Solid(c.x, c.y, c.z);

    static uint Hash(uint h)
    {
        h = (h ^ 61u ^ h >> 16) * 9u;
        h = (h ^ h >> 4) * 668265261u;
        return h ^ h >> 15;
    }

    static float Noise(uint seed, int x, int y) => (Hash(seed + (uint)(x + y * 57) * 7919u) & 0xFFFF) / 65535f;

    /// <summary>Fill `tile` with one face: the block's own pattern, then spray paint, then edges and corner shade.</summary>
    void DrawTile(Block block, int owner, int face, uint seed, int rims)
    {
        bool top = face == 2, side = face != 2 && face != 3;
        float tone = 1f + (Noise(seed, 91, 3) - 0.5f) * 0.05f; // blocks differ a little
        for (int y = 0; y < TileSize; y++)
            for (int x = 0; x < TileSize; x++)
            {
                float grain = Noise(seed, x, y) - 0.5f;
                var c = Pattern(block, x, y, top, side, grain) * tone;
                if (owner >= 0) c = Sprayed(c, Make.PlayerColors[owner], x, y, side, grain, seed);

                // Light catches the edges that stick out.
                bool rim = x == 0 && (rims & 1) != 0 || x == TileSize - 1 && (rims & 2) != 0 || y == 0 && (rims & 4) != 0 || y == TileSize - 1 && (rims & 8) != 0;
                float u = (x + 0.5f) / TileSize, v = (y + 0.5f) / TileSize;
                float shade = Mathf.Lerp(Mathf.Lerp(corner[0], corner[1], u), Mathf.Lerp(corner[2], corner[3], u), v);
                if (rim) c = Color.Lerp(c, Color.white, 0.22f);
                c *= shade;
                c.a = 1f;
                tile[x + y * TileSize] = c;
            }
    }

    /// <summary>Solid colour in the middle, breaking up into speckles at the edge, with a few drips on walls.</summary>
    static Color Sprayed(Color under, Color paint, int x, int y, bool side, float grain, uint seed)
    {
        float dx = x - 7.5f, dy = y - 7.5f, away = Mathf.Sqrt(dx * dx + dy * dy);
        if (grain + 0.5f < (away - 7.6f) * 0.24f) return under;
        float wet = 1f + grain * 0.1f;
        if (dx + 3f > -2f && dx + 3f < 2f && dy - 3f > -2f && dy - 3f < 2f) wet += 0.07f;
        if (side && y < 9 && Noise(seed, x, 77) > 0.8f) wet -= 0.13f; // drip
        return paint * wet;
    }

    static Color Pattern(Block block, int x, int y, bool top, bool side, float grain)
    {
        switch (block)
        {
            case Block.Concrete:
                return new Color(0.75f, 0.74f, 0.71f) * (1f + grain * 0.07f) * (x == 0 || y == 0 ? 0.9f : 1f);
            case Block.Plaster:
                return new Color(0.86f, 0.84f, 0.79f) * (1f + grain * 0.035f) * (y == 0 ? 0.95f : 1f);
            case Block.Brick:
                if (!side) goto case Block.Concrete;
                bool mortar = y % 4 == 0 || (x + (y / 4 % 2) * 4) % 8 == 0;
                return mortar ? new Color(0.78f, 0.74f, 0.67f) : new Color(0.68f, 0.58f, 0.46f) * (1f + grain * 0.12f);
            case Block.Window:
                if (!side) goto case Block.Plaster;
                if (x < 2 || y < 2 || x > 13 || y > 13) goto case Block.Plaster;
                if (x == 2 || y == 2 || x == 13 || y == 13) return new Color(0.5f, 0.5f, 0.48f);
                int slant = x + y;
                return slant > 15 && slant < 19 || slant == 21 ? new Color(0.6f, 0.68f, 0.68f) : new Color(0.3f, 0.36f, 0.37f) * (0.9f + y * 0.015f);
            case Block.Wood:
                return new Color(0.74f, 0.58f, 0.38f) * (y % 5 == 0 ? 0.76f : 1f + grain * 0.09f);
            case Block.Metal:
                if (!side) return new Color(0.68f, 0.71f, 0.71f) * (x == 1 && y == 1 || x == 14 && y == 14 ? 0.7f : 1f + grain * 0.03f);
                return new Color(0.68f, 0.71f, 0.71f) * (x % 4 == 0 ? 0.82f : x % 4 == 2 ? 1.05f : 0.97f);
            case Block.Trim:
                return new Color(0.4f, 0.41f, 0.42f) * (1f + grain * 0.06f);
            case Block.Leaves:
                return new Color(0.44f, 0.6f, 0.3f) * (1f + grain * 0.45f);
            case Block.Pad:
                if (top) return Mathf.Abs(x - 7.5f) + (y + 2) % 8 is var v && v > 6f && v < 9.5f ? new Color(0.25f, 0.25f, 0.2f) : new Color(1f, 0.86f, 0.2f);
                return y > 11 ? new Color(1f, 0.86f, 0.2f) : new Color(0.26f, 0.26f, 0.24f);
            default: return Color.magenta;
        }
    }
}
