using System.Collections.Generic;
using Pursuit.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pursuit
{
    /// <summary>
    /// The city itself: streets and landmarks as they come from Blender, the houses (six of them, stretched to each lot), what
    /// stands on the pavements, and the gates. Whatever is driven over leaves its place and flies.
    /// </summary>
    public sealed class GetawayCity
    {
        static readonly Color[] walls = { new Color(1f, 0.86f, 0.78f), new Color(0.92f, 0.95f, 1f), new Color(1f, 0.95f, 0.80f), new Color(0.80f, 0.86f, 0.92f), new Color(1f, 0.80f, 0.70f), new Color(0.86f, 0.92f, 0.82f), new Color(0.95f, 0.88f, 0.98f) };
        public static readonly Color[] Paints = { new Color(0.62f, 0.09f, 0.08f), new Color(0.10f, 0.20f, 0.42f), new Color(0.72f, 0.72f, 0.74f), new Color(0.09f, 0.26f, 0.20f), new Color(0.13f, 0.13f, 0.15f), new Color(0.50f, 0.34f, 0.16f), new Color(0.38f, 0.44f, 0.52f), new Color(0.78f, 0.74f, 0.62f) };
        static readonly string[] posts = { "Tree", "Fountain", "Statue", null, "Pillar" }; // the bollards belong to the blocks

        /// <summary>All the things of one block in one mesh, so that hundreds of them cost no more than one.</summary>
        sealed class Heap
        {
            public Mesh Mesh;
            public Vector3[] At;
            public bool Changed;
            public readonly List<(int prop, int from, int count)> Ranges = new List<(int, int, int)>();
        }
        readonly Heap[] heaps = new Heap[City.Wide * City.Wide];
        readonly bool[] down = new bool[City.Props.Length];
        readonly int[] heapOf = new int[City.Props.Length];

        sealed class Loose { public Transform Joint; public MeshRenderer Shown; public Vector3 At, Going, Spin; public Quaternion Turn; public float Left, Low; }
        readonly Loose[] loose = new Loose[18];
        int nextLoose;

        readonly Transform[] bars;
        float open;
        bool known;

        /// <summary>Hydrants that are off, and until when they spout.</summary>
        public readonly List<(Vector3 At, float Until)> Jets = new List<(Vector3, float)>();

        public GetawayCity(Transform root)
        {
            var place = GetawayLook.Joint("City", root);
            foreach (string part in new List<string>(GetawayLook.File("City").Keys))
            {
                string shader = part == "Road" ? "Road" : part == "Water" ? "Water" : "Solid";
                var r = GetawayLook.Part("City", part, place, shader);
                if (shader != "Solid") r.gameObject.layer = GetawayNight.Ground;
            }
            for (int i = 0; i < City.Buildings.Length; i++)
            {
                var b = City.Buildings[i];
                if (b.Look < 0 || b.Look >= City.HouseTall.Length) continue; // the others are part of their blocks
                var half = b.Face % 2 == 0 ? b.Half : new Vector2(b.Half.y, b.Half.x);
                var j = GetawayLook.Joint("House", place, new Vector3(b.Mid.x, City.Kerb(b.Mid), b.Mid.y));
                j.localRotation = Quaternion.Euler(0f, 90f * b.Face, 0f);
                j.localScale = new Vector3(half.x * 2f, b.Tall / City.HouseTall[b.Look], half.y * 2f);
                var wall = walls[(int)(City.Chance(i, 71) * walls.Length)];
                GetawayLook.Paint(GetawayLook.Part("Houses", "House" + b.Look, j), new Color(wall.r, wall.g, wall.b, 0.35f + 0.6f * City.Chance(i, 72)));
            }
            foreach (var b in City.Walls)
            {
                if (b.Look == 33) { Put("Props", "Pump", b, place); continue; }
                if (b.Look < 40 || b.Look > 45) continue;
                string what = b.Look == 45 ? "Police" : b.Look == 40 ? "Coupe" : b.Look == 41 ? "Van" : "Saloon";
                int n = Mathf.RoundToInt(b.Mid.x * 3f + b.Mid.y * 7f);
                Parked(what, b, place, Paints[(int)(City.Chance(n, 5) * Paints.Length)]);
            }
            Things(place);
            for (int i = 0; i < loose.Length; i++)
            {
                var j = GetawayLook.Joint("Loose", root);
                loose[i] = new Loose { Joint = j, Shown = GetawayLook.Part("Props", "Cone", j) };
                j.gameObject.SetActive(false);
            }

            bars = new Transform[City.Exits.Length];
            for (int i = 0; i < bars.Length; i++)
            {
                var e = City.Exits[i];
                var j = GetawayLook.Joint("Gate", root, new Vector3(e.Gate.Mid.x, 0f, e.Gate.Mid.y));
                j.localRotation = Quaternion.LookRotation(new Vector3(-e.Way.x, 0f, -e.Way.y)); // it faces whoever comes from the city
                GetawayLook.Part("Props", "Gate", j);
                bars[i] = GetawayLook.Joint("Bar", j, new Vector3(8.5f, 1.15f, 0f));
                GetawayLook.Part("Props", "Bar", bars[i]);
            }
        }

        static void Put(string file, string part, Box b, Transform place)
        {
            var j = GetawayLook.Joint(part, place, new Vector3(b.Mid.x, City.Kerb(b.Mid), b.Mid.y));
            j.localRotation = Quaternion.Euler(0f, 90f * b.Face, 0f);
            GetawayLook.Part(file, part, j);
        }

        static void Parked(string what, Box b, Transform place, Color paint)
        {
            var j = GetawayLook.Joint(what, place, new Vector3(b.Mid.x, City.Kerb(b.Mid), b.Mid.y));
            j.localRotation = Quaternion.Euler(0f, 90f * b.Face, 0f);
            GetawayLook.Paint(GetawayLook.Part("Cars", what, j), paint);
            GetawayRig.Wheels(what, j, null, null);
        }

        // ---------------------------------------------------------------- what stands on the pavements

        static int BlockAt(Vector2 p)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt((p.x + City.Edge) / City.Pitch), 0, City.Wide - 1), y = Mathf.Clamp(Mathf.FloorToInt((p.y + City.Edge) / City.Pitch), 0, City.Wide - 1);
            return y * City.Wide + x;
        }

        void Things(Transform place)
        {
            int n = heaps.Length;
            var at = new List<Vector3>[n]; var turn = new List<Vector3>[n]; var uv = new List<Vector2>[n]; var made = new List<Vector2>[n]; var colors = new List<Color32>[n]; var corners = new List<int>[n];
            for (int i = 0; i < n; i++) { heaps[i] = new Heap(); at[i] = new List<Vector3>(); turn[i] = new List<Vector3>(); uv[i] = new List<Vector2>(); made[i] = new List<Vector2>(); colors[i] = new List<Color32>(); corners[i] = new List<int>(); }
            var parts = new Dictionary<string, (Vector3[] at, Vector3[] turn, Vector2[] uv, Vector2[] made, Color32[] colors, int[] corners)>();

            void Add(string part, Vector2 where, float yaw, int prop)
            {
                if (!GetawayLook.File("Props").TryGetValue(part, out var shape)) { Debug.LogError("Resources/Getaway/Props has no " + part); return; }
                if (!parts.TryGetValue(part, out var m)) { var f = shape.Mesh; parts[part] = m = (f.vertices, f.normals, f.uv, f.uv2, f.colors32, f.triangles); }
                int h = BlockAt(where), first = at[h].Count;
                var spin = Quaternion.Euler(0f, yaw, 0f) * shape.Rest;
                var foot = new Vector3(where.x, City.Kerb(where), where.y);
                foreach (var v in m.at) at[h].Add(foot + spin * Vector3.Scale(v, shape.Scale));
                foreach (var v in m.turn) turn[h].Add(spin * v);
                uv[h].AddRange(m.uv); made[h].AddRange(m.made); colors[h].AddRange(m.colors);
                foreach (int c in m.corners) corners[h].Add(first + c);
                if (prop < 0) return;
                heaps[h].Ranges.Add((prop, first, m.at.Length));
                heapOf[prop] = h;
            }

            for (int i = 0; i < City.Props.Length; i++) { var p = City.Props[i]; Add(p.What.ToString(), p.At, p.Yaw, i); }
            foreach (var p in City.Posts) if (p.Look >= 0 && p.Look < posts.Length && posts[p.Look] != null) Add(posts[p.Look], p.At, p.Look == 0 ? p.At.x * 37f + p.At.y * 11f : 0f, -1);

            for (int i = 0; i < n; i++)
            {
                var h = heaps[i];
                if (at[i].Count == 0) continue;
                h.At = at[i].ToArray();
                h.Mesh = new Mesh { name = "Things " + i, indexFormat = IndexFormat.UInt32 };
                h.Mesh.vertices = h.At; h.Mesh.SetNormals(turn[i]); h.Mesh.SetUVs(0, uv[i]); h.Mesh.SetUVs(1, made[i]); h.Mesh.SetColors(colors[i]); h.Mesh.SetTriangles(corners[i], 0);
                h.Mesh.RecalculateBounds();
                GetawayLook.Surface(h.Mesh.name, place, h.Mesh, "Solid");
            }
        }

        public void Drop() { foreach (var h in heaps) if (h.Mesh != null) Object.Destroy(h.Mesh); }

        /// <summary>Takes away what has been driven over.</summary>
        void Clear(GetawayState s)
        {
            for (int i = 0; i < down.Length; i++)
            {
                if (down[i] || !s.Smashed(i)) continue;
                down[i] = true;
                var h = heaps[heapOf[i]];
                foreach (var (prop, from, count) in h.Ranges)
                {
                    if (prop != i) continue;
                    for (int v = 0; v < count; v++) h.At[from + v] = Vector3.zero; // all in one spot: there's nothing left to draw
                    h.Changed = true;
                }
            }
            foreach (var h in heaps) if (h.Changed) { h.Changed = false; h.Mesh.vertices = h.At; }
        }

        /// <summary>One of them has just been hit by something going this way.</summary>
        public void Knock(int prop, Vector2 by, Vector2 going, float now)
        {
            if (prop < 0 || prop >= City.Props.Length) return;
            var p = City.Props[prop];
            var o = loose[nextLoose++ % loose.Length];
            float speed = Mathf.Max(6f, going.magnitude), side = Random.Range(-1f, 1f);
            Vector2 way = going.sqrMagnitude > 1f ? going.normalized : Vector2.up;
            bool tall = p.What == Thing.Lamp || p.What == Thing.Signal, light = p.What == Thing.Cone || p.What == Thing.Bin || p.What == Thing.Table;
            // What's tall falls away to the side it was hit on, or it would come down right in front of the camera behind the car.
            if (tall) side = (Vector2.Dot(p.At - by, new Vector2(way.y, -way.x)) < 0f ? -1f : 1f) * Random.Range(2.2f, 3f);
            o.At = new Vector3(p.At.x, City.Kerb(p.At) + 0.05f, p.At.y);
            o.Turn = Quaternion.Euler(0f, p.Yaw, 0f);
            o.Going = new Vector3(way.x, 0f, way.y) * (speed * (tall ? 0.6f : light ? 0.95f : 0.7f)) + new Vector3(way.y, 0f, -way.x) * (side * 3.5f) + Vector3.up * (tall ? 2.4f : Random.Range(3.5f, 6f) + speed * 0.07f);
            var over = tall ? new Vector3(way.x, 0f, way.y) * -Mathf.Sign(side) + new Vector3(way.y, 0f, -way.x) * 0.35f : new Vector3(way.y, 0f, -way.x);
            o.Spin = over * (tall ? 130f : Random.Range(240f, 560f)) + new Vector3(Random.Range(-60f, 60f), Random.Range(-160f, 160f), Random.Range(-60f, 60f)) * (tall ? 0.3f : 1f);
            o.Left = tall ? 1.7f : 3.2f; o.Low = tall ? 0.15f : 0.3f;
            GetawayLook.Become(o.Shown, "Props", p.What.ToString());
            o.Joint.localScale = Vector3.one;
            o.Joint.gameObject.SetActive(true);
            if (p.What == Thing.Hydrant) { if (Jets.Count > 3) Jets.RemoveAt(0); Jets.Add((new Vector3(p.At.x, City.Kerb(p.At), p.At.y), now + 14f)); }
        }

        public void Update(GetawayState s, float dt)
        {
            Clear(s);
            foreach (var o in loose)
            {
                if (o.Left <= 0f) continue;
                o.Left -= dt;
                if (o.Left <= 0f) { o.Joint.gameObject.SetActive(false); continue; }
                o.Going += Vector3.down * (16f * dt);
                o.At += o.Going * dt;
                float ground = City.OverWater(new Vector2(o.At.x, o.At.z)) ? -6f : o.Low;
                if (o.At.y < ground && o.Going.y < 0f)
                {
                    o.At.y = ground;
                    o.Going = new Vector3(o.Going.x * 0.6f, -o.Going.y * 0.35f, o.Going.z * 0.6f);
                    o.Spin *= 0.55f;
                }
                float turn = o.Spin.magnitude * dt;
                if (turn > 0.001f) o.Turn = Quaternion.AngleAxis(turn, o.Spin.normalized) * o.Turn;
                o.Joint.SetPositionAndRotation(o.At, o.Turn);
                o.Joint.localScale = Vector3.one * Mathf.Clamp01(o.Left * 2.5f);
            }

            open = known ? Mathf.MoveTowards(open, s.Open ? 1f : 0f, dt * 0.9f) : s.Open ? 1f : 0f;
            known = true;
            foreach (var b in bars) b.localRotation = Quaternion.Euler(0f, 0f, -84f * Mathf.SmoothStep(0f, 1f, open));
        }
    }
}
