using Claim.Sim;
using UnityEngine;

namespace Claim
{
    /// <summary>What is made of light and dust, and what happens in a moment.</summary>
    public sealed partial class ClaimView
    {
        struct Bit
        {
            public Vector3 Pos, Way;
            public float Age, Life, From, To, Bright, Covers, Drag, Seed;
            public int Kind; // of ClaimGlow's; Spark: a streak along the way it flies
            public Color Color;
        }

        struct Wave { public Vector3 Pos, Way; public float Age, Life, From, To, Bright, Lamp; public int Kind; public Color Color; }

        readonly Bit[] bits = new Bit[1500];
        readonly Wave[] waves = new Wave[70];
        readonly float[] jetIn = new float[2], cutIn = new float[2], hurtIn = new float[2];
        int nextBit, nextWave;

        static readonly Color Smoke = new Color(0.34f, 0.33f, 0.33f), Fire = new Color(1f, 0.62f, 0.2f);
        static float Any(float a, float b) => Random.Range(a, b);
        static Vector3 Ball3 => Random.insideUnitSphere;

        void Throw(int kind, Vector3 at, Vector3 way, float life, float from, float to, Color c, float bright, float covers = 0f, float drag = 1f)
        {
            bits[nextBit] = new Bit { Kind = kind, Pos = at, Way = way, Life = life, From = from, To = to, Color = c, Bright = bright, Covers = covers, Drag = drag, Seed = Random.value };
            nextBit = (nextBit + 1) % bits.Length;
        }

        /// <summary>way: nought for something that faces whoever looks.</summary>
        void Ripple(Vector3 at, Vector3 way, float life, float from, float to, Color c, float bright, int kind = ClaimGlow.Ring, float lamp = 0f)
        {
            waves[nextWave] = new Wave { Pos = at, Way = way, Life = life, From = from, To = to, Color = c, Bright = bright, Kind = kind, Lamp = lamp };
            nextWave = (nextWave + 1) % waves.Length;
        }

        void Sparks(Vector3 at, Vector3 way, int count, float speed, Color c, float size = 0.06f)
        {
            for (int k = 0; k < count; k++) Throw(ClaimGlow.Spark, at, way + Ball3 * speed, Any(0.25f, 0.8f), size, size * 0.3f, c, 1.6f, 0f, 1.2f);
        }

        void Chips(Vector3 at, Vector3 way, int count, float speed, float size, Color c)
        {
            for (int k = 0; k < count; k++) Throw(ClaimGlow.Chip, at + Ball3 * 0.4f, way + Ball3 * speed, Any(1.2f, 3.2f), size * Any(0.5f, 1.2f), size * 0.4f, c, 1f, 1f, 0.25f);
        }

        void Shake(Vector3 at, float much, float reach)
        {
            for (int i = 0; i < 2; i++) { float d = (eyes[i].Camera.transform.position - at).magnitude; if (d < reach) Fx.Shake(eyes[i].Camera, much * (1f - d / reach)); }
        }

        static readonly Color Rubble = new Color(0.55f, 0.49f, 0.44f);

        void Blast(Vector3 at, Vector3 way, float size, Color c)
        {
            Ripple(at, Vector3.zero, 0.2f, size * 2.2f, size * 3.6f, Color.Lerp(c, Color.white, 0.4f), 1.5f, ClaimGlow.Soft, 3f);
            Ripple(at, Vector3.zero, 0.55f, size, size * 5.2f, Color.Lerp(c, Color.white, 0.6f), 0.8f);
            Ripple(at, Ball3, 0.8f, size, size * 6.5f, c, 0.5f);
            for (int k = 0; k < 10; k++) Throw(ClaimGlow.Fire, at + Ball3 * size * 0.6f, way + Ball3 * size * 5f, Any(0.6f, 1.15f), size * Any(0.5f, 0.8f), size * Any(1.2f, 1.9f), c, 1f, 1f, 2.6f);
            for (int k = 0; k < 8; k++) Throw(ClaimGlow.Puff, at + Ball3 * size, way * 0.5f + Ball3 * size * 3f, Any(1.4f, 2.8f), size * 0.6f, size * Any(1.6f, 2.6f), Smoke, 0.9f, 0.7f, 1.6f);
            for (int k = 0; k < 30; k++) Throw(ClaimGlow.Spark, at, way * 0.6f + Ball3 * size * 15f, Any(0.4f, 1.3f), 0.09f, 0.02f, c, 1.9f, 0f, 1.1f);
            Chips(at, way * 0.4f, 14, size * 9f, 0.17f, Rubble);
        }

