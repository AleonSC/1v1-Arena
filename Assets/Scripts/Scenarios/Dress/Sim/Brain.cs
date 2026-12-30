using System.Collections.Generic;
using UnityEngine;

namespace Robed.Sim
{
    /// <summary>The bot. It only presses buttons, and only answers a blow once it has seen it coming.</summary>
    public sealed class Brain
    {
        enum Do { None, Parry, Avoid, Dash, Block }
        enum Plan { Light, Heavy, Palm, Sweep, Charge }

        static readonly Plan[][] plans =
        {
            new[] { Plan.Light, Plan.Light, Plan.Light, Plan.Light }, new[] { Plan.Light, Plan.Light, Plan.Heavy }, new[] { Plan.Light, Plan.Heavy }, new[] { Plan.Heavy, Plan.Heavy },
            new[] { Plan.Light, Plan.Light }, new[] { Plan.Light, Plan.Light, Plan.Light, Plan.Heavy }, new[] { Plan.Palm }, new[] { Plan.Sweep }, new[] { Plan.Charge },
        };

        readonly System.Random dice;
        readonly float skill;
        readonly Queue<Plan> plan = new Queue<Plan>();
        bool planned, charging, eyes;
        int seen = -1, robe = -1, side;
        float wait, gap, motion, charged, turn, hold, wayFor, inFor, dressing;
        Do next;
        Vector2 way;

        /// <param name="skill">0 to 1.</param>
        public Brain(float skill, int seed) { dice = new System.Random(seed); this.skill = Mathf.Clamp01(skill); }

        float R() => (float)dice.NextDouble();
        void Think(int most) { plan.Clear(); foreach (var p in plans[dice.Next(most)]) plan.Enqueue(p); planned = true; }
        void Drop() { plan.Clear(); planned = charging = false; }

        public int Think(Game g, int i)
        {
            const float dt = Rules.Frame;
            Fighter p = g.P[i], o = g.P[1 - i];
            var k = new Keys { Robe = p.Robe, Ready = p.Ready };
            if (g.Phase == Phase.Dress)
            {
                if (robe < 0) { robe = dice.Next(3); if (robe >= o.Robe) robe++; }
                k.Robe = robe;
                k.Ready = (dressing += dt) > 1.2f;
                return k.Pack();
            }
            wait -= dt * (g.FocusBy >= 0 && g.FocusBy != i ? 0.1f : 1f);
            if (g.Phase != Phase.Fight) return k.Pack();

            Choose(g, p, o, ref k);
            k.Way = Vector2.ClampMagnitude(k.Way, 1f);
            return k.Pack();
        }

