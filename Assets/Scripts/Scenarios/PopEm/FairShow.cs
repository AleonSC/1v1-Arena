using System.Collections.Generic;
using Fair.Sim;
using UnityEngine;
using Event = Fair.Sim.Event;

namespace Fair
{
    /// <summary>Where something is looked at from.</summary>
    public struct Seen { public Vector3 Eye; public Quaternion Turn; public float Fov, Wide; }

    /// <summary>A few points over the place they were made at. The HUD writes them.</summary>
    public struct Tag { public Vector3 At; public int Who, Points; public float T; public const float Lasts = 0.9f; }

    /// <summary>
    /// Everything there is to see: where it stands and how it moves, from the state of the game and what has happened lately. It only says what
    /// to draw (see FairStage), for one pair of eyes at a time. FairFolk.cs has whoever has a face.
    /// </summary>
    public sealed partial class FairShow
    {
        public Game Game;
        /// <summary>Between the last step and the next, 0 to 1.</summary>
        public float Blend;
        /// <summary>Seconds, and bars of the music.</summary>
        public float Now, Beat;
        public readonly List<Tag> Tags = new List<Tag>();
        /// <summary>Shakes a player's picture, in metres.</summary>
        public readonly float[] Shake = new float[2];
        public float Flash;

        struct Bit { public string Mesh; public Vector3 At, Vel; public float T, Lasts, Size, Spin, Turn, Fall, Tone; public int Paint, Kind; }
        const int Loose = 0, Word = 1, Spark = 2, Trace = 3, Smoke = 4;
        readonly List<Bit> bits = new List<Bit>();
        struct Mark { public Vector3 At; public int Stop, Who; public float Turn; }
        readonly List<Mark> marks = new List<Mark>();
        /// <summary>The tents: when each last threw somebody, how hard, and how far it's pressed down now.</summary>
        readonly float[] landed = new float[9], threw = new float[9], pressed = new float[9];
        readonly System.Random any = new System.Random(3);
        int seenAt = -1;
        float clearedAt = -99f;

        float R(float a, float b) => a + (b - a) * (float)any.NextDouble();
        Vector3 Out(float r) => new Vector3(R(-r, r), R(-r, r), R(-r, r));
        float Since => Game.Since + Blend * Rules.Frame;

        public FairShow(Game game) { Game = game; for (int i = 0; i < 2; i++) { was[i] = game.P[i].Pos; body[i] = 0f; shot[i] = -9f; shoved[i] = -9f; pushed[i] = -9f; scored[i] = -9f; } for (int i = 0; i < landed.Length; i++) landed[i] = -9f; }

        // ---------------------------------------------------------------- what has happened

        void Add(string mesh, Vector3 at, Vector3 vel, float lasts, float size, int kind = Loose, float fall = 0f, float spin = 0f, int paint = 0, float tone = 0.9f, float turn = 0f)
        {
            if (bits.Count > 260) bits.RemoveAt(0);
            bits.Add(new Bit { Mesh = mesh, At = at, Vel = vel, Lasts = lasts, Size = size, Kind = kind, Fall = fall, Spin = spin, Paint = paint, Tone = tone, Turn = turn });
        }
        void Say(string word, Vector3 at, float size, float lasts = 0.5f) => Add(word, at, new Vector3(0f, 0.25f, 0f), lasts, size, Word, turn: R(-10f, 10f));
        void Puffs(Vector3 at, int n, float wide, float size) { for (int i = 0; i < n; i++) Add("Puff", at + Out(wide) * 0.5f, new Vector3(R(-1f, 1f), R(0.3f, 1.2f), R(-1f, 1f)) * (wide + 0.3f), R(0.3f, 0.55f), size * R(0.7f, 1.2f), Smoke); }
        void Stars(Vector3 at, int n, float speed) { for (int i = 0; i < n; i++) Add("Star", at, Out(1f).normalized * speed * R(0.6f, 1f) + Vector3.up * speed * 0.5f, R(0.45f, 0.8f), R(0.9f, 1.4f), Spark, 9f, 300f); }
        void Drops(Vector3 at, int n, float speed, float size) { for (int i = 0; i < n; i++) Add("Drop", at + Out(0.3f), new Vector3(R(-1f, 1f), R(0.8f, 1.8f), R(-0.7f, 0.7f)) * speed, R(0.5f, 0.9f), size * R(0.6f, 1.2f), Loose, 14f); }
        void Scraps(Vector3 at, int n, float speed, int paint, float tone = 0.9f) { for (int i = 0; i < n; i++) Add("Chip", at, Out(1f).normalized * speed * R(0.5f, 1f) + Vector3.up * 1.2f, R(0.5f, 1f), R(0.7f, 1.3f), Loose, 7f, 500f, paint, tone); }

        /// <summary>Before each step: where everybody was.</summary>
        public void Before() { for (int i = 0; i < 2; i++) { was[i] = Game.P[i].Pos; lag[i] = Game.P[i].Lag; } }

