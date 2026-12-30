using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// The foosball on the table that flips over (see Axle.cs), and who's at it: two at most, or one alone for practice. The game is in
    /// TableFoosball.cs.
    ///
    /// Both have men all over the pitch, so the ball isn't on anybody's half. Instead everybody's machine decides about their own men, and nobody
    /// waits for the line: whatever touches the ball there counts, and the ball is theirs from then on (Owner). The other machine is told how
    /// it left that foot, and lets it roll on from there by the same rules, so it needs no more until the next touch. The other one's men only stand in the way there until
    /// we hear better. Whoever has to keep a goal decides whether it's in. Count goes up whenever the ball changes hands, and Hits with every touch:
    /// the higher number is right. If both have touched it in the same moment, a goal goes first, and then side 0.
    /// </summary>
    public sealed class FoosballTable
    {
        public readonly TableFoosball Game;
        /// <summary>How often the ball has gone from one to the other, games included, and how often it has been touched since.</summary>
        public int Count, Hits;
        /// <summary>Whose machine knows best about the ball: 0 or 1.</summary>
        public int Owner;
        /// <summary>There's only one of them. Idle: nobody has been at it since the last game.</summary>
        public bool Alone = true, Idle = true;
        /// <summary>Seconds since the last goal, or since the game began.</summary>
        public float Since = 9f;
        /// <summary>We only hear about it, and have heard something.</summary>
        public bool Told { get; private set; }
        public readonly List<TableFoosball.Heard> Noises = new List<TableFoosball.Heard>();

        /// <summary>So long after the last goal of a game the next one begins.</summary>
        public const float Again = 5f;

        TableFoosball.Disc left;   // how the ball left the last foot
        Vector2 slip;              // how far off it's shown from where it is, once we've heard better
        float lost, doubt, unsure; // how long it has been lying where nobody is, in a goal that nobody has counted, and rolling differently here than there perhaps

        public FoosballTable(int? seed = null) => Game = new TableFoosball(seed);

        /// <summary>In another room, with another table.</summary>
        public void Reset() { Game.Start(0); Count = Hits = Owner = 0; Alone = Idle = true; Since = 9f; Told = false; slip = Vector2.zero; left = Game.At; Noises.Clear(); }

        /// <summary>It's played right now.</summary>
        public static bool On(Party party) => party.Axle.Plays(Tabletop.Foosball) && party.Axle.T > HockeyTable.Looks;

        /// <summary>The guest on whose machine that side's men count: their own, or if nobody's there the other one's.</summary>
        static int Of(Party party, int side)
        {
            int p = PoolTable.At(party, side);
            if (p < 0) p = PoolTable.At(party, 1 - side);
            return p < 0 ? 0 : p;
        }

        /// <summary>The guest whose machine knows best about the ball.</summary>
        public int Runner(Party party) => Of(party, Owner);

        /// <summary>One frame. me: whose machine this is, or -1: everybody's. held: nothing moves, but not because of the table.</summary>
        public void Step(Party party, float dt, int me, bool held = false)
        {
            Noises.Clear();
            dt = Mathf.Min(dt, 0.1f);
            slip *= Mathf.Exp(-dt * 13f);
            for (int s = 0; s < 2; s++) Game.Mine[s] = me < 0 || Of(party, s) == me;
            bool on = On(party) && !held;
            if (Game.Mine[Owner]) Manage(party, on);
            if (!on || Idle) return;
            Since += dt;
            int had = Game.Score[0] + Game.Score[1];
            Game.Touched = -1;
            Game.Run(dt, Noises);
            Follow();
            if (Game.Score[0] + Game.Score[1] != had) Since = 0f;
            // It went in at the other end, and they never said anything about it.
            doubt = Game.Gone && !Game.Counted ? doubt + dt : 0f;
            if (doubt > 1.5f && Game.Mine[Owner]) { Game.Count(Noises); Take(Owner); doubt = Since = 0f; }
            // It came off one of their men here, and they don't know anything about that; or it's about to stop. Then it is where it is on the owner's machine:
            // otherwise it could lie at one place here and at another there, and everybody would wait for the other.
            bool slow = Game.At.Vx * Game.At.Vx + Game.At.Vy * Game.At.Vy < 0.06;
            unsure = Game.Mine[Owner] && !Game.Mine[1 - Owner] && Game.Held < 0 && !Game.Gone && (Game.Guessed || slow) ? unsure + dt : 0f;
            if (unsure > 0.45f) Take(Owner);
            if (Alone && Game.Mine[Owner]) Fetch(party, dt);
        }

        /// <summary>One of ours has touched it.</summary>
        void Follow()
        {
            if (Game.Touched < 0) return;
            Take(Game.Touched);
            Game.Touched = -1;
        }

        void Take(int side) { if (Owner != side) { Owner = side; Count++; Hits = 0; } else Hits++; left = Game.At; Game.Guessed = false; unsure = 0f; }

        void Manage(Party party, bool on)
        {
            bool one = PoolTable.At(party, 0) >= 0, two = PoolTable.At(party, 1) >= 0;
            if (!one && !two) { if (!Idle) { Idle = Alone = true; Count++; } return; }
            if (!on) return;
            bool alone = !(one && two);
            if (Idle || alone != Alone) { Alone = alone; New(alone ? one ? 0 : 1 : Owner); }
            else if (Game.Winner >= 0 && Since > Again) New(1 - Game.Winner);
        }

        void New(int who)
        {
            Game.Start(who);
            Game.Practice = Alone;
            Game.Pause(who, Alone ? 0.4 : 1.2);
            Idle = false; Owner = who; Since = lost = 0f; slip = Vector2.zero; Count++; Hits = 0; left = Game.At;
        }

        /// <summary>Nobody is over there to send it back.</summary>
        void Fetch(Party party, float dt)
        {
            int mine = PoolTable.At(party, 0) >= 0 ? 0 : 1;
            if (Game.Gone) { Game.In = mine; if (Owner != mine) Take(mine); return; }
            double off = Mathf.Abs((float)(Game.At.X - TableFoosball.RodX(mine, Game.Nearest(mine)))), v = Game.At.Vx * Game.At.Vx + Game.At.Vy * Game.At.Vy;
            lost = Game.Held < 0 && off > 0.10 && v < 0.02 ? lost + dt : 0f;
            if (lost > 0.8f) { lost = 0f; Game.Pause(mine, 0.3); Take(mine); }
        }

        // ------------------------------------------------------------------ what's seen of it

        /// <summary>Where the ball is shown, by the table's numbers.</summary>
        public Vector2 Ball => new Vector2((float)Game.At.X + slip.x, (float)Game.At.Y + slip.y);

        /// <summary>The first of the two rods they have their hands on, from their own goal on: the ones round the ball.</summary>
        public int Grip(int side)
        {
            float ahead = (float)Game.At.X * -TableFoosball.Out(side);
            ref int was = ref grips[side];
            if (Game.Gone) return was;
            const float a = -0.40f, b = 0.02f, more = 0.05f;
            was = ahead < a + (was == 0 ? more : -more) ? 0 : ahead < b + (was <= 1 ? more : -more) ? 1 : 2;
            return was;
        }
        readonly int[] grips = { 1, 1 };

        /// <summary>How far from the middle they stand.</summary>
        public const float Beside = 1.26f;

        /// <summary>Where the one on that side stands, and which way they face: along the table, behind the rods they need.</summary>
        public Vector2 Stand(Guest g, out float face)
        {
            int s = TableFoosball.Out(g.Cue), first = Grip(g.Cue);
            float x = (float)(TableFoosball.RodX(g.Cue, first) + TableFoosball.RodX(g.Cue, first + 1)) * 0.5f * 0.92f;
            face = s < 0 ? 180f : 0f;
            return new Vector2(Floor.PoolX - x, Floor.PoolZ - s * Beside);
        }

        /// <summary>The middle of a handle, in the room. stow: 1 when all of them are pushed in, so that the table can turn.</summary>
        public Vector3 Handle(int side, int rod, float stow = 0f)
        {
            int s = TableFoosball.Out(side);
            double slide = Slid(side, rod, stow), far = Floor.PoolDeep + 0.016 + TableFoosball.Slides[rod] + 0.043;
            return Pool.On(TableFoosball.RodX(side, rod), s * far + slide, TableFoosball.High);
        }

        /// <summary>How far that rod is slid.</summary>
        public double Slid(int side, int rod, float stow) => Mathf.Lerp((float)Game.Teams[side].Rods[rod].Slide, -TableFoosball.Out(side) * (float)TableFoosball.Slides[rod], stow);

        // ------------------------------------------------------------------ on the line

        const float Fine = 20000f, Quick = 5000f;
        /// <summary>How long a message about it is, always.</summary>
        public const int Size = 28;

        static short Short(double v, float by) => (short)Mathf.Clamp(Mathf.Round((float)v * by), -32767f, 32767f);

        public void Write(BinaryWriter w)
        {
            w.Write((ushort)Count); w.Write((byte)Hits);
            w.Write((byte)(Owner | (Game.Gone ? 2 : 0) | (Alone ? 4 : 0) | (Idle ? 8 : 0) | Game.Winner + 1 << 4 | Game.By << 6 | Game.In << 7));
            w.Write((byte)Mathf.Min(Game.Score[0], 255)); w.Write((byte)Mathf.Min(Game.Score[1], 255));
            w.Write((byte)Mathf.Clamp(Mathf.Round((float)Game.Left * 100f), 0f, 255f));
            w.Write((byte)((Game.Held < 0 ? 0 : 1 + Game.Held * 20 + Game.HeldRod * 5 + Game.HeldMan) | (Game.Gone && !Game.Counted ? 128 : 0)));
            w.Write(Short(left.X, Fine)); w.Write(Short(left.Y, Fine)); w.Write(Short(left.Vx, Quick)); w.Write(Short(left.Vy, Quick));
            foreach (var t in Game.Teams)
            {
                for (int r = 0; r < TableFoosball.Rods; r++) w.Write((sbyte)Mathf.Round((float)(t.Rods[r].Goal / TableFoosball.Slides[r]) * 127f));
                w.Write((byte)((t.Pull ? 1 : 0) | (t.Pin ? 2 : 0) | t.Hand << 2 | (t.Kicks & 15) << 4));
                w.Write((byte)Mathf.Round((float)(t.Pull ? t.Charge : t.Power) * 255f));
            }
        }

        /// <summary>
        /// Takes in what another machine says, from `from` on. by: who says so, on the owner's machine, or -1: it's the owner, who speaks for everybody.
        /// Their men always count, but never our own; the ball only if they know better. False if they didn't.
        /// </summary>
        public bool Read(byte[] body, int from, Party party, int by, int me)
        {
            if (from < 0 || body.Length < from + Size) return false;
            var r = new BinaryReader(new MemoryStream(body, from, Size));
            int count = r.ReadUInt16(), hits = r.ReadByte(), flags = r.ReadByte(), one = r.ReadByte(), two = r.ReadByte();
            double wait = r.ReadByte() / 100.0;
            int held = r.ReadByte();
            var at = new TableFoosball.Disc { X = r.ReadInt16() / Fine, Y = r.ReadInt16() / Fine, Vx = r.ReadInt16() / Quick, Vy = r.ReadInt16() / Quick };
            for (int i = 0; i < 2; i++)
            {
                var t = Game.Teams[i];
                int whose = PoolTable.At(party, i);
                bool counts = whose != me && (by < 0 || whose == by);
                for (int k = 0; k < TableFoosball.Rods; k++) { double goal = r.ReadSByte() / 127.0; if (counts) t.Rods[k].Goal = Mathf.Clamp((float)goal, -1f, 1f) * TableFoosball.Slides[k]; }
                int does = r.ReadByte();
                double much = r.ReadByte() / 255.0;
                if (!counts) continue;
                int hand = does >> 2 & 3, kicks = does >> 4;
                bool pulls = (does & 1) != 0;
                if (Told && kicks != (t.Kicks & 15)) { Game.Kick(i, hand, pulls ? 0.5 : much); }
                t.Kicks = kicks;
                if (pulls) { if (!t.Swings) t.Hand = hand; if (!t.Pull) t.Charge = much; }
                t.Pull = pulls; t.Pin = (does & 2) != 0;
            }
            int late = (short)(count - (Count & 0xFFFF)), more = (sbyte)(hits - (Hits & 0xFF));
            int owner = flags & 1, runner = Runner(party);
            int had = Game.Score[0] + Game.Score[1];
            // Only whoever has the ball knows when it's touched again.
            if (by >= 0 && late == 0 && Of(party, owner) != by) return false;
            // Both have touched it at the same moment, each on their own machine: a goal goes first, and then side 0.
            bool both = late == 0 && owner != Owner, first = one + two != had ? one + two > had : owner == 0;
            if ((Told || by >= 0) && (late < 0 || late == 0 && (both ? !first : more <= 0 || runner == me))) return false;

            bool was = Game.Gone;
            Vector2 seen = Ball;
            Count = count; Hits = hits; Owner = owner;
            Game.Gone = (flags & 2) != 0; Game.Counted = (held & 128) == 0; Alone = Game.Practice = (flags & 4) != 0; Idle = (flags & 8) != 0;
            Game.Winner = Mathf.Min(flags >> 4 & 3, 2) - 1; Game.By = flags >> 6 & 1; Game.In = flags >> 7;
            Game.Score[0] = one; Game.Score[1] = two; Game.Left = wait;
            held &= 127;
            int side = (held - 1) / 20, rod = (held - 1) % 20 / 5, man = (held - 1) % 5;
            if (held > 0 && side < 2 && man < TableFoosball.Men[rod] && !Game.Gone)
            {
                if (Game.Held < 0) { Game.Stuck = 0; if (Told) Noises.Add(new TableFoosball.Heard { What = TableFoosball.Noise.Trap, Hard = 1f }); }
                Game.Held = side; Game.HeldRod = rod; Game.HeldMan = man;
            }
            else Game.Held = -1;
            at.X = Mathf.Clamp((float)at.X, -1.02f, 1.02f); at.Y = Mathf.Clamp((float)at.Y, -(float)TableFoosball.Wide, (float)TableFoosball.Wide);
            Game.At = left = at; Game.Guessed = false; unsure = 0f;
            Vector2 off = seen - new Vector2((float)at.X, (float)at.Y);
            slip = Told && !was && !Game.Gone && off.sqrMagnitude < 4f ? off : Vector2.zero;
            if (one + two != had) { Since = 0f; if (Told && one + two == had + 1) Noises.Add(new TableFoosball.Heard { What = TableFoosball.Noise.Goal, Hard = 3f }); }
            return Told = true;
        }
    }
}
