using Cursed.Sim;
using UnityEngine;

namespace Cursed
{
    /// <summary>All the light in the house at one moment, as CurseLit.cginc wants it. Plain arrays: CurseView passes them on.</summary>
    public sealed class Mood
    {
        public const int Most = 16;
        public static readonly Vector4[] Lamps = new Vector4[Most], Rooms = new Vector4[Most], Windows = new Vector4[20];
        public readonly Vector4[] Lights = new Vector4[Most], Doors = new Vector4[4], Carried = new Vector4[2], CarriedLights = new Vector4[2], Bodies = new Vector4[3], Pulses = new Vector4[2];
        public readonly Vector4[] Rays = new Vector4[Shade.Angles * 2];
        public Vector4 Moon, Clock;
        public static readonly Vector4 Air = new Vector4(0.004f, 0.004f, 0.009f, 0.05f);

        /// <summary>The light on a player's camera, and what the curse makes of it. A television, and a night-light.</summary>
        static readonly Vector3 Warm = new Vector3(2.8f, 1.7f, 0.95f), Cold = new Vector3(1.4f, 4.6f, 16f), Tube = new Vector3(0.42f, 1.15f, 4.4f), Bulb = new Vector3(0.85f, 0.68f, 0.44f);
        readonly float[] steady = new float[House.Lamps.Length];
        float last = -1f;

        static Mood()
        {
            for (int i = 0; i < House.Lamps.Length; i++)
            {
                var l = House.Lamps[i];
                Lamps[i] = new Vector4(l.At.x, l.At.y, l.At.z, l.Kind == LampKind.Television ? 8f : 5f);
                var r = House.Rooms[(int)l.Room];
                Rooms[i] = new Vector4(r.Min.x, r.Min.y, r.Max.x, r.Max.y);
            }
            for (int i = 0; i < House.Windows.Length; i++) Windows[i] = new Vector4(House.Windows[i].Wall, House.Windows[i].Along, 1f, 0f);
        }

        /// <summary>A number that wanders about between -1 and 1.</summary>
        public static float Waver(float t, float seed) => (Mathf.Sin(t * 1.7f + seed * 5.1f) + Mathf.Sin(t * 2.9f + seed * 11.3f) * 0.7f + Mathf.Sin(t * 5.3f + seed * 3.7f) * 0.4f) / 2.1f;

        /// <summary>The light of a television: it jumps from shot to shot, and shimmers in between.</summary>
        static float Picture(float t, float seed)
        {
            float Odd(float v) => Mathf.Repeat(Mathf.Sin(v * 127.1f + seed * 311.7f) * 43758.5453f, 1f);
            return 0.72f + 0.42f * Odd(Mathf.Floor(t * 1.3f + seed * 3.7f)) + 0.10f * Waver(t * 6f, seed) + 0.06f * Odd(Mathf.Floor(t * 24f));
        }

        /// <summary>How hard the lightning is flashing, 0 to 1: a few quick ones, then a last glow.</summary>
        public static float Bolt(float flash)
        {
            if (flash <= 0f) return 0f;
            float t = Rules.LightningTime - flash;
            float a = Mathf.Exp(-t * 16f), b = t > 0.13f ? Mathf.Exp(-(t - 0.13f) * 9f) : 0f, c = t > 0.34f ? 0.7f * Mathf.Exp(-(t - 0.34f) * 10f) : 0f;
            return Mathf.Clamp01(Mathf.Max(a, Mathf.Max(b, c)) * Mathf.Clamp01(flash * 8f));
        }

