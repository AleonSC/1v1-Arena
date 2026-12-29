using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moon.Sim
{
    public enum Stage { Pick, Count, Fight, End, Over }

    /// <summary>Something that happened, to be seen or heard.</summary>
    public enum CueKind
    {
        Step, Jump, Land, Splash, Dash, Slide, Roll, Vault, Grab, Kick, Perch,
        Swing, HeavySwing, Hit, HeavyHit, Block, Parry, Break, Catch, Raise,
        Throw, KunaiHit, KunaiStuck, Deflect, Dart, DartHit, Spikes, SpikesDown, SpikeStep, Fuse, Bang, HookOut, Double, DoublePop, Empty,
        Blink, BlinkIn, Smoke, ShadowIn, ShadowOut,
        LampOn, LampOff, Door, Rip, Burst,
        Kill, Die, Heard, Count, Begin, Marked, End,
        Clash, Dodge, Feint,
        /// <summary>Who has noticed the other (Index 0), or run into them (1); that they have lost each other again; and who has landed a sneak attack.</summary>
        Noticed, Lost, Ambush,
        /// <summary>Out of a stun, by struggling.</summary>
        Freed,
    }

    public struct Cue
    {
        public CueKind Kind;
        public int Who;
        public Vector3 At, Dir;
        public float Size;
        /// <summary>Which panel or lamp.</summary>
        public int Index;
    }

    /// <summary>
    /// The whole game without a screen: two ninjas, a village, and what they do to it and to each other.
    /// First to win two rounds. Before each of them they choose what to take along.
    /// </summary>
    public sealed partial class MoonSim
    {
        public const float Dt = 1f / 60f;
        public const int Needed = 2, Most = 5;

        public readonly World World;
        public Village Place => World.Place;
        public readonly Ninja[] Ninjas = new Ninja[2];
        public readonly Brain[] Brains = new Brain[2];
        /// <summary>What was asked for this step.</summary>
        public readonly Pad[] Pads = new Pad[2];
        public readonly System.Random Random;

        public Stage Stage;
        /// <summary>Seconds left of picking, counting down or fighting; or since the round ended.</summary>
        public float Clock = Rules.PickTime;
        public float Time;
        public int Round = 1;
        /// <summary>Who won the last round, and the whole thing: 0, 1, or -1 for nobody.</summary>
        public int RoundWinner = -1, Winner = -1;
        /// <summary>The last part of a round: nobody can hide any more.</summary>
        public bool Marked;
        /// <summary>
        /// One of them has noticed the other. Until then both creep, and whoever strikes first strikes from nowhere: a kill from
        /// behind or above, and a very hard blow from anywhere else.
        /// </summary>
        public bool Combat;
        /// <summary>Online: how far behind (seconds) the picture is that the joiner points at things in.</summary>
        public float Late;
        float apart;
        /// <summary>Everything that happened in the last step.</summary>
        public readonly List<Cue> Cues = new List<Cue>();
        /// <summary>The latest of them all: number n is at [n % Kept].</summary>
        public const int Kept = 24;
        public readonly Cue[] Latest = new Cue[Kept];
        public int CueCount;
        readonly int[] torn;
        readonly float[] stride = new float[2];
        int steps;

        /// <summary>place: which village they are in. Null: the first one.</summary>
        public MoonSim(int seed, bool bot0, float skill0, bool bot1, float skill1, Village place = null)
        {
            World = new World(place ?? Village.Of(0));
            Random = new System.Random(seed);
            torn = new int[Place.Panels.Count];
            for (int i = 0; i < Things.Length; i++) Things[i] = new Thing();
            for (int i = 0; i < 2; i++) Ninjas[i] = new Ninja(this, i) { Kit = Kit.From(i == 0 ? 0 : (int)Weapon.Sai | (int)Ability.Shadow << 2 | (int)Tool.Kunai << 4 | (int)Tool.Hook << 7) };
            if (bot0) Brains[0] = new Brain(this, 0, skill0);
            if (bot1) Brains[1] = new Brain(this, 1, skill1);
            foreach (var n in Ninjas) n.Reset();
            foreach (var b in Brains) b?.Choose();
        }

        // ------------------------------------------------------------------ what the rest of the game tells everybody

        internal void Cue(CueKind kind, int who, Vector3 at, float size = 0f, Vector3 dir = default, int index = 0)
        {
            var c = new Cue { Kind = kind, Who = who, At = at, Size = size, Dir = dir, Index = index };
            Cues.Add(c);
            Latest[CueCount++ % Kept] = c;
        }

        /// <summary>A noise, and how far it carries. Whoever hears it without seeing who made it gets to know where it was.</summary>
        internal void Noise(int who, Vector3 at, float reach)
        {
            var o = Ninjas[1 - who];
            float d = (o.Pos - at).magnitude;
            if (d > reach || Stage != Stage.Fight) return;
            Brains[1 - who]?.Hear(at, 1f - d / reach);
            if (Ninjas[who].Unseen > 0.3f || (at - Ninjas[who].Pos).sqrMagnitude > 16f) Cue(CueKind.Heard, 1 - who, at, 1f - d / reach);
        }

        // ------------------------------------------------------------------ one step

        public void Step()
        {
            Cues.Clear();
            Time += Dt;
            steps++;
            switch (Stage)
            {
                case Stage.Pick: Picking(); break;
                case Stage.Count:
                    int was = Mathf.CeilToInt(Clock);
                    Clock -= Dt;
                    if (Mathf.CeilToInt(Clock) != was && Clock > 0f) Cue(CueKind.Count, -1, Vector3.zero, Mathf.CeilToInt(Clock));
                    foreach (var n in Ninjas) Turn(n);
                    if (Clock <= 0f) { Stage = Stage.Fight; Clock = Rules.Seconds; Cue(CueKind.Begin, -1, Vector3.zero); }
                    break;
                case Stage.Fight:
                    Play();
                    Clock -= Dt;
                    if (!Marked && Clock <= Rules.Reveal) { Marked = true; Cue(CueKind.Marked, -1, Vector3.zero); }
                    Judge();
                    break;
                case Stage.End:
                    Play();
                    Clock += Dt;
                    if (Clock > 4.2f) Next();
                    break;
            }
        }

        void Picking()
        {
            Clock -= Dt;
            for (int i = 0; i < 2; i++)
            {
                var n = Ninjas[i];
                if (Brains[i] != null) Brains[i].Think(Dt);
                if (!n.Ready) { n.Kit = Kit.From(Pads[i].Kit); n.Ready = Pads[i].Ready; }
            }
            if (Clock > 0f && !(Ninjas[0].Ready && Ninjas[1].Ready)) return;
            foreach (var n in Ninjas) { n.Ready = true; n.Reset(); }
            Stage = Stage.Count;
            Clock = 3f;
            Cue(CueKind.Count, -1, Vector3.zero, 3f);
        }

        void Turn(Ninja n)
        {
            var p = Pads[n.Who];
            if (n.Act == Act.Kill || n.Act == Act.Killed) return;
            n.Yaw = Mathf.Repeat(n.Yaw + p.Look.x, 360f);
            n.Pitch = Mathf.Clamp(n.Pitch + p.Look.y, -78f, 78f);
        }

        void Play()
        {
            bool over = Stage != Stage.Fight;
            for (int i = 0; i < 2; i++)
            {
                if (Brains[i] != null) { Pads[i] = default; Brains[i].Think(Dt); }
                Turn(Ninjas[i]);
            }
            if (steps % 4 == 0) Senses(4 * Dt);
            Trail();
            Chances();
            foreach (var n in Ninjas)
            {
                // Somebody who is stunned, or who has won, can press what they like.
                var pad = Pads[n.Who];
                if (n.Held && !over && (pad.Light || pad.Heavy)) { n.Struggle(); pad.Light = pad.Heavy = false; }
                if (n.Held || n.Act == Act.Kill || !n.Alive || over) pad = new Pad { Guard = false };
                Points(n, ref pad);
                n.Tools(pad, Dt);
                n.Fight(pad, Dt);
                if (n.Act == Act.Kill || n.Act == Act.Killed) Execute(n);
                else n.Move(n.Aiming ? Slowly(pad) : pad, Dt);
                Steps(n);
            }
            Apart();
            StepThings(Dt);
            Doors(Dt);
        }

        static Pad Slowly(Pad p) { p.Dash = p.Jump = p.Duck = false; p.Move *= 0.7f; return p; }

        /// <summary>The two halves of an assassination stay where they are until it's done.</summary>
        void Execute(Ninja n)
        {
            n.Vel = Vector3.zero;
            if (n.Act == Act.Killed && n.ActFor > Rules.KillTime * 0.72f) n.Die(Solid.Dir(n.Face) * 1.2f);
        }

        /// <summary>Feet on the ground: heard further off the faster they go.</summary>
        void Steps(Ninja n)
        {
            bool feet = n.Mode == Mode.Ground || n.Mode == Mode.WallRun || n.Mode == Mode.WallUp || n.Mode == Mode.Line;
            if (!feet || n.IsShadow || !n.Alive) { stride[n.Who] = 0.6f; return; }
            float v = n.Vel.magnitude, was = stride[n.Who];
            stride[n.Who] += v * Dt / Mathf.Lerp(0.85f, 1.75f, v / Rules.Dash);
            if ((int)was == (int)stride[n.Who] || v < 0.8f) return;
            Cue(CueKind.Step, n.Who, n.Pos, n.Sneaking ? 0.12f : v / Rules.Dash, default, (int)(n.Wading ? Stuff.Water : n.Under));
            if (n.Sneaking) return;
            float reach = Mathf.Lerp(3f, Rules.HearRun, v / Rules.Run);
            if (n.Dashing || v > Rules.Run * 1.2f) reach = Rules.HearDash;
            if (n.Wading) reach *= 1.3f;
            if (n.Mode == Mode.Line) reach *= 0.5f;
            Noise(n.Who, n.Pos, reach);
        }

        /// <summary>Two bodies don't fit in one place.</summary>
        void Apart()
        {
            var a = Ninjas[0];
            var b = Ninjas[1];
            if (!a.Alive || !b.Alive || a.IsShadow || b.IsShadow || a.Act == Act.Kill || b.Act == Act.Kill) return;
            Vector3 off = b.Pos - a.Pos;
            float d = Flat(off), most = Rules.Radius * 2f + 0.15f;
            if (d >= most || Mathf.Abs(off.y) > 1.5f) return;
            Vector3 way = d > 0.01f ? World.Flat(off) : Vector3.right;
            foreach (var n in new[] { a, b })
            {
                if (n.Mode != Mode.Ground && n.Mode != Mode.Air) continue;
                Vector3 p = n.Pos + way * ((most - d) * (n == a ? -0.5f : 0.5f));
                World.Push(ref p, Rules.Step, n.Size, Rules.Radius, false, out _, out _, out _);
                n.Pos = p;
            }
        }

        // ------------------------------------------------------------------ who sees whom

        public readonly bool[] Sees = new bool[2];

        void Senses(float dt)
        {
            Losing(dt);
            for (int i = 0; i < 2; i++)
            {
                Sees[i] = CanSee(Ninjas[i], Ninjas[1 - i]);
                Ninjas[1 - i].Unseen = Sees[i] ? 0f : Ninjas[1 - i].Unseen + dt;
            }
        }

        // ------------------------------------------------------------------ who has noticed whom

        /// <summary>The fight is on, or goes on. looks: only by pointing at the other one, not by laying hands on them.</summary>
        internal void Engage(int who, bool looks = false)
        {
            foreach (var n in Ninjas) { n.Calm = 0f; n.Eyed = false; }
            apart = 0f;
            if (Combat || Stage != Stage.Fight) return;
            Combat = true;
            Cue(CueKind.Noticed, who, Ninjas[who].Chest, 1f, default, looks ? 0 : 1);
        }

        void Losing(float dt)
        {
            apart = Sees[0] || Sees[1] ? 0f : apart + dt;
            if (!Combat || apart < Rules.Lose || Stage != Stage.Fight) return;
            Combat = false;
            Cue(CueKind.Lost, -1, Vector3.zero);
        }

        /// <summary>A click right on the other one is noticing them. Where a blow could land it's a blow first, and that only if it misses.</summary>
        void Points(Ninja n, ref Pad pad)
        {
            if (Combat || !pad.Light && !pad.Heavy) return;
            float far = 0f;
            n.Eyed = pad.Light && InSights(n, out far);
            Vector3 off = Ninjas[1 - n.Who].Pos - n.Pos;
            bool drops = n.Mode == Mode.Air && off.y < -1.2f && Flat(off) < 3f;
            if (!n.Eyed || far < Rules.Point || drops) return;
            Engage(n.Who, true);
            pad.Light = false;
        }

        // Where both were in the last quarter of a second
        readonly Vector3[,] trail = new Vector3[2, 16];
        int trails;

        void Trail()
        {
            trails++;
            for (int i = 0; i < 2; i++) trail[i, trails % 16] = Ninjas[i].Pos;
        }

        /// <summary>The other one is exactly where this one points: the body, not somewhere about it, and nothing in between.</summary>
        internal bool InSights(Ninja n, out float far)
        {
            far = 0f;
            var o = Ninjas[1 - n.Who];
            if (!n.Alive || !o.Alive || o.IsShadow) return false;
            Vector3 a = n.Eye, way = n.Look;
            // The joiner points at where the other one was when that picture was sent.
            int back = n.Who == 1 ? Mathf.Clamp(Mathf.RoundToInt(Late / Dt), 0, Mathf.Min(15, trails)) : 0;
            for (int i = 0; i <= back; i += 3)
            {
                Vector3 feet = i == 0 ? o.Pos : trail[1 - n.Who, (trails - i) % 16];
                if ((feet - o.Pos).sqrMagnitude > 9f) break; // a blink
                float near = float.MaxValue;
                Vector3 spot = feet;
                for (int k = 0; k <= 8; k++)
                {
                    Vector3 p = feet + Vector3.up * Mathf.Lerp(0.15f, o.Size - 0.2f, k / 8f);
                    float t = Vector3.Dot(p - a, way), d = (a + way * t - p).magnitude - Rules.Wide - Rules.WideFar * t;
                    if (t < 0f || d >= near) continue;
                    near = d; spot = p; far = t;
                }
                if (near <= 0f && World.Clear(a, spot, Through.Lattice) && !Smoked(n.Who, a, spot)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ what gets in the way of seeing

        bool CanSee(Ninja n, Ninja o)
        {
            if (!n.Alive) return false;
            Vector3 off = o.Chest - n.Head;
            if (off.magnitude > 1.6f && Vector3.Angle(World.Flat(off), n.Forward) > 54f) return false;
            // A split second is enough close by; but nobody has eyes in the back of their head.
            if (Vector3.Dot(World.Flat(off), n.Forward) < 0f) return false;
            if (Smoked(n.Who, n.Head, o.Chest)) return false;
            return World.Clear(n.Head, o.Head, Through.Lattice) || World.Clear(n.Head, o.Chest, Through.Lattice) || World.Clear(n.Head, o.Pos + Vector3.up * 0.2f, Through.Lattice);
        }

        /// <summary>A cloud of somebody else's smoke is in the way.</summary>
        public bool Smoked(int who, Vector3 a, Vector3 b)
        {
            foreach (var t in Things)
            {
                if (!t.On || t.Kind != ThingKind.Smoke || t.Owner == who || t.Age > Rules.SmokeFor - 0.8f) continue;
                Vector3 c = t.Pos + Vector3.up * 1.2f, way = b - a;
                float k = Mathf.Clamp01(Vector3.Dot(c - a, way) / Mathf.Max(0.01f, way.sqrMagnitude));
                if ((a + way * k - c).magnitude < Rules.SmokeSize * 0.85f * Mathf.Clamp01(t.Age / Rules.SmokeGrow)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ doors, paper and lamps

        /// <summary>Somebody leans on a panel: a door gives way; and at a dash nothing made of paper holds.</summary>
        internal void Pressed(Ninja n, int leaf, Vector3 by)
        {
            var p = Place.Panels[leaf];
            if (World.Burst[leaf]) return;
            bool fast = n.Dashing || n.Mode == Mode.Roll || n.Mode == Mode.Slide || by.magnitude > Rules.Run * 1.25f * Dt;
            if (fast && !p.Wood) { Burst(leaf, World.Flat(by), n.Who); return; }
            if (p.Slides != 0 && !World.Wide[leaf]) Slide(leaf, true, n);
        }

        void Slide(int leaf, bool wide, Ninja n)
        {
            var p = Place.Panels[leaf];
            foreach (int i in new[] { leaf, p.Pair })
            {
                if (i < 0 || World.Burst[i]) continue;
                World.Wide[i] = wide;
            }
            Cue(CueKind.Door, n.Who, p.Foot + Vector3.up, wide ? 1f : 0f, default, leaf);
            if (!n.Sneaking) Noise(n.Who, p.Foot, Rules.HearRun * 0.8f);
        }

        void Burst(int leaf, Vector3 way, int who)
        {
            if (World.Burst[leaf]) return;
            World.Burst[leaf] = true;
            var p = Place.Panels[leaf];
            Cue(CueKind.Burst, who, p.At(World.Open[leaf]) + Vector3.up, 1f, way, leaf);
            Noise(who, p.Foot, Rules.HearDash);
        }

        /// <summary>A cut or a hole in paper. Three cuts, or two hard ones, and there's no more left of it than of a door somebody ran through.</summary>
        void Tear(int leaf, Vector3 a, Vector3 b, int by, float size, int who)
        {
            torn[leaf] += by;
            var p = Place.Panels[leaf];
            if (torn[leaf] >= 3 && by > 0) { Burst(leaf, World.Flat(b - a), who); return; }
            Vector3 at = p.At(World.Open[leaf]);
            float t = Vector3.Dot(at - a, p.Out) / Vector3.Dot(b - a, p.Out);
            Cue(CueKind.Rip, who, a + (b - a) * t, size, World.Flat(b - a), leaf);
        }

        void Doors(float dt)
        {
            for (int i = 0; i < World.Open.Length; i++)
            {
                float to = World.Wide[i] ? 1f : 0f;
                if (World.Open[i] == to || World.Burst[i]) continue;
                // Not shut in somebody's face
                if (to == 0f)
                {
                    bool stuck = false;
                    foreach (var n in Ninjas) { Vector3 off = n.Pos - Place.Panels[i].Foot; if (n.Alive && Mathf.Abs(off.y) < 1f && Flat(off) < 0.75f) stuck = true; }
                    if (stuck) continue;
                }
                World.Open[i] = Mathf.MoveTowards(World.Open[i], to, 3.6f * dt);
            }
        }

        void Light(int lamp, bool on, int who)
        {
            if (World.Lit[lamp] == on) return;
            World.Lit[lamp] = on;
            Cue(on ? CueKind.LampOn : CueKind.LampOff, who, Place.Lamps[lamp].At, 1f, default, lamp);
        }

        /// <summary>The lamp or the door a ninja could use from here: lamps count from 0, doors from 100, -1 for none.</summary>
        public int AtHand(Ninja n)
        {
            if (!n.Alive || n.IsShadow || n.Mode != Mode.Ground && n.Mode != Mode.Line) return -1;
            int best = -1;
            float near = 1.9f;
            for (int i = 0; i < Place.Lamps.Count; i++)
            {
                Vector3 off = Place.Lamps[i].At - n.Chest;
                float d = Flat(off) + Mathf.Abs(off.y) * 0.4f - Mathf.Max(0f, Vector3.Dot(World.Flat(off), n.Forward)) * 0.5f;
                if (d < near && Mathf.Abs(off.y) < 1.9f && World.Clear(n.Chest, Place.Lamps[i].At, Through.Lattice)) { near = d; best = i; }
            }
            if (best >= 0) return best;
            for (int i = 0; i < Place.Panels.Count; i++)
            {
                var p = Place.Panels[i];
                if (p.Slides == 0 || World.Burst[i]) continue;
                Vector3 off = p.Foot - n.Pos;
                if (Mathf.Abs(off.y) > 0.8f || Flat(off) > 2.2f) continue;
                float d = Flat(off) - Vector3.Dot(World.Flat(off), n.Forward);
                if (d < near) { near = d; best = 100 + i; }
            }
            return best;
        }

        internal void Use(Ninja n)
        {
            int at = AtHand(n);
            if (at < 0) return;
            if (at < 100) Light(at, !World.Lit[at], n.Who);
            else Slide(at - 100, !World.Wide[at - 100], n);
        }

        // ------------------------------------------------------------------ rounds

        void Judge()
        {
            var a = Ninjas[0];
            var b = Ninjas[1];
            bool out0 = a.Health <= 0f, out1 = b.Health <= 0f;
            if (!out0 && !out1 && Clock > 0f) return;
            // Out of time: whoever is in better shape.
            RoundWinner = out0 && out1 ? -1 : out0 ? 1 : out1 ? 0 : Mathf.Abs(a.Health - b.Health) < 0.5f ? -1 : a.Health > b.Health ? 0 : 1;
            if (RoundWinner >= 0) Ninjas[RoundWinner].Wins++;
            Stage = Stage.End;
            Clock = 0f;
            Cue(CueKind.End, RoundWinner, Vector3.zero);
        }

        void Next()
        {
            for (int i = 0; i < 2; i++) if (Ninjas[i].Wins >= Needed) Winner = i;
            if (Winner < 0 && Round >= Most) Winner = Ninjas[0].Wins == Ninjas[1].Wins ? -1 : Ninjas[0].Wins > Ninjas[1].Wins ? 0 : 1;
            if (Winner >= 0 || Round >= Most) { Stage = Stage.Over; return; }
            Round++;
            Stage = Stage.Pick;
            Clock = Rules.PickAgain;
            Marked = Combat = false;
            apart = 0f;
            World.Reset();
            Array.Clear(torn, 0, torn.Length);
            foreach (var t in Things) t.On = false;
            foreach (var n in Ninjas) { n.Reset(); n.Ready = false; }
            foreach (var b in Brains) b?.Choose();
        }
    }
}
