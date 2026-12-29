using System.Collections.Generic;
using Robbers.Sim;
using UnityEngine;

namespace Robbers
{
    /// <summary>
    /// Everything there is to see of Robbers and Robbers, and who gets to see it: the house without its roof, the two, the guards, what is
    /// left to steal. You see what your burglar sees. Whoever only watches sees what either of them does, and in the end everybody sees all.
    /// </summary>
    public sealed class RobbersView : Foresight.IPicture<Game>
    {
        const int Folk = 2 + Rules.Guards;

        /// <summary>A word over the house: CRASH! in a star, or something quieter. Hue 1: red in another star, 2: somebody says it.</summary>
        public sealed class Word { public string Text; public Vector3 At; public float T, Lasts, Size; public bool Star; public int Hue; }
        struct Pulse { public Vector2 At; public float T, Lasts, Far; public string Hue; }
        sealed class Bit { public Prop Prop; public Vector3 At, Vel, Spin; public Quaternion Turn; public float Left, Size; }

        readonly Transform root;
        public readonly RobbersEye Eye;
        readonly RobbersBody[] bodies = new RobbersBody[Folk];
        readonly Prop[] loot = new Prop[House.Pieces.Length], phones = new Prop[House.Rooms], receivers = new Prop[House.Rooms], tossed = new Prop[2];
        readonly Prop door, wheel;
        readonly Prop[,] armour = new Prop[House.Armours.Length, Parts.Length];
        readonly RobbersMarks marks, beams;
        readonly Bit[] bits = new Bit[56];
        int nextBit;

        // Where everybody is, a step ago and now
        readonly Vector2[] was = new Vector2[Folk], now = new Vector2[Folk], at = new Vector2[Folk];
        readonly float[] wasYaw = new float[Folk], nowYaw = new float[Folk], yaw = new float[Folk], torch = new float[Rules.Guards], unseen = new float[Folk], steps = new float[Folk];
        readonly Foresight.Slip[] slide = new Foresight.Slip[Folk];
        readonly bool[] looks = new bool[2];

        // Loot as you last saw it
        readonly bool[] there = new bool[House.Pieces.Length], moved = new bool[House.Pieces.Length], known = new bool[House.Pieces.Length], fresh = new bool[House.Pieces.Length];
        readonly Vector2[] lies = new Vector2[House.Pieces.Length], fell = new Vector2[House.Pieces.Length];
        readonly float[] fall = new float[House.Pieces.Length], tumble = new float[House.Armours.Length];

        readonly List<Pulse> pulses = new List<Pulse>();
        public readonly List<Word> Words = new List<Word>();
        float clock, swing;
        int me = -1;
        bool all;

        /// <summary>A suit of armour: what, where on its stand (to its left, up, ahead), and turned over.</summary>
        static readonly (string Model, Vector3 At, float Turn)[] Parts =
        {
            ("Armour leg", new Vector3(-0.11f, 0.28f, 0f), 0f), ("Armour leg", new Vector3(0.11f, 0.28f, 0f), 0f), ("Armour chest", new Vector3(0f, 0.80f, 0f), 0f),
            ("Armour arm", new Vector3(-0.31f, 1.30f, 0f), 0f), ("Armour arm", new Vector3(0.31f, 1.30f, 0f), 0f), ("Armour helmet", new Vector3(0f, 1.62f, 0f), 0f), ("Armour spear", new Vector3(0.42f, 0.24f, 0.12f), 0f),
        };
        static readonly float[] stands = { 180f, 180f, 215f, 215f };

