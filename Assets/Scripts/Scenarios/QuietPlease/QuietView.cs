using System.Collections.Generic;
using Foresight;
using Quiet.Sim;
using UnityEngine;

namespace Quiet
{
    /// <summary>A black library made of print, lit only by what makes a sound, and the camera behind whoever plays here.</summary>
    public sealed class QuietView : IPicture<Match>
    {
        const int Waves = 12, Lamps = 5, Rings = 96, Round = 1024;
        /// <summary>How fast a sound runs over the floor.</summary>
        const float Fast = 9f;
        static readonly float[] radii = { 0.55f, 1.15f, 1.9f, 2.8f, 3.9f, 5.2f, 6.8f, 8.6f };

        struct Ring { public float Age, Radius, Strong, Fade; public Color Ink; public int Word, Times; }
        struct Wave { public Vector2 At; public float Age, Far, Strong; public Color Ink; }
        struct Lamp { public Vector3 At; public float Age, Power; public Color Ink; }

        public readonly Camera Camera;
        /// <summary>Where the two of them are shown, and her.</summary>
        public readonly Vector3[] At = new Vector3[3];
        /// <summary>Which way the camera looks, in degrees from the front door.</summary>
        public float Yaw { get; private set; }

        readonly int who;
        readonly Transform world;
        readonly List<Mesh> made = new List<Mesh>();
        readonly List<Material> paints = new List<Material>();
        readonly QuietBody[] bodies = new QuietBody[3];
        readonly Transform[] books = new Transform[Rules.Books * 2], throws = new Transform[8], loose = new Transform[Hall.Spots.Count];
        readonly MeshRenderer[] bookPaint = new MeshRenderer[Rules.Books * 2], ringPaint = new MeshRenderer[Rings];
        readonly float[] lit = new float[Rules.Books * 2];
        readonly Transform[] ringAt = new Transform[Rings];
        readonly Ring[] rings = new Ring[Rings];
        readonly Mesh[] ringMesh = new Mesh[8];
        readonly Wave[] waves = new Wave[Waves];
        readonly Lamp[] lamps = new Lamp[2];
        readonly Transform mark;
        readonly MeshRenderer markPaint;
        readonly Transform arc;
        readonly Mesh arcMesh;
        readonly Vector3[] arcAt = new Vector3[16 * 4];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Texture2D walls;
        readonly float[] wall = new float[Round * 2 * 4];
        readonly Vector4[] waveAt = new Vector4[Waves], waveInk = new Vector4[Waves], lampAt = new Vector4[Lamps], lampInk = new Vector4[Lamps], rodA = new Vector4[30], rodB = new Vector4[30], around = new Vector4[3];

        readonly Vector3[] was = new Vector3[3];
        readonly float[] turned = new float[3], turn = new float[3];
        readonly Slip[] slip = new Slip[3];
        int nextRing, nextWave, strikes;
        float now, ticked, hummed, back = 4.3f, tilt = 17f, dawn, strike, shake;
        Vector3 look;
        bool cut = true;

