using Standing.Sim;
using UnityEngine;

namespace Standing
{
    /// <summary>What the hands at this machine want. Where they look shows at once; presses wait until the next step of the game takes them.</summary>
    public sealed class Hands
    {
        StandInput held;
        Stick tapped;
        float yaw, pitch, clock, turned;
        Vector2 sway;
        int slot;

        /// <summary>Where they look: with the shaking that comes from being under fire.</summary>
        public float Yaw => Mathf.Repeat(yaw + sway.x + 180f, 360f) - 180f;
        public float Pitch => Mathf.Clamp(pitch + sway.y, -Stick.Highest, Stick.Highest);

        /// <summary>What they take with them, and whether they are done choosing.</summary>
        public Kit Kit;
        public bool Ready;

        public void Reset(Soldier p)
        {
            held = default; tapped = default; sway = Vector2.zero; slot = 0; turned = 0f;
            yaw = p.Yaw; pitch = p.Pitch; Kit = p.Kit; Ready = false;
        }

        /// <summary>Unrest, about -1 to 1. s: another one.</summary>
        internal static float Noise(float t, float s) => Mathf.Sin(t * 7.3f + s) * 0.5f + Mathf.Sin(t * 13.7f + s * 2.1f) * 0.3f + Mathf.Sin(t * 23.9f + s * 3.7f) * 0.2f;

        /// <summary>Once every picture. slow: how much slower they turn, which helps a stick to stay on somebody.</summary>
        public void Read(in StandInput f, Soldier p, float slow, float dt)
        {
            held = f;
            clock += dt; turned -= dt;
            float k = p.Scoped ? 0.16f : p.Aim && p.Slot < 2 ? 0.62f : 1f;
            yaw = Mathf.Repeat(yaw + f.Look.x * k * slow + 180f, 360f) - 180f;
            pitch = Mathf.Clamp(pitch + f.Look.y * k * slow, -Stick.Highest, Stick.Highest);
            float shake = p.Dead ? 0f : p.Pinned * (p.Scoped ? 0.0075f : 0.011f) * Mathf.Rad2Deg;
            sway = new Vector2(Noise(clock, 1f), Noise(clock, 5f)) * shake;

            tapped.Fire |= f.Fire; tapped.Jump |= f.Jump; tapped.Crouch |= f.Crouch; tapped.Dive |= f.Dive; tapped.Reload |= f.Reload; tapped.Melee |= f.Punch; tapped.A |= f.First; tapped.B |= f.Second;
            if (f.Slot > 0) slot = f.Slot;
            if (f.Turn == 0 || turned > 0f) return;
            turned = 0.16f; // a wheel turns several notches at once
            for (int i = 1; i < 3; i++)
            {
                int s = (p.Slot + f.Turn * i + 6) % 3;
                if (!p.Loaded(s) || p.Shield && s == 0) continue;
                slot = s + 1;
                break;
            }
        }

        /// <summary>A shot of theirs throws their aim up.</summary>
        public void Kick(float kick)
        {
            pitch = Mathf.Min(Stick.Highest, pitch + kick * 0.42f * Mathf.Rad2Deg);
            yaw += Random.Range(-0.25f, 0.25f) * kick * Mathf.Rad2Deg;
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take(Phase phase)
        {
            var t = tapped;
            var s = new Stick
            {
                Move = held.Move, Yaw = Yaw, Pitch = Pitch, Aim = held.Aim, Sprint = held.Sprint, Slot = slot,
                Fire = held.Fire || t.Fire, Jump = held.Jump || t.Jump, Crouch = held.Crouch || t.Crouch, Dive = held.Dive || t.Dive,
                Reload = held.Reload || t.Reload, Melee = held.Punch || t.Melee, A = held.First || t.A, B = held.Second || t.B,
            };
            tapped = default; slot = 0;
            if (phase == Phase.Kit) s = new Stick { Choosing = true, Kit = Kit, Ready = Ready };
            return Stick.Unpack(s.Pack());
        }
    }
}
