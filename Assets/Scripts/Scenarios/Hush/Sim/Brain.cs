using System.Collections.Generic;
using UnityEngine;

namespace Hushed.Sim
{
    /// <summary>
    /// The bot, with the same buttons as everybody. On the platform it only knows what it has seen: it walks about behind
    /// people and pillars, waits until nobody looks or a train drowns the shot, and hides when it has been noticed. On the
    /// train it reads the other one's knife, some time after it moves.
    /// </summary>
    public sealed class Brain
    {
        readonly HushSim sim;
        readonly int me;
        readonly float skill;
        readonly System.Random dice;
        readonly List<Vector2> way = new List<Vector2>();

        // The platform.
        Vector2 known, goal, wobble, wobbleTo;
        float unseen = 99f, seen, think, wobbleFor, hold, patience, aimYaw, aimPitch;
        int lamp = -1;
        float lampFor;

        // The train.
        struct Glimpse { public float At; public Act Act; public float T, Far; }
        readonly Queue<Glimpse> past = new Queue<Glimpse>();
        Glimpse now;
        float busy, guardFor, holdFire, hammer, aggro, side, sideFor, judged = -1f;
        bool fire;

        public Brain(HushSim sim, int me, float skill, int seed)
        {
            this.sim = sim; this.me = me; this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
            known = Foe.At; goal = Me.At;
            patience = Dice(1.5f, 4f);
            aggro = Dice(0.6f, 1.6f);
        }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Dice(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        bool Chance(float p) => dice.NextDouble() < p;
        Seat Me => sim.Seats[me];
        Seat Foe => sim.Seats[1 - me];

        public Pad Think(float dt)
        {
            if (sim.Outcome != 0 || sim.Phase == Phase.Boarding) return default;
            return sim.Phase == Phase.Train ? Duel(dt) : Stalk(dt);
        }

        // ---------------------------------------------------------------- on the platform

        Pad Stalk(float dt)
        {
            var pad = new Pad();
            Seat s = Me, foe = Foe;
            think -= dt; hold -= dt; patience -= dt; lampFor -= dt;

            // Eyes: what's in front of it, unless somebody stands in between.
            var to = foe.At - s.At;
            float far = to.magnitude;
            bool sight = Station.Sight(s.At, foe.At), sees = sight && Mathf.Abs(Geo.Wrap(Geo.YawOf(to) - s.Yaw)) < 62f && far < By(17f, 26f);
            if (sees || foe.SinceShot < 0.4f && far < 9f) { known = foe.At; unseen = 0f; } else unseen += dt;
            seen = sees ? seen + dt : 0f;
            if (unseen > By(7f, 4f)) { known = Station.Settle(foe.At + new Vector2(Dice(-5f, 5f), Dice(-7f, 7f))); unseen = 0.01f; } // a hunch

            bool hunted = foe.SinceShot < 1.2f && sight && far < 16f, loudSoon = sim.TrainT > 0f && sim.TrainT < 5f || sim.Loud;
            float fear = By(0.7f, 0.5f);
            bool lieLow = s.Heat > fear && !sim.Loud || s.Bleeding || s.SinceHurt < By(3f, 7f);

            if (think <= 0f || way.Count == 0 && think < 1f)
            {
                think = Dice(1.4f, 2.8f);
                goal = Choose(lieLow, loudSoon);
                Station.Path(s.At, goal, way);
            }
            while (way.Count > 0 && (way[0] - s.At).magnitude < 0.35f) way.RemoveAt(0);

            // Look where the other one is, or where they were last seen, or where it's going.
            Vector3 aim = Geo.Up(known, 1.2f);
            if (lamp >= 0 && lampFor > 0f) aim = Station.Fixtures[lamp];
            else if (unseen > 1.5f && way.Count > 0) aim = Geo.Up(way[0] + (way[0] - s.At).normalized * 3f, 1.35f);
            wobbleFor -= dt;
            if (wobbleFor <= 0f) { wobbleFor = Dice(0.35f, 0.9f); float k = By(5f, 1.3f); wobbleTo = new Vector2(Dice(-k, k), Dice(-k, k) * 0.6f); }
            wobble = Vector2.Lerp(wobble, wobbleTo, 1f - Mathf.Exp(-4f * dt));
            var line = (aim - Sight.Pivot(s.At, s.Yaw)).normalized;
            aimYaw = Geo.Wrap(Geo.YawOf(Geo.Flat(line)) + wobble.x);
            aimPitch = Mathf.Asin(Mathf.Clamp(line.y, -1f, 1f)) * Mathf.Rad2Deg + wobble.y;
            float turn = By(150f, 330f), offYaw = Geo.Wrap(aimYaw - s.Yaw), offPitch = aimPitch - s.Pitch, ease = 1f - Mathf.Exp(-By(6f, 13f) * dt);
            pad.Look = new Vector2(Mathf.Clamp(offYaw * ease, -turn * dt, turn * dt), Mathf.Clamp(offPitch * ease, -turn * dt, turn * dt));

            // Feet: no hurry, unless it's being shot at, or a train is so loud that nobody minds.
            if (way.Count > 0)
            {
                var d = (way[0] - s.At).normalized;
                pad.Move = new Vector2(Vector2.Dot(d, Geo.RightOf(s.Yaw)), Vector2.Dot(d, Geo.Heading(s.Yaw)));
                pad.Hurry = (sim.Loud || hunted && s.Watchers <= 1 && s.Heat < 0.5f) && !sees && Vector2.Dot(d, Geo.Heading(s.Yaw)) > 0.2f;
            }
            if (s.Bleeding && !sees && !hunted) { pad.Press = true; if (s.Pressed > 0f) pad.Move = Vector2.zero; }

            // Shoot?
            bool clear = s.On == 1 || By(1f, 0f) > 0.25f && sees && Mathf.Abs(offYaw) < By(5f, 0.8f); // the easy one shoots before it aims
            float cost = Cost();
            pad.Ready = (sees && seen > By(0.7f, 0.25f) || lampFor > 0f) && !pad.Hurry && !pad.Press && (cost < 0.3f || sim.Loud) && far < 18f;
            if (sees && s.Reload <= 0f && hold <= 0f && lamp < 0)
            {
                float room = 1f - s.Heat, afford = sim.Loud ? 9f : foe.Health <= Rules.Bullet ? room * 0.95f : room * By(0.4f, 0.24f);
                if (patience < 0f) afford = Mathf.Max(afford, room * 0.6f);
                float wide = Mathf.Atan2(Rules.Body, far) * Mathf.Rad2Deg;
                bool steady = s.Stray < wide * By(2.4f, 1.35f) || hunted && s.Stray < wide * 3f;
                bool worth = cost < afford && Free(known, far, s.Stray) && !(sim.TrainT > 0.3f && sim.TrainT < By(1f, 3f) && !hunted); // the train will be here in a moment
                if (clear && steady && worth && seen > By(1.2f, 0.35f)) { fire = !fire; if (fire) { hold = Rules.Again + (sim.Loud ? Dice(0.2f, By(1.6f, 0.4f)) : Dice(1.5f, By(6f, 3.5f))); patience = Dice(5f, 10f); } }
                else fire = false;
            }
            else if (lamp >= 0)
            {
                // Break a lamp over the other one's head.
                if (lampFor <= 0f || (sim.Broken >> lamp & 1) != 0) lamp = -1;
                else if (s.On == 3 && s.Stray < 1.6f && hold <= 0f) { fire = !fire; if (fire) hold = 1.2f; }
                else fire = false;
            }
            else fire = false;
            if (lamp < 0 && sees && hold < -1f && skill > 0.35f && !sim.Loud && s.Ammo > 2 && Chance(dt * By(0.02f, 0.3f)))
                for (int i = 0; i < Station.Fixtures.Length; i++)
                {
                    var f = Station.Fixtures[i];
                    if ((sim.Broken >> i & 1) != 0 || (Geo.Flat(f) - foe.At).magnitude > Rules.SmashReach * 0.9f || (Geo.Flat(f) - s.At).magnitude < 5f || !Station.Sight(s.At, Geo.Flat(f))) continue;
                    if (cost < 0.25f) { lamp = i; lampFor = 2.2f; }
                }
            pad.Fire = fire;
            return pad;
        }

        /// <summary>Whether nobody stands so close to the line that a stray shot would find them. The easy bot looks less carefully.</summary>
        bool Free(Vector2 to, float far, float stray)
        {
            foreach (var p in sim.Crowd.All)
            {
                if (p.Away) continue;
                float off = Geo.Off(p.At, Me.At, to + (to - Me.At).normalized * 3f, out float along), wide = 0.24f + along * (far + 3f) * Mathf.Tan(stray * Mathf.Deg2Rad) * By(0.35f, 0.8f);
                if (off < wide) return false;
            }
            return true;
        }

        /// <summary>What a shot would cost right now, from the eyes on it.</summary>
        float Cost()
        {
            float c = Rules.ShotAlone;
            foreach (var p in sim.Crowd.All)
            {
                if (p.Away) continue;
                float d = (p.At - Me.At).magnitude;
                if (p.Sighted(me)) c += Rules.SeenShot * (p.Police ? Rules.PoliceCount : 1f) * Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(2.5f, Rules.SeeFar, d));
                else if (d < Rules.HearNear) c += Rules.HeardShot;
            }
            return c;
        }

