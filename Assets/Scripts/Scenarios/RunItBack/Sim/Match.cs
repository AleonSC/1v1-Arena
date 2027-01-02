using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Tapes.Sim
{
    /// <summary>What a player does in one step.</summary>
    public struct Stick
    {
        /// <summary>Across the yard: x, z. Whoever runs turns their own stick the way they look.</summary>
        public Vector2 Move;
        /// <summary>Degrees: where whoever films points the camera, to the right and up.</summary>
        public float Yaw, Pitch;
        public bool Jump, Slide, Flip, Skip, Stop;
        /// <summary>Which flip: 0 goes by the stick, then front, back and side. For the computer.</summary>
        public int Which;

        public const float Highest = 70f;
        /// <summary>These count even if they were only pressed for a moment.</summary>
        public const long Taps = 1 | 2 | 4 | 8 | 16;

        void Go(ref Press p) { p.Do(ref Jump); p.Do(ref Slide); p.Do(ref Flip); p.Do(ref Skip); p.Do(ref Stop); p.Do(ref Which, 2); p.Do(ref Move, 8); p.Turn(ref Yaw, 12); p.Do(ref Pitch, -Highest, Highest, 11); }
        public long Pack() { var p = Press.Packing(); var s = this; s.Go(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Go(ref p); return s; }
    }

    public enum Phase { Record, Copy, Ruined, Verdict, Over }

    public enum Ev
    {
        /// <summary>3, 2, 1, and at 0 off they go.</summary>
        Beep,
        /// <summary>Who put a move on the tape, and which. N: Kind, and 16 if it was in the picture.</summary>
        Take,
        /// <summary>The same while copying.</summary>
        Made,
        /// <summary>How well a move was copied. N: the number of the move, and its Grade times 32.</summary>
        Graded,
        /// <summary>Gave up on a move.</summary>
        Skip,
        /// <summary>Stopped the tape.</summary>
        Cut,
        /// <summary>Fell.</summary>
        Bail,
        /// <summary>Whose copy it was, and how many percent it's worth.</summary>
        Score,
        /// <summary>Who got a letter, and how many they have.</summary>
        Letter,
        /// <summary>Another phase has begun. N: which, or 8: the computer is on its feet again somewhere else.</summary>
        Next,
        /// <summary>Who has won. N 1: nobody.</summary>
        Over,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 4 | N << 5;
            t.Do(ref what);
            Kind = (Ev)Mathf.Clamp(what & 15, 0, (int)Ev.Over); Who = what >> 4 & 1; N = what >> 5 & 255;
        }
    }

    /// <summary>Whoever moves the computer while it copies: see Brain.</summary>
    public interface IPuppet
    {
        void Start(Match g);
        /// <summary>One step of it: moves the runner, and gives grades. True: it's through.</summary>
        bool Go(Match g);
    }

    /// <summary>
    /// Run It Back, in steps of a sixtieth of a second. Nothing here knows about the screen. The same two sticks always give the same game.
    /// Only one of them runs at a time. The other one has the camera, and keeps up by themselves: they only point it.
    /// </summary>
    public sealed class Match : ITold<Event>
    {
        const float Dt = Rules.Frame;

        public const int Kept = 24;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();

        int tick;
        public int Tick => tick;
        /// <summary>Who records the first tape, and how many have been recorded.</summary>
        public int First, Turn;
        public Phase Phase;
        /// <summary>Seconds in this phase. Below 0 it hasn't begun: 3, 2, 1. End: since the tape stopped.</summary>
        public float T, End;
        public readonly int[] Letters = new int[2];
        /// <summary>What the last copy was worth.</summary>
        public int Score;
        /// <summary>-1: nobody.</summary>
        public int Winner = -1;
        public readonly Runner Runner = new Runner();
        public readonly Reel Reel = new Reel();
        public readonly Copy Copy;
        /// <summary>Where the camera is.</summary>
        public Vector3 Man;
        float round = 1f;
        bool stopping;
        readonly bool[] ready = new bool[2];
        public readonly Stick[] Held = new Stick[2];

        /// <summary>This isn't the host's game, so it doesn't decide when it is over.</summary>
        public bool Led;
        /// <summary>The computer, and which of them it is.</summary>
        public IPuppet Puppet;
        public int Computer = -1;

        public Match(int first = 0) { First = first; Copy = new Copy(Reel); Begin(Phase.Record); }

        public bool Over => Phase == Phase.Over;
        public int Recorder => First ^ Turn & 1;
        /// <summary>Who runs, or has just run.</summary>
        public int Runs => Phase == Phase.Record || Phase == Phase.Ruined ? Recorder : 1 - Recorder;
        public int Films => 1 - Runs;
        /// <summary>0: a new tape, with a ghost on it. 1: worn, only the stickers are left. 2: wrecked, nothing is.</summary>
        public int Wear => Mathf.Min(2, Turn >> 1);
        /// <summary>They are off, and not through yet.</summary>
        public bool Running => T >= 0f && End <= 0f && (Phase == Phase.Record || Phase == Phase.Copy);

        public void Sync(Tape t)
        {
            t.Do(ref tick); t.Do(ref T); t.Do(ref End);
            int what = First | (int)Phase << 1 | Letters[0] << 4 | Letters[1] << 6 | Winner + 1 << 8 | (stopping ? 1 << 10 : 0) | (ready[0] ? 1 << 11 : 0) | (ready[1] ? 1 << 12 : 0) | (round < 0f ? 1 << 13 : 0) | Score << 14, turn = Turn;
            t.Do(ref what); t.Do(ref turn);
            First = what & 1; Phase = (Phase)Mathf.Min(what >> 1 & 7, (int)Phase.Over); Letters[0] = what >> 4 & 3; Letters[1] = what >> 6 & 3; Winner = Mathf.Min(1, (what >> 8 & 3) - 1);
            stopping = (what >> 10 & 1) != 0; ready[0] = (what >> 11 & 1) != 0; ready[1] = (what >> 12 & 1) != 0; round = (what >> 13 & 1) != 0 ? -1f : 1f; Score = what >> 14 & 127; Turn = Mathf.Max(0, turn);
            t.Do(ref Man);
            for (int i = 0; i < 2; i++)
            {
                long all = t.Writing ? Held[i].Pack() : 0;
                int low = (int)(all & 0xFFFFFF), high = (int)(all >> 24);
                t.Do(ref low); t.Do(ref high);
                if (!t.Writing) Held[i] = Stick.Unpack((long)high << 24 | (uint)low);
            }
            Runner.Sync(t);
            Reel.Sync(t);
            Copy.Sync(t);
            Moments.Sync(t);
            // The frame they're in right now, exactly
            if (!t.Writing && Phase == Phase.Record && Reel.Length > 0) Reel.Write(Reel.Length - 1, Runner.Frame);
        }

        void Tell(Ev kind, int who, int n = 0)
        {
            var e = new Event { Kind = kind, Who = who, N = n };
            Events.Add(e);
            Moments.Add(e);
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            tick++;
            Stick was0 = Held[0], was1 = Held[1];
            Held[0] = a; Held[1] = b;
            if (Phase == Phase.Over) { T += Dt; return; }

            float was = T;
            T += Dt;
            if (T < 0f || was < 0f) foreach (float at in Beeps) if (was < at && T >= at) Tell(Ev.Beep, 0, Mathf.RoundToInt(-at / 0.6f));
            int who = Runs;
            Stick now = Held[who], then = who == 0 ? was0 : was1;
            switch (Phase)
            {
                case Phase.Record: if (T >= 0f) Record(who, now, then); break;
                case Phase.Copy: if (T >= 0f) Follow(who, now, then); break;
                default: Card(was0, was1); break;
            }
            if (Phase == Phase.Record || Phase == Phase.Copy) Film();
        }

        static readonly float[] Beeps = { -1.8f, -1.2f, -0.6f, 0f };

        public static Pad Of(in Stick now, in Stick then) => new Pad
        {
            Move = Vector2.ClampMagnitude(now.Move, 1f), Hold = now.Jump, Jump = now.Jump && !then.Jump, Slide = now.Slide && !then.Slide, Flip = now.Flip && !then.Flip,
            Which = now.Which == 0 ? Kind.None : Kind.FrontFlip + (now.Which - 1),
        };

        void Begin(Phase phase)
        {
            Phase = phase; End = 0f; stopping = ready[0] = ready[1] = false;
            T = phase == Phase.Record ? -Rules.Ready : phase == Phase.Copy ? -Rules.Ready - Rules.Rewind : 0f;
            if (phase == Phase.Record || phase == Phase.Copy)
            {
                Runner.Reset(Yard.Start, 0f); Runner.Step = 0;
                Man = Yard.Start + new Vector3(2.6f, 1.6f, -2.9f); round = 1f;
                if (phase == Phase.Record) Reel.Clear();
                Copy.Clear();
                if (phase == Phase.Copy && Runs == Computer) Puppet?.Start(this);
            }
            if (tick > 0) Tell(Ev.Next, Runs, (int)phase);
        }

        void Record(int who, in Stick now, in Stick then)
        {
            if (End > 0f)
            {
                Runner.Go(default);
                if ((End += Dt) > Rules.After) Begin(Reel.Good ? Phase.Copy : Phase.Ruined);
                return;
            }
            Runner.Go(Of(now, then));
            Reel.Add(Runner);
            foreach (var e in Runner.Events)
                for (int i = 0; i < Reel.Count; i++)
                    if (Reel.Moves[i].Kind == e.Kind && Reel.Moves[i].Step == e.Step) { bool seen = Seen(); Reel.Moves[i].Filmed = seen; Tell(Ev.Take, who, (int)e.Kind | (seen ? 16 : 0)); break; }
            if (now.Stop && !then.Stop) stopping = true;
            if (Reel.Bailed) { End = Dt; Tell(Ev.Bail, who); }
            else if ((stopping || Reel.Seconds >= Rules.Tape) && Runner.Mode == Mode.Run || Reel.Length >= Reel.Longest) { End = Dt; Tell(Ev.Cut, who); }
        }

        void Follow(int who, in Stick now, in Stick then)
        {
            Copy.News = 0;
            if (End > 0f)
            {
                if (who != Computer) Runner.Go(default);
                if ((End += Dt) > Rules.After) Judge(who);
                return;
            }
            bool done = false;
            if (who == Computer && Puppet != null) for (int i = Held[1 - who].Jump ? Rules.Faster : 1; i > 0 && !done; i--) done = Puppet.Go(this);
            else
            {
                bool down = Runner.Mode == Mode.Bail;
                Runner.Go(Of(now, then));
                if (Runner.Mode == Mode.Bail && !down) Tell(Ev.Bail, who);
                foreach (var e in Runner.Events) Tell(Ev.Made, who, (int)e.Kind);
                Copy.Go(Runner);
                if (now.Skip && !then.Skip && Copy.Next < Reel.Count) { Copy.Skip(Runner); Tell(Ev.Skip, who); }
                done = Copy.Done;
            }
            for (int i = 0; i < Reel.Count; i++) if ((Copy.News >> i & 1) != 0) Tell(Ev.Graded, who, i | (int)Reel.Moves[i].Grade << 5);
            Copy.News = 0;
            if (done) End = Dt;
        }

        /// <summary>For the puppet.</summary>
        public void Say(Ev kind, int n = 0) => Tell(kind, Runs, n);

        void Judge(int who)
        {
            Score = Copy.Score;
            Begin(Phase.Verdict);
            Tell(Ev.Score, who, Score);
            if (Score < Rules.Pass) { Letters[who]++; Tell(Ev.Letter, who, Letters[who]); }
        }

        /// <summary>The score is up. On it goes once both have seen it.</summary>
        void Card(in Stick was0, in Stick was1)
        {
            if (T > Rules.Card)
            {
                ready[0] |= Held[0].Jump && !was0.Jump || Held[0].Stop && !was0.Stop || Computer == 0;
                ready[1] |= Held[1].Jump && !was1.Jump || Held[1].Stop && !was1.Stop || Computer == 1;
            }
            if (!(ready[0] && ready[1]) && T < Rules.CardLong) return;
            int a = Letters[0], b = Letters[1], done = Turn + 1;
            bool spelled = a >= Rules.Word.Length || b >= Rules.Word.Length, late = done >= Rules.Tapes && done % 2 == 0;
            if (spelled || late && (a != b || done >= Rules.Tapes + 6))
            {
                if (Led) return;
                Winner = a == b ? -1 : a < b ? 0 : 1;
                Phase = Phase.Over; T = 0f;
                Tell(Ev.Over, Mathf.Max(0, Winner), Winner < 0 ? 1 : 0);
                return;
            }
            Turn++;
            Begin(Phase.Record);
        }
        /// <summary>Have they said that it can go on?</summary>
        public bool Ready(int who) => ready[who];

        // ---------------------------------------------------------------- the camera

        void Film()
        {
            var f = Runner.At;
            float dx = Man.x - f.x, dz = Man.z - f.z, d = Mathf.Max(0.01f, Mathf.Sqrt(dx * dx + dz * dz)), pull = 1f - Mathf.Exp(-3.2f * Dt), x = Man.x + (f.x + dx / d * Rules.Away - Man.x) * pull, z = Man.z + (f.z + dz / d * Rules.Away - Man.z) * pull, y = Man.y;
            y += (Mathf.Max(1.55f, f.y * 0.75f + 1.5f) - y) * (1f - Mathf.Exp(-3f * Dt));
            if (Yard.Clear(f + Vector3.up * 1.2f, new Vector3(x, y, z)) < 1f)
            {
                // Something in the way: round it, and up
                float s = 2.4f * Dt * round, c = Mathf.Cos(s), q = Mathf.Sin(s), ex = x - f.x, ez = z - f.z;
                x = f.x + ex * c - ez * q; z = f.z + ex * q + ez * c; y = Mathf.Min(y + Dt * 3f, f.y + 3.4f);
                if (Mathf.Abs(x) > Yard.EndX - 0.4f || Mathf.Abs(z) > Yard.EndZ - 0.4f) round = -round;
            }
            Man = new Vector3(Mathf.Clamp(x, 0.3f - Yard.EndX, Yard.EndX - 0.3f), y, Mathf.Clamp(z, 0.3f - Yard.EndZ, Yard.EndZ - 0.3f));
        }

        /// <summary>Which way the camera would have to look to have them in the middle. Degrees, to the right and up.</summary>
        public static Vector2 Towards(Vector3 man, Vector3 runner)
        {
            var d = runner + Vector3.up - man;
            return new Vector2(Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, Mathf.Sqrt(d.x * d.x + d.z * d.z))) * Mathf.Rad2Deg;
        }

        /// <summary>Where on whoever films' screen somebody is: 0 is the middle, 1 the edge of a picture that is 16 to 9.</summary>
        public static bool Where(Vector3 man, float yaw, float pitch, Vector3 runner, out Vector2 at)
        {
            float a = yaw * Mathf.Deg2Rad, b = pitch * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a), sp = Mathf.Sin(b), cp = Mathf.Cos(b), open = Mathf.Tan(Rules.Wide * 0.5f * Mathf.Deg2Rad);
            var d = runner + Vector3.up * 0.95f - man;
            float flat = d.x * s + d.z * c, right = d.x * c - d.z * s, deep = flat * cp + d.y * sp, up = d.y * cp - flat * sp;
            at = deep < 0.05f ? new Vector2(9f, 9f) : new Vector2(right / (deep * open * 16f / 9f), up / (deep * open));
            return Mathf.Abs(at.x) < Rules.InX && Mathf.Abs(at.y) < Rules.InY;
        }

        /// <summary>Is whoever runs in the picture?</summary>
        public bool Seen() => Where(Man, Held[Films].Yaw, Held[Films].Pitch, Runner.At, out _);
    }
}
