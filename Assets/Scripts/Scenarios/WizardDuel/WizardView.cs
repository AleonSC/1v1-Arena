using System.Collections.Generic;
using Saber;
using UnityEngine;

namespace Wizardry
{
    /// <summary>
    /// The duel as seen and heard: the hall, the two wizards, their spells and the light of them, and a camera behind each
    /// player's shoulder. Tick follows the rules 60 times a second; Draw runs for every picture.
    /// </summary>
    public class View
    {
        /// <summary>The colour of every spell. Sparks and barriers take their owner's.</summary>
        static readonly Color Flame = new Color(1f, 0.42f, 0.11f), Frost = new Color(0.20f, 0.62f, 1f), Bolt = new Color(0.42f, 0.44f, 1f),
            Lift = new Color(0.3f, 1f, 0.56f), Dark = new Color(0.72f, 0.26f, 1f), Step = new Color(0.46f, 0.36f, 1f);
        static readonly Color[] Own = { new Color(1f, 0.52f, 0.16f), new Color(0.24f, 0.62f, 1f) };
        static readonly Color Ice = new Color(0.45f, 0.78f, 1f), Ash = new Color(0.05f, 0.045f, 0.045f), Steam = new Color(0.42f, 0.46f, 0.52f);

        public static Color ColorOf(Spell s, int owner)
        {
            switch (s)
            {
                case Spell.Fireball: return Flame;
                case Spell.Freeze: return Frost;
                case Spell.Lightning: return Bolt;
                case Spell.Levitation: return Lift;
                case Spell.Vortex: return Dark;
                case Spell.Blink: return Step;
                default: return Own[owner];
            }
        }

        // ---------------------------------------------------------------- what there is

        /// <summary>Something small that flies about and goes out.</summary>
        struct Mote
        {
            public Look Look;
            public bool Streak;
            public Vector3 At, Way;
            public Color Color;
            public float Age, Life, Size, Grow, Drag, Fall, Light, Seed, Turn;
        }
        /// <summary>Things that spread and fade: 0 flare, 1 ring on the floor, 2 hoop, 3 magic circle, 4 magic circle on the floor.</summary>
        struct Wave { public int Kind, Whose; public Vector3 At, Way; public Color Color; public float Age, Life, Size, Light; }
        struct Flash { public Vector3 At; public Color Color; public float Age, Life, Power, Size; }
        /// <summary>A thread of light that hangs in the air for a moment.</summary>
        struct Thread { public Vector3 A, B; public Color Color; public float Age, Life, Wide, Wind, Seed; }
        struct Strike { public Vector3 A, B; public Color Color; public float Age, Life, Wide; public int Seed; }

        /// <summary>A model made of magic, with numbers of its own.</summary>
        class Piece
        {
            public readonly Transform At;
            public readonly GameObject Go;
            readonly Material mat;
            public Piece(Transform parent, Transform model, int kind, Color c, bool solid = false)
            {
                Go = new GameObject(model.name);
                At = Go.transform;
                At.SetParent(parent, false);
                var copy = Object.Instantiate(model.gameObject, At, false);
                copy.transform.SetPositionAndRotation(At.position, model.rotation);
                mat = new Material(Resources.Load<Shader>("WizardMagic"));
                mat.SetFloat("_Kind", kind);
                mat.SetFloat("_Cull", kind == 1 || solid ? 2f : 0f);
                mat.SetFloat("_Depth", solid ? 1f : 0f);
                mat.SetColor("_Color", c);
                if (solid) mat.renderQueue = 2900;
                foreach (var r in copy.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
                Go.SetActive(false);
            }
            public void Show(bool on) { if (Go.activeSelf != on) Go.SetActive(on); }
            public void State(float age, float left, float extra = 0f, float tag = 0f) => mat.SetVector("_State", new Vector4(age, left, extra, tag));
            /// <summary>For barriers, which are drawn on by where on them something is.</summary>
            public void Stand(Vector3 at, float yaw) => mat.SetVector("_Stand", new Vector4(at.x, at.y, at.z, yaw * Mathf.Deg2Rad));
            public void Struck(Vector3 at, float ago) => mat.SetVector("_Struck", new Vector4(at.x, at.y, at.z, ago));
        }

        class Shard { public Piece Piece; public Vector3 Way, Spin; public float Age, Life, Size; }

        readonly Transform root;
        readonly Transform[] floats, wicks;
        readonly Vector3[] floatAt, wickAt;
        readonly bool[] adrift;
        public readonly Caster[] C = new Caster[2];
        readonly Camera[] cams = new Camera[2];
        readonly PostFx[] posts = new PostFx[2];
        readonly SpellGlow[] glows = new SpellGlow[2];
        readonly Piece[] wards = new Piece[2], ices = new Piece[2], circles = new Piece[2], holes = new Piece[2];
        readonly Piece[,] discs = new Piece[2, 2];
        readonly Piece[] lances;
        readonly Transform[,] rocks = new Transform[2, 5];
        readonly Shard[] shards = new Shard[26];
        readonly AudioSource drone;

        readonly Mote[] motes = new Mote[900];
        readonly Wave[] waves = new Wave[40];
        readonly Flash[] flashes = new Flash[10];
        readonly Strike[] strikes = new Strike[16];
        readonly Thread[] threads = new Thread[16];
        int nextMote, nextWave, nextShard, nextStrike, nextThread;

        // Where every missile has been, the latest first.
        const int Past = 20;
        readonly Vector3[,] past = new Vector3[16, Past];
        readonly int[] pastLong = new int[16];
        readonly Vector3[] way = new Vector3[40];

        // What the brass circle in the floor glows in.
        Color inlay = new Color(0.45f, 0.55f, 1f);
        float inlayLight, inlayWave = 9f;

        // What is still to be seen of things that are gone by the rules.
        readonly Ward[] lastWard = new Ward[2];
        readonly Hole[] lastHole = new Hole[2];
        readonly Rune[] lastRune = new Rune[2];
        readonly float[] wardGone = { 9f, 9f }, runeGone = { 9f, 9f }, holeGone = { 9f, 9f }, runeLit = new float[2], iced = new float[2], cold = new float[2], struck = { 9f, 9f };
        readonly Vector3[] struckAt = new Vector3[2];
        // What the gold on their robes glows in.
        readonly float[] glow = new float[2];
        readonly Color[] glowIn = { Own[0], Own[1] };
        readonly bool[] wardBroke = new bool[2];

        // Cameras.
        readonly float[] pull = new float[2], kick = new float[2], lens = new float[2];
        readonly Vector3[] feet = new Vector3[2];
        float over;

        /// <summary>For the HUD of each player: the last time they hit something, and how (1 a real hit, 2 the last one).</summary>
        public readonly float[] Marked = { 9f, 9f }, Mark = new float[2];
        /// <summary>Seconds since they were hurt, and where from in degrees, clockwise from ahead.</summary>
        public readonly float[] Hurt = { 9f, 9f }, HurtFrom = new float[2];
        /// <summary>Words to show each of them, and for how long they have been up.</summary>
        public readonly string[] Call = new string[2];
        public readonly float[] Called = { 9f, 9f };
        public readonly float[,] Denied = new float[2, SpellBook.Count];

        public View(Transform parent)
        {
            root = new GameObject("Wizard view").transform;
            root.SetParent(parent, false);

            // The hall, with its light.
            var hall = Rig.Load(root, "WizardDuel/Hall", "WizardLit");
            var light = Resources.Load<Texture2D>("WizardDuel/HallLight");
            foreach (var r in hall.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    m.SetTexture("_LightMap", light);
                    var look = m.GetVector("_Look");
                    look.w = 1f;
                    m.SetVector("_Look", look);
                }
            var drifting = new List<Transform>();
            var wickList = new List<Transform>();
            foreach (var t in hall.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Float_")) drifting.Add(t);
                if (t.name.StartsWith("Flame_")) wickList.Add(t);
            }
            floats = drifting.ToArray(); wicks = wickList.ToArray();
            floatAt = new Vector3[floats.Length]; wickAt = new Vector3[wicks.Length]; adrift = new bool[wicks.Length];
            for (int i = 0; i < floats.Length; i++) floatAt[i] = floats[i].position;
            for (int i = 0; i < wicks.Length; i++) { wickAt[i] = wicks[i].position; adrift[i] = wicks[i].parent != null && wicks[i].parent.name.StartsWith("Float_"); }
            SpellLight.Night(Resources.Load<Texture2D>("WizardDuel/HallAir"));

            // What spells are made of.
            var props = Rig.Load(root, "WizardDuel/Props", "WizardRobe");
            Transform Prop(string name) { foreach (var t in props.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t; throw new System.Exception("No " + name + " in Props"); }
            for (int p = 0; p < 2; p++)
            {
                C[p] = new Caster(root, p);
                wards[p] = new Piece(root, Prop("Ward"), 0, Color.Lerp(Own[p], new Color(1f, 0.85f, 0.5f), p == 0 ? 0.35f : 0f));
                ices[p] = new Piece(root, Prop("Frozen"), 1, Frost);
                circles[p] = new Piece(root, Plate(root), 2, Lift);
                holes[p] = new Piece(root, Prop("Ball"), 4, Dark, true);
                for (int k = 0; k < 2; k++) discs[p, k] = new Piece(root, Prop("Disc"), 3, Dark);
                for (int k = 0; k < 5; k++)
                {
                    var rock = rocks[p, k] = Object.Instantiate(Prop("Rock_" + k % 3).gameObject, root, false).transform;
                    rock.localScale *= 0.05f + 0.022f * (k * 0.618f % 1f) * 3f;
                    rock.gameObject.SetActive(false);
                }
            }
            lances = new Piece[16];
            for (int i = 0; i < lances.Length; i++) lances[i] = new Piece(root, Prop("Lance"), 1, Frost);
            for (int i = 0; i < shards.Length; i++) shards[i] = new Shard { Piece = new Piece(root, Prop("Shard"), 1, Frost) };
            props.SetActive(false);

            for (int p = 0; p < 2; p++)
            {
                var cam = cams[p] = Make.Cam(root, "Player " + (p + 1) + "'s eyes", new Color(0.006f, 0.008f, 0.014f));
                cam.nearClipPlane = 0.06f;
                cam.farClipPlane = 60f;
                cam.cullingMask = ~(1 << Make.PrivateLayer(1 - p));
                cam.gameObject.AddComponent<PlayerView>().Player = p;
                posts[p] = cam.GetComponent<PostFx>();
                posts[p].Set(0.66f, 0.80f, 0.4f, 1.12f, 0.16f);
                glows[p] = new SpellGlow(root, p);
            }
            drone = root.gameObject.AddComponent<AudioSource>();
            drone.clip = Sfx.Hum(); drone.loop = true; drone.playOnAwake = false; drone.spatialBlend = 0f; drone.volume = 0f;
        }

        /// <summary>Two metres of nothing on the floor, for the shader to draw a circle on.</summary>
        static Transform Plate(Transform parent)
        {
            var go = new GameObject("Circle");
            go.transform.SetParent(parent, false);
            var mesh = new Mesh
            {
                name = "Circle",
                vertices = new[] { new Vector3(-1f, 0f, -1f), new Vector3(-1f, 0f, 1f), new Vector3(1f, 0f, 1f), new Vector3(1f, 0f, -1f) },
                normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                uv = new[] { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) },
                colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
                hideFlags = HideFlags.DontSave,
            };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
            go.SetActive(false);
            return go.transform;
        }