        /// <summary>
        /// Works it all out. first, second: where the light of each player's camera comes from. there: how much of it there is
        /// to cast a shadow (it's always 1, except when it's not in the house).
        /// </summary>
        public void Set(CurseState s, Vector3 first, Vector3 second, float there = 1f)
        {
            float t = s.Time, dt = last < 0f ? 10f : Mathf.Clamp(t - last, 0f, 0.5f), bolt = Bolt(s.Flash);
            last = t;
            var it = new Vector2(s.It.x, s.It.y);
            for (int i = 0; i < House.Lamps.Length; i++)
            {
                var l = House.Lamps[i];
                // They go dim as it comes near. That's all the other player gets to see of it.
                float far = (new Vector2(l.At.x, l.At.z) - it).magnitude, want = Mathf.Lerp(0.035f, 1f, Mathf.SmoothStep(0f, 1f, (far - 2.4f) / 3.2f));
                if (there <= 0f) want = 1f;
                if (s.Outcome != 0) want *= 0.35f;
                steady[i] = Mathf.Lerp(steady[i], want, 1f - Mathf.Exp(-dt * (want < steady[i] ? 5f : 1.6f)));
                float w = steady[i], shake = 4f * w * (1f - w), flicker = 1f + 0.05f * Waver(t * 3f, i);
                if (shake > 0.15f) flicker *= 1f - shake * 0.55f * Mathf.Clamp01(Waver(t * 9f, i * 1.7f) * 2.5f);
                bool screen = l.Kind == LampKind.Television;
                float bright = w * flicker * (screen ? Picture(t, i) : 1f);
                var p = (screen ? Tube : Bulb) * bright;
                Lights[i] = new Vector4(p.x, p.y, p.z, bright);
            }
            for (int i = 0; i < House.Doors.Length; i++) Set(ref Doors[i / 4], i % 4, Mathf.Clamp01(1.05f - s.Shut[i] * 1.1f));

            for (int i = 0; i < 2; i++)
            {
                var at = i == 0 ? first : second;
                bool cursed = s.Holder == i;
                Carried[i] = new Vector4(at.x, at.y, at.z, Shade.CarryReach);
                float gap = (s.Bodies[i].At - it).magnitude, fear = Mathf.Clamp01(1.3f - gap / 5f) * there;
                float bright = (1f + 0.10f * Waver(t * 5f, i + 7f)) * (1f - fear * (0.35f + 0.4f * Mathf.Clamp01(Waver(t * 11f, i + 3f) * 2f)));
                // It goes out for a moment when the curse comes over, and comes back in the other colour.
                if (s.Passes > 0 && s.Held < 0.8f) bright *= s.Held < 0.12f ? 2.2f : Mathf.Clamp01((s.Held - 0.05f) * 1.6f);
                if (cursed) bright *= Picture(t, 7f);
                // The flash that freezes it.
                if (cursed && s.Frozen > 0f) bright *= 1f + 9f * Mathf.Exp(-(Rules.FreezeTime - s.Frozen) * 9f);
                var p = (cursed ? Cold : Warm) * bright;
                CarriedLights[i] = new Vector4(p.x, p.y, p.z, bright);
                Shade.Look(at, s.Shut, Rays, i);
                // Their pulse: a ring of light that runs through the whole house. Both of them see it.
                var b = s.Bodies[i];
                float reach = (Rules.PulseTime - b.Pulse) * Rules.PulseSpeed;
                Pulses[i] = new Vector4(b.PulseFrom.x, b.PulseFrom.y, reach, b.Pulse > 0f && s.Outcome == 0 ? Mathf.Clamp01(1.15f - reach / 40f) : 0f);
                Bodies[i] = new Vector4(s.Bodies[i].At.x, s.Bodies[i].At.y, 0.21f, 1.78f);
            }
            Bodies[2] = new Vector4(s.It.x, s.It.y, 0.2f, there > 0f ? 2.3f : 0f);

            float moon = 0.10f + bolt * 9f;
            Moon = new Vector4(0.42f * moon, 0.60f * moon, 1f * moon, bolt);
            Clock = new Vector4(t, 12f - s.Clock / 3600f, 0f, 0f);
        }

        static void Set(ref Vector4 v, int i, float to)
        {
            if (i == 0) v.x = to; else if (i == 1) v.y = to; else if (i == 2) v.z = to; else v.w = to;
        }
    }
}
