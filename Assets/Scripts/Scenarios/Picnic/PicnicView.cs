using System.Collections.Generic;
using Picnic.Sim;
using UnityEngine;

namespace Picnic
{
    /// <summary>What somebody is about to do, drawn on the grass.</summary>
    public struct Ghost
    {
        public bool On, Fits;
        public int Side;
        public Vector2 At;
        /// <summary>Which Tool is to go there, or -1 if something stands there already.</summary>
        public int What;
        /// <summary>How far it reaches, or 0.</summary>
        public float Range;
    }

    /// <summary>A word that floats up from the lawn.</summary>
    public sealed class Mark { public Vector3 At; public string Text; public bool Sugar; public Color Color; public float Age; }

    /// <summary>Draws a game: the lawns, the thread the bugs follow, and everything that moves. It only ever reads the rules.</summary>
    public sealed partial class PicnicView
    {
        public readonly Camera Camera;
        public readonly List<Mark> Marks = new List<Mark>();

        sealed class Standing { public Tower Tower; public GameObject Root; public Transform Base, Head; public MeshRenderer Lens; public MaterialPropertyBlock Glow; public float Born, Shot = -9f, Pop, Yaw, Face, Foot; public int Level, Seen; }
        sealed class Crawler { public Pest What; public GameObject Root; public MeshRenderer Draws; public MaterialPropertyBlock Own = new MaterialPropertyBlock(); public float Health, HitAt, Walked; public Vector3 Top; public Vector2 Was; public int Seen; public bool Fresh; }
        sealed class Dish { public GameObject Root; public Transform At; public Lies Lies; public int Side, Seen; public Vector3 From; public float Go; public bool Fresh; }
        sealed class Child { public Transform Root, Head; public readonly Transform[] Arms = new Transform[2]; public float Cheer, Sad, Look; }
        sealed class Hand { public Transform Root; public float At = -9f; public Vector3 Where; }
        struct Bit { public Vector3 At, Way, To; public Color Color; public float Size, Life, Age, Arc; public bool Thrown, Floats; }
        struct Splat { public Vector3 At; public float Size, Till; public Color Color; }
        struct Stitch { public Vector3 At, Way; public float Born; }

        static readonly Vector3 sun = new Vector3(-0.52f, 1f, -0.5f).normalized;
        static readonly int team = Shader.PropertyToID("_Team"), walk = Shader.PropertyToID("_Walk"), cloud = Shader.PropertyToID("_PicnicCloud");
        static readonly float[] tall = { 0.42f, 0.58f, 0.66f, 0.3f, 1.02f, 1.05f };
        static readonly string[] bugs = { "ant", "beetle", "hopper", "wasp", "snail", "raccoon" }, tools = { "juice", "ketchup", "salt", "soda", "swatter", "glass" };
        static readonly string[] food = { "sandwich", "apple", "donut", "melon", "cheese", "cupcake", "hotdog", "cherry", "egg", "cookie", "banana", "pie" };
        /// <summary>How high above its foot a tower turns.</summary>
        static readonly float[] neck = { 0f, 0.1f, 0.08f, 0.08f, 0.12f, 0.1f };
        static readonly Color cream = PicnicLook.Hex(0xfff6df), white = PicnicLook.Hex(0xfffaf0), grass = PicnicLook.Hex(0x6f9a45), yarn = PicnicLook.Hex(0xfff9e9);
        static readonly Color[] squashed = { PicnicLook.Hex(0x7c3b24), PicnicLook.Hex(0x6d3b7d), PicnicLook.Hex(0x79a83c), PicnicLook.Hex(0xf2b92c), PicnicLook.Hex(0xc9586a), PicnicLook.Hex(0x8b8c93) };

        readonly Transform world;
        /// <summary>Whose picnic it is for whoever looks, or -1.</summary>
        readonly int viewer;
        readonly Material solid, ghosts, flat, above;
        readonly PicnicHeap bits, thread, stains, bars, beams;
        readonly Dictionary<int, Standing> towers = new Dictionary<int, Standing>();
        readonly Dictionary<int, Crawler> crawlers = new Dictionary<int, Crawler>();
        readonly Dictionary<int, Dish> dishes = new Dictionary<int, Dish>();
        readonly Dictionary<int, Vector3> before = new Dictionary<int, Vector3>(); // where the bugs were a step ago: u, v, and how high
        readonly Stack<Crawler>[] spare = new Stack<Crawler>[Rules.Breeds];
        readonly Child[] children = new Child[2];
        readonly Hand[] hands = new Hand[2];
        readonly List<Bit> flying = new List<Bit>();
        readonly List<Splat> splats = new List<Splat>();
        readonly List<Stitch>[] sewn = { new List<Stitch>(), new List<Stitch>() };
        readonly List<Vector2> path = new List<Vector2>();
        readonly List<int> gone = new List<int>();
        readonly List<(float at, System.Action what)> later = new List<(float, System.Action)>();
        readonly GameObject[] shown = new GameObject[Rules.Guns]; // the ghosts
        readonly MaterialPropertyBlock[] teams = { new MaterialPropertyBlock(), new MaterialPropertyBlock() };
        Transform hill;
        Vector3 place;
        Quaternion facing;
        int frame, threaded = -1;
        float t, shake, hillPop;
        bool sewing = true;