        public void Destroy() { foreach (var g in glows) g.Destroy(); }

        /// <summary>Forget where everyone was: another round, or a jump in time.</summary>
        public void Reset()
        {
            for (int p = 0; p < 2; p++)
            {
                C[p].Fresh = true;
                wardGone[p] = runeGone[p] = holeGone[p] = struck[p] = Marked[p] = Hurt[p] = Called[p] = 9f;
                iced[p] = cold[p] = pull[p] = kick[p] = runeLit[p] = 0f;
                for (int s = 0; s < SpellBook.Count; s++) Denied[p, s] = 9f;
            }
            for (int i = 0; i < motes.Length; i++) motes[i].Life = 0f;
            for (int i = 0; i < waves.Length; i++) waves[i].Life = 0f;
            for (int i = 0; i < flashes.Length; i++) flashes[i].Life = 0f;
            for (int i = 0; i < strikes.Length; i++) strikes[i].Life = 0f;
            for (int i = 0; i < threads.Length; i++) threads[i].Life = 0f;
            for (int i = 0; i < pastLong.Length; i++) pastLong[i] = 0;
            inlayLight = 0f; inlayWave = 9f;
            foreach (var s in shards) { s.Life = 0f; s.Piece.Show(false); }
            over = 0f;
        }

        // ---------------------------------------------------------------- 60 times a second

        static Vector3 Floor(Vector2 p, float y = 0f) => new Vector3(p.x, y, p.y);
        static float R(float a, float b) => Random.Range(a, b);

        public void Tick(Sim sim)
        {
            for (int p = 0; p < 2; p++) C[p].Tick(sim);
            for (int i = 0; i < sim.Air.Length; i++) { Remember(i, sim.Air[i]); Trail(sim.Air[i]); }
            for (int p = 0; p < 2; p++)
            {
                var m = sim.P[p];
                if (sim.Wards[p].Up) { lastWard[p] = sim.Wards[p]; wardGone[p] = 0f; }
                if (sim.Runes[p].Up) { lastRune[p] = sim.Runes[p]; runeGone[p] = 0f; }
                if (sim.Holes[p].Up) { lastHole[p] = sim.Holes[p]; holeGone[p] = 0f; }
                if (m.Burning > 0 && sim.Tick % 2 == 0)
                {
                    var at = m.Feet + new Vector3(R(-0.25f, 0.25f), R(0.3f, 1.5f), R(-0.25f, 0.25f));
                    Put(new Mote { Look = Look.Fire, At = at, Way = Vector3.up * R(0.6f, 1.4f), Color = Flame, Life = R(0.3f, 0.55f), Size = R(0.10f, 0.2f), Grow = 0.6f, Light = 0.8f });
                }
                if (m.Casting >= 0) Charge(sim, p, m);
                // The winner's magic goes up like a fountain, and what was left in the loser leaves them.
                if (sim.Over && sim.Winner == p && !m.Down)
                {
                    float a = R(0f, 6.283f);
                    if (sim.Tick % 4 == 0) Put(new Mote { Look = Look.Sign, At = Floor(m.Pos + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * R(0.5f, 1.3f), 0.05f), Way = Vector3.up * R(0.7f, 1.5f), Color = Own[p], Life = R(1f, 1.9f), Size = R(0.06f, 0.11f), Light = 1f });
                    Spray(C[p].Tip, Vector3.up * 3.2f, 2, 1.6f, 1f, Own[p], 1.3f);
                }
                if (m.Down && sim.Tick % 3 == 0)
                    Put(new Mote { Look = Look.Soft, At = m.Feet + new Vector3(R(-0.7f, 0.7f), R(0.05f, 0.3f), R(-0.7f, 0.7f)), Way = Vector3.up * R(0.3f, 0.9f), Color = Own[p], Life = R(1f, 2.2f), Size = R(0.02f, 0.045f), Light = 1f });
                if (m.Lifted > 0 && sim.Tick % 3 == 0)
                {
                    var off = Random.insideUnitCircle * 0.6f;
                    bool sign = R(0f, 1f) < 0.3f;
                    Put(new Mote { Look = sign ? Look.Sign : Look.Glint, At = Floor(m.Pos + off, R(0f, 1f)), Way = Vector3.up * R(1.2f, 2.4f), Color = Lift, Life = R(0.6f, 1.1f), Size = sign ? R(0.07f, 0.11f) : R(0.03f, 0.07f), Light = 1.2f });
                }
                var rune = sim.Runes[p];
                if (rune.Armed && sim.Tick % 5 == 0)
                {
                    float a = R(0f, 6.283f), r = Rules.RuneRadius * Mathf.Sqrt(R(0.1f, 1f));
                    Put(new Mote { Look = Look.Soft, At = Floor(rune.At + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r, 0.03f), Way = Vector3.up * R(0.3f, 0.9f), Color = Lift, Life = R(0.8f, 1.6f), Size = R(0.02f, 0.04f), Light = 1.4f });
                    if (sim.Tick % 15 == 0) Put(new Mote { Look = Look.Sign, At = Floor(rune.At + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 1.27f, 0.05f), Way = Vector3.up * 0.55f, Color = Lift, Life = 1.7f, Size = 0.1f, Light = 0.9f });
                }
                var hole = sim.Holes[p];
                if (hole.Up)
                    for (int k = 0; k < 3; k++)
                    {
                        // Round and round and in.
                        var off = Random.onUnitSphere * R(1.2f, 3.4f);
                        off.y *= 0.45f;
                        var round = Vector3.Cross(Vector3.up, off).normalized;
                        Put(new Mote { Look = Look.Soft, Streak = true, At = hole.At + off, Way = (-off + round * off.magnitude * 1.1f) * 1.9f, Color = Color.Lerp(Dark, Color.white, R(0f, 0.35f)), Life = 0.5f, Size = R(0.006f, 0.013f), Light = 0.8f });
                    }
                // Snow comes off someone frozen.
                if (m.Frozen > 0 && sim.Tick % 4 == 0)
                    Put(new Mote { Look = Look.Smoke, At = m.Feet + new Vector3(R(-0.5f, 0.5f), R(0.1f, 1.4f), R(-0.5f, 0.5f)), Way = new Vector3(R(-0.2f, 0.2f), -0.25f, R(-0.2f, 0.2f)), Color = Steam * 0.5f, Life = R(0.9f, 1.5f), Size = R(0.2f, 0.35f), Grow = 0.5f, Light = 0.25f });
                if (m.Frozen > 0 && sim.Tick % 5 == 0) Snow(m.Heart, 1, 1.1f, Vector3.down * 0.35f);
            }
            if (sim.Locked && sim.LockT % 2 == 0)
            {
                var at = Meeting(sim);
                Spray(at, Vector3.up * 0.6f, 4, 5f, 0.4f, R(0f, 1f) < 0.5f ? Own[0] : Own[1]);
                if (sim.LockT % 10 == 0) Spread(0, at, default, Bolt, 0.14f, R(0.5f, 0.9f), 0.4f);
            }
        }

        /// <summary>Where the two locked bolts meet: closer to whoever is losing.</summary>
        Vector3 Meeting(Sim sim) => Vector3.Lerp(C[0].Tip, C[1].Tip, 0.5f + 0.42f * Mathf.Clamp(sim.LockV, -1f, 1f));

        void Trail(in Missile m)
        {
            if (m.Kind == Shot.None || m.Age < 2) return;
            var back = m.Vel * -(1f / 60f);
            switch (m.Kind)
            {
                case Shot.Fire:
                    Put(new Mote { Look = Look.Fire, At = m.At + back * R(0f, 1f) + Random.insideUnitSphere * 0.12f, Way = m.Vel * 0.12f + Random.insideUnitSphere * 0.8f + Vector3.up * 0.6f, Color = Flame, Life = R(0.25f, 0.5f), Size = R(0.14f, 0.24f), Grow = 0.4f, Drag = 2f, Light = 0.9f });
                    if (m.Age % 2 == 0) Spray(m.At, m.Vel * 0.15f, 1, 2.2f, 0.7f, Flame);
                    if (m.Age % 5 == 0) Put(new Mote { Look = Look.Smoke, At = m.At + back * 3f, Way = Vector3.up * 0.5f, Color = Ash, Life = R(0.7f, 1.2f), Size = R(0.2f, 0.3f), Grow = 0.9f, Light = 0.35f });
                    break;
                case Shot.Frost:
                    if (m.Age % 2 == 0) Put(new Mote { Look = Look.Smoke, At = m.At + back, Way = Random.insideUnitSphere * 0.3f + Vector3.down * 0.1f, Color = Steam * 0.7f, Life = R(0.5f, 0.9f), Size = R(0.1f, 0.18f), Grow = 1f, Light = 0.35f });
                    Put(new Mote { Look = Look.Glint, At = m.At + back * R(0f, 1f) + Random.insideUnitSphere * 0.12f, Way = Random.insideUnitSphere * 0.4f + Vector3.down * 0.3f, Color = Ice, Life = R(0.3f, 0.8f), Size = R(0.025f, 0.06f), Light = 1.4f });
                    if (m.Age % 2 == 0) Snow(m.At + back * R(0f, 1f), 1, 0.14f, m.Vel * 0.04f);
                    break;
                case Shot.Orb:
                    for (int k = 0; k < 2; k++)
                    {
                        var off = Random.onUnitSphere * R(0.4f, 0.8f);
                        Put(new Mote { Look = Look.Soft, Streak = true, At = m.At + off, Way = m.Vel - off * 3f + Vector3.Cross(Vector3.up, off) * 4f, Color = Color.Lerp(Dark, Color.white, R(0f, 0.3f)), Life = 0.3f, Size = R(0.006f, 0.012f), Light = 0.9f });
                    }
                    break;
                default:
                    if (m.Age % 2 == 0) Put(new Mote { Look = Look.Glint, At = m.At + back * R(0f, 1f), Way = m.Vel * 0.04f + Random.insideUnitSphere * 0.5f, Color = Own[m.Owner], Life = R(0.15f, 0.35f), Size = R(0.03f, 0.06f), Light = 1.1f });
                    break;
            }
        }

        /// <summary>Keeps where a missile has been, for what it trails behind it.</summary>
        void Remember(int i, in Missile m)
        {
            if (m.Kind == Shot.None || m.Age < 1 || i >= pastLong.Length) { if (i < pastLong.Length) pastLong[i] = 0; return; }
            var at = Place(m, 1f);
            if (pastLong[i] > 0 && (past[i, 0] - at).sqrMagnitude > 4f) pastLong[i] = 0;    // another one in its place
            for (int k = Mathf.Min(pastLong[i], Past - 1); k > 0; k--) past[i, k] = past[i, k - 1];
            past[i, 0] = at;
            pastLong[i] = Mathf.Min(pastLong[i] + 1, Past);
        }

