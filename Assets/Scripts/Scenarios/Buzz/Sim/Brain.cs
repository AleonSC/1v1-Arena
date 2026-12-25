using System.Collections.Generic;
using UnityEngine;

namespace Buzz.Sim
{
    /// <summary>
    /// The bot. It flies with the same stick as anybody: a few times a second it tries out a handful of ways past what's coming, picks the
    /// best one, and steers for it. Less skill means duller senses: it looks less far, wavers more, and saves its charge for nothing.
    /// </summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        readonly List<Thing> near = new List<Thing>();
        Vector2 go; // how far to the right of the line and above it, it wants to be
        float next, waver, brake;
        bool boosting;

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); waver = Roll() * 10f; }

        float Roll() => (float)dice.NextDouble();

        public Stick Think(Race race, int me)
        {
            ref var d = ref race.D[me];
            if (!d.Flying || d.Done) { next = 0f; return default; }
            float t = race.Time;
            if (t >= next) { next = t + Mathf.Lerp(0.16f, 0.05f, skill); Choose(race, me); }

            float ahead = 0.55f + d.Speed * 0.17f;
            Course.Across(d.S + ahead, out var right, out var up);
            // Nobody holds a line perfectly.
            float lazy = Mathf.Lerp(0.26f, 0.05f, skill), a = t * 0.9f + waver;
            float sway = Mathf.Sin(a * 1.3f) * 0.6f + Mathf.Sin(a * 2.9f + 1f) * 0.4f;
            float dip = Mathf.Sin(a * 1.7f + 2f) * 0.6f + Mathf.Sin(a * 3.1f) * 0.4f;
            var to = Course.At(d.S + ahead) + right * (go.x + sway * lazy) + up * (go.y + dip * lazy) - d.Pos;
            Race.Point(to.normalized, out float yaw, out float pitch);
            float steep = 1f / Mathf.Max(0.36f, Mathf.Cos(d.Pitch * Mathf.PI / 180f));
            var stick = new Stick
            {
                Fly = new Vector2(Mathf.Clamp(Race.Apart(d.Yaw, yaw) * 9f / (Rules.Yaw * steep), -1f, 1f), Mathf.Clamp((pitch - d.Pitch) * 9f / Rules.Pitch, -1f, 1f)),
                Brake = brake > 0f,
                Boost = boosting,
            };
            brake -= Rules.Dt * 2f;
            return stick;
        }

        void Choose(Race race, int me)
        {
            ref var d = ref race.D[me];
            var at = Course.At(d.S);
            Course.Across(d.S, out var right, out var up);
            var now = new Vector2(Vector3.Dot(d.Pos - at, right), Vector3.Dot(d.Pos - at, up));

            Vector2 best = go;
            float least = Cost(race, me, now, go) - 0.15f; // making up its mind again costs something
            void Try(Vector2 to, float extra) { float c = Cost(race, me, now, to) + extra; if (c < least) { least = c; best = to; } }
            Try(Vector2.zero, 0f);
            float turn = Roll() * 1.05f;
            int ways = skill > 0.35f ? 6 : 4;
            for (int i = 0; i < ways; i++)
                for (int r = 1; r <= 2; r++)
                {
                    float a = turn + i * 2f * Mathf.PI / ways;
                    Try(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (0.45f * r), 0.12f * r);
                }
            // A hoop coming up is worth going out of the way for.
            for (int h = 0; h < Course.Hoops && d.Charge < 0.9f; h++)
            {
                float to = Mathf.Repeat(Course.HoopS(h) - d.S, Course.Length);
                if (to < 0.6f || to > 3f + d.Speed * 0.5f) continue;
                var hoop = Course.Hoop(h, out _);
                Course.Across(Course.HoopS(h), out var hr, out var hu);
                var off = hoop - Course.At(Course.HoopS(h));
                Try(new Vector2(Vector3.Dot(off, hr), Vector3.Dot(off, hu)), -0.9f * skill - 0.25f);
            }
            go = best;

            // Slow down for what it can't get past, and for the sharpest corners.
            float bend = Bend(d.S, 0.3f + d.Speed * 0.3f);
            brake = least > 6f || bend > Mathf.Lerp(62f, 88f, skill) && d.Speed > 7f ? 0.12f : 0f;

            float room = Bend(d.S, d.Speed * 0.55f);
            float gap = race.D[1 - me].Best - d.Best;
            float keep = boosting ? 0.02f : Mathf.Lerp(0.72f, 0.3f, skill) - Mathf.Clamp(gap, 0f, 10f) * 0.02f;
            boosting = brake <= 0f && least < 1.6f && d.Charge > keep && room < Mathf.Lerp(26f, 48f, skill) && (skill > 0.05f || Roll() < 0.5f);
        }

        /// <summary>How sharply the course turns, in degrees, over so much of it.</summary>
        static float Bend(float s, float over)
        {
            float sum = 0f;
            var was = Course.Way(s);
            for (float a = 0.8f; a <= over + 0.8f; a += 0.8f)
            {
                var way = Course.Way(s + a);
                sum = Mathf.Max(sum, Mathf.Acos(Mathf.Clamp(Vector3.Dot(was, way), -1f, 1f)) * 180f / Mathf.PI);
            }
            return sum;
        }

        /// <summary>How bad it would be to slide over to there, from where it is now.</summary>
        float Cost(Race race, int me, Vector2 from, Vector2 to)
        {
            ref var d = ref race.D[me];
            float speed = Mathf.Max(5f, d.Speed), see = Mathf.Lerp(0.42f, 0.85f, skill), cost = to.sqrMagnitude * 0.22f + (to - from).sqrMagnitude * 0.25f;
            ref var o = ref race.D[1 - me];
            float ahead = o.S - d.S;
            bool close = o.Flying && ahead > -0.6f && ahead < 3f; // behind is a good place to be, inside isn't
            const int looks = 9;
            for (int i = 1; i <= looks; i++)
            {
                float t = see * i / looks, s = d.S + speed * t;
                var off = Vector2.Lerp(from, to, 1f - Mathf.Exp(-t * 5f));
                Course.Across(s, out var right, out var up);
                var p = Course.At(s) + right * off.x + up * off.y;
                float gap = race.House.At(p) - Rules.Body, soon = 1.25f - t / see * 0.6f;
                cost += Bad(gap, 0.22f) * soon;
                if (close) cost += Bad((o.Pos + o.Vel * t - p).magnitude - Rules.Body * 2.1f, 0.3f) * 0.35f * soon;
                near.Clear();
                var cat = race.Cat;
                if (cat.Busy) cat.T += t;
                Things.Near(p, race.Time + t, cat, near);
                foreach (var thing in near) cost += Bad(thing.Far(p, out _) - Rules.Body, thing.Kind == Kind.Drip ? 0.1f : 0.3f) * soon;
            }
            return cost;
        }

        static float Bad(float gap, float room) => gap >= room ? 0f : gap <= 0f ? 5f - gap * 6f : (1f - gap / room) * 1.2f;
    }
}
