using System.Collections.Generic;
using Foresight;
using Sunder.Sim;
using UnityEngine;

namespace Sunder
{
    /// <summary>
    /// The fight as seen and heard. Tick follows the rules 60 times a second and moves sparks, smoke and stones along; Draw runs for
    /// every picture; Happen shows one event.
    /// </summary>
    public sealed class SunderView : IPicture<Duel>
    {
        struct Spark { public Vector3 At, Way; public Color Color; public float Age, Life, Size, Drop, Drag, Bright; public int Kind; }
        struct Puff { public Vector3 At, Way; public Color Color; public float Age, Life, Size, Grow, Solid, Seed; }
        /// <summary>Something that spreads and fades. Way: what it lies across, nought: it faces you.</summary>
        struct Wave { public Vector3 At, Way; public Color Color; public float Age, Life, From, To, Bright, Seed; public int Kind; }
        struct Stone { public Transform At; public Renderer Look; public Vector3 Pos, Way, Axis; public float Turn, Spin, Age, Life, Size; }
        /// <summary>A column on its way down.</summary>
        struct Fall { public int Column; public float Age; public Vector3 Over; }
        /// <summary>A beam that has just ended.</summary>
        struct Rest { public Vector3 A, B; public float Wide, Age; public int Who; }
        struct Mark { public Vector3 At; public float When, Full; }

        static readonly Color Dust = new Color(0.42f, 0.34f, 0.36f), Spray = new Color(0.72f, 0.70f, 0.78f), Hot = new Color(1f, 0.62f, 0.25f), Bone = new Color(1f, 0.93f, 0.82f);

        readonly Transform root;
        readonly SunderCamera[] eyes = new SunderCamera[2];
        readonly SunderGlow glow;
        readonly Renderer[] columns = new Renderer[Basin.Count], stumps = new Renderer[Basin.Count];
        readonly Transform[] feet = new Transform[Basin.Count];
        readonly Mesh dome, sheet;

        readonly Spark[] sparks = new Spark[700];
        readonly Puff[] puffs = new Puff[220];
        readonly Wave[] waves = new Wave[70];
        readonly Stone[] stones = new Stone[36];
        readonly Rest[] rests = new Rest[2];
        readonly List<Fall> falls = new List<Fall>();
        readonly Material solid, falling;
        int nextSpark, nextPuff, nextWave, nextStone, standing = -1;
        readonly List<Mark>[] hands = { new List<Mark>(), new List<Mark>(), new List<Mark>(), new List<Mark>() }, kicks = { new List<Mark>(), new List<Mark>(), new List<Mark>(), new List<Mark>() }, paths = { new List<Mark>(), new List<Mark>() };
        readonly float[] aura = new float[2], hitsFor = new float[2];
        Vector3 flashAt;
        Color flashColor;
        float flash, flashReach, time, darker;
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
            glow = new SunderGlow(root);
            solid = SunderLook.Rock(); falling = SunderLook.Falling();
        }

        public void Destroy()
        {
            glow.Destroy();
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
            for (int i = 0; i < 2; i++) { Figures[i].Jump(); eyes[i].Jump(); aura[i] = 0f; Hits[i] = 0; hitsFor[i] = 0f; rests[i].Age = 99f; paths[i].Clear(); }
            for (int i = 0; i < 4; i++) { hands[i].Clear(); kicks[i].Clear(); }
            for (int i = 0; i < sparks.Length; i++) sparks[i].Life = 0f;
            for (int i = 0; i < puffs.Length; i++) puffs[i].Life = 0f;
            for (int i = 0; i < waves.Length; i++) waves[i].Life = 0f;
            for (int i = 0; i < stones.Length; i++) { stones[i].Life = 0f; if (stones[i].Look != null) stones[i].Look.enabled = false; }
            falls.Clear();
            standing = -1; flash = 0f; darker = 0f; Called = 99f;
        }

        // ---------------------------------------------------------------- making things

