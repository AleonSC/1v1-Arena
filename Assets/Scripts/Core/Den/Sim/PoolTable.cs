using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// The pool table in the garage, and who's at it: two at most, or one alone, who then shoots for both. The rules are in Pool.cs. There's another
    /// game on its other side: see Axle.cs. Whoever is at that is at the same table, on the same two sides.
    ///
    /// The machine of whoever's turn it is works everything out, so nobody waits for the line with their own shot. The others hear thirty
    /// times a second where every ball is and how it goes (Write, Read), and roll them on by themselves in between. Every shot, every new
    /// turn and every new game has a number of its own: whoever has the higher one is right, and with the same one it's whoever's turn it is.
    /// </summary>
    public sealed class PoolTable
    {
        public readonly Pool Game;
        /// <summary>How many shots, turns and games there have been.</summary>
        public int Count;
        /// <summary>One of them shoots for both sides. Idle: nobody has been at it since the last game.</summary>
        public bool Alone = true, Idle = true;
        /// <summary>Where the cue points, by the table's numbers, how far it's drawn back, 0 to 1, and where its tip meets the ball, -1 to 1, to the right and up.</summary>
        public float Way, Power;
        public Vector2 Spin;
        /// <summary>The cue ball is in hand, and hasn't been put down yet.</summary>
        public bool Placing;
        /// <summary>Seconds since the balls came to rest, or since they were hit.</summary>
        public float Rest = 9f;
        /// <summary>We only hear about it, and have heard something.</summary>
        public bool Told { get; private set; }
        /// <summary>What there was to hear since the last frame, for whoever makes the noises.</summary>
        public readonly List<Pool.Heard> Noises = new List<Pool.Heard>();

        /// <summary>So long after the last ball the next game is set up.</summary>
        public const float Again = 6f;

        readonly Vector2[] slip = new Vector2[Pool.Balls]; // how far off each ball is shown from where it is, once we've heard better
        float slipWay;
        int first; // who breaks

        public PoolTable(int? seed = null) => Game = new Pool(seed);

        /// <summary>In another room, with another table.</summary>
        public void Reset()
        {
            Game.Rack(0);
            Count = 0; Alone = Idle = true; Way = Power = 0f; Spin = Vector2.zero; Placing = false; Rest = 9f; Told = false; first = 0;
            Forget();
            Noises.Clear();
        }

        void Forget() { for (int n = 0; n < slip.Length; n++) slip[n] = Vector2.zero; slipWay = 0f; }

        /// <summary>Whoever is at that side of it: their number, or -1. If two think it's them, the lower number has it.</summary>
        public static int At(Party party, int side)
        {
            for (int p = 0; p < Party.Most; p++) if (party.Guests[p].Now == Doing.Pool && party.Guests[p].Cue == side) return p;
            return -1;
        }

        /// <summary>Whoever shoots now: the one whose turn it is, or the only one there. -1: nobody.</summary>
        public int Shooter(Party party) { int p = At(party, Game.Turn); return p >= 0 ? p : At(party, 1 - Game.Turn); }

        /// <summary>The guest on whose machine it's worked out. While nobody plays it's the room's owner's.</summary>
        public int Runner(Party party) { int p = Shooter(party); return p < 0 ? 0 : p; }

        /// <summary>The side for somebody who steps up to it, or -1: there are two already.</summary>
        public static int Free(Party party, Guest who)
        {
            bool one = false, two = false;
            foreach (var g in party.Guests) if (g != who && g.Now == Doing.Pool) { one |= g.Cue == 0; two |= g.Cue == 1; }
            return !one ? 0 : !two ? 1 : -1;
        }

        /// <summary>Whether they may aim and shoot right now.</summary>
        public bool May(Party party, int p) => p >= 0 && party.Axle.Plays(Tabletop.Pool) && !Game.Moving && Game.Winner < 0 && !Idle && Shooter(party) == p;

        /// <summary>One frame. runs: it's worked out here.</summary>
        public void Step(Party party, float dt, bool runs)
        {
            Noises.Clear();
            dt = Mathf.Min(dt, 0.1f);
            Rest += dt;
            float k = Mathf.Exp(-dt * 12f);
            for (int n = 0; n < slip.Length; n++) slip[n] *= k;
            slipWay *= k;
            if (runs) Manage(party);
            if (!Game.Moving) return;
            Game.Run(dt, Noises, runs);
            if (Game.Moving) return;
            // Everything lies still. Whoever is next takes over from here.
            Count++; Rest = 0f; Power = 0f; Spin = Vector2.zero; Placing = Game.Hand;
            Way = Game.Toward(Way) + 0.05f;
        }

        void Manage(Party party)
        {
            bool one = At(party, 0) >= 0, two = At(party, 1) >= 0;
            if (!one && !two)
            {
                if (!Idle && !Game.Moving) { Idle = Alone = true; Power = 0f; Placing = false; Count++; }
                return;
            }
            if (Game.Moving || !party.Axle.Plays(Tabletop.Pool)) return; // or it waits on the other side, as it was
            bool alone = !(one && two);
            // A new game: for somebody who has just come, for two instead of one, or once the last one has sunk in.
            if (Idle || Alone && !alone || Game.Winner >= 0 && Rest > Again) New(alone ? one ? 0 : 1 : Idle || Alone ? one ? 0 : 1 : first);
            else if (alone != Alone) Count++;
            Alone = alone;
        }

        void New(int who)
        {
            Game.Rack(who);
            first = 1 - who;
            Idle = false; Placing = true; Way = 0f; Power = 0f; Spin = Vector2.zero; Rest = 0f; Count++;
            Forget();
        }

        /// <summary>The cue ball stays where it has been put.</summary>
        public void PutDown() { Placing = false; Way = Game.Toward(Way) + (Game.Opening ? 0f : 0.05f); }

        public void Shoot(float power)
        {
            Game.Strike(Way, power, Spin.x, Spin.y);
            Placing = false; Power = 0f; Rest = 0f; Count++;
            Noises.Add(new Pool.Heard { What = Pool.Noise.Ball, Hard = -power, Ball = 0 }); // the cue
        }

        // ------------------------------------------------------------------ what's seen of it

        /// <summary>Where a ball is shown in the room: its middle.</summary>
        public Vector3 Ball(int n) => Pool.On(Game.At[n].X + slip[n].x, Game.At[n].Y + slip[n].y, Pool.Ball);
        public float ShownWay => Way + slipWay;

        /// <summary>How long the cue is, and how much further back its tip is when it's drawn all the way.</summary>
        public const float CueLong = 1.31f, Drawn = 0.26f;

        /// <summary>Where the cue is: its tip, and which way it points. It's steeper the closer the cushion is behind the ball.</summary>
        public void Cue(out Vector3 tip, out Vector3 way)
        {
            float a = ShownWay, dx = Mathf.Cos(a), dy = Mathf.Sin(a), x = (float)Game.At[0].X + slip[0].x, y = (float)Game.At[0].Y + slip[0].y, behind = 9f;
            if (Mathf.Abs(dx) > 1e-4f) behind = Mathf.Min(behind, (Mathf.Sign(dx) * Pool.HalfLong + x) / dx);
            if (Mathf.Abs(dy) > 1e-4f) behind = Mathf.Min(behind, (Mathf.Sign(dy) * Pool.HalfWide + y) / dy);
            float down = Mathf.Clamp(0.06f + 0.026f / Mathf.Max(0.05f, behind + 0.05f), 0.07f, 0.40f), back = Pool.Ball + 0.012f + Power * Drawn, side = Spin.x * Pool.Ball * 0.45f;
            way = Pool.Way(a) * Mathf.Cos(down) + Vector3.down * Mathf.Sin(down);
            tip = Pool.On(x - dx * back * Mathf.Cos(down) + dy * side, y - dy * back * Mathf.Cos(down) - dx * side, Pool.Ball * (1f + Spin.y * 0.45f) + back * Mathf.Sin(down));
        }

        /// <summary>Where somebody at the table stands, and which way they face: behind the cue if they shoot, or by the corner that's furthest from whoever does.</summary>
        public Vector2 Stand(Party party, Guest g, out float face)
        {
            int me = party.Number(g), who = Shooter(party);
            Vector2 middle = new Vector2(Floor.PoolX, Floor.PoolZ);
            if (who == me || who < 0)
            {
                if (Game.Moving || Game.Winner >= 0 || Idle) { face = g.Turn; return g.At; } // they watch from there
                return Behind(out face);
            }
            Vector2 other = Game.Moving ? party.Guests[who].At : Behind(out _), best = g.At;
            float most = -1f;
            for (int i = 0; i < Floor.PoolSides; i++)
            {
                Vector2 at = Floor.PoolSide(i);
                float far = Mathf.Min(1.7f, (at - other).magnitude) - 0.35f * (at - g.At).magnitude; // no further round than they have to
                if (far > most) { most = far; best = at; }
            }
            face = Guest.Facing(middle - best);
            return best;
        }

        Vector2 Behind(out float face)
        {
            // The body is to the left of the cue, and as close to the ball as the table lets it.
            Vector3 ball = Ball(0), way = Pool.Way(ShownWay);
            Vector2 dir = new Vector2(way.x, way.z), at = new Vector2(ball.x, ball.z), off = at - new Vector2(Floor.PoolX, Floor.PoolZ);
            float edge = 9f;
            if (Mathf.Abs(dir.x) > 1e-4f) edge = Mathf.Min(edge, (Floor.PoolHalf + Mathf.Sign(dir.x) * off.x) / Mathf.Abs(dir.x));
            if (Mathf.Abs(dir.y) > 1e-4f) edge = Mathf.Min(edge, (Floor.PoolDeep + Mathf.Sign(dir.y) * off.y) / Mathf.Abs(dir.y));
            face = Guest.Facing(dir) + 24f;
            if (edge > 1.25f)
            {
                // Too far to reach from there: from wherever they're closest to the cue, and not in front of the ball.
                Vector2 mid = off - dir * 0.8f, wide = new Vector2(Floor.PoolHalf + 0.20f, Floor.PoolDeep + 0.20f), left = new Vector2(-dir.y, dir.x), best = off - dir * (edge + 0.20f);
                float least = (best - mid).magnitude;
                for (int i = 0; i < 4; i++)
                {
                    Vector2 by = i < 2 ? new Vector2(i == 0 ? wide.x : -wide.x, mid.y) : new Vector2(mid.x, i == 2 ? wide.y : -wide.y);
                    float far = (by - mid).magnitude + (Vector2.Dot(by - off, dir) > -0.35f ? 0.5f : 0f) + (Vector2.Dot(by - off, left) < 0f ? 0.12f : 0f);
                    if (far < least) { least = far; best = by; }
                }
                face = Guest.Facing(dir) + 0.6f * Mathf.DeltaAngle(Guest.Facing(dir), Guest.Facing(off - dir * 0.3f - best)) + 12f;
                return Floor.Clear(new Vector2(Floor.PoolX, Floor.PoolZ) + best, Floor.Body - 0.04f);
            }
            return Floor.Clear(at - dir * Mathf.Max(edge + 0.20f, 0.62f) - new Vector2(dir.y, -dir.x) * 0.13f, Floor.Body - 0.04f);
        }

        // ------------------------------------------------------------------ on the line

        const float Fine = 20000f, Fast = 2000f, Round = 100f, Radians = 10000f;
        const int Fixed = 18;
        /// <summary>The longest that a message about it gets: every ball that's there, all of them rolling.</summary>
        public const int Most = Fixed + Pool.Balls * 14;

        static short Short(double v, float by) => (short)Mathf.Clamp(Mathf.Round((float)v * by), -32767f, 32767f);

        public void Write(BinaryWriter w)
        {
            w.Write((ushort)Count);
            w.Write((byte)((Game.Turn != 0 ? 1 : 0) | (Game.Hand ? 2 : 0) | (Game.Opening ? 4 : 0) | (Game.Moving ? 8 : 0) | (Alone ? 16 : 0) | (Idle ? 32 : 0) | (Placing ? 64 : 0) | (first != 0 ? 128 : 0)));
            w.Write((byte)(Game.Winner + 1 | Game.Group[0] + 1 << 2 | Game.Group[1] + 1 << 4 | (Game.By != 0 ? 64 : 0) | (Game.Foul ? 128 : 0)));
            w.Write((byte)((int)Game.Said | (Game.Again ? 128 : 0)));
            w.Write(Short(Mathf.Repeat(Way + Mathf.PI, Mathf.PI * 2f) - Mathf.PI, Radians));
            w.Write((byte)Mathf.Round(Mathf.Clamp01(Power) * 255f)); w.Write((sbyte)Mathf.Round(Mathf.Clamp(Spin.x, -1f, 1f) * 127f)); w.Write((sbyte)Mathf.Round(Mathf.Clamp(Spin.y, -1f, 1f) * 127f));
            w.Write(Mathf.Min(Rest, 99f));
            int gone = 0, moves = 0;
            for (int n = 0; n < Pool.Balls; n++) { if (Game.At[n].Gone) gone |= 1 << n; else if (Game.At[n].Moves) moves |= 1 << n; }
            w.Write((ushort)gone); w.Write((ushort)moves);
            for (int n = 0; n < Pool.Balls; n++)
            {
                var b = Game.At[n];
                if (b.Gone) continue;
                w.Write(Short(b.X, Fine)); w.Write(Short(b.Y, Fine));
                if (!b.Moves) continue;
                w.Write(Short(b.Vx, Fast)); w.Write(Short(b.Vy, Fast)); w.Write(Short(b.Wx, Round)); w.Write(Short(b.Wy, Round)); w.Write(Short(b.Wz, Round));
            }
        }

        /// <summary>The same number, or a later one: they start over after 65535.</summary>
        static int Later(int a, int b) => (short)(a - b);

        /// <summary>
        /// Takes in what another machine says, from `from` on, size bytes of it. by: who says so, on the owner's machine: only whoever plays may, and with the same number
        /// only whoever's turn it is. -1: it's the owner, who speaks for everybody. False if it's no use.
        /// </summary>
        public bool Read(byte[] body, int from, int size, Party party, int by, int me)
        {
            if (from < 0 || size < Fixed || size > Most || body.Length < from + size) return false;
            var r = new BinaryReader(new MemoryStream(body, from, size));
            int count = r.ReadUInt16(), late = Later(count, Count & 0xFFFF);
            bool ours = Told || by >= 0 ? late < 0 || late == 0 && (by >= 0 ? Runner(party) != by : Runner(party) == me) : false;
            if (ours) return false;
            int flags = r.ReadByte(), more = r.ReadByte(), said = r.ReadByte();
            float way = r.ReadInt16() / Radians, power = r.ReadByte() / 255f, sx = r.ReadSByte() / 127f, sy = r.ReadSByte() / 127f, rest = r.ReadSingle();
            int gone = r.ReadUInt16(), moves = r.ReadUInt16(), need = 0;
            for (int n = 0; n < Pool.Balls; n++) if ((gone >> n & 1) == 0) need += (moves >> n & 1) != 0 ? 14 : 4;
            if (size != Fixed + need || float.IsNaN(rest)) return false;

            bool same = Told && late == 0;
            Count = count;
            Game.Turn = flags & 1; Game.Hand = (flags & 2) != 0; Game.Opening = (flags & 4) != 0; Game.Moving = (flags & 8) != 0;
            Alone = (flags & 16) != 0; Idle = (flags & 32) != 0; Placing = (flags & 64) != 0; first = flags >> 7;
            Game.Winner = Mathf.Min(more & 3, 2) - 1; Game.Group[0] = Mathf.Min(more >> 2 & 3, 2) - 1; Game.Group[1] = Mathf.Min(more >> 4 & 3, 2) - 1; Game.By = more >> 6 & 1; Game.Foul = (more & 128) != 0;
            Game.Said = (Pool.Word)Mathf.Min(said & 127, (int)Pool.Word.Stripes); Game.Again = (said & 128) != 0;
            slipWay = Told ? Mathf.Repeat(ShownWay - way + Mathf.PI, Mathf.PI * 2f) - Mathf.PI : 0f;
            Way = way; Power = power; Spin = new Vector2(sx, sy);
            if (!same || Mathf.Abs(rest - Rest) > 0.25f) Rest = Mathf.Max(0f, rest);
            for (int n = 0; n < Pool.Balls; n++)
            {
                if ((gone >> n & 1) != 0) { Game.At[n].Gone = true; slip[n] = Vector2.zero; continue; }
                var was = Game.At[n];
                var b = new Pool.Body { X = r.ReadInt16() / Fine, Y = r.ReadInt16() / Fine };
                if ((moves >> n & 1) != 0) { b.Vx = r.ReadInt16() / Fast; b.Vy = r.ReadInt16() / Fast; b.Wx = r.ReadInt16() / Round; b.Wy = r.ReadInt16() / Round; b.Wz = r.ReadInt16() / Round; }
                // It goes over to where it really is, unless that's far.
                var off = new Vector2((float)(was.X - b.X) + slip[n].x, (float)(was.Y - b.Y) + slip[n].y);
                slip[n] = Told && !was.Gone && off.sqrMagnitude < 0.09f ? off : Vector2.zero;
                Game.At[n] = b;
            }
            return Told = true;
        }
    }

    /// <summary>A computer-controlled guest at the pool table: has a look, turns the cue, draws it back and shoots.</summary>
    public sealed class PoolBot
    {
        const float Looks = 0.6f, Aims = 1.0f, Draws = 0.6f;
        Pool.Thinker mind;
        float clock, from, by;
        int at = -1;

        /// <summary>One frame of their turn. there: they've got to where they shoot from. skill: 0 to 1.</summary>
        public void Step(PoolTable table, bool there, float skill, float dt)
        {
            if (table.Game.Moving || table.Game.Winner >= 0 || table.Idle) { mind = null; return; }
            if (at != table.Count) { at = table.Count; mind = null; clock = 0f; }
            clock += dt;
            if (mind == null) { if (clock > Looks) { mind = new Pool.Thinker(table.Game, skill); clock = 0f; } return; }
            if (!mind.Done)
            {
                mind.Step();
                clock = 0f;
                if (!mind.Done) return;
                if (table.Game.Hand) table.Game.Place(mind.Best.X, mind.Best.Y);
                table.Placing = false;
                from = table.Way; by = Mathf.Repeat(mind.Best.Way - from + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
                return;
            }
            table.Way = from + by * Q.Ease(clock / Aims);
            table.Spin = new Vector2(0f, mind.Best.Up * Q.Ease(clock / Aims));
            if (clock < Aims) return;
            if (!there && clock < Aims + 6f) { clock = Aims; return; }
            table.Power = Mathf.Clamp01((clock - Aims) / Draws) * mind.Best.Power;
            if (clock > Aims + Draws + 0.12f) { table.Shoot(mind.Best.Power); mind = null; }
        }
    }
}
