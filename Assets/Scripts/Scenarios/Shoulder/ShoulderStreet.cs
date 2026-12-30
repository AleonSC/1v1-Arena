using System.Collections.Generic;
using Shoulder.Sim;
using UnityEngine;

namespace Shoulder
{
    using Block = Shoulder.Sim.Block; // another game has one too

    /// <summary>
    /// The freeway, the city on both sides and what drives there. The truck stays where it is; all of this comes towards it. The houses
    /// are laid out in stretches of 72 metres which are used again and again, and the neon signs repeat every two of them: ShoulderRoad
    /// needs to know where they are, so that the wet road shows them (_ShWall).
    /// </summary>
    public sealed class ShoulderStreet
    {
        public const float Stretch = 72f;
        const int Ahead = 9, Behind = 3, Sorts = 6, Wrecks = 12;
        static readonly int own = Shader.PropertyToID("_Own"), shades = Shader.PropertyToID("_Shades"), far = Shader.PropertyToID("_Far");

        /// <summary>How many letters each sign has: see Art/Shoulder/neon.py.</summary>
        static readonly int[] Signs = { 3, 3, 2, 2, 2, 2, 2, 3, 2, 2 };
        static readonly Color[] Neons = { new Color32(0xff, 0x20, 0x50, 255), new Color32(0x0f, 0xd8, 0xb8, 255), new Color32(0xff, 0x30, 0x10, 255), new Color32(0x2a, 0x8c, 0xff, 255), new Color32(0xff, 0xb8, 0x1a, 255), new Color32(0xff, 0x2a, 0xd0, 255) };
        static readonly Color[] walls = { new Color32(0x8a, 0x7a, 0x68, 255), new Color32(0x6d, 0x76, 0x80, 255), new Color32(0xa5, 0x8f, 0x78, 255), new Color32(0x54, 0x58, 0x5e, 255), new Color32(0x8c, 0x5b, 0x48, 255), new Color32(0x2b, 0x36, 0x40, 255) };
        static readonly string[] kinds = { "Saloon", "Saloon", "Taxi", "Van", "Saloon", "Saloon", "Police", "Saloon", "Van", "Taxi", "Saloon", "Saloon" };
        static readonly Color[] paints = { new Color(0.80f, 0.79f, 0.75f), new Color(0.46f, 0.022f, 0.018f), new Color(0.86f, 0.42f, 0.01f), new Color(0.75f, 0.75f, 0.72f), new Color(0.02f, 0.075f, 0.21f), new Color(0.36f, 0.24f, 0.09f), new Color(0.80f, 0.80f, 0.80f), new Color(0.03f, 0.032f, 0.036f), new Color(0.07f, 0.16f, 0.15f), new Color(0.86f, 0.42f, 0.01f), new Color(0.22f, 0.24f, 0.26f), new Color(0.42f, 0.03f, 0.02f) };

        sealed class Wreck
        {
            public string Piece;
            public Vector3 At, Speed, Spin;
            public Quaternion Turn;
            public Vector4 Own;
            public float Age, Boom = -1f, Burns, Puff;
            public bool Car, Lies;
        }

        readonly Transform root;
        readonly ShoulderPuffs puffs;
        readonly bool rain;
        readonly Material world, city, skyline, road, neon;
        readonly List<Mesh> made = new List<Mesh>();
        readonly Mesh[] houses = new Mesh[Sorts], signs = new Mesh[2];
        readonly MeshRenderer[] houseAt = new MeshRenderer[Ahead + Behind], signAt = new MeshRenderer[Ahead + Behind], rails = new MeshRenderer[Ahead + Behind];
        readonly Transform before, behind;
        readonly Dictionary<string, List<MeshRenderer>> things = new Dictionary<string, List<MeshRenderer>>();
        readonly Dictionary<string, int> used = new Dictionary<string, int>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector4[] shade = new Vector4[14];
        readonly List<Wreck> wrecks = new List<Wreck>();
        readonly HashSet<int> hit = new HashSet<int>();
        Texture2D wall;
        int shadeCount;
        float left, stoppedFor;