        static readonly int inkId = Shader.PropertyToID("_Ink"), wordId = Shader.PropertyToID("_Word"), lookId = Shader.PropertyToID("_Look");

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public QuietView(Transform world, Match g, int who)
        {
            this.world = world; this.who = who;
            Camera = Make.Cam(world, "Camera", Color.black);
            Camera.nearClipPlane = 0.08f; Camera.farClipPlane = 60f; Camera.fieldOfView = 58f;
            Camera.GetComponent<PostFx>().enabled = false; // it has a film of its own
            Camera.gameObject.AddComponent<QuietFilm>();

            var paper = Keep(QuietLook.Print(false, 1.9f, QuietLook.Paper, 0.05f, 0.75f));
            foreach (var c in Hall.Cases) Put(c.Kind, QuietLook.Thing(c.Kind), paper, new Vector3(c.At.x, c.High, c.At.y), c.Turn);
            foreach (var p in Hall.Props) Put(p.Kind, QuietLook.Thing(p.Kind), paper, Flat(p.At), p.Turn);
            Put("Floor", Keep(QuietLook.Box(Hall.Wide * 2f, 0.1f, Hall.Deep * 2f, 0.55f)), Keep(QuietLook.Print(false, 2.3f, QuietLook.Paper * 0.62f, 0.03f, 0.5f)), new Vector3(0f, -0.05f, 0f));
            var edge = Keep(QuietLook.Box(0.09f, 0.012f, Hall.Deep * 2f, 1f)); var edges = Keep(QuietLook.Print(false, 2.3f, QuietLook.Paper * 0.7f, 0.75f, 0.2f));
            var side = Keep(QuietLook.Box(0.2f, 5.4f, Hall.Deep * 2f, 0.5f)); var end = Keep(QuietLook.Box(Hall.Wide * 2f, 5.4f, 0.2f, 0.5f)); var plaster = Keep(QuietLook.Print(false, 2.6f, QuietLook.Paper * 0.75f, 0.05f, 0.4f));
            var door = Keep(QuietLook.Box(1.5f, 2.7f, 0.1f, 0.9f));
            for (int s = -1; s <= 1; s += 2)
            {
                Put("Carpet", edge, edges, new Vector3(s * 1.9f, 0.004f, 0f));
                Put("Wall", side, plaster, new Vector3(s * (Hall.Wide + 0.1f), 2.7f, 0f));
                Put("Wall", end, plaster, new Vector3(0f, 2.7f, s * (Hall.Deep + 0.1f)));
            }
            for (int i = 0; i < 2; i++) Put("Door", door, Keep(QuietLook.Print(true, 1.2f, Color.Lerp(QuietLook.Own[i], Color.white, 0.4f), 0.1f, 0.3f)), new Vector3(Hall.Doors[i].x, 1.35f, Hall.Deep - 0.04f));

            for (int i = 0; i < 2; i++) bodies[i] = new QuietBody(world, "Player " + (i + 1), QuietLook.Kid, QuietLook.Print(true, 0.95f, QuietLook.Own[i], 0.16f, 0.4f, who < 0 ? 0.06f : i == who ? 0.10f : 0.012f, "QuietBody"), i);
            bodies[2] = new QuietBody(world, "Librarian", QuietLook.Librarian, QuietLook.Print(true, 1.1f, QuietLook.Her, 0.14f, 0.94f, 0.03f, "QuietBody"), 2);
            bodies[2].Thing.transform.localScale = Vector3.one * 1.08f;

            var gold = Keep(QuietLook.Print(true, 0.5f, QuietLook.Gold, 0.6f, 0.2f, 0.55f));
            for (int i = 0; i < books.Length; i++) { books[i] = Put("Book", QuietLook.Thing("book"), Keep(QuietLook.Print(true, 0.5f, QuietLook.Own[Match.Owner(i)], 0.35f, 0.2f)), Vector3.zero); bookPaint[i] = books[i].GetComponent<MeshRenderer>(); }
            for (int i = 0; i < throws.Length; i++) { throws[i] = Put("Thrown", QuietLook.Thing("bell"), gold, Vector3.zero); throws[i].localScale = Vector3.one * 1.25f; throws[i].gameObject.SetActive(false); }
            for (int i = 0; i < loose.Length; i++) { loose[i] = Put("Loose", QuietLook.Thing("bell"), gold, Flat(Hall.Spots[i])); loose[i].localScale = Vector3.one * 1.5f; }

            var ink = Keep(QuietLook.Paint("QuietInk"));
            ink.SetTexture("_Words", Resources.Load<Texture2D>("QuietPlease/Words"));
            var board = Keep(Sheet(1.1f, 0.36f));
            foreach (var c in Hall.Creaks) Ink(Put("Board", board, ink, Flat(c) + Vector3.up * 0.012f, 180f).GetComponent<MeshRenderer>(), QuietLook.Gold, 1f, (int)Snd.Creak, 1, true);
            for (int i = 0; i < radii.Length; i++) ringMesh[i] = Keep(Hoop(radii[i], Broad(radii[i])));
            for (int i = 0; i < Rings; i++) { ringAt[i] = Put("Ring", ringMesh[0], ink, Vector3.zero); ringPaint[i] = ringAt[i].GetComponent<MeshRenderer>(); }
            mark = Put("Mark", ringMesh[0], ink, Vector3.zero); markPaint = mark.GetComponent<MeshRenderer>();
            arcMesh = Keep(new Mesh { name = "Arc", hideFlags = HideFlags.DontSave });
            arcMesh.MarkDynamic();
            var t = new int[arcAt.Length / 4 * 6];
            for (int i = 0; i < arcAt.Length / 4; i++) { t[i * 6] = i * 4; t[i * 6 + 1] = i * 4 + 1; t[i * 6 + 2] = i * 4 + 2; t[i * 6 + 3] = i * 4 + 2; t[i * 6 + 4] = i * 4 + 1; t[i * 6 + 5] = i * 4 + 3; }
            arcMesh.SetVertices(arcAt); arcMesh.SetUVs(0, new Vector4[arcAt.Length]); arcMesh.SetTriangles(t, 0);
            arc = Put("Arc", arcMesh, ink, Vector3.zero);
            if (who >= 0) Ink(arc.GetComponent<MeshRenderer>(), QuietLook.Own[who], 0.8f, QuietLook.White, 1);

            walls = new Texture2D(Round, 2, TextureFormat.RGBAFloat, false, true) { name = "Walls", hideFlags = HideFlags.DontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Reset(g);
        }

        public void Destroy()
        {
            foreach (var b in bodies) b.Destroy();
            foreach (var m in made) Object.Destroy(m);
            foreach (var p in paints) Object.Destroy(p);
            Object.Destroy(walls);
        }

        // ---------------------------------------------------------------- small things

        static Vector3 Flat(Vector2 p) => new Vector3(p.x, 0f, p.y);
        Mesh Keep(Mesh m) { made.Add(m); return m; }
        Material Keep(Material m) { paints.Add(m); return m; }

        Transform Put(string name, Mesh mesh, Material paint, Vector3 at, float turn = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; // QuietLit has shadows of its own
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go.transform;
        }

        void Ink(MeshRenderer r, Color c, float much, int word, int times, bool needsLight = false)
        {
            Vector4 ink = c.linear;
            ink.w = much;
            block.Clear();
            block.SetVector(inkId, ink); block.SetVector(wordId, new Vector4(word, times, needsLight ? 1f : 0f, 0f));
            r.SetPropertyBlock(block);
        }

        static Mesh Flat(string name, Vector3[] at, Vector4[] uv, int[] t)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            m.SetVertices(at); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh Sheet(float w, float d) => Flat("Sheet", new[] { new Vector3(-w, 0f, -d) * 0.5f, new Vector3(-w, 0f, d) * 0.5f, new Vector3(w, 0f, -d) * 0.5f, new Vector3(w, 0f, d) * 0.5f },
            new[] { new Vector4(0f, 0f, 0f, 0f), new Vector4(0f, 1f, 0f, 0f), new Vector4(1f, 0f, 0f, 0f), new Vector4(1f, 1f, 0f, 0f) }, new[] { 0, 1, 2, 2, 1, 3 });

        /// <summary>How high the letters of a ring are.</summary>
        static float Broad(float radius) => (0.24f + radius * 0.05f) * 1.9f;

        /// <summary>A flat ring that words go round on, to be read from outside it.</summary>
        static Mesh Hoop(float radius, float broad)
        {
            const int n = 72;
            var at = new Vector3[n * 2 + 2]; var uv = new Vector4[n * 2 + 2]; var t = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float a = i * 2f * Mathf.PI / n;
                for (int k = 0; k < 2; k++) { float r = radius + (k - 0.5f) * broad; at[i * 2 + k] = new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r); uv[i * 2 + k] = new Vector4(-i / (float)n, 1 - k, 0f, 0f); }
                if (i == n) break;
                t[i * 6] = i * 2; t[i * 6 + 1] = i * 2 + 1; t[i * 6 + 2] = i * 2 + 2; t[i * 6 + 3] = i * 2 + 2; t[i * 6 + 4] = i * 2 + 1; t[i * 6 + 5] = i * 2 + 3;
            }
            return Flat("Hoop", at, uv, t);
        }

