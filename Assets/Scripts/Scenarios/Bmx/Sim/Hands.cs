using UnityEngine;

namespace Bmx.Sim
{
    /// <summary>One player's hands. A press waits until the next step of the game takes it, and none of the joiner's
    /// gets lost on the way to the host. The joiner's keep what they did in the last steps, until the host has heard of it.</summary>
    public sealed class Hands
    {
        const int Kinds = 4;
        Vector2 move;
        int held, pressed, last, heardStep;
        readonly int[] counts = new int[Kinds], heard = new int[Kinds];
        /// <summary>So many steps the joiner may be ahead of what the host knows: a quarter of a second.</summary>
        public const int Kept = 15;
        readonly Stick[] taken = new Stick[Kept];
        bool met;

        /// <summary>How many steps they have been asked for.</summary>
        public int Steps { get; private set; }
        /// <summary>Host: the joiner's step that the game has got to.</summary>
        public int Reached { get; private set; }

        public void Reset() { move = Vector2.zero; held = pressed = last = heardStep = Steps = Reached = 0; met = false; }

        static Vector2 Within(Vector2 v) => new Vector2(Mathf.Clamp(v.x, -1f, 1f), Mathf.Clamp(v.y, -1f, 1f));

        /// <summary>Once every picture.</summary>
        public void Read(Vector2 where, int buttons)
        {
            move = Within(where);
            int down = buttons & ~held;
            held = buttons;
            pressed |= down;
            for (int k = 0; k < Kinds; k++) if ((down & (1 << k)) != 0) counts[k]++;
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            // Let go and pressed again between two steps: the game sees one step without it first
            int again = pressed & last & ~held;
            int now = (held | pressed) & ~again;
            pressed = again;
            last = now;
            Reached = heardStep;
            var s = new Stick { Move = move, Buttons = now };
            taken[Steps++ % Kept] = s;
            return s;
        }

        /// <summary>What they did after that step, oldest first. How many steps that is.</summary>
        public int Since(int step, Stick[] to)
        {
            int n = Mathf.Clamp(Steps - step, 0, Mathf.Min(Kept, Steps));
            for (int k = 0; k < n; k++) to[k] = taken[(Steps - n + k) % Kept];
            return n;
        }

        // What the joiner sends: which round it is for, the step, where they push, what they hold, and how often each button went down, all in all
        public const int Size = 5 + Kinds;

        public void Write(float[] d, int round)
        {
            d[0] = round; d[1] = Steps; d[2] = move.x; d[3] = move.y; d[4] = held;
            for (int k = 0; k < Kinds; k++) d[5 + k] = counts[k];
        }

        /// <summary>The host's side of that.</summary>
        public void Hear(float[] d)
        {
            for (int k = 0; k < Size; k++) if (float.IsNaN(d[k]) || float.IsInfinity(d[k])) return;
            if (met && d[1] < heardStep) return; // overtaken on the way
            heardStep = (int)d[1];
            move = Within(new Vector2(d[2], d[3]));
            held = (int)d[4] & Stick.All;
            for (int k = 0; k < Kinds; k++)
            {
                int n = (int)d[5 + k];
                if (met && n > heard[k]) pressed |= 1 << k;
                heard[k] = n;
            }
            met = true;
        }
    }
}