        Vector2 Choose(bool hide, bool loud)
        {
            var best = Me.At;
            float most = -1e9f;
            for (int k = 0; k < 14; k++)
            {
                var p = hide ? Me.At + new Vector2(Dice(-7f, 7f), Dice(-8f, 8f)) : known + new Vector2(Dice(-9f, 9f), Dice(-11f, 11f));
                p = Station.Settle(p);
                float d = (p - known).magnitude, walk = (p - Me.At).magnitude;
                bool open = Station.Sight(p, known);
                float v = -walk * (hide ? 0.25f : 0.12f);
                if (hide) v += (open ? -6f : 2f) + d * 0.1f;
                else v += (open ? loud ? 4f : By(3f, -0.5f) : 0f) - Mathf.Abs(d - By(8f, loud ? 6f : 9f)) * 0.5f;
                float cover = 9f;
                foreach (var b in Station.Blocks) if (b.Tall) cover = Mathf.Min(cover, (b.At - p).magnitude);
                if (cover < 1.5f) v += By(0.3f, 1.5f);
                foreach (var o in sim.Crowd.All)
                {
                    if (o.Away) continue;
                    var to = p - o.At;
                    if (to.sqrMagnitude < 49f && Mathf.Abs(Geo.Wrap(Geo.YawOf(to) - o.Yaw)) < 60f) v -= By(0.1f, 0.4f) * (o.Police ? 3f : 1f);
                }
                if (v > most) { most = v; best = p; }
            }
            return best;
        }

