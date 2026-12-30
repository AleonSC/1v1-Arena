using UnityEngine;

namespace Skate.Sim
{
    /// <summary>
    /// The computer's skater. It presses the same buttons as anyone else, and misses the beat like anyone else: how often, and how
    /// far ahead it sees thin ice, is what makes it easy or hard.
    /// </summary>
    public sealed class Brain
    {
        readonly int me;
        readonly float skill;
        readonly Dice dice;
        float when, steer, drift, save;
        int planned = -1, looked = -1;
        bool wrong, blind;

        /// <summary>skill: 0 easy to 1 hard.</summary>
        public Brain(int me, float skill, int seed) { this.me = me; this.skill = skill; dice = new Dice(seed); }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Pad Think(Race r)
        {
            ref var s = ref r.S[me];
            var pad = new Pad { Steer = Steer(r, ref s) };
            if (s.Done) return default;
            if (planned != s.Pushes || s.Foot < 0 && s.Since <= Rules.Dt * 1.5f)
            {
                // The next push: on the beat, more or less.
                planned = s.Pushes;
                float sloppy = By(0.088f, 0.036f);
                when = s.Foot < 0 ? By(0.34f, 0.17f) + 0.05f * dice.Next() + (s.Wobble > 0f ? s.Wobble : 0f) : s.Beat + By(0.012f, 0f) + dice.Bell() * sloppy;
                wrong = s.Foot >= 0 && dice.Next() < By(0.02f, 0.002f);
            }
            if (s.Since < when) return pad;
            int foot = s.Foot < 0 ? 0 : wrong ? s.Foot : 1 - s.Foot;
            when = 99f;
            if (!s.Ready) save = 0f;
            else if (!wrong && Sprints(r, s)) { save = 0f; pad.Left = pad.Right = true; return pad; }
            if (foot == 0) pad.Left = true; else pad.Right = true;
            return pad;
        }

        /// <summary>Whether a full streak is worth spending now: with clear ice ahead, or with the line in sight. Asked once a beat.</summary>
        bool Sprints(Race r, in Skater s)
        {
            float left = Course.Length - s.S, far = s.V * Rules.BurstTime;
            if (left < far * 1.3f) return left > 6f;
            if (left < far * 2.2f && skill > 0.5f) return false; // saved for the line
            save += dice.Next();
            if (save < By(5f, 1.2f)) return false;
            // A bend throws whoever is fast wide, and thin ice ends it at once.
            if (r.Course.Bent(s.S) > 0.3f || r.Course.Bent(s.S + far * By(0.3f, 0.7f)) > 0.3f) return dice.Next() < By(0.25f, 0f);
            foreach (var p in r.Ice) if (p.S > s.S && p.S < s.S + far * 0.5f && Mathf.Abs(p.X - s.X) < p.Wide + 0.4f) return false;
            return true;
        }

        float Steer(Race r, ref Skater s)
        {
            ref var o = ref r.S[1 - me];
            // Where it would like to be: on the inside of the next bend, or in the rival's shelter until it can go past.
            float want = drift;
            int bend = r.Course.NextBend(s.S, out float at);
            if (bend != 0 && at - s.S < By(12f, 30f)) want = bend * By(1.4f, 2.7f);
            float gap = o.S - s.S;
            if (!o.Done && gap > 0.5f && gap < By(6f, 14f) && skill > 0.2f)
            {
                want = o.X;
                if (gap < 3.2f && s.V > o.V - 0.3f) want = o.X + (o.X > 0f ? -1.25f : 1.25f); // out, and past
            }

            // Thin ice.
            float far = s.V * By(0.75f, 1.5f) + 3f;
            for (int i = 0; i < r.Ice.Length; i++)
            {
                var p = r.Ice[i];
                if (p.S + p.Long + 0.5f < s.S || p.S - p.Long > s.S + far) continue;
                if (looked != i)
                {
                    looked = i;
                    blind = dice.Next() < By(0.3f, 0.02f) && (r.Broken & 1 << i) == 0;
                    drift = dice.Range(-1.5f, 1.5f);
                }
                if (blind) continue;
                float clear = p.Wide + 0.55f;
                float left = p.X - clear, right = p.X + clear;
                const float edge = Rules.Half - 0.6f;
                bool canLeft = left > -edge, canRight = right < edge;
                if (Mathf.Abs(want - p.X) >= clear)
                {
                    // Fine, unless the way there leads across it: then it stays on this side until it's past.
                    float over = want > p.X ? right - s.X : s.X - left;
                    if (over <= 0.1f || (want > p.X) == (s.X > p.X) || over < (p.S - p.Long - s.S) / Mathf.Max(1f, s.V) * 2.2f) continue;
                    if (want > p.X ? canLeft : canRight) want = want > p.X ? left : right;
                    continue;
                }
                want = !canRight || canLeft && s.X - left < right - s.X ? left : right;
            }
            float push = Mathf.Clamp((Mathf.Clamp(want, -4.3f, 4.3f) - s.X) * 1.7f - s.Side * 0.25f, -1f, 1f);
            if (Mathf.Abs(push) < 0.12f) push = 0f;
            steer = Mathf.MoveTowards(steer, push, Rules.Dt * By(5f, 9f));
            return steer;
        }
    }
}
