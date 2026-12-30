using System;
using UnityEngine;

namespace Crash.Sim
{
    /// <summary>
    /// The computer's player. It presses the same buttons and turns the same pointer as a person, at a person's speed, and
    /// sees what the rival does a moment late.
    /// </summary>
    public sealed class Brain
    {
        readonly CrashSim sim;
        readonly int me;
        readonly float skill; // 0 easy, 1 hard
        readonly System.Random dice;

        enum Mood { Circle, Close, Leave }
        Mood mood = Mood.Circle;
        float moodLeft, wait = 1.2f, side = 1f, sideLeft, seenFor, guardLeft, wander;
        int target = (int)Part.Chest;
        bool pressed, duck, blockIt, beatIt, feint;
        float holding; // how long the button still stays down: a heavy stab
        int run = -1; // the sled's, and how long after the alarm this one minds it
        float minds;
        readonly float[] sore = new float[7]; // where it has been stabbed lately: that's what it covers
        int heard;
        float watchLeft;
        Vector2 turning, slip;

        public Brain(CrashSim sim, int me, float skill, int seed)
        {
            this.sim = sim; this.me = me; this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
        }

        /// <summary>Can't do much about a stab right now.</summary>
        static bool Open(Fighter g) => g.Stage == Stage.Recoil || g.Broken > 0f || g.Stumble > 0f;
        float Roll() => (float)dice.NextDouble();
        float Range(float a, float b) => a + (b - a) * Roll();

        /// <summary>Where to point the shield to have it between their knife and one part of its own body.</summary>
        static Vector3 Shielding(Pose mine, Pose them, int part)
        {
            Vector3 from = them.Grip, to = mine.Middle(part);
            float t = 0f;
            while (t < 1f && Geo.Flat(Vector3.Lerp(from, to, t) - mine.Eye).magnitude > 0.42f) t += 0.05f;
            return Vector3.Lerp(from, to, t);
        }

        /// <summary>Goes for what hurts most and is easiest to get at: whatever the shield isn't in front of.</summary>
        int Choose()
        {
            Fighter f = sim.Fighters[me], g = sim.Fighters[1 - me];
            Pose mine = sim.Poses[me], them = sim.Poses[1 - me];
            float best = -1f;
            int pick = (int)Part.Chest;
            for (int p = 0; p < 7; p++)
            {
                float worth = new[] { 0.85f, 1f, 0.95f, 1.05f, 0.75f, 0.9f, 0.9f }[p];
                float hurt = g.Hurt(p);
                if (hurt >= 1f) worth *= 0.3f; else if (hurt > 0f) worth *= 1.25f;
                var at = them.Middle(p);
                if (them.TouchShield(mine.Eye, at + (at - mine.Eye) * 0.02f, 0.05f) <= 1f) worth *= 0.3f + 0.35f * (1f - skill);
                if (f.Low < 0.5f && Rules.IsLeg(p) && g.Low < 0.5f) worth *= 0.9f;
                worth *= Range(0.45f, 1f);
                if (worth > best) { best = worth; pick = p; }
            }
            return pick;
        }