        public RobbersView(Transform parent)
        {
            root = parent;
            var sun = Make.Sun(parent, Color.white, 1f, Quaternion.LookRotation(RobbersEye.Sun).eulerAngles);
            sun.shadowStrength = 1f; sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.3f;
            Eye = new RobbersEye(parent);
            new Prop(parent, "House", 0).At.name = "House";
            new Prop(parent, "Garden", 250);
            new Prop(parent, "Car red", 330).Put(House.Cars[0], 0f, 14f);
            new Prop(parent, "Car blue", 340).Put(House.Cars[1], 0f, -14f);
            for (int i = 0; i < loot.Length; i++) loot[i] = new Prop(parent, "Loot " + House.Pieces[i].Kind, 360 + i * 3);
            door = new Prop(parent, "Safe door", 200);
            wheel = new Prop(door.At, "Safe wheel", 205);
            for (int r = 0; r < House.Rooms; r++)
            {
                for (int q = 0; q < r; q++) if (House.Phones[q] == House.Phones[r]) phones[r] = phones[q];
                if (phones[r] != null) continue;
                phones[r] = new Prop(parent, "Phone", 210 + r * 2);
                receivers[r] = new Prop(parent, "Receiver", 211 + r * 2);
                phones[r].Put(House.Phones[r], House.PhoneHigh[r], 180f);
            }
            for (int k = 0; k < House.Armours.Length; k++) for (int i = 0; i < Parts.Length; i++) armour[k, i] = new Prop(parent, Parts[i].Model, 235 + k * 3 + i % 3);
            for (int p = 0; p < 2; p++) tossed[p] = new Prop(parent, "Loot Vase", 300 + p);
            for (int i = 0; i < Folk; i++) bodies[i] = new RobbersBody(parent, i);
            for (int i = 0; i < bits.Length; i++) { bits[i] = new Bit { Prop = new Prop(parent, "Coin", 310 + i % 7) }; bits[i].Prop.Shown = false; }
            marks = new RobbersMarks(parent, true);
            beams = new RobbersMarks(parent, false);
        }

        public void Destroy() { Eye.Free(); marks.Destroy(); beams.Destroy(); }

        // ---------------------------------------------------------------- what the game says

        static Vector2 Spot(Game g, int i) => i < 2 ? g.P[i].Pos : g.G[i - 2].Pos;
        static float Way(Game g, int i) => i < 2 ? g.P[i].Yaw : g.G[i - 2].Yaw;

        /// <summary>Another game, or the same one from somewhere else: nothing slides there.</summary>
        public void Reset(Game g)
        {
            for (int i = 0; i < Folk; i++) { was[i] = now[i] = at[i] = Spot(g, i); wasYaw[i] = nowYaw[i] = yaw[i] = Way(g, i); slide[i] = default; unseen[i] = steps[i] = 0f; bodies[i].Jump(); }
            for (int i = 0; i < loot.Length; i++) { there[i] = g.Loot[i].There; moved[i] = g.Loot[i].Moved; lies[i] = g.Loot[i].Pos; known[i] = true; fall[i] = 1f; }
            for (int k = 0; k < tumble.Length; k++) tumble[k] = (g.Fallen >> k & 1) != 0 ? 9f : 0f;
            foreach (var b in bits) { b.Left = 0f; b.Prop.Shown = false; }
            pulses.Clear(); Words.Clear();
            swing = g.Open ? 1f : 0f;
        }

        /// <summary>After every step of the game.</summary>
        public void Tick(Game g) { for (int i = 0; i < Folk; i++) { was[i] = now[i]; now[i] = Spot(g, i); wasYaw[i] = nowYaw[i]; nowYaw[i] = Way(g, i); } }
        /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures.</summary>
        public void Follow(Game a, Game b) { for (int i = 0; i < Folk; i++) { was[i] = Spot(a, i); now[i] = Spot(b, i); wasYaw[i] = Way(a, i); nowYaw[i] = Way(b, i); } }

        static Vector3 Between(Game a, Game b, int i, float t) => Vector2.LerpUnclamped(Spot(a, i), Spot(b, i), t);
        void Foresight.IPicture<Game>.Mark(Game a, Game b, float t) { for (int i = 0; i < Folk; i++) slide[i].Mark(Between(a, b, i, t)); }
        void Foresight.IPicture<Game>.Settle(Game a, Game b, float t) { for (int i = 0; i < Folk; i++) slide[i].Settle(Between(a, b, i, t), 3f); }
        void Foresight.IPicture<Game>.Fade(float left) { for (int i = 0; i < Folk; i++) slide[i].Fade(left); }

