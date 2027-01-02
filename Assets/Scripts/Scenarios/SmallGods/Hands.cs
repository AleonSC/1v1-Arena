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

        public void Reset(float yaw, float pitch) { Yaw = yaw; Pitch = pitch; spin = Vector2.zero; held = pressed = 0; }

        /// <summary>Once every picture. slow: below 1 while they look at something far away.</summary>
        public void Read(FpsInput f, float slow)
        {
            Yaw = Mathf.Clamp(Yaw + f.Look.x * slow, -Rules.Widest, Rules.Widest);
            Pitch = Mathf.Clamp(Pitch + f.Look.y * slow, -Rules.Down, Rules.Up);
            spin = f.Move;
            held = new Gesture { Use = f.Fire, Cool = f.Aim, Say = f.JumpHeld }.Buttons;
            pressed |= held;
        }

        /// <summary>What they are at right now.</summary>
        public Gesture Now => Gesture.From(spin, Yaw, Pitch, held);

        /// <summary>For one step of the game.</summary>
        public Gesture Take()
        {
            var g = Gesture.From(spin, Yaw, Pitch, held | pressed);
            pressed = 0;
            return g;
        }
    }
}