        // ---------------------------------------------------------------- flow

        public void Reset(Match g)
        {
            Before(g);
            for (int i = 0; i < 3; i++) { slip[i].Fade(0f); }
            for (int i = 0; i < Rings; i++) { rings[i].Strong = 0f; ringAt[i].gameObject.SetActive(false); }
            for (int i = 0; i < Waves; i++) waves[i] = new Wave { Age = 99f };
            for (int i = 0; i < 2; i++) { lamps[i] = new Lamp { Age = 99f }; Walls(i); }
            for (int i = 0; i < lit.Length; i++) lit[i] = 99f;
            ticked = hummed = 99f; dawn = shake = 0f; strikes = 0;
            if (who < 0) Yaw = 180f;
            cut = true;
        }

        static Vector3 Where(Match g, int i) => Flat(i < 2 ? g.P[i].At : g.Her.At);
        static float Turn(Match g, int i) => i < 2 ? g.P[i].Turn : g.Her.Turn;
        static Vector3 Between(Vector3 a, Vector3 b, float t) => (b - a).sqrMagnitude > 1f ? b : Vector3.Lerp(a, b, t); // put at the door: no way in between

        /// <summary>The next step is about to be taken: this is where they come from.</summary>
        public void Before(Match g) { for (int i = 0; i < 3; i++) { was[i] = Where(g, i); turned[i] = Turn(g, i); } }

