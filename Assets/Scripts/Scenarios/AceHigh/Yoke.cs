using Aces.Sim;
using UnityEngine;

namespace Aces
{
    /// <summary>
    /// One pilot's hands. Keys and the left stick push the plane straight away; the mouse, the right stick and the look keys move
    /// a stick of their own, which stays where it was put and only slowly comes back to the middle. Presses wait here until the
    /// next step of the game takes them.
    /// </summary>
    public sealed class Yoke
    {
        /// <summary>Degrees of looking about for the stick all the way over.</summary>
        const float Reach = 17f, Rest = 0.55f;

        Vector2 mouse, move;
        int held, pressed;

        /// <summary>Where the stick of the mouse is, to be drawn.</summary>
        public Vector2 Mouse => mouse;

        public void Reset() { mouse = move = Vector2.zero; held = pressed = 0; }

        /// <summary>Once every picture.</summary>
        public void Read(int player, float dt)
        {
            var f = Controls.Fps(player);
            mouse = Vector2.ClampMagnitude(mouse + f.Look / Reach, 1f);
            // Keys take over from it
            mouse *= Mathf.Exp(-dt * (f.Move.sqrMagnitude > 0.04f ? 9f : Rest));
            move = f.Move;
            held = (f.Fire ? 1 : 0) | (f.Aim ? 2 : 0) | (f.Sprint || f.JumpHeld ? 4 : 0) | (f.Crouch ? 8 : 0) | (f.Reload ? 16 : 0) | (f.Extra ? 32 : 0);
            pressed |= held;
        }

        Stick With(int buttons)
        {
            var fly = mouse + move;
            float far = fly.magnitude;
            if (far > 1f) fly /= far;
            return Stick.From(fly.x, fly.y, buttons);
        }

        /// <summary>What they are at right now.</summary>
        public Stick Now => With(held);

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            var s = With(held | pressed);
            pressed = 0;
            return s;
        }
    }
}
