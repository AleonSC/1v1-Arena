using System.Collections.Generic;
using UnityEngine;

namespace Fair.Sim
{
    /// <summary>
    /// Pop 'Em, in steps of a sixtieth of a second. Two of them at a balloon stall, with guns; in hard mode that's only the start, and
    /// they shoot their way across the whole fair. Nothing here knows about the screen, and the same sticks always give the same game.
    /// Game.Shots.cs has what can be hit, Game.Moves.cs how they get about.
    /// </summary>
    public sealed partial class Game
    {
        public readonly Toon[] P = { new Toon(0), new Toon(1) };
        public readonly List<Event> Events = new List<Event>();

        /// <summary>All of the fair, and not just the balloons.</summary>
        public bool Hard { get; private set; }
        public int Tick { get; private set; }
        public float Time => Tick * Rules.Frame;
        public float Left { get; private set; } = Rules.Seconds;
        public bool Hurry { get; private set; }
        public bool Sudden { get; private set; }
        public bool Over { get; private set; }
        /// <summary>-1: a draw.</summary>
        public int Winner { get; private set; } = -1;
        /// <summary>False for whoever only plays along ahead of the host: they see things move, but nothing counts.</summary>
        public bool Judge = true;

        /// <summary>What is being shot at now, or is next. As many are cleared.</summary>
        public int At { get; private set; }
        public Stop Stop => (Stop)At;
        /// <summary>Seconds since the one before was cleared; and until this one is. Below 0: nobody is there yet.</summary>
        public float Since { get; private set; }
        public float Bell { get; private set; } = -1f;
        public readonly bool[] There = new bool[2];
        /// <summary>How long ago the hammer's pad was hit. Below 0: it hasn't been.</summary>
        public float Struck { get; private set; } = -1f;
        /// <summary>Who hit it. -1: nobody, or both at once.</summary>
        public int First { get; private set; } = -1;

        uint dice;

        public Game(int seed, bool hard)
        {
            dice = (uint)seed * 2654435761u + 1u;
            Hard = hard;
            Left = hard ? Rules.HardSeconds : Rules.Seconds;
            for (int i = 0; i < 2; i++)
            {
                P[i].Pos = new Vector3(i == 0 ? -Track.Side : Track.Side, 0f, Track.Line);
                P[i].Act = hard ? Act.Foot : Act.Booth;
                There[i] = true;
            }
            Bell = hard ? Track.Longest[0] : -1f;
            SetUp();
        }

        float Roll() { dice = dice * 1664525u + 1013904223u; return (dice >> 8) / 16777216f; }
        void Tell(Ev kind, int who, Vector3 at, int n = 0, int what = 0) => Events.Add(new Event { Kind = kind, Who = who, N = n, What = what, At = at });
        public Toon Other(Toon p) => P[1 - p.Who];
        public int Leader => P[0].Score == P[1].Score ? -1 : P[0].Score > P[1].Score ? 0 : 1;

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            const float dt = Rules.Frame;
            Tick++;
            Since += dt;
            Flow(dt);
            Targets(dt);
            for (int i = 0; i < 2; i++)
            {
                var p = P[i];
                var s = i == 0 ? a : b;
                if (Over) s = new Stick { Yaw = p.Yaw, Pitch = p.Pitch };
                Aim(p, s, dt);
                float was = p.Pos.y;
                Move(p, s, dt);
                Trail(p, was, dt);
                Gun(p, s, dt);
                Push(p, s, dt);
                p.Held = s;
            }
            if (Hard) Apart();
        }

        void Aim(Toon p, Stick s, float dt)
        {
            Limits(p, out float side, out float low, out float high);
            p.Yaw = Mathf.Clamp(s.Yaw, -side, side); p.Pitch = Mathf.Clamp(s.Pitch, low, high);
            p.Kick *= 1f - 3.6f * dt;
            if (p.Kick.sqrMagnitude < 0.01f) p.Kick = Vector2.zero;
        }

        /// <summary>How far this one can look now.</summary>
        public static void Limits(Toon p, out float side, out float low, out float high)
        {
            bool booth = p.Act == Act.Booth, hoop = p.Act == Act.Perch;
            side = booth ? Rules.BoothYaw : hoop ? Rules.HoopYaw : Rules.WideYaw;
            low = booth ? Rules.BoothDown : hoop ? -Rules.HoopPitch : Rules.LowPitch; high = booth ? Rules.BoothUp : hoop ? Rules.HoopPitch : Rules.HighPitch;
        }

        // ---------------------------------------------------------------- how the round goes

        void Flow(float dt)
        {
            if (Struck >= 0f) Struck += dt;
            if (Over || !Judge) return;
            Left = Mathf.Max(0f, Left - dt);
            if (!Hard) { Clock(); return; }
            if (Struck > Rules.Ending || Left <= 0f) { Finish(Leader >= 0 ? Leader : First); return; }
            for (int i = 0; i < 2; i++)
            {
                if (There[i] || P[i].Act == Act.Toss) continue;
                if (At == (int)Stop.Hoop ? P[i].Act != Act.Perch : P[i].Pos.z < Track.Arrive[At] || At == (int)Stop.Hammer && !P[i].Grounded) continue;
                There[i] = true;
                bool first = !There[1 - i];
                Tell(Ev.Arrive, i, P[i].Pos, first ? 1 : 0, At);
                Bell = first ? Track.Longest[At] : Mathf.Min(Bell, Track.Both[At]);
            }
            if (At == (int)Stop.Hammer)
            {
                // Nobody hit it in time: it goes off by itself, and nobody gets anything
                if (Bell >= 0f && Struck < 0f && (Bell -= dt) <= 0f) { Struck = dt; Tell(Ev.Ding, 0, Track.Pad); }
                return;
            }
            if (Bell < 0f) return;
            Bell -= dt;
            if (Bell <= 0f || Empty()) Next();
        }