        /// <summary>Where a wreck has just blown up, for the sound and the shaking; and what burns nearest.</summary>
        public readonly List<Vector3> Booms = new List<Vector3>();
        public readonly List<Vector3> Fires = new List<Vector3>();

        public ShoulderStreet(Transform parent, Material world, ShoulderPuffs puffs, bool rain)
        {
            this.world = world; this.puffs = puffs; this.rain = rain;
            root = new GameObject("Street").transform;
            root.SetParent(parent, false);
            var random = new System.Random(rain ? 5 : 3);
            city = ShoulderLook.Paint("ShoulderCity"); skyline = ShoulderLook.Paint("ShoulderCity"); skyline.SetFloat(far, 1f);
            road = ShoulderLook.Paint("ShoulderRoad"); neon = ShoulderLook.Paint("ShoulderNeon");

            for (int i = 0; i < Sorts; i++) houses[i] = Keep(Houses(random, i < Sorts / 2));
            if (rain) Neon(random); else { wall = Picture(4, 4); wall.SetPixels32(new Color32[16]); wall.Apply(false, true); }
            Shader.SetGlobalTexture("_ShWall", wall);

            var heap = new ShoulderHeap();
            Quaternion round = Quaternion.Euler(0f, 180f, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 6; k++) heap.Add(ShoulderLook.Piece("barrier"), new Vector3(s * 8.75f, 0f, k * 12f), Quaternion.identity);
                for (int k = 0; k < 2; k++) heap.Add(ShoulderLook.Piece("lamp"), new Vector3(s * 9.3f, 0f, k * 36f), s < 0 ? Quaternion.identity : round);
                // The edge of the bridge it all stands on
                Color32 grey = new Color32(120, 114, 104, 170); var rough = new Vector4(0.9f, 0f, 0f, 0.6f); float x = s * 9.75f;
                Vector3 a = new Vector3(x, -2.2f, 0f), b = new Vector3(x, -2.2f, Stretch), c = new Vector3(x, 0.02f, Stretch), d = new Vector3(x, 0.02f, 0f);
                if (s < 0) heap.Quad(b, a, d, c, Vector3.left, grey, rough, rough, rough, rough); else heap.Quad(a, b, c, d, Vector3.right, grey, rough, rough, rough, rough);
            }
            var rail = Keep(heap.Mesh("Rails"));
            for (int i = 0; i < houseAt.Length; i++)
            {
                houseAt[i] = ShoulderLook.Put(root, "Houses", houses[0], city, false);
                rails[i] = ShoulderLook.Put(root, "Rails", rail, world, i < 6);
                if (rain) signAt[i] = ShoulderLook.Put(root, "Neon", signs[i % 2], neon, false);
            }

            before = ShoulderLook.Put(root, "Ahead", Keep(Skyline(random, 1)), skyline, false).transform;
            behind = ShoulderLook.Put(root, "Downtown", Keep(Skyline(random, -1)), skyline, false).transform;

            heap = new ShoulderHeap();
            Color32 none = new Color32(255, 255, 255, 255); var up = Vector3.up;
            for (float z = -230f; z < 640f; z += z < 60f ? 10f : 58f) { float to = z < 60f ? z + 10f : z + 58f; heap.Quad(new Vector3(-9.8f, 0f, z), new Vector3(-9.8f, 0f, to), new Vector3(9.8f, 0f, to), new Vector3(9.8f, 0f, z), up, none, default, default, default, default); }
            ShoulderLook.Put(root, "Road", Keep(heap.Mesh("Road")), road, false);
            heap = new ShoulderHeap();
            Color32 soil = rain ? new Color32(26, 28, 32, 255) : new Color32(122, 108, 90, 255); var dull = new Vector4(0.95f, 0f, 0f, 0.7f);
            heap.Quad(new Vector3(-900f, -14f, -700f), new Vector3(-900f, -14f, 900f), new Vector3(900f, -14f, 900f), new Vector3(900f, -14f, -700f), up, soil, dull, dull, dull, dull);
            ShoulderLook.Put(root, "Ground", Keep(heap.Mesh("Ground")), world, false);
        }

        Mesh Keep(Mesh m) { made.Add(m); return m; }
        static Texture2D Picture(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, true, true) { name = "Neon on the road", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave };

        public void Destroy()
        {
            foreach (var m in made) Object.Destroy(m);
            Object.Destroy(wall); Object.Destroy(city); Object.Destroy(skyline); Object.Destroy(road); Object.Destroy(neon);
        }

        public void Reset() { wrecks.Clear(); hit.Clear(); Booms.Clear(); Fires.Clear(); left = stoppedFor = 0f; }

        // ---------------------------------------------------------------- the city

        static float Any(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

        static void House(ShoulderHeap heap, float x0, float x1, float z0, float z1, float low, float high, Color wall, float lit, float window, float floor, float seed)
        {
            Color32 c = wall; c.a = (byte)(lit * 255f);
            float f0 = 0f, f1 = Mathf.Max(1f, Mathf.Round((high - low) / floor));
            void Side(Vector3 a, Vector3 b, Vector3 n)
            {
                float w = Mathf.Max(1f, Mathf.Round((b - a).magnitude / window)); var up = Vector3.up * (high - low);
                heap.Quad(a, a + up, b + up, b, n, c, new Vector4(0f, f0, seed, 0f), new Vector4(0f, f1, seed, 0f), new Vector4(w, f1, seed, 0f), new Vector4(w, f0, seed, 0f));
            }
            Vector3 P(float x, float z) => new Vector3(x, low, z);
            Side(P(x0, z0), P(x1, z0), Vector3.back); Side(P(x1, z0), P(x1, z1), Vector3.right); Side(P(x1, z1), P(x0, z1), Vector3.forward); Side(P(x0, z1), P(x0, z0), Vector3.left);
            var roof = new Vector4(3f, -5f, seed, 0f);
            heap.Quad(new Vector3(x0, high, z0), new Vector3(x0, high, z1), new Vector3(x1, high, z1), new Vector3(x1, high, z0), Vector3.up, c, roof, roof, roof, roof);
        }

        /// <summary>One stretch. The road is higher than the ground they stand on.</summary>
        Mesh Houses(System.Random r, bool tall)
        {
            var heap = new ShoulderHeap();
            for (int s = -1; s <= 1; s += 2)
            {
                float z = 0f;
                while (z < Stretch - 10f)
                {
                    float deep = Mathf.Min(Any(r, 13f, 25f), Stretch - 1f - z), wide = Any(r, 14f, 26f), x = s * ((rain ? 24f : 27f) + wide / 2f + Any(r, 0f, 12f)), high = r.NextDouble() < 0.72 ? Any(r, 5f, 30f) : Any(r, 38f, 70f);
                    if (!tall) high *= 0.5f;
                    if (!rain && s > 0) high = Any(r, 2f, 9f); // the sun has to get through
                    var wall = walls[r.Next(walls.Length)];
                    float window = new[] { 1.4f, 1.9f, 2.6f }[r.Next(3)], floor = new[] { 3.2f, 3.6f, 4f }[r.Next(3)], lit = rain ? Any(r, 0.10f, 0.28f) : 0f, seed = r.Next(90);
                    House(heap, x - wide / 2f, x + wide / 2f, z, z + deep, -14f, high, wall, lit, window, floor, seed);
                    float k = Any(r, 0.12f, 0.3f);
                    House(heap, x - wide * k, x + wide * k * 0.4f, z + deep * 0.3f, z + deep * 0.6f, high, high + Any(r, 1.2f, 3f), wall * 0.8f, 0f, 40f, 40f, seed);
                    z += deep + Any(r, 1f, 9f);
                }
            }
            return heap.Mesh("Houses");
        }

        /// <summary>Towers on the horizon. way: 1 ahead, -1 downtown, which they leave.</summary>
        Mesh Skyline(System.Random r, int way)
        {
            var heap = new ShoulderHeap();
            for (int i = 0; i < 80; i++)
            {
                float x = (float)(System.Math.Sqrt(-2.0 * System.Math.Log(1.0 - r.NextDouble())) * System.Math.Cos(r.NextDouble() * 6.283)) * 150f - (way > 0 ? 80f : 0f), z = way * (way > 0 ? Any(r, 520f, 860f) : Any(r, 260f, 600f));
                float high = 40f + 190f * Mathf.Exp(-x * x / 14400f) * Any(r, 0.45f, 1.1f), wide = Any(r, 22f, 44f), angle = Mathf.Atan2(x, z) * Mathf.Rad2Deg;
                if (way > 0) { high *= 0.75f; if (!rain && angle > -3f && angle < 48f) high = new Vector2(x, z).magnitude * Any(r, 0.03f, 0.08f); }
                if (Mathf.Abs(x) < 30f && Mathf.Abs(z) < 420f) continue;
                House(heap, x - wide / 2f, x + wide / 2f, z - 14f, z + 14f, -14f, high, walls[r.Next(walls.Length)], rain ? Any(r, 0.1f, 0.35f) : 0f, 3f, 4f, r.Next(90));
                if (high > 80f && r.Next(2) == 0) House(heap, x - wide * 0.3f, x + wide * 0.3f, z - 9f, z + 9f, high, high * 1.2f, walls[3], rain ? 0.2f : 0f, 3f, 4f, r.Next(90));
            }
            return heap.Mesh("Skyline");
        }

        // ---------------------------------------------------------------- neon

        void Neon(System.Random r)
        {
            neon.SetTexture("_MainTex", Resources.Load<Texture2D>("Shoulder/Neon"));
            const int wide = 1024, high = 128; // 144 metres by 20, the left side below the right one
            var light = new Vector3[wide * high];
            for (int half = 0; half < 2; half++)
            {
                var heap = new ShoulderHeap();
                for (float z = 2f; z < Stretch - 2f; z += 6.2f)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (r.Next(8) == 0) continue;
                        int sign = r.Next(Signs.Length);
                        var c = Neons[r.Next(Neons.Length)]; float hue = new[] { 0.95f, 0.47f, 0.02f, 0.59f, 0.11f, 0.86f }[r.Next(6)], flicker = r.Next(9) == 0 ? 0.9f : 0.2f;
                        float x = s * Any(r, 11.6f, 19f), low = Any(r, 2.2f, 12f), tall = Signs[sign] * 2.3f, at = z + Any(r, -1f, 1f);
                        float u0 = (sign % 5 * 204 + 11f) / 1024f, u1 = (sign % 5 * 204 + 193f) / 1024f, v1 = 1f - (sign / 5 * 512 + 8f) / 1024f, v0 = 1f - (sign / 5 * 512 + tall * 73f + 2f) / 1024f;
                        Vector4 U(float u, float v) => new Vector4(u, v, hue, flicker);
                        Vector3 P(float a, float b, float d) => new Vector3(x + a, low + b, at + d);
                        // Both ways, so that the mirrors can be read too
                        heap.Quad(P(-1.25f, 0f, 0f), P(-1.25f, tall, 0f), P(1.25f, tall, 0f), P(1.25f, 0f, 0f), Vector3.back, c, U(u0, v0), U(u0, v1), U(u1, v1), U(u1, v0));
                        heap.Quad(P(1.25f, 0f, 0.2f), P(1.25f, tall, 0.2f), P(-1.25f, tall, 0.2f), P(-1.25f, 0f, 0.2f), Vector3.forward, c, U(u0, v0), U(u0, v1), U(u1, v1), U(u1, v0));
                        var glow = new Vector3(c.r * c.r, c.g * c.g, c.b * c.b) * 0.85f;
                        int y0 = Mathf.Max(1, Mathf.RoundToInt(low / 20f * 64f)), y1 = Mathf.Min(62, Mathf.RoundToInt((low + tall) / 20f * 64f)), x0 = Mathf.RoundToInt((half * Stretch + at - 1.25f) / 144f * wide), x1 = Mathf.RoundToInt((half * Stretch + at + 1.25f) / 144f * wide);
                        for (int v = y0; v <= y1; v++) for (int u = x0; u <= x1; u++) light[(v + (s > 0 ? 64 : 0)) * wide + (u % wide + wide) % wide] = glow * (0.6f + 0.4f * ((u + v) % 2));
                    }
                signs[half] = Keep(heap.Mesh("Neon"));
            }
            // Between the signs: windows
            var px = new Color32[wide * high];
            for (int i = 0; i < px.Length; i++)
            {
                var v = light[i];
                if (v == Vector3.zero && r.Next(26) == 0) v = new Vector3(0.10f, 0.055f, 0.02f);
                px[i] = new Color32((byte)(Mathf.Clamp01(v.x) * 255f), (byte)(Mathf.Clamp01(v.y) * 255f), (byte)(Mathf.Clamp01(v.z) * 255f), 255);
            }
            wall = Picture(wide, high);
            wall.SetPixels32(px); wall.Apply(true, true);
        }