        /// <summary>me: who sits at this machine, or -1 if somebody only watches.</summary>
        public void Happen(Game g, Sim.Event e, int me)
        {
            bool mine = e.Who == me;
            switch (e.Kind)
            {
                case Ev.Crash:
                    Loud(e.At, 1.7f, "paper");
                    Say("CRASH!", V(e.At, 0.9f), 1.1f, 1f, true);
                    for (int i = 0; i < 9; i++) Throw("Shard", V(e.At, 0.15f), 1.9f, 0.07f + 0.05f * Random.value, 5f);
                    break;
                case Ev.Clang:
                    tumble[Mathf.Clamp(e.N, 0, 3)] = 0.0001f;
                    Loud(e.At, 2.6f, "paper"); Eye.Shake(0.8f);
                    Say("CLANG!", V(e.At, 2.4f), 1.5f, 1.35f, true, 1);
                    break;
                case Ev.Shove: Eye.Shake(0.35f); Say(g.Load(1 - e.Who) > 0 || Random.value < 0.5f ? "OOF!" : "HEY!", V(e.At, 2.6f), 0.8f, 0.75f, true); Loud(e.At, 1.1f, "paper"); Coins(e.At, 6); break;
                case Ev.Miss: if (Seen(g, e.Who)) Say("whiff", V(e.At, 2.2f), 0.6f, 0.8f, false); break;
                case Ev.Caught: Eye.Shake(0.5f); Say("GOTCHA!", V(e.At, 2.8f), 1.3f, 1.1f, true, 1); Coins(e.At, 14); break;
                case Ev.Land: Say("THUD", V(e.At, 1.2f), 0.8f, 0.8f, true); Loud(e.At, 0.9f, "paper"); break;
                case Ev.Alarm: Eye.Shake(0.5f); Say("ALARM!", new Vector3(0f, 1f, 3.4f), 1.8f, 1.35f, true, 1); break;
                case Ev.Ring: Loud(e.At, 1.4f, "amber"); Say("RING", V(e.At, 1.9f), 0.7f, 0.85f, false); break;
                case Ev.Chime: Loud(e.At, 1.3f, "amber"); Say("bong", V(e.At, 2.5f), 0.9f, 0.95f, false); break;
                case Ev.Click: Loud(e.At, 0.5f, "amber"); if (e.Who != me) Say("click", V(e.At, 1.9f), 0.5f, 0.75f, false); break;
                case Ev.Open: Loud(House.Dial, 1.8f, "amber"); Say("CLUNK!", new Vector3(0f, 2.3f, -2.7f), 1.3f, 1f, true); break;
                case Ev.Drop: fell[e.N] = at[e.Who]; fall[e.N] = 0f; break;
                case Ev.Bank: for (int i = 0; i < 4; i++) Throw("Coin", V(e.At, 0.6f), 1.4f, 1.5f, 0.6f); break;
                case Ev.Pocket: if (mine || me < 0) Say("yoink", V(e.At, 2.2f), 0.9f, 0.9f, false); break;
                case Ev.Tip: Say("Psst! The " + House.RoomName((Room)Mathf.Clamp(e.N, 0, House.Rooms - 1)) + "!", V(e.At, 2.4f), 1.8f, 0.85f, true, 2); Loud(e.At, 1.6f, "amber"); break;
            }
        }

        static Vector3 V(Vector2 p, float up) => new Vector3(p.x, up, p.y);
        void Loud(Vector2 where, float far, string hue) => pulses.Add(new Pulse { At = where, Far = far, Lasts = 0.45f + far * 0.35f, Hue = hue });
        void Say(string text, Vector3 where, float lasts, float size, bool star, int hue = 0)
        {
            Words.RemoveAll(w => (w.At - where).sqrMagnitude < 0.6f && !w.Star);
            Words.Add(new Word { Text = text, At = where, Lasts = lasts, Size = size, Star = star, Hue = hue });
        }
        void Coins(Vector2 from, int n) { for (int i = 0; i < n; i++) Throw("Coin", V(from, 1.1f), 2.4f, 1.6f, 1.3f); }
        void Throw(string model, Vector3 from, float speed, float size, float lasts)
        {
            var b = bits[nextBit = (nextBit + 1) % bits.Length];
            b.Prop.Model = model; b.Prop.Shown = true;
            b.At = from; b.Size = size; b.Left = lasts * Random.Range(0.8f, 1.2f);
            float a = Random.value * Mathf.PI * 2f, v = speed * Random.Range(0.3f, 1f);
            b.Vel = new Vector3(Mathf.Cos(a) * v, Random.Range(1.5f, 4f), Mathf.Sin(a) * v);
            b.Spin = new Vector3(Random.Range(-700f, 700f), Random.Range(-700f, 700f), 0f);
            b.Turn = Random.rotation;
        }

        // ---------------------------------------------------------------- who sees what

