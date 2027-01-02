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
        /// <summary>Degrees of looking about for the stick all the way over: about as far as that turns the nose, so the mouse feels like looking.</summary>
        const float Reach = 22f;
        /// <summary>How quickly that stick comes back while the mouse moves, and once it has been left alone for a moment.</summary>
        const float Hold = 0.4f, Rest = 2.4f;

        Vector2 mouse, move;
        float still;
        bool boost, brake, view;

        /// <summary>Where the stick of the mouse is, to be drawn.</summary>
        public Vector2 Mouse => mouse;
        /// <summary>The view was asked for since the last time somebody looked.</summary>
        public bool TakeView() { bool was = view; view = false; return was; }
        bool held;

        public void Reset() { mouse = move = Vector2.zero; still = 0f; boost = brake = view = false; }

        /// <summary>Once every picture.</summary>
        public void Read(int player, float dt)
        {
            var f = Controls.Fps(player);
            mouse = Vector2.ClampMagnitude(mouse + f.Look / Reach, 1f);
            still = f.Look.sqrMagnitude > 1e-6f ? 0f : still + dt; // a slow hand leaves pictures without any movement in between
            mouse *= Mathf.Exp(-dt * (f.Move.sqrMagnitude > 0.04f ? 9f : Mathf.Lerp(Hold, Rest, (still - 0.06f) / 0.2f))); // keys take over from it
            move = f.Move * Mathf.Lerp(0.55f, 1f, f.Move.magnitude); // a stick is finer round the middle; keys are all the way over anyhow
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