        // ---------------------------------------------------------------- what has just happened

        public void Happen(Dig d, Sim.Event e)
        {
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who;
            var own = Miners[who];
            var c = ClaimLook.Of(who);
            var kind = ClaimLook.Ores[Mathf.Clamp(e.N, 0, 3)];
            switch (e.Kind)
            {
                case Ev.Mined:
                    Ripple(e.At, Vector3.zero, 0.3f, 1f, 3.6f, kind, 0.8f, ClaimGlow.Ring, 1.5f);
                    Throw(ClaimGlow.Glint, e.At, Vector3.zero, 0.3f, 2.6f, 0.4f, kind, 1.6f, 0f, 0f);
                    Chips(e.At, Vector3.zero, 9, 5f, 0.13f, Rubble);
                    Sparks(e.At, Vector3.zero, 9, 9f, kind);
                    for (int k = 0; k < 3; k++) Throw(ClaimGlow.Puff, e.At + Ball3 * 0.5f, Ball3 * 2f, Any(0.8f, 1.5f), 0.5f, 1.9f, Rubble, 0.8f, 0.5f, 1.4f);
                    SinceMined[who] = 0f;
                    break;
                case Ev.Dry: for (int k = 0; k < 6; k++) Throw(ClaimGlow.Puff, e.At + Ball3, Ball3 * 2.4f, Any(1f, 2f), 0.8f, 2.8f, Rubble, 0.8f, 0.6f, 1.2f); break;
                case Ev.Hooked:
                    Ripple(e.At, Vector3.zero, 0.28f, 1.7f, 0.5f, Color.Lerp(c, Color.white, 0.4f), 1.1f);
                    break;
                case Ev.Dropped: Ripple(e.At, d.M[who].Fwd, 0.35f, 0.6f, 2.6f, c, 0.8f); break;
                case Ev.Cut:
                    Throw(ClaimGlow.Glint, e.At, Vector3.zero, 0.25f, 3.2f, 0.6f, Color.white, 1.8f, 0f, 0f);
                    Sparks(e.At, Vector3.zero, 22, 15f, Color.Lerp(c, Color.white, 0.5f));
                    Ripple(e.At, Vector3.zero, 0.35f, 0.5f, 4f, Color.white, 0.9f, ClaimGlow.Ring, 2f);
                    SinceLost[who] = 0f; SinceCut[other] = 0f; CutOff[other] = e.N;
                    break;
                case Ev.Bank:
                    Banked[who] = SinceBank[who] < 1.6f ? Banked[who] + e.N : e.N;
                    SinceBank[who] = 0f;
                    Ripple(e.At, d.Ships[who].Ahead, 0.45f, 2.4f, 5.6f, Color.Lerp(c, ClaimLook.Gold, 0.4f), 1f);
                    for (int k = 0; k < 5 + e.N * 2; k++) Throw(ClaimGlow.Glint, e.At + Ball3 * 2f, d.Ships[who].Ahead * Any(2f, 8f) + Ball3 * 5f, Any(0.4f, 0.9f), 0.5f, 0.05f, k % 2 == 0 ? ClaimLook.Gold : Color.white, 1.2f, 0f, 1.8f);
                    break;
                case Ev.Throw: own.Kick(1f); Sparks(e.At, d.M[who].Vel, 4, 3f, c); break;
                case Ev.Stick:
                    Ripple(e.At, Vector3.zero, 0.3f, 0.3f, 1.7f, c, 1.2f);
                    Sparks(e.At, Vector3.zero, 6, 6f, c);
                    if (e.N == (int)Stuck.Miner) SinceHurt[other] = 0.1f;
                    break;
                case Ev.Empty: SinceEmpty[who] = 0f; break;
                case Ev.Defused: SinceHit[who] = 0f; break;
                case Ev.Blast:
                    Blast(e.At, Vector3.zero, 2.4f, Fire);
                    Shake(e.At, 0.7f, 70f);
                    break;
                case Ev.Crystal:
                    Blast(e.At, Vector3.zero, 2.0f, new Color(0.35f, 0.82f, 1f));
                    for (int k = 0; k < 16; k++) Throw(ClaimGlow.Glint, e.At, Ball3 * 26f, Any(0.5f, 1.4f), 0.8f, 0.05f, ClaimLook.Ice, 1.5f, 0f, 1.4f);
                    Shake(e.At, 0.55f, 60f);
                    break;
                case Ev.Booby:
                    Blast(e.At, d.Ships[who].Ahead * 5f, 3f, Fire);
                    Shake(e.At, 0.9f, 90f);
                    SinceBooby[other] = 0f; SinceRobbed[who] = 0f;
                    break;
                case Ev.Jam: SinceJam[who] = 0f; break;
                case Ev.Unjam: Ripple(e.At, d.Ships[who].Ahead, 0.6f, 2f, 6f, c, 1f); break;
                case Ev.Spill:
                    for (int k = 0; k < 12; k++) Throw(ClaimGlow.Puff, e.At + Ball3, -d.Ships[who].Ahead * Any(3f, 12f) + Ball3 * 3f, Any(1f, 2f), 0.7f, 2.8f, new Color(0.75f, 0.75f, 0.78f), 0.8f, 0.6f, 1.3f);
                    Sparks(e.At, -d.Ships[who].Ahead * 9f, 26, 13f, ClaimLook.Gold);
                    Shake(e.At, 0.5f, 45f);
                    SinceSpill[other] = 0f; Spilled[other] = e.N; SinceRobbed[who] = 0f;
                    break;
                case Ev.Burn:
                    own.Flash(0.25f);
                    Sparks(e.At, Vector3.zero, 4, 8f, ClaimLook.Hot);
                    SinceHurt[who] = 0f; SinceHit[other] = 0f;
                    break;
                case Ev.Dazed:
                    own.Flash(1f);
                    Ripple(e.At, Vector3.zero, 0.5f, 1f, 6f, Color.Lerp(c, Color.white, 0.5f), 1.2f, ClaimGlow.Ring, 2f);
                    Sparks(e.At, d.M[who].Vel * 0.5f, 26, 14f, ClaimLook.Ice);
                    for (int k = 0; k < 6; k++) Throw(ClaimGlow.Puff, e.At + Ball3 * 0.5f, d.M[who].Vel * 0.5f + Ball3 * 3f, Any(0.8f, 1.6f), 0.4f, 1.9f, new Color(0.8f, 0.82f, 0.86f), 0.8f, 0.6f, 1.6f);
                    Shake(e.At, 0.35f, 25f);
                    SinceDazed[other] = 0f; SinceHurt[who] = 0f;
                    break;
                case Ev.Woken: Ripple(e.At, Vector3.zero, 0.5f, 3.4f, 0.9f, c, 1.1f); break;
                case Ev.Ram:
                    own.Flash(0.6f); Miners[other].Kick(1f);
                    Sparks(e.At, d.M[who].Vel * 0.5f, 18, 12f, Color.white);
                    Ripple(e.At, Vector3.zero, 0.35f, 0.8f, 4f, Color.white, 1f);
                    Shake(e.At, 0.55f, 22f);
                    SinceHurt[who] = 0f; SinceHit[other] = 0f;
                    break;
                case Ev.Wallop:
                    own.Flash(0.6f);
                    Chips(e.At, d.M[who].Vel * 0.5f, 10, 8f, 0.12f, Rubble);
                    Sparks(e.At, Vector3.zero, 12, 12f, Color.white);
                    Shake(e.At, 0.5f, 18f);
                    SinceHurt[who] = 0f; SinceHit[other] = 0f;
                    break;
                case Ev.Bump:
                    for (int k = 0; k < 5; k++) Throw(ClaimGlow.Puff, e.At + Ball3 * 0.3f, Ball3 * 3f, Any(0.6f, 1.3f), 0.35f, 1.7f, Rubble, 0.9f, 0.6f, 1.8f);
                    Chips(e.At, Vector3.zero, 5, 5f, 0.1f, Rubble);
                    Shake(e.At, Mathf.Clamp(e.N / 50f, 0.15f, 0.5f), 14f);
                    eyes[who].Bump(Ball3 * 0.3f);
                    break;
                case Ev.Clunk:
                    Chips(e.At, Vector3.zero, 3, 4f, 0.08f, Rubble);
                    Throw(ClaimGlow.Puff, e.At, Ball3, Any(0.5f, 1f), 0.3f, 1.2f, Rubble, 0.8f, 0.5f, 1.8f);
                    break;
                case Ev.Rush:
                    SinceRush = 0f;
                    Ripple(e.At, Vector3.zero, 1.2f, 4f, 34f, ClaimLook.Gold, 1.2f, ClaimGlow.Ring, 0f);
                    Ripple(e.At, Vector3.zero, 1.0f, 20f, 34f, ClaimLook.Gold, 1.2f, ClaimGlow.Soft, 0f);
                    break;
                case Ev.Litter: for (int k = 0; k < 6; k++) Throw(ClaimGlow.Glint, e.At, Ball3 * 2f, Any(0.3f, 0.7f), 0.5f, 0.05f, kind, 1f); break;
                case Ev.Won:
                    for (int k = 0; k < 90; k++) Throw(k % 3 == 0 ? ClaimGlow.Glint : ClaimGlow.Spark, e.At + Ball3 * 3f, d.Ships[who].Ahead * 14f + Ball3 * 30f, Any(1f, 2.6f), k % 3 == 0 ? 1.1f : 0.13f, 0.05f, k % 2 == 0 ? ClaimLook.Gold : c, 1.7f, 0f, 0.8f);
                    for (int k = 0; k < 3; k++) Ripple(e.At, d.Ships[who].Ahead, 1f + k * 0.35f, 2f, 16f + k * 8f, k == 1 ? ClaimLook.Gold : c, 1.2f);
                    break;
            }
            audio.Happen(d, e, eyes);
        }

