using UnityEngine;

namespace Hang.Sim
{
    /// <summary>Somebody who plays by themselves. skill: 0 is easy, 1 is hard.</summary>
    public sealed class Brain
    {
        readonly System.Random dice;
        readonly float skill;
        float wait, early, asleep;
        bool swing, saw, let;
        Stick now;

        public Brain(float skill, int seed)
        {
            this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
            wait = 0.6f + Any();
        }

        float Any() => (float)dice.NextDouble();

        public Stick Think(Chase g, int who)
        {
            const float dt = Rules.Dt;
            ref var p = ref g.P[who]; ref var q = ref g.P[1 - who];
            bool pressed = now.Kick || now.Yank || now.Dodge;
            now = new Stick();
            float d = (q.At - p.At).magnitude, y = p.At.y;
            wait -= dt; asleep -= dt;

            // Swinging: a new line once they come down again, and out of it past the bottom. The clumsy ones wait too long now and then
            if (p.Stun > 0f) swing = false;
            else if (!p.On)
            {
                if (let) { let = false; if (Any() < 0.30f * (1f - skill)) asleep = Any() * 0.7f; early = Any() * 4f * (1f - skill); }
                swing = asleep <= 0f && p.Speed.y < (y > 36f ? -11f : y > 25f ? -7f : y > 17f ? -1f : 4f);
            }
            else
            {
                let = true;
                if (p.At.z > p.Hook.z + 11f - early && p.Speed.y > 4f || y > 50f || p.Left < 0.12f) swing = false;
            }
            now.Swing = swing;

            // Out of the way, if they see it coming
            bool coming = q.Doing == Doing.Kick && q.For > 0.06f && d < 9f || q.Shot && !q.Caught && q.ShotFor > 0.1f;
            if (!coming) saw = false;
            else if (!saw)
            {
                saw = true;
                if (Any() < 0.08f + skill * 0.55f) now.Dodge = !pressed;
            }

            // Into the way
            if (wait < 0f && !pressed)
            {
                wait = 0.6f + Any() * 1.5f * (1.75f - skill);
                if (y > 16f && g.Time > 1.5f)
                {
                    if (q.Safe > 0f) wait = 0.2f;
                    else if (d < Rules.KickReach - 2f && Any() < 0.3f + 0.35f * skill) now.Kick = true;
                    else if (d < Rules.YankReach - 4f && q.At.y < y + 14f && Any() < 0.3f + 0.25f * skill) now.Yank = true;
                }
            }
            return now;
        }
    }
}