        void IPicture<Match>.Mark(Match a, Match b, float t) { for (int i = 0; i < 3; i++) slip[i].Mark(Between(Where(a, i), Where(b, i), t)); }
        void IPicture<Match>.Settle(Match a, Match b, float t) { for (int i = 0; i < 3; i++) slip[i].Settle(Between(Where(a, i), Where(b, i), t), 2.5f); }
        void IPicture<Match>.Fade(float left) { for (int i = 0; i < 3; i++) slip[i].Fade(left); }

        // ---------------------------------------------------------------- what can be heard

        public void Happen(Match g, in Quiet.Sim.Event e)
        {
            if (e.Kind == Ev.Noise) Hear(g, e);
            if (e.Kind == Ev.Shush && e.Who == who) shake = 1f;
            if (e.Kind == Ev.Over && e.N == 1) { strikes = 3; strike = 0f; }
            else if (e.Kind == Ev.Over && e.Who >= 0) { Spread(e.At, 40f, 1.6f, QuietLook.Own[e.Who]); Light(new Vector3(e.At.x, 2.4f, e.At.y), 60f, Color.Lerp(QuietLook.Own[e.Who], Color.white, 0.3f)); }
        }

        void Hear(Match g, in Quiet.Sim.Event e)
        {
            var s = e.What;
            bool thrown = Sounds.Thrown(s), hers = Sounds.Hers(s), book = s == Snd.Here, clock = s == Snd.Tick || s == Snd.Tock, breath = Sounds.Lungs(s), feet = Sounds.Feet(s);
            if (book) { if (who >= 0 && e.Who != who) return; lit[e.N] = 0f; }
            bool own = e.Who >= 0 && !thrown;
            var ink = own && s != Snd.Creak ? QuietLook.Own[e.Who] : hers ? QuietLook.Her : thrown || s == Snd.Creak ? QuietLook.Gold : QuietLook.Paper;
            float strong = breath || clock ? 0.35f : hers && s != Snd.Shh ? 0.5f : 1f;
            if (!breath || who < 0 || (e.At - g.P[who].At).sqrMagnitude < 25f) Words((int)s, e.At, e.Loud, ink, strong, feet || breath ? 2.6f : thrown ? 1.3f : 1.8f, e.Loud * (thrown ? 0.55f : 0.5f));
            Spread(e.At, e.Loud * 1.15f, strong * (feet ? 0.55f : 1.5f) * (book ? 0.7f : 1f), own ? QuietLook.Own[e.Who] : QuietLook.Warm);
            if (clock) ticked = 0f;
            if (hers) hummed = 0f;
            if (e.Loud > 4f && !hers && !clock) Light(new Vector3(e.At.x, thrown ? 1.15f : 1.5f, e.At.y), e.Loud * (feet ? 1.5f : 3.6f), own ? Color.Lerp(QuietLook.Own[e.Who], Color.white, 0.65f) : QuietLook.Warm);
        }

        /// <summary>A word, in rings on the floor as far as it can be heard.</summary>
        void Words(int word, Vector2 at, float loud, Color ink, float strong, float fade, float far)
        {
            for (int i = 0; i < radii.Length; i++)
            {
                float r = radii[i];
                if (r > far && i > 0) break;
                int n = nextRing++ % Rings;
                rings[n] = new Ring { Radius = r, Ink = ink, Strong = strong * Mathf.Max(0f, 1f - r / (loud * 0.8f + 1.5f)), Fade = fade, Word = word, Times = Mathf.Max(2, Mathf.RoundToInt(2f * Mathf.PI * r / (Broad(r) * QuietLook.Wide(word)))) };
                ringAt[n].GetComponent<MeshFilter>().sharedMesh = ringMesh[i];
                ringAt[n].localPosition = Flat(at) + Vector3.up * 0.03f;
                ringAt[n].localRotation = Quaternion.Euler(0f, Yaw + 11f, 0f);
                ringAt[n].gameObject.SetActive(true);
                Ink(ringPaint[n], ink, 0f, word, rings[n].Times);
            }
        }

        void Spread(Vector2 at, float far, float strong, Color ink) => waves[nextWave++ % Waves] = new Wave { At = at, Far = far, Strong = strong, Ink = ink.linear };

