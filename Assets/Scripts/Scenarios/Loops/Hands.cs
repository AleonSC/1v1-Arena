using Loops.Sim;
using UnityEngine;

namespace Loops
{
    /// <summary>
    /// One player's hands. Where they look is kept here and never waits for the next step of the game. Presses wait until that
    /// step takes them.
    /// </summary>
    public sealed class Hands
    {
        const float Lowest = -42f, Highest = 35f;
        Vector2 move;
        int held, pressed;

        /// <summary>They belong to somebody at this machine.</summary>
        public bool Own;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; } = -9f;
        /// <summary>How often they pushed each button, all in all: that is what is sent, so that none gets lost.</summary>
        readonly int[] clicks = new int[2];

        public void Reset() { Yaw = 0f; Pitch = -9f; move = Vector2.zero; held = pressed = 0; }
        /// <summary>Back in their bunk. What they hold, they still hold.</summary>
        public void Wake() { Yaw = 0f; pressed = 0; }

        /// <summary>Once every picture. look: they can turn their heads right now.</summary>
        public void Read(FpsInput f, bool look)
        {
            if (look)
            {
                Yaw = Mathf.Repeat(Yaw + f.Look.x + 180f, 360f) - 180f;
                Pitch = Mathf.Clamp(Pitch + f.Look.y, Lowest, Highest);
            }
            move = f.Move;
            int was = held;
            held = new Stick { Shove = f.Fire, Use = f.Aim || f.JumpHeld }.Buttons;
            pressed |= held;
            for (int i = 0; i < 2; i++) if ((held & ~was & 1 << i) != 0) clicks[i]++;
        }

        // What the joiner sends: which round it is for, where they look and go, what they hold, and those counts.
        public const int Size = 8;
        readonly int[] heard = { -1, -1 };

        public void Write(float[] d, int round)
        {
            d[0] = round; d[1] = Yaw; d[2] = Pitch; d[3] = move.x; d[4] = move.y; d[5] = held;
            for (int i = 0; i < 2; i++) d[6 + i] = clicks[i];
        }

        /// <summary>The host's side of that.</summary>
        public void Hear(float[] d)
        {
            if (float.IsNaN(d[1] + d[2] + d[3] + d[4]) || float.IsInfinity(d[1] + d[2])) return;
            Yaw = Mathf.Repeat(d[1] + 180f, 360f) - 180f;
            Pitch = Mathf.Clamp(d[2], Lowest, Highest);
            move = Vector2.ClampMagnitude(new Vector2(d[3], d[4]), 1f);
            held = (int)d[5] & 3;
            pressed |= held;
            for (int i = 0; i < 2; i++)
            {
                int n = (int)d[6 + i];
                if (heard[i] >= 0 && n > heard[i]) pressed |= 1 << i;
                heard[i] = n;
            }
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            var s = Stick.From(move, Yaw, held | pressed);
            pressed = 0;
            return s;
        }
    }
}
