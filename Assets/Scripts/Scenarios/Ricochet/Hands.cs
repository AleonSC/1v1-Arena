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
            held = new Stick { Throw = f.Fire, Dodge = f.JumpHeld || f.Aim }.Buttons;
            pressed |= held;
        }

        /// <summary>What they are at right now.</summary>
        public Stick Now => Stick.From(move, Yaw, Pitch, held);

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            var s = Stick.From(move, Yaw, Pitch, held | pressed);
            pressed = 0;
            return s;
        }
    }
}
