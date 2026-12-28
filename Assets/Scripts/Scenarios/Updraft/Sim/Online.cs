using System.Collections.Generic;
using UnityEngine;

namespace Fold.Sim
{
    /// <summary>
    /// The online joiner's side. It runs the same Game, and what its own player folds, throws and blows is decided here, not by when
    /// the host hears of it. Every packet from the host still replaces its game, which is then run on, without a sound, to where it was.
    /// </summary>
    public sealed class Follower
    {
        /// <summary>How far it may run ahead of the last packet, in steps, before it waits; and from where on it slows down a little.</summary>
        const int MostAhead = 96, Ahead = 16;
        const int Words = 24;
        /// <summary>For how many steps this player's own plane is believed over the host's, which may not have heard of their last gust yet.</summary>
        const int Doubt = 360;

        public readonly Game Game = new Game(1) { Led = true };
        /// <summary>What happened since the last frame. The view empties it.</summary>
        public readonly List<Moment> Happened = new List<Moment>();
        public bool Ready { get; private set; }
        /// <summary>The round is about to begin or has; and it is being played.</summary>
        public bool Soon { get; private set; }
        public bool Running { get; private set; }

        readonly Tape tape = new Tape();
        float leftover;
        int heard;
        bool fresh;
        float[] news;

        /// <summary>On top of the game itself: whether it is about to begin and whether it is running.</summary>
        public static float[] Write(Game game, Tape tape, bool soon, bool running)
        {
            int stage = running ? 2 : soon ? 1 : 0;
            tape.Start(true);
            tape.Do(ref stage);
            game.Sync(tape);
            if (tape.Data.Length != tape.At) System.Array.Resize(ref tape.Data, tape.At);
            return tape.Data;
        }

        /// <summary>The host has begun another round.</summary>
        public bool IsForAnother(float[] d) => Ready && d.Length > 1 && (int)d[1] != Game.Round;

        public void Receive(float[] d)
        {
            if (d == null || d.Length < 60) return;
            if (news == null || news.Length != d.Length) news = new float[d.Length];
            System.Array.Copy(d, news, d.Length);
            fresh = true;
        }

        /// <summary>What to send the host: which round this is about, and all that this player decides.</summary>
        public float[] Send()
        {
            var s = Game.Seats[1];
            var d = new float[Words];
            d[0] = Game.Round; d[1] = (int)Game.Phase;
            for (int k = 0; k < Design.Knobs; k++) d[2 + k] = s.Design[k];
            d[8] = s.Row; d[9] = s.Done ? 1f : 0f; d[10] = s.Yaw; d[11] = s.Pitch; d[12] = s.Winding ? s.Held : -1f;
            // A throw: when, and with how much power. Where to is in Yaw and Pitch of the throw, so those go instead of the aim.
            if (s.Toss.Done) { d[10] = s.Toss.Yaw; d[11] = s.Toss.Pitch; d[13] = 1f; d[14] = s.Toss.Tick; d[15] = s.Toss.Power; }
            // The last two gusts. No more than that can have gone by unheard.
            for (int k = 0; k < 2; k++)
            {
                var puff = k == 0 ? s.Breath.Before : s.Breath.Last;
                d[16 + 4 * k] = puff.Tick; d[17 + 4 * k] = puff.Way.x; d[18 + 4 * k] = puff.Way.y; d[19 + 4 * k] = puff.Way.z;
            }
            return d;
        }

        /// <summary>The host's side of that. Nothing in it is believed beyond what a player could have done.</summary>
        public static void Hear(float[] d, Game game)
        {
            if (d == null || d.Length != Words || (int)d[0] != game.Round) return;
            foreach (float f in d) if (float.IsNaN(f) || float.IsInfinity(f)) return;
            ref var s = ref game.Seats[1];
            if (game.Phase == Phase.Fold && (int)d[1] == (int)Phase.Fold)
            {
                var was = s;
                for (int k = 0; k < Design.Knobs; k++) s.Design[k] = (int)d[2 + k];
                s.Row = Mathf.Clamp((int)d[8], 0, Design.Knobs - 1);
                s.Done = d[9] > 0.5f;
                Notice(1, was, s, game.Moments, default);
            }
            else if (game.Phase == Phase.Air && (int)d[1] == (int)Phase.Air && !s.Toss.Done)
            {
                float yaw = Mathf.Clamp(d[10], -Rules.AimWide - Rules.Shaky, Rules.AimWide + Rules.Shaky), pitch = Mathf.Clamp(d[11], -Rules.AimDown - Rules.Shaky, Rules.AimUp + Rules.Shaky);
                if (d[13] > 0.5f)
                {
                    // It flies from the moment they let go, not from when it was heard here.
                    s.Toss = new Toss { Done = true, Tick = Mathf.Clamp((int)d[14], game.Tick - 240, game.Tick + 120), Yaw = yaw, Pitch = pitch, Power = Mathf.Clamp01(d[15]) };
                    s.Winding = false;
                    return;
                }
                bool wound = s.Winding;
                s.Yaw = yaw; s.Pitch = pitch;
                s.Winding = d[12] >= 0f; s.Held = Mathf.Max(0f, d[12]);
                if (s.Winding && !wound) game.Moments.Add(new Moment { Kind = Happening.Winding, Who = 1, At = game.Planes[1].Body.At });
            }
            else if (game.Phase == Phase.Air && (int)d[1] == (int)Phase.Air) Blown(d, game);
        }

