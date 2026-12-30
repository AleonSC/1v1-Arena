using Tapes.Sim;
using UnityEngine;

namespace Tapes
{
    /// <summary>
    /// What the hands at this machine want. Where they look shows at once; presses wait until the next step of the game takes them.
    /// The camera helps along: behind whoever runs it turns the way they go, and in the hands of whoever films it drifts after the other one.
    /// </summary>
    public sealed class Hands
    {
        /// <summary>How much the camera helps, by the second: before they are off, while a tape is recorded, and while one is copied.</summary>
        const float Early = 4f, Filming = 0.35f, Watching = 2.6f;
        const float Down = -7f;

        Vector2 move;
        bool jump, slide, flip, skip, stop, jumped, slid, flipped, skipped, stopped, runs;
        int place = -1;
        float still = 9f;

        /// <summary>Degrees, to the right and up.</summary>
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }

        public void Reset() { move = Vector2.zero; jump = slide = flip = skip = stop = jumped = slid = flipped = skipped = stopped = false; place = -1; }

        /// <summary>Whoever runs is somewhere else all of a sudden: look there.</summary>
        public void Cut() => place = -1;

        /// <summary>Once every picture. run, man: where they are on the screen.</summary>
        public void Read(FpsInput f, Match g, int who, in Frame run, Vector3 man, float dt)
        {
            runs = g.Runs == who;
            int now = g.Turn * 8 + (int)g.Phase;
            bool film = !runs && (g.Phase == Phase.Record || g.Phase == Phase.Copy);
            var to = Match.Towards(man, run.At);
            if (now != place)
            {
                place = now; still = 9f;
                Yaw = film ? to.x : run.Yaw * Mathf.Rad2Deg; Pitch = film ? to.y : Down;
            }
            if (f.Look.sqrMagnitude > 0.0001f) { Yaw += f.Look.x; Pitch += f.Look.y; still = 0f; } else still += dt;
            if (film)
            {
                float help = 1f - Mathf.Exp(-(g.T < 0f ? Early : g.Phase == Phase.Record ? Filming : Watching) * dt);
                Yaw += Mathf.DeltaAngle(Yaw, to.x) * help; Pitch += (to.y - Pitch) * help;
            }
            else if (still > 0.9f && run.Speed > 2f && run.Mode != Mode.Bail && run.Mode != Mode.Up && run.Mode != Mode.Mantle)
            {
                float off = Mathf.DeltaAngle(Yaw, Mathf.Atan2(run.Vel.x, run.Vel.z) * Mathf.Rad2Deg);
                if (Mathf.Abs(off) < 132f) Yaw += off * (1f - Mathf.Exp(-2.1f * dt));
                Pitch += (Down - Pitch) * (1f - Mathf.Exp(-1.2f * dt));
            }
            Yaw = Mathf.Repeat(Yaw + 180f, 360f) - 180f;
            Pitch = Mathf.Clamp(Pitch, -Stick.Highest, runs ? 50f : Stick.Highest);

            move = f.Move; jump = f.JumpHeld; slide = f.Duck; flip = f.Fire; skip = f.Extra; stop = f.Reload;
            jumped |= jump; slid |= slide; flipped |= flip; skipped |= skip; stopped |= stop;
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            float a = Yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            var way = runs ? new Vector2(s * move.y + c * move.x, c * move.y - s * move.x) : Vector2.zero;
            var now = new Stick { Move = way, Yaw = Yaw, Pitch = Pitch, Jump = jump || jumped, Slide = slide || slid, Flip = flip || flipped, Skip = skip || skipped, Stop = stop || stopped };
            jumped = slid = flipped = skipped = stopped = false;
            return Stick.Unpack(now.Pack());
        }
    }
}
