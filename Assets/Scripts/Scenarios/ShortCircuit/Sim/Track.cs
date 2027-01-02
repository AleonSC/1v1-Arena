using System.Collections.Generic;
using UnityEngine;

namespace Rc.Sim
{
    public enum Place { Rug, Dirt, Chalk }

    /// <summary>Something to jump from: up over its length, and nothing behind it.</summary>
    public struct Ramp
    {
        public Vector2 At, Way;
        public float Long, Wide, High;
    }

    /// <summary>
    /// One of the three places: where the track goes, and what is on it and beside it. The pictures (Art/ShortCircuit) are made from the same numbers:
    /// change something in one, change it in the other. x is to the right and y away from whoever looks.
    /// </summary>
    public sealed class Track
    {
        public const int Count = 3, Points = 720;

        public readonly Place Place;
        public readonly string Name;
        /// <summary>From edge to edge.</summary>
        public readonly float Wide;
        /// <summary>How well tyres hold here.</summary>
        public readonly float Hold;
        /// <summary>The middle of the track in even steps from the starting line on, and which way it goes there.</summary>
        public readonly Vector2[] P = new Vector2[Points], Way = new Vector2[Points];
        /// <summary>How sharply it bends there: 1 / radius, to the left above 0.</summary>
        public readonly float[] Bend = new float[Points];
        public readonly float Long;
        public readonly Ramp[] Ramps;
        /// <summary>Along the track, and how far to the left of its middle.</summary>
        public readonly Vector2[] Batteries;
        /// <summary>x, y and how wide: nobody gets through there.</summary>
        public readonly Vector3[] Blocks;
        /// <summary>Middle and half sizes of a puddle, and from where to where there are bumps. All 0: none.</summary>
        public readonly Vector4 Mud;
        public readonly Vector2 Bumps;
        /// <summary>Between which two spots a cat walks.</summary>
        public readonly bool HasCat, HasBall;
        public readonly Vector2 CatFrom, CatTo, BallAt;

        public float Step => Long / Points;

        static readonly Track[] all = new Track[Count];
        public static Track Of(int which) => all[which] ?? (all[which] = new Track((Place)which));

        static Vector2 V(float x, float y) => new Vector2(x, y);

        Track(Place place)
        {
            Place = place;
            Vector2[] line; float start;
            switch (place)
            {
                case Place.Rug:
                    Name = "Road rug"; Wide = 1.9f; Hold = 1.0f; start = 0.012f;
                    line = new[] { V(-7.2f, -3.6f), V(-5.6f, -4.1f), V(-2f, -4.1f), V(1.6f, -4.1f), V(3.2f, -3.2f), V(3.6f, -1.6f), V(5f, -0.6f), V(7f, -0.4f), V(7.8f, 1f), V(7.6f, 3.2f), V(6.2f, 4f), V(3f, 3.9f), V(1f, 3.7f), V(0.3f, 2.2f), V(-0.4f, 0.2f), V(-2.2f, -0.7f), V(-4f, -0.1f), V(-4.3f, 1.8f), V(-4.7f, 3.6f), V(-6.4f, 4f), V(-7.7f, 3f), V(-7.9f, 0f), V(-7.9f, -2.3f) };
                    break;
                case Place.Dirt:
                    Name = "Backyard"; Wide = 2.0f; Hold = 0.86f; start = 0.030f;
                    line = new[] { V(-6.8f, -3.7f), V(-4f, -4.3f), V(-1f, -3.9f), V(1.6f, -4.2f), V(3.5f, -3.5f), V(4.2f, -1.8f), V(6.2f, -1.2f), V(7.8f, 0.4f), V(7.2f, 2.8f), V(5.2f, 3.9f), V(3.2f, 2.9f), V(2.2f, 0.9f), V(0.4f, -0.2f), V(-1.7f, 0.4f), V(-2.4f, 2.6f), V(-4.2f, 4f), V(-6.4f, 4f), V(-7.4f, 2.4f), V(-6.5f, 0.6f), V(-6.6f, -1f), V(-7.8f, -2.3f) };
                    break;
                default:
                    Name = "Sidewalk"; Wide = 1.75f; Hold = 1.08f; start = 0.075f;
                    line = new[] { V(-7.3f, -2.6f), V(-5.8f, -3.9f), V(-3.4f, -3.5f), V(-1.5f, -1.7f), V(1f, 1f), V(3.2f, 3.2f), V(5.8f, 3.8f), V(7.8f, 2.4f), V(7.7f, 0f), V(6f, -1.9f), V(3.7f, -2.7f), V(1.5f, -1.6f), V(-0.2f, 0.2f), V(-1.8f, 2.1f), V(-3.6f, 3.5f), V(-5.8f, 3.7f), V(-7.7f, 2.2f), V(-8.1f, -0.2f) };
                    break;
            }
            Long = Lay(line, start);

            switch (place)
            {
                case Place.Rug:
                    Ramps = new[] { RampAt(6.1f, 0.36f, 1.6f, 1.1f, 0.40f) };
                    Batteries = new[] { V(12.2f, 0.45f), V(19.5f, -0.45f), V(27.4f, 0.4f), V(37.5f, -0.4f) };
                    Blocks = new[] { new Vector3(-2.15f, 1.75f, 0.30f), new Vector3(-1.62f, 1.92f, 0.30f) };
                    HasCat = true; CatFrom = V(5.15f, 1.55f); CatTo = V(6.05f, -2.25f);
                    break;
                case Place.Dirt:
                    Ramps = new[] { RampAt(4.3f, -0.40f, 1.6f, 1.15f, 0.42f) };
                    Batteries = new[] { V(10.3f, -0.45f), V(17.2f, 0.45f), V(26.5f, -0.4f), V(34.5f, 0.45f) };
                    Blocks = new[] { new Vector3(1.75f, -2.35f, 0.44f), new Vector3(-4.75f, 1.95f, 0.46f), new Vector3(-5.05f, 2.45f, 0.46f), new Vector3(0.30f, 1.75f, 0.46f) };
                    Mud = new Vector4(-6.98f, 0.35f, 0.80f, 0.85f); Bumps = V(26.7f, 30.6f);
                    HasBall = true; BallAt = V(-2.6f, -1.5f);
                    break;
                default:
                    Ramps = new[] { RampAt(3.95f, 0.34f, 1.35f, 1.05f, 0.40f) };
                    Batteries = new[] { V(12.0f, 0.4f), V(19.0f, -0.4f), V(27.0f, 0.4f), V(36.0f, -0.4f) };
                    Blocks = new Vector3[0];
                    break;
            }
        }