        static Vector3 Any() { var v = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)); return v.sqrMagnitude > 0.01f ? v.normalized : Vector3.up; }

        void Add(Vector3 at, Vector3 way, Color c, float size, float life, float bright = 1f, float drop = 0f, float drag = 0.03f, int kind = SunderGlow.Soft)
        {
            sparks[nextSpark++ % sparks.Length] = new Spark { At = at, Way = way, Color = c, Size = size, Life = life, Bright = bright, Drop = drop, Drag = drag, Kind = kind };
        }

        /// <summary>A shower of sparks round `way`, or every way if that is nought.</summary>
        void Shower(Vector3 at, Vector3 way, int n, float speed, Color c, float size = 0.05f, float life = 0.5f, float drop = 9f)
        {
            for (int k = 0; k < n; k++) Add(at, way + Any() * speed * Random.Range(0.25f, 1f), Color.Lerp(c, Color.white, Random.value * 0.4f), size * Random.Range(0.6f, 1.4f), life * Random.Range(0.5f, 1.2f), 2.2f, drop);
        }

        void Smoke(Vector3 at, Vector3 way, Color c, float size, float life, float solid = 0.5f, float grow = 1.6f)
        {
            puffs[nextPuff++ % puffs.Length] = new Puff { At = at, Way = way, Color = c, Size = size, Life = life, Solid = solid, Grow = grow, Seed = Random.value };
        }

        void Ripple(Vector3 at, Vector3 way, Color c, float from, float to, float life, float bright = 1f, int kind = SunderGlow.Ring)
        {
            waves[nextWave++ % waves.Length] = new Wave { At = at, Way = way, Color = c, From = from, To = to, Life = life, Bright = bright, Kind = kind, Seed = Random.value };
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
                Add(at + o * 0.3f * how, o * Random.Range(1f, 4f) * how + Vector3.up * Random.Range(3f, 8f) * Mathf.Sqrt(how), Spray, 0.07f, Random.Range(0.4f, 0.9f), 0.55f, 15f);
                if (k % 2 == 0) Smoke(at + o * 0.5f * how + Vector3.up * 0.2f, o * 1.5f * how + Vector3.up * Random.Range(1f, 4f) * how, Spray, 0.35f * how, Random.Range(0.4f, 0.8f), 0.32f, 1.8f);
            }
            Ripple(at + Vector3.up * 0.04f, Vector3.up, Spray, 0.4f * how, 3.2f * how, 0.6f, 0.5f);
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
                case Ev.Smash: Play(Sound.Dash, 0.6f, 0.75f * voice); Ripple(e.At, default, c, 0.5f, 1.6f, 0.2f, 0.7f); break;
                case Ev.Hit: case Ev.BigHit:
                    bool big = e.Kind == Ev.BigHit;
                    Play(big ? Sound.SunderSmash : Sound.SunderPunch, big ? 1f : 0.7f, Random.Range(0.92f, 1.08f));
                    Ripple(e.At, default, Bone, 0.1f, big ? 1.9f : 0.8f, big ? 0.16f : 0.1f, big ? 2.4f : 1.6f, SunderGlow.Glint);
                    Ripple(e.At, default, rival, 0.2f, big ? 2.6f : 1f, big ? 0.3f : 0.18f, big ? 1.2f : 0.7f);
                    Shower(e.At, f.Vel * 0.12f, big ? 26 : 9, big ? 13f : 7f, Color.Lerp(rival, Hot, 0.35f), big ? 0.06f : 0.045f, 0.4f);
                    figure.Flash(Color.Lerp(rival, Color.white, 0.5f), big ? 0.85f : 0.5f);
                    Light(e.At, Color.Lerp(rival, Color.white, 0.3f), big ? 4f : 1.6f, big ? 14f : 7f);
                    if (big) { Ripple(e.At, f.Way.sqrMagnitude > 0.1f ? f.Way : Vector3.up, Bone, 0.4f, 3.8f, 0.32f, 0.7f); for (int k = 0; k < 5; k++) Smoke(e.At, Any() * 3f, Color.Lerp(Dust, rival, 0.3f), 0.5f, 0.5f, 0.25f); }
                    Shake(e.At, big ? 0.5f : 0.16f);
                    Hits[other]++; hitsFor[other] = 1.4f;
                    Hits[who] = 0;
                    break;
                case Ev.Block: Play(Sound.Brace, 0.7f, 1.1f); Ripple(e.At, default, c, 0.5f, 1.3f, 0.18f, 0.9f, SunderGlow.Bubble); Shower(e.At, default, 5, 5f, c, 0.035f, 0.3f); break;
                case Ev.Parry:
                    Play(Sound.SunderChime, 0.9f, voice); Say();
                    Ripple(e.At, default, Color.white, 0.2f, 2.6f, 0.2f, 2.2f, SunderGlow.Glint); Ripple(e.At, default, c, 0.3f, 3f, 0.35f, 1.4f);
                    Shower(e.At, default, 20, 9f, c); Light(e.At, c, 3f, 10f); Shake(e.At, 0.3f);
                    break;
                case Ev.Break: Play(Sound.Glass, 0.9f, 0.8f); Play(Sound.SunderSmash, 0.8f, 0.9f); Say(); Shower(e.At, default, 34, 11f, c, 0.06f, 0.6f); Ripple(e.At, default, c, 0.4f, 3f, 0.3f, 1.4f, SunderGlow.Bubble); Shake(e.At, 0.45f); break;
                case Ev.Rush: case Ev.Dash:
                    Play(Sound.Dash, 0.7f, 0.9f * voice);
                    Ripple(e.At, f.Vel.sqrMagnitude > 1f ? f.Vel : f.Face, c, 0.4f, 2.8f, 0.35f, 1f);
                    for (int k = 0; k < 4; k++) Smoke(e.At - f.Face * 0.4f, Any() * 2f - f.Face * 2f, Spray, 0.4f, 0.45f, 0.2f);
                    if (f.Pos.y < 2f) Fountain(e.At, 1.2f);
                    break;
                case Ev.Step: Play(Sound.Dash, 0.4f, 1.5f * voice); Ghost(d, who, c); break;
                case Ev.Recover: Play(Sound.Dash, 0.45f, 1.3f * voice); Ripple(e.At, default, c, 0.4f, 1.8f, 0.25f, 0.9f); break;
                case Ev.Vanish: case Ev.Appear: Play(Sound.SunderBlink, 0.8f, e.Kind == Ev.Vanish ? voice : 1.2f * voice); Ghost(d, who, c); Ripple(e.At, default, c, 1.6f, 0.2f, 0.16f, 1.6f, SunderGlow.Glint); break;
                case Ev.Counter: Play(Sound.SunderBlink, 1f, 1.4f * voice); Play(Sound.SunderChime, 0.5f, 1.3f); Say(); Ghost(d, who, Color.white); Ripple(e.At, default, c, 0.3f, 2.4f, 0.25f, 1.5f); break;
                case Ev.Bolt: Play(who == 0 ? Sound.SunderEmber : Sound.SunderShard, 0.6f, 1f + 0.05f * f.Form); Ripple(e.At, f.Face, c, 0.15f, 0.9f, 0.18f, 1.3f); Light(e.At, c, 1.4f, 7f); break;
                case Ev.BoltHit:
                    Play(Sound.SunderPunch, 0.45f, 1.3f);
                    var by = (e.At - f.Heart).sqrMagnitude < 9f ? rival : c; // on the one it hit, or on stone
                    Ripple(e.At, default, by, 0.2f, 1.5f, 0.22f, 1.6f, SunderGlow.Soft); Ripple(e.At, default, by, 0.2f, 1.7f, 0.28f, 0.9f);
                    Shower(e.At, default, 10, 7f, by); Light(e.At, by, 1.8f, 8f);
                    for (int k = 0; k < 3; k++) Smoke(e.At, Any() * 1.4f + Vector3.up, Dust, 0.4f, 0.7f, 0.3f);
                    break;
                case Ev.Return: Play(Sound.SunderChime, 0.8f, 1.2f); Ripple(e.At, default, c, 0.4f, 1.8f, 0.4f, 1.6f, SunderGlow.Bubble); Shower(e.At, default, 14, 6f, c); Light(e.At, c, 2f, 9f); break;
                case Ev.BeamStart:
                    Play(who == 0 ? Sound.SunderFurnace : Sound.SunderLance, 1f, 1f);
                    Ripple(e.At, f.Way, c, 0.3f, 4f, 0.4f, 1.4f); Ripple(e.At, default, Color.white, 0.4f, 3f, 0.2f, 2f, SunderGlow.Glint);
                    Shake(e.At, 0.5f); Light(e.At, c, 4f, 18f);
                    break;
                case Ev.BeamHit: Play(Sound.SunderPunch, 0.4f, 0.8f); Shower(e.At, d.P[other].Way * 6f, 10, 11f, rival, 0.06f); Ripple(e.At, default, rival, 0.6f, 2.4f, 0.2f, 0.9f); figure.Flash(rival, 0.6f); Shake(e.At, 0.12f); break;
                case Ev.BeamEnd: break;
                case Ev.Revenge: Play(Sound.SunderChime, 0.8f, 0.7f * voice); Play(Sound.SunderSmash, 0.7f, 1.2f); Say(); Ripple(e.At, default, c, 0.4f, 4.5f, 0.35f, 1.6f, SunderGlow.Bubble); Ripple(e.At, default, Color.white, 0.3f, 3f, 0.2f, 2f, SunderGlow.Glint); Light(e.At, c, 4f, 14f); figure.Flash(Color.white, 0.8f); break;
                case Ev.Clash: Play(Sound.SunderSmash, 1f, 0.7f); Play(Sound.SunderFurnace, 0.6f); Play(Sound.SunderLance, 0.6f); Ripple(e.At, default, Color.white, 0.5f, 8f, 0.45f, 1.5f); Ripple(e.At, default, Color.white, 0.5f, 5f, 0.25f, 2.4f, SunderGlow.Glint); Shake(e.At, 0.8f); Light(e.At, Bone, 5f, 30f); break;
                case Ev.ClashPush: Play(Sound.SunderPunch, 0.35f, 1.1f * voice); Shower(e.At, d.P[who].Way * 9f, 9, 12f, c, 0.06f); Ripple(e.At, d.P[who].Way.sqrMagnitude > 0.1f ? d.P[who].Way : Vector3.up, c, 0.6f, 3f, 0.25f, 0.8f); Shake(e.At, 0.12f); break;
                case Ev.ClashWon:
                    Play(Sound.Explode, 1f, 0.9f); Play(Sound.SunderSmash, 1f, 0.7f); Say();
                    Blast(e.At, c, 1.3f);
                    break;
                case Ev.Gather: break; // see Tick
                case Ev.Ready: Play(Sound.SunderReady, 0.8f, voice); Ripple(e.At, default, c, 0.3f, 2.4f, 0.5f, 1.2f); Ripple(e.At, Vector3.up, c, 0.3f, 3f, 0.6f, 0.8f); break;
                case Ev.Tired: Play(Sound.Empty, 0.6f, 0.7f); Say(); break;
                case Ev.Ascend: Play(Sound.SunderRise, 1f, who == 0 ? 0.94f : 1.06f); Say(); break;
                case Ev.Ascended:
                    Play(Sound.SunderBurst, 1f, who == 0 ? 0.92f : 1.08f); Play(Sound.Explode, 0.6f, 0.8f);
                    c = SunderLook.Aura(who, f.Form);
                    figure.Flash(Color.Lerp(c, Color.white, 0.75f), 1.3f);
                    Ripple(e.At, default, Color.white, 0.5f, 9f, 0.5f, 1.6f); Ripple(e.At, default, c, 0.5f, 6f, 0.7f, 1.3f); Ripple(e.At, Vector3.up, c, 0.5f, 12f, 0.8f, 1.1f);
                    Ripple(e.At, default, Color.Lerp(c, Color.white, 0.5f), 0.8f, 3f, 0.2f, 1.5f, SunderGlow.Soft);
                    Shower(e.At, Vector3.up * 2f, 70, 15f, c, 0.07f, 1f, who == 0 ? 3f : 1f);
                    for (int k = 0; k < 14; k++) Smoke(e.At + Any() * 0.6f, Any() * 5f, Color.Lerp(who == 0 ? Dust : Spray, c, 0.25f), 0.7f, 0.9f, 0.3f, 2.4f);
                    if (f.Pos.y < 9f) Fountain(f.Pos, 2.6f - f.Pos.y * 0.15f);
                    Light(e.At, c, 7f, 32f); Shake(e.At, 0.9f);
                    break;
                case Ev.Unleash: Play(Sound.SunderRise, 1f, who == 0 ? 0.7f : 1.3f); Say(); break;
                case Ev.Erupt: Erupt(e.At, c); Play(Sound.Explode, 1f, 0.7f); Play(Sound.SunderFurnace, 1f, 0.8f); break;
                case Ev.Swirl: Play(Sound.SunderSwirl, 1f); Ripple(e.At, default, c, 1f, Rules.SwirlRadius, 0.6f, 1.2f); break;
                case Ev.Burst: Play(Sound.Explode, 0.9f, 1.2f); Play(Sound.SunderShard, 1f, 0.6f); Play(Sound.Splash, 0.9f, 0.8f); Blast(e.At, c, 1.5f); for (int k = 0; k < 24; k++) Smoke(e.At + Any() * 1.5f, Any() * 9f, Spray, 0.8f, 0.9f, 0.4f, 2.2f); break;
                case Ev.Crash:
                    Play(Sound.SunderSmash, 0.9f, 0.7f); Play(Sound.Splash, 1f, 0.8f);
                    Fountain(e.At, 2.4f); Ripple(e.At + Vector3.up * 0.1f, Vector3.up, Bone, 0.5f, 7f, 0.5f, 0.8f);
                    for (int k = 0; k < 7; k++) Throw(e.At + Any() * 0.4f, Any() * 5f + Vector3.up * Random.Range(5f, 11f), Random.Range(0.18f, 0.42f), 1.6f);
                    Shake(e.At, 0.7f);
                    break;
                case Ev.Splash: if (Random.value < 0.4f) Play(Sound.Splash, 0.2f, 1.4f); Fountain(e.At, 0.8f); break;
                case Ev.Column: Topple(d, e.Who, e.At); Play(Sound.Collapse, 1f, 0.85f); Play(Sound.StoneHit, 1f, 0.8f); break;
                case Ev.Shell: Play(Sound.StoneHit, 0.7f, 1.5f); Ripple(e.At, default, c, 0.6f, 1.5f, 0.25f, 1.3f, SunderGlow.Bubble); Shower(e.At, default, 12, 6f, Hot); figure.Flash(new Color(1f, 0.9f, 0.6f), 0.5f); break;
                case Ev.Mirror: Play(Sound.SunderChime, 0.35f, 1.6f); Ripple(e.At, default, c, 1.8f, 0.9f, 0.4f, 1f, SunderGlow.Bubble); break;
                case Ev.Ko: Play(Sound.SunderSmash, 1f, 0.6f); Play(Sound.Explode, 0.8f, 0.8f); figure.Flash(Color.white, 1.5f); Blast(e.At, rival, 1f); break;
            }
        }

        /// <summary>A shape of light left behind by whoever has just gone.</summary>
        void Ghost(Duel d, int who, Color c)
        {
            var at = Figures[who].Heart;
            for (int k = 0; k < 7; k++) Add(at + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.9f, 0.8f), Random.Range(-0.3f, 0.3f)), d.P[who].Vel * 0.25f, Color.Lerp(c, Color.white, 0.3f), Random.Range(0.10f, 0.22f), 0.22f, 1.1f);
            Ripple(at, default, c, 1f, 1.4f, 0.14f, 0.8f, SunderGlow.Soft);
        }

        void Blast(Vector3 at, Color c, float how)
        {
            Ripple(at, default, Color.Lerp(c, Color.white, 0.6f), how, 4f * how, 0.3f, 1.9f, SunderGlow.Soft);
            Ripple(at, default, Color.white, how, 9f * how, 0.5f, 1.4f); Ripple(at, Vector3.up, c, how, 12f * how, 0.8f, 1f); Ripple(at, Any(), c, how, 9f * how, 0.7f, 0.8f);
            Shower(at, default, Mathf.RoundToInt(60f * how), 20f * how, c, 0.09f, 0.9f, 6f);
            for (int k = 0; k < 16; k++) Smoke(at + Any() * how, Any() * 6f * how, Color.Lerp(Dust, c, 0.3f), 0.9f * how, Random.Range(0.6f, 1.3f), 0.4f, 2f);
            Light(at, c, 7f, 36f * how); Shake(at, 0.9f);
            if (at.y < 7f) Fountain(at, 3.4f * how - at.y * 0.3f);
        }

        void Erupt(Vector3 at, Color c)
        {
            Blast(at + Vector3.up * 1.5f, c, 1.5f);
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
            Shower(at, over.normalized * 5f, 24, 11f, Hot, 0.05f, 0.6f);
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
            for (int i = 0; i < waves.Length; i++) if (waves[i].Life > 0f && (waves[i].Age += dt) >= waves[i].Life) waves[i].Life = 0f;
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
                if (i == 0) Add(at, Vector3.up * Random.Range(1.5f, 4f) + Any() * 0.6f, Color.Lerp(c, Hot, Random.value * 0.6f), Random.Range(0.02f, 0.045f), Random.Range(0.5f, 1.1f), 2.6f, -1.5f);
                else Add(at, Vector3.up * Random.Range(0.6f, 1.6f) + Any() * 0.4f, Color.Lerp(c, Color.white, 0.4f), Random.Range(0.03f, 0.10f), Random.Range(0.6f, 1.3f), 1.2f, -0.6f, 0.03f, SunderGlow.Bubble);
            }
            if (f.St == St.Gather && f.F >= Rules.GatherStart)
            {
                if ((f.F - Rules.GatherStart) % 58 == 0) Sfx.PlayLocal(Sound.SunderGather, 0.7f, i == 0 ? 0.85f : 1.15f);
                if (f.F % 14 == 0) Ripple(heart, Vector3.up, c, 2.6f, 0.5f, 0.35f, 0.5f);
                if (f.Pos.y < 6f && f.F % 5 == 0) Fountain(f.Pos + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)), 0.7f);
            }
            if (f.St == St.Ascend && f.F < Rules.AscendAt || f.St == St.Aim && f.Charge > 0f || f.St == St.Unleash && f.F < 40) // it draws light in
            {
                var to = f.St == St.Aim ? Palm(i) : heart;
                for (int k = 0; k < 2; k++) { var o = Any() * Random.Range(1.4f, 2.6f); Add(to + o, -o * 4.2f, c, 0.035f, 0.22f, 2f, 0f, 0f); }
                if (f.St == St.Ascend && f.F % 9 == 0) Ripple(heart, default, c, 3f, 0.4f, 0.28f, 0.7f);
            }
            if (f.St == St.Ascend && f.Pos.y < 14f && f.F % 6 == 0) Throw(new Vector3(f.Pos.x + Random.Range(-4f, 4f), 0.1f, f.Pos.z + Random.Range(-4f, 4f)), Vector3.up * Random.Range(6f, 11f), Random.Range(0.12f, 0.35f), 1.4f); // stones lift off the bed
            if ((f.St == St.Flung || f.St == St.Ko) && f.Vel.sqrMagnitude > 150f && d.Tick % 2 == 0) Smoke(heart, Any(), Color.Lerp(Dust, Spray, 0.5f), 0.45f, 0.6f, 0.28f);
            if (f.Burning > 0 && d.Tick % 2 == 0) Add(heart + Any() * 0.5f, Vector3.up * 2.5f + f.Vel * 0.3f, Hot, 0.09f, 0.4f, 1.6f, -3f);

            if (d.Beaming(i) && f.Beam > 0.5f)
            {
                Vector3 from = d.Mouth(i), end = from + f.Way * f.Beam;
                rests[i] = new Rest { A = from, B = end, Wide = d.Width(i), Who = i };
                Shower(from + f.Way * Random.Range(0f, f.Beam), f.Way * 18f, 2, 5f, c, 0.05f, 0.35f, i == 0 ? -2f : 4f);
                if (!d.Locked)
                {
                    Shower(end, -f.Way * 5f, 3, 9f, c, 0.06f, 0.4f);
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
                    Add(p, Vector3.up * Random.Range(2f, 9f) * near, Color.Lerp(c, Hot, Random.value), 0.05f, 0.8f, 2.6f, -2f);
                    if (d.Tick % 3 == 0) Smoke(p, Vector3.up * (1f + 5f * near), Spray, 0.8f, 1.1f, 0.25f + 0.2f * near, 2f);
                    if (d.ZoneT > Rules.EruptFollow && d.Tick % 4 == 0) { Fountain(p, 1.1f); Throw(p, Vector3.up * Random.Range(4f, 9f), 0.2f, 1f); }
                }
                else for (int k = 0; k < 6; k++)
                {
                    float a = Random.value * 6.283f, r = Rules.EruptRadius * Random.value * 0.7f;
                    Add(d.ZoneAt + new Vector3(Mathf.Cos(a) * r, 0.5f, Mathf.Sin(a) * r), Vector3.up * Random.Range(18f, 44f) + Any() * 4f, Color.Lerp(c, Hot, Random.value), 0.12f, 0.9f, 3f, 14f);
                }
                foreach (var e in eyes) Fx.Shake(e.Camera, d.ZoneT > Rules.EruptAt ? 0.08f : 0.03f * near);
                return;
            }
            float full = Mathf.Clamp01((d.ZoneT - Rules.UnleashShow) / 14f), wide = d.ZoneT < Rules.SwirlAt ? 3f : Rules.SwirlRadius;
            for (int k = 0; k < 4; k++) // drawn in, round and round
            {
                float a = Random.value * 6.283f, r = wide * Random.Range(0.5f, 1f), y = Random.Range(-0.5f, 0.5f) * wide;
                var o = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                Add(d.ZoneAt + o, Vector3.Cross(Vector3.up, o) * 1.6f - o * 1.7f, Color.Lerp(c, Color.white, Random.value * 0.5f), Random.Range(0.04f, 0.1f), 0.55f, 1.6f * full, 0f, 0f, k == 0 ? SunderGlow.Bubble : SunderGlow.Soft);
            }
            if (d.Tick % 3 == 0) { var o = Any() * wide * 0.7f; Smoke(d.ZoneAt + o, Vector3.Cross(Vector3.up, o) * 1.4f - o * 0.8f, Spray, 1.1f, 0.7f, 0.22f * full); }
            if (d.ZoneAt.y < 9f && d.Tick % 5 == 0) Fountain(d.ZoneAt + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f)), 1.5f);
        }

        // ---------------------------------------------------------------- every picture

        /// <summary>Where a blast is gathered: before the furnace door, or in the hand that throws.</summary>
        Vector3 Palm(int i) => i == 0 ? Figures[0].ChestAt + Figures[0].Front * 0.22f : Figures[1].Hand(0);

        /// <summary>t: how far it is from the last step to the next, 0 to 1. seconds: how long since the last picture.</summary>
        public void Draw(Duel d, float t, float seconds)
        {
            time += seconds; Called += seconds;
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
                    glow.Dot(p.At + p.Way * (t * Rules.Frame), p.Size * (1f + p.Grow * (1f - (1f - u) * (1f - u))), Shaded(p.Color, p.At), 1f, SunderGlow.Puff, p.Seed, u, solid);
            }
            for (int i = 0; i < 2; i++) { DrawAura(d, i); DrawTrails(d, i); DrawBlast(d, i); }
            DrawBolts(d, t);
            DrawZone(d);
            for (int i = 0; i < waves.Length; i++)
            {
                var w = waves[i];
                if (w.Life <= 0f) continue;
                float u = Mathf.Clamp01((w.Age + t * Rules.Frame) / w.Life), size = Mathf.Lerp(w.From, w.To, 1f - (1f - u) * (1f - u)), bright = w.Bright * (1f - u) * (1f - u * 0.5f);
                if (w.Way.sqrMagnitude > 0.01f) glow.Flat(w.At, w.Way, size, w.Color, bright, w.Kind, w.Seed, u);
                else glow.Dot(w.At, size, w.Color, bright, w.Kind, w.Kind == SunderGlow.Ring ? 0f : w.Seed * 0.1f, u);
            }
            for (int i = 0; i < sparks.Length; i++)
            {
                var s = sparks[i];
                if (s.Life <= 0f) continue;
                float left = 1f - s.Age / s.Life, speed = s.Way.magnitude;
                var at = s.At + s.Way * (t * Rules.Frame);
                if (s.Kind == SunderGlow.Soft && speed > 2.5f) glow.Line(at - s.Way * Mathf.Min(0.055f, 1.2f / speed), at + s.Way / speed * s.Size, s.Size * (0.4f + 0.6f * left), s.Color, s.Bright * left * 1.6f);
                else glow.Dot(at, s.Size * (s.Kind == SunderGlow.Bubble ? 1f : 0.5f + 0.7f * left), s.Color, s.Bright * left, s.Kind);
            }
            glow.End();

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

        void DrawAura(Duel d, int i)
        {
            var f = d.P[i];
            float a = aura[i];
            if (a < 0.02f || f.Hidden) return;
            var c = SunderLook.Aura(i, f.Form);
            Vector3 heart = Figures[i].Heart, up = (Vector3.up * 14f - Figures[i].Pace).normalized; // it streams out behind
            if (f.St == St.Ascend || f.St == St.Unleash) up = Vector3.up;
            float grow = 1f + 0.35f * Mathf.Max(0f, a - 0.6f);
            glow.Dot(heart, 1.9f * grow, c, 0.16f * a);
            if (i == 0)
            {
                Vector3 low = heart - up * 1.25f * grow, high = heart + up * 2.2f * grow;
                glow.Line(low, high, 1.25f * grow, c, 0.62f * a, SunderGlow.Flame, 0.13f);
                glow.Line(low + up * 0.15f, high - up * 0.5f, 0.95f * grow, Color.Lerp(c, new Color(1f, 0.85f, 0.45f), 0.55f), 0.42f * a, SunderGlow.Flame, 0.57f);
                if (a > 0.7f) glow.Line(low - up * 0.2f, high + up * 1.1f * a, 1.7f * grow, c, 0.45f * (a - 0.5f), SunderGlow.Flame, 0.83f);
            }
            else
            {
                Vector3 low = heart - up * 1.4f * grow, high = heart + up * 1.9f * grow;
                glow.Line(low, high, 1.35f * grow, c, 0.6f * a, SunderGlow.Stream, 0.2f);
                glow.Line(low - up * 0.1f, high + up * 0.3f, 1.05f * grow, Color.Lerp(c, Color.white, 0.4f), 0.4f * a, SunderGlow.Stream, 0.71f);
                if (a > 0.7f) glow.Line(low - up * 0.3f, high + up * a, 1.9f * grow, c, 0.4f * (a - 0.5f), SunderGlow.Stream, 0.45f);
            }
            if (f.Form == Rules.Top && f.St != St.Ko)
            {
                if (i == 0) for (int k = 0; k < f.Shell; k++) // the light blows it can still shrug off
                {
                    float turn = time * 1.7f + k * 2.094f;
                    glow.Dot(heart + new Vector3(Mathf.Cos(turn), 0.25f * Mathf.Sin(turn * 1.3f), Mathf.Sin(turn)) * 0.95f, 0.17f, c, 1.4f, SunderGlow.Glint);
                }
                else if (f.MirrorIn == 0 || f.MirrorOn > 0) glow.Dot(heart, f.MirrorOn > 0 ? 1.7f : 1.35f, c, f.MirrorOn > 0 ? 1.1f : 0.2f, SunderGlow.Bubble);
            }
            if (f.St == St.Guard) glow.Dot(heart + Figures[i].Front * 0.45f, 0.95f, c, 0.5f * Mathf.Clamp01(f.F / 5f), SunderGlow.Bubble);
            if (f.St == St.Sense)
            {
                float on = Mathf.Clamp01(f.F / (float)Rules.SenseAt), wave = Mathf.Repeat(time * 1.6f, 1f);
                glow.Dot(heart, 1.25f, c, 0.7f * on, SunderGlow.Ring, 0f, 0.3f);
                glow.Dot(heart, 1.25f - 0.9f * wave, Color.Lerp(c, Color.white, 0.5f), 0.6f * on * wave, SunderGlow.Ring, 0f, 0.3f);
            }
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

        // ---- blasts

        void DrawBlast(Duel d, int i)
        {
            var f = d.P[i];
            var c = SunderLook.Aura(i, f.Form);
            Color pale = Color.Lerp(c, Color.white, 0.6f);
            if (f.St == St.Aim || f.St == St.Beam && f.F < Rules.BeamAt)
            {
                float size = 0.16f + 0.42f * f.Charge + 0.03f * Mathf.Sin(time * 40f), ready = Mathf.Clamp01(f.F / 8f);
                var at = Palm(i);
                glow.Dot(at, size * 2.6f, c, 0.6f * ready); glow.Dot(at, size, pale, 2f * ready); glow.Dot(at, size * 2.4f, pale, 0.9f * ready, SunderGlow.Glint, time * 0.2f);
                if (f.Charge >= 1f) glow.Dot(at, size * 3f, c, 0.6f, SunderGlow.Ring, 0f, 0.5f);
            }
            if (d.Beaming(i) && f.Beam > 0.3f) Ray(d.Mouth(i), d.Mouth(i) + f.Way * f.Beam, d.Width(i), i, c, 1f, d.Locked);
            else if (rests[i].Age < 0.22f) Ray(rests[i].A, rests[i].B, rests[i].Wide * (1f - rests[i].Age / 0.22f), i, c, 1f - rests[i].Age / 0.22f, false);
            if (d.Locked && i == 0) // where they meet
            {
                var at = d.Meeting;
                Color a = SunderLook.Aura(0, d.P[0].Form), b = SunderLook.Aura(1, d.P[1].Form);
                float beat = 1f + 0.12f * Mathf.Sin(time * 47f) + 0.1f * Mathf.Sin(time * 71f);
                glow.Dot(at, 3.6f * beat, Color.Lerp(a, b, 0.5f), 0.5f); glow.Dot(at, 1.4f * beat, Color.white, 1.8f); glow.Dot(at, 4.5f * beat, Color.white, 1f, SunderGlow.Glint, time * 0.05f);
                for (int k = 0; k < 4; k++) { float u = Mathf.Repeat(time * 2.2f + k * 0.25f, 1f); glow.Flat(at, d.P[0].Way, 0.8f + 5f * u, k % 2 == 0 ? a : b, 1f - u, SunderGlow.Ring, 0f, u); }
            }
        }

        void Ray(Vector3 a, Vector3 b, float wide, int i, Color c, float how, bool locked)
        {
            Vector3 way = (b - a).normalized;
            float far = (b - a).magnitude;
            Color pale = Color.Lerp(c, Color.white, 0.65f);
            glow.Line(a, b + way * wide * 0.4f, wide * 1.6f, c, 0.5f * how, SunderGlow.Beam, 0.31f + i);
            glow.Line(a, b + way * wide * 0.4f, wide * 1.0f, Color.Lerp(c, Color.white, 0.15f), 1.2f * how, SunderGlow.Beam, 0.77f + i);
            glow.Dot(a, wide * 1.7f, c, 0.8f * how); glow.Dot(a, wide * 0.9f, pale, 1.6f * how);
            if (!locked) { glow.Dot(b, wide * 1.8f, c, 0.7f * how); glow.Dot(b, wide * 0.8f, pale, 1.4f * how); glow.Dot(b, wide * 2.4f, pale, 0.8f * how, SunderGlow.Glint, time * 0.07f); }
            if (i == 0) // rings of heat run along it
                for (int k = 0; k < 5; k++) { float u = Mathf.Repeat(time * 2.4f + k * 0.2f, 1f); glow.Flat(a + way * Mathf.Min(far, u * 14f), way, wide * (1.3f + 0.7f * u), c, (1f - u) * how, SunderGlow.Ring, 0f, 0.5f); }
            else // two strands of ice wind round it
            {
                Vector3 side = Vector3.Cross(way, Mathf.Abs(way.y) < 0.9f ? Vector3.up : Vector3.right).normalized, up = Vector3.Cross(side, way);
                int n = Mathf.Min(90, Mathf.CeilToInt(far * 3.6f));
                Vector3 Strand(float s, float half) { float turn = s * 1.5f - time * 26f + half; return a + way * s + (side * Mathf.Cos(turn) + up * Mathf.Sin(turn)) * wide * (1.15f + 0.1f * Mathf.Sin(s)); }
                for (int k = 0; k < n; k++)
                    for (int h = 0; h < 2; h++)
                    {
                        Vector3 p = Strand(far * k / n, h * Mathf.PI), q = Strand(far * (k + 1) / n, h * Mathf.PI);
                        float s = far * k / n; glow.Strip(p, q, Strand(s + 0.05f, h * Mathf.PI) - Strand(s - 0.05f, h * Mathf.PI), Strand(s + far / n + 0.05f, h * Mathf.PI) - Strand(s + far / n - 0.05f, h * Mathf.PI), wide * 0.09f, wide * 0.09f, 1f, 1f, pale, how);
                    }
            }
        }

        void DrawBolts(Duel d, float t)
        {
            for (int k = 0; k < Duel.Bolts; k++)
            {
                var b = d.Bolt[k];
                if (!b.On) continue;
                var c = SunderLook.Aura(b.Owner, d.P[b.Owner].Form);
                Vector3 at = b.Pos + b.Vel * (d.Stop > 0 ? 0f : t * Rules.Frame), way = b.Vel.normalized;
                if (b.Big > 0f)
                {
                    float r = b.Big * (1.9f + 0.12f * Mathf.Sin(time * 40f));
                    glow.Line(at - way * (2.5f + r * 3f), at + way * r * 0.5f, r, c, 1.1f); glow.Dot(at, r * 1.7f, c, 0.9f); glow.Dot(at, r * 0.75f, Color.Lerp(c, Color.white, 0.7f), 2.4f); glow.Dot(at, r * 1.9f, c, 0.7f, SunderGlow.Glint, time * 0.3f);
                    continue;
                }
                if (b.Owner == 0) { glow.Line(at - way * 2.6f, at + way * 0.4f, 0.42f, c, 1.1f); glow.Dot(at, 0.85f, c, 0.9f); glow.Dot(at, 0.36f, Color.Lerp(c, Color.white, 0.7f), 2.4f); }
                else { glow.Line(at - way * 1.9f, at + way * 0.7f, 0.17f, c, 1.5f); glow.Line(at - way * 0.7f, at + way * 0.8f, 0.1f, Color.white, 2f); glow.Dot(at, 0.6f, c, 0.7f, SunderGlow.Glint, 0.05f); }
            }
        }

        void DrawZone(Duel d)
        {
            if (d.Zone < 0) return;
            var c = SunderLook.Aura(d.Zone, d.P[d.Zone].Form);
            Color pale = Color.Lerp(c, Color.white, 0.5f);
            var at = d.ZoneAt;
            if (d.Zone == 0)
            {
                if (d.ZoneT < Rules.EruptAt)
                {
                    float near = d.ZoneT / (float)Rules.EruptAt, beat = d.ZoneT > Rules.EruptFollow ? 0.6f + 0.4f * Mathf.Sin(d.ZoneT * 0.9f) : 0.75f, r = Rules.EruptRadius;
                    at.y = 0.12f;
                    glow.Flat(at, Vector3.up, r / 0.86f, c, 1.5f * beat, SunderGlow.Ring, 0f, 0.4f);
                    glow.Flat(at, Vector3.up, r, c, 0.5f * near, SunderGlow.Soft);
                    glow.Flat(at, Vector3.up, r * near / 0.86f, pale, 1.1f, SunderGlow.Ring, 0f, 0.7f);
                    glow.Flat(at, Vector3.up, r * 0.96f, c, 0.7f * near, SunderGlow.Whirl, 0.3f);
                    glow.Line(at, at + Vector3.up * (4f + 16f * near), 0.5f + 1.3f * near, c, 0.35f * near * beat, SunderGlow.Soft);
                    return;
                }
                float u = (d.ZoneT - Rules.EruptAt) / (float)(Rules.EruptEnd - Rules.EruptAt), wide = Rules.EruptRadius * Mathf.Sqrt(Mathf.Clamp01(u * 5f)) * (1f - u * u), high = 60f * Mathf.Clamp01(u * 6f);
                glow.Line(at - Vector3.up, at + Vector3.up * high, wide * 1.25f, c, 0.8f * (1f - u), SunderGlow.Beam, 0.2f);
                glow.Line(at - Vector3.up, at + Vector3.up * high, wide * 0.7f, Color.Lerp(c, Color.white, 0.2f), 1f * (1f - u), SunderGlow.Beam, 0.6f);
                glow.Line(at - Vector3.up, at + Vector3.up * 16f, wide * 2.2f, c, 1.2f * (1f - u), SunderGlow.Flame, 0.4f);
                glow.Flat(at + Vector3.up * 0.2f, Vector3.up, wide * 2f, c, 1.3f * (1f - u), SunderGlow.Soft);
                return;
            }
            float open = d.ZoneT < Rules.SwirlAt ? 0.35f * Mathf.Clamp01((d.ZoneT - Rules.UnleashShow) / (float)(Rules.SwirlAt - Rules.UnleashShow)) : Mathf.Clamp01(0.35f + (d.ZoneT - Rules.SwirlAt) / 14f);
            float shut = Mathf.Clamp01((d.ZoneT - Rules.SwirlEnd + 16) / 16f), size = Rules.SwirlRadius * open * (1f - 0.75f * shut);
            for (int k = 0; k < 5; k++) // a bowl of water, turning
            {
                float level = k / 4f - 0.5f, r = size * Mathf.Sqrt(Mathf.Max(0.12f, 1f - level * level * 2.6f));
                glow.Flat(at + Vector3.up * level * size * 0.75f, Quaternion.AngleAxis(9f * Mathf.Sin(time * 1.3f + k), Vector3.right) * Vector3.up, r, k % 2 == 0 ? c : pale, 0.5f + 0.5f * shut, SunderGlow.Whirl, k * 0.23f);
            }
            glow.Dot(at, size * 1.05f, c, 0.34f + 0.5f * shut, SunderGlow.Bubble); glow.Dot(at, Rules.SwirlCore * (0.8f + 0.1f * Mathf.Sin(time * 21f)), pale, 0.5f + 1.2f * shut); glow.Dot(at, size * 0.9f, c, 0.25f + shut);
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
