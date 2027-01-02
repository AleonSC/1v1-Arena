using System.Collections.Generic;
using Hockey.Sim;
using UnityEngine;

namespace Skate.Sim
{
    /// <summary>
    /// Runs a Race in real time and says where to draw things between two of its steps. The view can't tell a Host (also against
    /// a bot) from a Guest. It works like Air Hockey's (AirHockey/Sim/Online.cs), because a rhythm can't wait for
    /// the network: every push is judged by the step it was made in, whoever's machine that was on.
    /// </summary>
    public abstract class Runner
    {
        public readonly Race Race;
        /// <summary>What happened since the last frame. The view empties it.</summary>
        public readonly List<Moment> Happened = new List<Moment>();
        readonly Vector2[] before = new Vector2[2];
        protected float Leftover;

        protected Runner(int seed) { Race = new Race(seed); Remember(); }

        protected void Remember() { for (int i = 0; i < 2; i++) before[i] = new Vector2(Race.S[i].S, Race.S[i].X); }

        /// <summary>How far along and across a skater is to be drawn.</summary>
        public virtual Vector2 At(int i)
        {
            var now = new Vector2(Race.S[i].S, Race.S[i].X);
            return (now - before[i]).sqrMagnitude > 1f ? now : Vector2.Lerp(before[i], now, Leftover / Rules.Dt);
        }
    }

    /// <summary>The machine that decides. Online, Player 2's moves arrive marked with the step they belong to.</summary>
    public sealed class Host : Runner
    {
        /// <summary>Two steps share a move, and this many moves are in every packet, so that lost ones don't matter.</summary>
        public const int StepsPerMove = 2, MovesSent = 24, MoveSize = 2;
        public const int LogKept = 20, LogSize = 6, Head = 6;
        public static readonly int StateSize = Head + LogKept * LogSize + Race.Size;

        readonly Pad[] moves = new Pad[256];
        readonly int[] moveOf = new int[256];
        readonly List<(int foot, int step)> late = new List<(int, int)>();
        readonly Moment[] log = new Moment[LogKept];
        readonly Brain brain;
        readonly bool online;
        readonly float round; // which race this is, so that nobody mistakes the last one's packets for this one's
        float steer, spare = 4f;
        int logged, heard = -1;

        /// <summary>brain: plays Player 2. online: Player 2 is a Guest.</summary>
        public Host(int seed, Brain brain = null, bool online = false) : base(seed)
        {
            round = seed; this.brain = brain; this.online = online;
            for (int i = 0; i < moveOf.Length; i++) moveOf[i] = -1;
        }

        /// <summary>True if it made a step, which is when the pushes in the pads have been used.</summary>
        public bool Run(float dt, Pad one, Pad two)
        {
            bool stepped = false;
            for (Leftover += dt; Leftover >= Rules.Dt; Leftover -= Rules.Dt)
            {
                Remember();
                if (stepped) { one.Left = one.Right = two.Left = two.Right = false; }
                if (online)
                {
                    two = Move(Race.Tick + 1);
                    foreach (var (foot, step) in late) Race.Push(1, foot, (Race.Tick - step) * Rules.Dt);
                }
                var early = late.Count > 0 ? Race.Events.ToArray() : null; // Step clears what the late ones said
                late.Clear();
                Race.Step(one, brain != null ? brain.Think(Race) : two);
                stepped = true;
                if (early != null) foreach (var e in early) Tell(e);
                foreach (var e in Race.Events) Tell(e);
                Race.Events.Clear();
            }
            return stepped;
        }

        void Tell(Moment e)
        {
            Happened.Add(e);
            if (online) log[logged++ % LogKept] = e;
        }

        Pad Move(int step)
        {
            int move = step / StepsPerMove;
            if (moveOf[move & 255] != move) return new Pad { Steer = steer };
            var pad = moves[move & 255];
            steer = pad.Steer;
            if (step % StepsPerMove != 0) pad.Left = pad.Right = false; // it pushes once
            return pad;
        }