        // ---------------------------------------------------------------- all the time

        /// <summary>The cutter's beam, and what it does where it ends. And the arcs that draw ore in.</summary>
        void Beam(Dig d, int i, float dt)
        {
            var m = d.M[i];
            var c = ClaimLook.Of(i);
            var from = Miners[i].Muzzle;
            if (m.Cutting && !d.Over)
            {
                var to = Hit(d, m);
                bool bites = m.Target != Aim.Nothing, takes = bites && m.Target != Aim.Rock && m.Target != Aim.Ship;
                var way = Dig.Unit(to - from, m.Fwd);
                if (!bites) to = from + way * Rules.Reach;
                float far = (to - from).magnitude, shake = 0.85f + 0.15f * Mathf.Sin(clock * 60f);
                var beam = Color.Lerp(c, Color.white, 0.18f);
                glow.Line(from, to, way, way, 0.20f * shake, bites ? 0.26f * shake : 0.02f, beam, 1.5f, ClaimGlow.Beam, i * 0.37f);
                glow.Line(from, to, way, way, 0.75f, bites ? 0.85f : 0.1f, c, 0.22f, ClaimGlow.Beam, i * 0.37f);
                glow.Dot(from, 0.55f * shake, beam, 1.5f);
                if (bites)
                {
                    var hot = takes ? m.Target == Aim.Vein ? ClaimLook.Ores[(int)field.Veins[m.Which].Kind] : ClaimLook.Hot : beam;
                    glow.Dot(to - way * 0.2f, 1.5f * shake, hot, 1.2f);
                    glow.Dot(to - way * 0.2f, 0.7f * shake, Color.white, 1.4f);
                    ClaimLook.Lamp(to - way * 1.1f, hot, 2.4f * shake, 8f);
                    if ((cutIn[i] -= dt) <= 0f)
                    {
                        cutIn[i] = 0.022f;
                        Throw(ClaimGlow.Spark, to, -way * Any(2f, 9f) + Ball3 * 7f, Any(0.25f, 0.7f), 0.05f, 0.01f, Color.Lerp(hot, Color.white, 0.3f), 1.7f, 0f, 0.6f);
                        if (Random.value < 0.35f && m.Target <= Aim.Vein) Chips(to, -way * 3f, 1, 3f, 0.08f, Rubble);
                        if (Random.value < 0.2f) Throw(ClaimGlow.Puff, to, -way * 2f + Ball3, Any(0.5f, 1.1f), 0.25f, 1.1f, Smoke, 0.7f, 0.5f, 1f);
                    }
                }
                else ClaimLook.Lamp(from + way, c, 0.7f, 5f);
            }
            if (m.Drawing >= 0 && m.Awake && d.Pieces[m.Drawing].There)
            {
                Vector3 a = Miners[i].Glove, b = oreAt[m.Drawing], way = b - a;
                float size = Rules.Size[(int)d.Pieces[m.Drawing].Kind];
                glow.Line(a, b, way, way, 0.12f, size * 1.5f, Color.Lerp(c, Color.white, 0.35f), 1.1f, ClaimGlow.Pull, i);
                glow.Dot(b, size * 2.2f, c, 0.55f, ClaimGlow.Ring, 0f, 0.6f);
                glow.Dot(a, 0.5f, c, 1f);
            }
        }