        /// <summary>Two sounds at a time throw real light. A third takes the place of the weaker one.</summary>
        void Light(Vector3 at, float power, Color ink)
        {
            int n = -1;
            for (int i = 0; i < 2; i++) if (lamps[i].Age < 2f && (lamps[i].At - at).sqrMagnitude < 0.8f) n = i;
            if (n < 0) n = Left(lamps[0]) <= Left(lamps[1]) ? 0 : 1;
            lamps[n] = new Lamp { At = at, Power = power, Ink = ink.linear };
            Walls(n);
        }
        static float Left(in Lamp l) => l.Power * Mathf.Exp(-l.Age * 1.15f);

        /// <summary>All the way round a lamp: how far away the nearest tall thing is, and the nearest low one, and how tall they are.</summary>
        void Walls(int n)
        {
            Vector3 at = lamps[n].At;
            for (int i = 0; i < Round; i++)
            {
                float a = ((i + 0.5f) / Round - 0.5f) * 2f * Mathf.PI, dx = Mathf.Sin(a), dz = Mathf.Cos(a);
                float tall = 99f, high = 0f, low = 99f, rise = 0f;
                if (Mathf.Abs(dx) < 1e-5f) dx = 1e-5f;
                if (Mathf.Abs(dz) < 1e-5f) dz = 1e-5f;
                foreach (var b in Hall.Blocks)
                {
                    if (b.Tall < 1f) continue; // light goes under tables and chairs
                    float x0 = (b.X0 - at.x) / dx, x1 = (b.X1 - at.x) / dx, z0 = (b.Y0 - at.z) / dz, z1 = (b.Y1 - at.z) / dz;
                    float near = Mathf.Max(Mathf.Min(x0, x1), Mathf.Min(z0, z1)), far = Mathf.Min(Mathf.Max(x0, x1), Mathf.Max(z0, z1));
                    if (near > far || near < 0f) continue;
                    if (b.Tall > 2f) { if (near < tall) { tall = near; high = b.Tall; } } else if (near < low) { low = near; rise = b.Tall; }
                }
                int k = (n * Round + i) * 4;
                wall[k] = tall; wall[k + 1] = high; wall[k + 2] = low; wall[k + 3] = rise;
            }
            walls.SetPixelData(wall, 0); walls.Apply(false);
        }

        // ---------------------------------------------------------------- a picture

        /// <param name="hands">Of whoever plays here, or null.</param>
        /// <param name="blend">How far it is from the step before to the latest, 0 to 1.</param>
        /// <param name="ready">It has begun, or is about to.</param>
        public void Draw(Match g, Hands hands, float blend, bool ready, float dt)
        {
            now += dt;
            for (int i = 0; i < 3; i++) { At[i] = Between(was[i], Where(g, i), blend) + slip[i].By; turn[i] = Mathf.LerpAngle(turned[i], Turn(g, i), blend); }
            if (strikes > 0 && (strike -= dt) <= 0f) { strikes--; strike = 1.1f; ticked = 0f; Words(QuietLook.Dong, Hall.Clock, 20f, QuietLook.Paper, 1f, 0.9f, 9f); Spread(Hall.Clock, 26f, 2f, QuietLook.Warm); Light(new Vector3(Hall.Clock.x, 2.2f, Hall.Clock.y + 0.9f), 40f, QuietLook.Warm); }
            People(g, dt);
            Things(g, dt);
            Aim(g, hands);
            Follow(g, hands, ready, dt);
            Light(g, dt);
            cut = false;
        }

        static readonly int[] gaits = { 13, 1, 7 }; // the first of six steps each: sneaking, walking, running
        const int Stand = 0, Hush = 19, AimPose = 20, TakePose = 21, HerWalk = 0, HerShush = 1, HerGrab = 2;