        /// <summary>Gusts that are new here. Which ones are known goes by when they began.</summary>
        static void Blown(float[] d, Game game)
        {
            for (int k = 0; k < 2; k++)
            {
                float tick = d[16 + 4 * k];
                if (tick <= game.Seats[1].Breath.Last.Tick || tick > 1e6f) continue;
                var was = game.Planes[1];
                var puff = new Puff { Tick = (int)tick, Way = Vector3.ClampMagnitude(new Vector3(d[17 + 4 * k], d[18 + 4 * k], d[19 + 4 * k]), 1f) };
                if (!game.Heard(puff)) continue;
                game.Moments.Add(new Moment { Kind = Happening.Blown, Who = 1, At = game.Planes[1].Body.At, What = game.Seats[1].Breath.Blown });
                Went(1, was, game.Planes[1], game.Moments);
            }
        }

        /// <summary>One frame. pad: what the joiner's player wants. Presses count once.</summary>
        public void Run(float dt, ref Pad pad)
        {
            if (fresh) Take();
            if (!Running) { leftover = 0f; return; }
            int ahead = Game.Tick - heard;
            leftover += dt * (ahead > Ahead ? 0.94f : ahead < 2 ? 1.04f : 1f);
            for (; leftover >= Rules.Dt; leftover -= Rules.Dt)
            {
                if (Game.Tick - heard >= MostAhead) { leftover = 0f; break; } // the host has gone quiet
                Game.Step(default, pad);
                Hold(ref pad);
                Hear();
            }
        }

        /// <summary>A press is for one step; what is held stays held.</summary>
        public static void Hold(ref Pad pad) { pad.Row = pad.Change = pad.Point = pad.Set = 0; pad.Act = false; pad.Blow = Vector2.zero; }

        void Hear() { Happened.AddRange(Game.Moments); Game.Moments.Clear(); }

        void Take()
        {
            fresh = false;
            int stage = 0;
            tape.Data = news;
            tape.Start(false).Do(ref stage);
            bool on = stage == 2;
            Soon = stage > 0;
            int round = (int)news[1], tick = (int)news[2];
            bool same = Ready && round == Game.Round;
            Seat one = Game.Seats[0], mine = Game.Seats[1];
            Plane a = Game.Planes[0], b = Game.Planes[1];
            var phase = Game.Phase;
            int now = Game.Tick;
            Game.Sync(tape);
            Running = on; Ready = true; heard = tick;
            Game.Moments.Clear();
            if (!same) return;
            // This player's own things: the host only knows what they were a moment ago.
            bool own = Game.Phase == phase && phase < Phase.Tally && !Game.Seats[1].Toss.Done;
            if (own) Game.Seats[1] = mine;
            // Their gusts too. Until the host has heard of the last one, its plane is on another way than theirs really is.
            bool unheard = !own && Game.Phase == phase && phase == Phase.Air && mine.Toss.Done && mine.Breath.Last.Tick > Game.Seats[1].Breath.Last.Tick && now - mine.Breath.Last.Tick < Doubt;
            if (unheard) Game.Seats[1].Breath = mine.Breath;
            if (on)
            {
                Game.Remote = true; // nobody's keys: only the planes and the clock run on
                int until = Mathf.Max(tick, Mathf.Min(now, tick + MostAhead));
                while (Game.Tick < until) Game.Step(default, default);
                Game.Remote = false;
            }
            if (own) Game.Seats[1] = mine;
            if (unheard && Game.Phase == phase) Game.Again(1, b, now);
            Game.Moments.Clear();

            // What the other player did can't be foreseen: it is noticed here. So is anything that went another way than it did here.
            Notice(0, one, Game.Seats[0], Happened, a.Body.At);
            if (Game.Phase != phase) Happened.Add(new Moment { Kind = Happening.Opened, Who = -1, What = (int)Game.Phase });
            if (!mine.Toss.Done && Game.Seats[1].Toss.Done) Happened.Add(new Moment { Kind = Happening.Thrown, Who = 1, At = Game.Hand(1), What = Game.Seats[1].Toss.Power });
            Went(0, a, Game.Planes[0], Happened); Went(1, b, Game.Planes[1], Happened);
        }

        static void Notice(int p, in Seat was, in Seat s, List<Moment> to, Vector3 at)
        {
            void Tell(Happening kind, float what) => to.Add(new Moment { Kind = kind, Who = p, At = at, What = what });
            if (s.Row != was.Row) Tell(Happening.Moved, s.Row);
            if (!s.Design.Same(was.Design)) Tell(Happening.Changed, s.Row);
            if (s.Done != was.Done && !s.Toss.Done && !s.Winding) Tell(s.Done ? Happening.Done : Happening.Undone, 0f);
            if (s.Winding && !was.Winding) Tell(Happening.Winding, 0f);
            if (s.Toss.Done && !was.Toss.Done) Tell(Happening.Thrown, s.Toss.Power);
            if (s.Breath.Blown > was.Breath.Blown) Tell(Happening.Blown, s.Breath.Blown);
        }

        /// <summary>What happened to a plane that is somewhere else than was thought.</summary>
        static void Went(int p, in Plane was, Plane now, List<Moment> to)
        {
            void Tell(Happening kind, float what) => to.Add(new Moment { Kind = kind, Who = p, At = now.Body.At, What = what });
            if (now.Loops > was.Loops) Tell(Happening.Loop, now.Loops);
            if (now.Rolls > was.Rolls) Tell(Happening.Roll, now.Rolls);
            if (now.Shaves > was.Shaves) Tell(Happening.Shave, now.Shaves);
            if (now.Bumps > was.Bumps) Tell(Happening.Bumped, 3f);
            if (now.State >= State.Slide && was.State < State.Slide) Tell(Happening.Landed, 2f);
        }
    }
}
