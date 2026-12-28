using Tin.Sim;
using UnityEngine;

namespace Tin
{
    /// <summary>What one player's hands want. Presses wait until the next step of the game takes them, so that a quick tap always counts.</summary>
    public sealed class Hands
    {
        const int Buttons = 5;
        Vector2 move;
        int held, pressed;
        readonly int[] presses = new int[Buttons], heard = new int[Buttons];
        bool met;

        /// <summary>They belong to somebody at this machine.</summary>
        public bool Own;

        public void Reset() { move = Vector2.zero; held = pressed = 0; }

        /// <summary>Once every picture.</summary>
        public void Read(FpsInput f)
        {
            move = f.Move;
            int was = held;
            held = new Stick { Kick = f.Fire || f.JumpHeld || f.Jump, String = f.Reload, Bump = f.Extra, Thumb = f.Aim, Rewind = f.Crouch }.Buttons;
            pressed |= held & ~was;
            for (int i = 0; i < Buttons; i++) if ((held & ~was & 1 << i) != 0) presses[i]++;
        }

        // What the joiner sends: which round it is for, where they push, what they hold, and how often each button went down, all in all, so that no press gets lost.
        public const int Size = 4 + Buttons;

        public void Write(float[] d, int round)
        {
            d[0] = round; d[1] = move.x; d[2] = move.y; d[3] = held;
            for (int i = 0; i < Buttons; i++) d[4 + i] = presses[i];
        }

        /// <summary>The host's side of that.</summary>
        public void Hear(float[] d)
        {
            for (int i = 1; i < Size; i++) if (float.IsNaN(d[i]) || float.IsInfinity(d[i])) return;
            move = Vector2.ClampMagnitude(new Vector2(d[1], d[2]), 1f);
            held = (int)d[3] & (1 << Buttons) - 1;
            for (int i = 0; i < Buttons; i++)
            {
                int n = (int)d[4 + i];
                if (met && n > heard[i]) pressed |= 1 << i;
                heard[i] = n;
            }
            met = true;
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            var s = Stick.From(move, held | pressed);
            pressed = 0;
            return s;
        }
    }
}
