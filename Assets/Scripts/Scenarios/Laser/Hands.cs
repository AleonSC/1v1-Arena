using Laser.Sim;
using UnityEngine;

namespace Laser
{
    /// <summary>What the hands at this machine want. Where they look shows at once; presses wait until the next step of the game takes them.</summary>
    public sealed class Hands
    {
        Vector2 move;
        bool fire, jump, duck, fired, jumped;

        public float Yaw { get; private set; }
        public float Pitch { get; private set; }

        public void Reset(Player p) { move = Vector2.zero; fire = jump = duck = fired = jumped = false; Yaw = p.Yaw; Pitch = p.Pitch; }

        /// <summary>Once every picture. slow: how much slower they turn, which helps a stick to stay on somebody.</summary>
        public void Read(FpsInput f, float slow)
        {
            Yaw = Mathf.Repeat(Yaw + f.Look.x * slow + 180f, 360f) - 180f;
            Pitch = Mathf.Clamp(Pitch + f.Look.y * slow, -Stick.Highest, Stick.Highest);
            move = f.Move; fire = f.Fire; jump = f.JumpHeld; duck = f.Duck;
            fired |= fire; jumped |= jump;
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            var s = new Stick { Move = move, Yaw = Yaw, Pitch = Pitch, Fire = fire || fired, Jump = jump || jumped, Duck = duck };
            fired = jumped = false;
            return Stick.Unpack(s.Pack());
        }
    }
}