        public PicnicView(Transform world, int viewer)
        {
            this.world = world; this.viewer = viewer;
            solid = PicnicLook.Paint("PicnicSolid"); solid.enableInstancing = true;
            ghosts = PicnicLook.Paint("PicnicGhost"); flat = PicnicLook.Paint("PicnicFlat"); above = PicnicLook.Paint("PicnicFlat");
            above.SetFloat("_Test", 8f); above.renderQueue = 3100;
            for (int s = 0; s < 2; s++) { Vector4 c = PicnicLook.Team[s].linear; c.w = 0.92f; teams[s].SetVector(team, c); }
            for (int i = 0; i < spare.Length; i++) spare[i] = new Stack<Crawler>();

            Camera = Make.Cam(world, "Camera", PicnicLook.Hex(0xdfe6c0).linear);
            Camera.GetComponent<PostFx>().enabled = false; // it has a film of its own
            Camera.gameObject.AddComponent<PicnicFilm>();
            Camera.fieldOfView = 25f; Camera.nearClipPlane = 8f; Camera.farClipPlane = 160f;
            Camera.allowHDR = true;
            Camera.depthTextureMode |= DepthTextureMode.Depth;
            facing = Quaternion.LookRotation(new Vector3(0f, -Mathf.Sin(1.05f), Mathf.Cos(1.05f)));
            var light = Make.Sun(world, Color.white, 1f, Vector3.zero);
            light.transform.rotation = Quaternion.LookRotation(-sun);
            light.shadowStrength = 1f; light.shadowBias = 0.03f; light.shadowNormalBias = 0.3f;

            stains = new PicnicHeap(world, "Stains", flat, false);
            beams = new PicnicHeap(world, "Beams", flat, false);
            bars = new PicnicHeap(world, "Bars", above, false);
            bits = new PicnicHeap(world, "Bits", solid, true);
            thread = new PicnicHeap(world, "Thread", solid, true);
            Ground();
            for (int s = 0; s < 2; s++) { children[s] = Kid(s); hands[s] = new Hand { Root = Put("hand " + s, world, Vector3.zero).transform }; hands[s].Root.gameObject.SetActive(false); }
            Fit();
        }

        public void Close()
        {
            foreach (var h in new[] { bits, thread, stains, bars, beams }) h.Close();
            foreach (var m in new[] { solid, ghosts, flat, above }) Object.Destroy(m);
            foreach (var m in own) Object.Destroy(m);
        }

        // ---------------------------------------------------------------- where things are

        /// <summary>From the rules' lawn to the world. high: above the grass.</summary>
        public static Vector3 World(int side, Vector2 at, float high = 0f) { var g = Rules.Ground(side, at); return new Vector3(g.x, high, -g.y); }
        /// <summary>A turn round the axis that points up, in which things that look along x look towards (x, z).</summary>
        static Quaternion Towards(float x, float z) => Turned(Mathf.Atan2(-z, x));
        static Quaternion Turned(float a) => Quaternion.AngleAxis(a * Mathf.Rad2Deg, Vector3.up);
        static Quaternion Tipped(float a) => Quaternion.AngleAxis(a * Mathf.Rad2Deg, Vector3.forward);
        static Quaternion Rolled(float a) => Quaternion.AngleAxis(-a * Mathf.Rad2Deg, Vector3.right);

        static float Spread => 2f * Mathf.Tan(12.5f * Mathf.Deg2Rad);
        /// <summary>Of the HUD, kept free above and below the lawns.</summary>
        const float Top = 58f, Bottom = 176f;
        float fitted;

        /// <summary>Puts the camera where both lawns and both children are just in the picture.</summary>
        void Fit()
        {
            float wide = UI.W / UI.H;
            if (Mathf.Approximately(fitted, wide)) return;
            fitted = wide;
            Vector3 back = facing * Vector3.back, up = facing * Vector3.up, right = Vector3.right;
            float band = (UI.H - Top - Bottom) / UI.H, middle = (Bottom - Top) * 0.5f / UI.H;
            for (float d = 22f; d < 120f; d += 0.25f)
            {
                place = back * d;
                float far = 0f, low = 0f, high = 0f;
                for (int again = 0; again < 4; again++)
                {
                    far = 0f; low = 9f; high = -9f;
                    for (int i = 0; i < 3; i++)
                    {
                        var p = (i == 0 ? new Vector3(0.9f * (Rules.Cols + 5.2f), 0f, -Rules.Rows * 0.5f - 0.35f) : i == 1 ? new Vector3(Rules.Cols + 5.2f, 2.2f, -0.6f) : new Vector3(Rules.Cols + 5.2f, 0f, Rules.Rows * 0.5f + 0.3f)) - place;
                        float deep = -Vector3.Dot(p, back) * Spread, y = Vector3.Dot(p, up) / deep;
                        far = Mathf.Max(far, Vector3.Dot(p, right) / deep); low = Mathf.Min(low, y); high = Mathf.Max(high, y);
                    }
                    place += up * (((low + high) * 0.5f - middle) * d * Spread);
                }
                if (far < wide * 0.5f && high - low < band) break;
            }
        }

