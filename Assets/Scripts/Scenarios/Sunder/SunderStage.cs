using System.Collections.Generic;
using Sunder.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sunder
{
    /// <summary>
    /// What there is to see of a stage: its stones, one mesh each for those that can break and one for all the rest, the sky, and its
    /// star or gate. Everything is cut by Sunder.Sim.Stages, so what is seen is what they run into. A stone that breaks is swapped for
    /// the same stone in bits, which the shader (SunderStone) throws about.
    /// </summary>
    public sealed class SunderStage
    {
        const float BitsLast = 2.6f;
        /// <summary>So many shapes of loose stones, for SunderView to throw about.</summary>
        public const int Loose = 6;

        struct Part { public Renderer Look; public MeshFilter Mesh; public Mesh Whole, Bits; public float Age; public Vector3 At, Way; public bool Broken; }

        readonly Transform root;
        readonly SunderStorm far;
        readonly Mesh dome;
        readonly List<Mesh> made = new List<Mesh>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int breaks = Shader.PropertyToID("_Break"), breakAt = Shader.PropertyToID("_BreakAt"), breakWay = Shader.PropertyToID("_BreakWay");
        Transform stones;
        Part[] parts = new Part[0];
        Stage stage;
        float time;

        /// <summary>What a stone that is thrown about looks like here.</summary>
        public readonly Mesh[] Crumbs = new Mesh[Loose];

        public SunderStage(Transform parent)
        {
            root = parent;
            dome = Dome();
            Thing("Sky", parent, dome, SunderLook.Sky());
            far = new SunderStorm(parent, SunderLook.Far(), 8);
        }

        public void Destroy() { Clear(); far.Destroy(); if (dome != null) Object.Destroy(dome); }

        void Clear()
        {
            if (stones != null) Object.Destroy(stones.gameObject);
            foreach (var m in made) if (m != null) Object.Destroy(m);
            made.Clear(); parts = new Part[0]; stones = null;
        }

        static Renderer Thing(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            SunderLook.Plain(r, material);
            return r;
        }

        /// <summary>Puts this stage there, unless it is already. Whether it was another one.</summary>
        public bool Show(Stage s)
        {
            if (s == stage) return false;
            stage = s;
            Clear();
            SunderLook.Go(s);
            stones = new GameObject("Stones").transform;
            stones.SetParent(root, false);
            parts = new Part[s.Breaks];
            for (int i = 0; i < s.Breaks; i++)
            {
                var p = new Part { Whole = Cut(s.Pieces[i].Name, s.Pieces[i].Hulls) };
                p.Look = Thing(s.Pieces[i].Name, stones, p.Whole, SunderLook.Stone());
                p.Mesh = p.Look.GetComponent<MeshFilter>();
                parts[i] = p;
            }
            var rest = new List<Hull>();
            for (int i = s.Breaks; i < s.Pieces.Length; i++) rest.AddRange(s.Pieces[i].Hulls);
            if (rest.Count > 0) Thing("The rest", stones, Cut("The rest", rest), SunderLook.Stone());
            if (s.Dust.Count > 0) Thing("Dust", stones, Cut("Dust", s.Dust), SunderLook.Stone());
            var color = s.Pieces.Length > 0 && s.Pieces[0].Hulls[0].Faces.Count > 0 ? s.Pieces[0].Hulls[0].Faces[0].Color : Vector3.one * 0.4f;
            for (int i = 0; i < Loose; i++)
            {
                var c = new Carve(i * 31 + 7, 0f);
                c.Begin("Crumb");
                c.Rock(Vector3.zero, new Vector3(0.6f, 0.45f, 0.5f), color, flats: 9);
                Crumbs[i] = Cut("Crumb", c.Pieces[0].Hulls);
            }
            return true;
        }

        /// <summary>This one has just broken, for the eye: where it was hit, and how fast by what.</summary>
        public void Break(int piece, Vector3 at, Vector3 way)
        {
            if (piece < 0 || piece >= parts.Length || parts[piece].Broken) return;
            if (parts[piece].Bits == null)
            {
                var luck = new System.Random(piece * 7 + 1);
                var bits = new List<Hull>();
                float size = Mathf.Clamp(stage.Pieces[piece].Reach * 0.24f, 1.4f, 4.2f);
                foreach (var h in stage.Pieces[piece].Hulls) bits.AddRange(h.Broken(size, luck));
                parts[piece].Bits = Cut("Bits", bits, true);
            }
            parts[piece].Broken = true; parts[piece].Age = 0f; parts[piece].At = at; parts[piece].Way = Vector3.ClampMagnitude(way, 45f);
        }

        /// <summary>Every picture. What stands is told by the fight itself, so nothing hangs on having seen it break.</summary>
        public void Draw(Duel d, float seconds)
        {
            time += seconds;
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                bool up = d.Stage.Stands(d.Standing, i);
                if (up) { if (p.Broken) { p.Broken = false; } }
                else if (p.Broken) p.Age += seconds;
                bool bits = !up && p.Broken && p.Age < BitsLast;
                if (p.Look.enabled != (up || bits)) p.Look.enabled = up || bits;
                var mesh = bits ? p.Bits : p.Whole;
                if (p.Mesh.sharedMesh != mesh)
                {
                    p.Mesh.sharedMesh = mesh;
                    p.Look.sharedMaterial = bits ? SunderLook.Broken() : SunderLook.Stone();
                    if (!bits) p.Look.SetPropertyBlock(null);
                }
                if (bits)
                {
                    block.SetVector(breaks, new Vector4(p.Age + 0.001f, BitsLast, 0f, 0f)); block.SetVector(breakAt, p.At); block.SetVector(breakWay, p.Way);
                    p.Look.SetPropertyBlock(block);
                }
                parts[i] = p;
            }

            far.Begin();
            if (stage != null)
            {
                if (stage.Twist == Twist.Star) far.Facing(SunderStorm.Sun, SunderStorm.Stage, stage.At, stage.Radius * 2f, default);
                if (stage.Twist == Twist.Gate) far.Card(SunderStorm.Gate, SunderStorm.Stage, stage.At, Vector3.right * stage.Radius, Vector3.up * stage.Radius, default);
                if (stage.Twist == Twist.Ribs) for (int i = 0; i < 2; i++) far.Facing(SunderStorm.Core, SunderStorm.Stage, Stages.Socket(i), 13f, new Vector4(0.05f, 1f, 0.5f, time * 0.3f));
            }
            far.End();
        }

        // ---------------------------------------------------------------- meshes

        /// <summary>A mesh of these, for SunderStone. bits: each can fly off by itself, and what was inside is seen.</summary>
        Mesh Cut(string name, List<Hull> hulls, bool bits = false)
        {
            List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
            List<Vector4> uv = new List<Vector4>(), of = new List<Vector4>();
            var colors = new List<Color>(); var tris = new List<int>();
            var outward = new Dictionary<Vector3Int, Vector3>();
            int number = 0;
            foreach (var h in hulls)
            {
                // All corners on one spot agree which way is out.
                outward.Clear();
                Vector3Int Spot(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 200f), Mathf.RoundToInt(p.y * 200f), Mathf.RoundToInt(p.z * 200f));
                foreach (var f in h.Faces) foreach (var p in f.Corners) { var k = Spot(p); outward.TryGetValue(k, out var sum); outward[k] = sum + f.Out; }
                var bit = new Vector4(h.Mid.x, h.Mid.y, h.Mid.z, bits ? Mathf.Repeat(++number * 0.61803f, 1f) : 0f);
                foreach (var f in h.Faces)
                {
                    if (f.Inner && !bits) continue;
                    var color = new Color(f.Color.x, f.Color.y, f.Color.z, f.Heat);
                    void Corner(Vector3 p, Vector3 o, float side) { tris.Add(at.Count); at.Add(p); normals.Add(f.Out); colors.Add(color); uv.Add(new Vector4(o.x, o.y, o.z, side)); of.Add(bit); }
                    Vector3 Out(Vector3 p) { var o = outward[Spot(p)]; return o.sqrMagnitude > 1e-6f ? o.normalized : f.Out; }
                    for (int i = 0; i < f.Corners.Length; i++)
                    {
                        Vector3 p = f.Corners[i], q = f.Corners[(i + 1) % f.Corners.Length], e = q - p;
                        bool real = f.Edges == null || f.Edges[i];
                        float edge = real ? 0f : 1000f;
                        Corner(f.Mid, f.Out, real ? Vector3.Cross(e, f.Mid - p).magnitude / Mathf.Max(1e-5f, e.magnitude) : 1000f);
                        Corner(p, Out(p), edge); Corner(q, Out(q), edge);
                    }
                }
            }
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave, indexFormat = at.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(at); m.SetNormals(normals); m.SetColors(colors); m.SetUVs(0, uv); m.SetUVs(1, of); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            if (bits) m.bounds = new Bounds(m.bounds.center, m.bounds.size + Vector3.one * 60f); // they fly
            made.Add(m);
            return m;
        }

        static Mesh Dome()
        {
            const int round = 32, up = 16;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int y = 0; y <= up; y++)
                for (int x = 0; x <= round; x++)
                {
                    float a = x * 2f * Mathf.PI / round, b = Mathf.Lerp(-0.5f, 0.5f, y / (float)up) * Mathf.PI;
                    v.Add(new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)) * 900f);
                    if (y == up || x == round) continue;
                    int i = y * (round + 1) + x;
                    t.AddRange(new[] { i, i + 1, i + round + 1, i + 1, i + round + 2, i + round + 1 });
                }
            var m = new Mesh { name = "Sky", hideFlags = HideFlags.DontSave };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }
    }
}