        /// <summary>A smooth line through these, round and back again, in even steps. Gives how long it is.</summary>
        float Lay(Vector2[] line, float start)
        {
            const int fine = 4000;
            int k = line.Length;
            var q = new Vector2[fine + 1]; var far = new float[fine + 1];
            for (int n = 0; n <= fine; n++)
            {
                float t = n / (float)fine * k; int i = (int)t; float f = t - i;
                Vector2 a = line[(i + k - 1) % k], b = line[i % k], c = line[(i + 1) % k], d = line[(i + 2) % k];
                q[n] = 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * (f * f) + (3f * b - a - 3f * c + d) * (f * f * f));
                if (n > 0) far[n] = far[n - 1] + (q[n] - q[n - 1]).magnitude;
            }
            float all = far[fine];
            for (int n = 0, at = 0; n < Points; n++)
            {
                float want = Mathf.Repeat(start + n / (float)Points, 1f) * all;
                if (want < far[at]) at = 0;
                while (at < fine - 1 && far[at + 1] < want) at++;
                P[n] = Vector2.LerpUnclamped(q[at], q[at + 1], (want - far[at]) / Mathf.Max(1e-6f, far[at + 1] - far[at]));
            }
            for (int n = 0; n < Points; n++) Way[n] = (P[(n + 2) % Points] - P[(n + Points - 2) % Points]).normalized;
            const int wide = 6;
            for (int n = 0; n < Points; n++)
            {
                Vector2 a = Way[(n + Points - wide) % Points], b = Way[(n + wide) % Points];
                Bend[n] = Mathf.Asin(Mathf.Clamp(a.x * b.y - a.y * b.x, -1f, 1f)) / (2f * wide * all / Points);
            }
            return all;
        }

        Ramp RampAt(float along, float left, float length, float wide, float high)
        {
            At(along, left, out var at, out var way);
            return new Ramp { At = at, Way = way, Long = length, Wide = wide, High = high };
        }

        public int Index(float along) => (int)(Mathf.Repeat(along, Long) / Step) % Points;
        public static Vector2 Left(Vector2 way) => new Vector2(-way.y, way.x);

        /// <summary>The spot so far along the track and so far to the left of its middle.</summary>
        public void At(float along, float left, out Vector2 at, out Vector2 way)
        {
            float t = Mathf.Repeat(along, Long) / Step; int i = (int)t % Points, j = (i + 1) % Points; float f = t - (int)t;
            way = Vector2.LerpUnclamped(Way[i], Way[j], f).normalized;
            at = Vector2.LerpUnclamped(P[i], P[j], f) + Left(way) * left;
        }
        public Vector2 At(float along, float left = 0f) { At(along, left, out var at, out _); return at; }

        /// <summary>Which of its points is closest, not further than `reach` steps from the one it was. That way a car stays on its own part of the track where another one is close, or crosses it. With less, cutting the backyard's hairpin over the grass loses its place. With more, there are shortcuts.</summary>
        public int Near(Vector2 p, int from, int reach = 60)
        {
            int best = from; float least = float.MaxValue;
            for (int k = -reach; k <= reach; k++)
            {
                int i = ((from + k) % Points + Points) % Points;
                float d = (P[i] - p).sqrMagnitude;
                if (d < least) { least = d; best = i; }
            }
            return best;
        }

        /// <summary>How far it is to the left of the middle, at this point of the track.</summary>
        public float Aside(Vector2 p, int i) => Vector2.Dot(p - P[i], Left(Way[i]));

        public bool InMud(Vector2 p)
        {
            if (Mud.z <= 0f) return false;
            float x = (p.x - Mud.x) / Mud.z, y = (p.y - Mud.y) / Mud.w;
            return x * x + y * y < 1f;
        }
        public bool OnBumps(int i) => Bumps.y > 0f && i * Step > Bumps.x && i * Step < Bumps.y;

        /// <summary>How high the ground is there, and how steeply it goes up in this direction.</summary>
        public float Height(Vector2 p, Vector2 to, out float slope)
        {
            slope = 0f;
            foreach (var r in Ramps)
            {
                var off = p - r.At;
                float along = Vector2.Dot(off, r.Way) + r.Long * 0.5f, side = Vector2.Dot(off, Left(r.Way));
                if (along < 0f || along > r.Long || Mathf.Abs(side) > r.Wide * 0.5f) continue;
                slope = r.High / r.Long * Vector2.Dot(to, r.Way);
                return along / r.Long * r.High;
            }
            return 0f;
        }

        /// <summary>The way from one to the other along the track, the shorter one.</summary>
        public float Gap(float from, float to) => Mathf.Repeat(to - from + Long * 0.5f, Long) - Long * 0.5f;
    }
}