        /// <summary>Where on the HUD something is.</summary>
        public Vector2 OnScreen(Vector3 at)
        {
            var p = at - place;
            float deep = Vector3.Dot(p, facing * Vector3.forward) * Spread;
            return new Vector2(UI.W * 0.5f + Vector3.Dot(p, facing * Vector3.right) / deep * UI.H, UI.H * 0.5f - Vector3.Dot(p, facing * Vector3.up) / deep * UI.H);
        }

        /// <summary>What lies under a place on the HUD, so high above the grass: whose lawn, and where on it.</summary>
        public Vector2 Pick(Vector2 cursor, float high, out int side)
        {
            var way = facing * new Vector3((cursor.x - UI.W * 0.5f) / UI.H * Spread, (UI.H * 0.5f - cursor.y) / UI.H * Spread, 1f);
            var at = place + way * ((high - place.y) / way.y);
            return Rules.Lawn(new Vector2(at.x, -at.z), out side);
        }

        // ---------------------------------------------------------------- what just happened

        void Later(float wait, System.Action what) => later.Add((t + wait, what));
        void Throw(Vector3 from, Vector3 to, Color c, float size, float life, float arc = 0.25f) { if (flying.Count < 800) flying.Add(new Bit { At = from, To = to, Color = c, Size = size, Life = life, Arc = arc, Thrown = true }); }
        void Burst(Vector3 at, int many, float fast, params Color[] colors)
        {
            for (int i = 0; i < many && flying.Count < 800; i++)
            {
                float a = Random.Range(0f, 2f * Mathf.PI), q = Random.Range(0f, fast);
                flying.Add(new Bit { At = at, Way = new Vector3(Mathf.Cos(a) * q, Random.Range(fast * 0.5f, fast * 1.3f), Mathf.Sin(a) * q), Color = colors[i % colors.Length], Size = Random.Range(0.05f, 0.11f), Life = Random.Range(0.5f, 0.9f) });
            }
        }
        void Say(Vector3 at, string text, bool sugar, Color c) => Marks.Add(new Mark { At = at, Text = text, Sugar = sugar, Color = c });

        public void Happen(Game g, in Sim.Event e)
        {
            int s = e.Side;
            var at = World(s, e.At);
            towers.TryGetValue(e.Id, out var m);
            switch (e.Kind)
            {
                case Ev.Build: Burst(at + Vector3.up * 0.2f, 7, 1.3f, grass, PicnicLook.Hex(0xf4e6c8)); break;
                case Ev.Gone:
                    Burst(at + Vector3.up * 0.2f, 7, 1.3f, grass, PicnicLook.Hex(0xf4e6c8));
                    if (s == viewer) Say(at + Vector3.up * 0.8f, "+" + e.N, true, cream);
                    break;
                case Ev.Stronger: Burst(at + Vector3.up * 0.6f, 12, 2f, PicnicLook.Hex(0xf2b92c), cream); if (m != null) m.Pop = 1f; break;
                case Ev.Shot: if (m != null && m.Tower != null) { m.Shot = t; Fire(m, s, at, e.N == 1 ? 0.75f : 0.25f); } break;
                case Ev.Squash:
                    Burst(at + Vector3.up * (e.What == (int)Pest.Wasp ? 0.8f : 0.25f), e.What == (int)Pest.Raccoon ? 40 : e.What == (int)Pest.Snail ? 24 : 9, e.What == (int)Pest.Raccoon ? 4f : 2.1f, white, white, squashed[e.What]);
                    if (s == viewer && e.N > 2) Say(at + Vector3.up * 0.7f, "+" + e.N, true, cream);
                    break;
                case Ev.Grab: if (e.N == 1) children[s].Sad = 1.6f; break;
                case Ev.Taken:
                    children[e.N].Cheer = 1.8f; children[s].Sad = 1.6f;
                    Burst(World(s, new Vector2(-0.9f, Rules.Rows * 0.5f), 0.8f), 8, 2f, grass, PicnicLook.Hex(0xf4e6c8));
                    Say(World(s, new Vector2(-0.4f, Rules.Rows * 0.5f), 1.3f), "Stolen!", false, PicnicLook.Hex(e.N == 0 ? 0xff9a86 : 0x9cc8ff));
                    break;
                case Ev.Back: Burst(at + Vector3.up * 0.3f, 8, 1.6f, cream); children[s].Cheer = 0.8f; break;
                case Ev.Slap:
                    hands[s].At = t; hands[s].Where = at;
                    Later(0.09f, () => { Burst(at + Vector3.up * 0.1f, 6, 2f, cream, grass); shake = Mathf.Max(shake, 0.05f); });
                    break;
                case Ev.Knock: Burst(at + Vector3.up * 0.5f, 8, 2f, squashed[5], PicnicLook.Hex(0xf4e6c8)); shake = 0.12f; break;
                case Ev.Wave: case Ev.Send: hillPop = 1f; break;
                case Ev.Over: if (e.N >= 0) { children[e.N].Cheer = 99f; children[1 - e.N].Sad = 99f; } break;
            }
        }