        /// <summary>The wand gathers what it's about to throw.</summary>
        void Charge(Sim sim, int p, Mage m)
        {
            var s = (Spell)m.Casting;
            var tip = C[p].Tip;
            var c = ColorOf(s, p);
            float t = m.F / (float)SpellBook.Of(s).Windup;
            if (s == Spell.Spark || s == Spell.Blink) return;
            var off = Random.onUnitSphere * R(0.25f, 0.55f);
            Put(new Mote { Look = Look.Soft, Streak = true, At = tip + off, Way = -off * 5f, Color = Color.Lerp(c, Color.white, 0.2f), Life = 0.18f, Size = R(0.004f, 0.009f), Light = 0.5f + t });
            if (m.F % 5 == 0) Signs(Floor(m.Pos, 0.05f), 1, c, 0.9f, 0.2f, Vector3.up * 1.1f, 0.9f);
            if (s == Spell.Fireball) Put(new Mote { Look = Look.Fire, At = tip + Random.insideUnitSphere * 0.08f, Way = Vector3.up * 0.9f, Color = Flame, Life = R(0.15f, 0.3f), Size = 0.05f + 0.11f * t, Light = 0.9f });
            if (s == Spell.Freeze && m.F % 3 == 0) Snow(tip, 1, 0.3f, Vector3.down * 0.2f);
            if (s == Spell.Freeze) Put(new Mote { Look = Look.Glint, At = tip + Random.insideUnitSphere * 0.12f, Way = Vector3.down * 0.4f, Color = Ice, Life = R(0.2f, 0.45f), Size = R(0.03f, 0.07f), Light = 1.2f });
            if (s == Spell.Levitation && m.F % 2 == 0) Put(new Mote { Look = Look.Glint, At = tip + Random.insideUnitSphere * 0.15f, Way = Vector3.up * 1.5f, Color = Lift, Life = R(0.3f, 0.6f), Size = R(0.03f, 0.06f), Light = 1.2f });
        }

        // ---------------------------------------------------------------- what happens

        void Put(Mote m)
        {
            if (m.Seed == 0f) m.Seed = Random.value;
            if (m.Turn == 0f) m.Turn = R(-180f, 180f);
            motes[nextMote++ % motes.Length] = m;
        }

        void Spray(Vector3 at, Vector3 way, int n, float speed, float life, Color c, float size = 1f)
        {
            for (int i = 0; i < n; i++)
                Put(new Mote { Streak = true, At = at + Random.insideUnitSphere * 0.04f, Way = way + Random.onUnitSphere * speed * R(0.25f, 1f), Color = Color.Lerp(c, Color.white, R(0f, 0.3f)), Life = life * R(0.4f, 1.2f), Size = R(0.004f, 0.009f) * size, Drag = 1.6f, Fall = 9.8f, Light = 1.6f });
        }

        void Smoke(Vector3 at, int n, float spread, float size, float life, Color c, float thick)
        {
            for (int i = 0; i < n; i++)
                Put(new Mote { Look = Look.Smoke, At = at + Random.insideUnitSphere * spread * 0.4f, Way = Random.insideUnitSphere * spread * 1.6f + Vector3.up * 0.5f, Color = c, Life = life * R(0.6f, 1.2f), Size = size * R(0.7f, 1.3f), Grow = 1.1f, Drag = 2.4f, Light = thick });
        }

        /// <summary>Snowflakes. at: around here, this wide.</summary>
        void Snow(Vector3 at, int n, float wide, Vector3 way, float speed = 0.4f)
        {
            for (int i = 0; i < n; i++)
                Put(new Mote { Look = Look.Flake, At = at + Random.insideUnitSphere * wide, Way = way + Random.onUnitSphere * speed * R(0.3f, 1f), Color = Ice, Life = R(0.6f, 1.3f), Size = R(0.035f, 0.085f), Drag = 1.6f, Fall = 0.5f, Light = 0.95f });
        }

        /// <summary>Signs that fly off, or up, and go out.</summary>
        void Signs(Vector3 at, int n, Color c, float wide, float speed, Vector3 way = default, float life = 0.7f, float size = 0.09f)
        {
            for (int i = 0; i < n; i++)
            {
                var off = Random.onUnitSphere;
                if (way != default) { off.y = 0f; off = off.normalized; }
                Put(new Mote { Look = Look.Sign, At = at + off * wide, Way = way + off * speed * R(0.6f, 1.2f), Color = c, Life = life * R(0.7f, 1.2f), Size = size * R(0.7f, 1.2f), Drag = 1.5f, Light = 1f });
            }
        }

        /// <summary>A magic circle that opens and fades. A way straight up puts it on the floor.</summary>
        void Cast(Spell s, Vector3 at, Vector3 way, Color c, float life, float size, float light) => Cast((int)s, at, way, c, life, size, light);
        void Cast(int whose, Vector3 at, Vector3 way, Color c, float life, float size, float light) =>
            waves[nextWave++ % waves.Length] = new Wave { Kind = way == Vector3.up ? 4 : 3, Whose = whose, At = at, Way = way, Color = c, Life = life, Size = size, Light = light };

        void Weave(Vector3 a, Vector3 b, Color c, int n, float life, float wide, float wind)
        {
            for (int i = 0; i < n; i++) threads[nextThread++ % threads.Length] = new Thread { A = a, B = b, Color = c, Life = life * R(0.8f, 1.2f), Wide = wide, Wind = wind, Seed = (i + R(0.2f, 0.8f)) / n };
        }

        /// <summary>The brass in the floor takes up the colour of a spell.</summary>
        void Ring(Color c, float light) { inlay = Color.Lerp(inlay, c, 0.85f); inlayLight = Mathf.Max(inlayLight, light); inlayWave = 0f; }

        void Spread(int kind, Vector3 at, Vector3 way, Color c, float life, float size, float light) =>
            waves[nextWave++ % waves.Length] = new Wave { Kind = kind, At = at, Way = way, Color = c, Life = life, Size = size, Light = light };

        void Shine(Vector3 at, Color c, float power, float life, float size = 0.2f)
        {
            int least = 0;
            float dim = float.MaxValue;
            for (int i = 0; i < flashes.Length; i++)
            {
                float left = flashes[i].Life > 0f ? flashes[i].Power * (1f - flashes[i].Age / flashes[i].Life) : 0f;
                if (left < dim) { dim = left; least = i; }
            }
            flashes[least] = new Flash { At = at, Color = c, Power = power, Life = life, Size = size };
        }

        void Break(Vector3 at, int n, float speed, float size, Vector3 way = default)
        {
            for (int i = 0; i < n; i++)
            {
                var s = shards[nextShard++ % shards.Length];
                s.Piece.At.SetPositionAndRotation(at + Vector3.Scale(Random.insideUnitSphere, new Vector3(0.4f, 0.8f, 0.4f)), Random.rotation);
                s.Way = way + Random.onUnitSphere * speed * R(0.4f, 1f) + Vector3.up * speed * 0.4f;
                s.Spin = Random.onUnitSphere * R(200f, 700f);
                s.Age = 0f; s.Life = R(0.7f, 1.3f); s.Size = size * R(0.5f, 1.2f);
                s.Piece.Show(true);
            }
        }

        void Shake(int p, float much) => Fx.Shake(cams[p], much);
        void Say(int p, string words) { Call[p] = words; Called[p] = 0f; }

