using Rabbit.Sim;
using UnityEngine;

namespace Rabbit
{
    /// <summary>
    /// One player's hands. Keys and the left stick fly straight away; the mouse and the right stick move a spot in the hole, and they fly there.
    /// </summary>
    public sealed class Hands
    {
        /// <summary>Metres for a degree of looking about, and how eager they are to get to the spot.</summary>
        const float Reach = 0.34f, Eager = 7f;

        Vector2 spot, move;

        /// <summary>The spot counts: the mouse or the right stick was the last to be moved.</summary>
        public bool Pointing { get; private set; }
        public Vector2 Spot => spot;

        public void Reset() { spot = move = Vector2.zero; Pointing = false; }

        /// <summary>Once every picture.</summary>
        /// <param name="at">Where they are now.</param>
        public void Read(FpsInput f, Vector2 at)
        {
            float push = f.Move.magnitude;
            if (push > 0.15f) { Pointing = false; move = f.Move * Mathf.Lerp(0.6f, 1f, push); return; } // a stick is finer round the middle; keys are all the way over anyhow
            if (!Pointing && f.Look.sqrMagnitude > 1e-6f) { Pointing = true; spot = at; }
            if (!Pointing) { move = Vector2.zero; return; }
            spot = Vector2.ClampMagnitude(spot + f.Look * Reach, Rules.Reach);
            move = (spot - at) * (Eager / Rules.Speed);
        }

        public Stick Take() => new Stick { Move = Vector2.ClampMagnitude(move, 1f) };
    }
}