        /// <summary>Whether whoever sits here sees this spot.</summary>
        public bool Sees(Game g, Vector2 spot)
        {
            var room = House.RoomAt(spot);
            if (all || room == Room.Outside || g.Lit[(int)room] > 0f) return true;
            for (int p = 0; p < 2; p++) if (looks[p] && House.Sees(at[p], spot, false, g.Open)) return true;
            return false;
        }
        bool Seen(Game g, int i) => i < 2 && looks[i] || Sees(g, at[i]);
        /// <summary>The picture shows them: 0 and 1 the two, then the guards.</summary>
        public bool Shown(int i) => unseen[i] < 0.12f;
        public Vector3 Head(int i) => bodies[i].Top;
        public Vector2 Where(int i) => at[i];
        /// <summary>A piece lies where they think it does, and whether they see it now. high: where to put its price.</summary>
        public bool Lies(int i, out bool sees, out Vector3 high)
        {
            sees = fresh[i];
            high = new Vector3(lies[i].x, (moved[i] ? 0f : House.Pieces[i].High) + 0.5f, lies[i].y);
            return there[i] && fall[i] >= 1f;
        }

        // ---------------------------------------------------------------- one picture

        /// <summary>t: how far from the last step to the next this picture is. aim: where whoever sits here points.</summary>
        public void Draw(Game g, int me, Vector2? aim, float t, bool open, float dt)
        {
            this.me = me;
            clock += dt;
            looks[0] = me != 1; looks[1] = me != 0;
            all = g.Over;
            for (int i = 0; i < Folk; i++)
            {
                bool jumps = (now[i] - was[i]).sqrMagnitude > 1f;
                at[i] = (jumps ? now[i] : Vector2.LerpUnclamped(was[i], now[i], t)) + (Vector2)slide[i].By;
                yaw[i] = Mathf.LerpAngle(wasYaw[i], nowYaw[i], t);
            }
            for (int i = 0; i < Rules.Guards; i++) torch[i] = Mathf.MoveTowards(torch[i], g.G[i].Awake ? 1f : 0f, dt * 4f);

            marks.Begin(); beams.Begin();
            People(g, dt);
            Goods(g, dt);
            Furniture(g, dt);
            Bits(dt);
            Marks(g, aim, dt);
            marks.End(); beams.End();
            Words.RemoveAll(w => (w.T += dt) >= w.Lasts);
            Eye.Show(g, looks, all, at, yaw, torch, clock, dt);
        }

        void People(Game g, float dt)
        {
            for (int i = 0; i < Folk; i++)
            {
                unseen[i] = Seen(g, i) ? 0f : unseen[i] + dt;
                bodies[i].Shown = Shown(i);
                if (i < 2) bodies[i].Thief(g, i, at[i], yaw[i], clock, g.Arms(i) >= 0, dt);
                else bodies[i].Guard(g.G[i - 2], at[i], yaw[i], clock + i, dt);
                // Steps of somebody you don't see
                float speed = i < 2 ? g.P[i].Running ? 4f : 0f : g.G[i - 2].Speed;
                if (Shown(i) || speed < 0.3f) { steps[i] = 0.5f; continue; }
                if ((steps[i] -= dt * (0.5f + speed * 0.35f)) > 0f) continue;
                steps[i] = 1f;
                Loud(at[i], i < 2 ? 1.1f : 0.75f, "amber");
                Say(i < 2 ? "thump thump" : speed > 2f ? "stomp stomp" : "tap tap", V(at[i], 1.1f), 0.8f, 0.62f, false);
            }
            for (int p = 0; p < 2; p++)
            {
                var u = g.P[p];
                tossed[p].Shown = u.Toss >= 0f;
                if (u.Toss < 0f) continue;
                float k = Mathf.Clamp01(u.Toss / u.TossFor);
                var spot = Vector2.Lerp(u.From, u.To, k);
                tossed[p].Put(new Vector3(spot.x, 1.5f * (1f - k) + 5f * k * (1f - k), spot.y), Quaternion.Euler(k * 800f, 30f, k * 300f), 0.8f);
            }
        }

