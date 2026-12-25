using System.Collections.Generic;
using UnityEngine;

namespace Hockey.Sim
{
    /// <summary>
    /// Plays a Rink in real time and says where to draw things between two of its steps. The view needs nothing else, and can't tell
    /// a Host (also for two on one machine, or a bot) from a Guest.
    /// </summary>
    public abstract class Runner
    {
        public readonly Rink Rink;
        /// <summary>What happened since the last frame. The view empties it.</summary>
        public readonly List<Moment> Happened = new List<Moment>();
        readonly Vector2[] pucks = new Vector2[Rink.Pucks], mallets = new Vector2[2];
        protected float Leftover;

        protected Runner(int seed) { Rink = new Rink(seed); Remember(); }

        protected void Remember()
        {
            for (int i = 0; i < Rink.Pucks; i++) pucks[i] = Rink.Puck[i].At;
            for (int i = 0; i < 2; i++) mallets[i] = Rink.Mallet[i].At;
        }

        /// <summary>The goals that count so far.</summary>
        public virtual int Score(int player) => Rink.Score[player];
        public virtual Vector2 PuckAt(int i) => Between(pucks[i], Rink.Puck[i].At);
        public virtual Vector2 MalletAt(int i) => Between(mallets[i], Rink.Mallet[i].At);

        Vector2 Between(Vector2 from, Vector2 to) => (to - from).sqrMagnitude > 0.03f ? to : Vector2.Lerp(from, to, Leftover / Rules.Dt);
    }

    /// <summary>
    /// The machine that decides. Online, Player 2's moves arrive marked with the step they belong to (see Guest) and are used in
    /// exactly that one; if one is late, the last one goes on.
    /// </summary>
    public sealed class Host : Runner
    {
        /// <summary>Two steps share a move, and this many moves are in every packet, so that lost ones don't matter.</summary>
        public const int StepsPerMove = 2, MovesSent = 24, MoveSize = 3;
        public const int LogKept = 20, LogSize = 5, Head = 12;
        public static readonly int StateSize = Head + LogKept * LogSize + Rink.Size;

        readonly Pad[] moves = new Pad[256];
        readonly int[] moveOf = new int[256];
        readonly Moment[] log = new Moment[LogKept];
        readonly Brain brain;
        readonly bool online;
        Pad last, one, two;
        int logged;
        float spare = 4f;

        /// <summary>Which round this is, so that nobody mistakes the last one's packets for this one's.</summary>
        float round;

        /// <summary>brain: plays Player 2. online: Player 2 is a Guest.</summary>
        public Host(int seed, Brain brain, bool online) : base(seed)
        {
            round = seed; this.brain = brain; this.online = online;
            for (int i = 0; i < moveOf.Length; i++) moveOf[i] = -1;
        }

        /// <summary>Taps shorter than a step still count: keep Use on until Run has made one.</summary>
        public bool Run(float dt, Pad first, Pad second)
        {
            bool stepped = false;
            for (Leftover += dt; Leftover >= Rules.Dt; Leftover -= Rules.Dt)
            {
                Remember();
                one = first;
                two = brain != null ? brain.Think(Rink) : online ? Move(Rink.Tick + 1) : second;
                Rink.Step(first, two);
                stepped = true;
                foreach (var e in Rink.Events)
                {
                    Happened.Add(e);
                    if (online && (Guest.WaitsFor(e) || Guest.Own(e))) log[logged++ % LogKept] = e;
                }
            }
            return stepped;
        }

        Pad Move(int step)
        {
            int move = step / StepsPerMove;
            if (moveOf[move & 255] == move) last = moves[move & 255];
            return last;
        }

        /// <summary>A packet from the Guest.</summary>
        public void Receive(float[] d)
        {
            if (d.Length != Guest.MovesSize || d[1] != round) return;
            int newest = (int)d[0];
            for (int i = 0; i < MovesSent; i++)
            {
                int move = newest - i, at = 2 + i * MoveSize, flags = (int)d[at + 2];
                if (move < 0) break;
                moveOf[move & 255] = move;
                moves[move & 255] = new Pad { Aim = new Vector2(d[at], d[at + 1]), Direct = (flags & 1) != 0, Use = (flags & 2) != 0 };
            }
            // How many steps early it was, or rather how early the later ones of the last while were.
            spare = Mathf.Min(spare + 0.04f, newest * StepsPerMove - Rink.Tick);
        }