        // ---------------------------------------------------------------- traffic

        MeshRenderer Thing(string name)
        {
            if (!things.TryGetValue(name, out var all)) things[name] = all = new List<MeshRenderer>();
            used.TryGetValue(name, out int n);
            used[name] = n + 1;
            if (n == all.Count) all.Add(ShoulderLook.Put(root, name, ShoulderLook.Piece(name).Mesh, world));
            if (!all[n].gameObject.activeSelf) all[n].gameObject.SetActive(true);
            return all[n];
        }

        void Set(string piece, Vector3 at, Quaternion turn, Vector4 paint)
        {
            var r = Thing(piece);
            r.transform.localPosition = at; r.transform.localRotation = turn;
            block.Clear(); block.SetVector(own, paint); r.SetPropertyBlock(block);
        }

        void Shade(float x, float z, float wide, float deep) { if (shadeCount < shade.Length) shade[shadeCount++] = new Vector4(x, z, wide, deep); }

        static Vector4 Paint(int look) { var c = paints[look % paints.Length]; return new Vector4(c.r, c.g, c.b, 0f); }
        static string Piece(in Block b) => b.Kind == Sim.Thing.Car ? kinds[b.Look % kinds.Length] : b.Kind == Sim.Thing.Works ? b.Look % 3 == 0 ? "fence" : b.Look % 2 == 0 ? "board" : "boardL" : "cones";
        static Quaternion Turn(in Block b) => Quaternion.Euler(0f, b.Kind == Sim.Thing.Car ? (b.Id * 37 % 9) - 4f : (b.Id * 53 % 17) - 8f, 0f);

