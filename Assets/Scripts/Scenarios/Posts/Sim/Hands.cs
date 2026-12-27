using UnityEngine;

namespace Posts.Sim
{
    /// <summary>
    /// What one player's hands want. A press waits until the next step of the game takes it. The joiner's keep what they asked for in
    /// the last steps, until the host has heard of it, and none gets lost on the way there.
    /// </summary>
    public sealed class Hands
    {
        const int Punches = 4; // the first four of Stick.Buttons are pressed, the other two held
        /// <summary>So many steps the joiner's own master may be ahead of what the host knows: a quarter of a second.</summary>
        public const int Kept = 15;

        Vector2 move, arms;
        int held, pressed, last, heardStep;
        readonly int[] counts = new int[Punches], heard = new int[Punches];
        readonly Stick[] taken = new Stick[Kept];
        bool met;

        /// <summary>They belong to somebody at this machine.</summary>
        public bool Own;
        /// <summary>How many steps they have been asked for.</summary>
        public int Steps { get; private set; }
        /// <summary>Host: the joiner's step that the game has got to.</summary>
        public int Reached { get; private set; }

        public void Reset() { move = arms = Vector2.zero; held = pressed = last = heardStep = Steps = Reached = 0; met = false; }

        /// <summary>Once every picture.</summary>
        public void Read(Stick s)
        {
            move = s.Move; arms = s.Arms;
            int down = s.Buttons & ~held;
            held = s.Buttons;
            pressed |= down;
            for (int k = 0; k < Punches; k++) if ((down & (1 << k)) != 0) counts[k]++;
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            // Let go and pressed again between two steps: the game sees one step without it first
            int again = pressed & last, now = (held | pressed) & ~again;
            pressed = again;
            last = now;
            Reached = heardStep;
            var s = Stick.From(move, arms, now);
            taken[Steps++ % Kept] = s;
            return s;
        }

        /// <summary>What they asked for after that step, oldest first. How many steps that is.</summary>
        public int Since(int step, Stick[] to)
        {
            int n = Mathf.Clamp(Steps - step, 0, Mathf.Min(Kept, Steps));
            for (int k = 0; k < n; k++) to[k] = taken[(Steps - n + k) % Kept];
            return n;
        }

        // What the joiner sends: which round it is for, the step, where they push with either thumb, what they hold, and how often each punch went down, all in all
        public const int Size = 7 + Punches;

        public void Write(float[] d, int round)
        {
            d[0] = round; d[1] = Steps; d[2] = move.x; d[3] = move.y; d[4] = arms.x; d[5] = arms.y; d[6] = held;
            for (int k = 0; k < Punches; k++) d[7 + k] = counts[k];
        }

        /// <summary>The host's side of that.</summary>
        public void Hear(float[] d)
        {
            for (int k = 0; k < Size; k++) if (float.IsNaN(d[k]) || float.IsInfinity(d[k])) return;
            if (met && d[1] < heardStep) return; // overtaken on the way
            heardStep = (int)d[1];
            move = Vector2.ClampMagnitude(new Vector2(d[2], d[3]), 1f);
            arms = Vector2.ClampMagnitude(new Vector2(d[4], d[5]), 1f);
            int now = (int)d[6] & Stick.All;
            pressed |= now & ~held;
            held = now;
            for (int k = 0; k < Punches; k++)
            {
                int n = (int)d[7 + k];
                if (met && n > heard[k]) pressed |= 1 << k;
                heard[k] = n;
            }
            met = true;
        }
    }
}
