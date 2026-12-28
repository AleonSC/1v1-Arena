using UnityEngine;

namespace Rip.Sim
{
    /// <summary>
    /// The camera during a fight. It cuts between a few angles, on a hard hit if there is one, and never crosses to the far side
    /// of the dish: whoever is on the left stays there. Plain numbers, so that the tests can check nobody is ever out of the picture.
    /// </summary>
    public sealed class Shots
    {
        public enum Shot : byte { Low, Wide, Top, Close }

        struct Angle
        {
            /// <summary>Degrees: round the dish from the front, up from the floor, how open the lens is, how far it is tipped, and round per second.</summary>
            public float Round, Up, Fov, Roll, Drift;
        }

        static readonly Angle[] Angles =
        {
            new Angle { Round = 34f, Up = 17f, Fov = 54f, Roll = 5f, Drift = 7f },
            new Angle { Round = 8f, Up = 42f, Fov = 40f, Roll = 0f, Drift = 3f },
            new Angle { Round = 12f, Up = 70f, Fov = 46f, Roll = 9f, Drift = 9f },
            new Angle { Round = 20f, Up = 27f, Fov = 34f, Roll = 3f, Drift = 5f },
        };
        static readonly Shot[] Order = { Shot.Low, Shot.Close, Shot.Top, Shot.Low, Shot.Wide, Shot.Close, Shot.Low, Shot.Top };

        /// <summary>How far round it may go. The hall has no seats in front of the dish, so further on there is nothing to see.</summary>
        const float MostRound = 50f;
        /// <summary>The top of the wall with a little to spare, and where that stands furthest out.</summary>
        const float LipHigh = 2.1f, LipFar = 4.7f;

        public Vector3 Eye { get; private set; }
        public Vector3 Look { get; private set; }
        public float Fov { get; private set; }
        public float Roll { get; private set; }
        public Shot Now => Order[count % Order.Length];

        int count, side = 1;
        float age, punch, room;
        bool cut;

        /// <summary>Where the camera has been until now, to go on from there without a cut.</summary>
        public void From(Vector3 eye, Vector3 look, float fov) { Eye = eye; Look = look; Fov = fov; Roll = 0f; age = 0f; cut = false; }

        /// <summary>A blow this hard, 0 to 1. The lens jumps in, and it may be time for another angle.</summary>
        public void Hit(float hard, bool opening)
        {
            punch = Mathf.Max(punch, hard);
            if (hard > 0.55f && age > (opening ? 1.3f : 2f)) Cut();
        }

        /// <summary>To the next angle, from the other side.</summary>
        public void Cut() { count++; side = -side; age = 0f; cut = true; }

        /// <summary>a and b: the two blades. more: what stands above them, to leave room for. narrow: how much further back a narrow window needs it.</summary>
        public void Update(Vector3 a, Vector3 b, float more, bool opening, float narrow, float dt)
        {
            age += dt;
            punch = Mathf.MoveTowards(punch, 0f, dt * 3.5f);
            if (age > (opening ? 2.6f : 4.4f)) Cut();
            var s = Angles[(int)Now];
            // Back at once when they fly apart, but in again slowly, or every bounce would pump the picture.
            float apart = (a - b).magnitude;
            room = cut ? apart : Mathf.Lerp(room, apart, 1f - Mathf.Exp((apart > room ? -9f : -1f) * dt));
            var look = (a + b) * 0.5f + Vector3.up * (0.3f + more * 0.35f);
            float far = ((room * 0.5f + 0.95f + more * 0.3f) / Mathf.Tan(s.Fov * 0.5f * Mathf.Deg2Rad) + room * 0.35f) * narrow;
            float round = side * Mathf.Min(MostRound, s.Round + s.Drift * age);
            var eye = Over(look, far, round, s.Up, a, b);

            float k = cut ? 1f : 1f - Mathf.Exp(-6f * dt), quick = cut ? 1f : 1f - Mathf.Exp(-9f * dt);
            cut = false;
            Eye = Vector3.Lerp(Eye, eye, k); Look = Vector3.Lerp(Look, look, quick);
            Fov = Mathf.Lerp(Fov, s.Fov, k); Roll = Mathf.Lerp(Roll, side * s.Roll, k);
        }

        /// <summary>What the lens shows: a little less for a moment after a blow.</summary>
        public float Lens => Fov * (1f - 0.09f * punch * punch);

        /// <summary>A place to look from: as low as asked, or as much higher as it takes to see both over the wall.</summary>
        public static Vector3 Over(Vector3 look, float far, float round, float up, Vector3 a, Vector3 b)
        {
            float turn = round * Mathf.Deg2Rad;
            for (; ; up += 2f)
            {
                float flat = Mathf.Cos(up * Mathf.Deg2Rad) * far;
                var eye = look + new Vector3(Mathf.Sin(turn) * flat, Mathf.Sin(up * Mathf.Deg2Rad) * far, -Mathf.Cos(turn) * flat);
                if (up >= 74f) return eye;
                float r = new Vector2(eye.x, eye.z).magnitude;
                if (eye.y > Dish.Height(Mathf.Min(r, Dish.Wall)) + 0.8f && Sees(eye, a) && Sees(eye, b)) return eye;
            }
        }

        /// <summary>Whether the wall leaves the upper half of a blade here to be seen.</summary>
        public static bool Sees(Vector3 eye, Vector3 blade)
        {
            Vector2 from = new Vector2(blade.x, blade.z), to = new Vector2(eye.x, eye.z), way = to - from;
            if (to.magnitude <= Dish.Wall) return eye.y > 0f;
            if (from.magnitude >= LipFar) return true; // out of the dish already
            // Where the line to the eye crosses the outer edge of the wall.
            float aa = Vector2.Dot(way, way), bb = Vector2.Dot(from, way), cc = Vector2.Dot(from, from) - LipFar * LipFar;
            float k = (-bb + Mathf.Sqrt(bb * bb - aa * cc)) / aa;
            return Mathf.Lerp(blade.y + 0.3f, eye.y, k) > LipHigh;
        }
    }
}
