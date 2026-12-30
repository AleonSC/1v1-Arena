using UnityEngine;

namespace Rip.Sim
{
    /// <summary>
    /// The camera during a fight. Mostly it looks over the whole place from the front, with both players on their ledges; when a
    /// shout decides something it cuts in low and close, and now and then it looks down from higher up. It never crosses to the far
    /// side: whoever is on the left stays there. Plain numbers, so that the tests can check nobody is ever out of the picture.
    /// </summary>
    public sealed class Shots
    {
        public enum Shot : byte { Field, Low, High }

        struct Angle
        {
            /// <summary>Degrees: round from the front, up from the floor, how open the lens is, how far it is tipped, and round per second.</summary>
            public float Round, Up, Fov, Roll, Drift;
            /// <summary>How near it comes and how far it goes, and how much room it leaves round the blades.</summary>
            public float Near, Far, Room;
            /// <summary>Seconds.</summary>
            public float For;
        }

        static readonly Angle[] Angles =
        {
            new Angle { Round = 3f, Up = 17f, Fov = 34f, Roll = 0f, Drift = 0.8f, Near = 14.2f, Far = 21f, Room = 1.1f, For = 9f },
            new Angle { Round = 21f, Up = 9f, Fov = 44f, Roll = 4f, Drift = 5f, Near = 5.4f, Far = 17f, Room = 1.3f, For = 2.3f },
            new Angle { Round = 14f, Up = 33f, Fov = 38f, Roll = 3f, Drift = 3f, Near = 11f, Far = 19f, Room = 1.2f, For = 3.6f },
        };

        /// <summary>How far round it may go: further on there is a cliff in the way.</summary>
        const float MostRound = 36f;

        public Vector3 Eye { get; private set; }
        public Vector3 Look { get; private set; }
        public float Fov { get; private set; }
        public float Roll { get; private set; }
        public Shot Now { get; private set; }

        int side = 1;
        float age, punch, far, open;
        bool cut;
        Vector3 aim;
        Vector2 aside;

        /// <summary>The bottom corner that the player's keys lie over, as a share of the picture's width (below 0: on the left) and height. No blade goes behind them.</summary>
        public Vector2 Keys;

        /// <summary>Where the camera has been until now, to go on from there without a cut.</summary>
        public void From(Vector3 eye, Vector3 look, float fov) { Eye = eye; Look = aim = look; Fov = open = fov; aside = default; Roll = 0f; age = 0f; cut = false; Now = Shot.Field; far = (eye - look).magnitude; }

        /// <summary>A blow this hard, 0 to 1: the lens jumps in.</summary>
        public void Hit(float hard) => punch = Mathf.Max(punch, hard);

        /// <summary>Something has been decided: in close, from the other side than the last time.</summary>
        public void Strike() { To(Shot.Low); punch = 1f; }

        /// <summary>Back to the whole of it.</summary>
        public void Back() { if (Now != Shot.Field) To(Shot.Field); }

        void To(Shot shot) { Now = shot; side = -side; age = 0f; cut = true; }

        /// <summary>
        /// a and b: the two blades. more: what stands above them, 0 to 1, to leave room for. wide: how much wider than high the picture is.
        /// still: how fast time goes, 0 while everything waits.
        /// </summary>
        public void Update(Ground ground, Vector3 a, Vector3 b, float more, float wide, float dt, float still = 1f)
        {
            age += dt * still;
            punch = Mathf.MoveTowards(punch, 0f, dt * 3.5f);
            if (age > Angles[(int)Now].For) To(Now == Shot.Field ? Shot.High : Shot.Field);
            var s = Angles[(int)Now];
            var mid = (a + b) * 0.5f;
            var look = Now == Shot.Field ? new Vector3(mid.x * 0.25f, 2.5f + 0.2f * more, 0.9f + mid.z * 0.3f) : mid + Vector3.up * (0.45f + more * 0.75f);
            float round = side * Mathf.Min(MostRound, s.Round + s.Drift * age);

            float to = Fit(look, round, s, a, b, more, wide);
            if (Now == Shot.Field) to = Mathf.Min(s.Far, Mathf.Max(to, Mathf.Max(Whole(ground.Stand(0), look, round, s, wide), Whole(ground.Stand(1), look, round, s, wide))));
            // Back at once when they fly apart, but in again slowly, or every bounce would pump the picture.
            far = cut ? to : Mathf.Lerp(far, to, 1f - Mathf.Exp((to > far ? -8f : -1f) * dt));
            var eye = Over(ground, look, far, round, s.Up, a, b);

            float k = cut ? 1f : 1f - Mathf.Exp(-5f * dt), quick = cut ? 1f : 1f - Mathf.Exp((Now == Shot.Field ? -4f : -9f) * dt);
            Eye = Vector3.Lerp(Eye, eye, k); aim = Vector3.Lerp(aim, look, quick);
            open = Mathf.Lerp(open, s.Fov, k); Roll = Mathf.Lerp(Roll, side * s.Roll, k);

            // Out from behind the keys: the lens opens a little and turns towards them, so whatever was at the other edge stays there.
            float high = Mathf.Tan(open * 0.5f * Mathf.Deg2Rad), deep = (aim - Eye).magnitude;
            Vector3 ahead = (aim - Eye) / deep, right = Vector3.Cross(Vector3.up, ahead).normalized, up = Vector3.Cross(ahead, right);
            aside = Vector2.Lerp(aside, Behind(a, b, ahead, right, up, high, wide), cut ? 1f : 1f - Mathf.Exp(-7f * dt));
            cut = false;
            Look = aim + (right * aside.x * wide - up * aside.y) * high * deep;
            Fov = 2f * Mathf.Rad2Deg * Mathf.Atan(high * (1f + Mathf.Abs(aside.x) + aside.y));
        }