        // ---------------------------------------------------------------- on the train

        Pad Duel(float dt)
        {
            var pad = new Pad();
            Seat s = Me, foe = Foe;
            float far = (foe.At - s.At).magnitude, late = By(0.3f, 0.18f) * (sim.Dark ? 1.9f : 1f);
            past.Enqueue(new Glimpse { At = sim.RideT, Act = foe.Act, T = foe.T, Far = far });
            while (past.Count > 1 && past.Peek().At <= sim.RideT - late) now = past.Dequeue();
            busy -= dt; guardFor -= dt; holdFire -= dt; aggro -= dt; sideFor -= dt; hammer -= dt;

            if (s.Act == Act.Lock)
            {
                if (hammer <= 0f) { fire = !fire; hammer = 0.5f / (By(3.6f, 6.6f) * Dice(0.8f, 1.2f)); }
                pad.Fire = fire;
                return pad;
            }
            if (sideFor <= 0f) { sideFor = Dice(0.5f, 1.6f); side = Dice(-1f, 1f); }

            // Finish what it began: hold on for a stab, let go for a slash.
            if (holdFire > 0f) { pad.Fire = true; pad.Move = new Vector2(0f, 1f); fire = true; return pad; }
            bool rested = s.Breath > By(0.12f, 0.28f);
            float want = 1.25f;
            float key = now.At - now.T; // one swing, one decision
            bool fresh = Mathf.Abs(key - judged) > 0.05f;
            if (now.Act == Act.Wind || now.Act == Act.Stab || now.Act == Act.Slash)
            {
                if (now.Far < 2.1f && fresh)
                {
                    judged = key;
                    bool stab = now.Act == Act.Stab;
                    // Until it's clearly a stab, take it for a slash; a good one waits and sees.
                    float r = Dice(0f, 1f), notice = By(0.45f, 0.72f) * (sim.Dark ? 0.6f : 1f);
                    if (r < notice)
                    {
                        if (stab) { if (Chance(0.55f) && rested) { pad.Hurry = true; pad.Move = new Vector2(side > 0f ? 0.6f : -0.6f, -1f); } else if (rested) Swing(ref pad, 0.05f); }
                        else guardFor = Dice(0.3f, 0.6f);
                    }
                }
                else if (now.Act == Act.Stab && guardFor > 0f && now.T < 0.5f && Chance(By(0.02f, 0.2f))) { guardFor = 0f; if (rested) { pad.Hurry = true; pad.Move = new Vector2(0f, -1f); } }
            }
            else if (now.Act == Act.Stagger && far < 2f && rested) { guardFor = 0f; if (busy <= 0f) { if (now.T < 0.2f && Chance(0.6f)) Swing(ref pad, 0.3f); else Swing(ref pad, 0.05f); } }
            else if (now.Act == Act.Recoil && far < 1.5f && rested && busy <= 0f && Chance(By(0.02f, 0.12f))) Swing(ref pad, 0.05f);
            else if (now.Act == Act.Guard && far < 1.9f && rested && busy <= 0f && Chance(By(0.01f, 0.05f))) Swing(ref pad, 0.3f);
            else if (busy <= 0f && rested && far < 1.6f && aggro <= 0f)
            {
                aggro = Dice(By(0.5f, 0.3f), By(1.7f, 1.1f));
                Swing(ref pad, Chance(0.32f) ? 0.3f : 0.05f);
            }
            else if (guardFor < -0.4f && far < 1.9f && Chance(dt * By(1.1f, 1.5f))) guardFor = Dice(0.4f, 1f); // just in case
            if (!rested) { want = 2.1f; if (now.Act == Act.None && Chance(0.02f)) guardFor = 0.3f; }
            if (guardFor > 0f && holdFire <= 0f && !pad.Hurry) pad.Ready = true;
            if (pad.Move == Vector2.zero)
            {
                float d = far - want;
                pad.Move = new Vector2(side * 0.5f, Mathf.Abs(d) < 0.12f ? 0f : Mathf.Clamp(d * 3f, -1f, 1f));
            }
            return pad;
        }

        void Swing(ref Pad pad, float held)
        {
            holdFire = held; busy = Rules.SlashTime + held + Dice(By(0.3f, 0.12f), By(0.8f, 0.3f)); guardFor = 0f;
            pad.Fire = true; pad.Move = new Vector2(0f, 1f);
        }
    }
}
