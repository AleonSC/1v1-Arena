using Foresight;
using UnityEngine;

namespace Rabbit.Sim
{
    /// <summary>What can be in the way. In RabbitWall.shader they have the same numbers.</summary>
    public enum Kind { Hand, Keyhole, Doors, Fan, Bars, Heart }

    /// <summary>
    /// Something in the way: flat, right across the hole, and always moving. Its shape is a distance: below 0 it is solid, above it there
    /// is that much room. The picture has the same shapes written down once more, in Rabbit.cginc: Tools/RabbitPress/shapes.js compares the two.
    /// </summary>
    public struct Wall
    {
        /// <summary>How deep it is.</summary>
        public float Depth;
        public Kind Kind;
        /// <summary>What makes it different from others of its kind. A: how wide, or how many. B: how quickly it moves, below 0 the other way round. C: where it started.</summary>
        public float A, B, C;
        /// <summary>Which one it is, from 0.</summary>
        public int Number;
        /// <summary>Where the two of them went right through it.</summary>
        public bool Red, Blue;
        public Vector2 RedAt, BlueAt;

        const float Round = Mathf.PI * 2f;

        static Vector2 Turn(Vector2 p, float by) { float c = Mathf.Cos(by), s = Mathf.Sin(by); return new Vector2(c * p.x + s * p.y, c * p.y - s * p.x); }
        static float Box(Vector2 p, float w, float h)
        {
            float x = Mathf.Abs(p.x) - w, y = Mathf.Abs(p.y) - h;
            return new Vector2(Mathf.Max(x, 0f), Mathf.Max(y, 0f)).magnitude + Mathf.Min(Mathf.Max(x, y), 0f);
        }

        /// <summary>How much room there is at p, at this time, without the holes anybody has made.</summary>
        public static float Shape(Kind kind, Vector2 p, float a, float b, float c, float t)
        {
            float r = p.magnitude;
            switch (kind)
            {
                case Kind.Hand: // of a clock, sweeping round
                {
                    p = Turn(p, t * b + c);
                    float d = Mathf.Min(Box(p - new Vector2(a * 0.5f, 0f), a * 0.5f + 0.2f, 1.25f), Box(p + new Vector2(1.8f, 0f), 2.2f, 0.9f));
                    return Mathf.Min(d, r - 2.2f);
                }
                case Kind.Keyhole: // swinging, on its way round
                {
                    float at = c + t * b * 0.6f;
                    var q = Turn(p - new Vector2(Mathf.Cos(at), Mathf.Sin(at)) * 3.4f, Mathf.Sin(t * b) * a);
                    float y = q.y + 1.9f;
                    return -Mathf.Min((q - new Vector2(0f, 1.5f)).magnitude - 2.7f, Mathf.Max(Mathf.Abs(q.x) - 1.55f + y * 0.25f, Mathf.Abs(y) - 2.6f));
                }
                case Kind.Doors: // a gap that slides from side to side while it turns
                    p = Turn(p, c + t * b * 0.25f);
                    return 2.35f - Mathf.Abs(p.x - Mathf.Sin(t * b) * a);
                case Kind.Fan: // a wheel with a blades, half as wide as what's between them
                {
                    p = Turn(p, t * b + c);
                    float s = Round / a, w = Mathf.Repeat(Mathf.Atan2(p.y, p.x) + s * 0.5f, s) - s * 0.5f;
                    return Mathf.Min((Mathf.Abs(w) - s * 0.23f) * r * 0.9f, r - 1.6f);
                }
                case Kind.Bars: // a row of cards going past
                    p = Turn(p, c);
                    return Mathf.Abs(Mathf.Repeat(p.x + t * b * 2f + a * 0.5f, a) - a * 0.5f) - a * 0.23f;
                default: // a hole that beats like a heart, and wanders
                {
                    float at = c + t * b * 0.5f, beat = Mathf.Sin(t * Mathf.Abs(b) * 1.7f + c), size = a * (1f + 0.26f * beat);
                    var q = Turn(p - new Vector2(Mathf.Cos(at), Mathf.Sin(at)) * 3.6f, Mathf.Sin(t * b * 0.8f) * 0.35f) / size + new Vector2(0f, 0.55f);
                    q.x = Mathf.Abs(q.x);
                    if (q.x + q.y > 1f) return (Mathf.Sqrt(2f) * 0.25f - (q - new Vector2(0.25f, 0.75f)).magnitude) * size;
                    float k = 0.5f * Mathf.Max(q.x + q.y, 0f), d = Mathf.Min((q - new Vector2(0f, 1f)).sqrMagnitude, (q - new Vector2(k, k)).sqrMagnitude);
                    return -Mathf.Sqrt(d) * Mathf.Sign(q.x - q.y) * size;
                }
            }
        }

        /// <summary>How much room there is at p. Whoever has made a hole in it has made it for both.</summary>
        public float Room(Vector2 p, float t)
        {
            float d = Shape(Kind, p, A, B, C, t);
            if (Red) d = Mathf.Max(d, Rules.Hole - (p - RedAt).magnitude);
            if (Blue) d = Mathf.Max(d, Rules.Hole - (p - BlueAt).magnitude);
            return d;
        }

        public void Break(int who, Vector2 at) { if (who == 0) { Red = true; RedAt = at; } else { Blue = true; BlueAt = at; } }

        public void Sync(Tape t)
        {
            int all = (int)Kind | Number << 3;
            t.Do(ref all); t.Do(ref Depth); t.Do(ref A); t.Do(ref B); t.Do(ref C);
            Kind = (Kind)Mathf.Min(all & 7, (int)Kind.Heart); Number = all >> 3;
            t.Open();
            t.Rare(ref Red); t.Rare(ref Blue); t.Rare(ref RedAt); t.Rare(ref BlueAt);
            t.Close();
        }

        /// <summary>A new one: gentle at the top, quicker further down. The first few show one kind each.</summary>
        public static Wall Of(Dice dice, int number, float depth, Kind last)
        {
            const int kinds = (int)Kind.Heart + 1;
            float Any() => (float)dice.NextDouble();
            float hard = Rules.Hard(depth);
            int kind = dice.Next(kinds - 1);
            if (kind >= (int)last) kind++; // never the same twice
            if (number < kinds) kind = number;
            float quick = (0.45f + 1.15f * hard) * (0.8f + 0.4f * Any()) * (dice.Next(2) == 0 ? -1f : 1f), start = Any() * Round;
            var w = new Wall { Kind = (Kind)kind, Depth = depth, Number = number, C = start };
            switch (w.Kind)
            {
                case Kind.Hand: w.A = 8.6f; w.B = quick * 1.25f; break;
                case Kind.Keyhole: w.A = 0.6f; w.B = quick * 0.95f; break;
                case Kind.Doors: w.A = 4.6f; w.B = quick * 1.15f; break;
                case Kind.Fan: w.A = hard < 0.25f ? 2f : 3f; w.B = quick * 0.75f; break;
                case Kind.Bars: w.A = 7.6f; w.B = quick * 1.15f; break;
                default: w.A = 5.6f; w.B = quick * 0.95f; break;
            }
            return w;
        }
    }
}
