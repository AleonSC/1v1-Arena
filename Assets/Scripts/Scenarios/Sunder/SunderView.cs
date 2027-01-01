using System.Collections.Generic;
using Foresight;
using Sunder.Sim;
using UnityEngine;

namespace Sunder
{
    /// <summary>
    /// The fight as seen and heard. Tick follows the rules 60 times a second and moves sparks, smoke and stones along; Draw runs for
    /// every picture; Happen shows one event. What energy looks like is in SunderView.Storm.cs.
    /// </summary>
    public sealed partial class SunderView : IPicture<Duel>
    {
        struct Spark { public Vector3 At, Way; public float Age, Life, Size, Drop, Drag; public int Ink; }
        struct Puff { public Vector3 At, Way; public Color Color; public float Age, Life, Size, Grow, Solid, Seed; }
        struct Stone { public Transform At; public Renderer Look; public Vector3 Pos, Way, Axis; public float Turn, Spin, Age, Life, Size; }
        /// <summary>A column on its way down.</summary>
        struct Fall { public int Column; public float Age; public Vector3 Over; }
        /// <summary>A beam that has just ended.</summary>
        struct Rest { public Vector3 A, B; public float Wide, Age; public int Who; }
        struct Mark { public Vector3 At; public float When, Full; }

        static readonly Color Dust = new Color(0.42f, 0.34f, 0.36f), Spray = new Color(0.72f, 0.70f, 0.78f), Bone = new Color(1f, 0.93f, 0.82f);

        readonly Transform root;
        readonly SunderCamera[] eyes = new SunderCamera[2];
        readonly SunderGlow glow;
        readonly SunderStorm storm;
        readonly Renderer[] columns = new Renderer[Basin.Count], stumps = new Renderer[Basin.Count];
        readonly Transform[] feet = new Transform[Basin.Count];
        readonly Mesh dome, sheet;

        readonly Spark[] sparks = new Spark[700];
        readonly Puff[] puffs = new Puff[220];
        readonly Stone[] stones = new Stone[36];
        readonly Rest[] rests = new Rest[2];
        readonly List<Fall> falls = new List<Fall>();
        readonly Material solid, falling;
        int nextSpark, nextPuff, nextStone, standing = -1;
        readonly List<Mark>[] hands = { new List<Mark>(), new List<Mark>(), new List<Mark>(), new List<Mark>() }, kicks = { new List<Mark>(), new List<Mark>(), new List<Mark>(), new List<Mark>() }, paths = { new List<Mark>(), new List<Mark>() };
        readonly float[] aura = new float[2], hitsFor = new float[2];
        Vector3 flashAt;
        Color flashColor;
        float flash, flashReach, time, darker, framed = 99f;
        Color tint = Color.black;

        public readonly SunderFighter[] Figures = new SunderFighter[2];

        /// <summary>For the words on the HUD: what the last call was, whose, and how long ago in seconds. Blows landed in a row.</summary>
        public Ev Call { get; private set; }
        public int Caller { get; private set; }
        public float Called { get; private set; } = 99f;
        public readonly int[] Hits = new int[2];
        public float HitsLeft(int p) => hitsFor[p];
        public Camera Eye(int p) => eyes[p].Camera;

        public SunderView(Transform parent)
        {
            root = new GameObject("Skysunder view").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < 2; i++) eyes[i] = new SunderCamera(root, i);
            for (int i = 0; i < 2; i++) Figures[i] = new SunderFighter(root, i);
            dome = Dome(); sheet = Sheet();
            Thing("Sky", dome, SunderLook.Sky());
            Thing("Water", sheet, SunderLook.Water());
            var holder = SunderLook.Put("Basin", root, SunderLook.Rock(), (r, part, forms) =>
            {
                if (part.StartsWith("Column")) columns[int.Parse(part.Substring(6))] = r;
                else if (part.StartsWith("Stump")) stumps[int.Parse(part.Substring(5))] = r;
            });
            for (int i = 0; i < Basin.Count; i++) // so that each can topple over its foot
            {
                feet[i] = new GameObject("Column " + i).transform;
                feet[i].SetParent(root, false);
                feet[i].position = new Vector3(Basin.Columns[i].X, 0f, Basin.Columns[i].Z);
                if (columns[i] != null) columns[i].transform.SetParent(feet[i], true);
            }
            var rocks = new List<Renderer>();
            var rubble = SunderLook.Put("Rubble", root, SunderLook.Rubble(), (r, part, forms) => rocks.Add(r));
            for (int i = 0; i < stones.Length && rocks.Count > 0; i++)
            {
                var t = new GameObject("Stone").transform;
                t.SetParent(root, false);
                var copy = i < rocks.Count ? rocks[i] : Object.Instantiate(rocks[i % rocks.Count].gameObject, t, false).GetComponent<Renderer>();
                if (i < rocks.Count) SunderLook.Hang(copy, rubble, t);
                SunderLook.Plain(copy, SunderLook.Rubble());
                stones[i] = new Stone { At = t, Look = copy, Life = 0f };
                copy.enabled = false;
            }
            glow = new SunderGlow(root); storm = new SunderStorm(root);
            solid = SunderLook.Rock(); falling = SunderLook.Falling();
        }

        public void Destroy()
        {
            glow.Destroy(); storm.Destroy();
            if (dome != null) Object.Destroy(dome);
            if (sheet != null) Object.Destroy(sheet);
        }

        void Thing(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            SunderLook.Plain(go.AddComponent<MeshRenderer>(), material);
        }