        void People(Match g, float dt)
        {
            float soft = cut ? 1f : 1f - Mathf.Exp(-dt * 16f);
            for (int i = 0; i < 2; i++)
            {
                var p = g.P[i];
                var t = bodies[i].Thing.transform;
                t.localPosition = At[i]; t.localRotation = Quaternion.Euler(0f, turn[i], 0f);
                if (p.Speed > 0f && !p.Aiming)
                {
                    float f = Mathf.Repeat(p.Stride, 1f) * 6f;
                    int a = (int)f % 6, first = gaits[p.Gait];
                    bodies[i].Pose(first + a, first + (a + 1) % 6, f - (int)f, soft);
                }
                else
                {
                    int pose = p.Out > 0f || p.Holding ? Hush : p.Aiming ? AimPose : p.Doing != Doing.Nothing ? TakePose : p.Held.Sneak ? gaits[0] : Stand;
                    bodies[i].Pose(pose, pose, 0f, soft);
                }
            }
            var h = g.Her;
            soft = cut ? 1f : 1f - Mathf.Exp(-dt * 7f);
            if (h.Reach > 0.05f) bodies[2].Pose(h.Ear > 0.5f ? HerShush : HerWalk, HerGrab, h.Reach, soft); else bodies[2].Pose(HerWalk, HerShush, h.Ear, soft);
            var her = bodies[2].Thing.transform;
            float sway = h.Glide * 2.6f;
            her.localPosition = At[2] + Vector3.up * (Mathf.Abs(Mathf.Sin(sway)) * 0.035f);
            her.localRotation = Quaternion.Euler(Mathf.Cos(sway) * 0.7f + h.Reach * 4f, turn[2], Mathf.Sin(sway) * 1.3f);
            for (int i = 0; i < 3; i++) { bodies[i].Rods(rodA, rodB, i * QuietModel.Rods); around[i] = new Vector4(At[i].x, At[i].z, i == 2 ? 1.9f : 0.95f, 1f); }
        }

        void Things(Match g, float dt)
        {
            for (int i = 0; i < books.Length; i++)
            {
                var b = g.Books[i];
                lit[i] += dt;
                if (books[i].gameObject.activeSelf != b.There) books[i].gameObject.SetActive(b.There);
                if (!b.There) continue;
                var place = Hall.Places[b.Place];
                var front = Flat(Hall.Way(place.Turn));
                books[i].localPosition = Flat(place.At) + front * 0.27f + Vector3.up * 1.32f;
                books[i].localRotation = Quaternion.Euler(90f, place.Turn, 0f);
                float glow = 0f;
                if (who < 0 || Match.Owner(i) == who) glow = 0.9f * Mathf.Exp(-lit[i] * 0.9f) + 0.5f * Mathf.Max(0f, 1f - (Flat(place.Stand) - At[Match.Owner(i)]).magnitude / 3.5f);
                block.Clear();
                block.SetVector(lookId, new Vector4(2f, 0.35f, 0.2f, glow));
                bookPaint[i].SetPropertyBlock(block);
            }
            for (int i = 0; i < throws.Length; i++)
            {
                var f = g.Thrown[i];
                var t = throws[i];
                if (t.gameObject.activeSelf != (f.Thing != Thing.None)) t.gameObject.SetActive(f.Thing != Thing.None);
                if (f.Thing == Thing.None) continue;
                t.GetComponent<MeshFilter>().sharedMesh = QuietLook.Thing(Name(f.Thing));
                float way = Mathf.Clamp01(f.Age / f.Time), turn = Hall.Turn(f.At - f.From), shakes = f.Down && f.Rang < 0.25f ? Mathf.Sin(now * 70f) : 0f;
                t.localPosition = Vector3.Lerp(Flat(f.From), Flat(f.At), way) + Vector3.up * (High(f.From, f.At, f.Thing, way) + Mathf.Abs(shakes) * 0.04f);
                t.localRotation = f.Thing == Thing.Plane ? Quaternion.Euler(way < 1f ? Mathf.Cos(way * Mathf.PI) * -28f : 0f, turn, 0f) : way < 1f ? Quaternion.Euler(f.Age * 515f, turn, 0f) : Quaternion.Euler(f.Thing == Thing.Bell ? 69f : 0f, turn, shakes * 10f);
            }
            for (int i = 0; i < loose.Length; i++)
            {
                bool there = g.Loose[i] != Thing.None;
                if (loose[i].gameObject.activeSelf != there) loose[i].gameObject.SetActive(there);
                if (!there) continue;
                loose[i].GetComponent<MeshFilter>().sharedMesh = QuietLook.Thing(Name(g.Loose[i]));
                loose[i].localPosition = Flat(Hall.Spots[i]) + Vector3.up * (0.32f + Mathf.Sin(now * 2f + i) * 0.05f);
                loose[i].localRotation = Quaternion.Euler(0f, now * 75f, 0f);
            }
        }

        static string Name(Thing t) => t == Thing.Bell ? "bell" : t == Thing.Alarm ? "alarm" : t == Thing.Stapler ? "stapler" : "plane";
        /// <summary>How high something is on its way through the air.</summary>
        static float High(Vector2 from, Vector2 to, Thing t, float way) => Mathf.Lerp(1.4f, 0.1f, way) + Mathf.Sin(way * Mathf.PI) * (t == Thing.Plane ? 2f : 1.7f + (to - from).magnitude * 0.12f);