        public Pad Think(float dt)
        {
            var pad = new Pad();
            Fighter f = sim.Fighters[me], g = sim.Fighters[1 - me];
            Pose mine = sim.Poses[me], them = sim.Poses[1 - me];
            Vector2 apart = g.At - f.At;
            float gap = apart.magnitude;

            moodLeft -= dt; wait -= dt; sideLeft -= dt; guardLeft -= dt; wander += dt;
            if (sideLeft <= 0f) { side = Roll() < 0.5f ? -1f : 1f; sideLeft = Range(0.7f, 2.2f); }

            for (int p = 0; p < sore.Length; p++) sore[p] *= Mathf.Exp(-dt * 0.3f);
            for (heard = Mathf.Max(heard, sim.MomentCount - CrashSim.Kept); heard < sim.MomentCount; heard++)
            {
                var m = sim.Moments[heard % CrashSim.Kept];
                if (m.Kind == Happening.Stab && m.Who == me) sore[m.What] += 1f;
            }
            int cover = (int)Part.Chest;
            for (int p = 0; p < sore.Length; p++) if (sore[p] > Mathf.Max(0.8f, sore[cover])) cover = p;
            // The same spot twice, and it learns to keep the shield there.
            bool wary = f.HasShield && f.Broken <= 0f && sore[cover] > Mathf.Lerp(1.9f, 0.9f, skill) && gap < 1.7f && !Open(g);
            if (wary && f.Stage == Stage.Ready && guardLeft <= 0f && watchLeft <= 0f && Roll() < dt * Mathf.Lerp(3f, 16f, skill))
            {
                // Or it waits for that knife, to knock it aside.
                if (Roll() < Mathf.Lerp(0.35f, 0.7f, skill)) watchLeft = Range(0.8f, 1.6f); else guardLeft = Range(0.5f, 1.1f);
            }
            watchLeft = wary ? watchLeft - dt : 0f;

            // The rival's jab, once it's been noticed.
            bool coming = g.Jabbing && gap < 1.85f;
            if (!coming) { seenFor = 0f; }
            else
            {
                if (seenFor == 0f)
                {
                    blockIt = f.HasShield && Roll() < Mathf.Lerp(0.42f, 0.88f, skill);
                    if (watchLeft > 0f) blockIt = false;
                    beatIt = !blockIt && f.Stage == Stage.Ready && (watchLeft > 0f || Roll() < Mathf.Lerp(0.2f, 0.6f, skill));
                }
                seenFor += dt;
            }
            // The sled. Now and then it's noticed late.
            int trip = Lab.SledTurn(sim.Time, out float since);
            if (trip != run) { run = trip; minds = Roll() < Mathf.Lerp(0.3f, 0.06f, skill) ? Range(1.9f, 2.5f) : Range(0.35f, 1.2f); }
            bool sled = since > minds - Lab.SledWarning;

            bool noticed = coming && seenFor > Mathf.Lerp(0.2f, 0.085f, skill) - (watchLeft > 0f ? 0.03f : 0f);
            if (noticed && blockIt) guardLeft = Mathf.Max(guardLeft, 0.25f);

            if (moodLeft <= 0f)
            {
                float bold = 0.45f - 0.35f * Mathf.InverseLerp(0.4f, 0.1f, f.Stamina) + 0.2f * (f.Vitals - g.Vitals) + (Open(g) ? 0.4f : 0f);
                mood = Roll() < bold ? Mood.Close : Roll() < 0.75f ? Mood.Circle : Mood.Leave;
                moodLeft = mood == Mood.Close ? Range(0.9f, 1.9f) : Range(0.5f, 1.2f);
                if (mood == Mood.Close)
                {
                    target = Choose();
                    duck = Rules.IsLeg(target) || Roll() < 0.12f;
                    slip = new Vector2(Range(-1f, 1f), Range(-1f, 1f));
                }
                else
                {
                    duck = Roll() < 0.1f;
                    if (f.HasShield && Roll() < 0.65f) guardLeft = Range(0.4f, moodLeft + 0.2f);
                }
            }
            // An opening: their jab just bounced off, or they stumble.
            if (Open(g) && mood != Mood.Close && Roll() < dt * Mathf.Lerp(3f, 12f, skill)) { mood = Mood.Close; moodLeft = 0.9f; wait = Mathf.Min(wait, 0.05f); target = Choose(); duck = Rules.IsLeg(target); guardLeft = 0f; }

            // Where to point.
            Vector3 aim;
            if (noticed && (blockIt || beatIt)) aim = beatIt ? Vector3.Lerp(them.Heel, them.Tip, 0.6f) : wary ? Shielding(mine, them, cover) : them.Tip + them.Blade * 0.05f;
            else if (watchLeft > 0f) aim = Vector3.Lerp(them.Heel, them.Tip, 0.6f);
            else if (mood == Mood.Close && !(wary && guardLeft > 0f)) aim = them.Middle(target);
            else if (guardLeft > 0f) aim = Shielding(mine, them, cover);
            else aim = them.Middle((int)Part.Chest);
            float miss = Mathf.Lerp(0.085f, 0.02f, skill);
            aim += new Vector3(Geo.Waver(wander * 1.3f, me * 3f + slip.x), 0.8f * Geo.Waver(wander * 1.1f, 9f + slip.y), Geo.Waver(wander * 1.2f, 5f)) * miss;
            var way = aim - mine.Eye;
            float dx = Mathf.DeltaAngle(f.AimYaw, Geo.YawOf(way)), dy = Geo.PitchOf(way) - f.AimPitch;
            // A wrist: fast when it's far, slow when it's close.
            float quick = Mathf.Lerp(7f, 15f, skill), most = Mathf.Lerp(260f, 520f, skill);
            var turn = Vector2.ClampMagnitude(new Vector2(dx, dy) * quick, most);
            turning = Vector2.Lerp(turning, turn, 1f - Mathf.Exp(-dt * Mathf.Lerp(14f, 28f, skill)));
            pad.Look = turning * dt;

            // Where to go.
            float want = mood == Mood.Close ? 1.02f : mood == Mood.Circle ? 1.75f : 2.5f;
            if (duck && mood == Mood.Close) want = 0.92f;
            if (wary && (guardLeft > 0f || watchLeft > 0f)) want = Mathf.Min(want, 1.05f); // near enough to answer
            float push = Mathf.Clamp((gap - want) * 3f, -1f, 1f);
            var move = new Vector2(side * (mood == Mood.Close ? 0.35f : 0.75f), push);
            // Mind the dummies and the barriers.
            Vector2 ahead = Geo.Flat(Geo.Heading(f.Yaw)), right = new Vector2(ahead.y, -ahead.x), off = Vector2.zero;
            for (int i = 0; i < Lab.Dummies.Length; i++)
            {
                var d = f.At - Lab.DummyAt(i, sim.Time);
                if (d.magnitude < 1f) off += d.normalized * (1f - d.magnitude) * 2.4f;
            }
            if (f.At.x > Lab.Wide - 1f) off.x -= 1f; if (f.At.x < -Lab.Wide + 1f) off.x += 1f;
            if (f.At.y > Lab.Deep - 1f) off.y -= 1f; if (f.At.y < -Lab.Deep + 1f) off.y += 1f;
            move += new Vector2(Vector2.Dot(off, right), Vector2.Dot(off, ahead));
            if (sled && Mathf.Abs(f.At.y) < 1.5f)
            {
                // Off the rails, on the side they're on already. Then stay there.
                float away = Mathf.Abs(f.At.y) > 0.05f ? Mathf.Sign(f.At.y) : side, hurry = Mathf.InverseLerp(1.5f, 1f, Mathf.Abs(f.At.y));
                move = Vector2.Lerp(move, new Vector2(right.y, ahead.y) * away, hurry);
            }
            pad.Move = Vector2.ClampMagnitude(move, 1f);
            pad.Sprint = gap > 2.6f && mood == Mood.Close && f.Stamina > 0.4f || sled && Mathf.Abs(f.At.y) < 0.9f && pad.Move.y > 0.3f;
            pad.Crouch = duck && gap < 1.9f;

            // The buttons.
            pad.Aim = guardLeft > 0f && (mood != Mood.Close || noticed || wary);
            bool jab = false, heavy = false;
            if (f.Stage == Stage.Ready && f.Swap <= 0f)
            {
                if (noticed && beatIt) jab = CrashSim.Under(sim.Fighters, sim.Poses, sim.Time, me).Knife || seenFor > 0.16f;
                else if (mood == Mood.Close && wait <= 0f && !(noticed && blockIt) && !(wary && guardLeft > 0f) && watchLeft <= 0f && (f.Stamina > 0.22f || Open(g)))
                {
                    var see = CrashSim.Under(sim.Fighters, sim.Poses, sim.Time, me);
                    float off2 = new Vector2(dx, dy).magnitude;
                    jab = see.Reach && (see.Part == target || off2 < Mathf.Lerp(5f, 2.5f, skill)) && !see.Shield;
                    // Something heavy, for a shield that stays up or somebody who can't do anything about it.
                    if (see.Reach && f.Stamina > 0.45f && !g.Jabbing)
                    {
                        if (see.Shield && g.Guard > 0.5f && Roll() < dt * Mathf.Lerp(1f, 3f, skill)) jab = heavy = true;
                        else if (jab && Roll() < (g.Broken > 0.6f || g.Stumble > 0.5f ? 0.3f : 0.12f)) heavy = true;
                    }
                    // A shield in the way: somewhere else, then.
                    if (see.Shield && Roll() < dt * 5f) { target = Choose(); duck = Rules.IsLeg(target); }
                }
            }
            pad.Fire = jab && !pressed;
            pressed = pad.Fire;
            if (pad.Fire) { holding = heavy ? Range(0.45f, 0.9f) : 0f; feint = heavy && f.HasShield && Roll() < Mathf.Lerp(0.05f, 0.25f, skill); }
            else holding -= dt;
            pad.Hold = holding > 0f;
            if (feint && f.Stage == Stage.Charge && f.Charge > 0.5f) { pad.Aim = true; feint = false; wait = Range(0.05f, 0.2f); }
            else if (f.Stage == Stage.Windup || f.Stage == Stage.Charge) pad.Aim = false; // that would call it off
            if (pad.Fire && !beatIt)
            {
                wait = Mathf.Lerp(Range(0.5f, 1.3f), Range(0.05f, 0.5f), skill);
                if (Roll() < 0.5f) { target = Choose(); duck = Rules.IsLeg(target); }
                if (Roll() < 0.35f) { mood = Roll() < 0.6f ? Mood.Circle : Mood.Leave; moodLeft = Range(0.4f, 0.9f); guardLeft = f.HasShield ? moodLeft : 0f; }
            }
            return pad;
        }
    }
}