        public void Hear(Event e)
        {
            int who = Mathf.Clamp(e.Who, 0, 1), paint = who + 1;
            switch (e.Kind)
            {
                case Ev.Shot:
                    shot[who] = Now;
                    Add("Flash", muzzle[who], Vector3.zero, 0.07f, R(0.75f, 1f), Spark, turn: R(0f, 90f));
                    Add("Dash", muzzle[who], e.At, 0.10f, 1f, Trace);
                    if (e.N == 0) { Puffs(e.At, 1, 0.05f, 0.35f); Leave(e.At, who); }
                    break;
                case Ev.Pop: Say("WordPop", e.At, 1f, 0.42f); Scraps(e.At, 7, 3f, 0, 0.6f); Score(e); break;
                case Ev.Ghost: Stars(e.At, 5, 2f); Score(e); break;
                case Ev.Hat: hatAt = Now; hatFrom = e.At; Say("WordPow", e.At + Vector3.up * 0.2f, 0.9f); Stars(e.At, 6, 3f); Score(e); break;
                case Ev.Cup: Say("WordClang", e.At + Vector3.up * 0.3f + Vector3.back * 0.3f, 1.1f, 0.4f); Score(e); break;
                case Ev.Clown: Drops(e.At + Vector3.back * 0.3f, 5, 2.2f, 0.05f); Score(e); break;
                case Ev.Burst: Say("WordPop", e.At + Vector3.back * 0.2f, 1.7f, 0.6f); Scraps(e.At, 16, 5f, paint); Shaken(0.05f); Score(e); break;
                case Ev.Hole: Stars(e.At + Vector3.back * 0.2f, 7, 3f); Add("Bowl", e.At, new Vector3(R(-1.5f, 1.5f), 5f, -2.4f), 1.2f, 0.6f, Loose, 14f, 420f); Score(e); break;
                case Ev.Swish: Say("WordSwish", new Vector3(e.At.x * 0.3f, 6.5f, Track.Ring.z + 1.4f), 1.3f, 0.5f); Stars(e.At + Vector3.up * 0.3f, 8, 4f); Score(e); break;
                case Ev.Stray: Say(Game.At == 3 ? "WordBonk" : "WordPop", e.At, 0.9f, 0.4f); Scraps(e.At, 6, 3f, 0, 0.6f); Score(e); break;
                case Ev.Clunk: Say("WordClang", e.At + Vector3.back * 0.15f, 0.55f, 0.3f); break;
                case Ev.Jump: Puffs(e.At, 2, 0.25f, 0.45f); break;
                case Ev.Vault: Puffs(e.At, 3, 0.3f, 0.5f); break;
                case Ev.Land: Puffs(e.At, 3, 0.35f, 0.5f); landedAt[who] = Now; break;
                case Ev.Dip: Puffs(e.At, 2, 0.3f, 0.4f); break;
                case Ev.Bounce:
                {
                    int tent = Mathf.Clamp(e.What, 0, 8);
                    landed[tent] = Now; threw[tent] = e.N > 0 ? 0.13f : 0.07f;
                    // Every other time they turn over in the air, if they're going somewhere and don't need their eyes
                    var p = Game.P[who];
                    thrown[who]++;
                    over[who] = e.N > 0 && thrown[who] % 2 == 1 && !Aiming(p) && new Vector2(p.Vel.x, p.Vel.z).sqrMagnitude > 9f;
                    if (e.N > 0) Say("WordBoing", e.At + Vector3.up * 0.2f + Vector3.right * 0.9f, 1f, 0.45f);
                    break;
                }
                case Ev.Head: hit[Mathf.Clamp(e.What, 0, Track.People - 1)] = Now; Say("WordBonk", e.At + Vector3.up * 0.1f, 0.9f, 0.4f); Stars(e.At, 4, 2.4f); break;
                case Ev.Bump: hit[Mathf.Clamp(e.What, 0, Track.People - 1)] = Now; Say("WordPow", e.At + Vector3.up * 1.2f, 0.9f, 0.4f); Stars(e.At + Vector3.up, 6, 3f); Shake[who] = 0.12f; break;
                case Ev.Shove: pushed[who] = Now; break;
                case Ev.Shoved: shoved[who] = Now; Say("WordPow", e.At + Vector3.up * 0.7f, 0.9f, 0.4f); Stars(e.At + Vector3.up * 0.6f, 5, 3f); Shake[who] = 0.12f; break;
                case Ev.Caught: Puffs(e.At, 6, 0.6f, 0.8f); Stars(e.At + Vector3.up * 0.6f, 5, 3f); break;
                case Ev.Splash: Drops(e.At + Vector3.up * 0.2f, 14, 3f, 0.09f); if (Now - splashed[who] > 1.5f) Say("WordSplash", e.At + Vector3.up * 1.1f + Vector3.forward * 1.2f, 1f, 0.45f); splashed[who] = Now; break;
                case Ev.Crash: Say("WordPow", e.At + Vector3.up * 1.2f + Vector3.forward * 0.5f, 1.2f, 0.45f); Stars(e.At + Vector3.up, 8, 4f); Drops(e.At, 10, 3.4f, 0.09f); Shake[who] = 0.22f; shoved[who] = Now; break;
                case Ev.Ramp: Drops(e.At, 8, 3f, 0.08f); break;
                case Ev.Grab: Puffs(e.At + Vector3.up, 3, 0.3f, 0.5f); break;
                case Ev.Knocked: Say("WordBonk", e.At + Vector3.back * 0.4f, 1f, 0.45f); Stars(e.At, 6, 3f); Shake[who] = 0.15f; shoved[who] = Now; break;
                case Ev.Flat: Puffs(e.At, 7, 0.7f, 0.9f); Stars(e.At + Vector3.up * 0.3f, 6, 4f); Shake[who] = 0.25f; landedAt[who] = Now; break;
                case Ev.Cleared:
                    clearedAt = Now; Shaken(0.12f);
                    if (e.N == 2) { for (int i = 0; i < 10; i++) Drops(new Vector3(R(-4f, 4f), 1f, 88f), 6, 5f, 0.12f); Say("WordSplash", new Vector3(0f, 4.4f, 91f), 3f, 0.8f); }
                    break;
                case Ev.Ding:
                    Shaken(0.3f); Flash = 1f;
                    break;
                case Ev.Pad: Puffs(e.At, 6, 0.6f, 0.9f); Say("WordPow", e.At + Vector3.up * 0.7f, 1.2f, 0.5f); Score(e); break;
            }
        }

