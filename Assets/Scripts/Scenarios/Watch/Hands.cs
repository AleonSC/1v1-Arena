using Watch.Sim;
using UnityEngine;

namespace Watch
{
    /// <summary>What the hands at this machine want, and where their eyes wander. Presses wait until the next step of the game takes them.</summary>
    public sealed class Hands
    {
        bool down, pressed;
        /// <summary>Degrees to the right and up. Nobody turns their back on it.</summary>
        public Vector2 Look { get; private set; }

        public void Reset() { down = pressed = false; Look = Vector2.zero; }

        /// <summary>Once every picture.</summary>
        public void Read(WatchInput f)
        {
            Look = new Vector2(Mathf.Clamp(Look.x + f.Look.x * 0.6f, -15f, 15f), Mathf.Clamp(Look.y + f.Look.y * 0.6f, -6f, 6f));
            down = f.Down; pressed |= down;
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take() { var s = new Stick { Down = down || pressed }; pressed = false; return s; }
    }
}
