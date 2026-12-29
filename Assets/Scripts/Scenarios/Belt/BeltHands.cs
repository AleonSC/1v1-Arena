using Belt.Sim;
using UnityEngine;

namespace Belt
{
    /// <summary>What one player's hand wants: where it is over their station, and which buttons are down. A press waits until a step of the game has taken it.</summary>
    public sealed class BeltHands
    {
        // Which of the buttons that Controls knows does what (see FpsInput.Spells): take, turn over, throw, use. F takes as well
        static readonly int[] On = { 1 | 1 << 5, 1 << 1, 1 << 7, 1 << 2 | 1 << 3 };
        const float PerDegree = 0.032f, ByKeys = 2.3f, Quickest = 5.2f;

        int held, pressed, let;
        float x, z, toX, toZ, pace;

        /// <summary>They belong to somebody at this machine.</summary>
        public bool Own;
        /// <summary>What they are at right now, without any press that still waits.</summary>
        public Stick Now => new Stick { X = x, Z = z, Held = held };

        public void Reset() { x = z = toX = toZ = pace = 0f; held = pressed = let = 0; }

        /// <summary>Once every picture. mouse: whether Look is one, or a stick or keys that want it slower.</summary>
        public void Read(FpsInput f, bool mouse, float dt)
        {
            // Keys start slowly, so that a tap is a small step
            bool goes = f.Move.sqrMagnitude > 0.01f;
            pace = goes ? Mathf.MoveTowards(pace, 1f, dt * 5f) : 0f;
            float keys = dt * ByKeys * (0.35f + 0.65f * pace), look = PerDegree * (mouse ? 1f : 0.35f);
            float right = f.Move.x * keys + f.Look.x * look, ahead = f.Move.y * keys + f.Look.y * look;
            // Right and ahead as the picture has them: it looks along the belt a little. The far side of the belt is close, so ahead counts less
            float s = Mathf.Sin(BeltEye.Yaw * 0.5f), c = Mathf.Cos(BeltEye.Yaw * 0.5f);
            toX = Mathf.Clamp(toX + right * c + ahead * s, Place.Left, Place.RightEnd);
            toZ = Mathf.Clamp(toZ + (ahead * c - right * s) * 0.8f, Place.Near, Place.Far);
            // Nobody's arm is quicker than this
            var way = Vector2.ClampMagnitude(new Vector2(toX - x, toZ - z), Quickest * dt);
            x += way.x; z += way.y;
            int now = 0, fresh = 0;
            for (int k = 0; k < On.Length; k++)
            {
                if ((f.Spells & On[k]) != 0) now |= 1 << k;
                if ((f.Cast & On[k]) != 0) fresh |= 1 << k;
            }
            fresh |= now & ~held;
            let |= held & ~now;
            held = now;
            pressed |= fresh;
        }

        /// <summary>For the next step of the game. Let go and pressed again between two steps: let go first.</summary>
        public Stick Take()
        {
            var s = new Stick { X = x, Z = z, Held = held | pressed };
            int again = let & pressed & held;
            s.Held &= ~again;
            pressed = again; let = 0;
            return s;
        }
    }
}