        void Shaken(float much) { for (int i = 0; i < 2; i++) Shake[i] = Mathf.Max(Shake[i], much); }

        void Score(Event e)
        {
            scored[e.Who] = Now;
            if (Tags.Count > 14) Tags.RemoveAt(0);
            Tags.Add(new Tag { At = e.At, Who = e.Who, Points = e.N });
        }

        /// <summary>A hole in the wall behind it all.</summary>
        void Leave(Vector3 at, int who)
        {
            if (Game.At != 0 || Mathf.Abs(at.z - Track.Wall) > 0.01f) return;
            if (marks.Count > 40) marks.RemoveAt(0);
            marks.Add(new Mark { At = at, Who = who, Turn = R(0f, 360f) });
        }

        bool rung, topped;
        public void Advance(float dt)
        {
            Now += dt;
            fled += dt * (Drill < Drawn ? 0.3f : 1f);
            Flash = Mathf.Max(0f, Flash - dt * 5f);
            for (int i = 0; i < 2; i++) { Shake[i] = Mathf.Max(0f, Shake[i] - dt * 0.6f); Follow(i, dt); }
            for (int i = 0; i < pressed.Length; i++)
            {
                // As far down as whoever is in it
                float by = 0f;
                foreach (var p in Game.P)
                {
                    if (p.Act != Act.Sag || p.Home != i) continue;
                    float roof = Track.Roof(Track.Tents[i], p.Pos.x, p.Pos.z);
                    if (roof > 0f) by = Mathf.Max(by, Mathf.Clamp(1f - Spot(p.Who).y / roof, 0f, 0.24f));
                }
                pressed[i] = Mathf.Lerp(pressed[i], by, 1f - Mathf.Exp(-dt * 40f));
            }
            for (int i = Tags.Count - 1; i >= 0; i--) { var t = Tags[i]; t.T += dt; t.At.y += dt * 0.5f; Tags[i] = t; if (t.T > Tag.Lasts) Tags.RemoveAt(i); }
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.T += dt;
                if (b.T > b.Lasts) { bits.RemoveAt(i); continue; }
                if (b.Kind != Trace) { b.Vel.y -= b.Fall * dt; b.At += b.Vel * dt; }
                if (b.Kind == Smoke) b.Vel *= 1f - 4f * dt;
                bits[i] = b;
            }
            // When the puck goes through the top
            if (Game.Struck < 0f) rung = topped = false;
            else if (!rung && Game.Struck > Rise)
            {
                rung = true; Shaken(0.35f); Flash = 1f;
                Say("WordDing", new Vector3(-1.75f, 4.3f, 226.8f), 1f, 1.3f);
                Stars(new Vector3(0f, 4.6f, 227.3f), 16, 6f);
            }
            if (!topped && Game.Struck > Rise + 1.4f) { topped = true; Say("WordMax", new Vector3(-1.75f, 4.3f, 226.8f), 1f, 9f); }
            if (rung && !Game.Over && Now - rained > 0.03f) { rained = Now; Add("Chip", new Vector3(R(-4.5f, 4.5f), 6.6f, 226f + R(-2.4f, 1.6f)), new Vector3(R(-0.5f, 0.5f), -1.6f, 0f), 3.4f, R(0.9f, 1.4f), Loose, 0.2f, R(100f, 500f), any.Next(4) == 0 ? 1 : any.Next(3) == 0 ? 2 : 0, any.Next(2) == 0 ? 0.95f : 0.3f); }
            Splashing(dt);
        }
        float rained;
        /// <summary>Seconds the puck takes to the top.</summary>
        public const float Rise = 0.42f;

