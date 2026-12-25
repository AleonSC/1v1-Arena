using UnityEngine;

namespace Aces.Sim
{
    /// <summary>The computer's pilot. It only moves the stick, sees the other plane a moment late, and never quite where it is.</summary>
    public sealed class Brain
    {
        enum Mind { Hunt, Shake, Leave, Fetch }

        struct Sight { public Vector3 Pos, Vel, Fwd; public bool Flying, Seen; }

        const int Memory = 40;

        readonly System.Random luck;
        readonly int late;
        readonly float wobble, hands, cone, nerve, wits, greed;
        readonly Sight[] seen = new Sight[Memory];
        int now, fetch = -1, answered = -1;
        Mind mind;
        float moodLeft, side = 1f, climb, lastHp = Rules.Health, sore, burst, rest, rocketIn = 4f, rollIn, round, bored = 3f;
        Vector3 off, offTo, exit;
        float offLeft;

        /// <summary>skill: 0 = easy, 1 = hard.</summary>
        public Brain(float skill, int seed)
        {
            luck = new System.Random(seed);
            float By(float easy, float hard) => easy + (hard - easy) * skill;
            late = (int)By(26f, 7f);    // steps it takes to notice anything
            wobble = By(5.2f, 1.5f);    // degrees it aims wide by
            hands = By(0.7f, 1f);       // how far it dares to push the stick
            cone = By(9f, 5f);          // how nearly lined up it wants to be before it shoots
            nerve = By(0.25f, 0.8f);    // whether it breaks away in time when somebody is behind it
            wits = By(0.25f, 0.88f);    // whether it rolls out of the way of a rocket, or drops flares
            greed = By(0.35f, 0.9f);    // whether it goes for balloons
        }

        float Any(float from, float to) => from + (to - from) * (float)luck.NextDouble();
        bool Yes(float p) => luck.NextDouble() < p;