        void Clock()
        {
            if (!Hurry && Left <= Rules.Hurry && !Sudden) { Hurry = true; Tell(Ev.Hurry, 0, Vector3.zero); }
            if (Left > 0f) return;
            if (Leader >= 0 || Sudden) { Finish(Leader); return; }
            // Level: one last balloon, and it won't keep still
            Sudden = true; Hurry = false; Left = Rules.Overtime;
            for (int i = 0; i < Main.Length; i++) Main[i] = default;
            for (int i = 0; i < Ghosts.Length; i++) Ghosts[i].On = false;
            Main[0] = new Target { State = 1, Who = -1 };
            foreach (var p in P) { p.Ammo = Rules.Shots; p.Loading = 0f; }
            Tell(Ev.Sudden, 0, Vector3.zero);
        }

        void Finish(int winner)
        {
            if (Over) return;
            Over = true; Winner = winner;
            Tell(Ev.Over, Mathf.Max(0, winner), Vector3.zero);
        }

        /// <summary>Done here. What stood behind it falls over, and off they go.</summary>
        void Next()
        {
            Tell(Ev.Cleared, 0, Vector3.zero, At);
            int done = At;
            foreach (var p in P)
            {
                // Too late for this one: the crowd lifts them over
                if (!There[p.Who]) Hand(p, Mid(done, p.Who));
                if (p.Act == Act.Perch) { Go(p, Act.Drop); p.Vel = new Vector3(0f, 4.5f, 3.4f); Tell(Ev.Off, p.Who, p.Pos); }
            }
            At++;
            Since = 0f; Bell = -1f;
            There[0] = There[1] = false;
            SetUp();
        }

        /// <summary>Where the crowd puts somebody down.</summary>
        static Vector3 Mid(int stop, int who)
        {
            float x = who == 0 ? -1.2f : 1.2f;
            return stop == (int)Stop.Hoop ? new Vector3(x, 0f, 219f) : new Vector3(x, stop == (int)Stop.Clowns ? 0f : 0f, stop == (int)Stop.Clowns ? 91f : Track.Gate[stop] - 0.8f);
        }

        void Give(Toon p, int points) { if (Judge) p.Score += points; }

        // ---------------------------------------------------------------- online

        const int Header = 14;
        public const int Size = Header + 2 * Toon.Size + Most * Target.Size + Track.Strays * Target.Size + Souls * Ghost.Size;

        public void Save(float[] d, int at)
        {
            d[at] = Tick; d[at + 1] = Left; d[at + 2] = (Hurry ? 1 : 0) | (Sudden ? 2 : 0) | (Over ? 4 : 0) | (Hard ? 8 : 0) | (There[0] ? 16 : 0) | (There[1] ? 32 : 0);
            d[at + 3] = Winner; d[at + 4] = At; d[at + 5] = Since; d[at + 6] = Bell; d[at + 7] = Struck; d[at + 8] = First; d[at + 9] = Wave;
            d[at + 10] = Peek.State + (Peek.Who + 1) * 8 + Peek.N * 32; d[at + 11] = Peek.T; d[at + 12] = seen; d[at + 13] = hidden;
            at += Header;
            foreach (var p in P) { p.Save(d, at); at += Toon.Size; }
            for (int i = 0; i < Most; i++) { Main[i].Save(d, at); at += Target.Size; }
            for (int i = 0; i < Track.Strays; i++) { Strays[i].Save(d, at); at += Target.Size; }
            for (int i = 0; i < Souls; i++) { Ghosts[i].Save(d, at); at += Ghost.Size; }
        }

        public bool Load(float[] d, int at)
        {
            if (d.Length < at + Size) return false;
            for (int i = at; i < at + Size; i++) if (float.IsNaN(d[i]) || float.IsInfinity(d[i])) return false;
            Tick = (int)d[at]; Left = d[at + 1]; int bits = (int)d[at + 2];
            Hurry = (bits & 1) != 0; Sudden = (bits & 2) != 0; Over = (bits & 4) != 0; Hard = (bits & 8) != 0; There[0] = (bits & 16) != 0; There[1] = (bits & 32) != 0;
            Winner = Mathf.Clamp((int)d[at + 3], -1, 1); At = Mathf.Clamp((int)d[at + 4], 0, Track.Stops - 1); Since = d[at + 5]; Bell = d[at + 6]; Struck = d[at + 7]; First = Mathf.Clamp((int)d[at + 8], -1, 1); Wave = (int)d[at + 9];
            Peek.Load(d, at + 10); seen = (int)d[at + 12]; hidden = d[at + 13];
            at += Header;
            foreach (var p in P) { p.Load(d, at); at += Toon.Size; }
            for (int i = 0; i < Most; i++) { Main[i].Load(d, at); at += Target.Size; }
            for (int i = 0; i < Track.Strays; i++) { Strays[i].Load(d, at); at += Target.Size; }
            for (int i = 0; i < Souls; i++) { Ghosts[i].Load(d, at); at += Ghost.Size; }
            return true;
        }
    }
}