        /// <summary>All a Guest needs. running: the round is being played. soon: or will be in a moment.</summary>
        public float[] Write(float[] d, bool running, bool soon = false)
        {
            if (d == null || d.Length != StateSize) d = new float[StateSize];
            var t = new Tape(d).Start(true);
            float on = running ? 1f : soon ? 0.25f : 0f, use = one.Use ? 1f : 0f, use2 = two.Use ? 1f : 0f;
            t.Do(ref on); t.Do(ref spare); t.Do(ref one.Aim); t.Do(ref one.Direct); t.Do(ref use); t.Do(ref logged); t.Do(ref round);
            t.Do(ref two.Aim); t.Do(ref two.Direct); t.Do(ref use2); // for spectators: the Guest itself knows
            t.At = Head;
            for (int i = 0; i < LogKept; i++) Guest.Log(t, ref log[i]);
            Rink.Sync(t);
            return d;
        }
    }

    /// <summary>
    /// The online joiner's side. It doesn't wait for the host: it runs the same Rink a little ahead, by just enough that its moves
    /// reach the host in time for the step they were made in. So its own mallet and shots answer at once. Every packet from the host
    /// replaces its game, which is then run ahead again with the moves the host hasn't seen; whatever turns out different (nearly
    /// always because the other player did something new) is slid into place rather than jumped to.
    /// Goals and the like count only when the host says so.
    ///
    /// A spectator has a Guest too, with no moves of its own. It doesn't run ahead, and takes Player 2's from the host like Player 1's.
    /// </summary>
    public sealed class Guest : Runner
    {
        const int MostAhead = 60;
        readonly Pad[] mine = new Pad[256];
        readonly Vector2[] puckOff = new Vector2[Rink.Pucks], malletOff = new Vector2[2];
        readonly int[] score = new int[2];
        float[] news;
        Pad rival, watched;
        readonly bool watch;
        int heard = -1;
        bool running;
        float spare = 3f;

        public Guest(bool watch = false) : base(1) { this.watch = watch; }

        /// <summary>The host has said something at all.</summary>
        public bool Ready { get; private set; }
        /// <summary>The round is being played, or about to be.</summary>
        public bool Soon { get; private set; }
        public override int Score(int player) => score[player];
        public override Vector2 PuckAt(int i) => base.PuckAt(i) + puckOff[i];
        public override Vector2 MalletAt(int i) => base.MalletAt(i) + malletOff[i];
        /// <summary>How far ahead of the last packet it is, in steps.</summary>
        public int Ahead { get; private set; }

        /// <summary>What the host's word is needed for. The rest the Guest sees and hears in its own run, without the wait.</summary>
        public static bool WaitsFor(Moment e) => e.Kind switch
        {
            Happening.Rail => false, Happening.Post => false, Happening.Bumper => false, Happening.PortalIn => false, Happening.PortalOut => false,
            Happening.HoleIn => false, Happening.HoleOut => false, Happening.Mill => false,
            Happening.Strike => e.Who == 0, Happening.FireShot => e.Who == 0, Happening.FireStop => e.Who == 0,
            _ => true,
        };

        /// <summary>What Player 2 does and has already seen, but nobody else.</summary>
        internal static bool Own(Moment e) => e.Who == 1 && (e.Kind == Happening.Strike || e.Kind == Happening.FireShot || e.Kind == Happening.FireStop);

        internal static void Log(Tape t, ref Moment e) { t.Do(ref e.Kind); t.Do(ref e.At); t.Do(ref e.Who); t.Do(ref e.What); }

        public void Receive(float[] d)
        {
            if (d.Length != Host.StateSize || IsForAnother(d)) return;
            if (news == null) news = new float[d.Length];
            System.Array.Copy(d, news, d.Length);
            fresh = true;
        }
        bool fresh;

        /// <summary>The host has begun another round: this Guest won't do for it.</summary>
        public bool IsForAnother(float[] d) => d.Length == Host.StateSize && round != 0f && d[RoundAt] != round;
        const int RoundAt = 7;
        float round;
        public const int MovesSize = 2 + Host.MovesSent * Host.MoveSize;

