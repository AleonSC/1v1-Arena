using Cursed.Sim;
using UnityEngine;

namespace Cursed
{
    /// <summary>All the light in the house at one moment, as CurseLit.cginc wants it. Plain arrays: CurseView passes them on.</summary>
    public sealed class Mood
    {
        public const int Most = 16;
        public static readonly Vector4[] Lamps = new Vector4[Most], Rooms = new Vector4[Most], Windows = new Vector4[20];
        public readonly Vector4[] Lights = new Vector4[Most], Doors = new Vector4[4], Candles = new Vector4[2], CandleLights = new Vector4[2], Bodies = new Vector4[3];
        public readonly Vector4[] Rays = new Vector4[Shade.Angles * 2];
        public Vector4 Moon, Air, Clock;
        /// <summary>How bright each lamp still burns, 0 to 1.</summary>
        public readonly float[] Burning = new float[House.Lamps.Length];

        static readonly Vector3 Warm = new Vector3(1f, 0.62f, 0.32f), Ghost = new Vector3(0.20f, 1f, 0.42f);
        readonly float[] steady = new float[House.Lamps.Length];
        float last = -1f;

        static Mood()
        {
            for (int i = 0; i < House.Lamps.Length; i++)
            {
                var l = House.Lamps[i];
                float reach = l.Kind switch { LampKind.Chandelier => 8f, LampKind.Hanging => 7.6f, LampKind.Fire => 7.8f, LampKind.Standing => 6.5f, _ => 6f };
                Lamps[i] = new Vector4(l.At.x, l.At.y, l.At.z, reach);
                var r = House.Rooms[(int)l.Room];
                Rooms[i] = new Vector4(r.Min.x, r.Min.y, r.Max.x, r.Max.y);
            }
            for (int i = 0; i < House.Windows.Length; i++) Windows[i] = new Vector4(House.Windows[i].Wall, House.Windows[i].Along, 1f, 0f);
        }

        static Vector3 Power(LampKind kind) => kind switch
        {
            LampKind.Chandelier => new Vector3(1f, 0.66f, 0.38f) * 7.5f,
            LampKind.Hanging => new Vector3(1f, 0.74f, 0.46f) * 5.2f,
            LampKind.Table => new Vector3(1f, 0.64f, 0.36f) * 2.6f,
            LampKind.Standing => new Vector3(1f, 0.64f, 0.36f) * 3.6f,
            LampKind.Sconce => new Vector3(1f, 0.62f, 0.33f) * 3.6f,
            _ => new Vector3(1f, 0.48f, 0.18f) * 5.5f,
        };

        /// <summary>A number that wanders about between -1 and 1.</summary>
        public static float Waver(float t, float seed) => (Mathf.Sin(t * 1.7f + seed * 5.1f) + Mathf.Sin(t * 2.9f + seed * 11.3f) * 0.7f + Mathf.Sin(t * 5.3f + seed * 3.7f) * 0.4f) / 2.1f;

        /// <summary>How hard the lightning is flashing, 0 to 1: a few quick ones, then a last glow.</summary>
        public static float Bolt(float flash)
        {
            if (flash <= 0f) return 0f;
            float t = Rules.LightningTime - flash;
            float a = Mathf.Exp(-t * 16f), b = t > 0.13f ? Mathf.Exp(-(t - 0.13f) * 9f) : 0f, c = t > 0.34f ? 0.7f * Mathf.Exp(-(t - 0.34f) * 10f) : 0f;
            return Mathf.Clamp01(Mathf.Max(a, Mathf.Max(b, c)) * Mathf.Clamp01(flash * 8f));
        }

        /// <summary>
        /// Works it all out. candles: where the players' flames are. there: how much of it there is to cast a shadow (it's
        /// always 1, except when it's not in the house).
        /// </summary>
        public void Set(CurseState s, Vector3 candle0, Vector3 candle1, float there = 1f)
        {
            float t = s.Time, dt = last < 0f ? 10f : Mathf.Clamp(t - last, 0f, 0.5f), bolt = Bolt(s.Flash);
            last = t;
            var it = new Vector2(s.It.x, s.It.y);
            for (int i = 0; i < House.Lamps.Length; i++)
            {
                var l = House.Lamps[i];
                // They die down as it comes near. That's all the other player gets to see of it.
                float far = (new Vector2(l.At.x, l.At.z) - it).magnitude, want = Mathf.Lerp(0.035f, 1f, Mathf.SmoothStep(0f, 1f, (far - 2.4f) / 3.2f));
                if (there <= 0f) want = 1f;
                if (s.Outcome != 0) want *= 0.35f;
                steady[i] = Mathf.Lerp(steady[i], want, 1f - Mathf.Exp(-dt * (want < steady[i] ? 5f : 1.6f)));
                float w = steady[i], shake = 4f * w * (1f - w), flicker = 1f + 0.05f * Waver(t * 3f, i) + (l.Kind == LampKind.Fire ? 0.16f * Waver(t * 4.5f, i + 0.5f) : 0f);
                if (shake > 0.15f) flicker *= 1f - shake * 0.55f * Mathf.Clamp01(Waver(t * 9f, i * 1.7f) * 2.5f);
                Burning[i] = w * flicker;
                var p = Power(l.Kind) * Burning[i];
                Lights[i] = new Vector4(p.x, p.y, p.z, Burning[i]);
            }
            for (int i = 0; i < House.Doors.Length; i++) Set(ref Doors[i / 4], i % 4, Mathf.Clamp01(1.05f - s.Shut[i] * 1.1f));

            for (int i = 0; i < 2; i++)
            {
                var at = i == 0 ? candle0 : candle1;
                bool cursed = s.Holder == i;
                Candles[i] = new Vector4(at.x, at.y, at.z, Shade.CandleReach);
                float gap = (s.Bodies[i].At - it).magnitude, fear = Mathf.Clamp01(1.3f - gap / 5f) * there;
                float bright = (1f + 0.10f * Waver(t * 5f, i + 7f)) * (1f - fear * (0.35f + 0.4f * Mathf.Clamp01(Waver(t * 11f, i + 3f) * 2f)));
                // It goes out for a moment when the curse comes over, and flares up in the other colour.
                if (s.Passes > 0 && s.Held < 0.8f) bright *= s.Held < 0.12f ? 2.2f : Mathf.Clamp01((s.Held - 0.05f) * 1.6f);
                var p = (cursed ? Ghost * 2.7f : Warm * 2.9f) * bright;
                CandleLights[i] = new Vector4(p.x, p.y, p.z, bright);
                Shade.Look(at, s.Shut, Rays, i);
                Bodies[i] = new Vector4(s.Bodies[i].At.x, s.Bodies[i].At.y, 0.21f, 1.78f);
            }
            Bodies[2] = new Vector4(s.It.x, s.It.y, 0.2f, there > 0f ? 2.3f : 0f);

            float moon = 0.42f + bolt * 9f;
            Moon = new Vector4(0.42f * moon, 0.60f * moon, 1f * moon, bolt);
            Air = new Vector4(0.0022f + 0.010f * bolt, 0.0030f + 0.013f * bolt, 0.0052f + 0.02f * bolt, 0.045f);
            Clock = new Vector4(t, 12f - s.Clock / 3600f, 0f, 0f);
        }

        static void Set(ref Vector4 v, int i, float to)
        {
            if (i == 0) v.x = to; else if (i == 1) v.y = to; else if (i == 2) v.z = to; else v.w = to;
        }
    }
}