        /// <summary>The truck has struck something: it flies.</summary>
        public void Strike(Match g, int id, float side)
        {
            int row = id >> 3;
            if (row < 0 || row >= Road.Rows || !hit.Add(id)) return;
            foreach (var b in g.Road.In(row)) if (b.Id == id) Throw(g, b, side);
        }

        void Throw(Match g, in Block b, float side)
        {
            float s = side == 0f ? 1f : Mathf.Sign(side), z = Mathf.Min(g.Road.Ahead(b, g.Dist), Truck.Nose + b.Long);
            bool car = b.Kind == Sim.Thing.Car;
            var w = new Wreck
            {
                Piece = Piece(b), Own = Paint(b.Look), Car = car, At = new Vector3(b.X, 0f, z), Turn = Turn(b),
                Speed = new Vector3(s * Random.Range(car ? 4f : 3f, car ? 8f : 9f), Random.Range(car ? 3.5f : 4f, car ? 6f : 8f), g.Speed * Random.Range(0.75f, 1.05f)),
                Spin = new Vector3(Random.Range(-90f, 160f), s * Random.Range(90f, 240f), -s * Random.Range(110f, 300f)), Boom = car && Random.value < 0.7f ? Random.Range(0.5f, 1.1f) : -1f,
            };
            if (wrecks.Count >= Wrecks) wrecks.RemoveAt(0);
            wrecks.Add(w);
        }

        /// <summary>The EMP has gone off: nobody steers any more.</summary>
        public void Pileup(float x)
        {
            for (int i = 0; i < 10; i++)
            {
                int look = i * 5 + 1; float s = i % 2 == 0 ? -1f : 1f, to = x + s * Random.Range(3.4f, 5.4f);
                if (Mathf.Abs(to) > 7f) to = x - s * Random.Range(3.4f, 5.4f);
                if (wrecks.Count >= Wrecks) wrecks.RemoveAt(0);
                wrecks.Add(new Wreck { Piece = kinds[look % kinds.Length], Own = Paint(look), Car = true, At = new Vector3(to, Random.Range(0f, 1f), 5f - i * 5.5f), Turn = Quaternion.Euler(0f, Random.Range(-70f, 70f), 0f), Speed = new Vector3(Random.Range(-1f, 1f), Random.Range(3f, 7f), Random.Range(-1f, 4f)), Spin = new Vector3(Random.Range(-120f, 120f), Random.Range(-90f, 90f), s * Random.Range(90f, 260f)), Boom = 0.5f + i * 0.31f });
            }
        }

