using System.Collections.Generic;
using UnityEngine;

namespace Buzz.Sim
{
    /// <summary>What moves about the house.</summary>
    public enum Kind { Train, Pendulum, Wheel, Paw, Toast, Fan, Bauble, Drip }

    /// <summary>One solid piece of something that moves, as it is right now: a rod with round ends, a box or a flat disc.</summary>
    public struct Thing
    {
        public enum Shape { Rod, Box, Disc }

        public Kind Kind;
        public Shape Is;
        /// <summary>Rod: its ends. Box and disc: A is the middle.</summary>
        public Vector3 A, B;
        /// <summary>Box: its own directions. Disc: Z is its axle.</summary>
        public Vector3 X, Y, Z;
        /// <summary>Box: half its size. Disc: x is its radius, z half its thickness. Rod: x is its radius.</summary>
        public Vector3 Half;
        /// <summary>It goes this way, and turns round Pivot: radians a second, along the axle.</summary>
        public Vector3 Going, Spin, Pivot;

        public Vector3 GoingAt(Vector3 p) => Going + Vector3.Cross(Spin, p - Pivot);

        /// <summary>How far p is from its surface, less than 0 inside, and the way out.</summary>
        public float Far(Vector3 p, out Vector3 away)
        {
            if (Is == Shape.Rod)
            {
                var ab = B - A;
                float t = Mathf.Clamp01(Vector3.Dot(p - A, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                away = p - (A + ab * t);
                float m = away.magnitude;
                away = m > 1e-5f ? away / m : Vector3.up;
                return m - Half.x;
            }
            var d = p - A;
            if (Is == Shape.Disc)
            {
                float up = Vector3.Dot(d, Z);
                var flat = d - Z * up;
                float r = flat.magnitude;
                var out_ = r > 1e-5f ? flat / r : Vector3.Cross(Z, Mathf.Abs(Z.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                return Corner(r - Half.x, out_, Mathf.Abs(up) - Half.z, up < 0f ? -Z : Z, out away);
            }
            float x = Vector3.Dot(d, X), y = Vector3.Dot(d, Y), z = Vector3.Dot(d, Z);
            float ax = Mathf.Abs(x) - Half.x, ay = Mathf.Abs(y) - Half.y, az = Mathf.Abs(z) - Half.z;
            if (ax <= 0f && ay <= 0f && az <= 0f)
            {
                if (ax >= ay && ax >= az) { away = x < 0f ? -X : X; return ax; }
                if (ay >= az) { away = y < 0f ? -Y : Y; return ay; }
                away = z < 0f ? -Z : Z; return az;
            }
            var o = X * (Mathf.Max(ax, 0f) * Mathf.Sign(x)) + Y * (Mathf.Max(ay, 0f) * Mathf.Sign(y)) + Z * (Mathf.Max(az, 0f) * Mathf.Sign(z));
            float far = o.magnitude;
            away = far > 1e-5f ? o / far : Y;
            return far;
        }

        static float Corner(float a, Vector3 aWay, float b, Vector3 bWay, out Vector3 away)
        {
            if (a <= 0f || b <= 0f)
            {
                away = a > b ? aWay : bWay;
                return Mathf.Max(a, b);
            }
            float m = Mathf.Sqrt(a * a + b * b);
            away = (aWay * a + bWay * b) / m;
            return m;
        }
    }

    /// <summary>The cat in front of the couch, and what its paw is up to.</summary>
    public struct Cat
    {
        /// <summary>Seconds since it began to reach for somebody; less than 0 while it waits to feel like it again.</summary>
        public float T;
        /// <summary>1: the paw comes from the left of the way they fly, -1: from the right.</summary>
        public int Side;
        public int Swats;
        public bool Busy => T > 0f;
        /// <summary>From lifting its paw to striking, to having it back.</summary>
        public const float Strike = 0.42f, Through = 0.68f, Over = 1.35f;
    }

    /// <summary>
    /// Where everything that moves is at any moment. All of it goes by the clock alone, but for the cat. The models are put in the same
    /// places by BuzzView, so change these numbers and the picture follows.
    /// </summary>
    public static class Things
    {
        // The toy railway: two straights and two bends.
        public const float TrackWest = 14f, TrackEast = 38f, TrackSouth = 20f, TrackNorth = 26f, TrainSpeed = 3.9f, TrainApart = 1.72f, TrainHigh = 0.75f;
        public const int Cars = 4;
        static float Bend => (TrackNorth - TrackSouth) / 2f;
        public static float TrackLength => 2f * (TrackEast - TrackWest) + 2f * Mathf.PI * Bend;

        /// <summary>A place on the track, from its south-east corner on: west first, then round by the north.</summary>
        public static Vector3 Track(float s, out Vector3 way)
        {
            float straight = TrackEast - TrackWest, r = Bend, half = Mathf.PI * r, mid = (TrackNorth + TrackSouth) / 2f;
            s = Mathf.Repeat(s, TrackLength);
            if (s < straight) { way = Vector3.left; return new Vector3(TrackEast - s, 0f, TrackSouth); }
            s -= straight;
            if (s < half) { float a = s / r; way = new Vector3(-Mathf.Cos(a), 0f, Mathf.Sin(a)); return new Vector3(TrackWest - Mathf.Sin(a) * r, 0f, mid - Mathf.Cos(a) * r); }
            s -= half;
            if (s < straight) { way = Vector3.right; return new Vector3(TrackWest + s, 0f, TrackNorth); }
            s -= straight;
            float b = s / r;
            way = new Vector3(Mathf.Cos(b), 0f, -Mathf.Sin(b));
            return new Vector3(TrackEast + Mathf.Sin(b) * r, 0f, mid + Mathf.Cos(b) * r);
        }

        /// <summary>Where a car is: 0 the engine, then what it pulls.</summary>
        public static Vector3 Car(int i, float t, out Vector3 way) => Track(8f + t * TrainSpeed - i * TrainApart, out way);

        // The grandfather clock.
        public static readonly Vector3 PendulumFrom = new Vector3(36f, 16.6f, 3.05f), WheelAt = new Vector3(36.75f, 17.0f, 3.75f);
        public const float PendulumLong = 8.5f, PendulumSwing = 9.5f, PendulumEvery = 2f, Bob = 0.78f, WheelWide = 2.15f, WheelTurn = 38f;
        public const int Spokes = 3;
        /// <summary>Degrees from hanging straight down, towards +x.</summary>
        public static float PendulumAngle(float t) => PendulumSwing * Mathf.Sin(t * 2f * Mathf.PI / PendulumEvery);
        public static float WheelAngle(float t) => Mathf.Repeat(t * WheelTurn, 360f);

        // The cat.
        public static readonly Vector3 Shoulder = new Vector3(19.6f, 0.85f, 14.6f);
        public const float PawBig = 0.40f, CatSees = 6.6f;
        /// <summary>How far along the course the paw strikes.</summary>
        public static readonly float PawS = Course.Near(new Vector3(19.4f, 0.8f, 7f), Course.Start(Area.Couch) + 9f, 8f);

        /// <summary>The middle of the paw.</summary>
        public static Vector3 Paw(in Cat cat)
        {
            var rest = new Vector3(19.0f, 0.40f, 12.9f);
            if (!cat.Busy) return rest;
            float t = cat.T, side = cat.Side;
            var ready = new Vector3(19.3f - side * 1.9f, 0.62f, 8.6f);
            var end = new Vector3(19.3f + side * 2.0f, 0.44f, 7.4f);
            if (t < Cat.Strike) return Vector3.Lerp(rest, ready, Smooth(t / (Cat.Strike * 0.8f)));
            if (t < Cat.Through)
            {
                float k = Smooth((t - Cat.Strike) / (Cat.Through - Cat.Strike));
                var p = Vector3.Lerp(ready, end, k);
                p.z -= 1.5f * Mathf.Sin(k * Mathf.PI); // in an arc, over to where they fly
                return p;
            }
            return Vector3.Lerp(end, rest, Smooth((t - Cat.Through) / (Cat.Over - Cat.Through)));
        }

        // The kitchen.
        public static readonly Vector3 Toaster = new Vector3(81.0f, 10.70f, 36.3f), Spout = new Vector3(87.2f, 11.85f, 24.6f);
        public const float ToastEvery = 3.4f, ToastUp = 0.62f, ToastHigh = 1.75f, ToastApart = 0.62f, ToastSize = 0.56f;
        public const float DripEvery = 0.85f, DripFrom = 11.75f, DripTo = 9.75f, DripSize = 0.10f, DripFall = 30f;
        /// <summary>How far the toast sticks out of the toaster. Its top is level with the slots at 0.</summary>
        public static float Toast(float t)
        {
            t = Mathf.Repeat(t, ToastEvery);
            if (t > ToastUp) return 0f;
            float k = t / ToastUp * 2f - 1f;
            return ToastHigh * (1f - k * k);
        }
        /// <summary>How far down the drop of coffee is; false while the next one gathers.</summary>
        public static bool Drip(float t, out Vector3 at)
        {
            t = Mathf.Repeat(t, DripEvery) - 0.3f;
            at = new Vector3(Spout.x, DripFrom - 0.5f * DripFall * t * t, Spout.z);
            return t > 0f && at.y > DripTo;
        }

        // The fan in the duct: it turns round x.
        public static readonly Vector3 Fan = new Vector3(48.5f, 27f, 31.2f);
        public const int Blades = 3;
        public const float BladeLong = 1.30f, BladeWide = 0.30f, FanHub = 0.30f, FanTurn = 78f;
        public static float FanAngle(float t) => Mathf.Repeat(t * FanTurn, 360f);

        // Baubles that hang from the tree on long threads, and swing.
        public const int Baubles = 3;
        public const float BaubleBig = 0.46f, Thread = 2.3f;
        static readonly (float into, float right)[] hung = { (9f, 0.35f), (19f, -0.2f), (31f, 0.3f) };
        /// <summary>Where it hangs from, and which way it swings.</summary>
        public static Vector3 Hook(int i, out Vector3 swing)
        {
            float s = Course.Start(Area.Tree) + hung[i].into;
            Course.Across(s, out swing, out _);
            return Course.At(s) + swing * hung[i].right + Vector3.up * Thread;
        }
        public static float BaubleAngle(int i, float t) => 19f * Mathf.Sin(t * (2.05f + 0.13f * i) + i * 2.1f);
        public static Vector3 BaubleAt(int i, float t)
        {
            var hook = Hook(i, out var swing);
            float a = BaubleAngle(i, t) * Mathf.Deg2Rad;
            return hook + (swing * Mathf.Sin(a) + Vector3.down * Mathf.Cos(a)) * Thread;
        }

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        const float Rad = Mathf.PI / 180f;

        /// <summary>Adds every piece that could be within reach of p at that moment.</summary>
        public static void Near(Vector3 p, float t, in Cat cat, List<Thing> list)
        {
            if (p.y < 4f && p.x < 44f && p.x > 9f && p.z > 15f && p.z < 30f)
                for (int i = 0; i < Cars; i++)
                {
                    var at = Car(i, t, out var way);
                    if ((at - p).sqrMagnitude > 16f) continue;
                    var side = Vector3.Cross(Vector3.up, way);
                    list.Add(new Thing { Kind = Kind.Train, Is = Thing.Shape.Box, A = at + Vector3.up * TrainHigh, X = side, Y = Vector3.up, Z = way, Half = new Vector3(0.44f, 0.50f, 0.72f), Going = way * TrainSpeed });
                    if (i == 0) list.Add(new Thing { Kind = Kind.Train, A = at + way * 0.42f + Vector3.up * 1.2f, B = at + way * 0.42f + Vector3.up * 1.42f, Half = new Vector3(0.14f, 0f, 0f), Going = way * TrainSpeed });
                }

            if ((p - PendulumFrom).sqrMagnitude < 170f && p.z < 7f)
            {
                float a = PendulumAngle(t) * Rad, w = PendulumSwing * Rad * 2f * Mathf.PI / PendulumEvery * Mathf.Cos(t * 2f * Mathf.PI / PendulumEvery);
                var bob = PendulumFrom + new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0f) * PendulumLong;
                var spin = new Vector3(0f, 0f, w);
                list.Add(new Thing { Kind = Kind.Pendulum, A = PendulumFrom, B = bob, Half = new Vector3(0.07f, 0f, 0f), Spin = spin, Pivot = PendulumFrom });
                list.Add(new Thing { Kind = Kind.Pendulum, Is = Thing.Shape.Disc, A = bob, Z = Vector3.forward, Half = new Vector3(Bob, 0f, 0.13f), Spin = spin, Pivot = PendulumFrom });

                var turn = new Vector3(0f, 0f, WheelTurn * Rad);
                list.Add(new Thing { Kind = Kind.Wheel, Is = Thing.Shape.Disc, A = WheelAt, Z = Vector3.forward, Half = new Vector3(0.36f, 0f, 0.14f), Spin = turn, Pivot = WheelAt });
                for (int i = 0; i < Spokes; i++)
                {
                    float b = (WheelAngle(t) + i * 360f / Spokes) * Rad;
                    list.Add(new Thing { Kind = Kind.Wheel, A = WheelAt, B = WheelAt + new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f) * WheelWide, Half = new Vector3(0.09f, 0f, 0f), Spin = turn, Pivot = WheelAt });
                }
                // The rim, in short pieces: only the nearest matters.
                var d = p - WheelAt; d.z = 0f;
                if (d.sqrMagnitude > 0.01f)
                {
                    d.Normalize();
                    var side = new Vector3(-d.y, d.x, 0f) * 0.3f;
                    list.Add(new Thing { Kind = Kind.Wheel, A = WheelAt + d * WheelWide - side, B = WheelAt + d * WheelWide + side, Half = new Vector3(0.15f, 0f, 0f), Spin = turn, Pivot = WheelAt });
                }
            }

            if (cat.Busy && p.y < 2.5f && (p - Shoulder).sqrMagnitude < 150f)
            {
                var now = Paw(cat); var soon = cat; soon.T += 0.01f;
                list.Add(new Thing { Kind = Kind.Paw, A = Vector3.Lerp(now, Shoulder, 0.18f), B = now, Half = new Vector3(PawBig, 0f, 0f), Going = (Paw(soon) - now) * 100f });
                list.Add(new Thing { Kind = Kind.Paw, A = Shoulder, B = now, Half = new Vector3(0.30f, 0f, 0f), Going = (Paw(soon) - now) * 50f });
            }

            if ((p - Toaster).sqrMagnitude < 25f)
            {
                float up = Toast(t), going = (Toast(t + 0.01f) - up) * 100f;
                if (up > 0.02f)
                    for (int i = 0; i < 2; i++)
                        list.Add(new Thing { Kind = Kind.Toast, Is = Thing.Shape.Box, A = Toaster + new Vector3(0f, up - ToastSize, (i - 0.5f) * ToastApart), X = Vector3.right, Y = Vector3.up, Z = Vector3.forward, Half = new Vector3(ToastSize, ToastSize, 0.09f), Going = Vector3.up * going });
            }

            if ((p - Fan).sqrMagnitude < 25f)
            {
                var turn = new Vector3(FanTurn * Rad, 0f, 0f);
                list.Add(new Thing { Kind = Kind.Fan, A = Fan - Vector3.right * 0.25f, B = Fan + Vector3.right * 0.25f, Half = new Vector3(FanHub, 0f, 0f), Spin = turn, Pivot = Fan });
                for (int i = 0; i < Blades; i++)
                {
                    float a = (FanAngle(t) + i * 360f / Blades) * Rad;
                    Vector3 along = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a)), across = new Vector3(0f, -Mathf.Sin(a), Mathf.Cos(a));
                    // Blades are set at an angle to the air.
                    list.Add(new Thing { Kind = Kind.Fan, Is = Thing.Shape.Box, A = Fan + along * (BladeLong / 2f + 0.1f), X = (across + Vector3.right * 0.5f).normalized, Y = along, Z = (Vector3.right - across * 0.5f).normalized, Half = new Vector3(BladeWide, BladeLong / 2f, 0.05f), Spin = turn, Pivot = Fan });
                }
            }

            for (int i = 0; i < Baubles; i++)
            {
                var hook = Hook(i, out _);
                if ((p - hook).sqrMagnitude > 20f) continue;
                Vector3 at = BaubleAt(i, t);
                list.Add(new Thing { Kind = Kind.Bauble, A = at, B = at + (hook - at).normalized * 0.2f, Half = new Vector3(BaubleBig, 0f, 0f), Going = (BaubleAt(i, t + 0.01f) - at) * 100f });
            }

            if ((p - Spout).sqrMagnitude < 16f && Drip(t, out var drop))
                list.Add(new Thing { Kind = Kind.Drip, A = drop, B = drop, Half = new Vector3(DripSize, 0f, 0f), Going = Vector3.down * 6f });
        }
    }
}
