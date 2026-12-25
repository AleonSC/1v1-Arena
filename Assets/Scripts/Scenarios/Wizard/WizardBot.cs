using System;
using UnityEngine;

namespace Wizardry
{
    /// <summary>
    /// The computer's wizard. It sees the duel a moment late, turns no faster than a hand would, and plays by what it sees:
    /// it has no idea what the player is about to do. skill: 0 easy .. 1 hard.
    /// </summary>
    public class Bot
    {
        struct Seen { public Vector3 Heart; public Vector2 Vel; public bool Frozen, Lifted, Down; public int Casting, F; }

        readonly System.Random dice;
        readonly float skill;
        readonly Seen[] seen = new Seen[40];
        int ticks, strafe = 1, strafeFor, keep, tapAt, thinkAt, plan = -1, planFor;
        float wobbleX, wobbleY, driftX, driftY, distance = 9f;
        Vector2 dodge;
        int dodgeFor;

        public Bot(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); }

        float Roll() => (float)dice.NextDouble();
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        bool Chance(float easy, float hard) => Roll() < By(easy, hard);
        static int Bit(Spell s) => 1 << (int)s;

        public Pad Think(Sim sim, int me)
        {
            var m = sim.P[me];
            var o = sim.P[1 - me];
            int late = Mathf.RoundToInt(By(21f, 7f));
            var here = new Seen { Heart = o.Heart, Vel = o.Vel, Frozen = o.Frozen > 0, Lifted = o.Lifted > 0, Down = o.Down, Casting = o.Casting, F = o.F };
            if (ticks == 0) for (int i = 0; i < seen.Length; i++) seen[i] = here;
            seen[ticks % seen.Length] = here;
            var foe = seen[(ticks - Mathf.Min(late, ticks)) % seen.Length];
            ticks++;

            var pad = new Pad();
            if (m.Down || foe.Down) return pad;
            if (sim.Locked || m.Frozen > 0)
            {
                // Hammers away, about as fast as a thumb does.
                if (ticks >= tapAt) { pad.Taps = Bit(Spell.Spark); tapAt = ticks + Mathf.RoundToInt(60f / By(5f, 8.6f) * (0.75f + 0.5f * Roll())); }
                return pad;
            }

            bool clear = Look(sim, me, m, foe, late, ref pad, out float off, out float far);
            Step(sim, me, m, foe, clear, far, ref pad);
            Choose(sim, me, m, o, foe, clear, off, far, ref pad);
            return pad;
        }

        /// <summary>Turns towards where the rival should be by the time a spell gets there.</summary>
        bool Look(Sim sim, int me, Mage m, Seen foe, int late, ref Pad pad, out float off, out float far)
        {
            var eye = Sight.Eye(m.Feet, m.Yaw, m.Pitch);
            var at = foe.Heart;
            far = (at - m.Heart).magnitude;
            float speed = m.Casting == (int)Spell.Fireball ? Rules.FireSpeed : m.Casting == (int)Spell.Freeze ? Rules.FrostSpeed : m.Casting == (int)Spell.Lightning ? 400f : Rules.SparkSpeed;
            float ahead = Mathf.Min(1f, late * Sim.Dt + far / speed) * By(0.55f, 0.95f);
            at += new Vector3(foe.Vel.x, 0f, foe.Vel.y) * ahead;

            // A hand is never quite still.
            if (ticks % 11 == 0) { float wide = By(3.6f, 1.1f); driftX = (Roll() * 2f - 1f) * wide; driftY = (Roll() * 2f - 1f) * wide * 0.6f; }
            wobbleX = Mathf.Lerp(wobbleX, driftX, 0.08f); wobbleY = Mathf.Lerp(wobbleY, driftY, 0.08f);

            var to = at - eye;
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + wobbleX, pitch = Mathf.Asin(Mathf.Clamp(to.normalized.y, -1f, 1f)) * Mathf.Rad2Deg + wobbleY;
            if (plan == (int)Spell.Levitation) pitch -= By(3f, 6f); // at their feet
            float dy = Mathf.DeltaAngle(m.Yaw, yaw), dp = pitch - m.Pitch, most = By(3.2f, 7f), ease = By(0.1f, 0.2f);
            pad.Look = new Vector2(Mathf.Clamp(dy * ease, -most, most), Mathf.Clamp(dp * ease, -most, most));
            off = new Vector2(dy - wobbleX * 0.5f, dp - wobbleY * 0.5f).magnitude;
            var from = Sight.Tip(m);
            var way = foe.Heart - from;
            return Hall.Free(from, way.normalized, way.magnitude, 0.2f, false) >= way.magnitude - 0.05f;
        }