        void Fire(Standing m, int side, Vector3 at, float high)
        {
            var w = m.Tower;
            var from = World(side, w.At, 0.95f);
            switch (w.What)
            {
                case Tool.Salt:
                    for (int i = 0; i < 9; i++) { float a = Random.Range(0f, 2f * Mathf.PI), r = Random.Range(0.3f, Rules.Range(w.What, w.Level)); Throw(from, World(side, w.At, 0.05f) + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), Color.white, 0.035f, Random.Range(0.3f, 0.45f), 0.5f); }
                    break;
                case Tool.Ketchup:
                    Throw(from, at + Vector3.up * high, PicnicLook.Hex(0xd5321f), 0.1f, 0.16f);
                    Stain(at + new Vector3(Random.Range(-0.2f, 0.2f), 0.055f, Random.Range(-0.2f, 0.2f)), Random.Range(0.09f, 0.17f), 5f, PicnicLook.Hex(0xb3281a));
                    break;
                case Tool.Soda:
                    from.y = 0.85f;
                    for (int i = 0; i < 9; i++) { float a = Random.Range(0f, 2f * Mathf.PI), r = Random.Range(0f, 1f); Throw(from, at + new Vector3(Mathf.Cos(a) * r, 0.12f, Mathf.Sin(a) * r), PicnicLook.Hex(i % 3 == 0 ? 0x9ed0a8 : 0xfff6e2), Random.Range(0.09f, 0.16f), Random.Range(0.22f, 0.34f), 1.1f); }
                    Stain(at + Vector3.up * 0.055f, 1.1f, 2.2f, PicnicLook.Hex(0xe9dfbd));
                    break;
                case Tool.Swatter:
                    m.Face = Mathf.Atan2(-(at.z - from.z), at.x - from.x);
                    Later(0.1f, () => Burst(at + Vector3.up * high, 5, 1.6f, cream));
                    break;
            }
        }
        void Stain(Vector3 at, float size, float lasts, Color c) { if (splats.Count < 240) splats.Add(new Splat { At = at, Size = size, Till = t + lasts, Color = c }); }

        // ---------------------------------------------------------------- every frame

        /// <summary>Right before the game goes on: this is where everybody comes from.</summary>
        public void Before(Game g)
        {
            before.Clear();
            foreach (var s in g.Sides) foreach (var b in s.Bugs) before[b.Id] = new Vector3(b.At.x, b.At.y, b.Up);
        }

        static float Ease(float k) => 1f - Mathf.Pow(1f - k, 3f);

        /// <param name="blend">How far it is from where Before was called to where the game is now.</param>
        public void Draw(Game g, float blend, float dt, in Ghost ghost)
        {
            t += dt; frame++;
            Fit();
            for (int i = 0; i < later.Count; i++) if (later[i].at <= t) { var what = later[i].what; later.RemoveAt(i--); what(); }
            var over = Rules.Cloud(g.Time);
            Shader.SetGlobalVector(cloud, new Vector4(over.x, -over.y, 0f, 0f));
            Sew(g);
            bars.Begin(); beams.Begin();
            foreach (var s in g.Sides) foreach (var b in s.Bugs) Crawl(s.Number, b, blend, dt);
            foreach (var p in crawlers) if (p.Value.Seen != frame) gone.Add(p.Key);
            foreach (int id in gone) { var c = crawlers[id]; crawlers.Remove(id); c.Root.SetActive(false); spare[(int)c.What].Push(c); }
            gone.Clear();
            foreach (var s in g.Sides) foreach (var w in s.Towers) Stand(s, w, dt);
            foreach (var p in towers) if (p.Value.Seen != frame) gone.Add(p.Key);
            foreach (int id in gone) { Object.Destroy(towers[id].Root); towers.Remove(id); }
            gone.Clear();
            foreach (var s in g.Sides) foreach (var f in s.Food) Serve(s, f, dt);
            foreach (var p in dishes) if (p.Value.Seen != frame) gone.Add(p.Key);
            foreach (int id in gone) { Object.Destroy(dishes[id].Root); dishes.Remove(id); }
            gone.Clear();
            Point(ghost);
            bars.End(); beams.End();
            Bits(dt);
            Stains(g);
            for (int s = 0; s < 2; s++) { Play(g, s, dt); Slap(s); }
            hillPop = Mathf.Max(0f, hillPop - dt * 3f);
            hill.localScale = new Vector3(0.98f, 0.98f * (1f + Mathf.Sin(hillPop * Mathf.PI * 2f) * 0.12f), 0.98f);
            for (int i = Marks.Count - 1; i >= 0; i--) if ((Marks[i].Age += dt) > 1.1f) Marks.RemoveAt(i);
            shake = Mathf.Max(0f, shake - dt * 0.5f);
            Camera.transform.localPosition = place + new Vector3(Mathf.Sin(t * 90f) * shake, Mathf.Cos(t * 77f) * shake, 0f);
            Camera.transform.localRotation = facing;
        }