        void Goods(Game g, float dt)
        {
            for (int i = 0; i < loot.Length; i++)
            {
                ref var l = ref g.Loot[i];
                fall[i] = Mathf.Min(1f, fall[i] + dt / 0.5f);
                bool here = l.There && Sees(g, l.Pos), gone = there[i] && !(l.There && l.Pos == lies[i]) && Sees(g, lies[i]);
                fresh[i] = here;
                if (here) { there[i] = true; lies[i] = l.Pos; moved[i] = l.Moved; }
                else if (gone || l.By >= 0 && looks[l.By] || l.Safe && all) there[i] = false;

                var piece = House.Pieces[i];
                if (l.By >= 0 && piece.Big)
                {
                    // In both arms
                    loot[i].Shown = Shown(l.By);
                    var way = new Vector2(Mathf.Cos(yaw[l.By] * Mathf.Deg2Rad), Mathf.Sin(yaw[l.By] * Mathf.Deg2Rad));
                    float high = piece.Kind == Kind.Clock || piece.Kind == Kind.Harp ? 0.22f : piece.Kind == Kind.Globe ? 0.35f : 0.62f;
                    loot[i].Put(at[l.By] + way * 0.56f, high + 0.04f * Mathf.Sin(clock * 9f), 90f - yaw[l.By], 0.9f);
                    continue;
                }
                loot[i].Shown = there[i];
                if (!there[i]) continue;
                bool hangs = piece.Kind == Kind.Painting || piece.Kind == Kind.Picture;
                if (!moved[i]) { loot[i].Put(lies[i], piece.High, piece.Turn); continue; }
                // Thrown about, it lands on its feet
                float k = fall[i];
                var spot = Vector2.Lerp(fell[i], lies[i], k);
                if (k >= 1f) loot[i].Put(new Vector3(spot.x, 0.02f, spot.y), Quaternion.Euler(hangs ? -16f : 0f, 180f + i * 37 % 50 - 25f, 0f), piece.Big ? 1f : 1.25f);
                else loot[i].Put(new Vector3(spot.x, 1.2f * (1f - k) + 4.4f * k * (1f - k), spot.y), Quaternion.Euler(k * 720f, 180f + i * 37 % 50 - 25f, 0f), 1.1f);
            }
        }

        void Furniture(Game g, float dt)
        {
            swing = Mathf.MoveTowards(swing, g.Open ? 1f : 0f, dt * 1.1f);
            float wide = swing * swing * (3f - 2f * swing);
            door.Put(new Vector3(-0.95f, 0f, -2.5f), Quaternion.Euler(0f, 112f * wide, 0f));
            wheel.Put(new Vector3(0.95f, 0.92f, -0.26f), Quaternion.Euler(0f, 0f, -g.Crack * 1100f));
            for (int r = 0; r < House.Rooms; r++)
            {
                if (receivers[r] == null) continue;
                float ring = 0f;
                for (int q = 0; q < House.Rooms; q++) if (phones[q] == phones[r]) ring = Mathf.Max(ring, g.Rings[q]);
                bool jumps = ring > 0f && Mathf.Repeat(ring, 1f) > 0.35f;
                var spot = House.Phones[r];
                receivers[r].Put(new Vector3(spot.x, House.PhoneHigh[r] + 0.15f + (jumps ? 0.09f * Mathf.Abs(Mathf.Sin(clock * 34f)) : 0f), spot.y), Quaternion.Euler(0f, 180f, jumps ? 14f * Mathf.Sin(clock * 47f) : 0f));
            }
            for (int k = 0; k < House.Armours.Length; k++)
            {
                bool down = (g.Fallen >> k & 1) != 0;
                if (down) tumble[k] += dt; else tumble[k] = 0f;
                var stand = new Vector3(House.Armours[k].x, 0f, House.Armours[k].y);
                var turn = Quaternion.Euler(0f, stands[k], 0f);
                for (int i = 0; i < Parts.Length; i++)
                {
                    var from = stand + turn * Parts[i].At;
                    if (!down) { armour[k, i].Put(from, turn); continue; }
                    // It comes apart in a heap in front of its stand
                    float u = Mathf.Clamp01((tumble[k] - 0.05f * i) / 0.55f), a = i * 2.4f + k;
                    var to = stand + turn * new Vector3(0.5f * Mathf.Sin(a), 0.10f + 0.04f * (i % 3), 0.62f + 0.42f * Mathf.Cos(a));
                    var lying = Quaternion.Euler(0f, a * 57f, 0f) * Quaternion.Euler(Parts[i].Model == "Armour helmet" ? 70f : 88f, 0f, 0f);
                    armour[k, i].Put(Vector3.Lerp(from, to, u) + Vector3.up * (2.2f * u * (1f - u)), Quaternion.Slerp(turn, lying, u));
                }
            }
        }

        void Bits(float dt)
        {
            foreach (var b in bits)
            {
                if (b.Left <= 0f) continue;
                if ((b.Left -= dt) <= 0f) { b.Prop.Shown = false; continue; }
                b.Vel.y -= 11f * dt;
                b.At += b.Vel * dt;
                if (b.At.y < 0.03f) { b.At.y = 0.03f; b.Vel = new Vector3(b.Vel.x * 0.45f, -b.Vel.y * 0.3f, b.Vel.z * 0.45f); b.Spin *= 0.4f; if (b.Vel.y < 0.4f) { b.Vel = Vector3.zero; b.Spin = Vector3.zero; } }
                b.Turn = Quaternion.Euler(b.Spin * dt) * b.Turn;
                b.Prop.Put(b.At, b.Turn, b.Size * Mathf.Clamp01(b.Left * 5f));
            }
        }

