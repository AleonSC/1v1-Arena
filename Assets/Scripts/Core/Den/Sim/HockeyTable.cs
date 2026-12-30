using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// The air hockey that's on the other side of the pool table (see Axle.cs), and who's at it: two at most, or one alone for practice. The game is in
    /// TableHockey.cs.
    ///
    /// Everybody moves their own mallet, and only whoever's half it's in can hit the puck. So the machine of that one works out where it goes, and
    /// nobody ever waits for the line with their own shot. On its way over the middle the puck is handed to the other machine, a moment early, so
    /// that it's theirs by the time they can reach it. Every time that happens, every goal and every new game has a number: whoever has the higher
    /// one is right, and with the same one it's whoever's half it is.
    /// </summary>
    public sealed class HockeyTable
    {
        public readonly TableHockey Game;
        /// <summary>How often the puck has been handed over, goals and games included.</summary>
        public int Count;
        /// <summary>Whose the puck is: 0 or 1.</summary>
        public int Side;
        /// <summary>There's only one of them. Idle: nobody has been at it since the last game.</summary>
        public bool Alone = true, Idle = true;
        /// <summary>Seconds since the last goal, or since the game began.</summary>
        public float Since = 9f;
        /// <summary>We only hear about it, and have heard something.</summary>
        public bool Told { get; private set; }
        public readonly List<TableHockey.Heard> Noises = new List<TableHockey.Heard>();

        /// <summary>So long after the last goal of a game the next one begins. And how long they look at the table once it has landed before anything moves.</summary>
        public const float Again = 5f, Looks = 0.9f;
        /// <summary>That much sooner than it gets there the puck is handed over.</summary>
        const double Early = 0.10;

        Vector2 slip; // how far off the puck is shown from where it is, once we've heard better
        int ahead;    // 1: we've just handed it over. 2: and hear of it now, from a while ago
        float lost;   // how long it has been lying where nobody is

        public HockeyTable(int? seed = null) => Game = new TableHockey(seed);

        /// <summary>In another room, with another table.</summary>
        public void Reset() { Game.Start(0); Count = Side = 0; Alone = Idle = true; Since = 9f; Told = false; slip = Vector2.zero; Noises.Clear(); }

        /// <summary>It's played right now.</summary>
        public static bool On(Party party) => party.Axle.Plays(Tabletop.Hockey) && party.Axle.T > Looks;

        /// <summary>The guest on whose machine the puck is worked out.</summary>
        public int Runner(Party party)
        {
            int p = PoolTable.At(party, Side);
            if (p < 0) p = PoolTable.At(party, 1 - Side);
            return p < 0 ? 0 : p;
        }

        /// <summary>One frame. runs: it's worked out here. shared: the other one is at another machine. held: nothing moves, but not because of the table.</summary>
        public void Step(Party party, float dt, bool runs, bool shared = false, bool held = false)
        {
            Noises.Clear();
            dt = Mathf.Min(dt, 0.1f);
            // What we've sent over comes back to us as it was a while ago. It doesn't go back for that: it's shown going slower until they agree.
            float size = slip.magnitude, fast = (float)System.Math.Sqrt(Game.At.Vx * Game.At.Vx + Game.At.Vy * Game.At.Vy);
            if (runs) ahead = 0;
            if (ahead == 2) { if (size > 0.004f) slip *= Mathf.Max(0f, size - Mathf.Max(0.35f, fast * 0.7f) * dt) / size; else ahead = 0; }
            else slip *= Mathf.Exp(-dt * 14f);
            bool on = On(party) && !held;
            if (runs) Manage(party, on);
            if (!on || Idle) return;
            Since += dt;
            int had = Game.Score[0] + Game.Score[1];
            Game.Run(dt, Noises, runs);
            if (!runs) return;
            if (Game.Score[0] + Game.Score[1] != had) { Count++; Since = 0f; Side = Game.Next; }
            if (Alone) { Fetch(party, dt); return; }
            if (!shared) { Side = Game.At.X < 0 ? 0 : 1; return; }
            if (Game.Gone || Game.Winner >= 0) return;
            int s = TableHockey.Out(Side);
            double deep = Game.At.X * s, away = -Game.At.Vx * s; // how far it is in their own half, and how fast it leaves
            if (deep < -0.02 && away > -0.05 || away > 0.4 && deep < away * Early && Game.Hands[Side].X * s > deep) { Side = 1 - Side; Count++; ahead = 1; }
        }

        void Manage(Party party, bool on)
        {
            bool one = PoolTable.At(party, 0) >= 0, two = PoolTable.At(party, 1) >= 0;
            if (!one && !two) { if (!Idle) { Idle = Alone = true; Count++; } return; }
            if (!on) return;
            bool alone = !(one && two);
            if (Idle || alone != Alone) { Alone = alone; New(alone ? one ? 0 : 1 : Side); }
            else if (Game.Winner >= 0 && Since > Again) New(1 - Game.Winner);
        }

        void New(int who)
        {
            Game.Start(who);
            Game.Practice = Alone;
            Game.Hold(who, Alone ? 0.4 : 1.2);
            if (Alone) Game.Aim(1 - who, TableHockey.Out(1 - who) * 0.97, 0.47); // out of the way
            Idle = false; Side = who; Since = 0f; lost = 0f; ahead = 0; slip = Vector2.zero; Count++;
        }

        /// <summary>Nobody is over there to send it back.</summary>
        void Fetch(Party party, float dt)
        {
            int mine = PoolTable.At(party, 0) >= 0 ? 0 : 1;
            if (Game.Gone) { Game.Next = Side = mine; return; }
            Side = mine;
            bool lies = Game.At.X * TableHockey.Out(mine) < 0.02 && Game.At.Vx * Game.At.Vx + Game.At.Vy * Game.At.Vy < 0.16;
            lost = lies ? lost + dt : 0f;
            if (lost > 1f) { lost = 0f; Game.Hold(mine, 0.3); }
        }

        // ------------------------------------------------------------------ what's seen of it

        /// <summary>Where the puck is shown, by the table's numbers.</summary>
        public Vector2 Puck => new Vector2((float)Game.At.X + slip.x, (float)Game.At.Y + slip.y);
        public Vector2 Mallet(int side) => new Vector2((float)Game.Hands[side].X, (float)Game.Hands[side].Y);

        /// <summary>How far from the middle they stand.</summary>
        public const float Ends = Floor.PoolFeet + 0.23f;

        /// <summary>Where the one on that side stands, and which way they face: at the end of the table, and a little to the side their hand is on.</summary>
        public Vector2 Stand(Guest g, out float face)
        {
            int s = TableHockey.Out(g.Cue);
            Vector2 hand = Mallet(g.Cue), at = new Vector2(Floor.PoolX - s * Ends, Floor.PoolZ - hand.y * 0.45f);
            face = Guest.Facing(new Vector2(Floor.PoolX, Mathf.Lerp(at.y, Floor.PoolZ, 0.5f)) - at);
            return at;
        }

        // ------------------------------------------------------------------ on the line

        const float Fine = 20000f, Fast = 6000f;
        /// <summary>How long a message about it is, always.</summary>
        public const int Size = 22;

        static short Short(double v, float by) => (short)Mathf.Clamp(Mathf.Round((float)v * by), -32767f, 32767f);

        public void Write(BinaryWriter w)
        {
            w.Write((ushort)Count);
            w.Write((byte)(Side | (Game.Gone ? 2 : 0) | (Alone ? 4 : 0) | (Idle ? 8 : 0) | Game.Next << 4 | Game.Winner + 1 << 5 | Game.By << 7));
            w.Write((byte)Mathf.Min(Game.Score[0], 255)); w.Write((byte)Mathf.Min(Game.Score[1], 255));
            w.Write((byte)Mathf.Clamp(Mathf.Round((float)Game.Left * 100f), 0f, 255f));
            w.Write(Short(Game.At.X, Fine)); w.Write(Short(Game.At.Y, Fine)); w.Write(Short(Game.At.Vx, Fast)); w.Write(Short(Game.At.Vy, Fast));
            for (int i = 0; i < 2; i++) { w.Write(Short(Game.Hands[i].Tx, Fine)); w.Write(Short(Game.Hands[i].Ty, Fine)); }
        }

        /// <summary>
        /// Takes in what another machine says, from `from` on. by: who says so, on the owner's machine, or -1: it's the owner, who speaks for everybody.
        /// Their mallets always count, but never our own; the puck only if it's theirs to tell. False if that wasn't it.
        /// </summary>
        public bool Read(byte[] body, int from, Party party, int by, int me)
        {
            if (from < 0 || body.Length < from + Size) return false;
            var r = new BinaryReader(new MemoryStream(body, from, Size));
            int count = r.ReadUInt16(), flags = r.ReadByte(), red = r.ReadByte(), blue = r.ReadByte();
            double wait = r.ReadByte() / 100.0;
            var at = new TableHockey.Disc { X = r.ReadInt16() / Fine, Y = r.ReadInt16() / Fine, Vx = r.ReadInt16() / Fast, Vy = r.ReadInt16() / Fast };
            for (int i = 0; i < 2; i++)
            {
                double x = r.ReadInt16() / Fine, y = r.ReadInt16() / Fine;
                int whose = PoolTable.At(party, i);
                if (whose != me && (by < 0 || whose == by)) { Game.Aim(i, x, y); Game.Hands[i].Most = TableHockey.Hand; }
            }
            int late = (short)(count - (Count & 0xFFFF)), runner = Runner(party);
            if ((Told || by >= 0) && (late < 0 || late == 0 && (by >= 0 ? runner != by : runner == me))) return false;

            bool same = Told && late == 0, was = Game.Gone;
            int had = Game.Score[0] + Game.Score[1];
            Count = count; Side = flags & 1;
            Game.Gone = (flags & 2) != 0; Alone = Game.Practice = (flags & 4) != 0; Idle = (flags & 8) != 0;
            Game.Next = flags >> 4 & 1; Game.Winner = Mathf.Min(flags >> 5 & 3, 2) - 1; Game.By = flags >> 7;
            Game.Score[0] = red; Game.Score[1] = blue; Game.Left = wait;
            at.X = Mathf.Clamp((float)at.X, -1.08f, 1.08f); at.Y = Mathf.Clamp((float)at.Y, -(float)TableHockey.Wide, (float)TableHockey.Wide);
            Vector2 off = Puck - new Vector2((float)at.X, (float)at.Y);
            slip = Told && !was && !Game.Gone && off.sqrMagnitude < (ahead > 0 ? 2.25f : 0.25f) ? off : Vector2.zero;
            if (ahead == 1) ahead = 2;
            double dx = at.Vx - Game.At.Vx, dy = at.Vy - Game.At.Vy;
            if (same && !was && dx * dx + dy * dy > 1.0) Noises.Add(new TableHockey.Heard { What = TableHockey.Noise.Hit, Hard = 1.5f }); // one that we didn't see coming
            Game.At = at;
            if (red + blue != had) { Since = 0f; if (Told && red + blue == had + 1) Noises.Add(new TableHockey.Heard { What = TableHockey.Noise.Goal, Hard = 3f }); }
            return Told = true;
        }
    }
}
