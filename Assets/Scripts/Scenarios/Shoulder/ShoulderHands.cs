using Shoulder.Sim;
using UnityEngine;

namespace Shoulder
{
    /// <summary>What the hands at this machine want. Where they look shows at once; presses wait until the next step of the game takes them.</summary>
    public sealed class ShoulderHands
    {
        StandInput held;
        Stick tapped;
        float turned;
        int slot;

        public float Yaw { get; private set; }
        public float Pitch { get; private set; }

        public void Reset(Fighter p) { held = default; tapped = default; slot = 0; turned = 0f; Yaw = p.Yaw; Pitch = p.Pitch; }

        /// <summary>Once every picture. slow: how much slower they turn, which helps a stick to stay on somebody.</summary>
        public void Read(in StandInput f, Fighter p, float slow, float dt)
        {
            held = f; turned -= dt;
            float k = f.Aim && Rules.Shoots(p.Arm) ? 0.7f : 1f;
            Yaw = Mathf.Repeat(Yaw + f.Look.x * k * slow + 180f, 360f) - 180f;
            Pitch = Mathf.Clamp(Pitch + f.Look.y * k * slow, -Stick.Highest, Stick.Highest);
            tapped.Fire |= f.Fire; tapped.Gas |= f.Second; tapped.Charge |= f.Punch; tapped.Punch |= f.Dive; tapped.Load |= f.Reload;
            if (f.Slot > 0) slot = f.Slot;
            if (f.Turn == 0 || turned > 0f) return;
            turned = 0.16f; // a wheel turns several notches at once
            int n = p.Drives ? 3 : 2; // the assassin's fists have a button of their own
            slot = (Mathf.Min(p.Slot, n - 1) + f.Turn + n) % n + 1;
        }

        /// <summary>A shot of theirs throws their aim up.</summary>
        public void Kick(float degrees)
        {
            Pitch = Mathf.Min(Stick.Highest, Pitch + degrees * 0.55f);
            Yaw = Mathf.Repeat(Yaw + Random.Range(-0.3f, 0.3f) * degrees + 180f, 360f) - 180f;
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            var t = tapped;
            var s = new Stick
            {
                Move = held.Move, Yaw = Yaw, Pitch = Pitch, Slot = slot, Guard = held.Aim, Dodge = held.Jump, Heal = held.First, Low = held.Crouch, Run = held.Sprint,
                Fire = held.Fire || t.Fire, Gas = held.Second || t.Gas, Charge = held.Punch || t.Charge, Punch = held.Dive || t.Punch, Load = held.Reload || t.Load,
            };
            tapped = default; slot = 0;
            return Stick.Unpack(s.Pack());
        }
    }
}
