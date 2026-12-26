using Gods.Sim;
using UnityEngine;

namespace Gods
{
    /// <summary>
    /// One player's hands. Where they look is kept here and never waits for the next step of the game. Presses wait until that
    /// step takes them.
    /// </summary>
    public sealed class Hands
    {
        Vector2 spin;
        int held, pressed;

        /// <summary>They belong to somebody at this machine.</summary>
        public bool Own;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        /// <summary>How often they pushed each button, all in all: that is what is sent, so that none gets lost.</summary>
        readonly int[] clicks = new int[3];

        public void Reset(float yaw, float pitch) { Yaw = yaw; Pitch = pitch; spin = Vector2.zero; held = pressed = 0; }

        /// <summary>Once every picture. slow: below 1 while they look at something far away.</summary>
        public void Read(FpsInput f, float slow)
        {
            Yaw = Mathf.Clamp(Yaw + f.Look.x * slow, -Rules.Widest, Rules.Widest);
            Pitch = Mathf.Clamp(Pitch + f.Look.y * slow, -Rules.Down, Rules.Up);
            spin = f.Move;
            int was = held;
            held = new Gesture { Use = f.Fire, Cool = f.Aim, Say = f.JumpHeld }.Buttons;
            pressed |= held;
            for (int i = 0; i < 3; i++) if ((held & ~was & 1 << i) != 0) clicks[i]++;
        }

        // What the joiner sends: which round it is for, where they look, how they spin it, what they hold, and those counts.
        public const int Size = 9;
        readonly int[] heard = { -1, -1, -1 };

        public void Write(float[] d, int round)
        {
            d[0] = round; d[1] = Yaw; d[2] = Pitch; d[3] = spin.x; d[4] = spin.y; d[5] = held;
            for (int i = 0; i < 3; i++) d[6 + i] = clicks[i];
        }

        /// <summary>The host's side of that.</summary>
        public void Hear(float[] d)
        {
            if (float.IsNaN(d[1] + d[2] + d[3] + d[4])) return;
            Yaw = Mathf.Clamp(d[1], -Rules.Widest, Rules.Widest);
            Pitch = Mathf.Clamp(d[2], -Rules.Down, Rules.Up);
            spin = Vector2.ClampMagnitude(new Vector2(d[3], d[4]), 1f);
            held = (int)d[5] & 7;
            pressed |= held;
            for (int i = 0; i < 3; i++)
            {
                int n = (int)d[6 + i];
                if (heard[i] >= 0 && n > heard[i]) pressed |= 1 << i;
                heard[i] = n;
            }
        }

        /// <summary>For one step of the game.</summary>
        public Gesture Take()
        {
            var g = Gesture.From(spin, Yaw, Pitch, held | pressed);
            pressed = 0;
            return g;
        }
    }
}