        /// <summary>Where it will land, and the way there in dashes.</summary>
        void Aim(Match g, Hands hands)
        {
            bool on = hands != null && who >= 0 && g.P[who].Aiming && !g.Over;
            if (mark.gameObject.activeSelf != on) { mark.gameObject.SetActive(on); arc.gameObject.SetActive(on); }
            if (!on) return;
            var p = g.P[who];
            Vector2 from = new Vector2(At[who].x, At[who].z), to = p.Mark;
            mark.localPosition = Flat(to) + Vector3.up * 0.035f; mark.localRotation = Quaternion.Euler(0f, now * 40f, 0f);
            Ink(markPaint, QuietLook.Own[who], 0.95f, (int)Snd.Here, 4);
            var eye = Camera.transform.localPosition;
            int n = arcAt.Length / 4;
            for (int i = 0; i < n; i++)
            {
                Vector3 Point(float way) => Flat(Vector2.Lerp(from, to, way)) + Vector3.up * High(from, to, p.Ready, way);
                Vector3 a = Point((i + 0.15f) / n), b = Point((i + 0.7f) / n), broad = Vector3.Cross(b - a, a - eye).normalized * 0.018f;
                arcAt[i * 4] = a - broad; arcAt[i * 4 + 1] = a + broad; arcAt[i * 4 + 2] = b - broad; arcAt[i * 4 + 3] = b + broad;
            }
            arcMesh.SetVertices(arcAt);
            arcMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
        }

        void Light(Match g, float dt)
        {
            for (int i = 0; i < Rings; i++)
            {
                if (rings[i].Strong <= 0f) continue;
                ref var r = ref rings[i];
                r.Age += dt;
                float a = r.Age - r.Radius / Fast, much = a < 0f ? 0f : Mathf.Min(1f, a * 14f) * Mathf.Exp(-a * r.Fade) * r.Strong * 1.25f;
                if (a > 0.1f && much < 0.012f) { r.Strong = 0f; ringAt[i].gameObject.SetActive(false); continue; }
                Ink(ringPaint[i], r.Ink, much, r.Word, r.Times);
            }
            for (int i = 0; i < Waves; i++)
            {
                ref var w = ref waves[i];
                w.Age += dt;
                float far = w.Age * Fast;
                waveAt[i] = new Vector4(w.At.x, w.At.y, far, w.Far);
                waveInk[i] = new Vector4(w.Ink.r, w.Ink.g, w.Ink.b, far > w.Far + 5f ? 0f : w.Strong);
            }
            for (int i = 0; i < 2; i++) { lamps[i].Age += dt; Set(i, lamps[i].At, 14f, lamps[i].Ink, lamps[i].Power * Mathf.Min(1f, lamps[i].Age * 20f + 0.2f) * Mathf.Exp(-lamps[i].Age * 1.15f), 1.35f); }
            ticked += dt; hummed += dt;
            int me = Mathf.Max(0, who);
            float yaw = Yaw * Mathf.Deg2Rad;
            Set(2, At[me] + new Vector3(-Mathf.Sin(yaw) * 0.9f, 2.3f, -Mathf.Cos(yaw) * 0.9f), 7.5f, cool, 5f + 4f * g.P[me].Breath, 1.6f);
            bool wild = g.Her.Mood == Mood.Lunge || g.Her.Mood == Mood.Shush;
            float her = turn[2] * Mathf.Deg2Rad;
            Set(3, At[2] + new Vector3(Mathf.Sin(her) * 1.5f, 2.1f, Mathf.Cos(her) * 1.5f), 6.5f, QuietLook.Her.linear, (wild ? 16f : 7f) * Mathf.Exp(-hummed * 1.1f) + 1.6f, 1.5f);
            Set(4, new Vector3(Hall.Clock.x, 2.3f, Hall.Clock.y + 0.9f), 9f, QuietLook.Warm.linear, 11f * Mathf.Exp(-ticked * 1.3f) + 1.2f, 1.4f);
            dawn = Mathf.MoveTowards(dawn, g.Over ? 1f : 0f, dt * 0.45f); // whoever wins puts the light on
            float day = 1f + 9f * dawn * dawn;
            Shader.SetGlobalVector("_QuietSky", new Vector4(0.099f * day, 0.110f * day, 0.160f * day, 0.3f));
            Shader.SetGlobalVectorArray("_QuietWave", waveAt); Shader.SetGlobalVectorArray("_QuietWaveInk", waveInk);
            Shader.SetGlobalVectorArray("_QuietLamp", lampAt); Shader.SetGlobalVectorArray("_QuietLampInk", lampInk);
            Shader.SetGlobalVectorArray("_QuietRodA", rodA); Shader.SetGlobalVectorArray("_QuietRodB", rodB); Shader.SetGlobalVectorArray("_QuietBody", around);
            Shader.SetGlobalTexture("_QuietWalls", walls);
        }
        static readonly Color cool = new Color(0.81f, 0.89f, 1f).linear;

