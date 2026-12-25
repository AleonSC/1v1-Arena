using System.Collections.Generic;
using UnityEngine;

namespace Rip.Sim
{
    /// <summary>
    /// The online joiner's side. It runs the same Arena: once the cords are pulled nobody touches anything, so both machines get
    /// the same fight. Every packet from the host still replaces its game, which is then run on, without a sound, to where it was.
    /// </summary>
    public sealed class Follower
    {
        /// <summary>How far it may run ahead of the last packet, in steps, before it waits; and from where on it slows down a little.</summary>
        const int MostAhead = 72, Ahead = 16;

        public readonly Arena Arena = new Arena(1);
        /// <summary>What happened since the last frame. The view empties it.</summary>
        public readonly List<Moment> Happened = new List<Moment>();
        public bool Ready { get; private set; }
        /// <summary>The round is about to begin or has; and it is being played.</summary>
        public bool Soon { get; private set; }
        public bool Running { get; private set; }
        /// <summary>Where the host's game is, by the last packet.</summary>
        public Phase Told => news == null ? Phase.Pick : (Phase)(int)news[3];

        readonly Tape tape = new Tape();
        float leftover, mine = -1f;
        int heard, row, card, clicks;
        bool fresh;
        float[] news;

        /// <summary>On top of the game itself: whether it is about to begin and whether it is running.</summary>
        public static float[] Write(Arena arena, Tape tape, bool soon, bool running)
        {
            int stage = running ? 2 : soon ? 1 : 0;
            tape.Start(true);
            tape.Do(ref stage);
            arena.Sync(tape);
            if (tape.Data.Length != tape.At) System.Array.Resize(ref tape.Data, tape.At);
            return tape.Data;
        }

        /// <summary>The host has begun another round.</summary>
        public bool IsForAnother(float[] d) => Ready && d.Length > 1 && (int)d[1] != Arena.Round;

        public void Receive(float[] d)
        {
            if (d == null || d.Length < 60) return;
            if (news == null || news.Length != d.Length) news = new float[d.Length];
            System.Array.Copy(d, news, d.Length);
            fresh = true;
        }

        /// <summary>The joiner pulls: judged by the needle on their own screen, not by when the host hears of it.</summary>
        public void Pull()
        {
            if (Arena.Phase != Phase.Pull || Arena.Seats[1].Pulled || Arena.Age < Rules.PullLead) return;
            Arena.Pull(1);
            mine = Mathf.Max(0.001f, Arena.Seats[1].Power);
            Hear();
        }

        /// <summary>The joiner's mouse is on a card (from 1), and maybe they clicked it. Only this machine knows where it drew them.</summary>
        public void Point(int on, bool click)
        {
            if (Arena.Phase != Phase.Pick || on <= 0) return;
            row = Arena.Seats[1].Row; card = on;
            if (click) clicks++;
        }

        /// <summary>What to send the host: which round this is about, what the pull was worth (0: not yet), and the last card they pointed at.</summary>
        public float[] Send() => new[] { Arena.Round, Mathf.Max(0f, mine), row, card, clicks };

        /// <summary>The host's side of that. seen: how many clicks it knows of, and the last spot.</summary>
        public static Pad Hand(float[] d, Arena arena, ref Vector2 seen)
        {
            var pad = new Pad();
            if (d == null || d.Length != 5 || (int)d[0] != arena.Round) return pad;
            pad.Pulled = d[1];
            float spot = d[2] * 10f + d[3];
            if (arena.Phase == Phase.Pick && (int)d[2] == arena.Seats[1].Row && d[3] > 0f)
            {
                if (spot != seen.y) pad.Point = (int)d[3];
                if (d[4] > seen.x) { pad.Point = (int)d[3]; pad.Act = true; }
            }
            seen = new Vector2(d[4], spot);
            return pad;
        }

        public void Run(float dt)
        {
            if (fresh) Take();
            if (!Running) { leftover = 0f; return; }
            int ahead = Arena.Tick - heard;
            leftover += dt * (ahead > Ahead ? 0.94f : ahead < 2 ? 1.04f : 1f);
            for (; leftover >= Rules.Dt; leftover -= Rules.Dt)
            {
                if (Arena.Tick - heard >= MostAhead) { leftover = 0f; break; } // the host has gone quiet
                Step();
            }
        }

        void Step() { Arena.Step(default, default); Hear(); }
        void Hear() { Happened.AddRange(Arena.Moments); Arena.Moments.Clear(); }

        void Take()
        {
            fresh = false;
            int stage = 0;
            tape.Data = news;
            tape.Start(false).Do(ref stage);
            bool on = stage == 2;
            Soon = stage > 0;
            int round = (int)news[1], tick = (int)news[2];
            bool same = Ready && round == Arena.Round;
            // Behind: play what is missing first, so that it is seen and heard.
            if (same && on) for (int i = 0; i < 240 && Arena.Tick < tick; i++) Step();
            int until = same && on ? Mathf.Min(Arena.Tick, tick + MostAhead) : tick;
            Seat one = Arena.Seats[0], two = Arena.Seats[1];
            Top a = Arena.Tops[0], b = Arena.Tops[1];
            var phase = Arena.Phase;
            var end = Arena.End;
            Arena.Sync(tape);
            if (!same) { mine = -1f; card = clicks = 0; }
            Running = on; Ready = true; heard = tick;
            if (Arena.Phase != Phase.Pull) { if (Arena.Phase == Phase.Pick) mine = -1f; }
            else if (mine > 0f && !Arena.Seats[1].Pulled) Arena.Pull(1, mine); // the host doesn't know yet
            Arena.Moments.Clear();
            while (Arena.Tick < until) Arena.Step(default, default);
            Arena.Moments.Clear();
            if (!same) return;

            // What the other player did can't be foreseen: it is noticed here.
            Notice(0, one); Notice(1, two);
            if (phase < Phase.Fly && Arena.Phase >= Phase.Fly) Tell(Happening.Launched, -1, default, 0f);
            Woke(0, a); Woke(1, b);
            if (end != Ending.None || Arena.End == Ending.None) return;
            int lost = 1 - Arena.Winner;
            if (Arena.End != Ending.TimeUp) Tell(Arena.End == Ending.RingOut ? Happening.Out : Happening.Toppled, lost, Arena.Tops[lost].At, 0f);
            Tell(Happening.Won, Arena.Winner, Arena.Tops[Arena.Winner].At, 0f);
        }

        void Tell(Happening kind, int who, Vector2 at, float what) => Happened.Add(new Moment { Kind = kind, Who = who, At = at, What = what });

        void Notice(int p, Seat was)
        {
            var s = Arena.Seats[p];
            if (s.Row > was.Row) Tell(Happening.Locked, p, default, was.Row);
            else if (s.Row == was.Row && s.Card != was.Card) Tell(Happening.Moved, p, default, s.Card);
            if (s.Pulled && !was.Pulled) Tell(Happening.Pulled, p, default, s.Power);
        }

        void Woke(int p, Top was)
        {
            if (Arena.Tops[p].Awake && !was.Awake) Tell(Happening.Woke, p, Arena.Tops[p].At, (int)Arena.Of(p));
        }
    }
}
