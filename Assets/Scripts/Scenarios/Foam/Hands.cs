using Foam.Sim;
using UnityEngine;

namespace Foam
{
    /// <summary>
    /// What one player's hands want. A mouse points wherever it likes. On a pad or on keys the aim stays near the rival by itself, and
    /// looking about moves it off them; left alone for a moment, it goes back. Every click counts, however short: they wait until the
    /// next step of the game takes them, one at a time.
    /// </summary>
    public sealed class Hands
    {
        /// <summary>Next to how fast a mouse looks about elsewhere: they are far away and small.</summary>
        const float Fine = 0.55f;
        /// <summary>So many clicks may wait. More would go on shooting by itself.</summary>
        const int Most = 2;

        Vector2 move, off, on;
        float idle;
        int held, pressed, clicks;
        bool firing;

        /// <summary>They belong to somebody at this machine.</summary>
        public bool Own;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }

        public void Reset() { move = off = on = Vector2.zero; Yaw = Pitch = 0f; held = pressed = clicks = 0; firing = false; idle = 9f; }

        /// <summary>Once every picture. rival: how many degrees to the right and up they are; free: the mouse is in charge; armed: they have the blaster.</summary>
        public void Read(FpsInput f, Vector2 rival, bool free, bool armed, float dt)
        {
            if (!armed)
            {
                // It's somebody else's turn: the next one begins in the middle
                Yaw = Mathf.MoveTowards(Yaw, 0f, dt * 90f); Pitch = Mathf.MoveTowards(Pitch, 0f, dt * 90f);
                off = on = Vector2.zero;
            }
            else if (free)
            {
                Yaw += f.Look.x * Fine;
                Pitch += f.Look.y * Fine;
            }
            else
            {
                idle = f.Look.sqrMagnitude > 1e-6f ? 0f : idle + dt;
                on = Vector2.Lerp(on, rival, 1f - Mathf.Exp(-dt * 4f));
                off += f.Look * 0.35f;
                if (idle > 0.9f) off = Vector2.MoveTowards(off, Vector2.zero, dt * 30f);
                off = new Vector2(Mathf.Clamp(off.x, -Rules.WidestYaw - on.x, Rules.WidestYaw - on.x), Mathf.Clamp(off.y, Rules.Lowest - on.y, Rules.Highest - on.y));
                Yaw = on.x + off.x; Pitch = on.y + off.y;
            }
            Yaw = Mathf.Clamp(Yaw, -Rules.WidestYaw, Rules.WidestYaw); Pitch = Mathf.Clamp(Pitch, Rules.Lowest, Rules.Highest);
            move = f.Move;
            int was = held;
            held = new Stick { Fire = f.Fire, Dodge = f.JumpHeld, Duck = f.Crouch, Lean = f.Aim }.Buttons;
            pressed |= held;
            if ((held & ~was & 1) != 0) clicks = Mathf.Min(clicks + 1, Most);
        }

        /// <summary>What they are at, without any click that still waits.</summary>
        public Stick Now => Stick.From(move, Yaw, Pitch, held & 14 | (firing ? 1 : 0));

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            // Between two clicks the finger has to come up
            if (clicks > 0 && !firing) { firing = true; clicks--; }
            else firing = firing && clicks == 0 && (held & 1) != 0;
            var s = Stick.From(move, Yaw, Pitch, (held | pressed) & 14 | (firing ? 1 : 0));
            pressed = 0;
            return s;
        }
    }
}
