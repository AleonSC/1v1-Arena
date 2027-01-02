using UnityEngine;
using Wheels.Sim;

namespace Wheels
{
    /// <summary>What whoever plays here does. Tricks come from a key or are flicked, by mouse or on the right stick. A tap that came and went between two steps of the game still counts.</summary>
    public sealed class WheelsHands
    {
        /// <summary>That many pixels of the mouse are all the way out.</summary>
        const float Pixels = 62f;
        /// <summary>A flick is looked at in so many places on the way, so that a quick one isn't missed.</summary>
        const int Places = 5;

        readonly Flick flick = new Flick();
        Stick now, tapped;
        bool tilted;

        /// <summary>Where the stick that tricks are flicked with is, and whether they are ready to flick.</summary>
        public Vector2 At { get; private set; }
        public bool Set { get; private set; }

        public void Reset() { flick.Reset(); now = tapped = new Stick { Pop = 1f }; At = Vector2.zero; Set = tilted = false; }

        /// <summary>Once a frame.</summary>
        public void Read(in WheelsInput i, float dt)
        {
            var s = new Stick { Move = i.Move, Jump = i.Jump, Grab = i.Grab, Reset = i.Reset, Kick = i.Heel ? -1 : i.Kick ? 1 : 0, Shove = i.Shove ? 1 : 0, Turn = (i.Right ? 1 : 0) - (i.Left ? 1 : 0), Pop = 1f };
            var f = new Stick { Pop = 1f };
            Vector2 from = At, way = i.By / Pixels;
            bool tilt = i.Tilt.sqrMagnitude > 0.0225f;
            for (int k = 1; k <= Places; k++)
            {
                // The mouse takes the place where it was pressed along, so turning back always counts at once
                if (i.Drag) At = Vector2.ClampMagnitude(At + way / Places, 1f);
                else At = tilt || tilted ? Vector2.Lerp(from, tilt ? Vector2.ClampMagnitude(i.Tilt, 1f) : Vector2.zero, (float)k / Places) : Vector2.zero;
                f.Crouch = false;
                flick.Step(At, dt / Places, ref f);
            }
            tilted = tilt;
            Set = f.Crouch;
            s.Crouch = f.Crouch; s.Manual = i.Manual || f.Manual; s.Jump |= f.Jump;
            if (f.Kick != 0) s.Kick = f.Kick;
            if (f.Shove != 0) s.Shove = f.Shove;
            if (f.Jump || f.Kick != 0 || f.Shove != 0) s.Pop = f.Pop;
            now = s;
            tapped.Jump |= s.Jump; tapped.Reset |= s.Reset;
            if (s.Kick != 0) tapped.Kick = s.Kick;
            if (s.Shove != 0) tapped.Shove = s.Shove;
            if (s.Turn != 0) tapped.Turn = s.Turn;
            if (s.Pop != 1f) tapped.Pop = s.Pop;
        }

        /// <summary>Once a step.</summary>
        public Stick Take()
        {
            var s = now;
            s.Jump |= tapped.Jump; s.Reset |= tapped.Reset;
            if (tapped.Kick != 0) s.Kick = tapped.Kick;
            if (tapped.Shove != 0) s.Shove = tapped.Shove;
            if (tapped.Turn != 0) s.Turn = tapped.Turn;
            s.Pop = tapped.Pop;
            tapped = new Stick { Pop = 1f };
            return s;
        }
    }
}
