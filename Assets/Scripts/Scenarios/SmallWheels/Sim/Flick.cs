using UnityEngine;

namespace Wheels.Sim
{
    /// <summary>
    /// Tricks from a stick, x and y from -1 to 1: pull it down to set, then flick. Up is an ollie, up and to the left a kickflip, to the right
    /// a heelflip, out to a side a shove-it, and round from the side to the top both at once. The quicker, the higher. Held a little way down
    /// it's a manual.
    /// </summary>
    public sealed class Flick
    {
        /// <summary>How long after letting go of the bottom a flick still counts.</summary>
        const float Window = 0.45f;
        bool armed, up;
        int swept;
        float since, tilt, rise;

        public void Reset() { armed = up = false; swept = 0; since = tilt = rise = 0f; }

        static int Which(float x) => x < 0f ? 1 : -1;
        float Hard => Mathf.Lerp(1.12f, 0.85f, since / 0.25f);

        /// <summary>The stick is here now, so long after the last time. What comes of it goes into s.</summary>
        public void Step(Vector2 at, float dt, ref Stick s)
        {
            float x = at.x, y = at.y, wide = Mathf.Abs(x);
            if (y < -0.55f && wide < 0.75f) { armed = s.Crouch = true; since = 0f; swept = 0; }
            else if (armed && (since += dt) > Window) armed = false;
            if (y < 0.3f) { up = false; rise = 0f; } else rise += dt;
            if (armed && swept == 0 && wide > 0.75f && y > -0.55f && y < 0.5f) { swept = x < 0f ? -1 : 1; s.Shove = swept; s.Pop = Hard; since = 0.05f; }
            if (armed && y > 0.5f)
            {
                if (swept != 0) s.Kick = Which(swept); else if (wide < 0.38f) s.Jump = true; else s.Kick = Which(x);
                s.Pop = Hard; armed = false; up = true;
            }
            else if (!up && !armed && y > 0.7f) // without setting: lower
            {
                up = true;
                if (rise < 0.12f) { if (wide < 0.38f) s.Jump = true; else s.Kick = Which(x); s.Pop = 0.85f; }
            }
            tilt = !armed && y < -0.18f && y > -0.55f && wide < 0.45f ? tilt + dt : 0f;
            s.Manual |= tilt > 0.1f;
        }
    }
}
