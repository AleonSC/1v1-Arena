using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Rabbit.Sim
{
    /// <summary>What a player presses: which way to fly, no longer than 1. x: to the right, y: up.</summary>
    public struct Stick
    {
        public Vector2 Move;
        /// <summary>Nothing counts that was only pressed for a moment.</summary>
        public const long Taps = 0;

        public long Pack() { var p = Press.Packing(); p.Do(ref Move, 16); return p.All; }
        public static Stick Unpack(long all) { var s = new Stick(); var p = Press.Unpacking(all); p.Do(ref s.Move, 16); return s; }
    }

    /// <summary>One of the two, on the way down.</summary>
    public struct Faller
    {
        public Vector2 At, Speed;
        public int Hearts;
        /// <summary>Seconds that nothing can hurt them yet.</summary>
        public float Safe;
        /// <summary>No hearts left, and the host has said so. Without hearts nobody steers any more.</summary>
        public bool Out;
        public Stick Held;

        public void Sync(Tape t)
        {
            t.Do(ref At); t.Do(ref Speed); t.Do(ref Held.Move);
            t.Open(); t.Rare(ref Safe); t.Rare(ref Out); t.Close();
            t.Do(ref Hearts);
        }
    }

    public enum Happening { Hit, Bump, Out }

    /// <summary>Something that has just happened. Who: whose doing, or whose heart, it is.</summary>
    public struct Moment : IMoment
    {
        public Happening Kind;
        public int Who;
        public Vector2 At;
        /// <summary>Hit: which wall it was. Bump: how fast.</summary>
        public float What;

        public void Sync(Tape t)
        {
            int all = (int)Kind << 1 | Who;
            t.Do(ref all); t.Do(ref At); t.Do(ref What);
            Kind = (Happening)Mathf.Clamp(all >> 1, 0, (int)Happening.Out); Who = all & 1;
        }
    }

    /// <summary>
    /// The whole game: two of them fall side by side, faster and faster, and things come up to meet them. No scene objects, and dice that go
    /// over the line, so the same sticks always lead to the same game: that is what lets the joiner's machine run its own (Online.cs).
    /// </summary>
    public sealed class Tumble : ITold<Moment>
    {
        const float Dt = Rules.Dt;
        /// <summary>That many of the latest events go over the line with the game.</summary>
        public const int Kept = 12;

        public readonly Faller[] P = new Faller[2];
        public readonly Wall[] Walls = new Wall[Rules.Walls];
        public int Count { get; private set; }
        public float Depth { get; private set; }
        public int Tick { get; private set; }
        public float Time => Tick * Dt;
        /// <summary>-1 until somebody has run out of hearts.</summary>
        public int Winner { get; private set; } = -1;
        public bool Over => Winner >= 0;
        /// <summary>Seconds since then.</summary>
        public float Since { get; private set; }
        /// <summary>
        /// On a machine that isn't the host's: who plays there, or 2 if nobody does. What they hit can be foreseen; what the other one hits, and
        /// that somebody is out, is for the host to say. -1: this is the host's.
        /// </summary>
        public int Led = -1;

        public readonly List<Moment> Events = new List<Moment>();
        public Moments<Moment> Moments { get; } = new Moments<Moment>(Kept);

        readonly Dice dice;
        int made;
        float next = Rules.FirstWall;

        /// <param name="depth">For tests: start further down.</param>
        public Tumble(int seed, float depth = 0f)
        {
            dice = new Dice(seed);
            Depth = depth;
            next += depth;
            for (int p = 0; p < 2; p++) P[p] = new Faller { At = new Vector2(p == 0 ? -3f : 3f, p == 0 ? -1f : 1f), Hearts = Rules.Hearts };
            Fill();
        }

        void Say(Happening kind, int who, Vector2 at, float what = 0f)
        {
            var m = new Moment { Kind = kind, Who = who, At = at, What = what };
            Events.Add(m);
            Moments.Add(m);
        }

        void Fill()
        {
            int gone = 0;
            while (gone < Count && Walls[gone].Depth < Depth - Rules.Behind) gone++;
            if (gone > 0)
            {
                for (int i = 0; i < Walls.Length; i++) Walls[i] = i + gone < Count ? Walls[i + gone] : default;
                Count -= gone;
            }
            while (Count < Walls.Length && next < Depth + Rules.Ahead)
            {
                Walls[Count] = Wall.Of(dice, made++, next, Count > 0 ? Walls[Count - 1].Kind : Kind.Heart);
                Count++;
                next += Rules.Next(next);
            }
        }

        /// <summary>Somebody at this depth is in the middle of it.</summary>
        static bool Through(in Wall w, float depth) => Mathf.Abs(w.Depth - depth) <= Rules.Thick * 0.5f + 0.25f;

        public void Step(Stick red, Stick blue)
        {
            Tick++;
            if (Over) Since += Dt;
            Depth += Rules.Falling(Depth) * (Over ? Mathf.Max(0.35f, 1f - Since * 0.5f) : 1f) * Dt;
            Fill();
            P[0].Held = red; P[1].Held = blue;
            for (int i = 0; i < 2; i++) Fly(ref P[i]);
            Bump();
            if (Over) return;

            // Both of them first, then what comes of it: neither is hit before the other
            int struck = 0;
            for (int i = 0; i < 2; i++)
            {
                ref var p = ref P[i];
                if (p.Safe > 0f || p.Hearts <= 0 || Led >= 0 && Led != i) continue;
                for (int n = 0; n < Count; n++)
                {
                    if (!Through(Walls[n], Depth) || Walls[n].Room(p.At, Time) >= Rules.Body) continue;
                    struck |= 1 << i;
                    p.Hearts--;
                    p.Safe = Rules.Safe;
                    Say(Happening.Hit, i, p.At, Walls[n].Number);
                    break;
                }
            }
            for (int i = 0; i < 2; i++)
                if ((struck >> i & 1) != 0)
                    for (int n = 0; n < Count; n++) if (Through(Walls[n], Depth)) Walls[n].Break(i, P[i].At);

            if (struck == 3 && P[0].Hearts <= 0 && P[1].Hearts <= 0) P[0].Hearts = P[1].Hearts = 1; // both at once: once more
            if (Led >= 0) return;
            for (int i = 0; i < 2; i++)
            {
                if (P[i].Hearts > 0) continue;
                P[i].Out = true;
                Winner = 1 - i;
                Say(Happening.Out, i, P[i].At);
            }
        }

        void Fly(ref Faller p)
        {
            p.Safe = Mathf.Max(0f, p.Safe - Dt);
            if (p.Hearts <= 0) { p.Speed *= 1f - 2f * Dt; p.At += p.Speed * Dt; return; }
            p.Speed += (Vector2.ClampMagnitude(p.Held.Move, 1f) * Rules.Speed - p.Speed) * (1f - Mathf.Exp(-Rules.Answer * Dt * Mathf.Clamp01((Time - Rules.Leap) / Rules.Leap)));
            p.At += p.Speed * Dt;
            float r = p.At.magnitude;
            if (r <= Rules.Reach) return;
            var out_ = p.At / r;
            p.At = out_ * Rules.Reach;
            p.Speed -= out_ * Mathf.Max(0f, Vector2.Dot(p.Speed, out_));
        }

        /// <summary>They push each other out of the way: the faster one, the further.</summary>
        void Bump()
        {
            ref var a = ref P[0]; ref var b = ref P[1];
            if (a.Hearts <= 0 || b.Hearts <= 0) return;
            var to = b.At - a.At;
            float l = to.magnitude;
            if (l >= Rules.Apart) return;
            to = l > 0.01f ? to / l : Vector2.right;
            a.At -= to * (Rules.Apart - l) * 0.5f; b.At += to * (Rules.Apart - l) * 0.5f;
            float closing = Vector2.Dot(a.Speed - b.Speed, to);
            if (closing <= 0f) return;
            a.Speed -= to * closing * Rules.Bounce; b.Speed += to * closing * Rules.Bounce;
            if (closing > Rules.BumpFrom) Say(Happening.Bump, Vector2.Dot(a.Speed, a.Speed) < Vector2.Dot(b.Speed, b.Speed) ? 0 : 1, (a.At + b.At) * 0.5f, closing);
        }

        public void Sync(Tape t)
        {
            int tick = Tick, all = Winner + 1 | Count << 2, number = made;
            float depth = Depth, since = Since;
            t.Do(ref tick); t.Do(ref all); t.Do(ref number); t.Do(ref depth); t.Do(ref since); t.Do(ref next);
            Tick = Mathf.Max(0, tick); Winner = Mathf.Min(all & 3, 2) - 1; Count = Mathf.Clamp(all >> 2, 0, Walls.Length); made = number; Depth = depth; Since = since;
            dice.Sync(t);
            for (int i = 0; i < Walls.Length; i++) if (i < Count) Walls[i].Sync(t); else Walls[i] = default;
            for (int i = 0; i < 2; i++) P[i].Sync(t);
            Moments.Sync(t);
        }
    }
}
