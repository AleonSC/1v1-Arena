using Neon.Sim;
using UnityEngine;

namespace Neon
{
    /// <summary>
    /// What one player's hands want. A mouse points wherever it likes. On a pad or on keys the aim stays on the rival by itself, and
    /// looking about moves it off them, for a throw past them or off a wall; left alone for a moment, it goes back.
    /// Presses wait until the next step of the game takes them.
    /// </summary>
    public sealed class Hands
    {
        Vector2 move, off, on;
        float idle;
        int held, pressed;

        /// <summary>They belong to somebody at this machine.</summary>
        public bool Own;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public Vector2 Move => move;
        public int Held => held;
        /// <summary>How often each button went down, all in all: that is what is sent, so that none gets lost.</summary>
        public int Throws { get; private set; }
        public int Dodges { get; private set; }

        public void Reset() { move = off = on = Vector2.zero; Yaw = Pitch = 0f; held = pressed = 0; idle = 9f; }

        /// <summary>Once every picture. rival: how many degrees to the right and up they are; free: the mouse is in charge.</summary>
        public void Read(FpsInput f, Vector2 rival, bool free, bool winding, float dt)
        {
            if (free)
            {
                Yaw = Mathf.Clamp(Yaw + f.Look.x, -Rules.WidestYaw, Rules.WidestYaw);
                Pitch = Mathf.Clamp(Pitch + f.Look.y, Rules.Lowest, Rules.Highest);
            }
            else
            {
                idle = f.Look.sqrMagnitude > 1e-6f ? 0f : idle + dt;
                on = Vector2.Lerp(on, rival, 1f - Mathf.Exp(-dt * 6f));
                off += f.Look;
                if (idle > (winding ? 2.5f : 0.9f)) off = Vector2.MoveTowards(off, Vector2.zero, dt * 110f);
                off = new Vector2(Mathf.Clamp(off.x, -Rules.WidestYaw - on.x, Rules.WidestYaw - on.x), Mathf.Clamp(off.y, Rules.Lowest - on.y, Rules.Highest - on.y));
                Yaw = Mathf.Clamp(on.x + off.x, -Rules.WidestYaw, Rules.WidestYaw); Pitch = Mathf.Clamp(on.y + off.y, Rules.Lowest, Rules.Highest);
            }
            move = f.Move;
            int was = held;
            held = new Stick { Throw = f.Fire, Dodge = f.JumpHeld || f.Aim }.Buttons;
            pressed |= held;
            if ((held & ~was & 1) != 0) Throws++;
            if ((held & ~was & 2) != 0) Dodges++;
        }

        // What the joiner sends: which round it is for, where they aim, where they push, what they hold, and those two counts.
        public const int Size = 8;
        int heardThrows = -1, heardDodges = -1;

        public void Write(float[] d, int round) { d[0] = round; d[1] = Yaw; d[2] = Pitch; d[3] = move.x; d[4] = move.y; d[5] = held; d[6] = Throws; d[7] = Dodges; }

        /// <summary>The host's side of that.</summary>
        public void Hear(float[] d)
        {
            if (float.IsNaN(d[1] + d[2] + d[3] + d[4])) return;
            Yaw = Mathf.Clamp(d[1], -Rules.WidestYaw, Rules.WidestYaw);
            Pitch = Mathf.Clamp(d[2], Rules.Lowest, Rules.Highest);
            move = Vector2.ClampMagnitude(new Vector2(d[3], d[4]), 1f);
            held = (int)d[5] & 3;
            pressed |= held;
            int throws = (int)d[6], dodges = (int)d[7];
            if (heardThrows >= 0 && throws > heardThrows) pressed |= 1;
            if (heardDodges >= 0 && dodges > heardDodges) pressed |= 2;
            heardThrows = throws; heardDodges = dodges;
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            var s = Stick.From(move, Yaw, Pitch, held | pressed);
            pressed = 0;
            return s;
        }
    }
}