        public Stick Think(Battle b, int i)
        {
            Plane me = b.P[i], o = b.P[1 - i];
            const float dt = Rules.Frame;
            seen[now] = new Sight { Pos = o.Pos, Vel = o.Vel, Fwd = o.Fwd, Flying = o.Flying, Seen = World.Mist(o.Pos) < 0.5f };
            var old = seen[(now + Memory - Mathf.Min(late, Memory - 1)) % Memory];
            if (b.Tick <= Memory) old = seen[now];
            now = (now + 1) % Memory;
            var s = new Stick();
            if (!me.Flying || b.Over) { mind = Mind.Hunt; moodLeft = 0f; lastHp = Rules.Health; return s; }

            // How it feels
            if (me.Hp < lastHp) sore = 0.7f;
            lastHp = me.Hp;
            sore -= dt; moodLeft -= dt; rocketIn -= dt; rollIn -= dt;
            var there = old.Pos + old.Vel * (late * dt * 0.8f); // it can guess what it doesn't see yet
            Vector3 to = there - me.Pos;
            float gap = Mathf.Max(1f, to.magnitude);
            var ahead = to / gap;
            float mine = Battle.Angle(me.Fwd, ahead), theirs = Battle.Angle(old.Fwd, -ahead);
            bool behindMe = old.Flying && theirs < 16f && gap < 380f && mine > 75f;

            round = old.Flying && gap < 220f && mine > 40f && theirs > 40f ? round + dt : Mathf.Max(0f, round - dt * 2f);

            if (mind != Mind.Shake && (behindMe || sore > 0.4f && mine > 50f) && moodLeft < 1.2f)
            {
                if (Yes(nerve * 0.12f)) { mind = Mind.Shake; moodLeft = Any(1.4f, 3f); side = Vector3.Dot(ahead, me.Right) > 0f ? 1f : -1f; climb = Any(-0.5f, 0.9f); }
            }
            else if (round > bored)
            {
                // Round and round each other, and neither gets anywhere: out of it, and back from further off
                round = 0f; bored = Any(2.2f, 5f);
                mind = Mind.Leave; moodLeft = Any(1.6f, 3.4f);
                exit = (Yes(0.5f) ? me.Fwd : -me.Fwd * 0.3f + old.Fwd * -1f) + new Vector3(Any(-0.4f, 0.4f), Any(-0.35f, 0.5f), Any(-0.4f, 0.4f));
            }
            else if (moodLeft <= 0f)
            {
                mind = Mind.Hunt; moodLeft = Any(0.6f, 1.6f); fetch = -1;
                float best = 420f;
                for (int k = 0; k < Battle.Balloons; k++)
                {
                    if (b.Floats[k].Back > 0f) continue;
                    var gift = b.Floats[k].Gift;
                    float want = gift == Gift.Repair ? (me.Hp < 55f ? 1.6f : me.Hp < 80f ? 0.5f : 0f) : gift == Gift.Rockets ? (me.Rockets == 0 ? 0.9f : 0.2f) : 0.7f;
                    var way = b.Float(k) - me.Pos;
                    float far = way.magnitude / Mathf.Max(0.01f, want) * (1f + Battle.Angle(me.Fwd, way.normalized) / 90f);
                    if (far < best) { best = far; fetch = k; }
                }
                if (fetch >= 0 && gap > 160f && Yes(greed)) { mind = Mind.Fetch; moodLeft = 4f; }
            }

            // Where it wants to go
            if ((offLeft -= dt) <= 0f) { offLeft = Any(0.35f, 0.9f); offTo = new Vector3(Any(-1f, 1f), Any(-1f, 1f), Any(-1f, 1f)) * (wobble * Mathf.Deg2Rad); }
            off += (offTo - off) * (4f * dt);
            Vector3 lead = Battle.Lead(me.Pos, there, old.Vel, Rules.GunSpeed) - me.Pos, aim = Battle.Unit(lead, ahead) + off;
            float lined = Battle.Angle(me.Fwd, Battle.Unit(lead, ahead));
            Vector3 way2;
            switch (mind)
            {
                case Mind.Shake:
                    way2 = me.Fwd + me.Right * (side * 1.5f) + Vector3.up * (climb * 0.8f);
                    s.Brake = me.Energy > 25f && gap < 260f;
                    if (sore > 0f && me.RollIn <= 0f && rollIn <= 0f) { rollIn = 1f; s.Roll = Yes(wits * 0.7f); }
                    if (moodLeft < 0.1f && behindMe) { side = -side; climb = Any(-0.7f, 0.9f); moodLeft = Any(0.8f, 1.8f); }
                    break;
                case Mind.Leave:
                    way2 = exit;
                    s.Boost = true;
                    if (sore > 0f && me.RollIn <= 0f && rollIn <= 0f) { rollIn = 1f; s.Roll = Yes(wits); }
                    break;
                case Mind.Fetch when fetch >= 0 && b.Floats[fetch].Back <= 0f:
                    way2 = b.Float(fetch) - me.Pos;
                    s.Boost = way2.magnitude > 200f && Battle.Angle(me.Fwd, way2.normalized) < 20f && me.Energy > 40f;
                    s.Guns = Battle.Angle(me.Fwd, way2.normalized) < 2.5f && way2.magnitude < 380f;
                    break;
                default:
                    if (mind == Mind.Fetch) { mind = Mind.Hunt; moodLeft = 0f; }
                    if (!old.Flying) { way2 = -me.Pos + Vector3.up * 200f; break; }
                    way2 = aim;
                    if (gap < 75f && theirs < 40f && mine < 40f) way2 = me.Fwd + me.Right * (Vector3.Dot(ahead, me.Right) > 0f ? -1f : 1f) + Vector3.up * 0.5f; // on a collision course
                    else if (mine > 55f && gap < 300f) s.Brake = me.Energy > 30f;       // turning tightly after it
                    else if (mine < 30f && gap < 95f && theirs > 90f) s.Brake = true;   // not to fly past it
                    else if (gap > 330f && mine < 35f) s.Boost = me.Energy > 45f || me.Boosting && me.Energy > 12f;
                    break;
            }

            // The trigger: in bursts, so the guns keep cool
            rest -= dt;
            bool chance = old.Flying && old.Seen && lined < cone && gap < 430f && mind != Mind.Shake;
            if (chance && rest <= 0f)
            {
                s.Guns = true;
                if ((burst += dt) > 1.6f || me.Heat > 86f) { burst = 0f; rest = Any(0.3f, 0.8f); }
            }
            if (me.Lock >= 1f && rocketIn <= 0f && old.Flying) { rocketIn = Any(2.2f, 6f); s.Rocket = gap > 90f; }

            // A rocket is coming: roll when it is near, if it has its wits about it. Flares are for when it can't, or when the rocket would be the end of it
            int shot = b.Coming(i, out float far2);
            if (shot >= 0 && far2 < 125f && answered != shot * 1000 + (int)(b.Shots[shot].Left / 20f))
            {
                answered = shot * 1000 + (int)(b.Shots[shot].Left / 20f);
                if (Yes(wits)) { if (me.FlareIn <= 0f && (me.RollIn > 0f || me.Hp <= Rules.RocketDamage)) s.Flares = true; else s.Roll = true; }
            }
            if (shot < 0) answered = -1;

            // Never mind all that if there is rock ahead
            way2 = Battle.Unit(way2, me.Fwd);
            float reach = me.Speed * 2.1f;
            for (float t = 14f; t < reach; t += 13f)
            {
                var spot = me.Pos + Vector3.Lerp(me.Fwd, way2, Mathf.Clamp01(t / reach) * 0.6f).normalized * t;
                float room = World.Solid(b.Tick + (int)(t / me.Speed * 60f), spot, out var away), want = 13f + t * 0.07f;
                if (room > want) continue;
                float close = 1f - t / reach * 0.75f;
                way2 = Battle.Unit(me.Fwd * 0.35f + (away + Vector3.up * 0.45f) * (0.7f + 1.3f * close), Vector3.up);
                if (t < reach * 0.6f) { s.Brake = me.Energy > 5f; s.Boost = false; }
                break;
            }
            // Nor near the water, nor out at the edges
            float below = me.Pos.y + me.Fwd.y * me.Speed * 1.3f;
            if (below < 26f) way2.y = Mathf.Max(way2.y, 0.12f + (26f - below) * 0.03f);
            if (me.Pos.y > Rules.CeilingWarn) way2.y = Mathf.Min(way2.y, -0.15f);
            var flat = new Vector3(me.Pos.x, 0f, me.Pos.z);
            if (flat.magnitude > Rules.Warn && Vector3.Dot(me.Fwd, flat) > 0f) way2 -= flat.normalized * 1.2f;

            s.Fly = Battle.Steer(me, Battle.Unit(way2, me.Fwd), 3.2f) * hands;
            return s;
        }
    }
}
