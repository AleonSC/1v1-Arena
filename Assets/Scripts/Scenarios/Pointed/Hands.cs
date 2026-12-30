using Pointed.Sim;
using UnityEngine;

namespace Pointed
{
    /// <summary>What the hands at this machine want, on either side. Where they look or point shows at once; presses wait until the next step of the game takes them.</summary>
    public sealed class Hands
    {
        public int Player { get; private set; }
        public bool Seeks { get; private set; }

        // Hiding, in degrees
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        Vector2 move;
        bool copy, wear, run, copied, worn;

        /// <summary>Seeking: where the cursor is, from the middle of the screen, which is 1 high.</summary>
        public Vector2 Cursor { get; private set; }
        Vector2 spot;
        bool clicked, held;
        int who = Match.Nobody;

        public void Reset(Match g, int player)
        {
            Player = player; Seeks = player == g.Seeks;
            move = Vector2.zero; copy = wear = run = copied = worn = clicked = false;
            held = true; // whatever is down now was pressed for something else
            Yaw = g.Yaw; Pitch = 4f; Cursor = Vector2.zero; who = Match.Nobody; spot = g.Pointer;
        }

        /// <summary>Once every picture, for the one who hides.</summary>
        public void Look(FpsInput f)
        {
            Yaw = Mathf.Repeat(Yaw + f.Look.x + 180f, 360f) - 180f;
            Pitch = Mathf.Clamp(Pitch + f.Look.y, -45f, Stick.Highest);
            move = f.Move; run = f.Sprint; copy = f.Aim; wear = f.Extra;
            copied |= copy; worn |= wear;
        }

        /// <summary>Once every picture, for the one who seeks. pad: a stick moves the cursor. free: the pointer isn't an hourglass.</summary>
        public void Point(FpsInput f, PointView view, bool pad, bool free, float dt)
        {
            if (view.Lens == null) return;
            view.Closer(f.Aim, Cursor);
            // 10 degrees are 100 pixels of a mouse
            Vector2 to = Cursor + f.Look * (pad ? 0.0055f : 0.0093f);
            float side = Screen.width / (float)Screen.height / 2f;
            Cursor = new Vector2(Mathf.Clamp(to.x, -side, side), Mathf.Clamp(to.y, -0.5f, 0.5f));
            // Pushed on past the edge, it takes the picture along
            var over = (to - Cursor) * view.Lens.Tall;
            view.Pan(new Vector2(over.x + f.Move.x * 320f * dt, -over.y - f.Move.y * 320f * dt));

            spot = view.Over(Cursor);
            if (f.Fire && !held && free) { int under = view.Under(Cursor); if (under != Match.Nobody) { who = under; clicked = true; } }
            held = f.Fire;
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            var s = Seeks ? new Stick { Seeks = true, Hand = spot, Click = clicked, Who = who } : new Stick { Move = move, Yaw = Yaw, Pitch = Pitch, Run = run, Copy = copy || copied, Wear = wear || worn };
            clicked = copied = worn = false;
            return Stick.Unpack(s.Pack());
        }
    }
}