        /// <summary>Show something that happened. sound: false where the noise arrives some other way.</summary>
        public void Happen(Sim sim, Event e, bool sound = true)
        {
            void Play(Sound s, float volume = 1f, float pitch = 1f) { if (sound) Sfx.Play(s, volume, pitch * R(0.96f, 1.04f)); }
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who;
            var m = sim.P[who];
            var c = ColorOf(e.What, who);
            var tip = C[who].Tip;
            switch (e.Kind)
            {
                case Ev.Raise:
                    if (e.What == Spell.Lightning) Play(Sound.SpellCharge, 0.8f);
                    else if (e.What != Spell.Spark && e.What != Spell.Blink && e.What != Spell.Barrier) Play(Sound.SpellCharge, 0.35f, e.What == Spell.Fireball ? 0.8f : e.What == Spell.Freeze ? 1.7f : 1.25f);
                    break;
                case Ev.Cast:
                    C[who].Jolt(e.What == Spell.Spark ? 0.25f : e.What == Spell.Lightning ? 1.1f : 0.8f);
                    if (e.What == Spell.Blink) break;
                    if (e.What == Spell.Spark) Cast(e.What, tip + m.Way * 0.1f, m.Way, c, 0.26f, 0.3f, 0.95f);
                    else
                    {
                        Cast(e.What, tip + m.Way * 0.25f, m.Way, c, 0.4f, 0.85f, 0.95f);
                        Cast(e.What, Floor(m.Pos), Vector3.up, c, 0.7f, 1.5f, 1f);
                        Signs(tip + m.Way * 0.25f, 9, c, 0.5f, 1.4f, m.Way * 1.5f);
                        Ring(c, 0.9f);
                    }
                    Spread(0, tip, default, Color.Lerp(c, Color.white, 0.25f), 0.14f, e.What == Spell.Spark ? 0.22f : 0.4f, 0.8f);
                    Shine(tip, c, e.What == Spell.Spark ? 2f : 4.5f, 0.2f);
                    Spray(tip, m.Way * 2f, e.What == Spell.Spark ? 4 : 14, 2.6f, 0.4f, c);
                    Shake(who, e.What == Spell.Spark ? 0.04f : 0.14f);
                    if (e.What == Spell.Spark) Play(Sound.SpellSpark, 0.5f, who == 0 ? 0.92f : 1.08f);
                    else if (e.What == Spell.Fireball) Play(Sound.SpellFire, 0.9f);
                    else if (e.What == Spell.Freeze) Play(Sound.SpellFrost, 0.8f);
                    break;
                case Ev.Denied: Denied[who, (int)e.What] = 0f; Play(Sound.Empty, 0.3f, 0.8f); break;
                case Ev.Hit: Wound(sim, e, who, other, Play); break;
                case Ev.Burst:
                    Play(Sound.SpellBurst, 0.95f);
                    Shine(e.At, Flame, 13f, 0.6f, 0.6f);
                    Spread(0, e.At, default, Flame, 0.22f, 1.5f, 1.1f);
                    Cast(Spell.Fireball, Floor(new Vector2(e.At.x, e.At.z)), Vector3.up, Flame, 1.1f, Rules.Splash * 0.8f, 1.1f);
                    Signs(e.At, 12, Flame, 0.5f, 2.6f, default, 0.9f, 0.13f); Ring(Flame, 1.6f);
                    Spread(1, e.At, default, Flame, 0.45f, Rules.Splash, 0.7f);
                    for (int i = 0; i < 30; i++)
                        Put(new Mote { Look = Look.Fire, At = e.At + Random.insideUnitSphere * 0.25f, Way = Random.onUnitSphere * R(1f, 6.5f) + Vector3.up * 1.2f, Color = Flame, Life = R(0.35f, 0.95f), Size = R(0.35f, 0.8f), Grow = 0.9f, Drag = 4f, Light = 1f });
                    Smoke(e.At, 7, 1f, 0.6f, 1.5f, Ash, 0.5f);
                    Spray(e.At, Vector3.up * 2f, 40, 8f, 0.8f, Flame, 1.3f);
                    for (int p = 0; p < 2; p++) Shake(p, 0.55f * Mathf.Clamp01(1.3f - (sim.P[p].Heart - e.At).magnitude / 7f));
                    break;
                case Ev.Fizzle:
                    if (e.What == Spell.Freeze) { Play(Sound.IceCrack, 0.5f, 1.2f); Break(e.At, 4, 2.4f, 0.14f); Smoke(e.At, 3, 0.4f, 0.25f, 0.8f, Steam, 0.4f); }
                    if (e.What == Spell.Lightning) { Spray(e.At, Vector3.up, 26, 5f, 0.6f, Bolt); Smoke(e.At, 3, 0.3f, 0.25f, 1f, Ash, 0.4f); break; }
                    Spray(e.At, Vector3.up * 0.6f, 7, 2.6f, 0.4f, c);
                    Spread(0, e.At, default, c, 0.16f, 0.4f, 0.9f);
                    Shine(e.At, c, 2f, 0.2f);
                    break;
                case Ev.Clash:
                    Play(Sound.SpellSpark, 0.6f, 0.7f);
                    Spray(e.At, default, 24, 4.5f, 0.5f, c); Spread(0, e.At, default, Color.Lerp(c, Color.white, 0.4f), 0.18f, 0.8f, 1f); Shine(e.At, Color.Lerp(c, Color.white, 0.5f), 4.5f, 0.25f);
                    Cast(e.What, e.At, (cams[0].transform.position - e.At).normalized, c, 0.35f, 0.6f, 1f);
                    break;
                case Ev.Steam:
                    Play(Sound.Sizzle, 0.9f, 0.8f);
                    Smoke(e.At, 26, 1.7f, 0.9f, 2.6f, Steam, 0.75f); Spread(0, e.At, default, Color.white, 0.2f, 1f, 0.8f); Shine(e.At, new Color(0.8f, 0.8f, 1f), 5f, 0.3f);
                    break;
                case Ev.WardUp:
                    Play(Sound.WardUp, 0.8f, who == 0 ? 0.94f : 1.06f);
                    struck[who] = 9f;
                    Shine(e.At + Vector3.up * 0.2f, Own[who], 4.5f, 0.35f, 0.5f);
                    Signs(Floor(m.Pos, 0.1f), 10, Own[who], 1.3f, 0.2f, Vector3.up * 1.8f, 0.9f, 0.1f);
                    break;
                case Ev.Ward:
                    Play(Sound.WardHit, e.What == Spell.Spark ? 0.4f : 0.85f, e.What == Spell.Spark ? 1.25f : 0.9f);
                    struck[who] = 0f; struckAt[who] = e.At;
                    Spray(e.At, default, e.What == Spell.Spark ? 8 : 24, 3.4f, 0.45f, Own[who]);
                    Shine(e.At, Own[who], e.What == Spell.Spark ? 2.5f : 5.5f, 0.3f, 0.3f);
                    break;
                case Ev.WardDown:
                    wardBroke[who] = sim.Wards[who].Hp <= 0f;
                    Play(wardBroke[who] ? Sound.WardBreak : Sound.WardHit, wardBroke[who] ? 0.9f : 0.3f, wardBroke[who] ? 1f : 0.7f);
                    if (wardBroke[who]) { Signs(e.At, 16, Own[who], 0.9f, 2.2f, default, 1f, 0.13f); Spray(e.At, default, 46, 5f, 0.7f, Own[who]); Shine(e.At, Own[who], 6.5f, 0.35f, 0.5f); Shake(who, 0.25f); }
                    break;
                case Ev.Reflect:
                    Play(Sound.WardReflect, 0.9f);
                    struck[who] = 0f; struckAt[who] = e.At;
                    Cast(Spell.Barrier, e.At, sim.P[who].Way, Color.Lerp(Own[who], Color.white, 0.3f), 0.5f, 1.3f, 1.5f); Signs(e.At, 12, Own[who], 0.4f, 3f);
                    Spread(0, e.At, default, Color.Lerp(Own[who], Color.white, 0.4f), 0.2f, 1.1f, 1.1f); Spray(e.At, default, 30, 5f, 0.5f, Own[who]); Shine(e.At, Color.Lerp(Own[who], Color.white, 0.5f), 7.5f, 0.35f, 0.3f);
                    Say(who, "REFLECTED");
                    break;
                case Ev.Rune: Play(Sound.RuneDraw, 0.75f); runeLit[who] = 1f; Spread(1, e.At, default, Lift, 0.5f, Rules.RuneRadius * 1.15f, 0.9f); break;
                case Ev.Lift:
                    Play(Sound.LiftOff, 0.9f);
                    Spread(1, Floor(m.Pos), default, Lift, 0.6f, 2.2f, 1.1f);
                    Signs(Floor(m.Pos, 0.1f), 14, Lift, 1f, 0.1f, Vector3.up * 2.4f, 1.1f, 0.12f); Ring(Lift, 1.3f);
                    Shine(m.Feet + Vector3.up * 0.4f, Lift, 6f, 0.6f, 0.5f);
                    for (int p = 0; p < 2; p++) if (sim.Runes[p].Up && (sim.Runes[p].At - m.Pos).magnitude < Rules.RuneRadius + 0.2f) runeLit[p] = 1f;
                    for (int i = 0; i < 26; i++) { var off = Random.insideUnitCircle * 1.2f; Put(new Mote { Look = Look.Glint, At = Floor(m.Pos + off, 0.05f), Way = Vector3.up * R(1.5f, 4f), Color = Lift, Life = R(0.5f, 1.2f), Size = R(0.03f, 0.08f), Drag = 1f, Light = 1.4f }); }
                    break;
                case Ev.Drop: break;
                case Ev.Land:
                    Play(Sound.Stomp, 0.6f, 0.9f);
                    Smoke(Floor(m.Pos, 0.1f), 7, 0.8f, 0.35f, 0.9f, new Color(0.09f, 0.085f, 0.08f), 0.4f); Shake(who, 0.35f);
                    break;
                case Ev.Freeze:
                    Play(Sound.FreezeHit, 1f);
                    iced[who] = 0.001f;
                    Shine(m.Heart, Frost, 6f, 0.5f, 0.5f);
                    Spread(0, m.Heart, default, Frost, 0.25f, 1.4f, 0.9f); Spread(1, Floor(m.Pos), default, Frost, 0.5f, 2.3f, 0.9f);
                    Snow(m.Heart, 26, 0.6f, Vector3.up * 0.4f, 2.8f); Ring(Frost, 1.3f);
                    Smoke(m.Heart, 10, 1f, 0.5f, 1.2f, Steam, 0.55f);
                    for (int i = 0; i < 30; i++) Put(new Mote { Look = Look.Glint, At = m.Heart + Random.insideUnitSphere * 0.7f, Way = Random.onUnitSphere * R(0.5f, 2.6f), Color = Ice, Life = R(0.4f, 1.1f), Size = R(0.03f, 0.08f), Drag = 2f, Fall = 2f, Light = 1.5f });
                    Shake(who, 0.4f);
                    break;
                case Ev.Crack: Play(Sound.IceCrack, 0.55f); C[who].Jolt(1f); Spray(m.Heart + Random.insideUnitSphere * 0.4f, default, 8, 2.6f, 0.4f, Ice); Break(m.Heart + Random.insideUnitSphere * 0.4f, 1, 2f, 0.12f); Shake(who, 0.14f); break;
                case Ev.Shatter: case Ev.Thaw:
                    bool hard = e.Kind == Ev.Shatter;
                    Play(Sound.IceShatter, hard ? 1f : 0.55f, hard ? 0.95f : 1.2f);
                    iced[who] = 0f;
                    Break(m.Heart, hard ? 20 : 10, hard ? 5f : 2.4f, hard ? 0.3f : 0.22f); Smoke(m.Heart, 6, 1f, 0.45f, 1f, Steam, 0.5f);
                    Snow(m.Heart, hard ? 30 : 12, 0.5f, Vector3.up * 0.5f, hard ? 4f : 2f);
                    if (hard) { Spray(m.Heart, default, 34, 6f, 0.6f, Ice); Spread(0, m.Heart, default, Ice, 0.2f, 1.4f, 1.4f); Shine(m.Heart, Frost, 7f, 0.35f, 0.4f); if (sim.Tick > 0) Say(other, "SHATTERED"); }
                    break;
                case Ev.Orb: Play(Sound.SpellCharge, 0.8f, 0.55f); break;
                case Ev.Hole: Play(Sound.HoleOpen, 1f); Shine(e.At, Dark, 7f, 0.5f, 0.4f); Spread(0, e.At, default, Dark, 0.3f, 1.8f, 0.9f); Signs(e.At, 14, Dark, 0.4f, 3f, default, 0.9f, 0.13f); Ring(Dark, 1.5f); for (int p = 0; p < 2; p++) Shake(p, 0.2f); break;
                case Ev.Swallow: Play(Sound.HoleSwallow, 0.7f); Spread(0, lastHole[who].At, default, c, 0.25f, 1f, 1.3f); Shine(lastHole[who].At, c, 4f, 0.25f, 0.3f); break;
                case Ev.Implode:
                    Play(Sound.HoleBurst, 1f);
                    Shine(e.At, Dark, 15f, 0.6f, 0.6f);
                    Spread(0, e.At, default, Color.Lerp(Dark, Color.white, 0.35f), 0.24f, 2.2f, 1.2f); Cast(Spell.Vortex, Floor(new Vector2(e.At.x, e.At.z)), Vector3.up, Dark, 1f, 3f, 1.2f); Signs(e.At, 22, Dark, 0.4f, 5f, default, 1f, 0.15f); Ring(Dark, 2f);
                    Spread(1, Floor(new Vector2(e.At.x, e.At.z)), default, Dark, 0.55f, 3.2f, 1f);
                    for (int k = 0; k < 3; k++) Spread(2, e.At, Random.onUnitSphere, Dark, 0.4f, 2.4f + k * 0.4f, 0.8f);
                    Spray(e.At, default, 70, 9f, 0.7f, Dark, 1.4f);
                    for (int p = 0; p < 2; p++) Shake(p, 0.6f * Mathf.Clamp01(1.3f - (sim.P[p].Heart - e.At).magnitude / 8f));
                    break;
                case Ev.Lightning:
                    Play(Sound.Thunder, 1f);
                    var from = sound || e.At != default ? e.At : tip;
                    if (m.Last == (int)Spell.Lightning && m.Since < 4) from = tip;
                    Bang(from, e.To);
                    for (int p = 0; p < 2; p++) Shake(p, 0.4f);
                    break;
                case Ev.Lock: Play(Sound.Thunder, 1f, 0.8f); Say(0, null); Say(1, null); for (int p = 0; p < 2; p++) Shake(p, 0.6f); Shine(Meeting(sim), Color.white, 13f, 0.4f, 0.4f); break;
                case Ev.Unlock:
                    Play(Sound.Thunder, 1f, 1.2f); Play(Sound.SpellBurst, 0.8f, 1.2f);
                    var x = Meeting(sim);
                    Shine(x, Color.white, 16f, 0.5f, 0.6f); Spray(x, Vector3.up, 80, 9f, 0.8f, Bolt, 1.3f); Spread(0, x, default, Bolt, 0.25f, 1.4f, 0.9f);
                    for (int p = 0; p < 2; p++) Shake(p, 0.6f);
                    if (e.Who >= 0) { Say(e.Who, "OVERPOWERED THEM"); Bang(C[e.Who].Tip, sim.P[1 - e.Who].Heart); }
                    break;
                case Ev.Blink:
                    Play(Sound.Blink, 0.8f);
                    Vector3 a = e.At, b = e.To, over = (b - a).normalized;
                    Cast(Spell.Blink, a, over, Step, 0.55f, 1.05f, 1.1f); Cast(Spell.Blink, b, -over, Step, 0.7f, 1.05f, 1.2f);
                    Weave(a, b, Step, 4, 0.5f, 0.34f, 0.45f); Signs(a, 8, Step, 0.5f, 1.2f); Ring(Step, 0.8f);
                    for (int k = 0; k < 2; k++)
                    {
                        var at = k == 0 ? a : b;
                        for (int i = 0; i < 22; i++) { var off = Random.onUnitSphere; off.y *= 1.6f; Put(new Mote { Look = Look.Glint, At = at + off * R(0.1f, 0.6f), Way = off * (k == 0 ? -0.6f : 1.6f) + (b - a) * (k == 0 ? 1.2f : 0f), Color = Step, Life = R(0.25f, 0.7f), Size = R(0.03f, 0.08f), Drag = 2f, Light = 1.4f }); }
                        Spread(0, at, default, Step, 0.22f, 1.0f, 0.5f); Shine(at, Step, 5f, 0.3f, 0.4f);
                    }
                    for (int i = 0; i < 26; i++) { float t = i / 25f; Put(new Mote { Streak = true, At = Vector3.Lerp(a, b, t) + new Vector3(R(-0.25f, 0.25f), R(-0.8f, 0.6f), R(-0.25f, 0.25f)), Way = (b - a) * 1.6f, Color = Step, Life = R(0.15f, 0.4f), Size = R(0.005f, 0.011f), Drag = 3f, Light = 1f }); }
                    lens[who] = 9f;
                    break;
                case Ev.Down:
                    Play(Sound.PlayerDie, 0.7f, 0.8f);
                    Shine(m.Heart, Own[other], 9f, 0.7f, 0.5f);
                    Signs(m.Heart, 26, Own[who], 0.4f, 3.4f, default, 1.5f, 0.14f); Ring(Own[other], 2f);
                    Cast(SpellGlow.Hall, Floor(sim.P[other].Pos), Vector3.up, Own[other], 1.2f, 2.6f, 1.2f);
                    Mark[other] = 2f; Marked[other] = 0f;
                    break;
            }
        }

