using Den.Sim;
using UnityEngine;

namespace Foam.Sim
{
    /// <summary>
    /// Plays Sold Separately with the same sticks as everybody else. With the blaster it picks a part of them, leads them a little and
    /// shoots in bursts, best when they are busy. Without it, it keeps moving, looks where a dart will pass and gets that part of itself
    /// out of the way: the better it is, the sooner it sees it and the less often it is wrong.
    /// </summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;

        // Shooting
        float yaw, pitch, wantYaw, wantPitch, look, wait, missYaw, missPitch, lead;
        Limb part = Limb.Chest;
        // What it saw a moment ago, which is all it knows
        readonly Vector3[] sawAt = new Vector3[16];
        readonly Vector2[] sawGo = new Vector2[16];
        int sights;
        // Which toy it has made up its mind about, and how many darts that is still worth to it
        int toyMind = -1, toyTries;
        int burst;
        bool down;
        // Dodging
        float strafe = 1f, turnAt, react, holdFor, feint;
        Vector2 go;
        bool dodge, duck;
        readonly bool[] missed = new bool[Game.MostDarts];
        readonly float[] seen = new float[Game.MostDarts];

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); wait = 0.6f; }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        bool Chance(float c) => dice.NextDouble() < c;
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Game g, int who)
        {
            if (g.Over) return default;
            return g.Shooter == who ? Shoot(g, who) : Evade(g, who);
        }

        // ---------------------------------------------------------------- with the blaster

        Stick Shoot(Game g, int who)
        {
            const float dt = Rules.Frame;
            var foe = g.R[1 - who];
            look -= dt; wait -= dt;
            if (g.Phase != Phase.Fire) { burst = 0; wait = Any(0.25f, By(1.3f, 0.8f)); }
            if (look <= 0f) { Pick(); look = Any(0.25f, 0.6f); }
            Track(g, who);
            bool toy = Fancies(g, who);
            yaw = Mathf.MoveTowards(yaw, wantYaw, dt * By(38f, 90f)); pitch = Mathf.MoveTowards(pitch, wantPitch, dt * By(30f, 70f));

            var s = new Stick { Yaw = yaw, Pitch = pitch };
            if (g.Phase == Phase.Fire && g.Drum > 0 && wait <= 0f)
            {
                bool on = Mathf.Abs(yaw - wantYaw) + Mathf.Abs(pitch - wantPitch) < By(2.5f, 1.2f), late = g.Left < g.Drum * 0.35f + 1f;
                if (!down && (on || late))
                {
                    if (toy) { burst = 1; toyTries--; }
                    if (burst <= 0) burst = Chance(By(0.45f, 0.35f)) ? 1 : dice.Next(2, 5);
                    s.Fire = true;
                    burst--;
                    // In the middle of a dive they are easy
                    bool easy = foe.Dodging && foe.T > 0.3f;
                    wait = burst > 0 || late ? Any(0.13f, By(0.30f, 0.19f)) : Any(easy ? 0.12f : 0.35f, By(1.4f, 0.95f));
                }
            }
            down = s.Fire;
            return s;
        }

        /// <summary>Whether it goes for the toy that stands there. It aims at that then, and gives up after a few darts.</summary>
        bool Fancies(Game g, int who)
        {
            if (g.Toy == Prize.None || g.Phase != Phase.Fire) { toyMind = -1; return false; }
            if (toyMind < 0) { toyMind = (int)g.Toy; toyTries = Chance(By(0.45f, 0.7f)) ? 2 : 0; }
            // It looks for a moment before it goes there, and keeps its last darts for them
            if (toyTries <= 0 || g.ToyT < By(0.9f, 0.4f) || g.Drum < 3 && g.Toy != Prize.Ammo) return false;
            var way = g.Toward(who, g.ToyAt);
            wantYaw = way.x + missYaw; wantPitch = way.y + missPitch;
            return true;
        }

        static readonly Limb[] parts = { Limb.Head, Limb.Chest, Limb.Chest, Limb.Hips, Limb.Hips, Limb.ShinL, Limb.ShinR };

        /// <summary>Another part of them, another guess at how far ahead, and another mistake.</summary>
        void Pick()
        {
            part = parts[dice.Next(parts.Length)];
            float miss = By(1.9f, 0.5f);
            missYaw = Any(-miss, miss); missPitch = Any(-miss, miss) * 0.8f;
            lead = By(0.3f, 0.95f) * Any(0.5f, 1.25f);
        }

        /// <summary>How far they will get in so many seconds. Nobody can turn round in the middle of a dodge, and it slows down.</summary>
        static Vector2 Going(Runner r, float ahead)
        {
            if (!r.Dodging) return r.Vel * ahead;
            float Left(float t) => Mathf.Pow(Mathf.Max(0f, 1f - t / Runner.Lasts(r.Now)), 1.8f);
            return r.Mine(r.Way) * (Runner.Far(r.Now) * (Left(r.T) - Left(r.T + ahead)));
        }

        /// <summary>Follows that part, as it was a moment ago.</summary>
        void Track(Game g, int who)
        {
            int other = 1 - who;
            sawAt[sights % 16] = g.Out(other, g.Poses[other].At[(int)part] + new Vector3(0f, 0.08f, 0f));
            int late = Mathf.RoundToInt(By(12f, 5f));
            float ahead = late * Rules.Frame + (2f * Rules.Mark - 0.7f) / Rules.Speed + Rules.Quick;
            sawGo[sights % 16] = Going(g.R[other], ahead);
            sights++;
            int then = Mathf.Max(0, sights - 1 - late) % 16;
            Vector3 spot = sawAt[then];
            spot += new Vector3(sawGo[then].x, 0f, sawGo[then].y) * lead;
            spot.x = Mathf.Clamp(spot.x, -Rules.HalfWide - 0.1f, Rules.HalfWide + 0.1f);
            spot.y = Mathf.Max(0.1f, spot.y);
            var way = g.Toward(who, spot);
            wantYaw = way.x + missYaw; wantPitch = way.y + missPitch;
        }

        // ---------------------------------------------------------------- without it

        Stick Evade(Game g, int who)
        {
            const float dt = Rules.Frame;
            var me = g.R[who];
            var body = g.Poses[who];
            holdFor -= dt; feint -= dt;

            // Which one is going to hit, and where?
            float soon = float.MaxValue;
            Vector3 where = default;
            for (int k = 0; k < g.Darts.Length; k++)
            {
                var d = g.Darts[k];
                if (!d.On) { seen[k] = 0f; continue; }
                if (seen[k] == 0f) { missed[k] = Chance(By(0.34f, 0.06f)); react = By(0.26f, 0.15f) * Any(0.8f, 1.25f); }
                seen[k] += dt;
                if (missed[k] || seen[k] < react) continue;
                float off = Body.Passing(body, g.In(who, d.Pos), me.Turn * d.Vel, out var spot, out float along) - Rules.Radius, t = along / Rules.Speed;
                if (off > By(0.02f, 0.07f) || t > soon || t < 0.02f) continue;
                soon = t; where = spot;
            }
            if (soon < 1f && (holdFor <= 0f || soon < 0.12f && !me.Dodging && holdFor < 0.15f))
            {
                float side = Mathf.Abs(where.x - body.At[(int)Limb.Chest].x) > 0.03f ? -Mathf.Sign(where.x - body.At[(int)Limb.Chest].x) : Chance(0.5f) ? 1f : -1f, mat = me.Mine(me.Pos).x;
                if (mat * side > Rules.HalfWide - 0.15f) side = -side;
                dodge = duck = false;
                go = Vector2.zero;
                if (where.y > 0.86f) { if (Chance(0.6f)) { duck = true; go = new Vector2(side * 0.4f, 0f); } else { dodge = true; go = Chance(0.5f) ? new Vector2(0f, -1f) : new Vector2(side, 0f); } holdFor = 0.30f; }
                else if (where.y > 0.34f && me.Vel.magnitude < 0.9f) { dodge = true; duck = where.y > 0.66f && Chance(0.3f); go = new Vector2(side, 0f); holdFor = 0.34f; }
                else if (where.y < 0.30f && me.Now != Dodge.None && !me.Dodging) { dodge = true; go = new Vector2(0f, 1f); holdFor = 0.3f; }
                else { dodge = Chance(By(0.35f, 0.65f)); go = new Vector2(side, 0f); holdFor = dodge ? 0.5f : 0.25f; }
            }
            else if (holdFor <= 0f)
            {
                // Side to side, never quite the same, and down now and then, more so with a blaster in their face
                dodge = duck = false;
                float mat = me.Mine(me.Pos).x;
                if ((turnAt -= dt) <= 0f || mat * strafe > Rules.HalfWide - 0.3f) { strafe = Mathf.Abs(mat) > 0.62f ? -Mathf.Sign(mat) : Chance(0.5f) ? 1f : -1f; turnAt = Any(0.25f, 0.9f); }
                bool aimed = g.R[1 - who].Bead > 0.6f;
                go = new Vector2(strafe * (aimed ? 1f : By(0.4f, 0.75f)), 0f);
                if (feint <= 0f && g.Phase == Phase.Fire) { feint = Any(0.7f, 2f); if (Chance(By(0.25f, 0.5f))) { duck = Chance(0.5f); dodge = !duck; go = new Vector2(Chance(0.5f) ? 1f : -1f, Any(-0.5f, 0f)); holdFor = Any(0.25f, 0.5f); } }
            }
            var s = new Stick { Move = Vector2.ClampMagnitude(go, 1f), Duck = duck };
            // On the run it dives, if there is room. Standing, ducking or bending back it leans, and after a dive as well
            if (dodge)
            {
                s.Lean = me.Now != Dodge.None || !me.Room(go.x) || go.y != 0f || me.Vel.magnitude < 0.9f || duck;
                s.Dodge = !s.Lean && !me.Held.Dodge;
            }
            return s;
        }
    }
}