        void Marks(Game g, Vector2? aim, float dt)
        {
            for (int i = pulses.Count - 1; i >= 0; i--)
            {
                var p = pulses[i];
                p.T += dt;
                if (p.T >= p.Lasts) { pulses.RemoveAt(i); continue; }
                pulses[i] = p;
                float u = p.T / p.Lasts;
                for (int k = 0; k < 3; k++)
                {
                    float r = p.Far * (u * 1.15f - k * 0.27f);
                    if (r < 0.12f || r > p.Far) continue;
                    marks.Ring(p.At, r, 0.075f * (1f - 0.6f * u), p.Hue, 1f, 4 + k, k * 0.13f + i * 0.31f);
                }
            }

            // The beams in the vault, once one can see them
            if (g.Open && !g.Over)
                for (int k = 0; k < House.Beams.Length; k++)
                {
                    float y = House.Beams[k];
                    bool on = g.BeamOn(k), soon = !on && g.Bell <= 0f && g.BeamFor(k) < 0.4f;
                    if (!Sees(g, new Vector2(0f, y))) continue;
                    if (on) for (int n = 0; n < 2; n++) beams.Line(new Vector3(-House.BeamHalf, 0.35f + 0.5f * n, y), new Vector3(House.BeamHalf, 0.35f + 0.5f * n, y), 0.055f, "beam");
                    else if (soon) for (float x = -House.BeamHalf; x < House.BeamHalf; x += 0.5f) beams.Line(new Vector3(x, 0.35f, y), new Vector3(x + 0.12f, 0.35f, y), 0.04f, "beam");
                    if (on) beams.Line(new Vector3(-House.BeamHalf, 0.02f, y), new Vector3(House.BeamHalf, 0.02f, y), 0.09f, "beam");
                }

            // How far they are with what their hands are on
            for (int p = 0; p < 2; p++)
            {
                var u = g.P[p];
                if (u.On < 0 || !looks[p]) continue;
                float part = u.On == Thief.Dial ? g.Crack : u.On == Thief.Pocket ? u.Work / Rules.PocketFor : u.Work / House.Pieces[u.On].Takes;
                marks.Ring(at[p], 0.62f, 0.10f, "paper", Mathf.Clamp01(part));
            }

            // Whoever has the diamond can't hide it: it shines through every wall
            int prize = g.Loot[House.Prize].By;
            if (prize >= 0) { float s = 0.45f + 0.18f * Mathf.Sin(clock * 6f); marks.Star(bodies[prize].Top + new Vector3(0.35f, -0.3f, 0f), s, 4, 0f, "paper"); marks.Star(bodies[prize].Top + new Vector3(0.35f, -0.3f, 0f), s * 0.6f, 4, 0.5f, "paper"); }

            if (me < 0 || !aim.HasValue || g.Over) return;
            var self = g.P[me];
            if (self.Act != Act.Free) return;
            var spot = aim.Value;
            if (!self.Aiming) { if (Controls.OnPad) { marks.Ring(spot, 0.22f, 0.05f, "paper"); } return; }
            // The way it will fly
            var land = g.Landing(at[me], spot);
            float far = (land - at[me]).magnitude;
            var from = bodies[me].HandAt;
            const int n2 = 22;
            for (int i = 0; i < n2; i += 2)
            {
                Vector3 P(float k) => new Vector3(Mathf.Lerp(from.x, land.x, k), Mathf.Lerp(from.y, 0.05f, k) + (0.8f + far * 0.16f) * 4f * k * (1f - k) * 0.5f, Mathf.Lerp(from.z, land.y, k));
                float k0 = Mathf.Repeat((float)i / n2 + clock * 0.35f, 1f), k1 = Mathf.Min(1f, k0 + 0.55f / n2);
                marks.Line(P(k0), P(k1), 0.085f, "paper");
            }
            marks.Ring(land, 0.42f + 0.04f * Mathf.Sin(clock * 8f), 0.08f, "paper", 1f, 4, clock * 0.2f);
            marks.Ring(land, 0.10f, 0.10f, "paper");
        }
    }
}