        void Bang(Vector3 a, Vector3 b)
        {
            for (int k = 0; k < 2; k++) strikes[nextStrike++ % strikes.Length] = new Strike { A = a, B = b, Color = Bolt, Life = k == 0 ? 0.34f : 0.2f, Wide = k == 0 ? 0.022f : 0.011f, Seed = Random.Range(1, 100000) };
            Shine(Vector3.Lerp(a, b, 0.25f), Bolt, 9f, 0.34f, 0.3f); Shine(Vector3.Lerp(a, b, 0.85f), Bolt, 12f, 0.4f, 0.3f);
            Spray(b, (a - b).normalized * 1.5f, 30, 6f, 0.5f, Bolt);
            Spread(0, b, default, Bolt, 0.18f, 0.75f, 0.6f);
            var flat = new Vector2(b.x, b.z);
            Cast(Spell.Lightning, Floor(flat), Vector3.up, Bolt, 0.9f, 1.7f, 1.2f); Signs(b, 10, Bolt, 0.3f, 2.6f, default, 0.8f, 0.11f); Ring(Bolt, 1.8f);
            // It runs off over the floor.
            for (int k = 0; k < 4; k++) { float g = R(0f, 6.283f); strikes[nextStrike++ % strikes.Length] = new Strike { A = Floor(flat, 0.06f), B = Floor(flat + new Vector2(Mathf.Sin(g), Mathf.Cos(g)) * R(1f, 1.9f), 0.04f), Color = Bolt, Life = R(0.3f, 0.55f), Wide = 0.008f, Seed = Random.Range(1, 100000) }; }
        }

        void Wound(Sim sim, Event e, int who, int other, System.Action<Sound, float, float> play)
        {
            var m = sim.P[who];
            var c = ColorOf(e.What, other);
            bool big = e.What != Spell.Spark;
            C[who].Jolt(big ? 0.6f : 0.2f);
            Spray(e.At, (e.To - e.At) * 0.25f + Vector3.up * 0.8f, big ? 26 : 9, big ? 4.6f : 3f, 0.5f, c);
            Spread(0, e.At, default, Color.Lerp(c, Color.white, 0.3f), 0.16f, big ? 0.65f : 0.36f, 0.65f);
            Shine(e.At, c, big ? 5f : 2.2f, 0.25f);
            play(big ? Sound.Hurt : Sound.Hit, big ? 0.7f : 0.45f, big ? 1f : 1.2f);
            Shake(who, big ? 0.45f : 0.14f);
            Hurt[who] = 0f;
            var way = e.To - e.At;
            if (new Vector2(way.x, way.z).sqrMagnitude > 0.01f) HurtFrom[who] = Mathf.DeltaAngle(m.Yaw, Mathf.Atan2(-way.x, -way.z) * Mathf.Rad2Deg);
            Marked[other] = 0f; Mark[other] = m.Down ? 2f : 1f;
        }

        // ---------------------------------------------------------------- every picture

        /// <summary>
        /// part: how far on from the last tick but one to the last. dt: game time since the last picture. look: what each
        /// player has turned since the last tick, in degrees.
        /// </summary>
        public void Draw(Sim sim, float part, float dt, Vector2[] look)
        {
            for (int p = 0; p < 2; p++)
            {
                cold[p] = Mathf.MoveTowards(cold[p], sim.P[p].Frozen > 0 ? 1f : 0f, dt * (sim.P[p].Frozen > 0 ? 6f : 1.3f));
                var c = Own[p];
                float magic = sim.P[p].Down ? 0f : 0.10f;
                if (sim.P[p].Casting >= 0) { float k = Mathf.Clamp01((sim.P[p].F + part) / SpellBook.Of((Spell)sim.P[p].Casting).Windup); c = Color.Lerp(c, ColorOf((Spell)sim.P[p].Casting, p), k); magic += (sim.P[p].Casting == (int)Spell.Spark ? 0.15f : 1.1f) * k; }
                if (sim.Over && sim.Winner == p) magic = 0.8f;
                glow[p] = Mathf.Lerp(glow[p], magic, 1f - Mathf.Exp(-dt * (magic > glow[p] ? 20f : 5f)));
                glowIn[p] = Color.Lerp(glowIn[p], c, 1f - Mathf.Exp(-dt * 14f));
                C[p].Draw(part, new Vector4(0.62f, 0.8f, 0.95f, cold[p] * 0.72f), new Vector4(glowIn[p].r, glowIn[p].g, glowIn[p].b, glow[p]));
                SpellLight.Body(p, C[p].Limbs);
            }
            Move(dt);
            Lights(sim, part, dt);
            Pieces(sim, dt);
            Drift();
            for (int p = 0; p < 2; p++) Follow(sim, p, part, dt, look[p]);
            for (int p = 0; p < 2; p++)
            {
                if (GameManager.ViewportFor(p) == null) continue;
                var g = glows[p];
                g.Begin(cams[p].transform.position);
                Shimmer(g, sim, part);
                g.End();
            }
            drone.volume = Time.timeScale > 0f ? Sfx.Volume * (sim.Locked ? 0.35f : sim.Holes[0].Up || sim.Holes[1].Up ? 0.2f : 0f) : 0f;
            drone.pitch = sim.Locked ? 1.6f + 0.3f * Mathf.Abs(sim.LockV) : 0.6f;
            if (drone.volume > 0f != drone.isPlaying) { if (drone.volume > 0f) drone.Play(); else drone.Stop(); }
        }

        void Move(float dt)
        {
            for (int i = 0; i < motes.Length; i++)
            {
                ref var m = ref motes[i];
                if (m.Life <= 0f) continue;
                m.Age += dt;
                if (m.Age >= m.Life) { m.Life = 0f; continue; }
                m.Way.y -= m.Fall * dt;
                m.Way *= 1f / (1f + m.Drag * dt);
                m.At += m.Way * dt;
                if (m.At.y < 0.02f && m.Way.y < 0f) { m.At.y = 0.02f; m.Way.y *= m.Look == Look.Smoke ? 0f : -0.42f; m.Way.x *= 0.7f; m.Way.z *= 0.7f; }
            }
            for (int i = 0; i < waves.Length; i++) if (waves[i].Life > 0f && (waves[i].Age += dt) >= waves[i].Life) waves[i].Life = 0f;
            for (int i = 0; i < flashes.Length; i++) if (flashes[i].Life > 0f && (flashes[i].Age += dt) >= flashes[i].Life) flashes[i].Life = 0f;
            for (int i = 0; i < threads.Length; i++) if (threads[i].Life > 0f && (threads[i].Age += dt) >= threads[i].Life) threads[i].Life = 0f;
            inlayLight = Mathf.Lerp(inlayLight, 0f, 1f - Mathf.Exp(-dt * 1.1f)); inlayWave += dt * 4.5f;
            inlay = Color.Lerp(inlay, new Color(0.45f, 0.55f, 1f), 1f - Mathf.Exp(-dt * 0.5f));
            for (int i = 0; i < strikes.Length; i++) if (strikes[i].Life > 0f && (strikes[i].Age += dt) >= strikes[i].Life) strikes[i].Life = 0f;
            foreach (var s in shards)
            {
                if (s.Life <= 0f) continue;
                s.Age += dt;
                if (s.Age >= s.Life) { s.Life = 0f; s.Piece.Show(false); continue; }
                s.Way.y -= 9.8f * dt;
                var at = s.Piece.At.position + s.Way * dt;
                if (at.y < 0.03f) { at.y = 0.03f; s.Way = new Vector3(s.Way.x * 0.6f, -s.Way.y * 0.35f, s.Way.z * 0.6f); s.Spin *= 0.6f; }
                s.Piece.At.SetPositionAndRotation(at, Quaternion.AngleAxis(s.Spin.magnitude * dt, s.Spin.normalized) * s.Piece.At.rotation);
                s.Piece.At.localScale = Vector3.one * (s.Size * Mathf.Clamp01((s.Life - s.Age) * 5f));
                s.Piece.State(9f, 1f, 0.25f);
            }
            for (int p = 0; p < 2; p++)
            {
                Marked[p] += dt; Hurt[p] += dt; Called[p] += dt; struck[p] += dt; wardGone[p] += dt; runeGone[p] += dt; holeGone[p] += dt;
                runeLit[p] *= Mathf.Exp(-dt * 4f);
                if (iced[p] > 0f) iced[p] += dt;
                for (int s = 0; s < SpellBook.Count; s++) Denied[p, s] += dt;
            }
        }

        /// <summary>Where a missile is right now. Young ones still come out of the wand.</summary>
        Vector3 Place(in Missile m, float part)
        {
            var at = m.At - m.Vel * ((1f - part) / 60f);
            return m.Age < 6 && !m.Bounced ? Vector3.Lerp(C[m.Owner].Tip, at, (m.Age + part) / 6f) : at;
        }