        void Fly(Match g, float dt)
        {
            for (int i = wrecks.Count - 1; i >= 0; i--)
            {
                var w = wrecks[i];
                w.Age += dt;
                if (!w.Lies)
                {
                    w.Speed.y -= 13f * dt; w.At += w.Speed * dt; w.Turn = Quaternion.Euler(w.Spin * dt) * w.Turn;
                    float low = w.Car ? 0.55f * (1f - Mathf.Abs(Vector3.Dot(w.Turn * Vector3.up, Vector3.up))) : 0f;
                    if (w.Turn * Vector3.up is var up && up.y < 0f) low = Mathf.Max(low, -up.y * (w.Car ? 1.45f : 1f));
                    if (w.At.y < low && w.Speed.y < 0f)
                    {
                        w.At.y = low;
                        if (w.Speed.y < -2f) { puffs.Sparks(Near(w.At), Vector3.up + Vector3.back, w.Car ? 26 : 8, 8f); w.Spin *= 0.6f; }
                        w.Speed.y *= -0.28f; w.Speed.x *= 0.7f; w.Speed.z *= 0.8f; w.Spin *= 0.75f;
                        if (Mathf.Abs(w.Speed.y) < 0.5f && w.Spin.sqrMagnitude < 900f) { w.Lies = true; w.Speed.y = 0f; }
                    }
                    w.At.x = Mathf.Clamp(w.At.x, -8f, 8f);
                }
                else w.Speed = Vector3.MoveTowards(w.Speed, Vector3.zero, dt * 9f);
                if (w.Lies) w.At += w.Speed * dt;
                w.At.z -= g.Speed * dt;
                if (w.Boom > 0f && (w.Boom -= dt) <= 0f)
                {
                    w.Boom = -1f; w.Burns = 40f; w.Own.w = 1f;
                    w.Speed += new Vector3(0f, 4f, 0f); w.Lies = false; w.Spin += new Vector3(70f, 0f, 90f);
                    puffs.Explosion(Near(w.At + Vector3.up), 1.5f, -g.Speed * 0.35f); Booms.Add(Near(w.At));
                }
                if (w.Burns > 0f)
                {
                    w.Burns -= dt; w.Puff += dt * (w.At.z > 90f ? 8f : 16f);
                    while (w.Puff > 1f) { w.Puff -= 1f; puffs.Fire(Near(w.At + Vector3.up * 0.6f) + new Vector3(Random.Range(-0.7f, 0.7f), 0f, Random.Range(-1.2f, 1.2f)), new Vector3(0.4f, 3.4f, -g.Speed), 1.4f); }
                    Fires.Add(Near(w.At + Vector3.up * 1.2f));
                }
                if (w.At.z < -150f || w.Age > 60f && w.Burns <= 0f) wrecks.RemoveAt(i);
            }
        }

        Vector3 Near(Vector3 at) => root.localPosition + at;

        // ---------------------------------------------------------------- a picture

