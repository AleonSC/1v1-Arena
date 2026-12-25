using Buzz.Sim;
using UnityEngine;

namespace Buzz
{
    /// <summary>
    /// One pilot's hands. Keys and the left stick steer straight away; the mouse, the right stick and the look keys move a stick of
    /// their own, which comes back to the middle once it's left alone.
    /// </summary>
    public sealed class Hands
    {
        /// <summary>Degrees of looking about for the stick all the way over.</summary>
        const float Reach = 13f, Rest = 2.6f;

        Vector2 mouse, move;
        bool boost, brake, view;

        /// <summary>Where the stick of the mouse is, to be drawn.</summary>
        public Vector2 Mouse => mouse;
        /// <summary>The view was asked for since the last time somebody looked.</summary>
        public bool TakeView() { bool was = view; view = false; return was; }
        bool held;

        public void Reset() { mouse = move = Vector2.zero; boost = brake = view = false; }

        /// <summary>Once every picture.</summary>
        public void Read(int player, float dt)
        {
            var f = Controls.Fps(player);
            mouse = Vector2.ClampMagnitude(mouse + f.Look / Reach, 1f);
            mouse *= Mathf.Exp(-dt * (f.Move.sqrMagnitude > 0.04f ? 9f : f.Look.sqrMagnitude > 1e-6f ? 0.6f : Rest)); // keys take over from it
            move = f.Move;
            boost = f.Sprint || f.JumpHeld || f.Fire;
            brake = f.Crouch || f.Aim;
            if (f.Reload && !held) view = true;
            held = f.Reload;
        }

        public Stick Take()
        {
            var fly = Vector2.ClampMagnitude(mouse + move, 1f);
            return new Stick { Fly = fly, Boost = boost, Brake = brake };
        }
    }
}