        void Lights(Sim sim, float part, float dt)
        {
            float t = Time.time, flicker = 0.9f + 0.1f * Mathf.Sin(t * 31f) * Mathf.Sin(t * 19f + 1f);
            SpellLight.Begin();
            foreach (var m in sim.Air)
            {
                if (m.Kind == Shot.None) continue;
                var at = Place(m, part);
                if (m.Kind == Shot.Fire) SpellLight.Add(at, Flame, 8f * flicker, 0.25f);
                else if (m.Kind == Shot.Frost) SpellLight.Add(at, Frost, 4.4f, 0.12f);
                else if (m.Kind == Shot.Orb) SpellLight.Add(at, Dark, 5f * flicker, 0.2f);
                else SpellLight.Add(at, Own[m.Owner], 3.4f, 0.06f);
            }
            for (int p = 0; p < 2; p++)
            {
                var m = sim.P[p];
                // A wand always glows a little, and more while it gathers a spell.
                float power = m.Down ? 0.12f : 0.55f;
                var c = Own[p];
                if (m.Casting >= 0)
                {
                    float k = Mathf.Clamp01((m.F + part) / SpellBook.Of((Spell)m.Casting).Windup);
                    c = Color.Lerp(c, ColorOf((Spell)m.Casting, p), k);
                    power += k * k * (m.Casting == 0 ? 1f : m.Casting == (int)Spell.Lightning ? 5f * flicker : 3.2f * flicker);
                }
                if (sim.Over && sim.Winner == p) power = 5f;
                SpellLight.Add(C[p].Tip, c, power);
                if (m.Burning > 0) SpellLight.Add(m.Heart + Vector3.up * 0.2f, Flame, 3f * flicker, 0.3f);
                if (m.Frozen > 0) SpellLight.Add(m.Heart, Frost, 1.6f, 0.4f);
                if (sim.Wards[p].Up) { var w = sim.Wards[p]; SpellLight.Add(Floor(w.At + w.Front * (Rules.WardRadius + 0.15f), 1.3f), Own[p], 1.5f + 6f * Mathf.Exp(-struck[p] * 5f), 0.6f); }
                if (runeGone[p] < 0.4f)
                {
                    var r = lastRune[p];
                    SpellLight.Add(Floor(r.At, 0.35f), Lift, (r.Armed ? 1.8f + 0.3f * Mathf.Sin(t * 3f) : 0.7f + r.Age * 0.03f) * (1f - runeGone[p] / 0.4f) * (1f + 3f * runeLit[p]), 0.8f);
                }
                if (sim.Holes[p].Up) SpellLight.Add(sim.Holes[p].At, Dark, 6.5f * flicker, 0.3f);
            }
            if (sim.Locked)
            {
                var at = Meeting(sim);
                SpellLight.Add(at, Color.Lerp(Bolt, Color.white, 0.3f), 8f + 3f * Mathf.Sin(t * 47f) * Mathf.Sin(t * 31f), 0.2f);
                for (int p = 0; p < 2; p++) SpellLight.Add(Vector3.Lerp(C[p].Tip, at, 0.4f), Own[p], 3.5f * flicker, 0.2f);
            }
            foreach (var f in flashes)
            {
                if (f.Life <= 0f) continue;
                float left = 1f - f.Age / f.Life;
                SpellLight.Add(f.At, f.Color, f.Power * left * left, f.Size);
            }
            SpellLight.Inlay(inlay, 0.07f + 0.32f * inlayLight, inlayWave);
            SpellLight.Send();
        }

        void Pieces(Sim sim, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                var m = sim.P[p];
                // Barrier: comes apart when it's beaten, fades when its time is up.
                float fade = wardBroke[p] ? 0.6f : 0.35f;
                bool on = wardGone[p] < fade && lastWard[p].Age > 0;
                wards[p].Show(on);
                if (on)
                {
                    var w = lastWard[p];
                    wards[p].At.SetPositionAndRotation(Floor(w.At), Quaternion.Euler(0f, w.Yaw, 0f));
                    wards[p].Stand(Floor(w.At), w.Yaw);
                    bool up = sim.Wards[p].Up;
                    wards[p].State(w.Age / 60f, up ? Mathf.Min(1f, 0.35f + w.Life / 40f) : 1f - wardGone[p] / fade, 1f - Mathf.Clamp01(w.Hp / Rules.WardHealth));
                    wards[p].Struck(struckAt[p], struck[p]);
                }
                ices[p].Show(iced[p] > 0f && m.Frozen > 0);
                if (iced[p] > 0f)
                {
                    ices[p].At.SetPositionAndRotation(m.Feet, Quaternion.Euler(0f, m.Yaw + 40f, 0f));
                    ices[p].State(iced[p], 1f, 0.5f * Mathf.Exp(-iced[p] * 6f));
                    if (m.Frozen == 0) iced[p] = 0f;
                }
                on = runeGone[p] < 0.4f;
                circles[p].Show(on);
                if (on)
                {
                    var r = lastRune[p];
                    circles[p].At.position = Floor(r.At, 0.012f + 0.002f * p);
                    circles[p].At.localScale = new Vector3(Rules.RuneRadius, 1f, Rules.RuneRadius);
                    circles[p].State(r.Age / 60f, Mathf.Min(1f, r.Life / 40f + 0.3f) * (1f - runeGone[p] / 0.4f), runeLit[p], p * 0.37f + 0.1f);
                }
                for (int k = 0; k < 5; k++)
                {
                    var rock = rocks[p, k].gameObject;
                    bool up = on && lastRune[p].Armed;
                    if (rock.activeSelf != up) rock.SetActive(up);
                    if (!up) continue;
                    float a = k * 1.2566f + Time.time * 0.35f, h = Mathf.Clamp01(lastRune[p].Age / 60f - 0.5f) * (1f - runeGone[p] / 0.4f);
                    rocks[p, k].position = Floor(lastRune[p].At, 0.02f + h * (0.35f + 0.22f * k + 0.08f * Mathf.Sin(Time.time * 1.6f + k * 2f))) + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (0.75f + 0.35f * (k * 0.618f % 1f));
                    rocks[p, k].rotation = Quaternion.Euler(Time.time * 23f + k * 70f, Time.time * 31f + k * 40f, 0f);
                }
                on = holeGone[p] < 0.12f;
                holes[p].Show(on); discs[p, 0].Show(on); discs[p, 1].Show(on);
                if (on)
                {
                    var h = lastHole[p];
                    float age = (Rules.HoleLife - h.Life) / 60f, left = h.Life / 60f;
                    // Opens with a jump, and shrinks to a point just before it goes off.
                    float size = (1f - Mathf.Exp(-age * 9f) * Mathf.Cos(age * 14f)) * Mathf.Clamp01(left * 4f + 0.12f) * (1f - holeGone[p] / 0.12f);
                    holes[p].At.position = h.At;
                    holes[p].At.localScale = Vector3.one * (0.34f + 0.04f * Mathf.Min(h.Fed, 6)) * size;
                    holes[p].State(age, 1f);
                    for (int k = 0; k < 2; k++)
                    {
                        discs[p, k].At.SetPositionAndRotation(h.At, Quaternion.Euler(k == 0 ? 18f : 62f, Time.time * (k == 0 ? 25f : -40f), k == 0 ? 9f : 0f));
                        discs[p, k].At.localScale = Vector3.one * ((k == 0 ? 1.45f : 0.95f) * size);
                        discs[p, k].State(age, 1f);
                        discs[p, k].Struck(h.At, 0f);
                    }
                }
            }
            for (int i = 0; i < lances.Length; i++)
            {
                var m = sim.Air[i];
                bool on = m.Kind == Shot.Frost;
                lances[i].Show(on);
                if (!on) continue;
                lances[i].At.SetPositionAndRotation(Place(m, 1f), Quaternion.LookRotation(m.Vel) * Quaternion.Euler(0f, 0f, m.Age * 14f));
                lances[i].At.localScale = Vector3.one * Mathf.Min(1f, 0.3f + m.Age * 0.12f);
                lances[i].State(9f, 1f, 0.3f);
            }
        }

        /// <summary>The floating candles bob, each group by itself.</summary>
        void Drift()
        {
            float t = Time.time;
            for (int i = 0; i < floats.Length; i++) floats[i].position = floatAt[i] + new Vector3(0.05f * Mathf.Sin(t * 0.31f + i * 2f), 0.09f * Mathf.Sin(t * 0.55f + i * 1.7f), 0.05f * Mathf.Cos(t * 0.27f + i));
        }