        /// <summary>A packet from the Guest.</summary>
        public void Receive(float[] d)
        {
            if (d.Length != Guest.MovesSize || d[1] != round) return;
            int newest = (int)d[0];
            for (int i = MovesSent - 1; i >= 0; i--)
            {
                int move = newest - i, at = 2 + i * MoveSize, flags = (int)d[at + 1];
                if (move < 0 || moveOf[move & 255] >= move) continue;
                moveOf[move & 255] = move;
                var pad = moves[move & 255] = new Pad { Steer = d[at], Left = (flags & 1) != 0, Right = (flags & 2) != 0 };
                // Its step has gone by already. The push still counts for when it was made.
                if (move * StepsPerMove > Race.Tick) continue;
                if (pad.Left) late.Add((0, move * StepsPerMove));
                if (pad.Right) late.Add((1, move * StepsPerMove));
            }
            heard = Mathf.Max(heard, newest);
            // How many steps early it was, or rather how early the later ones of the last while were.
            spare = Mathf.Min(spare + 0.15f, newest * StepsPerMove - Race.Tick);
        }

        /// <summary>All a Guest needs. running: the race is on. soon: or will be in a moment.</summary>
        public float[] Write(float[] d, bool running, bool soon = false)
        {
            if (d == null || d.Length != StateSize) d = new float[StateSize];
            var t = new Tape(d).Start(true);
            float on = running ? 1f : soon ? 0.25f : 0f, id = round;
            t.Do(ref on); t.Do(ref spare); t.Do(ref logged); t.Do(ref id); t.Do(ref heard);
            t.At = Head;
            for (int i = 0; i < LogKept; i++) Guest.Log(t, ref log[i]);
            Race.Sync(t);
            return d;
        }
    }

    /// <summary>
    /// The online joiner's side. It runs the same race a little ahead of the host, by just enough that its pushes get there in time
    /// for the step they were made in. Every packet from the host replaces its race, which is then run ahead again with the moves
    /// the host hasn't seen; whatever turns out different is slid into place.
    ///
    /// A spectator has a Guest too, with no moves of its own: it doesn't run ahead, and hears of Player 2's pushes from the host.
    /// </summary>
    public sealed class Guest : Runner
    {
        public const int MovesSize = 2 + Host.MovesSent * Host.MoveSize;
        const int MostAhead = 84, RoundAt = 3;

        readonly Pad[] mine = new Pad[256];
        readonly Vector2[] off = new Vector2[2];
        float[] news;
        bool fresh, running;
        /// <summary>The race is on.</summary>
        public bool Running => running;
        float spare = 3f, round;
        int heard = -1, ahead;

        readonly bool watch;
        /// <summary>seed: which race it is, if that's known already. The host's packets say so: see RoundOf.</summary>
        public Guest(bool watch = false, int seed = 1) : base(seed) { this.watch = watch; }

        /// <summary>The number of the race a packet is about, or 0 if it isn't a host's.</summary>
        public static int RoundOf(float[] d) => d != null && d.Length == Host.StateSize ? (int)d[RoundAt] : 0;

        /// <summary>The host has said something at all.</summary>
        public bool Ready { get; private set; }
        /// <summary>The race is on, or about to be.</summary>
        public bool Soon { get; private set; }

        public override Vector2 At(int i) => base.At(i) + off[i];

        /// <summary>What the host's word is needed for. Its own pushes and slips the Guest sees in its own race, without the wait.</summary>
        public static bool WaitsFor(Moment e) => e.Who == 0 || e.Kind == Happening.Finish || e.Kind == Happening.Bump;

        internal static void Log(Tape t, ref Moment e) { t.Do(ref e.Kind); t.Do(ref e.Who); t.Do(ref e.What); t.Do(ref e.At); t.Do(ref e.Foot); }

        /// <summary>The host has begun another race: this Guest won't do for it.</summary>
        public bool IsForAnother(float[] d) => d.Length == Host.StateSize && round != 0f && d[RoundAt] != round;

        public void Receive(float[] d)
        {
            if (d.Length != Host.StateSize || IsForAnother(d)) return;
            if (news == null) news = new float[d.Length];
            System.Array.Copy(d, news, d.Length);
            fresh = true;
        }

        /// <summary>What to send the host.</summary>
        public float[] Write(float[] d)
        {
            if (d == null) d = new float[MovesSize];
            int newest = Race.Tick / Host.StepsPerMove;
            d[0] = newest; d[1] = round;
            for (int i = 0; i < Host.MovesSent; i++)
            {
                var p = newest - i < 0 ? default : mine[newest - i & 255];
                int at = 2 + i * Host.MoveSize;
                d[at] = p.Steer; d[at + 1] = (p.Left ? 1 : 0) | (p.Right ? 2 : 0);
            }
            return d;
        }