        /// <summary>What to send the host.</summary>
        public float[] Write(float[] d)
        {
            if (d == null) d = new float[MovesSize];
            int newest = Rink.Tick / Host.StepsPerMove;
            d[0] = newest; d[1] = round;
            for (int i = 0; i < Host.MovesSent; i++)
            {
                var p = newest - i < 0 ? default : mine[newest - i & 255];
                int at = 2 + i * Host.MoveSize;
                d[at] = p.Aim.x; d[at + 1] = p.Aim.y; d[at + 2] = (p.Direct ? 1 : 0) | (p.Use ? 2 : 0);
            }
            return d;
        }

        public bool Run(float dt, Pad now)
        {
            if (fresh) Take();
            float ease = Mathf.Exp(-11f * dt);
            for (int i = 0; i < Rink.Pucks; i++) puckOff[i] *= ease;
            for (int i = 0; i < 2; i++) malletOff[i] *= ease;
            if (!running) { Leftover = 0f; return false; }
            // A touch faster or slower than real time, until its moves arrive just early enough.
            Leftover += dt * (1f + Mathf.Clamp((3f - spare) * 0.012f, -0.08f, 0.08f));
            bool stepped = false;
            for (; Leftover >= Rules.Dt; Leftover -= Rules.Dt)
            {
                if (Ahead >= MostAhead) { Leftover = 0f; break; } // the host has gone quiet
                Remember();
                Step(now);
                stepped = true;
                foreach (var e in Rink.Events) if (!WaitsFor(e) && !(watch && Own(e))) Happened.Add(e);
            }
            return stepped;
        }

        void Step(Pad? now)
        {
            int step = Rink.Tick + 1, move = step / Host.StepsPerMove & 255;
            if (now.HasValue && step % Host.StepsPerMove == 0) mine[move] = now.Value;
            Rink.Step(rival, watch ? watched : mine[move]);
            Ahead++;
        }

        void Take()
        {
            fresh = false;
            var t = new Tape(news).Start(false);
            float on = 0f, use = 0f, use2 = 0f;
            int logged = 0;
            t.Do(ref on); t.Do(ref spare); t.Do(ref rival.Aim); t.Do(ref rival.Direct); t.Do(ref use); t.Do(ref logged); t.Do(ref round);
            t.Do(ref watched.Aim); t.Do(ref watched.Direct); t.Do(ref use2);
            rival.Use = use > 0.5f; watched.Use = use2 > 0.5f;
            if (heard < 0) heard = logged; // joined just now: that's all old
            for (int i = Mathf.Max(heard, logged - Host.LogKept); i < logged; i++)
            {
                Moment e = default;
                t.At = Host.Head + i % Host.LogKept * Host.LogSize;
                Log(t, ref e);
                if (watch || !Own(e)) Happened.Add(e);
            }
            heard = logged;

            bool was = running, first = !Ready;
            int until = Rink.Tick;
            var drawn = new Vector2[Rink.Pucks + 2];
            var on0 = new bool[Rink.Pucks];
            for (int i = 0; i < Rink.Pucks; i++) { drawn[i] = PuckAt(i); on0[i] = Rink.Puck[i].On; }
            for (int i = 0; i < 2; i++) drawn[Rink.Pucks + i] = MalletAt(i);

            t.At = Host.Head + Host.LogKept * Host.LogSize;
            Rink.Sync(t);
            score[0] = Rink.Score[0]; score[1] = Rink.Score[1];
            running = on > 0.5f; Soon = on > 0.1f; Ready = true; Ahead = 0;
            int gap = until - Rink.Tick;
            if (watch) spare = 3f + Mathf.Clamp(gap - 2, -6, 6); // just enough for packets that come a little late
            if (!running) until = Rink.Tick;
            else if (!was || gap > (watch ? 14 : MostAhead) || gap < 0) { until = Rink.Tick + (watch ? 0 : 12); if (!watch) spare = 3f; }
            Remember();
            while (Rink.Tick < until) { Remember(); Step(null); }

            for (int i = 0; i < Rink.Pucks; i++) puckOff[i] = on0[i] && Rink.Puck[i].On && !first ? Off(drawn[i] - base.PuckAt(i)) : Vector2.zero;
            for (int i = 0; i < 2; i++) malletOff[i] = first ? Vector2.zero : Off(drawn[Rink.Pucks + i] - base.MalletAt(i));
        }

        /// <summary>Too far to slide: jump.</summary>
        static Vector2 Off(Vector2 v) => v.sqrMagnitude > 0.36f ? Vector2.zero : v;
    }
}
