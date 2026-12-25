using UnityEngine;
using Wire.Sim;

namespace Wire
{
    /// <summary>
    /// How the rope hangs: it sags a little by itself, gives under whoever stands on it, bounces, and swings aside. The shader
    /// bends the model of it by the same sums (RopeAt in Wire.cginc): change both.
    /// </summary>
    public sealed class WireRope
    {
        public const float Half = Rules.Length * 0.5f + 0.05f, Radius = 0.027f;
        const float Gives = 0.27f;

        /// <summary>For each player: where they stand on it (z), how far it's down there (y), and how far aside (x).</summary>
        public readonly Vector3[] Load = new Vector3[2];
        public float Time;
        readonly Vector2[] going = new Vector2[2];

        /// <summary>How high it is under each, over how high it would hang: what the feet and the ears notice.</summary>
        public float Moving(int who) => going[who].magnitude;

        static float Tent(float z, float at)
        {
            float up = (z + Half) / Mathf.Max(at + Half, 0.01f), down = (Half - z) / Mathf.Max(Half - at, 0.01f);
            const float k = 0.03f;
            float t = Mathf.Clamp01(0.5f + 0.5f * (down - up) / k);
            return Mathf.Clamp01(Mathf.Lerp(down, up, t) - k * t * (1f - t));
        }

        /// <summary>The middle of the rope, that far along z.</summary>
        public Vector3 At(float z)
        {
            float s = Mathf.Clamp01(Mathf.Abs(z) / Half), a = Tent(z, Load[0].z), b = Tent(z, Load[1].z), free = 1f - s * s;
            return new Vector3(Load[0].x * a + Load[1].x * b + 0.012f * free * Mathf.Sin(Time * 2.3f + z * 0.9f), -0.10f * free + Load[0].y * a + Load[1].y * b, z);
        }

        public void Kick(int who, float x, float y) => going[who] += new Vector2(x, y);

        /// <summary>Moves it on. Whoever has fallen off no longer weighs on it, and it flies up.</summary>
        public void Update(WireState s, float dt)
        {
            Time = s.Time;
            for (int i = 0; i < 2; i++)
            {
                var w = s.Walkers[i];
                float z = Mathf.Clamp(s.Spot(i), -Half + 0.05f, Half - 0.05f), apart = (Half - z) * (Half + z) / (Half * Half);
                var want = w.Up ? new Vector2(-Mathf.Sin(w.Lean * Mathf.Deg2Rad) * 0.11f * WireSim.Way(i) * apart, -Gives * apart) : Vector2.zero;
                var at = new Vector2(Load[i].x, Load[i].y);
                if (dt <= 0f && s.Time <= 0f) at = want; // the start of a round
                for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.005f)
                {
                    float step = Mathf.Min(left, 0.005f);
                    going[i] += ((want - at) * 170f - going[i] * (w.Up ? 7f : 4f)) * step;
                    at += going[i] * step;
                }
                Load[i] = new Vector3(at.x, at.y, z);
            }
        }
    }
}
