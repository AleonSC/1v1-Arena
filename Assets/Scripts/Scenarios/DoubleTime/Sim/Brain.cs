using UnityEngine;

namespace Sector.Sim
{
    /// <summary>Somebody who plays by themselves: they hear every note, but their fingers are a little off. skill: 0 is easy, 1 is hard.</summary>
    public sealed class Brain
    {
        readonly System.Random dice;
        readonly float spread, asleep;
        int part = -1, note = -1;
        float off;

        public Brain(float skill, int seed)
        {
            dice = new System.Random(seed);
            skill = Mathf.Clamp01(skill);
            // How far off they are, most of the time, and how often they miss altogether: on easy, normal and hard
            spread = skill < 0.5f ? Mathf.Lerp(0.062f, 0.045f, skill * 2f) : Mathf.Lerp(0.045f, 0.030f, skill * 2f - 1f);
            asleep = skill < 0.5f ? Mathf.Lerp(0.060f, 0.024f, skill * 2f) : Mathf.Lerp(0.024f, 0.012f, skill * 2f - 1f);
        }

        public Stick Think(Match g, int who)
        {
            ref var r = ref g.P[who];
            var s = new Stick();
            if (r.Down || !g.Find(r, r.First, out var n)) return s;
            int now = r.Leg * 8 + (int)r.Phase;
            if (now != part || note != r.First)
            {
                part = now; note = r.First;
                off = dice.NextDouble() < asleep ? 9f : Mathf.Clamp(Mathf.Sqrt(-2f * Mathf.Log((float)dice.NextDouble() + 1e-9f)) * Mathf.Cos(2f * Mathf.PI * (float)dice.NextDouble()) * spread, -0.12f, 0.12f);
            }
            if (Match.Until(r, n) + off > Rules.Dt || off > 1f) return s;
            if (n.Kind != Kind.Aim) s.Fire = true;
            else if (n.Way == 0) s.Left = true; else if (n.Way == 1) s.Right = true; else if (n.Way == 2) s.Up = true; else s.Down = true;
            return s;
        }
    }
}
