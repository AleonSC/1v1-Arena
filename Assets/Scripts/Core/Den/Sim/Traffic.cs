using System;
using System.Collections.Generic;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// What goes past the house: cars on the road, and people on the sidewalks. All of it follows from the time alone, so there's nothing to keep, nothing to send, and everybody in the room
    /// sees much the same street. What it looks like is up to DenStreet.cs, and what stands there to Art/Den/street.py.
    /// The street in front runs from left to right; across from the door another one goes up the hill from it.
    /// </summary>
    public static class Traffic
    {
        /// <summary>Somebody or something on their way. Kind: 1 a car, 2 a person, 3 a dog, as Street.shader has it. There: how much of it, 0 to 1; at either end of their way they fade.</summary>
        public struct Mover
        {
            public int Kind, Id;
            public string Model;
            public Vector3 At;
            /// <summary>Which way it faces, in degrees clockwise from +z, and how steeply up.</summary>
            public float Turn, Climb;
            /// <summary>How far it has come, in metres, and how fast it goes.</summary>
            public float Gone, Speed;
            public float There, Brake;
            /// <summary>A number of its own, 0 to 1, for what they look like.</summary>
            public float Seed;
            /// <summary>What colour a car is, or somebody's shirt and trousers: 0xrrggbb.</summary>
            public uint Tint, Trim;
        }

        // ---------------------------------------------------------------- the lie of the land: the same as land() in Art/Den/outside.py

        const float Bend = -16f; // which way the street up the hill goes
        static readonly Vector2 ahead = new Vector2(Mathf.Sin(Bend * Mathf.Deg2Rad), Mathf.Cos(Bend * Mathf.Deg2Rad)), right = new Vector2(ahead.y, -ahead.x);
        /// <summary>Where the two streets meet, on the far side of the one in front.</summary>
        static readonly Vector2 corner = new Vector2(-1.07f + 21.25f * Mathf.Tan(Bend * Mathf.Deg2Rad), 20f);
        /// <summary>The middle of the road in front of the house, and how far from it cars and people keep.</summary>
        public const float Middle = 16.4f, Lane = 1.75f, Walk = 5.3f, HillWalk = 5.1f;
        /// <summary>How far they come from, and how far they go.</summary>
        public const float Reach = 172f;
        /// <summary>How large a car's wheels are, from the middle out.</summary>
        public static float Wheel(string model) => model == "Van" ? 0.37f : 0.34f;
        const float RoadUp = 0.112f, WalkUp = 0.05f;

        static Vector2 Up(float s, float q) => corner + ahead * s + right * q;
        static float Ease(float a, float b, float v) { float t = Mathf.Clamp01((v - a) / (b - a)); return t * t * (3f - 2f * t); }

        /// <summary>How high the ground is there.</summary>
        public static float Land(float x, float z)
        {
            float s = Vector2.Dot(new Vector2(x, z) - corner, ahead), east = x + 0.27f * Mathf.Max(z - 20f, 0f) - 21f;
            float up = 8.5f * Ease(8f, 250f, s) * (1f - Ease(0f, 130f, east)) - 30f * Ease(0f, 300f, east) - 9f * Ease(30f, 260f, -east - 45f);
            return -0.42f + up - 16f * Ease(270f, 900f, s) * (1f - Ease(0f, 130f, east)) + 3f * Mathf.Sin(x * 0.011f + 1f) * Mathf.Cos(z * 0.013f) * Ease(120f, 420f, Mathf.Sqrt(x * x + z * z));
        }

        // ---------------------------------------------------------------- the ways there are

        /// <summary>A way along the street, a point every Step metres, and when whoever takes it gets where.</summary>
        sealed class Way
        {
            public const float Step = 0.5f;
            public readonly List<Vector2> At = new List<Vector2>();
            /// <summary>When it's reached each point. 0 is when it's at the junction, or, if it has to stop there, when it sets off again.</summary>
            public float[] When;
            /// <summary>How long it waits, and at which point.</summary>
            public float Waits;
            public int Stop = -1;
            public float Long => (At.Count - 1) * Step;
            public float First => When[0];
            public float Last => When[When.Length - 1];

            /// <summary>Through these places, with the corners rounded off this far.</summary>
            public Way(float round, params Vector2[] through)
            {
                var fine = new List<Vector2> { through[0] };
                for (int i = 1; i < through.Length - 1; i++)
                {
                    Vector2 a = through[i] + (through[i - 1] - through[i]).normalized * round, b = through[i] + (through[i + 1] - through[i]).normalized * round;
                    for (int k = 0; k <= 24; k++) { float t = k / 24f; fine.Add(Vector2.Lerp(Vector2.Lerp(a, through[i], t), Vector2.Lerp(through[i], b, t), t)); }
                }
                fine.Add(through[through.Length - 1]);
                float left = 0f;
                for (int i = 1; i < fine.Count; i++)
                {
                    float far = (fine[i] - fine[i - 1]).magnitude;
                    for (; left <= far; left += Step) At.Add(Vector2.Lerp(fine[i - 1], fine[i], far > 0f ? left / far : 0f));
                    left -= far;
                }
            }

            int Nearest(Vector2 p) { int best = 0; for (int i = 1; i < At.Count; i++) if ((At[i] - p).sqrMagnitude < (At[best] - p).sqrMagnitude) best = i; return best; }

            /// <summary>Works out how fast it goes where: no faster than this, slower round corners, and standing still at the line if there is one.</summary>
            public Way Timed(float speed, Vector2 junction, Vector2? line = null, float waits = 0f)
            {
                const float grip = 2.2f, pull = 1.7f, slow = 2.3f; // m/s²
                int n = At.Count;
                var v = new float[n];
                for (int i = 0; i < n; i++)
                {
                    v[i] = speed;
                    if (i < 4 || i > n - 5) continue;
                    float bends = Mathf.Abs(Vector2.SignedAngle(At[i] - At[i - 4], At[i + 4] - At[i])) * Mathf.Deg2Rad / (4 * Step);
                    if (bends > 0.004f) v[i] = Mathf.Min(speed, Mathf.Sqrt(grip / bends));
                }
                if (line.HasValue) { Stop = Nearest(line.Value); Waits = waits; v[Stop] = 0f; }
                for (int i = 1; i < n; i++) v[i] = Mathf.Min(v[i], Mathf.Sqrt(v[i - 1] * v[i - 1] + 2f * pull * Step));
                for (int i = n - 2; i >= 0; i--) v[i] = Mathf.Min(v[i], Mathf.Sqrt(v[i + 1] * v[i + 1] + 2f * slow * Step));
                When = new float[n];
                for (int i = 1; i < n; i++) When[i] = When[i - 1] + Step / Mathf.Max(0.05f, (v[i] + v[i - 1]) / 2f) + (i - 1 == Stop ? Waits : 0f);
                float at = When[Stop >= 0 ? Stop : Nearest(junction)] + Waits;
                for (int i = 0; i < n; i++) When[i] -= at;
                return this;
            }

            /// <summary>How far along it is at this time, in points.</summary>
            public float Along(float t)
            {
                int a = 0, b = When.Length - 1;
                if (t <= When[a]) return a;
                if (t >= When[b]) return b;
                while (b - a > 1) { int m = (a + b) / 2; if (When[m] <= t) a = m; else b = m; }
                float from = When[a] + (a == Stop ? Waits : 0f), k = Mathf.Clamp01((t - from) / Mathf.Max(1e-4f, When[b] - from));
                // It sets off gently, and comes to a halt the same way.
                if (a == Stop) k *= k; else if (b == Stop) k = 1f - (1f - k) * (1f - k);
                return a + k;
            }

            public Vector2 Point(float along) { int i = Mathf.Clamp((int)along, 0, At.Count - 2); return Vector2.LerpUnclamped(At[i], At[i + 1], along - i); }
            /// <summary>Which way it goes there.</summary>
            public Vector2 Heads(float along, float half) => (Point(Mathf.Min(along + half, At.Count - 1f)) - Point(Mathf.Max(along - half, 0f))).normalized;
        }

        const float Near = Middle - Lane, Far = Middle + Lane; // they drive on the right: to the right on our side, to the left on the other
        const float Fast = 10.5f, Stroll = 1.32f, Jog = 2.9f;
        static readonly Vector2 junction = new Vector2(-6f, Middle);
        static readonly Vector2 line = Up(6.6f, -Lane); // where whoever comes down the hill has to stop
        static Vector2 Meets(float z, float q) => Up((z - corner.y - right.y * q) / ahead.y, q); // where a lane of the hill's meets one of ours

        static readonly Way[] roads =
        {
            new Way(6f, new Vector2(-Reach, Near), new Vector2(Reach, Near)).Timed(Fast, junction),
            new Way(6f, new Vector2(Reach, Far), new Vector2(-Reach, Far)).Timed(Fast, junction),
            new Way(4.8f, new Vector2(Reach, Far), Meets(Far, Lane), Up(Reach, Lane)).Timed(Fast, junction),
            new Way(8f, new Vector2(-Reach, Near), Meets(Near, Lane), Up(Reach, Lane)).Timed(Fast, junction),
            new Way(4.4f, Up(Reach, -Lane), Meets(Far, -Lane), new Vector2(-Reach, Far)).Timed(Fast, junction, line, 1.6f),
            new Way(8f, Up(Reach, -Lane), Meets(Near, -Lane), new Vector2(Reach, Near)).Timed(Fast, junction, line, 2.2f),
        };
        static readonly int[] busy = { 0, 1, 0, 1, 2, 3, 4, 5, 0, 1 }; // how often each of them is taken

        static readonly Way[] walks = Walks(Stroll), jogs = Walks(Jog);
        static readonly int[] liked = { 0, 1, 0, 1, 2, 3, 4, 5 };

        static Way[] Walks(float speed)
        {
            float near = Middle - Walk, far = Middle + Walk;
            Vector2 left = Meets(far, -HillWalk), beyond = Meets(far, HillWalk);
            var there = new[]
            {
                new Way(1f, new Vector2(-Reach, near), new Vector2(Reach, near)), new Way(1f, new Vector2(Reach, near), new Vector2(-Reach, near)),
                new Way(1.2f, new Vector2(-Reach, far), left, Up(Reach, -HillWalk)), new Way(1.2f, Up(Reach, -HillWalk), left, new Vector2(-Reach, far)),
                new Way(1.2f, new Vector2(Reach, far), beyond, Up(Reach, HillWalk)), new Way(1.2f, Up(Reach, HillWalk), beyond, new Vector2(Reach, far)),
            };
            foreach (var w in there) w.Timed(speed, junction);
            return there;
        }

        // ---------------------------------------------------------------- who's on them when

        /// <summary>One car comes by the junction this often, and somebody on foot passes the house or the corner, in seconds. A few don't.</summary>
        public const float CarEvery = 11f, WalkerEvery = 11f;

        static uint Mix(long k, int salt)
        {
            uint h = (uint)(k ^ (k >> 32)) * 0x9E3779B1u + (uint)salt * 0x85EBCA77u;
            h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
            return h;
        }
        static float Luck(long k, int salt) => (Mix(k, salt) & 0xFFFFFF) / 16777216f;
        static int Pick(long k, int salt, int of) => (int)(Mix(k, salt) % (uint)of);

        static readonly uint[] paints = { 0x8a2f2a, 0x3d5c80, 0x3f5a44, 0xc9bda2, 0x1f2430, 0xb8bcc2, 0xa8742c, 0x6a7f86, 0x7a2438, 0xe4dfd2 };
        static readonly uint[] shirts = { 0xd8443a, 0x3b76c4, 0xe0b23c, 0x4f8f55, 0xd8d2c4, 0x7a5a9a, 0x2f8f8a, 0xe07a3c, 0x33415c, 0xe4748f };
        static readonly uint[] trousers = { 0x3c4f74, 0x2a2c33, 0x6b5a44, 0x55617a, 0x8a7a5c, 0x44353a };

        const float half = 1.35f / Way.Step; // half the way from axle to axle, in points

        /// <summary>Everything that's on its way at this time, in seconds from whenever: the list is cleared first.</summary>
        public static void Now(double time, List<Mover> all)
        {
            all.Clear();
            float before = 0f, after = 0f;
            foreach (var w in roads) { before = Mathf.Max(before, -w.First); after = Mathf.Max(after, w.Last); }
            for (long k = (long)Math.Floor((time - after) / CarEvery) - 1; k <= (long)Math.Ceiling((time + before) / CarEvery) + 1; k++) Car(k, time, all);
            before = after = 0f;
            foreach (var w in walks) { before = Mathf.Max(before, -w.First); after = Mathf.Max(after, w.Last); }
            for (long k = (long)Math.Floor((time - after) / WalkerEvery) - 1; k <= (long)Math.Ceiling((time + before) / WalkerEvery) + 1; k++) Walker(k, time, all);
        }

        static void Car(long k, double time, List<Mover> all)
        {
            if (Luck(k, 1) < 0.12f) return;
            var way = roads[busy[Pick(k, 2, busy.Length)]];
            float t = (float)(time - k * (double)CarEvery) - (Luck(k, 3) - 0.5f) * 2.4f;
            if (t <= way.First || t >= way.Last) return;
            float along = way.Along(t), soon = way.Along(t + 0.1f), was = way.Along(t - 0.1f), speed = (soon - was) * Way.Step / 0.2f, slower = (2f * along - soon - was) * Way.Step / 0.01f;
            Vector2 at = way.Point(along), heads = way.Heads(along, half), nose = at + heads * 1.35f, tail = at - heads * 1.35f;
            all.Add(new Mover
            {
                Kind = 1, Id = (int)(k & 0xFFFFFF), Model = Luck(k, 4) < 0.22f ? "Van" : "Saloon",
                At = new Vector3(at.x, (Land(nose.x, nose.y) + Land(tail.x, tail.y)) / 2f + RoadUp, at.y),
                Turn = Mathf.Atan2(heads.x, heads.y) * Mathf.Rad2Deg, Climb = Mathf.Atan2(Land(nose.x, nose.y) - Land(tail.x, tail.y), 2.7f) * Mathf.Rad2Deg,
                Gone = along * Way.Step, Speed = speed, There = Ends(along * Way.Step, way.Long, 14f), Brake = speed < 0.3f || slower > 0.8f ? 1f : 0f,
                Seed = Luck(k, 5), Tint = paints[Pick(k, 6, paints.Length)], Trim = 0xffffff,
            });
        }

        static float Ends(float gone, float all, float over) => Mathf.Clamp01(Mathf.Min(gone, all - gone) / over);

        static void Walker(long k, double time, List<Mover> all)
        {
            if (Luck(k, 11) < 0.08f) return;
            int which = liked[Pick(k, 12, liked.Length)];
            float who = Luck(k, 13), t = (float)(time - k * (double)WalkerEvery) - (Luck(k, 14) - 0.5f) * 5f;
            bool jogs_ = who > 0.88f, dog = who < 0.16f, kid = who >= 0.16f && who < 0.26f;
            var way = (jogs_ ? jogs : walks)[which];
            if (t <= way.First || t >= way.Last) return;
            float along = way.Along(t), speed = jogs_ ? Jog : Stroll, side = jogs_ ? 0f : 0.36f; // they keep to the right, and joggers go between them
            string model = jogs_ ? "Runner" : new[] { "Man", "Woman", "Man", "Woman", "Lady" }[Pick(k, 15, 5)];
            float there = Ends(along * Way.Step, way.Long, 5f);
            Add(all, way, along, side, k, 0, 2, model, speed, there);
            if (dog) Add(all, way, along + 0.2f / Way.Step, side + 0.55f, k, 1, 3, "Dog", speed, there);
            if (kid) Add(all, way, along - 0.75f / Way.Step, side - 0.30f, k, 1, 2, "Kid", speed, there);
        }

        static void Add(List<Mover> all, Way way, float along, float side, long k, int nth, int kind, string model, float speed, float there)
        {
            along = Mathf.Clamp(along, 0f, way.At.Count - 1f);
            Vector2 heads = way.Heads(along, 0.8f), at = way.Point(along) + new Vector2(heads.y, -heads.x) * side;
            all.Add(new Mover
            {
                Kind = kind, Id = (int)(k & 0xFFFFFF) | (nth + 1) << 24, Model = model, At = new Vector3(at.x, Land(at.x, at.y) + WalkUp, at.y), Turn = Mathf.Atan2(heads.x, heads.y) * Mathf.Rad2Deg,
                Gone = along * Way.Step, Speed = speed, There = there, Seed = Luck(k, 16 + nth * 5),
                Tint = shirts[Pick(k, 17 + nth * 5, shirts.Length)], Trim = trousers[Pick(k, 18 + nth * 5, trousers.Length)],
            });
        }

        /// <summary>How somebody walks who has come this far: how far through a step they are, how far their legs swing, and how far their elbows are bent. All in radians. The steps fit the ground.</summary>
        public static Vector3 Gait(string model, float gone)
        {
            float leg = model == "Kid" ? 0.55f : model == "Dog" ? 0.42f : 0.84f, swing = model == "Runner" ? 0.72f : model == "Dog" ? 0.45f : 0.42f, step = 2f * leg * Mathf.Sin(swing) * (model == "Runner" ? 1.12f : 1f);
            return new Vector3(Mathf.Repeat(gone / step * Mathf.PI, Mathf.PI * 2f), swing, model == "Runner" ? 1.5f : model == "Dog" ? 0f : 0.3f);
        }
    }
}