        Crawler Hatch(Bug b)
        {
            Crawler c;
            if (spare[(int)b.What].Count > 0) { c = spare[(int)b.What].Pop(); c.Root.SetActive(true); }
            else
            {
                c = new Crawler { What = b.What, Root = Put("bug " + bugs[(int)b.What], world, Vector3.zero) };
                c.Draws = c.Root.GetComponent<MeshRenderer>();
            }
            c.Fresh = true; c.Health = 1f; c.HitAt = -9f; c.Walked = b.Id % 7 * 0.3f;
            return c;
        }

        void Crawl(int s, Bug b, float blend, float dt)
        {
            if (!crawlers.TryGetValue(b.Id, out var c)) crawlers[b.Id] = c = Hatch(b);
            c.Seen = frame;
            var breed = Rules.Of(b.What);
            Vector2 at = b.At;
            float up = b.Up;
            if (before.TryGetValue(b.Id, out var was)) { at = Vector2.Lerp(new Vector2(was.x, was.y), at, blend); up = Mathf.Lerp(was.z, up, blend); }
            if (c.Fresh) { c.Fresh = false; c.Was = at; }
            c.Walked += (at - c.Was).magnitude; c.Was = at;
            float health = b.Health / b.Most;
            if (health < c.Health - 0.001f) c.HitAt = t;
            c.Health = health;
            float y = breed.Flies ? 0.78f + Mathf.Sin(t * 5f + b.Id) * 0.08f : up, hit = Mathf.Clamp01(1f - (t - c.HitAt) * 6f);
            if (at.x < 0f && !breed.Flies) y += 0.5f * Mathf.Clamp01(-at.x / 0.6f); // out of the hill
            float size = Mathf.Clamp((at.x + 0.75f) * 3f, 0.2f, 1f) * (b.What == Pest.Raccoon ? 1.02f : b.What == Pest.Ant ? 0.9f : 0.95f);
            var where = World(s, at, y);
            var tr = c.Root.transform;
            tr.localPosition = where;
            tr.localRotation = Towards(b.Way.x * (s == 1 ? 1f : -1f), -b.Way.y) * Rolled(Mathf.Sin(t * 9f + b.Id) * (breed.Flies ? 0.08f : b.What == Pest.Raccoon ? 0.05f : 0f)) * Tipped(up > 0f ? Mathf.Clamp(b.Hop * -2f - 0.5f, -0.5f, 0.5f) * -0.8f : 0f);
            tr.localScale = new Vector3(size * (1f + hit * 0.16f), size * (1f - hit * 0.28f), size * (1f + hit * 0.16f));
            Vector4 whose = (b.From < 0 ? PicnicLook.Nobody : PicnicLook.Team[b.From]).linear;
            whose.w = 1f;
            c.Own.SetVector(team, whose);
            c.Own.SetFloat(walk, c.Walked * (b.What == Pest.Ant ? 1.1f : b.What == Pest.Raccoon ? 0.5f : 0.9f) + (breed.Flies ? t * 1.3f : 0f));
            c.Draws.SetPropertyBlock(c.Own);
            c.Top = where + Vector3.up * (tall[(int)b.What] * size);
            if (health >= 0.999f || b.What == Pest.Ant) return;
            float wide = b.What == Pest.Raccoon ? 1f : b.What == Pest.Snail ? 0.8f : 0.5f;
            var bar = where + Vector3.up * (tall[(int)b.What] + 0.22f + (b.Has.Count > 0 ? 0.5f : 0f));
            Bar(bar, 0f, wide + 0.05f, 0.135f, PicnicLook.Hex(0x3a2a22));
            Bar(bar, -wide * (1f - health) * 0.5f, wide * health, 0.085f, PicnicLook.Hex(health > 0.5f ? 0xa5d24a : health > 0.25f ? 0xf2b92c : 0xe8502f));
        }

        void Bar(Vector3 at, float aside, float wide, float high, Color c)
        {
            Vector3 x = facing * Vector3.right * (wide * 0.5f), y = facing * Vector3.up * (high * 0.5f);
            at += facing * Vector3.right * aside;
            bars.Quad(at - x - y, at - x + y, at + x + y, at + x - y, c);
        }