        /// <summary>How far the picture has to go over, or else up, for no blade to be behind the keys: whichever is less. In halves of it.</summary>
        Vector2 Behind(Vector3 a, Vector3 b, Vector3 ahead, Vector3 right, Vector3 up, float high, float wide)
        {
            if (Keys.x == 0f) return default;
            const float size = 0.8f; // a blade and the ring round it
            float way = Mathf.Sign(Keys.x), over = 0f, rise = 0f;
            float roll = Roll * Mathf.Deg2Rad;
            for (int i = 0; i < 2; i++)
            {
                var d = (i == 0 ? a : b) - Eye;
                float z = Mathf.Max(1f, Vector3.Dot(d, ahead)) * high, x0 = Vector3.Dot(d, right), y0 = Vector3.Dot(d, up), room = size / z;
                // As it is on the tipped picture.
                float x = (x0 * Mathf.Cos(roll) + y0 * Mathf.Sin(roll)) / (z * wide) * way, y = (x0 * Mathf.Sin(roll) - y0 * Mathf.Cos(roll)) / z;
                float across = 1f - 2f * Mathf.Abs(Keys.x) - room / wide, down = 1f - 2f * Keys.y - room * 0.7f;
                if (x <= across || y <= down) continue;
                over = Mathf.Max(over, (x - across) / (1f + across)); rise = Mathf.Max(rise, (y - down) / (1f + down));
            }
            return over <= rise ? new Vector2(over * way, 0f) : new Vector2(0f, rise);
        }

        /// <summary>What the lens shows: a little less for a moment after a blow.</summary>
        public float Lens => Fov * (1f - 0.07f * punch * punch);

        static Vector3 Way(float round, float up)
        {
            float turn = round * Mathf.Deg2Rad, rise = up * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(turn) * Mathf.Cos(rise), Mathf.Sin(rise), -Mathf.Cos(turn) * Mathf.Cos(rise));
        }

        /// <summary>How far back it takes to have both in the picture.</summary>
        static float Fit(Vector3 look, float round, in Angle s, Vector3 a, Vector3 b, float more, float wide)
        {
            Vector3 back = Way(round, s.Up), right = Vector3.Cross(Vector3.up, -back).normalized, up = Vector3.Cross(-back, right);
            float high = Mathf.Tan(s.Fov * 0.5f * Mathf.Deg2Rad), broad = high * wide, to = s.Near;
            for (int i = 0; i < 2; i++)
            {
                var d = (i == 0 ? a : b) - look;
                float x = Mathf.Abs(Vector3.Dot(d, right)) + s.Room + more * 0.5f, y = Vector3.Dot(d, up), z = Vector3.Dot(d, back);
                y = Mathf.Max(-y + s.Room * 0.6f, y + s.Room * 0.8f + more * 1.7f);
                to = Mathf.Max(to, Mathf.Max(x / broad, y / high) + z);
            }
            return Mathf.Min(to, s.Far);
        }

        /// <summary>And how far for somebody up on a ledge, head to toe, below what is written along the top.</summary>
        static float Whole(Vector3 feet, Vector3 look, float round, in Angle s, float wide)
        {
            Vector3 back = Way(round, s.Up), right = Vector3.Cross(Vector3.up, -back).normalized, up = Vector3.Cross(-back, right), d = feet + Vector3.up * 1.95f - look;
            float high = Mathf.Tan(s.Fov * 0.5f * Mathf.Deg2Rad);
            return Mathf.Max((Mathf.Abs(Vector3.Dot(d, right)) + 0.75f) / (high * wide), Vector3.Dot(d, up) / (high * 0.70f)) + Vector3.Dot(d, back);
        }

        /// <summary>A place to look from: as low as asked, or as much higher as it takes to see both over the rim.</summary>
        public static Vector3 Over(Ground ground, Vector3 look, float far, float round, float up, Vector3 a, Vector3 b)
        {
            for (; ; up += 2f)
            {
                var eye = look + Way(round, up) * far;
                if (up >= 60f) return eye;
                if (eye.y > ground.Height(Mathf.Min(new Vector2(eye.x, eye.z).magnitude, Ground.Edge)) + 0.9f && Sees(ground, eye, a) && Sees(ground, eye, b)) return eye;
            }
        }

        /// <summary>Whether the floor in between, which rises towards the rim, leaves the upper half of a blade here to be seen.</summary>
        public static bool Sees(Ground ground, Vector3 eye, Vector3 blade)
        {
            const float rim = 0.5f; // what stands round the bowl on the side of the camera: see front() in Art/Ripcord/places.py
            Vector3 from = blade + Vector3.up * 0.25f, way = eye - from;
            float across = new Vector2(way.x, way.z).magnitude;
            for (float d = 0.5f; d < across; d += 0.5f)
            {
                var at = from + way * (d / across);
                float r = new Vector2(at.x, at.z).magnitude;
                if (r > Ground.Edge + 5f) return true;
                if (at.y < ground.Height(Mathf.Min(r, Ground.Edge)) + (r > Ground.Edge && !ground.Gap(new Vector2(at.x, at.z), 0f) ? rim : 0f)) return false;
            }
            return true;
        }
    }
}
