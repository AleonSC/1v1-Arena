using Quiet.Sim;
using UnityEngine;

namespace Quiet
{
    /// <summary>What the hands at this machine want. Where they look shows at once; presses wait until the next step of the game takes them.</summary>
    public sealed class Hands
    {
        Vector2 move;
        bool hold, take, toss, run, held, taken, tossed, low;
        int pick;

        /// <summary>Degrees: to the right from the front door, and how far down the camera looks.</summary>
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        /// <summary>Sneaking, until the button is pressed again or they run.</summary>
        public bool Sneak { get; private set; }

        public void Reset(Player p) { move = Vector2.zero; hold = take = toss = run = held = taken = tossed = low = Sneak = false; pick = 0; Yaw = p.Yaw; Pitch = 17f; }

        /// <summary>Once every picture. pocket: which one is open now.</summary>
        public void Read(QuietInput f, int pocket)
        {
            Yaw = Mathf.Repeat(Yaw + f.Look.x + 180f, 360f) - 180f;
            Pitch = Mathf.Clamp(Pitch - f.Look.y * 0.7f, -1f, 54f);
            if (f.Sneak && !low) Sneak = !Sneak;
            low = f.Sneak;
            move = f.Move; hold = f.Hold; take = f.Take; toss = f.Throw; run = f.Run;
            if (run && move.sqrMagnitude > 0.04f) Sneak = false;
            held |= hold; taken |= take; tossed |= toss;
            if (f.Pocket > 0) pick = f.Pocket;
            else if (f.Turn != 0) pick = (pocket + f.Turn + Rules.Pockets) % Rules.Pockets + 1;
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            // A stick that is only pushed a little sneaks too
            float far = move.magnitude;
            var s = new Stick { Move = far > 0.15f ? move / far : Vector2.zero, Yaw = Yaw, Throw = toss || tossed, Take = take || taken, Hold = hold || held, Run = run, Sneak = Sneak || far < 0.6f && far > 0.15f, Pick = pick };
            held = taken = tossed = false; pick = 0;
            return Stick.Unpack(s.Pack());
        }
    }
}