        /// <summary>Where the beam ends, as shown: what it points at may have moved on since the last step.</summary>
        Vector3 Hit(Dig d, Miner m)
        {
            switch (m.Target)
            {
                case Aim.Vein: return field.Spot(m.Which, time) + field.OutOf(m.Which, time) * 0.4f;
                case Aim.Loose: return d.Pieces[m.Which].There ? oreAt[m.Which] : m.Spot;
                case Aim.Rival: return Miners[m.Which].At + Vector3.up * 0.15f;
                default: return m.Spot;
            }
        }

        /// <summary>Flames out of the packs. The harder the push, the longer.</summary>
        void Jets(Dig d, int i, float dt)
        {
            var m = d.M[i];
            var c = ClaimLook.Of(i);
            var body = Miners[i];
            float push = !m.Awake || d.Over ? 0f : m.Boosting ? 1.7f : Mathf.Clamp01(m.Held.Move.magnitude);
            for (int s = 0; s < 2; s++)
            {
                var at = body.Jet(s);
                var way = body.JetWay;
                float lick = 0.85f + 0.15f * Mathf.Sin(clock * 51f + s * 2f + i);
                glow.Dot(at, 0.16f + 0.16f * push, c, 0.5f + 0.7f * push);
                if (push > 0.05f)
                {
                    glow.Line(at, at + way * (0.35f + 0.95f * push) * lick, 0.13f + 0.08f * push, Color.Lerp(c, new Color(0.7f, 0.85f, 1f), 0.45f), 1.3f, ClaimGlow.Jet, s + i * 2);
                    if (m.Boosting) glow.Line(at, at + way * 2.6f * lick, 0.42f, c, 0.55f, ClaimGlow.Jet, s + 4);
                }
            }
            if (push > 1f) ClaimLook.Lamp(body.At + body.JetWay * 1.4f, c, 0.9f, 7f);
            if (push > 0.3f && (jetIn[i] -= dt) <= 0f)
            {
                jetIn[i] = m.Boosting ? 0.028f : 0.075f;
                Throw(ClaimGlow.Soft, body.Jet(Random.value < 0.5f ? 0 : 1) + body.JetWay * 0.9f, body.Vel * 0.55f + body.JetWay * 5f + Ball3, Any(0.35f, 0.75f), 0.22f, 0.65f, c, m.Boosting ? 0.42f : 0.2f, 0f, 1f);
            }
            // Sparks out of a suit that has given out, or is about to
            if ((!m.Awake || m.Heat > 0.55f) && (hurtIn[i] -= dt) <= 0f)
            {
                hurtIn[i] = m.Awake ? 0.12f : 0.05f;
                if (!m.Awake) Sparks(body.At + Ball3 * 0.7f, body.Vel, 2, 5f, ClaimLook.Ice, 0.04f);
                else Throw(ClaimGlow.Puff, body.At + Ball3 * 0.5f, body.Vel * 0.7f + Ball3, Any(0.4f, 0.9f), 0.2f, 0.9f, new Color(0.85f, 0.85f, 0.88f), 0.7f, 0.4f, 1f);
            }
        }

