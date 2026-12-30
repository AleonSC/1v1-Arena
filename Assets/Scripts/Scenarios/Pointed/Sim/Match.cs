using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Pointed.Sim
{
    /// <summary>What a player does in one step: either of the two who hides, or of the one who seeks.</summary>
    public struct Stick
    {
        /// <summary>From the one who seeks.</summary>
        public bool Seeks;
        /// <summary>The seeker clicks, on whom (see Match.Hider and Match.Nobody), and where the hand is in the hall.</summary>
        public bool Click;
        public int Who;
        public Vector2 Hand;
        /// <summary>The hider: x to the right, y forwards.</summary>
        public Vector2 Move;
        /// <summary>Degrees: to the right, and up.</summary>
        public float Yaw, Pitch;
        public bool Copy, Wear, Run;

        public const float Highest = 70f, Reach = 60f;
        /// <summary>These count even if they were only pressed for a moment.</summary>
        public const long Taps = 2 | 4;

        void Go(ref Press p)
        {
            p.Do(ref Seeks);
            if (Seeks)
            {
                bool none = false;
                p.Do(ref Click); p.Do(ref none); p.Do(ref Who, 12);
                p.Do(ref Hand.x, -Reach, Reach, 14); p.Do(ref Hand.y, -Reach, Reach, 14);
            }
            else { p.Do(ref Copy); p.Do(ref Wear); p.Do(ref Run); p.Do(ref Move, 6); p.Turn(ref Yaw, 14); p.Do(ref Pitch, -Highest, Highest, 13); }
        }

        public long Pack() { var p = Press.Packing(); var s = this; s.Go(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Go(ref p); return s; }
    }

    public enum Ev
    {
        /// <summary>The pointer comes down at somebody. N: whom.</summary>
        Stab,
        /// <summary>It was the wrong one.</summary>
        Miss,
        /// <summary>It is a pointer again.</summary>
        Ready,
        /// <summary>The hider has ticket N, and where the seeker is told it was.</summary>
        Ticket,
        /// <summary>Has copied visitor N, puts that look on, loses it, and can put it on again.</summary>
        Copy, Wear, Off, Again,
        /// <summary>Wanted to wear something, but can't.</summary>
        No,
        /// <summary>Seconds left, near the end.</summary>
        Hurry,
        /// <summary>N: how, see End.</summary>
        Over,
    }

    public enum End { None, Found, Away, Time }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector2 At;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 4 | N << 5;
            t.Do(ref what);
            Kind = (Ev)Mathf.Clamp(what & 15, 0, (int)Ev.Over); Who = what >> 4 & 1; N = what >> 5 & 4095;
            t.Open(); t.Rare(ref At); t.Close();
        }
    }

    /// <summary>
    /// Find the person, in steps of a sixtieth of a second. One hides in the crowd and is after tickets, the other has a mouse pointer.
    /// Nothing here knows about the screen. The same two sticks always give the same game.
    /// </summary>
    public sealed class Match : ITold<Event>
    {
        /// <summary>In place of the number of a visitor.</summary>
        public const int Hider = 4094, Nobody = 4095;

        public readonly Crowd Crowd;
        /// <summary>Which player seeks, and which one hides.</summary>
        public readonly int Seeks, Hides;

        public const int Kept = 20;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();

        int tick;
        public int Tick => tick;
        public float Time => tick * Rules.Frame;
        public float Left = Rules.Seconds;
        public End End;
        /// <summary>This isn't the host's game, so it doesn't decide when it is over.</summary>
        public bool Led;

        // ---- The hider
        public Vector2 At;
        public float Yaw, Pitch;
        /// <summary>How fast they go, and how far they have gone.</summary>
        public float Speed, Walked;
        /// <summary>Which tickets they have, and how long they have stood by the next one.</summary>
        public readonly bool[] Gone = new bool[Rules.Tickets];
        public int Got;
        public float Work;
        /// <summary>Whose look they have copied, for how much longer they wear it, and until they can put it on again.</summary>
        public int Copied = Nobody;
        public float Wear, Wait;

        // ---- The seeker
        /// <summary>Where the pointer is.</summary>
        public Vector2 Pointer;
        /// <summary>Until it is down, and at whom; and how much longer it is an hourglass.</summary>
        public float Stab, Glass;
        public int Target = Nobody;
        /// <summary>Where that visitor was when they were clicked on.</summary>
        public Vector2 Spot;
        /// <summary>Roughly where the last ticket was, and for how much longer they are told.</summary>
        public Vector2 Hint;
        public float Hinted;

        /// <summary>What their hands did in the last step, by player.</summary>
        public readonly Stick[] Held = new Stick[2];
        readonly Dice dice;

        public bool Over => End != End.None;
        public int Winner => End == End.None ? -1 : End == End.Away ? Hides : Seeks;
        /// <summary>What the hider looks like now.</summary>
        public Look Looks => Wear > 0f && Copied < Crowd.All.Count ? Crowd.All[Copied].Look : Crowd.Wanted;

        /// <param name="seed">What the crowd is thrown from.</param>
        public Match(int seed, int seeks)
        {
            Crowd = Crowd.Of(seed);
            Seeks = seeks & 1; Hides = 1 - Seeks;
            dice = new Dice(seed + 1);
            At = Crowd.Start;
            Yaw = Mathf.Repeat(Mathf.Atan2(-At.x, -At.y) * Mathf.Rad2Deg + 180f, 360f) - 180f; // towards the middle
            Pointer = -At * 0.5f;
            Held[Seeks] = Stick.Unpack(new Stick { Seeks = true, Who = Nobody, Hand = Pointer }.Pack());
            Held[Hides] = Stick.Unpack(new Stick { Yaw = Yaw }.Pack());
        }

        public void Sync(Tape t)
        {
            t.Do(ref tick); t.Do(ref Left);
            int bits = (int)End | Got << 2;
            t.Do(ref bits); End = (End)(bits & 3); Got = bits >> 2 & 31;
            t.Do(ref At); t.Do(ref Yaw); t.Do(ref Pitch); t.Do(ref Speed); t.Do(ref Walked); t.Do(Gone);
            t.Do(ref Copied); t.Do(ref Target); t.Do(ref Pointer);
            Copied = Mathf.Clamp(Copied, 0, Nobody); Target = Mathf.Clamp(Target, 0, Nobody);
            t.Open();
            t.Rare(ref Work); t.Rare(ref Wear); t.Rare(ref Wait); t.Rare(ref Stab); t.Rare(ref Glass); t.Rare(ref Hint); t.Rare(ref Hinted); t.Rare(ref Spot);
            t.Close();
            for (int i = 0; i < 2; i++)
            {
                // As they were pressed: two numbers
                long all = Held[i].Pack();
                int low = (int)(all & 0xFFFFFF), high = (int)(all >> 24);
                t.Do(ref low); t.Do(ref high);
                if (!t.Writing) Held[i] = Stick.Unpack((long)low | (long)high << 24);
            }
            dice.Sync(t);
            Moments.Sync(t);
        }

        void Tell(Ev kind, int who, int n = 0, Vector2 at = default)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at };
            Events.Add(e);
            Moments.Add(e);
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            tick++;
            const float dt = Rules.Frame;
            Stick hide = Hides == 0 ? a : b, seek = Seeks == 0 ? a : b;
            // Whoever has nothing to say yet is as they were
            if (hide.Seeks) hide = Held[Hides];
            if (!seek.Seeks) seek = Held[Seeks];
            if (Over)
            {
                Speed = 0f;
                Held[Hides] = hide; Held[Seeks] = seek;
                return;
            }
            float was = Left;
            Left = Mathf.Max(0f, Left - dt);
            if (Left > 0f && Left < 10f && Mathf.CeilToInt(Left) != Mathf.CeilToInt(was)) Tell(Ev.Hurry, 0, Mathf.CeilToInt(Left));
            Hide(hide, dt);
            Seek(seek, dt);
            Held[Hides] = hide; Held[Seeks] = seek;
            if (!Over && Left <= 0f) Finish(End.Time);
        }

        void Finish(End how)
        {
            if (Led || Over) return;
            End = how;
            Tell(Ev.Over, Winner, (int)how, At);
        }

        // ---------------------------------------------------------------- the hider

        void Hide(Stick s, float dt)
        {
            Stick was = Held[Hides];
            Yaw = s.Yaw; Pitch = s.Pitch;
            Vector2 move = Vector2.ClampMagnitude(s.Move, 1f), from = At;
            float sin = Mathf.Sin(Yaw * Mathf.Deg2Rad), cos = Mathf.Cos(Yaw * Mathf.Deg2Rad), fast = s.Run ? Rules.Run : Rules.Walk;
            At += new Vector2(move.x * cos + move.y * sin, move.y * cos - move.x * sin) * (fast * dt);
            At = Hall.Out(Hall.Out(At, Rules.Wide), Rules.Wide);
            if (At.sqrMagnitude > Rules.Edge * Rules.Edge) At = At.normalized * Rules.Edge;
            float gone = (At - from).magnitude;
            Speed += (gone / dt - Speed) * 0.25f;
            if (Speed < 0.01f) Speed = 0f;
            Walked += gone;

            if (s.Copy && !was.Copy)
            {
                int who = Wear > 0f ? Nobody : Nearest();
                if (who != Nobody) { Copied = who; Tell(Ev.Copy, Hides, who); }
            }
            if (s.Wear && !was.Wear)
            {
                if (Copied != Nobody && Wear <= 0f && Wait <= 0f) { Wear = Rules.WearTime; Tell(Ev.Wear, Hides, Copied); }
                else if (Wear <= 0f) Tell(Ev.No, Hides);
            }
            else if (Wear > 0f && (Wear -= dt) <= 0f) { Wear = 0f; Wait = Rules.WearWait; Tell(Ev.Off, Hides); }
            else if (Wait > 0f && (Wait -= dt) <= 0f) { Wait = 0f; Tell(Ev.Again, Hides); }

            Hinted = Mathf.Max(0f, Hinted - dt);
            int near = Beside();
            if (near < 0) { Work = 0f; return; }
            if ((Work += dt) < Rules.TicketTime) return;
            Work = 0f; Gone[near] = true; Got++;
            // Roughly there: they are somewhere in the ring
            float a = (float)dice.NextDouble() * 2f * Mathf.PI, d = Mathf.Sqrt((float)dice.NextDouble()) * Rules.HintWide * 0.8f;
            Hint = Crowd.Tickets[near] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
            Hinted = Rules.HintTime;
            Tell(Ev.Ticket, Hides, near, Hint);
            if (Got >= Rules.Needed) Finish(End.Away);
        }

        /// <summary>Which ticket they stand by, or -1.</summary>
        public int Beside()
        {
            for (int i = 0; i < Gone.Length; i++) if (!Gone[i] && (Crowd.Tickets[i] - At).sqrMagnitude < Rules.TicketReach * Rules.TicketReach) return i;
            return -1;
        }

        /// <summary>Where a visitor is, once they have made room for the pointer. On the screen they take a moment to get there: see PointView.cs.</summary>
        public Vector2 Where(int who)
        {
            var v = Crowd.All[who];
            var at = v.At(Time);
            if (Glass > 0f || v.Shy <= 0f) return at;
            var way = at - Pointer;
            float far = way.magnitude;
            return far >= v.Shy || far < 0.01f ? at : Hall.Out(Pointer + way * (v.Shy / far), Rules.Wide);
        }

        /// <summary>Whom they would copy now, or Nobody: the nearest, best of all right in front.</summary>
        public int Nearest()
        {
            var ahead = new Vector2(Mathf.Sin(Yaw * Mathf.Deg2Rad), Mathf.Cos(Yaw * Mathf.Deg2Rad));
            const float reach = Rules.CopyReach + Rules.CopyAhead, wide = reach + Rules.Shy * 1.2f;
            int best = Nobody;
            float least = Rules.CopyReach;
            for (int i = 0; i < Crowd.All.Count; i++)
            {
                var v = Crowd.All[i];
                if (v.Way == null && (Mathf.Abs(v.X * 0.01f - At.x) > wide || Mathf.Abs(v.Z * 0.01f - At.y) > wide)) continue;
                var way = Where(i) - At;
                float far = way.magnitude;
                if (far > reach) continue;
                far -= far > 0.01f ? Rules.CopyAhead * Vector2.Dot(way / far, ahead) : 0f;
                if (far < least) { least = far; best = i; }
            }
            return best;
        }

        // ---------------------------------------------------------------- the seeker

        void Seek(Stick s, float dt)
        {
            Stick was = Held[Seeks];
            var to = s.Hand;
            if (Glass > 0f) { if ((Glass -= dt) > 0f) return; Glass = 0f; Tell(Ev.Ready, Seeks); }
            if (Stab > 0f)
            {
                to = Target == Hider ? At : Target < Crowd.All.Count ? Spot : Pointer;
                if ((Stab -= dt) <= 0f) { Stab = 0f; Pointer = to; Spot = Vector2.zero; Landed(); return; }
            }
            else if (s.Click && !was.Click && (s.Who == Hider || s.Who < Crowd.All.Count))
            {
                // On their own screen it was the hider. Online that was a moment ago: it has to be about right
                Target = s.Who == Hider && (At - s.Hand).magnitude > Rules.Sure ? Nobody : s.Who;
                Stab = Rules.Stab; Spot = s.Hand;
                Tell(Ev.Stab, Seeks, Target, s.Hand);
            }
            Pointer += (to - Pointer) * (1f - Mathf.Exp(-Rules.Follow * dt));
        }

        void Landed()
        {
            if (Target == Hider) { Finish(End.Found); return; }
            Glass = Rules.Hourglass;
            Tell(Ev.Miss, Seeks, Target, Pointer);
        }
    }
}