        static Mesh Dome()
        {
            const int round = 32, up = 16;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int y = 0; y <= up; y++)
                for (int x = 0; x <= round; x++)
                {
                    float a = x * 2f * Mathf.PI / round, b = Mathf.Lerp(-0.25f, 0.5f, y / (float)up) * Mathf.PI;
                    v.Add(new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)) * 900f);
                    if (y == up || x == round) continue;
                    int i = y * (round + 1) + x;
                    t.AddRange(new[] { i, i + 1, i + round + 1, i + 1, i + round + 2, i + round + 1 });
                }
            var m = new Mesh { name = "Sky", hideFlags = HideFlags.DontSave };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        /// <summary>The water: finer near the middle, or its colours would swim.</summary>
        static Mesh Sheet()
        {
            const int cells = 24;
            var v = new List<Vector3>(); var t = new List<int>();
            float At(int k) { float u = k * 2f / cells - 1f; return u * Mathf.Abs(u) * 900f; }
            for (int z = 0; z <= cells; z++)
                for (int x = 0; x <= cells; x++)
                {
                    v.Add(new Vector3(At(x), 0f, At(z)));
                    if (z == cells || x == cells) continue;
                    int i = z * (cells + 1) + x;
                    t.AddRange(new[] { i, i + cells + 1, i + 1, i + 1, i + cells + 1, i + cells + 2 });
                }
            var m = new Mesh { name = "Water", hideFlags = HideFlags.DontSave };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        /// <summary>Forget where everyone was: another round, or a jump in time.</summary>
        public void Reset()
        {
            for (int i = 0; i < 2; i++) { Figures[i].Jump(); eyes[i].Jump(); aura[i] = ki[i] = gather[i] = rush[i] = guard[i] = pressed[i] = power[i] = 0f; Hits[i] = 0; hitsFor[i] = 0f; rests[i].Age = 99f; paths[i].Clear(); }
            for (int i = 0; i < 4; i++) { hands[i].Clear(); kicks[i].Clear(); }
            for (int i = 0; i < sparks.Length; i++) sparks[i].Life = 0f;
            for (int i = 0; i < puffs.Length; i++) puffs[i].Life = 0f;
            for (int i = 0; i < bangs.Length; i++) bangs[i].Life = 0f;
            for (int i = 0; i < stones.Length; i++) { stones[i].Life = 0f; if (stones[i].Look != null) stones[i].Look.enabled = false; }
            falls.Clear();
            standing = -1; flash = 0f; darker = 0f; Called = 99f; framed = 99f;
        }

        // ---------------------------------------------------------------- making things

        static Vector3 Any() { var v = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)); return v.sqrMagnitude > 0.01f ? v.normalized : Vector3.up; }

        void Add(Vector3 at, Vector3 way, int ink, float size, float life, float drop = 0f, float drag = 0.03f)
        {
            sparks[nextSpark++ % sparks.Length] = new Spark { At = at, Way = way, Ink = ink, Size = size, Life = life, Drop = drop, Drag = drag };
        }

        /// <summary>A shower of sparks round `way`, or every way if that is nought. Some are in the fighter's other colour.</summary>
        void Shower(Vector3 at, Vector3 way, int n, float speed, int ink, float size = 0.05f, float life = 0.5f, float drop = 9f)
        {
            for (int k = 0; k < n; k++) Add(at, way + Any() * speed * Random.Range(0.25f, 1f), ink < 2 && Random.value < 0.3f ? SunderStorm.Bolt + ink : ink, size * Random.Range(0.6f, 1.4f), life * Random.Range(0.5f, 1.2f), drop);
        }

        void Smoke(Vector3 at, Vector3 way, Color c, float size, float life, float solid = 0.5f, float grow = 1.6f)
        {
            puffs[nextPuff++ % puffs.Length] = new Puff { At = at, Way = way, Color = c, Size = size, Life = life, Solid = solid, Grow = grow, Seed = Random.value };
        }

        void Throw(Vector3 at, Vector3 way, float size, float life)
        {
            int k = nextStone++ % stones.Length;
            var s = stones[k];
            if (s.Look == null) return;
            s.Pos = at; s.Way = way; s.Axis = Any(); s.Spin = Random.Range(120f, 520f); s.Turn = Random.Range(0f, 360f); s.Size = size; s.Age = 0f; s.Life = life;
            stones[k] = s;
        }

        void Light(Vector3 at, Color c, float how, float reach) { if (how < flash) return; flash = how; flashAt = at; flashColor = c; flashReach = reach; }

        /// <summary>For a moment the picture is a single drawn frame. Never often: it would hurt the eyes.</summary>
        void Frame() { if (framed < 2.5f) return; framed = 0f; foreach (var e in eyes) e.Frame(); }

        void Shake(Vector3 at, float how)
        {
            foreach (var e in eyes)
            {
                float far = (e.Camera.transform.position - at).magnitude;
                Fx.Shake(e.Camera, how * Mathf.Clamp01(1.25f - far / 60f));
            }
        }

        /// <summary>Water thrown up.</summary>
        void Fountain(Vector3 at, float how)
        {
            at.y = 0f;
            int n = Mathf.RoundToInt(8f * how) + 3;
            for (int k = 0; k < n; k++)
            {
                float a = Random.value * 6.283f;
                var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Add(at + o * 0.3f * how, o * Random.Range(1f, 4f) * how + Vector3.up * Random.Range(3f, 8f) * Mathf.Sqrt(how), SunderStorm.Pale, 0.04f, Random.Range(0.4f, 0.9f), 15f);
                if (k % 2 == 0) Smoke(at + o * 0.5f * how + Vector3.up * 0.2f, o * 1.5f * how + Vector3.up * Random.Range(1f, 4f) * how, Spray, 0.35f * how, Random.Range(0.4f, 0.8f), 0.32f, 1.8f);
            }
            Wave(at + Vector3.up * 0.04f, Vector3.up, SunderStorm.Pale, 0.4f * how, 3.2f * how, 0.6f);
            if (how > 1f) Set(Act.Splash, at + Vector3.up * 0.03f, Vector3.up, SunderStorm.Pale, Mathf.Min(how, 4f) * 0.8f, 0.3f * how, 0.45f);
        }

        // ---------------------------------------------------------------- what happened

        /// <summary>Show something that happened. Each machine does so by itself, sounds too: the joiner's is ahead of the host's.</summary>
        public void Happen(Duel d, Sim.Event e)
        {
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who;
            var f = d.P[who];
            Color c = SunderLook.Aura(who, f.Form), rival = SunderLook.Aura(other, d.P[other].Form);
            var figure = Figures[who];
            void Play(Sound s, float volume = 1f, float pitch = 1f) => Sfx.PlayLocal(s, volume, pitch);
            void Say() { Call = e.Kind; Caller = who; Called = 0f; }
            float voice = who == 0 ? 0.9f : 1.12f;
            switch (e.Kind)
            {
                case Ev.Swing: Play(Sound.Dash, 0.3f, 1.25f * voice); break;
                case Ev.Smash: Play(Sound.Dash, 0.6f, 0.75f * voice); Wave(e.At, default, who, 0.5f, 1.6f, 0.2f); break;
                case Ev.Hit: case Ev.BigHit: // in the colours of whoever landed it
                    bool big = e.Kind == Ev.BigHit;
                    Play(big ? Sound.SunderSmash : Sound.SunderPunch, big ? 1f : 0.7f, Random.Range(0.92f, 1.08f));
                    Star(e.At, other, big ? 1.45f : 0.62f, big ? 0.42f : 0.22f);
                    Set(Act.Slash, e.At, default, other, big ? 1.9f : 1.15f, 0f, big ? 0.34f : 0.24f);
                    Shower(e.At, f.Vel * 0.12f, big ? 26 : 9, big ? 13f : 7f, other, big ? 0.06f : 0.045f, 0.4f);
                    figure.Flash(Color.Lerp(rival, Color.white, 0.5f), big ? 0.85f : 0.5f);
                    Light(e.At, Color.Lerp(rival, Color.white, 0.3f), big ? 4f : 1.6f, big ? 14f : 7f);
                    if (big)
                    {
                        var along = f.Way.sqrMagnitude > 0.1f ? f.Way : Vector3.up;
                        for (int k = 0; k < 3; k++) Wave(e.At + along * (1.5f * k), along, other, 0.5f, 2.6f - 0.4f * k, 0.5f, 0.045f * k); // the air it is thrown through
                        for (int k = 0; k < 5; k++) Smoke(e.At, Any() * 3f, Color.Lerp(Dust, rival, 0.3f), 0.5f, 0.5f, 0.25f);
                        Frame();
                    }
                    Shake(e.At, big ? 0.5f : 0.16f);
                    Hits[other]++; hitsFor[other] = 1.4f;
                    Hits[who] = 0;
                    break;
                case Ev.Block: Play(Sound.Brace, 0.7f, 1.1f); pressed[who] = 1f; Shower(e.At, default, 8, 6f, other, 0.035f, 0.3f); break;
                case Ev.Parry:
                    Play(Sound.SunderChime, 0.9f, voice); Say();
                    Star(e.At, SunderStorm.White, 1.1f, 0.24f); Set(Act.Ring, e.At, default, who, 0.3f, 2.2f, 0.4f); Wave(e.At, default, who, 0.3f, 3f, 0.35f);
                    Shower(e.At, default, 20, 9f, who); Light(e.At, c, 3f, 10f); Shake(e.At, 0.3f);
                    break;
                case Ev.Break: Play(Sound.Glass, 0.9f, 0.8f); Play(Sound.SunderSmash, 0.8f, 0.9f); Say(); Shower(e.At, default, 34, 11f, who, 0.06f, 0.6f); Star(e.At, who, 1.6f, 0.36f); Set(Act.Splash, e.At, f.Face, who, 1.9f, 0.5f, 0.35f); Shake(e.At, 0.45f); break;
                case Ev.Rush: case Ev.Dash:
                    Play(Sound.Dash, 0.7f, 0.9f * voice);
                    var off = f.Vel.sqrMagnitude > 1f ? f.Vel.normalized : f.Face;
                    Star(e.At, who, 1.2f, 0.3f); Set(Act.Ring, e.At, off, who, 1f, 2.7f, 0.5f); Wave(e.At, off, who, 0.8f, 3.2f, 0.5f);
                    for (int k = 0; k < 4; k++) Smoke(e.At - f.Face * 0.4f, Any() * 2f - f.Face * 2f, Spray, 0.4f, 0.45f, 0.2f);
                    if (f.Pos.y < 2f) Fountain(e.At, 1.2f);
                    break;
                case Ev.Step: Play(Sound.Dash, 0.4f, 1.5f * voice); Ghost(d, who, who); break;
                case Ev.Recover: Play(Sound.Dash, 0.45f, 1.3f * voice); Wave(e.At, default, who, 0.4f, 1.8f, 0.25f); Star(e.At, who, 0.7f, 0.2f); break;
                case Ev.Vanish: case Ev.Appear: Play(Sound.SunderBlink, 0.8f, e.Kind == Ev.Vanish ? voice : 1.2f * voice); Ghost(d, who, who); Wave(e.At, default, who, 1.8f, 0.2f, 0.18f); break;
                case Ev.Counter: Play(Sound.SunderBlink, 1f, 1.4f * voice); Play(Sound.SunderChime, 0.5f, 1.3f); Say(); Ghost(d, who, SunderStorm.White); Wave(e.At, default, who, 0.3f, 2.4f, 0.25f); break;
                case Ev.Bolt: Play(who == 0 ? Sound.SunderEmber : Sound.SunderShard, 0.6f, 1f + 0.05f * f.Form); Star(e.At, who, 0.42f, 0.18f); Set(Act.Splash, e.At, f.Face, who, 0.75f, 0.1f, 0.2f); Wave(e.At + f.Face * 0.3f, f.Face, who, 0.25f, 0.95f, 0.2f); Light(e.At, c, 1.4f, 7f); break;
                case Ev.BoltHit:
                    Play(Sound.SunderPunch, 0.45f, 1.3f);
                    int whose = (e.At - f.Heart).sqrMagnitude < 9f ? other : who; // on the one it hit, or on stone
                    var by = whose == who ? c : rival;
                    Star(e.At, whose, 1.1f, 0.30f); Shower(e.At, default, 10, 7f, whose); Light(e.At, by, 1.8f, 8f);
                    for (int k = 0; k < 3; k++) Smoke(e.At, Any() * 1.4f + Vector3.up, Dust, 0.4f, 0.7f, 0.3f);
                    break;
                case Ev.Return: Play(Sound.SunderChime, 0.8f, 1.2f); Star(e.At, SunderStorm.White, 0.9f, 0.25f); Wave(e.At, default, who, 0.4f, 1.9f, 0.4f); Shower(e.At, default, 14, 6f, who); Light(e.At, c, 2f, 9f); break;
                case Ev.BeamStart:
                    Play(who == 0 ? Sound.SunderFurnace : Sound.SunderLance, 1f, 1f);
                    Star(e.At, who, 1.7f, 0.3f); Wave(e.At, f.Way, who, 0.3f, 4f, 0.4f); Set(Act.Splash, e.At, f.Way, who, 2f, 0.4f, 0.3f);
                    Shake(e.At, 0.5f); Light(e.At, c, 4f, 18f); Frame();
                    break;
                case Ev.BeamHit: Play(Sound.SunderPunch, 0.4f, 0.8f); Shower(e.At, d.P[other].Way * 6f, 10, 11f, other, 0.06f); Star(e.At, other, 1.1f, 0.2f); figure.Flash(rival, 0.6f); Shake(e.At, 0.12f); break;
                case Ev.BeamEnd: break;
                case Ev.Revenge: Play(Sound.SunderChime, 0.8f, 0.7f * voice); Play(Sound.SunderSmash, 0.7f, 1.2f); Say(); Boom(e.At, who, 1.5f, 0.7f); Wave(e.At, default, who, 0.4f, 4.5f, 0.35f); Light(e.At, c, 4f, 14f); figure.Flash(Color.white, 0.8f); break;
                case Ev.Clash: Play(Sound.SunderSmash, 1f, 0.7f); Play(Sound.SunderFurnace, 0.6f); Play(Sound.SunderLance, 0.6f); Star(e.At, SunderStorm.White, 2.6f, 0.4f); Wave(e.At, default, SunderStorm.White, 0.5f, 8f, 0.45f); Shake(e.At, 0.8f); Light(e.At, Bone, 5f, 30f); Frame(); break;
                case Ev.ClashPush: Play(Sound.SunderPunch, 0.35f, 1.1f * voice); Shower(e.At, d.P[who].Way * 9f, 9, 12f, who, 0.06f); Wave(e.At, d.P[who].Way.sqrMagnitude > 0.1f ? d.P[who].Way : Vector3.up, who, 0.6f, 3f, 0.25f); Shake(e.At, 0.12f); break;
                case Ev.ClashWon:
                    Play(Sound.Explode, 1f, 0.9f); Play(Sound.SunderSmash, 1f, 0.7f); Say();
                    Blast(e.At, who, 1.3f); Frame();
                    break;
                case Ev.Gather: break; // see Tick
                case Ev.Ready: Play(Sound.SunderReady, 0.8f, voice); Wave(e.At, default, who, 0.3f, 2.4f, 0.5f); Set(Act.Ring, e.At, Vector3.up, who, 0.3f, 2.8f, 0.6f); break;
                case Ev.Tired: Play(Sound.Empty, 0.6f, 0.7f); Say(); break;
                case Ev.Ascend: Play(Sound.SunderRise, 1f, who == 0 ? 0.94f : 1.06f); Say(); break;
                case Ev.Ascended:
                    Play(Sound.SunderBurst, 1f, who == 0 ? 0.92f : 1.08f); Play(Sound.Explode, 0.6f, 0.8f);
                    c = SunderLook.Aura(who, f.Form);
                    figure.Flash(Color.Lerp(c, Color.white, 0.75f), 1.3f);
                    Boom(e.At, who, 2.4f, 1.1f); Wave(e.At, default, SunderStorm.White, 0.5f, 7f, 0.5f); Wave(e.At, Vector3.up, who, 0.5f, 10f, 0.8f); Wave(e.At, new Vector3(0.5f, 1f, 0.2f), who, 0.8f, 5f, 0.7f);
                    Shower(e.At, Vector3.up * 2f, 60, 15f, who, 0.07f, 1f, who == 0 ? 3f : 1f);
                    Frame();
                    for (int k = 0; k < 14; k++) Smoke(e.At + Any() * 0.6f, Any() * 5f, Color.Lerp(who == 0 ? Dust : Spray, c, 0.25f), 0.7f, 0.9f, 0.3f, 2.4f);
                    if (f.Pos.y < 9f) Fountain(f.Pos, 2.6f - f.Pos.y * 0.15f);
                    Light(e.At, c, 7f, 32f); Shake(e.At, 0.9f);
                    break;
                case Ev.Unleash: Play(Sound.SunderRise, 1f, who == 0 ? 0.7f : 1.3f); Say(); break;
                case Ev.Erupt: Frame(); Erupt(e.At, who); Play(Sound.Explode, 1f, 0.7f); Play(Sound.SunderFurnace, 1f, 0.8f); break;
                case Ev.Swirl: Play(Sound.SunderSwirl, 1f); Wave(e.At, default, who, 1f, Rules.SwirlRadius, 0.6f); Wave(e.At, Vector3.up, who, 1f, Rules.SwirlRadius, 0.6f); break;
                case Ev.Burst: Play(Sound.Explode, 0.9f, 1.2f); Play(Sound.SunderShard, 1f, 0.6f); Play(Sound.Splash, 0.9f, 0.8f); Blast(e.At, who, 1.5f); Frame(); for (int k = 0; k < 24; k++) Smoke(e.At + Any() * 1.5f, Any() * 9f, Spray, 0.8f, 0.9f, 0.4f, 2.2f); break;
                case Ev.Crash:
                    Play(Sound.SunderSmash, 0.9f, 0.7f); Play(Sound.Splash, 1f, 0.8f);
                    Fountain(e.At, 2.4f); Wave(e.At + Vector3.up * 0.1f, Vector3.up, SunderStorm.White, 0.5f, 7f, 0.5f); Star(e.At + Vector3.up * 0.4f, other, 1.5f, 0.35f);
                    for (int k = 0; k < 7; k++) Throw(e.At + Any() * 0.4f, Any() * 5f + Vector3.up * Random.Range(5f, 11f), Random.Range(0.18f, 0.42f), 1.6f);
                    Shake(e.At, 0.7f);
                    break;
                case Ev.Splash: if (Random.value < 0.4f) Play(Sound.Splash, 0.2f, 1.4f); Fountain(e.At, 0.8f); break;
                case Ev.Column: Topple(d, e.Who, e.At); Play(Sound.Collapse, 1f, 0.85f); Play(Sound.StoneHit, 1f, 0.8f); break;
                case Ev.Shell: Play(Sound.StoneHit, 0.7f, 1.5f); Wave(e.At, default, who, 0.6f, 1.7f, 0.25f); Shower(e.At, default, 12, 6f, SunderStorm.Bolt + who); figure.Flash(new Color(1f, 0.9f, 0.6f), 0.5f); break;
                case Ev.Mirror: Play(Sound.SunderChime, 0.35f, 1.6f); Wave(e.At, default, who, 2.6f, 1.2f, 0.4f); break;
                case Ev.Ko: Play(Sound.SunderSmash, 1f, 0.6f); Play(Sound.Explode, 0.8f, 0.8f); figure.Flash(Color.white, 1.5f); Blast(e.At, other, 1f); Frame(); break;
            }
        }

        /// <summary>Streaks left behind by whoever has just gone.</summary>
        void Ghost(Duel d, int who, int ink)
        {
            var at = Figures[who].Heart;
            for (int k = 0; k < 14; k++) Add(at + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-1f, 0.8f), Random.Range(-0.35f, 0.35f)), d.P[who].Vel * 0.3f + Vector3.up * Random.Range(1f, 5f), ink, Random.Range(0.04f, 0.10f), Random.Range(0.15f, 0.3f), 0f, 0.1f);
            Set(Act.Slash, at, default, ink, 1.5f, 0f, 0.26f);
        }

        void Blast(Vector3 at, int ink, float how)
        {
            var c = SunderLook.Of(ink, Figures[ink].Paint).Flare;
            Boom(at, ink, 2.7f * how);
            Wave(at, default, SunderStorm.White, how, 8f * how, 0.5f); Wave(at, Vector3.up, ink, how, 11f * how, 0.8f); Wave(at, Any(), ink, how, 8f * how, 0.7f);
            Shower(at, default, Mathf.RoundToInt(50f * how), 20f * how, ink, 0.07f, 0.9f, 6f);
            for (int k = 0; k < 12; k++) Smoke(at + Any() * how, Any() * 6f * how, Color.Lerp(Dust, c, 0.3f), 0.9f * how, Random.Range(0.6f, 1.3f), 0.3f, 2f);
            Light(at, c, 7f, 36f * how); Shake(at, 0.9f);
            if (at.y < 7f) Fountain(at, 3.4f * how - at.y * 0.3f);
        }

        void Erupt(Vector3 at, int ink)
        {
            Blast(at + Vector3.up * 1.5f, ink, 1.5f);
            Fountain(at, 5f);
            for (int k = 0; k < 18; k++)
            {
                float a = Random.value * 6.283f, r = Random.Range(1f, Rules.EruptRadius);
                var o = new Vector3(Mathf.Cos(a) * r, 0.2f, Mathf.Sin(a) * r);
                Throw(at + o, o * 0.9f + Vector3.up * Random.Range(16f, 34f), Random.Range(0.4f, 1.3f), 3f);
                Smoke(at + o, o * 0.5f + Vector3.up * Random.Range(4f, 16f), Color.Lerp(Dust, Color.black, 0.4f), 2.2f, Random.Range(1f, 2f), 0.55f, 2f);
            }
            Shake(at, 1f);
        }

        void Topple(Duel d, int column, Vector3 at)
        {
            if (column < 0 || column >= Basin.Count) return;
            var col = Basin.Columns[column];
            var foot = new Vector3(col.X, 0f, col.Z);
            // Away from whatever went through it.
            Vector3 over = foot - new Vector3(at.x, 0f, at.z);
            for (int i = 0; i < 2; i++) if ((d.P[i].Heart - at).sqrMagnitude < 16f && d.P[i].Vel.sqrMagnitude > 4f) over = new Vector3(d.P[i].Vel.x, 0f, d.P[i].Vel.z);
            if (over.sqrMagnitude < 0.01f) over = Vector3.right;
            falls.Add(new Fall { Column = column, Over = over.normalized });
            at.y = Mathf.Clamp(at.y, 0.5f, col.High);
            for (int k = 0; k < 14; k++)
            {
                var o = Any();
                Throw(at + o * col.Radius * 0.7f, o * 7f + over.normalized * 6f + Vector3.up * 4f, Random.Range(0.5f, 1.4f), 2.6f);
                Smoke(at + o * col.Radius, o * 4f, Dust, 1.4f, Random.Range(0.8f, 1.8f), 0.55f, 1.9f);
            }
            Shower(at, over.normalized * 5f, 24, 11f, SunderStorm.Bolt, 0.05f, 0.6f);
            Shake(at, 0.6f);
        }

        // ---------------------------------------------------------------- the joiner's picture, when the host knows better

        readonly Vector3[] marked = new Vector3[2];
        readonly int[] leaps = new int[2];

        void IPicture<Duel>.Mark(Duel before, Duel now, float blend) { for (int i = 0; i < 2; i++) { marked[i] = now.P[i].Pos; leaps[i] = now.P[i].Leaps; } }

        void IPicture<Duel>.Settle(Duel before, Duel now, float blend)
        {
            for (int i = 0; i < 2; i++)
            {
                var by = now.P[i].Pos - marked[i];
                if (now.P[i].Leaps == leaps[i] && by.sqrMagnitude < 25f) Figures[i].Corrected(by);
            }
        }

        void IPicture<Duel>.Fade(float left) { } // the figures do that by themselves, step by step

        // ---------------------------------------------------------------- 60 times a second

        public void Tick(Duel d)
        {
            const float dt = Rules.Frame;
            for (int i = 0; i < 2; i++) Figures[i].Tick(d);
            for (int i = 0; i < 2; i++) if (hitsFor[i] > 0f && (hitsFor[i] -= dt) <= 0f) Hits[i] = 0;
            flash = Mathf.Max(0f, flash - flash * 0.12f - 0.02f);
            for (int i = 0; i < sparks.Length; i++)
            {
                if (sparks[i].Life <= 0f) continue;
                if ((sparks[i].Age += dt) >= sparks[i].Life) { sparks[i].Life = 0f; continue; }
                sparks[i].Way *= 1f - sparks[i].Drag; sparks[i].Way.y -= sparks[i].Drop * dt;
                sparks[i].At += sparks[i].Way * dt;
                if (sparks[i].At.y < 0f) sparks[i].Life = 0f;
            }
            for (int i = 0; i < puffs.Length; i++)
            {
                if (puffs[i].Life <= 0f) continue;
                if ((puffs[i].Age += dt) >= puffs[i].Life) { puffs[i].Life = 0f; continue; }
                puffs[i].Way *= 0.94f; puffs[i].At += puffs[i].Way * dt;
            }
            for (int i = 0; i < stones.Length; i++)
            {
                var s = stones[i];
                if (s.Life <= 0f) continue;
                s.Age += dt; s.Way.y -= 20f * dt; s.Way *= 0.995f; s.Pos += s.Way * dt; s.Turn += s.Spin * dt;
                if (s.Pos.y < -0.4f) { if (s.Size > 0.35f) Fountain(s.Pos, 0.6f + s.Size * 0.5f); s.Life = 0f; }
                if (s.Age > s.Life) s.Life = 0f;
                stones[i] = s;
            }
            for (int i = falls.Count - 1; i >= 0; i--)
            {
                var l = falls[i];
                l.Age += dt; falls[i] = l;
                var col = Basin.Columns[l.Column];
                if (l.Age < 1.9f && Random.value < 0.6f) Smoke(new Vector3(col.X, Random.Range(0.3f, 2.5f), col.Z) + Any() * col.Radius + l.Over * l.Age * l.Age * col.High * 0.22f, Any() * 2f + Vector3.up, Dust, 1.6f, 1.4f, 0.5f, 1.7f);
                if (l.Age >= 1.25f && l.Age - dt < 1.25f) // it hits the water
                    for (float k = 0.2f; k < 1f; k += 0.16f) { var p = new Vector3(col.X, 0f, col.Z) + l.Over * col.High * k; Fountain(p, 2.4f); Shake(p, 0.25f); }
                if (l.Age > 2.6f) falls.RemoveAt(i);
            }
            for (int i = 0; i < 2; i++) { rests[i].Age += dt; Alive(d, i); }
            TickStorm(d, dt);
            Zone(d);
        }

        /// <summary>What each gives off all the time: its aura, embers or bubbles, and what a beam throws up.</summary>
        void Alive(Duel d, int i)
        {
            var f = d.P[i];
            Color c = SunderLook.Aura(i, f.Form);
            float want = 0.05f + 0.13f * f.Form + (f.Form == Rules.Top ? 0.12f : 0f);
            if (f.St == St.Gather) want += Mathf.Clamp01(f.F / 14f) * 0.9f;
            if (f.St == St.Dash || f.St == St.Rush || f.St == St.Chase) want += 0.55f;
            if (f.St == St.Beam || f.St == St.Clash || f.St == St.Aim && f.Charge > 0f) want += 0.5f;
            if (f.St == St.Smash && f.Dur == 0) want += 0.5f * f.Charge;
            if (f.St == St.Ascend) want += f.F < Rules.AscendAt ? 1.1f * f.F / Rules.AscendAt : 1.1f;
            if (f.St == St.Unleash) want += 0.9f;
            if (f.St == St.Ko || f.Hidden) want = 0f;
            aura[i] = Mathf.Lerp(aura[i], want, 0.12f);
            if (d.Star >= 0 && d.Star != i) return;

            var heart = f.Heart;
            if (Random.value < aura[i] * 0.9f)
            {
                var at = heart + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-1f, 0.6f), Random.Range(-0.6f, 0.6f));
                Add(at, Vector3.up * (i == 0 ? Random.Range(1.5f, 4f) : Random.Range(0.6f, 2f)) + Any() * 0.6f, Random.value < 0.4f ? SunderStorm.Bolt + i : i, Random.Range(0.015f, 0.035f), Random.Range(0.5f, 1.1f), -1.5f);
            }
            if (f.St == St.Gather && f.F >= Rules.GatherStart)
            {
                if ((f.F - Rules.GatherStart) % 58 == 0) Sfx.PlayLocal(Sound.SunderGather, 0.7f, i == 0 ? 0.85f : 1.15f);
                if (f.Pos.y < 6f && f.F % 5 == 0) Fountain(f.Pos + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)), 0.7f);
            }
            if (f.St == St.Ascend && f.Pos.y < 14f && f.F % 6 == 0) Throw(new Vector3(f.Pos.x + Random.Range(-4f, 4f), 0.1f, f.Pos.z + Random.Range(-4f, 4f)), Vector3.up * Random.Range(6f, 11f), Random.Range(0.12f, 0.35f), 1.4f); // stones lift off the bed
            if ((f.St == St.Flung || f.St == St.Ko) && f.Vel.sqrMagnitude > 150f && d.Tick % 2 == 0) Smoke(heart, Any(), Color.Lerp(Dust, Spray, 0.5f), 0.45f, 0.6f, 0.28f);
            if (f.Burning > 0 && d.Tick % 2 == 0) Add(heart + Any() * 0.5f, Vector3.up * 2.5f + f.Vel * 0.3f, SunderStorm.Bolt, 0.07f, 0.4f, -3f);

            if (d.Beaming(i) && f.Beam > 0.5f)
            {
                Vector3 from = d.Mouth(i), end = from + f.Way * f.Beam;
                rests[i] = new Rest { A = from, B = end, Wide = d.Width(i), Who = i };
                Shower(from + f.Way * Random.Range(0f, f.Beam), f.Way * 18f, 2, 5f, i, 0.05f, 0.35f, i == 0 ? -2f : 4f);
                if (!d.Locked)
                {
                    Shower(end, -f.Way * 5f, 3, 9f, i, 0.06f, 0.4f);
                    if (end.y < 0.4f) { Fountain(end, 1.7f); Smoke(end, Vector3.up * 6f, Spray, 1.1f, 1.1f, 0.4f, 2f); }
                    else if (Basin.At(d.Standing, end + f.Way * 0.3f, 0.1f) >= 0 && d.Tick % 2 == 0) { Smoke(end, -f.Way * 3f + Any() * 2f, Dust, 0.9f, 0.9f, 0.5f); Throw(end, -f.Way * 7f + Any() * 5f, Random.Range(0.2f, 0.5f), 1.6f); }
                }
                foreach (var e in eyes) Fx.Shake(e.Camera, 0.035f);
            }
        }

        void Zone(Duel d)
        {
            if (d.Zone < 0 || d.Star >= 0) return;
            var c = SunderLook.Aura(d.Zone, d.P[d.Zone].Form);
            if (d.Zone == 0)
            {
                float near = Mathf.Clamp01(d.ZoneT / (float)Rules.EruptAt);
                if (d.ZoneT < Rules.EruptAt)
                {
                    float a = Random.value * 6.283f, r = Rules.EruptRadius * Mathf.Sqrt(Random.value);
                    var p = d.ZoneAt + new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r);
                    Add(p, Vector3.up * Random.Range(2f, 9f) * near, Random.value < 0.4f ? SunderStorm.Bolt : 0, 0.04f, 0.8f, -2f);
                    if (d.Tick % 3 == 0) Smoke(p, Vector3.up * (1f + 5f * near), Spray, 0.8f, 1.1f, 0.25f + 0.2f * near, 2f);
                    if (d.ZoneT > Rules.EruptFollow && d.Tick % 4 == 0) { Fountain(p, 1.1f); Throw(p, Vector3.up * Random.Range(4f, 9f), 0.2f, 1f); }
                }
                else for (int k = 0; k < 6; k++)
                {
                    float a = Random.value * 6.283f, r = Rules.EruptRadius * Random.value * 0.7f;
                    Add(d.ZoneAt + new Vector3(Mathf.Cos(a) * r, 0.5f, Mathf.Sin(a) * r), Vector3.up * Random.Range(18f, 44f) + Any() * 4f, Random.value < 0.4f ? SunderStorm.Bolt : 0, 0.10f, 0.9f, 14f);
                }
                foreach (var e in eyes) Fx.Shake(e.Camera, d.ZoneT > Rules.EruptAt ? 0.08f : 0.03f * near);
                return;
            }
            float full = Mathf.Clamp01((d.ZoneT - Rules.UnleashShow) / 14f), wide = d.ZoneT < Rules.SwirlAt ? 3f : Rules.SwirlRadius;
            if (d.Tick % 3 == 0) { var o = Any() * wide * 0.7f; Smoke(d.ZoneAt + o, Vector3.Cross(Vector3.up, o) * 1.4f - o * 0.8f, Spray, 1.1f, 0.7f, 0.22f * full); }
            if (d.ZoneAt.y < 9f && d.Tick % 5 == 0) Fountain(d.ZoneAt + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f)), 1.5f);
        }

        // ---------------------------------------------------------------- every picture

        /// <summary>Where a blast is gathered: before the furnace door, or in the hand that throws.</summary>
        Vector3 Palm(int i) => i == 0 ? Figures[0].ChestAt + Figures[0].Front * 0.22f : Figures[1].Hand(0);

        /// <summary>t: how far it is from the last step to the next, 0 to 1. seconds: how long since the last picture.</summary>
        public void Draw(Duel d, float t, float seconds)
        {
            time += seconds; Called += seconds; framed += seconds;
            for (int i = 0; i < 2; i++) Figures[i].Draw(d, t, time);
            foreach (var e in eyes) e.Draw(d, Figures, t, seconds);

            if (standing != d.Standing) // told by the state itself, so that nothing depends on having seen the event
            {
                standing = d.Standing;
                for (int i = 0; i < Basin.Count; i++) if (stumps[i] != null) stumps[i].enabled = (standing & 1 << i) == 0;
            }
            for (int i = 0; i < Basin.Count; i++)
            {
                if (columns[i] == null) continue;
                int k = falls.FindIndex(l => l.Column == i);
                bool up = (standing & 1 << i) != 0;
                if (columns[i].enabled != (up || k >= 0)) columns[i].enabled = up || k >= 0;
                var stone = k >= 0 ? falling : solid;
                if (columns[i].sharedMaterial != stone) columns[i].sharedMaterial = stone;
                if (k < 0) { if (feet[i].localRotation != Quaternion.identity) { feet[i].localRotation = Quaternion.identity; feet[i].position = new Vector3(Basin.Columns[i].X, 0f, Basin.Columns[i].Z); } continue; }
                // It leans, goes over faster and faster, and sinks.
                float a = falls[k].Age, down = 88f * Mathf.Pow(Mathf.Clamp01(a / 1.25f), 2.4f);
                feet[i].localRotation = Quaternion.AngleAxis(down, Vector3.Cross(Vector3.up, falls[k].Over));
                feet[i].position = new Vector3(Basin.Columns[i].X, -Mathf.Max(0f, a - 1.25f) * Basin.Columns[i].Radius * 2.2f - 0.5f * Mathf.Clamp01(a), Basin.Columns[i].Z);
            }
            for (int i = 0; i < stones.Length; i++)
            {
                var s = stones[i];
                if (s.Look == null) continue;
                bool on = s.Life > 0f;
                if (s.Look.enabled != on) s.Look.enabled = on;
                if (!on) continue;
                s.At.position = s.Pos + s.Way * (t * Rules.Frame);
                s.At.rotation = Quaternion.AngleAxis(s.Turn, s.Axis);
                s.At.localScale = Vector3.one * (s.Size * Mathf.Clamp01((s.Life - s.Age) * 4f));
            }

            glow.Begin();
            for (int i = 0; i < puffs.Length; i++) // first what hides, then what shines over it
            {
                var p = puffs[i];
                if (p.Life <= 0f) continue;
                float u = p.Age / p.Life, fade = Mathf.Clamp01(u * 9f) * (1f - u) * (1f - u);
                float solid = p.Solid * fade;
                if (solid > 0.002f) // to the shader, something that covers nothing is light
                    glow.Cloud(p.At + p.Way * (t * Rules.Frame), p.Size * (1f + p.Grow * (1f - (1f - u) * (1f - u))), Shaded(p.Color, p.At), p.Seed, u, solid);
            }
            for (int i = 0; i < 2; i++) DrawTrails(d, i);
            glow.End();
            DrawStorm(d, t);

            Lamps(d);
            darker = Mathf.MoveTowards(darker, d.Star >= 0 ? 0.72f : 0f, seconds * (d.Star >= 0 ? 7f : 3.5f));
            if (d.Star >= 0) tint = Color.Lerp(SunderLook.Aura(d.Star, d.P[d.Star].Form), Color.white, 0.25f);
            for (int i = 0; i < 2; i++)
            {
                var f = d.P[i];
                SunderLook.Water().SetVector(i == 0 ? "_Wake0" : "_Wake1", new Vector4(Figures[i].Heart.x, Figures[i].Heart.z, Mathf.Max(0f, f.Pos.y), f.Hidden ? 0f : Mathf.Clamp01(0.25f + f.Vel.magnitude / 26f + aura[i] * 0.5f)));
            }
            SunderLook.Set(time, d.Standing, darker, tint);
        }

        /// <summary>Smoke has no light of its own: the sun on one side, and whatever has just gone off.</summary>
        Color Shaded(Color c, Vector3 at)
        {
            float near = flash > 0.05f ? Mathf.Clamp01(1f - (at - flashAt).magnitude / flashReach) * Mathf.Min(flash, 2f) * 0.16f : 0f;
            return Color.Lerp(c * 0.92f, flashColor, near);
        }

        // ---- ribbons behind fists, feet and whoever flies fast

        void DrawTrails(Duel d, int i)
        {
            var f = d.P[i];
            var c = SunderLook.Aura(i, f.Form);
            var figure = Figures[i];
            bool hitting = f.St == St.Strike && f.F >= Rules.StrikeAt[f.Combo] - 4 && f.F <= Rules.StrikeAt[f.Combo] + 5 || f.St == St.Smash && f.Dur != 0 && f.F >= Rules.SmashAt - 5 && f.F <= Rules.SmashAt + 7
                || f.St == St.Chase && f.F >= Rules.ChaseHit - 3 && f.F <= Rules.ChaseHit + 7;
            bool both = f.St == St.Strike && f.Combo == 4 || f.St == St.Chase || f.St == St.Smash && Duel.Low(f), first = f.St != St.Strike || f.Combo % 2 == 0;
            bool foot = i == 1 && (f.St != St.Strike || f.Combo >= 2);
            for (int k = 0; k < 2; k++)
            {
                bool mine = hitting && (both && i == 0 || first == (k == 0));
                Follow(hands[i * 2 + k], figure.Hand(k), mine && !foot, 0.13f, 0.16f, c, 1.5f);
                Follow(kicks[i * 2 + k], figure.Foot(k), mine && foot, 0.15f, 0.16f, c, 1.5f);
            }
            bool fast = !f.Hidden && (f.St == St.Dash || f.St == St.Rush || f.St == St.Flung || f.St == St.Step || f.St == St.Ko);
            Follow(paths[i], figure.Heart, fast && f.Vel.sqrMagnitude > 200f, f.Helpless ? 0.3f : 0.42f, 0.3f, f.Helpless ? Bone : c, f.Helpless ? 0.35f : 0.75f);
        }

        void Follow(List<Mark> marks, Vector3 at, bool on, float wide, float keep, Color c, float bright)
        {
            while (marks.Count > 0 && time - marks[0].When > keep) marks.RemoveAt(0);
            if (marks.Count > 0 && (marks[marks.Count - 1].At - at).sqrMagnitude > 90f) marks.Clear(); // it jumped
            if (on || marks.Count > 0) marks.Add(new Mark { At = at, When = time, Full = on ? 1f : 0f });
            if (marks.Count > 90) marks.RemoveAt(0);
            for (int k = 1; k < marks.Count; k++)
            {
                Mark a = marks[k - 1], b = marks[k];
                if (a.Full <= 0f && b.Full <= 0f || (b.At - a.At).sqrMagnitude < 1e-6f) continue;
                Vector3 way = b.At - a.At, before = k > 1 ? b.At - marks[k - 2].At : way, after = k + 1 < marks.Count ? marks[k + 1].At - a.At : way;
                float u = 1f - (time - a.When) / keep, v = 1f - (time - b.When) / keep;
                glow.Strip(a.At, b.At, before, after, wide * (0.25f + 0.75f * u), wide * (0.25f + 0.75f * v), Mathf.Max(0f, u) * a.Full, Mathf.Max(0f, v) * b.Full, c, bright);
            }
        }

        void Lamps(Duel d)
        {
            for (int i = 0; i < 2; i++)
            {
                var f = d.P[i];
                float how = f.Hidden ? 0f : 0.3f + 2f * aura[i];
                SunderLook.Light(i, Figures[i].Heart + Figures[i].Front * 0.5f, 7f + 5f * aura[i], SunderLook.Aura(i, f.Form), how);
            }
            SunderLook.Light(2, flashAt, Mathf.Max(1f, flashReach), flashColor, flash);
            Color c = Color.black; Vector3 at = Vector3.down * 50f; float strong = 0f, reach = 1f;
            if (d.Zone >= 0) { c = SunderLook.Aura(d.Zone, d.P[d.Zone].Form); at = d.ZoneAt + Vector3.up * 2f; bool off = d.Zone == 0 && d.ZoneT >= Rules.EruptAt; strong = off ? 6f : 1.8f; reach = off ? 45f : 20f; }
            else if (d.Locked) { c = Bone; at = d.Meeting; strong = 4f; reach = 32f; }
            else for (int i = 0; i < 2; i++) if (d.Beaming(i) && d.P[i].Beam > 1f) { c = SunderLook.Aura(i, d.P[i].Form); at = d.Mouth(i) + d.P[i].Way * d.P[i].Beam; strong = 3.5f; reach = 22f; }
            SunderLook.Light(3, at, reach, c, strong);
        }
    }
}