        void Set(int i, Vector3 at, float reach, Color ink, float power, float falls)
        {
            lampAt[i] = new Vector4(at.x, at.y, at.z, reach);
            lampInk[i] = new Vector4(ink.r * power, ink.g * power, ink.b * power, falls);
        }

        // ---------------------------------------------------------------- the camera

        /// <summary>So far back from `look` and so steeply, is there nothing in between?</summary>
        bool Open(float yaw, float far, float down)
        {
            float a = yaw * Mathf.Deg2Rad, b = down * Mathf.Deg2Rad;
            var off = new Vector3(-Mathf.Sin(a) * Mathf.Cos(b) * far, far * Mathf.Sin(b) + 0.35f, -Mathf.Cos(a) * Mathf.Cos(b) * far);
            for (int k = 1; k <= 16; k++)
            {
                var p = look + off * (k / 16f);
                if (Mathf.Abs(p.x) > Hall.Wide - 0.2f || Mathf.Abs(p.z) > Hall.Deep - 0.2f) return false;
                foreach (var r in Hall.Blocks) if (r.Tall > 1.4f && p.y < r.Tall + 0.1f && p.x > r.X0 - 0.12f && p.x < r.X1 + 0.12f && p.z > r.Y0 - 0.12f && p.z < r.Y1 + 0.12f) return false;
            }
            return true;
        }

        static readonly Vector2[] tries = { new Vector2(4.3f, 0f), new Vector2(3.9f, 7f), new Vector2(3.5f, 14f), new Vector2(3.1f, 23f), new Vector2(2.6f, 32f), new Vector2(2.1f, 40f), new Vector2(1.6f, 46f), new Vector2(1.1f, 46f) };

        /// <summary>Behind them and over the shelves. It comes closer and higher when something is in between.</summary>
        void Follow(Match g, Hands hands, bool ready, float dt)
        {
            int me = Mathf.Max(0, who);
            var p = g.P[me];
            float pitch = 17f;
            if (ready && hands != null) { Yaw = hands.Yaw; pitch = hands.Pitch; }
            else if (!ready) Yaw = Mathf.Repeat(Yaw + dt * 4f, 360f);
            else if (p.Speed > 0f) Yaw = cut ? p.Yaw : Mathf.LerpAngle(Yaw, p.Yaw, 1f - Mathf.Exp(-3f * dt));
            bool low = p.Out > 0f || p.Gait == 0 && (p.Held.Sneak || p.Speed > 0f);
            var to = At[me] + Vector3.up * (low ? 1.15f : 1.4f);
            look = cut || (look - to).sqrMagnitude > 9f ? to : Vector3.Lerp(look, to, 1f - Mathf.Exp(-12f * dt));
            float far = 1f, down = 63f;
            foreach (var t in tries) if (Open(Yaw, t.x, Mathf.Min(77f, pitch + t.y))) { far = t.x; down = Mathf.Min(77f, pitch + t.y); break; }
            float k = cut ? 1f : 1f - Mathf.Exp(-dt * (far < back ? 11f : 3f));
            back += (far - back) * k; tilt += (down - tilt) * k;
            float a = Yaw * Mathf.Deg2Rad, b = tilt * Mathf.Deg2Rad;
            Vector3 ahead = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), eye = look - ahead * (back * Mathf.Cos(b)) + Vector3.up * (back * Mathf.Sin(b) + 0.35f);
            eye.x = Mathf.Clamp(eye.x, 0.15f - Hall.Wide, Hall.Wide - 0.15f); eye.z = Mathf.Clamp(eye.z, 0.15f - Hall.Deep, Hall.Deep - 0.15f);
            shake = Mathf.Max(0f, shake - dt * 1.6f);
            float trembles = shake * shake * 0.09f + (g.Her.Mood == Mood.Lunge && ready ? 0.012f : 0f);
            var at = look + ahead * 2.2f + new Vector3(Mathf.Sin(now * 31f) * trembles, 0.25f, Mathf.Cos(now * 37f) * trembles);
            var c = Camera.transform;
            c.localPosition = eye; c.localRotation = Quaternion.LookRotation(at - eye);
        }
    }
}