        void Stand(Side side, Tower w, float dt)
        {
            int s = side.Number;
            if (!towers.TryGetValue(w.Id, out var m)) towers[w.Id] = m = Build(s, w);
            m.Seen = frame; m.Tower = w;
            for (; m.Level < w.Level; m.Level++) // a golden button for each time it got stronger
            {
                float a = 0.75f + m.Level * 0.62f;
                Put("star", m.Root.transform, new Vector3(Mathf.Cos(a) * 0.37f * (s == 1 ? -1f : 1f), 0.1f, -Mathf.Sin(a) * 0.37f));
            }
            m.Pop = Mathf.Max(0f, m.Pop - dt * 3f);
            float age = t - m.Born, k = age < 0.35f ? 1f + Mathf.Sin(age / 0.35f * Mathf.PI) * 0.25f - (1f - Ease(age / 0.35f)) * 0.9f : 1f, grown = 1f + w.Level * 0.06f + Mathf.Sin(m.Pop * Mathf.PI) * 0.25f, thin = 1f / Mathf.Sqrt(k);
            m.Root.transform.localScale = new Vector3(thin, k, thin) * grown;
            if (m.Head == null) return;

            float tip = w.Down > 0f ? Ease(Mathf.Clamp01((5f - w.Down) * 4f)) * Mathf.Min(1f, w.Down / 0.3f) : 0f, high = neck[(int)w.What], turn = 0f, lean = 0f, squeeze = 1f, q = t - m.Shot;
            var at = m.Root.transform.localPosition;
            Crawler aim = null;
            if (w.Aim != 0 && crawlers.TryGetValue(w.Aim, out aim) && aim.Seen == frame) { var to = aim.Root.transform.localPosition - at; m.Face = Mathf.Atan2(-to.z, to.x); } else aim = null;
            m.Yaw += Mathf.DeltaAngle(m.Yaw * Mathf.Rad2Deg, m.Face * Mathf.Rad2Deg) * Mathf.Deg2Rad * Mathf.Min(1f, dt * 14f);
            switch (w.What)
            {
                case Tool.Ketchup: lean = -0.28f; if (q < 0.25f) { float e = Mathf.Sin(q / 0.25f * Mathf.PI); squeeze = 1f - e * 0.24f; lean -= e * 0.25f; } break;
                case Tool.Salt: if (q < 0.5f) { lean = -0.35f; turn = Mathf.Sin(t * 38f) * 0.12f; high += Mathf.Abs(Mathf.Sin(t * 16f)) * 0.12f; } break;
                case Tool.Soda:
                    if (q < 0.4f) { float e = Mathf.Sin(q / 0.4f * Mathf.PI); squeeze = 1f + e * 0.25f; lean = -0.7f * e; }
                    else if (aim != null && q > Rules.Of(w.What).Every - 0.7f) turn = Mathf.Sin(t * 50f) * 0.12f; // about to go off
                    break;
                case Tool.Swatter: { float e = q < 0.09f ? q / 0.09f : q < 0.5f ? 1f - Ease((q - 0.09f) / 0.41f) : 0f; lean = -1.5f * e + 0.22f * (1f - e) + Mathf.Sin(t * 2f + w.Id) * 0.03f; break; }
                case Tool.Glass:
                    lean = aim != null ? -0.5f : -0.12f;
                    var shine = Color.Lerp(PicnicLook.Hex(0xd8f1ff), PicnicLook.Hex(0xffe98a), aim != null ? 0.35f + w.Heat * 0.65f : 0f);
                    shine.a = aim != null ? 0.55f + w.Heat * 0.35f : 0.42f;
                    Lens(m, shine);
                    if (aim != null) Beam(at + new Vector3(Mathf.Cos(m.Yaw) * 0.38f, 0.8f, -Mathf.Sin(m.Yaw) * 0.38f), aim.Root.transform.localPosition + Vector3.up * 0.3f, w.Heat, dt);
                    break;
            }
            if (tip > 0f) high = neck[(int)w.What] + 0.12f * tip;
            m.Head.localPosition = Vector3.up * high;
            m.Head.localRotation = Turned(m.Yaw + turn) * Tipped(lean - 1.45f * tip);
            m.Head.localScale = new Vector3(1f / Mathf.Sqrt(squeeze), squeeze, 1f / Mathf.Sqrt(squeeze));
        }

        void Beam(Vector3 from, Vector3 to, float heat, float dt)
        {
            float r = 0.018f + heat * 0.045f * (1f + Mathf.Sin(t * 40f) * 0.15f);
            var aside = Vector3.Cross(to - from, facing * Vector3.forward).normalized * r;
            var c = PicnicLook.Hex(heat > 0.7f ? 0xfff3b0 : 0xffcf4a);
            c.a = 0.85f;
            beams.Quad(from - aside, from + aside, to + aside, to - aside, c);
            if (Random.value < dt * 14f && flying.Count < 800) flying.Add(new Bit { At = to + Vector3.up * 0.2f, Way = new Vector3(Random.Range(-0.3f, 0.3f), 0.9f, Random.Range(-0.3f, 0.3f)), Color = PicnicLook.Hex(0x77706b), Size = Random.Range(0.05f, 0.1f), Life = 0.7f, Floats = true });
        }

        void Serve(Side side, Food f, float dt)
        {
            if (!dishes.TryGetValue(f.Id, out var d))
            {
                dishes[f.Id] = d = new Dish { Root = Put("food " + food[(int)f.What], world, Vector3.zero), Fresh = true, Go = 1f };
                d.At = d.Root.transform;
                d.At.localRotation = Turned(f.Id * 1.7f % 1.2f - 0.6f);
            }
            d.Seen = frame;
            Vector3 to;
            float size = 1f;
            if (f.At == Lies.Home) to = World(side.Number, Rules.Spot(f.Spot), 0.1f);
            else if (f.At == Lies.Ground) { to = World(side.Number, f.Where, 0.05f + Mathf.Abs(Mathf.Sin(t * 4f + f.Id)) * 0.16f); size = 0.86f; }
            else
            {
                if (!crawlers.TryGetValue(f.By, out var c) || c.Seen != frame) return;
                to = c.Top + Vector3.up * (Mathf.Max(0, side.Bug(f.By).Has.IndexOf(f)) * 0.34f + Mathf.Sin(t * 12f + f.Id) * 0.03f); size = 0.8f;
            }
            if (d.Fresh || d.Lies != f.At || d.Side != side.Number)
            {
                if (!d.Fresh) { d.From = d.At.localPosition; d.Go = 0f; }
                d.Fresh = false; d.Lies = f.At; d.Side = side.Number;
            }
            bool home = f.At == Lies.Home;
            d.Go = Mathf.Min(1f, d.Go + dt * (home ? 2.6f : 6f));
            if (d.Go < 1f) { to = Vector3.Lerp(d.From, to, Ease(d.Go)); to.y += Mathf.Sin(d.Go * Mathf.PI) * (home ? 1.6f : 0.2f); }
            d.At.localPosition = to;
            d.At.localScale = Vector3.one * size;
            if (f.At == Lies.Ground) d.At.localRotation = Turned(dt * 1.6f) * d.At.localRotation;
        }