        /// <summary>True once the pushes in the pad have been used.</summary>
        public bool Run(float dt, Pad now)
        {
            if (fresh) Take();
            float ease = Mathf.Exp(-9f * dt);
            for (int i = 0; i < 2; i++) off[i] *= ease;
            if (!running) { Leftover = 0f; return false; }
            // A touch faster or slower than real time, until its moves arrive just early enough.
            Leftover += dt * (1f + Mathf.Clamp((3f - spare) * 0.012f, -0.08f, 0.08f));
            bool used = false;
            for (; Leftover >= Rules.Dt; Leftover -= Rules.Dt)
            {
                if (ahead >= MostAhead) { Leftover = 0f; break; } // the host has gone quiet
                Remember();
                used |= Step(used ? new Pad { Steer = now.Steer } : now);
                if (!watch) foreach (var e in Race.Events) if (!WaitsFor(e)) Happened.Add(e);
            }
            return used;
        }

        /// <summary>now: what the player does, or null to go over an old step again. True if it was the first step of a move, which takes it in.</summary>
        bool Step(Pad? now)
        {
            int step = Race.Tick + 1, move = step / Host.StepsPerMove & 255;
            bool first = step % Host.StepsPerMove == 0;
            if (now.HasValue && first) mine[move] = now.Value;
            var pad = mine[move];
            if (!first) pad.Left = pad.Right = false;
            if (watch) pad = new Pad { Steer = Race.S[1].Steer };
            Race.Step(new Pad { Steer = Race.S[0].Steer }, pad);
            ahead++;
            return first;
        }

        void Take()
        {
            fresh = false;
            var t = new Tape(news).Start(false);
            float on = 0f;
            int logged = 0, seen = 0;
            t.Do(ref on); t.Do(ref spare); t.Do(ref logged); t.Do(ref round); t.Do(ref seen);
            if (heard < 0) heard = logged; // joined just now: that's all old
            for (int i = Mathf.Max(heard, logged - Host.LogKept); i < logged; i++)
            {
                Moment e = default;
                t.At = Host.Head + i % Host.LogKept * Host.LogSize;
                Log(t, ref e);
                if (watch || WaitsFor(e)) Happened.Add(e);
            }
            heard = logged;

            bool was = running, first = !Ready;
            int until = Race.Tick;
            Vector2 a = At(0), b = At(1);
            t.At = Host.Head + Host.LogKept * Host.LogSize;
            Race.Sync(t);
            running = on > 0.5f; Soon = on > 0.1f; Ready = true; ahead = 0;
            int gap = until - Race.Tick;
            if (watch) spare = 3f + Mathf.Clamp(gap - 2, -6, 6); // just enough for packets that come a little late
            if (!running) until = Race.Tick;
            else if (!was || gap > (watch ? 14 : MostAhead) || gap < 0)
            {
                if (!was) System.Array.Clear(mine, 0, mine.Length);
                until = Race.Tick + (watch ? 0 : 12); if (!watch) spare = 3f;
            }
            Remember();
            // Pushes that were still on their way when the host sent this. It will count them for when they were made: so must we.
            if (running && was && !watch)
                for (int m = Mathf.Max(seen + 1, Race.Tick / Host.StepsPerMove - Host.MovesSent); m * Host.StepsPerMove <= Race.Tick; m++)
                {
                    if (m < 0) continue;
                    var p = mine[m & 255];
                    float ago = (Race.Tick - m * Host.StepsPerMove) * Rules.Dt;
                    if (p.Left) Race.Push(1, 0, ago);
                    if (p.Right) Race.Push(1, 1, ago);
                }
            while (Race.Tick < until) { Remember(); Step(null); }
            off[0] = first ? Vector2.zero : Off(a - base.At(0));
            off[1] = first ? Vector2.zero : Off(b - base.At(1));
        }

        /// <summary>Too far to slide: jump.</summary>
        static Vector2 Off(Vector2 v) => v.sqrMagnitude > 9f ? Vector2.zero : v;
    }
}