        void Step(Sim sim, int me, Mage m, Seen foe, bool clear, float far, ref Pad pad)
        {
            Vector2 f = Sight.Flat(m.Yaw), r = new Vector2(f.y, -f.x), to = new Vector2(foe.Heart.x, foe.Heart.z) - m.Pos, go;
            if (--strafeFor <= 0) { strafe = Roll() < 0.5f ? -1 : 1; strafeFor = Mathf.RoundToInt(30f + 70f * Roll()); if (Chance(0.3f, 0.1f)) strafe = 0; }
            if (--keep <= 0) { keep = 160 + (int)(Roll() * 240f); distance = 5.5f + 6.5f * Roll(); }

            var toward = to.normalized;
            var side = new Vector2(toward.y, -toward.x);
            go = side * strafe + toward * Mathf.Clamp((far - distance) * 0.5f, -1f, 1f);
            if (!clear) go += side * strafe * 0.6f + toward * 0.4f; // round the pillar

            // Out of the way of what is flying at it.
            if (dodgeFor > 0) { dodgeFor--; go = dodge; }
            else
                foreach (var a in sim.Air)
                {
                    if (a.Kind == Shot.None || a.Owner == me || a.Age < By(18f, 7f) || a.Kind == Shot.Spark && skill < 0.4f) continue;
                    var gap = m.Heart - a.At;
                    float when = Vector3.Dot(gap, a.Vel) / a.Vel.sqrMagnitude;
                    if (when < 0.02f || when > 0.6f || (gap - a.Vel * when).magnitude > 1.1f) continue;
                    if (ticks < thinkAt) break;
                    thinkAt = ticks + 24;
                    if (!Chance(a.Kind == Shot.Spark ? 0.1f : 0.35f, a.Kind == Shot.Spark ? 0.4f : 0.9f)) break;
                    var miss = new Vector2(gap.x - a.Vel.x * when, gap.z - a.Vel.z * when);
                    var way = new Vector2(a.Vel.z, -a.Vel.x).normalized;
                    dodge = way * (Vector2.Dot(miss, way) >= 0f ? 1f : -1f);
                    dodgeFor = 20;
                    if (a.Kind != Shot.Spark && when < 0.42f)
                    {
                        if (m.Ready(Spell.Barrier) && Chance(0.35f, 0.8f)) pad.Taps |= Bit(Spell.Barrier);
                        else if (m.Ready(Spell.Blink) && Chance(0.2f, 0.7f)) pad.Taps |= Bit(Spell.Blink);
                    }
                    break;
                }

            // Not into circles, and out of a vortex.
            for (int i = 0; i < 2; i++)
            {
                var rune = sim.Runes[i];
                var gap = m.Pos - rune.At;
                if (rune.Up && rune.Age > By(26f, 10f) && gap.magnitude < Rules.RuneRadius + 0.7f)
                {
                    go = go * 0.3f + (gap.sqrMagnitude > 0.01f ? gap.normalized : side) * 1.4f;
                    if (gap.magnitude < 1.1f && m.Ready(Spell.Blink) && m.Lifted == 0 && ticks % 9 == 0 && Chance(0.05f, 0.4f)) pad.Taps |= Bit(Spell.Blink);
                }
                var hole = sim.Holes[i];
                gap = m.Pos - new Vector2(hole.At.x, hole.At.z);
                if (!hole.Up || gap.magnitude > Rules.HoleReach) continue;
                go = gap.normalized + side * strafe * 0.3f;
                if (i != me && hole.Life < 90 && m.Ready(Spell.Blink) && ticks % 11 == 0 && Chance(0.05f, 0.5f)) pad.Taps |= Bit(Spell.Blink);
            }
            // Along the walls, not into them.
            if (Mathf.Abs(m.Pos.x) > Hall.WalkX - 0.7f && go.x * m.Pos.x > 0f) { go.x *= -0.4f; strafe = -strafe; strafeFor = 60; }
            if (Mathf.Abs(m.Pos.y) > Hall.WalkZ - 0.7f && go.y * m.Pos.y > 0f) go.y *= -0.4f;
            go = Vector2.ClampMagnitude(go, 1f);
            pad.Move = new Vector2(Vector2.Dot(go, r), Vector2.Dot(go, f));
        }

        void Choose(Sim sim, int me, Mage m, Mage o, Seen foe, bool clear, float off, float far, ref Pad pad)
        {
            if (planFor > 0 && --planFor == 0) plan = -1;
            if (foe.Casting == (int)Spell.Lightning && foe.F > 6 && clear && ticks >= thinkAt)
            {
                // Lightning is coming: meet it, hide, or be somewhere else.
                thinkAt = ticks + 40;
                if (Chance(0.2f, 0.75f))
                {
                    if (m.Ready(Spell.Barrier)) pad.Taps |= Bit(Spell.Barrier);
                    else if (m.Ready(Spell.Lightning)) pad.Taps |= Bit(Spell.Lightning);
                    else if (m.Ready(Spell.Blink)) pad.Taps |= Bit(Spell.Blink);
                }
            }
            bool close = off < By(5f, 3.2f), walled = sim.Wards[1 - me].Up;
            if (clear && close && !(walled && far > 3f && Chance(0f, 0.5f))) pad.Held |= Bit(Spell.Spark);
            if (m.Casting >= 0 || m.Busy > 0 || ticks % Mathf.RoundToInt(By(26f, 9f)) != 0) return;

            int pick = -1;
            float best = By(0.45f, 0.3f);
            void Offer(Spell s, float worth) { worth *= 0.7f + 0.6f * Roll(); if (m.Ready(s) && worth > best) { best = worth; pick = (int)s; } }
            if (clear && off < 7f)
            {
                bool stuck = foe.Frozen || foe.Lifted;
                Offer(Spell.Fireball, foe.Frozen ? 1.6f : far < 11f ? 0.75f : 0.45f);
                Offer(Spell.Lightning, foe.Lifted ? 1.3f : walled ? 0.7f : foe.Frozen ? 0.9f : 0.5f);
                if (!foe.Frozen) Offer(Spell.Freeze, foe.Lifted ? 1.6f : far < 10f ? 0.75f : 0.45f);
                if (!stuck) Offer(Spell.Levitation, far < 12f ? 0.6f : 0.2f);
                Offer(Spell.Vortex, sim.Runes[me].Up ? 0.9f : far < 9f ? 0.55f : 0.35f);
            }
            else if (!clear)
            {
                Offer(Spell.Vortex, 0.5f);
                Offer(Spell.Blink, 0.35f);
            }
            if (m.Hp < 30f && far < 6f) Offer(Spell.Blink, 0.6f);
            if (pick < 0) return;
            pad.Taps |= 1 << pick;
            plan = pick; planFor = 30;
        }
    }
}
