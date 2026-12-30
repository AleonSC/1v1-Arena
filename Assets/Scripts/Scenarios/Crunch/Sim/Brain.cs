using System;
using UnityEngine;

namespace Crunch.Sim
{
    /// <summary>A god who isn't a person: collects planets at the edges of small galaxies, throws with some lead, steps out of the way of what is thrown at them, and uses a power now and then.</summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        float next, hold, wait = 1.5f, side = 1f, range = 25f;
        int goal, cast;
        bool holding;

        /// <param name="skill">0 to 1.</param>
        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); }

        float Luck() => (float)dice.NextDouble();

        /// <param name="swarm">For seeing what comes flying. Without it, they don't.</param>
        public Stick Think(Heavens h, int who, Swarm swarm = null)
        {
            const float dt = Rules.Dt;
            Galaxy g = h.G[who], f = h.G[1 - who];
            var to = f.At - g.At;
            float d = to.magnitude + 0.01f;
            next -= dt; wait -= dt;
            cast = 0;
            if (next <= 0f)
            {
                next = 0.5f + Luck() * 0.7f; side = Luck() < 0.5f ? -1f : 1f;
                bool heavy = g.Mass > 62f;
                int near = -1;
                for (int k = Rules.Gods; k < Rules.Galaxies; k++) if (h.G[k].Alive && h.G[k].Count > 200 && (near < 0 || (h.G[k].At - g.At).sqrMagnitude < (h.G[near].At - g.At).sqrMagnitude)) near = k;
                if (near >= 0 && !heavy && g.Count < 17000) { goal = near; range = h.G[near].Out + g.Out * 0.55f; }
                else { goal = 1 - who; range = heavy ? 30f : g.Count < f.Count * 0.8f && f.Mass < g.Mass ? f.Out + g.Out * 0.8f : 25f; }
            }
            var way = h.G[goal].At - g.At;
            float far = way.magnitude + 0.01f, much = Mathf.Clamp((far - range) / 5f, -1f, 1f);
            way /= far;
            var move = way * much + new Vector2(-way.y, way.x) * (side * 0.55f);
            if (swarm != null) Dodge(h, swarm, who, to / d, ref move);
            if (d < 17f) move -= to / d * 0.8f;

            float fly = d / 38f, off = Mathf.Sin(h.Time * 1.3f + who * 2f) * (1f - skill) * 7f;
            var aim = to + f.V * (fly * 0.8f) + new Vector2(-to.y, to.x) / d * off;
            if (holding) { hold -= dt; if (hold <= 0f) { holding = false; wait = 1.4f + Luck() * 2.2f * (1.5f - skill * 0.7f); } }
            else if (wait <= 0f && g.Count > 350 && d < 44f) { holding = true; hold = 0.5f + Luck() * 0.8f; }
            if (Luck() < dt * 0.3f)
            {
                if (g.Mass > 55f) cast |= 1 << (int)Power.White;
                else { int k = new[] { 1, 3, 4, 5 }[dice.Next(4)]; if (g.Wait[k] <= 0f) cast |= 1 << k; }
            }
            return Stick.Unpack(new Stick { Move = Vector2.ClampMagnitude(move, 1f), Aim = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg, Hold = holding, Cast = cast }.Pack());
        }

        void Dodge(Heavens h, Swarm swarm, int who, Vector2 to, ref Vector2 move)
        {
            var g = h.G[who];
            float x = 0f, z = 0f; int n = 0;
            for (int i = h.Tick % 6; i < Rules.Planets; i += 6)
            {
                ref Planet p = ref swarm.All[i];
                if (p.Mode != Mode.Fly || p.By != 1 - who || p.Age > 1.5f) continue;
                x += p.X; z += p.Z; n++;
            }
            if (n <= 12) return;
            var from = g.At - new Vector2(x / n, z / n);
            float l = from.magnitude + 0.01f, turn = from.x * -to.y + from.y * to.x > 0f ? 1f : -1f;
            if (l >= 26f) return;
            move = move * (1f - skill) + new Vector2(-to.y, to.x) * (turn * skill * 1.3f);
            if (n > 60 && l < 17f && Luck() < 0.04f * skill) cast |= 1 << (int)Power.Halo;
        }
    }
}
