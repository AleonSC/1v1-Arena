using System.Collections.Generic;
using UnityEngine;

namespace Cosplay.Sim
{
    /// <summary>
    /// The crowd moves: some walk along the aisles, everybody else turns round and shifts about where they stand. Every machine does this
    /// by itself, as nothing depends on it: nobody who walks ever gets in front of those on the list, who stand like the others.
    /// </summary>
    public sealed class Life
    {
        /// <summary>How many metres it takes for a left and a right step, by somebody of the usual size: as far as the legs in Cosplay.cginc swing.</summary>
        public const float Stride = 1.44f;
        const float Shift = 0.9f;      // seconds it takes to turn
        const float Turn = 26f;        // degrees, to either side of how they stood at first
        public const float Room = 0.13f;      // metres from where they stood at first

        public struct Walker { public int Lane; public float From, Wide, Ease; }

        readonly Person[] people;
        readonly Walks walks;
        readonly Walker[] walkers;
        readonly int first;            // the walkers come after everybody else
        readonly float[] yaw;          // how the others stood at first
        readonly int[] still;          // and what they have finished doing, see Stand
        float clock;

        /// <summary>From people[first] on, one for each of the walkers.</summary>
        public Life(Person[] people, Walks walks, List<Walker> walkers)
        {
            this.people = people; this.walks = walks; this.walkers = walkers.ToArray();
            first = people.Length - walkers.Count;
            yaw = new float[first]; still = new int[first];
            for (int i = 0; i < first; i++) { yaw[i] = people[i].Yaw; still[i] = -1; }
            Move(0f);
        }

        public bool IsWalking(int person) => person >= first;

        public void Move(float dt)
        {
            clock += dt;
            for (int i = 0; i < first; i++) Stand(i);
            for (int i = 0; i < walkers.Length; i++) Walk(ref people[first + i], walkers[i]);
        }

        void Walk(ref Person p, Walker w)
        {
            var lane = walks.Lanes[w.Lane];
            // Not like on rails: a little faster and slower, and from side to side
            float along = w.From + clock * lane.Speed + 0.12f * Mathf.Sin(clock * 0.31f + w.Ease), aside = w.Wide + 0.05f * Mathf.Sin(clock * 0.43f + w.Ease * 2f);
            lane.Find(along, out var at, out var ahead, out p.Lamp);
            p.At = new Vector2(at.x + ahead.y * aside, at.y - ahead.x * aside);
            p.Yaw = Mathf.Atan2(ahead.x, ahead.y) * Mathf.Rad2Deg;
            p.Going = 1f;
            p.Step = Mathf.Repeat(along / (Stride * p.Size) + w.Ease, 1f) * Mathf.PI * 2f;
        }

        void Stand(int i)
        {
            float every = 5f + 11f * Dice(i, 1), time = clock + every * (1f + Dice(i, 2));
            int n = (int)(time / every);
            if (still[i] == n) return;
            float k = Mathf.Clamp01((time - n * every) / Shift), ease = k * k * (3f - 2f * k);
            ref var p = ref people[i];
            p.Yaw = yaw[i] + Turn * Mathf.Lerp(Dice(i, n * 3) * 2f - 1f, Dice(i, n * 3 + 3) * 2f - 1f, ease);
            if (Dice(i, 0) < 0.6f) p.At = p.Home + Vector2.Lerp(Place(i, n), Place(i, n + 1), ease);
            p.Going = 0.4f * Mathf.Sin(k * Mathf.PI);
            p.Step = k * Mathf.PI * 2f;
            if (k >= 1f) { p.Going = 0f; still[i] = n; }
        }

        static Vector2 Place(int i, int n)
        {
            float a = Dice(i, n * 3 + 1) * Mathf.PI * 2f, r = Room * Dice(i, n * 3 + 2);
            return new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r);
        }

        /// <summary>From 0 to 1, always the same for the same two numbers.</summary>
        static float Dice(int i, int n)
        {
            unchecked
            {
                uint h = (uint)i * 2654435761u ^ (uint)n * 2246822519u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (h & 0xffffff) / 16777216f;
            }
        }
    }
}