        /// <summary>Veins catch the light now and then, each in its own colour, so that they can be seen from afar.</summary>
        void Glimmer(Dig d)
        {
            for (int k = 0; k < d.Left.Length; k++)
            {
                if (d.Left[k] <= 0f) continue;
                var c = ClaimLook.Ores[(int)field.Veins[k].Kind];
                Vector3 at = field.Spot(k, time), up = field.OutOf(k, time);
                float beat = Mathf.Sin(clock * 1.9f + k * 2.399f), big = field.Veins[k].Kind == Sim.Ore.Crystal ? 1.3f : 1f;
                glow.Dot(at + up * 0.9f, 1.9f * big, c, 0.17f * big);
                if (beat > 0.55f) glow.Dot(at + up * 1.1f, 2.6f * big * (beat - 0.55f) * 2.2f, c, (beat - 0.55f) * 2.4f, ClaimGlow.Glint);
            }
        }

        /// <summary>Specks that hang about everywhere: without them, there'd be no telling how fast one goes.</summary>
        void Motes(Dig d)
        {
            const float box = 34f;
            for (int i = 0; i < 2; i++)
            {
                if (!Watched(i)) continue;
                Vector3 eye = eyes[i].Camera.transform.position, vel = Miners[i].Vel;
                float speed = vel.magnitude, streak = Mathf.Clamp01((speed - 6f) / 26f);
                for (int k = 0; k < 110; k++)
                {
                    // The same specks come round again at the other side of a box that goes along
                    var p = new Vector3(k * 7.13f % 1f, k * 3.71f % 1f, k * 5.37f % 1f) * box;
                    for (int a = 0; a < 3; a++) p[a] = eye[a] + Mathf.Repeat(p[a] - eye[a], box) - box / 2f;
                    float far = (p - eye).magnitude, fade = Mathf.Clamp01((box / 2f - far) / 5f) * Mathf.Clamp01((far - 1.2f) / 2f);
                    if (fade <= 0f) continue;
                    if (streak > 0.02f) glow.Line(p - vel * 0.022f, p + vel * 0.022f, 0.022f, new Color(0.8f, 0.85f, 0.95f), fade * (0.35f + 0.5f * streak), ClaimGlow.Spark);
                    else glow.Dot(p, 0.045f, new Color(0.8f, 0.85f, 0.95f), fade * 0.8f);
                }
            }
        }

