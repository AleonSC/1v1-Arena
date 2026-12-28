using System.Collections.Generic;
using UnityEngine;

namespace Fold.Sim
{
    /// <summary>What is wrong with a plane, if anything.</summary>
    public enum Verdict : byte { None, Good, Fair, Short, Stalls, Dives, Tips, Circles, Tumbles }

    /// <summary>
    /// A throw to try something out. The players see one of their own plane while they fold, in still air; the bot does a few to
    /// find a good design. It is worked out bit by bit, so that no frame has to wait for it.
    /// </summary>
    public sealed class Trial
    {
        public const float From = 60f;
        const float Dt = 1f / 80f;
        public readonly Craft Craft;
        public Plane Plane;
        public bool Done { get; private set; }
        /// <summary>The way it went: how far ahead, and how far below the hand, several times a second.</summary>
        public readonly List<Vector2> Path = new List<Vector2>();
        public Verdict Verdict { get; private set; }
        /// <summary>Metres ahead for each metre down, once it has settled; and its speed, in metres a second on screen.</summary>
        public float Glide { get; private set; }
        public float Speed { get; private set; }
        /// <summary>0 to 1: how little a gust does to it.</summary>
        public float Steady { get; private set; }

        readonly City city;
        readonly Wind wind;
        readonly float start;
        readonly Vector3 way; // of a gust, and when it is blown
        readonly float blown;
        int steps, stalled;
        float tipped, far, settled = -1f, settledFor, nose = 2f; // nose: which way it pointed when it first went over
        Vector3 last;

        /// <summary>In still air, from the top of an empty hall.</summary>
        public Trial(Craft craft)
        {
            Craft = craft;
            Plane = Flier.Throw(new Vector3(0f, From, 0f), 0f, 2f, 0.3f);
            // Not quite level: a plane that can't right itself shows it.
            Plane.Body.Turn = Plane.Body.Turn * Quaternion.Euler(0f, 0f, 5f);
            Path.Add(Vector2.zero);
            last = Plane.Body.At;
        }

        /// <summary>Out over the town, in the wind as it is forecast: without its gusts, which nobody knows.</summary>
        public Trial(Craft craft, City city, Wind wind, Vector3 hand, in Toss toss)
        {
            Craft = craft; this.city = city; this.wind = wind;
            start = toss.Tick * Rules.Dt * Rules.Pace;
            Plane = Flier.Throw(hand, toss.Yaw, toss.Pitch, toss.Power);
        }

        /// <summary>The rest of a flight, from here: what if they blew this way in so many seconds?</summary>
        public Trial(Craft craft, City city, Wind wind, in Plane from, int tick, Vector3 way, float blown)
        {
            Craft = craft; this.city = city; this.wind = wind; this.way = way; this.blown = blown;
            start = tick * Rules.Dt * Rules.Pace;
            Plane = from;
        }

        /// <summary>How many it has taken so far.</summary>
        public int Steps => steps;

        public void Run(int count)
        {
            for (; count > 0 && !Done; count--)
            {
                steps++;
                float t = steps * Dt;
                Flier.Step(ref Plane, Craft, city, wind, start + t * Rules.Pace, Dt, false, 0, null, way == Vector3.zero ? default : Puff.Blows(way, t - blown));
                if (city != null) { Done = Plane.State == State.Down || t > Rules.FlySeconds; continue; }
                Watch(t);
            }
        }

        void Watch(float t)
        {
            Vector3 at = Plane.Body.At;
            far += new Vector2(at.x - last.x, at.z - last.z).magnitude;
            last = at;
            if (steps % 8 == 0) Path.Add(new Vector2(far, at.y - From));
            if (at.y < From - 12f && settled < 0f) { settled = far; settledFor = t; }
            if (t > 2f)
            {
                // Mushing down with its nose up, or falling off again and again.
                Vector3 vel = Plane.Body.Vel;
                float angle = Mathf.Atan2(-Vector3.Dot(vel, Plane.Body.Over), Vector3.Dot(vel, Plane.Body.Ahead));
                if (angle > Craft.Stall * 0.98f || angle < -0.7f) stalled++;
                if (nose > 1f && Plane.Body.Over.y < 0.5f) nose = Plane.Body.Ahead.y;
                tipped = Mathf.Max(tipped, Vector3.Angle(Plane.Body.Over, Vector3.up) * (Plane.Body.Over.y < 0.5f ? 1f : 0.4f));
            }
            Done = at.y <= 0f || t > 60f;
            if (Done) Judge(t);
        }

        void Judge(float t)
        {
            // Its first metres are still those of the throw.
            float down = From - 12f;
            Glide = settled < 0f ? 0f : (far - settled) / down;
            Speed = settled < 0f ? 0f : new Vector2(far - settled, down).magnitude / Mathf.Max(0.5f, t - settledFor);
            float steep = -Plane.Body.Ahead.y, straight = new Vector2(Plane.Body.At.x, Plane.Body.At.z).magnitude / Mathf.Max(1f, far);
            float share = stalled / (float)Mathf.Max(1, steps);
            // Weight and balance keep a plane on its way. So do small wings: there is less for a gust to get hold of.
            Steady = Mathf.Clamp01(0.10f + 1.55f * Mathf.Clamp(Craft.Margin, -0.05f, 0.24f) + 0.030f * (Craft.Mass / Craft.Area - 0.10f) * 36f + 0.045f * Craft.Design.Fins - 0.25f * Craft.Design.Wide + (tipped > 60f ? -0.4f : 0f) + 0.2f);
            // Head first or tail first, that isn't the wings' fault.
            Verdict = tipped > 60f ? Craft.Margin < 0.03f && Mathf.Abs(nose) > 0.5f ? Verdict.Tumbles : nose < -0.7f || Craft.Design.FlapAngle < 0f ? Verdict.Dives : nose > 0.5f ? Verdict.Stalls : Verdict.Tips : share > 0.10f ? Verdict.Stalls : steep > 0.42f ? Verdict.Dives : straight < 0.6f ? Verdict.Circles : Glide >= 4.4f ? Verdict.Good : Glide >= 3.4f ? Verdict.Fair : Verdict.Short;
        }
    }
}
