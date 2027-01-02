using Ends.Sim;
using UnityEngine;

namespace Ends
{
    /// <summary>
    /// One player's hands. Where they look is kept here and never waits for the next step of the game. Presses wait until that
    /// step takes them.
    /// </summary>
    public sealed class Grip
    {
        Vector2 move;
        int held, pressed;

        /// <summary>They belong to somebody at this machine.</summary>
        public bool Own;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }

        public void Reset(float yaw) { Yaw = yaw; Pitch = 0f; move = Vector2.zero; held = pressed = 0; }

        /// <summary>Once every picture.</summary>
        public void Read(FpsInput f)
        {
            Yaw = Mathf.Repeat(Yaw + f.Look.x + 180f, 360f) - 180f;
            Pitch = Mathf.Clamp(Pitch + f.Look.y, -Rules.Steepest, Rules.Steepest);
            move = f.Move;
            held = new Stick { Use = f.Fire, Hold = f.JumpHeld, Throw = f.Aim }.Buttons;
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
