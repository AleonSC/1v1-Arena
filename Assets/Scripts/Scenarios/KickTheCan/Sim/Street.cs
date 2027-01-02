using UnityEngine;

namespace Tin.Sim
{
    /// <summary>The street, and what stands on it. Art/KickTheCan/street.py builds the same places: move something in both.</summary>
    public static class Street
    {
        /// <summary>The can stays between the kerbs and the fences at both ends. The two of them can also use the pavement.</summary>
        public const float Kerb = 5.2f, End = 13f, Walk = 6.2f;

        public struct Thing { public Vector2 At, Half; public float High; public bool Round; }

        /// <summary>A station wagon at the kerb, two dustbins, a hydrant and a cardboard box somebody left.</summary>
        public static readonly Thing[] Things =
        {
            new Thing { At = new Vector2(4.25f, 5.2f), Half = new Vector2(0.86f, 2.1f), High = 1.35f },
            new Thing { At = new Vector2(-4.7f, 3.4f), Half = new Vector2(0.36f, 0.36f), High = 1.1f, Round = true },
            new Thing { At = new Vector2(-4.85f, 4.3f), Half = new Vector2(0.36f, 0.36f), High = 1.1f, Round = true },
            new Thing { At = new Vector2(4.75f, -4.6f), Half = new Vector2(0.22f, 0.22f), High = 0.8f, Round = true },
            new Thing { At = new Vector2(-4.4f, -7.2f), Half = new Vector2(0.5f, 0.4f), High = 0.62f },
        };

        /// <summary>Pushes a circle at `at` out of all of them. How: which way, or zero if it touched nothing.</summary>
        public static Vector2 Out(ref Vector2 at, float radius, float low)
        {
            var how = Vector2.zero;
            foreach (var t in Things)
            {
                if (low > t.High) continue;
                Vector2 d = at - t.At;
                if (t.Round)
                {
                    float far = d.magnitude, need = radius + t.Half.x;
                    if (far >= need) continue;
                    how = far > 0.001f ? d / far : Vector2.right;
                    at = t.At + how * need;
                }
                else
                {
                    var on = new Vector2(Mathf.Clamp(d.x, -t.Half.x, t.Half.x), Mathf.Clamp(d.y, -t.Half.y, t.Half.y));
                    var off = d - on;
                    float far = off.magnitude;
                    if (far >= radius) continue;
                    if (far > 0.001f) { how = off / far; at = t.At + on + how * radius; }
                    else
                    {
                        // Inside: out by the nearest side
                        float x = t.Half.x - Mathf.Abs(d.x), y = t.Half.y - Mathf.Abs(d.y);
                        how = x < y ? new Vector2(d.x < 0f ? -1f : 1f, 0f) : new Vector2(0f, d.y < 0f ? -1f : 1f);
                        at += how * ((x < y ? x : y) + radius);
                    }
                }
            }
            return how;
        }
    }
}