        // ---------------------------------------------------------------- all of it

        FairStage s;
        Seen eye;
        Quaternion facing;
        static readonly Vector3 one = Vector3.one;
        static Matrix4x4 M(Vector3 at, Quaternion turn, Vector3 size) => Matrix4x4.TRS(at, turn, size);
        static Matrix4x4 M(Vector3 at, float yaw = 0f, float size = 1f) => Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), one * size);
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        static float Back(float t) { t = Mathf.Clamp01(t) - 1f; return 1f + t * t * (2.7f * t + 1.7f); }
        static float Grey(float v) => Mathf.Pow(v, 1f / 2.2f);

        /// <summary>Draws it for one camera. whose: whose picture it is, or -1 for both.</summary>
        public void Draw(FairStage stage, Seen from, int whose)
        {
            s = stage; eye = from; facing = from.Turn;
            float z = eye.Eye.z, since = Since;
            int at = Game.At;
            if (at != seenAt) { seenAt = at; if (at != 0) marks.Clear(); }
            s.Sky();
            // The canvas at the back goes along
            s.Draw("Far", M(new Vector3(eye.Eye.x * 0.8f, 0f, z + 4f)));
            s.Draw("WheelLegs", M(new Vector3(26f + eye.Eye.x * 0.8f, 14.6f, z + 66f), -12f)); s.Draw("Wheel", M(new Vector3(26f + eye.Eye.x * 0.8f, 14.6f, z + 66f), Quaternion.Euler(0f, -12f, 0f) * Quaternion.Euler(0f, 0f, Now * 5f), one));

            float flood = at > 3 ? 1f : at == 3 ? Ease(since / 1.1f) : 0f;
            if (z < 90f) { s.Draw("GroundA", M(Vector3.zero)); s.Draw("GroundABits", M(Vector3.zero)); }
            if (z < 200f && z > 20f) { if (flood <= 0f) s.Draw("GroundB", M(Vector3.zero)); else Water(flood); }
            if (z > 110f) { s.Draw("GroundC", M(Vector3.zero)); s.Draw("GroundCBits", M(Vector3.zero)); }

            if (z < 14f) Booth(at, since);
            if (z < 52f && Game.Hard) { s.Draw("Street", M(Vector3.zero)); Cups(at, since); }
            if (z < 96f && z > 3f) Roofs(at, since);
            if (at >= 3 && z > 60f && z < 214f) Afloat(at, since);
            if (at >= 3 && z > 130f) Climbing(at, since);
            if (at >= 4) Hammer(at);
            if (at > 0) Strays(at, since);
            People(at, since);
            for (int i = 0; i < 2; i++) Player(i, whose);
            Bits();
        }

        /// <summary>Something that faces whoever looks.</summary>
        void Card(string mesh, Vector3 at, float size, float roll = 0f, float tone = 0.9f, int paint = 0, int key = 0) => s.Draw(mesh, M(at, facing * Quaternion.Euler(0f, 0f, roll), one * size), tone, paint, 0f, key);
        void Shade(Vector3 at, float wide, float deep = 0f) => s.Draw("Disc", M(new Vector3(at.x, at.y + 0.035f, at.z), Quaternion.identity, new Vector3(wide, 1f, deep > 0f ? deep : wide * 0.75f)), 0.42f);

        void Bits()
        {
            for (int i = 0; i < bits.Count; i++)
            {
                var b = bits[i];
                float u = b.T / b.Lasts;
                switch (b.Kind)
                {
                    case Word: Card(b.Mesh, b.At, b.Size * Back(b.T / 0.12f) * (1f - Ease((u - 0.82f) / 0.18f)), b.Turn + 3f * Mathf.Sin(b.T * 40f) * (1f - u), key: i % 5); break;
                    case Spark: Card(b.Mesh, b.At, b.Size * (b.Mesh == "Flash" ? 1f : 1f - u * u), b.Turn + b.Spin * b.T, b.Tone, b.Paint, i % 7); break;
                    case Smoke: Card(b.Mesh, b.At, b.Size * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(u + 0.12f), 0.6f)), i * 50f, key: i % 9); break;
                    case Trace:
                        Vector3 way = b.Vel - b.At; float far = way.magnitude;
                        if (far < 0.5f) break;
                        float from = Mathf.Clamp01(u * 1.3f - 0.3f), to = Mathf.Clamp01(u * 1.3f + 0.25f);
                        if (to - from > 0.01f) s.Draw("Dash", M(b.At + way * from, Quaternion.FromToRotation(Vector3.up, way / far), new Vector3(1f, far * (to - from), 1f)));
                        break;
                    default:
                        var turn = b.Mesh == "Drop" ? Quaternion.FromToRotation(Vector3.up, b.Vel.sqrMagnitude > 0.01f ? b.Vel.normalized : Vector3.up) : Quaternion.Euler(b.Spin * b.T + i * 40f, i * 77f, b.Spin * 0.7f * b.T);
                        s.Draw(b.Mesh, M(b.At, turn, one * (b.Size * (1f - Ease((u - 0.7f) / 0.3f)))), b.Tone, b.Paint, 0f, i % 11);
                        break;
                }
            }
        }

        // ---------------------------------------------------------------- the booth

        static readonly float[] greys = { 0.62f, 0.3f, 0.8f, 0.42f, 0.72f, 0.24f, 0.52f };

        /// <summary>How far something that fell over backwards has got, in degrees; 90 is flat.</summary>
        static float Fallen(float t) => t < 0.55f ? 90f * (t / 0.55f) * (t / 0.55f) : 90f - 7f * Mathf.Abs(Mathf.Sin((t - 0.55f) * 11f)) * Mathf.Exp(-(t - 0.55f) * 6f);

        void Booth(int at, float since)
        {
            s.Draw("Booth", M(Vector3.zero)); s.Draw("BoothSides", M(Vector3.zero));
            for (int i = 0; i < 2; i++) Number(Game.P[i].Score, new Vector3(i == 0 ? -1.4f : 1.4f, 2.77f, -0.78f), Quaternion.Euler(8f, 0f, i == 0 ? 4f : -4f));
            float down = at == 0 ? 0f : at == 1 ? Fallen(since) : 90f;
            var hinge = M(new Vector3(0f, 0.04f, 1.54f), Quaternion.Euler(down, 0f, 0f), one);
            s.Draw("BoothBack", hinge);
            var back = hinge * M(new Vector3(0f, -0.04f, -1.54f));
            foreach (var m in marks) s.Draw("Nick", back * M(m.At + Vector3.back * 0.012f, Quaternion.Euler(0f, 0f, m.Turn), one));
            for (int i = 0; i < Rules.Balloons; i++)
            {
                var t = Game.Main[i];
                if (at == 0 && Game.Sudden) { if (i > 0) break; }
                var spot = Track.Balloon(i);
                if (at == 0 ? t.State == 2 && (t.Who >= 0) : i % 3 != 0) s.Draw("Splat" + i % 3, back * M(new Vector3(spot.x, spot.y, Track.Wall - 0.035f), Quaternion.Euler(0f, 0f, i * 47f), one * (at == 0 ? Back(t.T / 0.09f) : 1f)), 0.94f, at == 0 ? t.Who + 1 : 1 + i % 2, 0f, i);
                if (at != 0 || t.State != 1) continue;
                var here = Game.BalloonAt(i) + Vector3.up * 0.01f;
                float size = Game.Sudden ? 1f : Back(Mathf.Clamp01(t.T / Rules.Swell)), sway = Mathf.Sin(Now * 2.1f + i * 1.7f);
                if (size < 0.05f) continue;
                // They flinch when something goes off
                float fear = Mathf.Max(Mathf.Exp(-(Now - shot[0]) * 5f), Mathf.Exp(-(Now - shot[1]) * 5f)), k = 0.03f * fear * Mathf.Sin(Now * 60f + i);
                s.Draw("Balloon" + (t.N & 3), M(here + new Vector3(k, 0f, 0f), Quaternion.Euler(0f, 0f, 5f * sway), new Vector3(size * (1f - 0.08f * fear), size * (1f + 0.10f * fear), size)), t.Who >= 0 ? 0.94f : Grey(greys[(i * 3 + i / 7 * 2) % 7]), t.Who + 1, 0f, i);
            }
            foreach (var g in Game.Ghosts)
            {
                if (!g.On) continue;
                float k = Ease(g.T / 0.3f) * (1f - Ease((g.T - Ghost.Lasts + 0.3f) / 0.3f));
                Card("Soul", g.At, k, 10f * Mathf.Sin(g.T * 3.4f + g.From.x));
            }
        }

        /// <summary>On the plates over the counter.</summary>
        void Number(int n, Vector3 at, Quaternion turn)
        {
            int digits = 1; for (int v = n; v >= 10; v /= 10) digits++;
            float apart = digits < 4 ? 0.125f : 0.42f / digits;
            var row = M(at, turn, one * (digits < 5 ? 1f : 4f / digits));
            for (int k = 0; k < digits; k++, n /= 10) s.Draw("Digit" + n % 10, row * M(new Vector3(((digits - 1) * 0.5f - k) * apart, 0f, 0f)));
        }

        void Cups(int at, float since)
        {
            if (at > 2) return;
            s.Draw("Cups", M(Vector3.zero));
            float down = at < 2 ? 0f : Fallen(since), gone = at < 2 ? 1f : 1f - Ease((since - 0.7f) / 0.25f);
            if (gone > 0.01f) s.Draw("CupsBack", M(new Vector3(0f, 0f, 45.7f), Quaternion.Euler(down, 0f, 0f), one * gone));
            if (at > 1) return;
            for (int i = 0; i < Game.Most; i++)
            {
                var t = Game.Main[i];
                Sim.Game.Cup(i, out _, out int row, out _, out _);
                var spot = Game.CupAt(i) + Vector3.down * 0.155f;
                if (at < 1) { s.Draw("Cup", M(spot, 180f * 0f, 1.29f), key: i); continue; }
                if (t.State == 1)
                {
                    float drop = Game.Wave > 1 ? Mathf.Max(0f, 1f - t.T * 3.2f + row * 0.35f) : 0f;
                    float shake = Mathf.Exp(-Mathf.Min(Now - shot[0], Now - shot[1]) * 6f) * 3f * Mathf.Sin(Now * 50f + i);
                    s.Draw("Cup", M(spot + Vector3.up * drop * drop * 2.5f, Quaternion.Euler(0f, 0f, shake), one * 1.29f), key: i);
                }
                else if (t.State == 2 && t.T < 1.3f)
                {
                    float u = t.T, vx = (Track.Any(i, 71) - 0.5f) * 3.6f, vy = 1.6f + 2.6f * Track.Any(i, 72), vz = 0.6f - 1.4f * Track.Any(i, 73);
                    var p = spot + new Vector3(vx * u, vy * u - 7f * u * u, vz * u);
                    if (p.y < 0.1f) p.y = 0.1f;
                    s.Draw("Cup", M(p, Quaternion.Euler(u * 500f * (vz + 0.2f), 0f, -u * 260f * vx), one * (1.29f * (1f - Ease((u - 1.05f) / 0.25f)))), key: i);
                }
            }
        }

        // ---------------------------------------------------------------- roof to roof

        void Roofs(int at, float since)
        {
            if (at > 3) return;
            s.Draw("Roofs", M(Vector3.zero));
            for (int i = 0; i < Track.Tents.Length; i++)
            {
                var t = Track.Tents[i];
                float u = Now - landed[i], w = pressed[i] - (u < 1.4f ? Mathf.Exp(-u * 4f) * Mathf.Sin(u * 19f) * threw[i] : 0f);
                s.Draw("Tent" + i, M(new Vector3(t.X, 0f, t.Z), Quaternion.identity, new Vector3(1f + w * 0.35f, 1f - w, 1f + w * 0.35f)));
            }
            // The stage goes under when the pipes burst
            float sink = at < 3 ? 0f : Ease(since / 1.3f);
            if (sink >= 1f) return;
            var floor = M(new Vector3(0f, -9.5f * sink, Track.StageFrom), Quaternion.Euler(-14f * sink, 0f, 9f * sink), one);
            s.Draw("Stage", floor);
            var base_ = floor * M(new Vector3(0f, 0f, -Track.StageFrom));
            for (int i = 0; i < 5; i++)
            {
                var t = Game.Main[i];
                bool now = at == 2, burst = now && t.State == 2;
                float turn = now && !burst ? Track.Turn(i, since) : 0f, hurt = now ? Mathf.Exp(-t.T * 9f) * (t.N > 0 ? 1f : 0f) : 0f, open = now && !burst ? Track.Mouth(i, since) : burst ? 1f : 0.5f;
                var head = base_ * M(Track.Clown(i), Quaternion.Euler(-14f * hurt, turn, burst ? 24f * (i % 2 == 0 ? 1f : -1f) : 5f * Mathf.Sin(Now * 3f + i)), one * 1.2f);
                s.Draw("Clown", head, key: i);
                if (open > 0.08f) s.Draw("Mouth", head * M(new Vector3(0f, -0.03f * (1f - open), 0f), Quaternion.identity, new Vector3(1f, 0.25f + 0.75f * open, 1f)));
                if (burst) s.Draw("Crossed", head);
                if (!burst && t.N > 0 && now) { float k = Back(t.T / 0.16f), big = Mathf.Lerp(0.55f, 2.7f, (t.N - 1 + k) / Rules.Full); s.Draw("Loon", base_ * M(Track.Clown(i) + new Vector3(0f, 0.62f + big * 0.25f, 0f), Quaternion.Euler(0f, 0f, 6f * Mathf.Sin(Now * 5f + i)), one * big), 0.94f, t.Who + 1, 0f, i); }
                if (burst) s.Draw("Jet", head * M(new Vector3(0f, -0.04f, -0.2f), Quaternion.identity, new Vector3(1f + 0.15f * Mathf.Sin(Now * 30f + i), 1f, 1f + 0.06f * Mathf.Sin(Now * 23f))), key: i);
            }
        }

        // ---------------------------------------------------------------- water

        void Water(float flood)
        {
            float low = -1.6f * (1f - flood);
            s.Draw("Sea", M(new Vector3(0f, low - 0.16f, 0f)));
            float from = Mathf.Max(83f, eye.Eye.z + 0.6f);
            for (int k = Mathf.CeilToInt(from / 1.25f); k * 1.25f < Mathf.Min(194.5f, eye.Eye.z + 60f); k++)
            {
                float z = k * 1.25f, near = Mathf.Clamp01((z - eye.Eye.z - 0.6f) / 1.6f);
                if (k % 2 == 1 && z > eye.Eye.z + 24f) continue;
                float side = 0.62f * (k % 2) * 0.5f + 0.32f * Mathf.Sin(Now * 1.7f + k * 1.9f), up = Track.Wave(0f, z, Since);
                s.Draw(k % 3 == 0 ? "CrestA" : k % 3 == 1 ? "CrestB" : "CrestC", M(new Vector3(eye.Eye.x * 0.4f + side, low + up - 0.10f - 0.4f * (1f - near), z), Quaternion.identity, new Vector3(1.55f, 1f, 1f)), key: k);
            }
        }

        void Splashing(float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                var p = Game.P[i];
                if (p.Act != Act.Ride || p.Pos.y > Track.Water + 0.3f || R(0f, 1f) > dt * 26f) continue;
                float side = R(0f, 1f) < 0.5f ? -1f : 1f;
                Add("Drop", p.Pos + new Vector3(side * 0.55f, 0.15f, R(-0.6f, 0.7f)), new Vector3(side * R(1f, 2.4f), R(1.6f, 3f), p.Vel.z * 0.55f), 0.6f, R(0.05f, 0.09f), Loose, 11f);
            }
        }

        void Afloat(int at, float since)
        {
            if (eye.Eye.z < 196f) s.Draw("Flooded", M(Vector3.zero));
            for (int i = 0; i < Track.Things.Length && eye.Eye.z < 194f; i++)
            {
                var t = Track.Things[i];
                if (t.Z < eye.Eye.z - 1f || t.Z > eye.Eye.z + 70f) continue;
                var p = new Vector3(t.X, Track.Wave(t.X, t.Z, since), t.Z);
                var tilt = Quaternion.Euler(5f * Mathf.Sin(Now * 1.9f + i), 0f, 6f * Mathf.Sin(Now * 1.5f + i * 2f));
                switch (t.Kind)
                {
                    case Track.Junk.Barrel: s.Draw("Barrel", M(p, tilt, one * 1.1f), key: i); Folk(i, p + Vector3.up * 0.02f, 180f + 30f * Mathf.Sin(i), Pose.Scared(Pose.Stand(Now), Now + i), Face.Scream); break;
                    case Track.Junk.Post: s.Draw("Post", M(new Vector3(t.X, 0f, t.Z), Quaternion.Euler(0f, 0f, 6f * Mathf.Sin(i * 3f)), one), key: i); Folk(i, p + new Vector3(0.02f, 0.75f, -0.2f), 8f, Hug(i), Face.Scream, 0.95f); break;
                    case Track.Junk.Roof: s.Draw("Roof", M(p, tilt, one * 1.05f), key: i); break;
                    case Track.Junk.Log: s.Draw("Log", M(p, Quaternion.Euler(0f, 0f, 2f * Mathf.Sin(Now + i)), one), key: i); break;
                    default: s.Draw("Ramp", M(new Vector3(t.X, 0f, t.Z), Quaternion.identity, one), key: i); break;
                }
            }
        }

        void Climbing(int at, float since)
        {
            s.Draw("Ski", M(Vector3.zero)); s.Draw("Shelf", M(Vector3.zero));
            float down = at < 4 ? 0f : Mathf.Min(74f, Fallen(since)), gone = at < 4 ? 1f : 1f - Ease((since - 0.55f) / 0.25f);
            if (gone > 0.01f)
            {
                s.Draw("SkiBack", M(new Vector3(0f, 0f, 207.4f), Quaternion.Euler(down, 0f, 0f), one * gone));
                if (at < 4) for (int i = 0; i < Track.Lanes * Track.Each; i++)
                {
                    var t = Game.Main[i];
                    float r = Track.HoleSize(i), shut = at < 3 || t.State <= 1 ? 1f : 0f, move = t.State == 0 ? 1f : Mathf.Clamp01(t.T / 0.14f);
                    if (shut < 0.5f) move = 1f - move;
                    var tilt = M(Track.Hole(i) + new Vector3(0f, 0.02f, -0.045f), Quaternion.Euler(31f, 0f, 0f), one);
                    // The lid swings up; behind it somebody small looks out
                    if (t.State == 3) { s.Draw("Lid", tilt * M(Vector3.zero, Quaternion.Euler(0f, 0f, t.T * 700f), new Vector3(r, r, r * 0.7f)), 0.94f, t.Who + 1, 0f, i); continue; }
                    if (move > 0.02f) s.Draw("Lid", tilt * M(new Vector3(0f, r, 0f), Quaternion.Euler(-100f * (1f - move), 0f, 0f), one) * M(new Vector3(0f, -r, 0f), Quaternion.identity, new Vector3(r, r, r * 0.7f)), 0.40f, 0, 0f, i);
                    if (move < 0.6f) s.Draw("Bowl", tilt * M(new Vector3(0f, -0.02f + 0.02f * Mathf.Sin(Now * 9f + i), 0.05f - 0.10f * (1f - move)), Quaternion.identity, one * (r * 3.9f)), key: i);
                }
            }
            if (at != 4) return;
            for (int i = 0; i < Track.Prizes; i++)
            {
                if (!Track.Prize(i, since, out var p)) continue;
                var spin = Quaternion.Euler(Now * 140f + i * 50f, i * 60f, Now * 170f);
                if (i % 3 == 0) s.Draw("Gift", M(p, spin, one * 1.25f), key: i); else s.Draw("Bear", M(p, spin, one * 1.5f) * M(new Vector3(0f, -0.25f, 0f)), i % 2 == 0 ? 0.8f : 0.6f, 0, 0f, i);
            }
        }

        // ---------------------------------------------------------------- the hoop, and the hammer

        void Hammer(int at)
        {
            s.Draw("Plaza", M(Vector3.zero)); s.Draw("Hammer", M(Vector3.zero));
            if (at == 4)
            {
                var t = Game.Main[0];
                float flip = t.State == 2 ? Mathf.Clamp01(t.T / Track.Flip) : 1f;
                var p = Track.Bullseye(Since);
                Shade(p, 1.62f, 1.62f);
                s.Draw("Bullseye", M(p + Vector3.up * (0.1f + 1.4f * Mathf.Sin(flip * Mathf.PI)), Quaternion.Euler(360f * Ease(flip), 0f, 0f), one));
            }
            float hit = Game.Struck, pressed = hit >= 0f ? Mathf.Exp(-hit * 7f) : 0f;
            s.Draw("PadTop", M(new Vector3(0f, 0.16f - 0.08f * pressed, 226.2f), Quaternion.Euler(9f * pressed, 0f, -6f * pressed), one));
            // The puck goes straight through the top, and takes the bell along
            float up = hit < 0f ? 0f : Mathf.Clamp01(hit / Rise), y = Mathf.Lerp(0.5f, 4.3f, up);
            if (hit < Rise) s.Draw("Puck", M(new Vector3(0f, y, 227.52f), Quaternion.Euler(-90f, 0f, 0f), one * 0.8f));
            float off = Mathf.Max(0f, hit - Rise);
            if (hit < Rise) s.Draw("Bell", M(new Vector3(0f, 4.62f, 227.6f)));
            else
            {
                s.Draw("Bell", M(new Vector3(1.35f * Ease(off * 2f) + 0.5f * off, 4.6f + 1.1f * Mathf.Sin(Mathf.Min(off, 3f) * 1.05f) - 0.2f * off, 227.2f), Quaternion.Euler(8f, 0f, -42f - 25f * Mathf.Sin(off * 5f)), one * 1.15f)); 
                s.Draw("Dizzy", M(new Vector3(1.35f * Ease(off * 2f) + 0.5f * off, 4.6f + 1.1f * Mathf.Sin(Mathf.Min(off, 3f) * 1.05f) - 0.2f * off, 227.2f), Quaternion.Euler(8f, 0f, -42f - 25f * Mathf.Sin(off * 5f)), one * 1.15f));
                s.Draw("Puck", M(new Vector3(0.05f, 4.95f + 0.05f * Mathf.Sin(off * 9f), 227.55f), Quaternion.Euler(-90f, 18f, 0f), one));
                for (int i = 0; i < 4; i++) { float a = off * 4f + i * Mathf.PI * 0.5f; Card("Star", new Vector3(1.35f * Ease(off * 2f) + 0.5f * off + 0.6f * Mathf.Cos(a), 5.15f + 1.1f * Mathf.Sin(Mathf.Min(off, 3f) * 1.05f) - 0.2f * off + 0.16f * Mathf.Sin(a), 227.1f), 1.3f, off * 90f, key: i); }
            }
        }

        void Strays(int at, float since)
        {
            for (int i = 0; i < Track.Strays; i++)
            {
                if (Game.Strays[i].State != 1) continue;
                var p = Track.Stray(at, i, since);
                if (p.z < eye.Eye.z || p.z > eye.Eye.z + 60f) continue;
                if (at == 3) s.Draw("Duckling", M(p + Vector3.down * 0.3f, Quaternion.Euler(6f * Mathf.Sin(Now * 2f + i), i * 130f, 8f * Mathf.Sin(Now * 1.6f + i)), one * 0.95f), key: i);
                else s.Draw("Balloon" + i % 4, M(p, Quaternion.Euler(0f, 0f, 9f * Mathf.Sin(Now * 1.7f + i)), one * 1.3f), Grey(greys[i % 7]), 0, 0f, i);
            }
        }
    }
}
