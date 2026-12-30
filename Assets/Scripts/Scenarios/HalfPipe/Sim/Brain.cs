using UnityEngine;

namespace HalfPipe.Sim
{
    /// <summary>Somebody who rides by themselves: where the next gate is open, over an arrow if one is on the way. skill: 0 is easy, 1 is hard.</summary>
    public sealed class Brain
    {
        readonly System.Random dice;
        readonly float skill;
        int gate = -1;
        float off, slow;
        bool blind;

        public Brain(float skill, int seed)
        {
            this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
        }

        float Any() => (float)dice.NextDouble();

        public Stick Think(Race g, int who)
        {
            Rider b = g.Riders[who], o = g.Riders[1 - who];
            int n = 0;
            while (n < Track.Gates.Length && (Track.Gates[n].S <= b.S || g.Broken[n])) n++;
            var next = n < Track.Gates.Length ? Track.Gates[n] : null;
            if (n != gate) // for every one of them they are a little off, and now and then don't see it at all
            {
                gate = n;
                off = (Any() - 0.5f) * 14f * (1f - skill);
                slow = (1f - skill) * Any();
                blind = Any() < 0.22f * (1f - skill);
            }
            float look = 40f + b.V * Rules.Mph * (1.5f - 0.75f * slow), shut = Track.Tunnel(b.S), want = b.A * (shut > 0.5f ? 1f : 0.985f);
            float when = next == null ? 0f : g.Time + (next.S - b.S) / Mathf.Max(60f, b.V * Rules.Mph);
            bool Free(float a, float margin) => next == null || blind || next.S > b.S + look || !next.Hits(a, when, margin);

            bool pad = false;
            foreach (var p in Track.Pads)
            {
                if (p.S <= b.S + 6f) continue;
                if (p.S < b.S + look && (next == null || p.S < next.S) && Mathf.Abs(Track.Wrap(p.A - b.A)) < 60f + 35f * skill) { want = p.A; pad = true; }
                break;
            }
            if (!pad && !Free(b.A, 9f))
            {
                float most = Track.Reach(next.S) - 6f;
                for (float d = 4f; d < 180f; d += 4f)
                {
                    if ((most > 170f || Mathf.Abs(b.A + d) < most) && Free(b.A + d, 11f)) { want = b.A + d; break; }
                    if ((most > 170f || Mathf.Abs(b.A - d) < most) && Free(b.A - d, 11f)) { want = b.A - d; break; }
                }
            }
            want += off;

            // Never through the light of the other one, but gladly beside it
            if (o.Wall(b.S, out float wall))
            {
                float d = Track.Wrap(want - wall), now = Track.Wrap(b.A - wall);
                if (Mathf.Abs(now) < 60f && (Mathf.Abs(d) < 8f || d * now < 0f)) want = wall + Mathf.Sign(now) * (9f + 8f * (1f - skill));
            }
            // Beside the other bike: the line next to theirs
            if (Mathf.Abs(o.S - b.S) < 40f && Mathf.Abs(Track.Wrap(want - o.A)) < 24f)
            {
                float side = Mathf.Sign(Track.Wrap(b.A - o.A)), reach = Track.Reach(b.S);
                for (int i = 0; i < 2; i++) { float a = o.A + (i == 0 ? side : -side) * 26f; if ((reach > 170f || Mathf.Abs(a) < reach - 8f) && Free(a, 9f)) { want = a; break; } }
            }
            var stick = new Stick { Steer = Mathf.Clamp(Track.Wrap(want - b.A) / 16f, -1f, 1f) };
            // Far ahead they take it easy, the good ones less
            if (b.S - o.S > 260f + 500f * skill && b.V > o.V - 40f && b.V > 300f) stick.Brake = 0.07f;
            return stick;
        }
    }
}