        /// <param name="dist">How far the truck has come, and where it is on the road, just now.</param>
        public void Draw(Match g, float dist, float x, float dt)
        {
            root.localPosition = new Vector3(-x, 0f, 0f);
            Booms.Clear(); Fires.Clear();
            if (dt > 0f) Fly(g, dt);
            used.Clear(); shadeCount = 0;

            int first = Mathf.FloorToInt(dist / Stretch) - Behind;
            for (int i = 0; i < houseAt.Length; i++)
            {
                int n = first + i;
                var at = new Vector3(0f, 0f, n * Stretch - dist);
                int sort = (n * 7 % (Sorts / 2) + Sorts / 2) % (Sorts / 2) + (n > 14 ? Sorts / 2 : 0); // the city gets lower
                houseAt[i].GetComponent<MeshFilter>().sharedMesh = houses[sort];
                houseAt[i].transform.localPosition = at; rails[i].transform.localPosition = at;
                if (!rain) continue;
                signAt[i].GetComponent<MeshFilter>().sharedMesh = signs[n & 1];
                signAt[i].transform.localPosition = at;
            }
            before.localPosition = new Vector3(0f, -dist * 0.02f, 0f);
            behind.localPosition = new Vector3(0f, -dist * 0.006f, -dist * 0.3f);

            // Big signs across the road, where no low one is close
            for (int k = Mathf.Max(0, Mathf.FloorToInt((dist - 200f) / 432f)); k * 432f + 130f - dist < 420f; k++)
            {
                float z = k * 432f + 130f, low = 1e4f;
                for (int r = 0; r < Road.Rows; r++) if (g.Road.In(r).Length > 0 && g.Road.In(r)[0].Kind == Sim.Thing.Sign) low = Mathf.Min(low, Mathf.Abs(g.Road.Row(r) - z));
                if (low > 22f && z - dist > -150f) Set(k % 2 == 0 ? "gantryA" : "gantryB", new Vector3(0f, 0f, z - dist), Quaternion.identity, default);
            }

            // Where it will come to stand, others already do. Whoever still drives there, drives on
            bool stops = g.Phase == Phase.Stopping || g.Phase == Phase.Stand || g.Phase == Phase.Over && g.Battery <= 0f;
            stoppedFor = stops ? stoppedFor + dt : 0f;
            left = g.Phase == Phase.Stopping ? g.Speed * g.Speed * Rules.Stopping / (2f * Rules.Top) : 0f;
            for (int r = g.Road.Next(dist, 140f); r < Road.Rows && g.Road.Row(r) - dist < 420f; r++)
                foreach (var b in g.Road.In(r))
                {
                    float z = g.Road.Ahead(b, dist);
                    bool car = b.Kind == Sim.Thing.Car;
                    if (b.Kind == Sim.Thing.Sign) { if (!stops || z - left > 30f || z < -20f) Set("low", new Vector3(0f, 0f, z), Quaternion.identity, default); continue; }
                    if (hit.Contains(b.Id)) continue;
                    if (g.Struck(b.Id)) { hit.Add(b.Id); continue; }
                    if (stops)
                    {
                        if (car && z > 0f) z += stoppedFor * (9f + stoppedFor * 6f);
                        if (!car && z - left > -22f && z - left < 24f && Mathf.Abs(z) > 14f) continue;
                        if (Mathf.Abs(b.X - x) < 1.25f + b.Wide && z - b.Long < Truck.Nose && z + b.Long > Truck.Back) { hit.Add(b.Id); Throw(g, b, b.X - x); continue; }
                    }
                    if (z > 420f || z < -140f) continue;
                    Set(Piece(b), new Vector3(b.X, 0f, z), Turn(b), Paint(b.Look));
                    if (z < 90f && z > -40f) Shade(b.X - x, z, b.Wide * (car ? 0.8f : 0.9f), car ? 1.9f : 0.3f);
                }
            if (stops) for (int i = 0; i < Match.Parked.Length; i++)
                {
                    var c = Match.Parked[i];
                    Set(kinds[(i * 5 + 1) % kinds.Length], new Vector3(c.x + Match.StopX, 0f, c.y + left), Quaternion.Euler(0f, c.z, 0f), Paint(i * 5 + 1));
                    Shade(c.x + Match.StopX - x, c.y + left, 0.8f, 1.9f);
                }
            foreach (var w in wrecks)
            {
                Set(w.Piece, w.At, w.Turn, w.Own);
                if (w.At.y < 1.6f && w.At.z < 90f) Shade(w.At.x - x, w.At.z, 0.8f, w.Car ? 1.6f : 0.4f);
            }
            foreach (var t in things) { used.TryGetValue(t.Key, out int n); for (int i = n; i < t.Value.Count; i++) if (t.Value[i].gameObject.activeSelf) t.Value[i].gameObject.SetActive(false); }
            for (int i = shadeCount; i < shade.Length; i++) shade[i] = Vector4.zero;
            road.SetVectorArray(shades, shade);
        }
    }
}
