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
            held = new Stick { Shove = f.Fire, Use = f.Aim || f.JumpHeld }.Buttons;
            pressed |= held;
        }

        /// <summary>What they are at right now.</summary>
        public Stick Now => Stick.From(move, Yaw, held);

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            var s = Stick.From(move, Yaw, held | pressed);
            pressed = 0;
            return s;
        }
    }
}