        /// <summary>What was thrown about.</summary>
        void Bursts(float dt)
        {
            for (int k = 0; k < waves.Length; k++)
            {
                ref var w = ref waves[k];
                if (w.Life <= 0f) continue;
                if ((w.Age += dt) >= w.Life) { w.Life = 0f; continue; }
                float u = w.Age / w.Life, size = Mathf.Lerp(w.From, w.To, 1f - (1f - u) * (1f - u)), bright = w.Bright * (1f - u);
                if (w.Way == Vector3.zero) glow.Dot(w.Pos, size, w.Color, bright, w.Kind, 0f, u); else glow.Flat(w.Pos, w.Way, size, w.Color, bright, w.Kind, 0f, u);
                if (w.Lamp > 0f) ClaimLook.Lamp(w.Pos, w.Color, w.Lamp * (1f - u), 9f + w.To * 1.4f);
            }
            for (int k = 0; k < bits.Length; k++)
            {
                ref var b = ref bits[k];
                if (b.Life <= 0f) continue;
                if ((b.Age += dt) >= b.Life) { b.Life = 0f; continue; }
                b.Way *= Mathf.Exp(-b.Drag * dt);
                b.Pos += b.Way * dt;
                float u = b.Age / b.Life, size = Mathf.Lerp(b.From, b.To, b.Kind == ClaimGlow.Puff || b.Kind == ClaimGlow.Fire ? Mathf.Sqrt(u) : u);
                if (b.Kind == ClaimGlow.Spark) glow.Line(b.Pos - b.Way * 0.05f, b.Pos, size, b.Color, b.Bright * (1f - u));
                else if (b.Kind == ClaimGlow.Fire || b.Kind == ClaimGlow.Chip) glow.Dot(b.Pos, size, b.Color, b.Kind == ClaimGlow.Chip ? Mathf.Clamp01((1f - u) * 4f) : b.Bright, b.Kind, b.Seed, u, 1f);
                else glow.Dot(b.Pos, size, b.Color, b.Bright * (b.Covers > 0f ? Mathf.Min(1f, u * 8f) * (1f - u) : 1f - u), b.Kind, b.Seed, u, b.Covers);
            }
        }
    }
}
