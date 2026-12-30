using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>What's played on the table in the garage.</summary>
    public enum Tabletop : byte { Pool, Hockey, Foosball }

    /// <summary>
    /// The table in the garage hangs on an axle: a tap and it rises, flips over and comes down with the next game on top. Hold it and it goes on
    /// turning, to the one after that and the next, until you let go. What's below is always the game that comes next, however many there are.
    /// A game stays as it was until its side is up again.
    ///
    /// The room's owner turns it, and tells the others how far it is (Write, Read). Two at the table both have to want it.
    /// </summary>
    public sealed class Axle
    {
        /// <summary>All that's in it, in the order they come up.</summary>
        public static readonly Tabletop[] Inside = { Tabletop.Pool, Tabletop.Hockey, Tabletop.Foosball };

        public enum Phase : byte { Rest, Up, Turn, Show, Drop }
        public enum Noise : byte { Lift, Tick, Rattle, Stop, Clunk }
        public struct Heard { public Noise What; public float Hard; }

        /// <summary>How high it hangs, how far it rises, and how long each part of that takes.</summary>
        public const float Mid = Pool.High - 0.15f, Lift = 0.24f, Rise = 0.26f, Spin = 0.62f, Shows = 0.34f, Taps = 0.10f, Drops = 0.15f;
        /// <summary>How long one of them waits for the other to want it too.</summary>
        public const float Stands = 6f;
        const int Ticks = 14; // of its ratchet, on the way round

        /// <summary>How often it has been flipped.</summary>
        public int Turns;
        public Phase Now;
        /// <summary>How long it has been doing that.</summary>
        public float T = 99f;
        public readonly List<Heard> Noises = new List<Heard>();

        readonly float[] wish = new float[Party.Most]; // how much longer they want it flipped
        readonly int[] seen = new int[Party.Most];     // the last time they asked
        readonly System.Random dice = new System.Random();
        int tick;

        public void Reset() { Turns = 0; Now = Phase.Rest; T = 99f; tick = 0; Noises.Clear(); for (int p = 0; p < wish.Length; p++) wish[p] = 0f; }

        static Tabletop In(int n) => Inside[(n % Inside.Length + Inside.Length) % Inside.Length];
        public Tabletop Top => In(Turns);
        public Tabletop Next => In(Turns + 1);
        public bool Rests => Now == Phase.Rest;
        /// <summary>That one is up, and lies still.</summary>
        public bool Plays(Tabletop game) => Rests && Top == game;
        /// <summary>They want it flipped, and somebody else at the table doesn't yet.</summary>
        public bool Wants(int p) => p >= 0 && wish[p] > 0f;

        /// <summary>One frame. runs: it's our table. bot: who of them always agrees, or -1.</summary>
        public void Step(Party party, float dt, bool runs, int bot = -1)
        {
            dt = Mathf.Min(dt, 0.1f);
            T = Mathf.Min(T + dt, 99f);
            if (Now == Phase.Turn) Ratchet();
            if (!runs) { if (!Rests) T = Mathf.Min(T, Long); return; } // the last of it waits for word
            bool held = false;
            for (int p = 0; p < Party.Most; p++)
            {
                var g = party.Guests[p];
                bool asks = g.Flips != seen[p];
                seen[p] = g.Flips;
                if (PoolTable.At(party, g.Cue) != p || g.Now != Doing.Pool) { wish[p] = 0f; continue; }
                held |= g.Holds;
                wish[p] = Mathf.Max(0f, wish[p] - dt);
                if (asks && Rests && !(Top == Tabletop.Pool && party.Pool.Game.Moving)) wish[p] = Stands;
            }
            if (Rests)
            {
                bool any = false, all = true;
                for (int side = 0; side < 2; side++) { int p = PoolTable.At(party, side); if (p < 0) continue; any |= wish[p] > 0f; all &= wish[p] > 0f || p == bot; }
                if (!any || !all || Top == Tabletop.Pool && party.Pool.Game.Moving) return;
                for (int p = 0; p < wish.Length; p++) wish[p] = 0f;
                Go(Phase.Up);
                return;
            }
            if (Now == Phase.Show ? T < (held ? Shows : Taps) : T < Long) return;
            switch (Now)
            {
                case Phase.Up: Go(Phase.Turn); break;
                case Phase.Turn: Turns++; Go(Phase.Show); break;
                case Phase.Show: Go(held ? Phase.Turn : Phase.Drop); break;
                case Phase.Drop: Go(Phase.Rest); break;
            }
        }

        float Long => Now == Phase.Up ? Rise : Now == Phase.Turn ? Spin : Now == Phase.Show ? Shows : Drops;

        void Go(Phase to)
        {
            Now = to; T = 0f; tick = 0;
            switch (to)
            {
                case Phase.Up: Noises.Add(new Heard { What = Noise.Lift, Hard = 1f }); break;
                case Phase.Show: Noises.Add(new Heard { What = Noise.Stop, Hard = 1f }); break;
                case Phase.Rest: Noises.Add(new Heard { What = Noise.Clunk, Hard = 1f }); break;
            }
        }

        void Ratchet()
        {
            float k = Mathf.Clamp01(T / Spin);
            int at = (int)(Along(k) * Ticks);
            if (at == tick || at >= Ticks) return;
            tick = at;
            Noises.Add(new Heard { What = Noise.Tick, Hard = 0.5f + 0.5f * Mathf.Sin(k * Mathf.PI) });
            if (dice.NextDouble() < 0.8) Noises.Add(new Heard { What = Noise.Rattle, Hard = (float)dice.NextDouble() }); // there are always balls in it somewhere
        }

        static float Along(float k) => k < 0.5f ? 4f * k * k * k : 1f - (2f - 2f * k) * (2f - 2f * k) * (2f - 2f * k) / 2f;

        // ------------------------------------------------------------------ what's seen of it

        /// <summary>How far up it is, 0 to 1 and a little more when it lands, and how far round, in degrees.</summary>
        public float High => Now == Phase.Up ? Q.Ease(T / Rise) : Now == Phase.Drop ? 1f - Mathf.Clamp01(T / Drops) * Mathf.Clamp01(T / Drops) : Rests ? T < 0.6f ? 0.035f * Mathf.Abs(Mathf.Sin(T * 22f)) * Mathf.Exp(-T * 12f) : 0f : 1f;
        public float Angle => Now == Phase.Turn ? 180f * Along(Mathf.Clamp01(T / Spin)) : Now == Phase.Show ? 2.6f * Mathf.Sin(T * 26f) * Mathf.Exp(-T * 11f) : 0f;
        /// <summary>One end is a little lower than the other when it lands, in degrees.</summary>
        public float Tips => Rests && T < 0.6f ? 0.35f * Mathf.Sin(T * 40f) * Mathf.Exp(-T * 9f) : 0f;
        /// <summary>It moves, or has only just stopped.</summary>
        public bool Moves => !Rests || T < 0.6f;

        /// <summary>The game whose name they're about to need: the one that's on its way up.</summary>
        public Tabletop Coming => Now == Phase.Up || Now == Phase.Turn ? Next : Top;

        /// <summary>Where somebody at the table stands, and which way they face. While it turns nobody is in its way.</summary>
        public Vector2 Stand(Party party, Guest g, out float face)
        {
            if (Rests) return Top == Tabletop.Hockey ? party.Hockey.Stand(g, out face) : Top == Tabletop.Foosball ? party.Foosball.Stand(g, out face) : party.Pool.Stand(party, g, out face);
            Vector2 middle = new Vector2(Floor.PoolX, Floor.PoolZ), off = g.At - middle, at = g.At;
            if (Mathf.Abs(off.x) < Floor.PoolHalf + Floor.Body && Mathf.Abs(off.y) < Away) at = Floor.Clear(new Vector2(at.x, middle.y + (off.y < 0f ? -Away : Away)));
            face = Guest.Facing(middle - at);
            return at;
        }

        const float Away = Floor.PoolDeep + 0.36f;

        // ------------------------------------------------------------------ on the line

        /// <summary>How long a message about it is.</summary>
        public const int Size = 6;

        public void Write(BinaryWriter w)
        {
            int wants = 0;
            for (int p = 0; p < wish.Length; p++) if (wish[p] > 0f) wants |= 1 << p;
            w.Write((ushort)Turns); w.Write((byte)Now); w.Write((ushort)Mathf.Min(T * 1000f, 65535f)); w.Write((byte)wants);
        }

        public void Read(BinaryReader r)
        {
            int turns = r.ReadUInt16();
            var now = (Phase)Mathf.Min(r.ReadByte(), (byte)Phase.Drop);
            float t = r.ReadUInt16() / 1000f;
            int wants = r.ReadByte();
            for (int p = 0; p < wish.Length; p++) wish[p] = (wants >> p & 1) != 0 ? 1f : 0f;
            if (turns == (Turns & 0xFFFF) && now == Now) { if (Mathf.Abs(t - T) > 0.15f && !(Rests && T > 2f && t > 2f)) T = t; return; }
            Turns = turns;
            if (now == Phase.Rest && t > 1f) { Now = now; T = t; return; } // we've only just come in
            Go(now);
            T = t;
        }
    }
}