        void Bits(float dt)
        {
            bits.Begin();
            var ball = PicnicLook.Model("puff");
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var b = flying[i];
                if ((b.Age += dt) >= b.Life) { flying[i] = flying[flying.Count - 1]; flying.RemoveAt(flying.Count - 1); continue; }
                float size = b.Size;
                var at = b.At;
                if (b.Thrown) { float k = b.Age / b.Life; at = Vector3.Lerp(b.At, b.To, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * b.Arc); }
                else
                {
                    b.Way.y -= dt * (b.Floats ? -0.2f : 7f);
                    b.At += b.Way * dt;
                    if (b.At.y < b.Size) { b.At.y = b.Size; b.Way = new Vector3(b.Way.x * 0.7f, b.Way.y * -0.3f, b.Way.z * 0.7f); }
                    at = b.At;
                    size *= Mathf.Min(1f, (b.Life - b.Age) * 4f);
                }
                flying[i] = b;
                bits.Add(ball, at, Quaternion.identity, Vector3.one * size, b.Color);
            }
            bits.End();
        }

        void Stains(Game g)
        {
            stains.Begin();
            foreach (var s in g.Sides) foreach (var m in s.Slime) { float r = 0.3f * Mathf.Clamp01((m.Till - g.Time) * 0.6f); if (r > 0f) stains.Disc(World(s.Number, m.At, 0.03f), r, r * 0.94f, UI.Alpha(PicnicLook.Hex(0xcfe6a8), 0.7f)); }
            for (int i = splats.Count - 1; i >= 0; i--)
            {
                var p = splats[i];
                if (p.Till <= t) { splats.RemoveAt(i); continue; }
                float r = p.Size * Mathf.Clamp01(p.Till - t);
                stains.Disc(p.At, r, r * 0.94f, UI.Alpha(p.Color, 0.7f));
            }
            stains.End();
        }

        // ---------------------------------------------------------------- the thread they follow

        /// <summary>A stitch every now and then along the way through the maze. Where the way has changed they are sewn anew, one after the other.</summary>
        void Sew(Game g)
        {
            int now = 17;
            foreach (var s in g.Sides) foreach (bool b in s.Full) now = unchecked(now * 31 + (b ? 1 : 2));
            if (now != threaded)
            {
                threaded = now; sewing = true;
                for (int s = 0; s < 2; s++) Along(g, s);
            }
            if (!sewing) return;
            sewing = false;
            thread.Begin();
            var pill = PicnicLook.Model("thread");
            foreach (var side in sewn) foreach (var s in side)
            {
                float k = Mathf.Clamp01((t - s.Born) * 5f);
                if (k < 1f) sewing = true;
                if (k > 0f) thread.Add(pill, s.At, Quaternion.FromToRotation(Vector3.up, s.Way), new Vector3(1f, k, 1f), yarn);
            }
            thread.End();
        }

        readonly List<Vector3> curve = new List<Vector3>();
        readonly List<Stitch> old = new List<Stitch>();

        void Along(Game g, int side)
        {
            g.Path(side, path);
            curve.Clear();
            Vector3 P(int i) => i < 0 ? 2f * P(0) - P(1) : i >= path.Count ? 2f * P(path.Count - 1) - P(path.Count - 2) : World(side, path[i], 0.035f);
            for (int i = 0; i + 1 < path.Count; i++)
            {
                Vector3 a = P(i), b = P(i + 1), m = (b - P(i - 1)) * 0.35f, n = (P(i + 2) - a) * 0.35f;
                for (int k = 0; k < 10; k++) { float u = k * 0.1f, uu = u * u, v = uu * u; curve.Add(a * (2f * v - 3f * uu + 1f) + m * (v - 2f * uu + u) + b * (3f * uu - 2f * v) + n * (v - uu)); }
            }
            curve.Add(P(path.Count - 1));
            float all = 0f;
            for (int i = 1; i < curve.Count; i++) all += (curve[i] - curve[i - 1]).magnitude;
            var list = sewn[side];
            old.Clear(); old.AddRange(list);
            list.Clear();
            int many = Mathf.Max(1, Mathf.FloorToInt(all / 0.3f)), at = 1;
            float gone = 0f;
            for (int i = 0; i < many; i++)
            {
                float want = (i + 0.5f) / many * all, piece;
                while (at < curve.Count - 1 && gone + (piece = (curve[at] - curve[at - 1]).magnitude) < want) { gone += piece; at++; }
                Vector3 way = (curve[at] - curve[at - 1]).normalized, here = curve[at - 1] + way * (want - gone);
                bool same = i < old.Count && (old[i].At - here).magnitude < 0.12f;
                list.Add(new Stitch { At = here, Way = way, Born = same ? old[i].Born : t + 0.5f * i / many });
            }
        }

        // ---------------------------------------------------------------- the two of them

        void Play(Game g, int s, float dt)
        {
            var c = children[s];
            c.Cheer = Mathf.Max(0f, c.Cheer - dt); c.Sad = Mathf.Max(0f, c.Sad - dt);
            float up = Mathf.Min(1f, c.Cheer * 3f), low = up > 0f ? 0f : Mathf.Min(1f, c.Sad * 3f), seed = s * 3f, to = Mathf.Sin(t * 0.7f + seed) * 0.4f;
            Bug near = null;
            foreach (var b in g.Sides[s].Bugs) { if (near == null) near = b; if (b.Has.Count > 0) { near = b; break; } }
            if (near != null) to = Mathf.Atan2(-(near.At.y - Rules.Rows * 0.5f - 0.2f), Rules.Cols + 3.9f - near.At.x);
            c.Look += ((s == 1 ? -1f : 1f) * (Mathf.Clamp(to, -0.8f, 0.8f) + 0.25f) - c.Look) * Mathf.Min(1f, dt * 4f);
            c.Head.localRotation = Rolled(Mathf.Sin(t * 1.3f + seed) * 0.05f) * Turned(-c.Look) * Tipped(low * -0.3f + up * 0.12f + Mathf.Sin(t * 2f + seed) * 0.02f);
            c.Head.localPosition = Vector3.up * (1.24f + Mathf.Abs(Mathf.Sin(t * 9f)) * 0.1f * up);
            var at = c.Root.localPosition;
            at.y = Mathf.Abs(Mathf.Sin(t * 9f)) * 0.3f * up;
            c.Root.localPosition = at;
            for (int i = 0; i < 2; i++) c.Arms[i].localRotation = Rolled((i == 1 ? 1f : -1f) * (-0.35f - up * 2.4f + Mathf.Sin(t * 16f + i) * 0.2f * up)) * Tipped(low * 2.3f + 0.35f);
        }

        void Slap(int s)
        {
            var h = hands[s];
            float q = t - h.At;
            bool on = q < 0.5f;
            if (h.Root.gameObject.activeSelf != on) h.Root.gameObject.SetActive(on);
            if (!on) return;
            float k = q < 0.09f ? q / 0.09f : 1f, l = q > 0.2f ? (q - 0.2f) / 0.3f : 0f;
            h.Root.localPosition = h.Where + new Vector3(s == 1 ? 0.35f : -0.35f, 0.16f + (1f - k) * 1.8f + l * l * 3f, -l * 0.8f - 0.1f);
            h.Root.localRotation = Turned(-(s == 1 ? Mathf.PI - 0.3f : 0.3f)) * Tipped((1f - k) * 0.7f + l * 0.5f);
        }

        // ---------------------------------------------------------------- what is about to be built

        void Point(in Ghost o)
        {
            for (int i = 0; i < shown.Length; i++) if (shown[i] != null && shown[i].activeSelf != (o.On && o.What == i)) shown[i].SetActive(o.On && o.What == i);
            if (!o.On) return;
            var c = PicnicLook.Hex(o.Fits ? 0xfff6df : 0xff5a3c);
            if (o.What >= 0)
            {
                var g = shown[o.What];
                if (g == null)
                {
                    g = shown[o.What] = new GameObject("Ghost");
                    g.transform.SetParent(world, false);
                    Put("base " + tools[o.What], g.transform, Vector3.zero, ghosts, false).GetComponent<MeshRenderer>().SetPropertyBlock(teams[o.Side]);
                    if (o.What > 0) Put("head " + tools[o.What], g.transform, Vector3.up * neck[o.What], ghosts, false);
                }
                g.transform.localPosition = World(o.Side, o.At, 0.05f);
                g.transform.localRotation = Turned(o.Side == 1 ? 0f : Mathf.PI);
                var at = World(o.Side, o.At, 0.1f);
                bars.Quad(at + new Vector3(-0.46f, 0f, -0.46f), at + new Vector3(-0.46f, 0f, 0.46f), at + new Vector3(0.46f, 0f, 0.46f), at + new Vector3(0.46f, 0f, -0.46f), UI.Alpha(c, 0.34f));
            }
            if (o.Range <= 0f) return;
            int n = Mathf.RoundToInt(o.Range * 2f * Mathf.PI / 0.26f);
            var middle = World(o.Side, o.At, 0.1f);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2f * Mathf.PI / n + t * 0.12f;
                Vector3 off = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), way = new Vector3(-off.z, 0f, off.x) * 0.09f;
                beams.Quad(middle + off * (o.Range - 0.028f) - way, middle + off * (o.Range + 0.028f) - way, middle + off * (o.Range + 0.028f) + way, middle + off * (o.Range - 0.028f) + way, c);
            }
        }
    }
}