        /// <summary>Everything that glows, for one camera.</summary>
        void Shimmer(SpellGlow g, Sim sim, float part)
        {
            // Smoke first, or it would cover what glows in it.
            foreach (var m in motes) if (m.Life > 0f && m.Look == Look.Smoke && !m.Streak) g.Puff(Look.Smoke, m.At, m.Size * (1f + m.Grow * m.Age), Lit(m.At, m.Color), m.Light, m.Age / m.Life, m.Seed, m.Turn);
            for (int i = 0; i < wicks.Length; i++) g.Flame(adrift[i] ? wicks[i].position : wickAt[i], i * 0.618f % 1f, 1f);
            float t = Time.time;
            Dust(g, t);
            foreach (var m in motes)
            {
                if (m.Life <= 0f || m.Look == Look.Smoke && !m.Streak) continue;
                float left = 1f - m.Age / m.Life;
                if (m.Streak) g.Spark(m.At, m.At - m.Way * 0.024f, m.Size, m.Color, m.Light * left);
                else if (m.Look == Look.Fire) g.Puff(Look.Fire, m.At, m.Size * (0.7f + m.Grow * m.Age / m.Life), m.Color, m.Light, m.Age / m.Life, m.Seed, m.Turn);
                else if (m.Look == Look.Sign) g.Sign((int)(m.Seed * 16f), m.At, m.Size * Mathf.Min(1f, m.Age * 9f), m.Color, m.Light * Mathf.Min(1f, left * 2.2f), Mathf.Sin(m.Age * 2f + m.Seed * 6f) * 12f);
                else if (m.Look == Look.Flake) g.Puff(Look.Flake, m.At, m.Size * Mathf.Min(1f, m.Age * 8f), m.Color, m.Light * Mathf.Min(1f, left * 2f), 0f, m.Seed, m.Turn + m.Age * (m.Seed - 0.5f) * 260f);
                else g.Puff(m.Look, m.At, m.Size * (m.Look == Look.Glint ? 0.7f + 0.5f * Mathf.Sin(m.Age * 20f + m.Seed * 9f) : 1f), m.Color, m.Light * Mathf.Min(1f, left * 2f), 0f, 0f, m.Look == Look.Glint ? m.Seed * 40f : 0f);
            }
            for (int i = 0; i < sim.Air.Length; i++)
            {
                var m = sim.Air[i];
                if (m.Kind == Shot.None) continue;
                var at = Place(m, part);
                var c = ColorOf(m.Spell, m.Owner);
                var ahead = m.Vel.normalized;
                var tail = at - ahead * Mathf.Min(m.Kind == Shot.Spark ? 0.75f : 0.4f, m.Age * 0.15f);
                if (m.Kind == Shot.Fire)
                {
                    g.Puff(Look.Soft, at, 1.25f, c, 0.34f);
                    g.Stream(way, Behind(i, at, 9, ahead * 0.18f), 0.36f, c, 0f, 1f, 0.3f, 0.35f);
                    for (int k = 0; k < 2; k++) g.Stream(way, Screw(i, at, 16, 0.15f, 0.34f, k * Mathf.PI, t * 14f), 0.10f, Color.Lerp(c, new Color(1f, 0.75f, 0.3f), 0.5f), 1f, 1f, 0.2f + k * 0.4f);
                    g.Puff(Look.Ball, at, 0.40f, c, 1f, 0.6f, 0.31f, t * 90f);
                }
                else if (m.Kind == Shot.Frost)
                {
                    g.Puff(Look.Soft, at, 0.9f, c, 0.34f); g.Beam(at, tail, 0.14f, 0.05f, Look.Soft, c, 0.6f, 0f);
                    for (int k = 0; k < 3; k++) g.Stream(way, Screw(i, at, 14, 0.06f, 0.30f, k * 2.094f, t * 16f), 0.12f, Color.Lerp(c, Ice, k * 0.4f), 1f, 0.95f, 0.1f + k * 0.3f);
                    g.Circle((int)Spell.Freeze, at - ahead * 0.25f, ahead, 0.30f, c, 0.8f, 1f, t * 260f);
                }
                else if (m.Kind == Shot.Orb)
                {
                    float beat = 1f + 0.06f * Mathf.Sin(t * 30f);
                    g.Puff(Look.Soft, at, 1.1f * beat, c, 0.36f);
                    for (int k = 0; k < 3; k++) g.Stream(way, Screw(i, at, 18, 0.25f, 0.06f, k * 2.094f, -t * 9f), 0.16f, Color.Lerp(c, Color.white, k * 0.15f), 1f, 0.9f, 0.1f + k * 0.3f, 0.2f);
                    g.Puff(Look.Ball, at, 0.42f * beat, c, 0.95f, 0.2f, 0.77f, -t * 120f); g.Puff(Look.Soft, at, 0.17f, new Color(0.10f, 0.02f, 0.16f), 1f);
                    for (int k = 0; k < 2; k++) g.Circle((int)Spell.Vortex, at, Quaternion.Euler(t * 140f + k * 90f, t * 90f + k * 120f, 0f) * Vector3.forward, 0.46f, c, 0.75f);
                }
                else
                {
                    g.Stream(way, Behind(i, at, 7, ahead * 0.1f), 0.11f, c, 1f, 1f, m.Owner * 0.37f + 0.1f, 0.4f);
                    g.Beam(at, tail, 0.15f, 0.03f, Look.Soft, c, 0.7f, 0f);
                    g.Beam(at, Vector3.Lerp(at, tail, 0.45f), 0.028f, 0.006f, Look.Core, Color.Lerp(c, Color.white, 0.75f), 1.4f, 0.5f);
                    g.Puff(Look.Soft, at, 0.36f, c, 0.45f); g.Puff(Look.Glint, at, 0.28f, Color.Lerp(c, Color.white, 0.4f), 1.1f, 0f, 0f, t * 300f);
                }
            }
            for (int p = 0; p < 2; p++) Wand(g, sim, p, part);
            for (int p = 0; p < 2; p++)
            {
                if (runeGone[p] < 0.4f && lastRune[p].Armed)
                    g.Curtain(Floor(lastRune[p].At, 0.02f), Rules.RuneRadius * 0.965f, 0.75f + 2.4f * runeLit[p], Lift, (0.24f + 0.5f * runeLit[p]) * (1f - runeGone[p] / 0.4f));
                if (holeGone[p] < 0.12f)
                {
                    float left = lastHole[p].Life / (float)Rules.HoleLife, open = Mathf.Clamp01((1f - left) * 8f);
                    var h = lastHole[p].At;
                    float size = holes[p].At.localScale.x;
                    g.Puff(Look.Soft, h, 2.6f, Dark, 0.20f * open); g.Puff(Look.Ring, h, size * 1.28f, Color.Lerp(Dark, Color.white, 0.45f), 0.9f * open);
                    g.FloorCircle((int)Spell.Vortex, Floor(new Vector2(h.x, h.z), 0.03f), Rules.HoleEdge, Dark, 0.55f * open * Mathf.Min(1f, left * 5f), (1f - left) * 9f, t * -40f);
                    // Threads of light wind down into it.
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * 1.047f - t * 3.2f, tilt = (k % 3 - 1) * 0.5f;
                        for (int i = 0; i < 20; i++)
                        {
                            float q = i / 19f, far = Mathf.Lerp(size * 1.1f, 2.5f, q * q), b = a + 4.2f * (1f - Mathf.Exp(-q * 1.6f));
                            way[i] = h + new Vector3(Mathf.Sin(b) * far, (Mathf.Sin(b) * tilt + 0.12f * Mathf.Sin(b * 2f + k)) * far * 0.45f, Mathf.Cos(b) * far);
                        }
                        g.Stream(way, 20, 0.22f, Color.Lerp(Dark, k % 2 == 0 ? Color.white : new Color(0.3f, 0.3f, 1f), 0.25f), 1f, 0.95f * open, k * 0.16f, 1.5f);
                    }
                }
                var mage = sim.P[p];
                if (mage.Lifted > 0)
                {
                    g.Puff(Look.Soft, mage.Feet + Vector3.up * 0.1f, 1.3f, Lift, 0.22f);
                    float held = Mathf.Min(1f, Mathf.Min(mage.Lifted / 15f, (Rules.LiftFor - mage.Lifted) / 12f));
                    g.Circle((int)Spell.Levitation, mage.Feet + Vector3.down * 0.05f, Vector3.up, 0.85f, Lift, 0.8f * held, 1f, t * 70f);
                    for (int k = 0; k < 3; k++)
                    {
                        for (int i = 0; i < 24; i++) { float q = i / 23f, b = k * 2.094f - t * 3.4f + q * 7f; way[i] = mage.Feet + new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b)) * (0.72f - 0.25f * q) + Vector3.up * (1.7f - 2.1f * q); }
                        g.Stream(way, 24, 0.11f, Lift, 1f, 0.8f * held, k * 0.3f, 1f);
                    }
                }
                if (mage.Frozen > 0) g.FloorCircle((int)Spell.Freeze, mage.Feet, 1.5f, Frost, 0.7f, iced[p] * 4f);
                if (sim.Over && sim.Winner == p)
                {
                    g.FloorCircle(SpellGlow.Hall, mage.Feet, 1.9f, Own[p], 0.9f, over * 2.4f, t * 14f);
                    for (int k = 0; k < 4; k++)
                    {
                        float up = Mathf.Min(1f, over * 1.5f);
                        for (int i = 0; i < 40; i++) { float q = i / 39f, b = k * 1.571f - t * 1.9f + q * 6.5f; way[i] = mage.Feet + new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b)) * (0.80f + 0.06f * k - 0.15f * q) + Vector3.up * (2.7f * up * (1f - q)); }
                        g.Stream(way, 40, 0.11f, Color.Lerp(Own[p], new Color(1f, 0.9f, 0.6f), k % 2 * 0.5f), 1f, 0.9f * up, k * 0.23f, 1.2f);
                    }
                }
            }
            if (sim.Locked)
            {
                var x = Meeting(sim);
                int now = Mathf.FloorToInt(t * 28f);
                for (int p = 0; p < 2; p++)
                {
                    g.Bolt(C[p].Tip, x, now * 7 + p, 0.55f, 0.022f, Own[p], 0.62f); g.Bolt(C[p].Tip, x, now * 5 + p + 91, 1.1f, 0.010f, Own[p], 0.55f, 2);
                }
                float beat = 1f + 0.18f * Mathf.Sin(t * 53f);
                g.Puff(Look.Soft, x, 1.3f * beat, Bolt, 0.25f); g.Puff(Look.Ball, x, 0.42f * beat, Color.Lerp(Bolt, sim.LockV > 0f ? Own[0] : Own[1], 0.5f * Mathf.Abs(sim.LockV)), 1.05f, 0.9f, 0.5f, t * 300f); g.Puff(Look.Glint, x, 1.1f * beat, Color.Lerp(Bolt, Color.white, 0.3f), 0.5f, 0f, 0f, t * 90f);
                var across = (C[1].Tip - C[0].Tip).normalized;
                for (int p = 0; p < 2; p++)
                {
                    g.Circle((int)Spell.Lightning, x + across * (p == 0 ? -0.12f : 0.12f), across, 0.95f + 0.12f * p, Own[p], 0.8f, 1f, t * (p == 0 ? 160f : -160f));
                    g.Circle((int)Spell.Lightning, C[p].Tip + across * (p == 0 ? 0.3f : -0.3f), across, 0.5f, Own[p], 0.8f, 1f, t * 120f);
                }
                g.FloorCircle((int)Spell.Lightning, Floor(new Vector2(x.x, x.z)), 2.3f, Bolt, 0.75f, sim.LockT / 30f, t * 40f);
                for (int k = 0; k < 4; k++) g.Bolt(x, x + Quaternion.Euler(now * 97 % 360, (now * 61 + k * 90) % 360, 0f) * Vector3.forward * 0.8f, now + k * 13, 1.4f, 0.008f, Bolt, 0.5f, 0);
            }
            foreach (var s in strikes)
            {
                if (s.Life <= 0f) continue;
                float left = 1f - s.Age / s.Life;
                // It jumps a few times before it goes out.
                g.Bolt(s.A, s.B, s.Seed + (int)(s.Age * 26f), 0.75f, s.Wide * (0.5f + 0.5f * left), s.Color, 0.75f * Mathf.Sqrt(left), 5);
            }
            foreach (var h in threads)
            {
                if (h.Life <= 0f) continue;
                float left = 1f - h.Age / h.Life;
                var along = h.B - h.A;
                Vector3 side = Vector3.Cross(Vector3.up, along).normalized, up = Vector3.Cross(along, side).normalized;
                for (int i = 0; i < 18; i++)
                {
                    float q = i / 17f, a = h.Seed * 6.283f + q * 5f - h.Age * 4f;
                    way[i] = h.B - along * q + (side * Mathf.Sin(a) + up * Mathf.Cos(a) * 1.6f) * (h.Wind * (0.35f + 0.65f * Mathf.Sin(q * 3.14f)) * (1f + h.Age));
                }
                g.Stream(way, 18, h.Wide * (0.5f + 0.5f * left), h.Color, 1f, 1.1f * left, h.Seed, 1f);
            }
            foreach (var w in waves)
            {
                if (w.Life <= 0f) continue;
                float left = 1f - w.Age / w.Life, grown = 1f - left * left;
                if (w.Kind == 0) g.Puff(Look.Soft, w.At, w.Size * (0.45f + 0.55f * grown), w.Color, w.Light * left * left * 0.8f);
                else if (w.Kind == 3) g.Circle(w.Whose, w.At + w.Way * (0.3f * grown), w.Way, w.Size * (0.6f + 0.4f * grown), w.Color, w.Light * Mathf.Min(1f, left * 1.6f), 1f, w.Age * 200f);
                else if (w.Kind == 4) g.FloorCircle(w.Whose, w.At + Vector3.up * 0.01f, w.Size * (0.75f + 0.25f * grown), w.Color, w.Light * Mathf.Min(1f, left * 1.5f), 0.5f + w.Age * 6f, w.Age * 40f);
                else if (w.Kind == 1) g.FloorRing(w.At, w.Size * grown, w.Color, w.Light * left);
                else g.Hoop(w.At + w.Way * (0.25f * grown), w.Way, w.Size * (0.25f + 0.75f * grown), w.Color, w.Light * left);
            }
        }

        /// <summary>A missile and where it came from, into way. Returns how many places that is. ahead: how far before it the line starts.</summary>
        int Behind(int i, Vector3 at, int most, Vector3 ahead)
        {
            if (i >= pastLong.Length) return 0;
            int n = Mathf.Min(most, pastLong[i]);
            way[0] = at + ahead;
            for (int k = 1; k < n; k++) way[k] = past[i, k];
            return n;
        }

        /// <summary>The same, wound round its way like a screw: from so far off it to so far.</summary>
        int Screw(int i, Vector3 at, int most, float from, float to, float turn, float spin)
        {
            int n = Behind(i, at, most, default);
            if (n < 3) return 0;
            var along = (way[0] - way[n - 1]).normalized;
            Vector3 side = Vector3.Cross(Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right, along).normalized, up = Vector3.Cross(along, side);
            for (int k = 0; k < n; k++)
            {
                float q = k / (n - 1f), a = turn + spin - q * 7f;
                way[k] += (side * Mathf.Sin(a) + up * Mathf.Cos(a)) * Mathf.Lerp(from, to, q);
            }
            return n;
        }

        /// <summary>There's magic in the air of this hall: specks that drift in the light, and a sign now and then. Needs no memory.</summary>
        void Dust(SpellGlow g, float t)
        {
            for (int i = 0; i < 90; i++)
            {
                float a = i * 0.618034f % 1f, b = i * 0.754878f % 1f, c = i * 0.569840f % 1f, speed = 0.06f + 0.10f * c;
                float life = Mathf.Repeat(t * speed * 0.35f + a, 1f), show = Mathf.Sin(life * 3.1416f);
                var at = new Vector3((a - 0.5f) * 13f + 0.5f * Mathf.Sin(t * 0.21f + i), 0.1f + life * (2.5f + 4f * b), (b - 0.5f) * 21f + 0.5f * Mathf.Cos(t * 0.17f + i * 2f));
                float twinkle = 0.55f + 0.45f * Mathf.Sin(t * (1.5f + 2f * c) + i * 1.7f);
                var hue = i % 3 == 0 ? new Color(1f, 0.72f, 0.35f) : i % 3 == 1 ? new Color(0.5f, 0.68f, 1f) : new Color(0.75f, 0.5f, 1f);
                if (i % 9 == 4) g.Sign(i, at, 0.07f, Color.Lerp(hue, inlay, 0.5f), 0.30f * show, 10f * Mathf.Sin(t * 0.6f + i));
                else { g.Puff(Look.Soft, at, 0.014f + 0.010f * c, hue, 1.1f * show * twinkle); g.Puff(Look.Soft, at, 0.07f, hue, 0.16f * show * twinkle); }
            }
        }

        void Wand(SpellGlow g, Sim sim, int p, float part)
        {
            var m = sim.P[p];
            var tip = C[p].Tip;
            var c = Own[p];
            if (m.Ghost > 0) return;
            float t = Time.time, power = m.Down ? 0.25f : 0.75f + 0.08f * Mathf.Sin(t * 7f + p);
            g.Puff(Look.Soft, tip, 0.18f, c, power * 0.8f); g.Puff(Look.Soft, tip, 0.032f, Color.Lerp(c, Color.white, 0.6f), power * 1.7f);
            g.Puff(Look.Glint, tip, 0.10f + 0.02f * Mathf.Sin(t * 5f + p), Color.Lerp(c, Color.white, 0.3f), power * 0.8f, 0f, 0f, t * 20f);
            if (sim.Over && sim.Winner == p) { g.Puff(Look.Soft, tip, 0.9f, c, 0.3f); g.Puff(Look.Glint, tip, 0.5f + 0.06f * Mathf.Sin(t * 5f), Color.Lerp(c, Color.white, 0.4f), 0.9f, 0f, 0f, t * 25f); }
            if (m.Casting < 0) return;
            var s = (Spell)m.Casting;
            float k = Mathf.Clamp01((m.F + part) / SpellBook.Of(s).Windup), ease = 1f - (1f - k) * (1f - k);
            c = ColorOf(s, p);
            g.Puff(Look.Soft, tip, 0.25f + 0.45f * k, c, 0.25f + 0.2f * k);
            if (s == Spell.Spark || s == Spell.Blink) return;
            // Its circle writes itself before the wand, another one under their feet, and signs go round between them.
            bool great = s == Spell.Lightning || s == Spell.Vortex;
            g.Circle((int)s, tip + m.Way * 0.25f, m.Way, 0.35f + 0.45f * ease, c, 0.95f, k * 1.25f, t * 60f);
            g.Circle((int)s, tip + m.Way * (0.25f + 0.35f * ease), m.Way, 0.20f + 0.18f * ease, c, 0.9f * k, k * 1.25f, -t * 110f);
            if (great) g.Circle((int)s, tip + m.Way * (0.25f + 0.65f * ease), m.Way, 0.12f + 0.10f * ease, c, 0.9f * k, k * 1.25f, t * 160f);
            g.FloorCircle((int)s, Floor(m.Pos, 0.02f) + Vector3.up * m.Feet.y, great ? 1.5f : 1.2f, c, 0.8f, k * 1.3f, t * -30f);
            Vector3 side = Vector3.Cross(Vector3.up, m.Way).normalized, above = Vector3.Cross(m.Way, side);
            for (int i = 0; i < 7; i++) { float a = i * 0.8976f + t * 2.6f; g.Sign(i * 5 + (int)s, tip + m.Way * 0.1f + (side * Mathf.Sin(a) + above * Mathf.Cos(a)) * (0.5f + 0.5f * ease), 0.075f, c, 1.1f * k); }
            for (int i = 0; i < 2; i++)
            {
                for (int j = 0; j < 14; j++) { float q = j / 13f, a = t * 9f + i * 3.14f + q * 5f; way[j] = tip + (side * Mathf.Sin(a) + above * Mathf.Cos(a)) * (q * 0.55f * k) - m.Way * (q * 0.25f); }
                g.Stream(way, 14, 0.07f, c, 1f, k, i * 0.4f + 0.1f, 1f);
            }
            if (s == Spell.Fireball) g.Puff(Look.Ball, tip + m.Way * 0.1f, 0.05f + 0.22f * k, c, 1f, 0.5f, 0.31f, t * 90f);
            else if (s == Spell.Vortex) g.Puff(Look.Ball, tip + m.Way * 0.1f, 0.05f + 0.20f * k, c, 0.95f, 0.2f, 0.77f, -t * 120f);
            else if (s == Spell.Lightning) g.Puff(Look.Ball, tip, 0.04f + 0.17f * k, c, 1f, 0.9f, 0.5f, t * 300f);
            else g.Puff(Look.Glint, tip, 0.15f + 0.25f * k, Color.Lerp(c, Color.white, 0.4f), k, 0f, 0f, t * 140f);
            if (s != Spell.Lightning) return;
            // Called down out of a circle in the air above.
            var sky = tip + Vector3.up * 1.5f;
            g.Circle((int)s, sky, Vector3.up, 0.5f + 0.7f * ease, c, 0.9f, k * 1.4f, t * 90f);
            int now = Mathf.FloorToInt(t * 24f);
            for (int i = 0; i < 4; i++)
                if ((now * 31 + i * 17) % 10 < 3 + 7 * k) g.Bolt(sky + Quaternion.Euler(0f, R3(now, i + 7, 0f, 360f), 0f) * Vector3.forward * (R3(now, i, 0.3f, 1f) * (0.5f + 0.7f * ease)), tip, now * 3 + i, 1.1f, 0.006f + 0.005f * k, Bolt, 0.4f + 0.3f * k, 1);
        }

        /// <summary>A number that stays the same for one step of time.</summary>
        static float R3(int step, int i, float a, float b) => Mathf.Lerp(a, b, Mathf.Repeat(Mathf.Sin(step * 12.99f + i * 78.23f) * 43758.55f, 1f));

        /// <summary>Smoke has no lamps in its shader, so it gets a bit of the flashes near it here.</summary>
        Color Lit(Vector3 at, Color c)
        {
            float r = 0f, g = 0f, b = 0f;
            foreach (var f in flashes)
            {
                if (f.Life <= 0f) continue;
                float left = 1f - f.Age / f.Life, k = f.Power * left * left / ((f.At - at).sqrMagnitude + 1.5f) * 0.05f;
                r += f.Color.r * k; g += f.Color.g * k; b += f.Color.b * k;
            }
            return new Color(c.r * (1f + r) + r * 0.05f, c.g * (1f + g) + g * 0.05f, c.b * (1f + b) + b * 0.05f, c.a);
        }

        // ---------------------------------------------------------------- cameras

        void Follow(Sim sim, int p, float part, float dt, Vector2 look)
        {
            var m = sim.P[p];
            var cam = cams[p];
            var to = m.Feet - new Vector3(m.Vel.x + m.Shove.x, m.Rise, m.Vel.y + m.Shove.y) * ((1f - part) / 60f);
            // Blinks and corrections from the host slide instead of jumping.
            if (C[p].Fresh || (feet[p] - to).sqrMagnitude > 64f) feet[p] = to;
            float gap = (feet[p] - to).magnitude;
            feet[p] = gap > 0.12f ? Vector3.Lerp(feet[p], to, 1f - Mathf.Exp(-dt * 22f)) : to;
            float yaw = m.Yaw + look.x, pitch = Mathf.Clamp(m.Pitch + look.y, Sight.Lowest, Sight.Highest);

            if (sim.Over)
            {
                // Round the winner, once it has sunk in.
                over += dt * 0.5f;
                float k = Mathf.SmoothStep(0f, 1f, over - 0.35f);
                yaw += k * (m.Down ? 40f : 165f) + over * 9f;
                pitch = Mathf.Lerp(pitch, m.Down ? -24f : -6f, k);
            }
            var neck = feet[p] + Vector3.up * 1.52f;
            var eye = Sight.Eye(feet[p], yaw, pitch);
            // Stone in the way pulls the camera in at once, and lets it out slowly.
            float far = (eye - neck).magnitude;
            pull[p] = pull[p] <= 0f || far < pull[p] ? far : Mathf.Lerp(pull[p], far, 1f - Mathf.Exp(-dt * 6f));
            var line = (eye - neck) / Mathf.Max(far, 0.01f);
            eye = neck + line * Hall.Clear(neck, line, pull[p]);
            lens[p] = Mathf.Lerp(lens[p], sim.Locked ? -7f : m.Frozen > 0 ? -5f : m.Casting == (int)Spell.Lightning ? -4f : 0f, 1f - Mathf.Exp(-dt * 7f));
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Sight.Way(yaw, pitch)));
            // As wide as it takes to see enough to both sides in a narrow window.
            float wide = Mathf.Atan(Mathf.Tan(33f * Mathf.Deg2Rad) / Mathf.Max(0.3f, cam.aspect)) * 2f * Mathf.Rad2Deg;
            cam.fieldOfView = Mathf.Clamp(wide, 54f, 68f) + lens[p];

            var post = posts[p];
            float sore = Mathf.Exp(-Hurt[p] * 4f);
            post.Fringe = 0.08f + 0.6f * sore + (sim.Locked ? 0.25f : 0f);
            post.Vignette = 0.4f + 0.25f * cold[p];
            post.Saturation = m.Down ? 0.45f : 1.12f - 0.25f * cold[p];
            post.Rush = m.Ghost > 0 ? 0.7f : Mathf.MoveTowards(post.Rush, 0f, dt * 3f);
        }

        public Camera Camera(int p) => cams[p];
    }
}