        void Choose(Game g, Fighter p, Fighter o, ref Keys k)
        {
            const float dt = Rules.Frame;
            float d = g.Apart;
            if (g.FocusBy == p.I)
            {
                k.Buttons = Keys.Focus | (g.FocusT > 0.5f ? eyes ? Keys.Light : Keys.Heavy : 0);
                return;
            }
            if (o.Act == Act.Broken && p.Act != Act.Take)
            {
                if (d > 2.1f) k.Way.y = 1f; else if (o.T > 0.25f + (1f - skill) * 0.5f && Mathf.Repeat(o.T, 0.2f) < 0.1f) k.Buttons = Keys.Take;
                Drop();
                return;
            }

            // A blow is coming
            if (o.Act == Act.Attack && !o.Landed && seen != o.N && o.T > 0.04f + 0.05f * (1f - skill) && d < o.Blow.Gap + o.Blow.Step + 0.4f)
            {
                seen = o.N;
                next = Do.None;
                float r = R(), parry = 0.04f + 0.14f * skill, avoid = parry + 0.26f + 0.5f * skill, guard = avoid + 0.1f + 0.08f * skill;
                float left = Mathf.Max(0f, o.Blow.At - o.T);
                if (p.Act != Act.Down && (p.Act != Act.Hurt || p.For - p.T < left - 0.05f) && (p.Act != Act.Attack || p.Landed))
                {
                    if (r < parry) { next = Do.Parry; inFor = Mathf.Max(0f, left - 0.05f - R() * 0.08f); }
                    else if (r < avoid) { next = R() < 0.16f ? Do.Dash : Do.Avoid; inFor = Mathf.Max(0f, left - 0.16f - R() * 0.06f); way = o.Blow.Height == Height.Low ? Vector2.up : R() < 0.4f ? Vector2.down : R() < 0.5f ? Vector2.right : Vector2.left; }
                    else if (r < guard) { next = Do.Block; inFor = 0f; }
                }
            }
            if (next != Do.None && (inFor -= dt) <= 0f)
            {
                if (next == Do.Dash)
                {
                    k.Buttons = Keys.Dodge; k.Way = R() < 0.4f ? Vector2.down : R() < 0.5f ? Vector2.right : Vector2.left;
                    next = Do.None;
                    Drop();
                    return;
                }
                hold = next == Do.Parry ? 0.14f : next == Do.Avoid ? 0.1f : 0.3f + R() * 0.35f;
                wayFor = next == Do.Avoid ? 0.2f : 0f;
                next = Do.None;
                Drop();
            }
            if (hold > 0f)
            {
                hold -= dt;
                k.Buttons = Keys.Guard;
                if (wayFor > 0f) { wayFor -= dt; if (p.Act == Act.Guard || p.Act == Act.Idle) k.Way = way; }
                return;
            }

            // Whoever has just got away hits back
            if ((p.Act == Act.Parry || p.Act == Act.Avoid && p.Clean) && !planned) { Think(4); gap = 0.02f; }
            if (p.Focus >= 1f && d < 2.6f && p.Free && R() < dt * (0.25f + skill * 0.5f)) { k.Buttons = Keys.Focus; eyes = R() < 0.5f; return; }

            if (planned) { Follow(g, p, d, ref k); return; }
            if (!p.Free) return;
            if ((turn -= dt) <= 0f) { turn = 0.7f + R() * 1.2f; side = R() < 0.3f ? 0 : R() < 0.5f ? 1 : -1; }
            if (o.Act == Act.Down || o.Act == Act.Dead || o.Act == Act.Rise) { k.Way = new Vector2(side * 0.6f, d < 2f ? -0.7f : 0f); wait = Mathf.Max(wait, 0.3f); return; }
            if (wait > 0f) k.Way = new Vector2(side * 0.55f, d > 2.1f ? 0.8f : d < 1.6f ? -0.7f : 0f);
            else if (d > 1.75f) k.Way.y = 1f;
            else { Think(plans.Length); gap = 0f; charging = false; motion = charged = 0f; }
        }

        void Follow(Game g, Fighter p, float d, ref Keys k)
        {
            const float dt = Rules.Frame;
            gap -= dt;
            if (plan.Count == 0) { Drop(); wait = 0.35f + R() * (1.5f - skill); return; }
            var now = plan.Peek();
            if (now == Plan.Charge)
            {
                k.Buttons = Keys.Heavy;
                charged += dt;
                if (p.Act == Act.Charge) charging = true;
                if (p.Act == Act.Charge && p.Charge >= 1f && d < 2.1f || p.Act == Act.Hurt || p.Act == Act.Idle && charged > 0.5f || charging && p.Act != Act.Charge) { k.Buttons = 0; charging = false; charged = 0f; plan.Dequeue(); }
                return;
            }
            if (now == Plan.Palm || now == Plan.Sweep)
            {
                motion += dt;
                k.Way.y = motion < 0.1f ? -1f : 1f;
                if (motion >= 0.17f) { k.Buttons = now == Plan.Palm ? Keys.Light : Keys.Heavy; motion = 0f; plan.Dequeue(); }
                return;
            }
            if (p.Act == Act.Hurt || p.Act == Act.Parried) { Drop(); return; }
            if (gap > 0f || !(p.Free || p.Act == Act.Parry || p.Act == Act.Avoid || p.Act == Act.Attack && p.T > p.Blow.Next - 0.1f)) return;
            k.Buttons = now == Plan.Light ? Keys.Light : Keys.Heavy;
            plan.Dequeue();
            gap = 0.2f;
            if (p.Act == Act.Attack && !p.Landed) Drop();
        }
    }
}
