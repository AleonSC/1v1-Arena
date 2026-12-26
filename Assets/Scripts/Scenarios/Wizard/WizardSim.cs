using System.Collections.Generic;
using UnityEngine;

namespace Wizardry
{
    /// <summary>What a player does during one tick. Move: x right, y forward. Look: degrees, x right, y up.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        /// <summary>Spells held down, and pressed since the last tick: a bit each.</summary>
        public int Held, Taps;
    }

    /// <summary>Things that happen in a duel, for eyes and ears. Who did it, or whom it happened to.</summary>
    public enum Ev
    {
        Raise, Cast, Denied,                    // starts a spell; it leaves the wand; not ready yet
        Hit, Burst, Fizzle, Clash, Steam,       // who is hurt; a fireball goes off; a bolt hits stone; two bolts meet; fire meets frost
        WardUp, Ward, WardDown, Reflect,        // Ward: something hit it
        Rune, Lift, Drop, Land,                 // the circle is drawn; it takes someone; lets go; back on the floor
        Freeze, Crack, Shatter, Thaw,           // Crack: whoever is inside fights it
        Orb, Hole, Swallow, Implode,
        Lightning, Lock, Unlock,                // At, To: from where to where. Unlock: who won, or -1
        Blink, Down,
    }

    public struct Event
    {
        public Ev Kind;
        public int Who;
        public Spell What;
        public Vector3 At, To;
    }

    /// <summary>One wizard.</summary>
    public class Mage
    {
        public Vector2 Pos, Vel, Shove;
        public float High, Rise;                // feet above the floor, and how fast
        public float Yaw, Pitch;                // where they aim; up is above 0
        public float Hp = Rules.Full;
        public readonly int[] Cool = new int[SpellBook.Count];
        public int Casting = -1, F, Busy;       // the spell being cast and for how long; ticks until the next can start
        public int Wish = -1, WishAge;          // pressed a moment too early
        public int Last = -1, Since = 999;      // the last spell that left the wand, and when
        public int Frozen, Warm;                // ticks left in the ice; and before it can catch them again
        public int Lifted, Light;               // the same for levitation
        public int Stun, Hurt = 999, Burning, Ghost; // Hurt: since the last blow. Ghost: in between two places
        public Vector2 From, HurtWay;           // where a blink started; which way the last blow pushed
        public int Held;

        public bool Down => Hp <= 0f;
        public bool Aloft => High > 0.02f || Lifted > 0;
        public bool Helpless => Frozen > 0 || Stun > 0 || Down;
        public Vector3 Feet => new Vector3(Pos.x, High, Pos.y);
        public Vector3 Heart => new Vector3(Pos.x, High + 1.15f, Pos.y);
        public Vector3 Way => Sight.Way(Yaw, Pitch);
        public bool Ready(Spell s) => Cool[(int)s] == 0;
    }

    public enum Shot { None, Spark, Fire, Frost, Orb }

    /// <summary>Something flying.</summary>
    public struct Missile
    {
        public Shot Kind;
        public int Owner, Age, Might;           // Might: how many sparks it takes to stop it
        public Vector3 At, Vel;
        public bool Bounced;

        public float Size => Kind == Shot.Fire ? Rules.FireSize : Kind == Shot.Frost ? Rules.FrostSize : Kind == Shot.Orb ? Rules.OrbSize : Rules.SparkSize;
        public Spell Spell => Kind == Shot.Fire ? Spell.Fireball : Kind == Shot.Frost ? Spell.Freeze : Kind == Shot.Orb ? Spell.Vortex : Spell.Spark;
    }

    /// <summary>A curved wall of light that stays where it was made.</summary>
    public struct Ward
    {
        public Vector2 At;
        public float Yaw, Hp;
        public int Life, Age, Struck;           // Struck: ticks since something hit it
        public bool Up => Life > 0;

        public Vector2 Front => Sight.Flat(Yaw);

        /// <summary>Where a way from a to b crosses it, or 2.</summary>
        public float Cross(Vector3 a, Vector3 b, float thick)
        {
            Vector2 p = new Vector2(a.x, a.z) - At, d = new Vector2(b.x - a.x, b.z - a.z);
            float best = 2f, aa = d.sqrMagnitude;
            if (!Up || aa < 1e-9f) return best;
            float bb = Vector2.Dot(p, d), r = Rules.WardRadius + thick, root = bb * bb - aa * (p.sqrMagnitude - r * r);
            if (root < 0f) return best;
            root = Mathf.Sqrt(root);
            for (int s = -1; s <= 1; s += 2)
            {
                float t = (-bb + s * root) / aa;
                if (t < 0f || t > 1f || t >= best) continue;
                var at = p + d * t;
                float y = Mathf.Lerp(a.y, b.y, t);
                if (y < Rules.WardHeight + thick && Vector2.Angle(at, Front) < Rules.WardBend + thick * 40f) best = t;
            }
            return best;
        }
    }

    /// <summary>A circle on the floor that lifts whoever steps on it.</summary>
    public struct Rune
    {
        public Vector2 At;
        public int Life, Age;
        public bool Up => Life > 0;
        public bool Armed => Up && Age >= Rules.RuneArm;
    }

    /// <summary>A vortex, open.</summary>
    public struct Hole
    {
        public Vector3 At;
        public int Life, Fed;
        public bool Up => Life > 0;
    }

    /// <summary>Where the camera of a player is, and what they aim at. Part of the rules, as spells go where the crosshair is.</summary>
    public static class Sight
    {
        public const float Lowest = -42f, Highest = 38f;

        public static Vector2 Flat(float yaw) { float a = yaw * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }

        public static Vector3 Way(float yaw, float pitch)
        {
            float a = yaw * Mathf.Deg2Rad, b = pitch * Mathf.Deg2Rad, c = Mathf.Cos(b);
            return new Vector3(Mathf.Sin(a) * c, Mathf.Sin(b), Mathf.Cos(a) * c);
        }

        /// <summary>Behind the right shoulder; closer where there is stone in the way.</summary>
        public static Vector3 Eye(Vector3 feet, float yaw, float pitch)
        {
            Vector2 f = Flat(yaw);
            Vector3 way = Way(yaw, pitch), right = new Vector3(f.y, 0f, -f.x), neck = feet + Vector3.up * 1.52f;
            neck += right * Hall.Clear(neck, right, 0.62f, false);
            var back = -way + Vector3.up * 0.1f;
            float far = back.magnitude * 2.75f;
            back.Normalize();
            return neck + back * Hall.Clear(neck, back, far);
        }

        /// <summary>Where the wand ends when it points somewhere.</summary>
        public static Vector3 Tip(Mage m)
        {
            Vector2 f = Flat(m.Yaw);
            Vector3 chest = m.Feet + Vector3.up * 1.36f, out_ = new Vector3(f.y, 0f, -f.x) * 0.2f + m.Way * 0.78f;
            float far = out_.magnitude;
            return chest + out_ / far * Hall.Free(chest, out_ / far, far, 0.05f, false);
        }
    }

    /// <summary>
    /// The rules of the duel: 60 steps a second, no scene objects. What spells cost is in Spells.cs, along with the other numbers.
    /// </summary>
    public class Sim
    {
        public const float Dt = 1f / 60f;
        const int Missiles = 16;

        public readonly Mage[] P = { new Mage(), new Mage() };
        public readonly Missile[] Air = new Missile[Missiles];
        public readonly Ward[] Wards = new Ward[2];
        public readonly Rune[] Runes = new Rune[2];
        public readonly Hole[] Holes = new Hole[2];
        /// <summary>Lightning against lightning: how long it has been going on (0: it isn't), and who is winning (-1 Player 2 .. 1 Player 1).</summary>
        public int LockT;
        public float LockV;
        public int Tick;
        public int Winner = -2; // -1: both at once
        public readonly List<Event> Events = new List<Event>();

        public bool Over => Winner != -2;
        public bool Locked => LockT > 0;

        public Sim()
        {
            for (int i = 0; i < 2; i++) { P[i].Pos = new Vector2(0f, i == 0 ? -Hall.Start : Hall.Start); P[i].Yaw = i * 180f; }
        }

        void Say(Ev kind, int who, Spell what, Vector3 at, Vector3 to = default) => Events.Add(new Event { Kind = kind, Who = who, What = what, At = at, To = to });

        // ---------------------------------------------------------------- one tick

        public void Step(in Pad a, in Pad b)
        {
            Tick++;
            for (int i = 0; i < 2; i++) Act(i, i == 0 ? a : b);
            GoOff(a, b);
            if (Locked) Struggle(a, b);
            for (int i = 0; i < 2; i++) Walk(i, i == 0 ? a : b);
            Apart();
            for (int i = 0; i < 2; i++) Swirl(i);
            Circles();
            for (int i = 0; i < 2; i++) Shield(i);
            Fly();
            for (int i = 0; i < 2; i++) Count(P[i], i);
            if (!Over && (P[0].Down || P[1].Down)) Winner = P[0].Down && P[1].Down ? -1 : P[0].Down ? 1 : 0;
        }

        static void Tock(ref int t) { if (t > 0) t--; }

        void Count(Mage m, int who)
        {
            for (int s = 0; s < m.Cool.Length; s++) Tock(ref m.Cool[s]);
            Tock(ref m.Busy); Tock(ref m.Warm); Tock(ref m.Stun); Tock(ref m.Ghost);
            if (m.Lifted == 0) Tock(ref m.Light);
            m.Since = Mathf.Min(m.Since + 1, 999); m.Hurt = Mathf.Min(m.Hurt + 1, 999);
            if (m.Burning > 0)
            {
                m.Burning--;
                if (!m.Down) m.Hp = Mathf.Max(0.5f, m.Hp - Rules.Burn / 90f); // never what finishes them
            }
            if (m.Frozen > 0 && --m.Frozen == 0) { m.Warm = Rules.FreezeRest; Say(Ev.Thaw, who, Spell.Freeze, m.Heart); }
        }

        // ---------------------------------------------------------------- casting

        readonly int[] done = { -1, -1 }; // the spell each of them finishes in this tick, or -1

        void Act(int who, in Pad pad)
        {
            var m = P[who];
            done[who] = -1;
            int fresh = (pad.Held | pad.Taps) & ~m.Held | pad.Taps;
            m.Held = pad.Held;
            m.Yaw = Mathf.Repeat(m.Yaw + pad.Look.x, 360f);
            m.Pitch = Mathf.Clamp(m.Pitch + pad.Look.y, Sight.Lowest, Sight.Highest);
            if (m.Down) return;
            if (Locked) { LockV += (who == 0 ? 1f : -1f) * ((fresh & 1) != 0 && LockT >= Rules.LockReady ? Rules.LockPush : 0f); return; }

            if (m.Frozen > 0)
            {
                if (fresh == 0) return;
                m.Frozen = Mathf.Max(1, m.Frozen - Rules.ThawPerTap);
                Say(Ev.Crack, who, Spell.Freeze, m.Heart);
                return;
            }

            for (int s = SpellBook.Count - 1; s >= 0; s--)
            {
                if ((fresh & 1 << s) == 0) continue;
                if (m.Cool[s] > 14) { if (s != 0) Say(Ev.Denied, who, (Spell)s, m.Heart); }
                else if (m.Casting != s) { m.Wish = s; m.WishAge = 0; break; }
            }
            if (m.Wish >= 0 && ++m.WishAge > 20) m.Wish = -1;

            if (m.Casting < 0 && m.Busy == 0 && m.Stun == 0 && m.Ghost == 0)
            {
                int s = m.Wish >= 0 && m.Cool[m.Wish] == 0 ? m.Wish : (pad.Held & 1) != 0 && m.Cool[0] == 0 && m.Wish < 0 ? 0 : -1;
                if (s == (int)Spell.Blink && m.Lifted > 0) s = m.Wish = -1;
                if (s >= 0) { m.Casting = s; m.F = 0; m.Wish = -1; Say(Ev.Raise, who, (Spell)s, Sight.Tip(m)); }
            }
            if (m.Casting < 0) return;
            var spell = (Spell)m.Casting;
            if (++m.F < SpellBook.Of(spell).Windup) return;
            m.Casting = -1;
            m.Busy = SpellBook.Of(spell).Rest;
            m.Cool[(int)spell] = SpellBook.Of(spell).Cooldown;
            m.Last = (int)spell; m.Since = 0;
            done[who] = (int)spell;
        }

        /// <summary>
        /// What was finished in this tick. If both finish at once, both spells count, and it doesn't matter who is who:
        /// first whoever blinks away, then what flies or stands, and then lightning, as it hits right away.
        /// </summary>
        void GoOff(in Pad a, in Pad b)
        {
            for (int turn = 0; turn < 2; turn++)
                for (int i = 0; i < 2; i++)
                    if (done[i] >= 0 && done[i] != (int)Spell.Lightning && done[i] == (int)Spell.Blink == (turn == 0)) Release(i, (Spell)done[i], (i == 0 ? a : b).Move);
            bool one = done[0] == (int)Spell.Lightning, two = done[1] == (int)Spell.Lightning;
            if (one || two) Lightning(one, two);
        }

        void Release(int who, Spell spell, Vector2 move)
        {
            var m = P[who];
            Say(Ev.Cast, who, spell, Sight.Tip(m));
            switch (spell)
            {
                case Spell.Spark: Launch(who, Shot.Spark, Rules.SparkSpeed, 1); break;
                case Spell.Fireball: Launch(who, Shot.Fire, Rules.FireSpeed, 3); break;
                case Spell.Freeze: Launch(who, Shot.Frost, Rules.FrostSpeed, 3); break;
                case Spell.Vortex: Launch(who, Shot.Orb, Rules.OrbSpeed, 4); Say(Ev.Orb, who, spell, Sight.Tip(m)); break;
                case Spell.Barrier:
                    Wards[who] = new Ward { At = m.Pos + Sight.Flat(m.Yaw) * 0.1f, Yaw = m.Yaw, Hp = Rules.WardHealth, Life = Rules.WardLife, Struck = 999 };
                    Say(Ev.WardUp, who, spell, m.Heart + new Vector3(Sight.Flat(m.Yaw).x, 0f, Sight.Flat(m.Yaw).y) * Rules.WardRadius);
                    break;
                case Spell.Levitation:
                    Runes[who] = new Rune { At = Spot(who), Life = Rules.RuneLife };
                    Say(Ev.Rune, who, spell, new Vector3(Runes[who].At.x, 0f, Runes[who].At.y));
                    break;
                case Spell.Blink:
                    var way = move.sqrMagnitude > 0.04f ? move.normalized : Vector2.up;
                    Vector2 f = Sight.Flat(m.Yaw), to = m.Pos + (f * way.y + new Vector2(f.y, -f.x) * way.x) * Rules.BlinkFar;
                    m.From = m.Pos;
                    m.Pos = Hall.Inside(to, Rules.Radius);
                    m.Ghost = Rules.BlinkFor; m.Shove = Vector2.zero; m.Burning = 0;
                    Say(Ev.Blink, who, spell, new Vector3(m.From.x, m.High + 1f, m.From.y), m.Feet + Vector3.up);
                    break;
            }
        }

        /// <summary>What the crosshair of a player is on.</summary>
        public Vector3 Aim(int who)
        {
            var m = P[who];
            var o = P[1 - who];
            Vector3 eye = Sight.Eye(m.Feet, m.Yaw, m.Pitch), way = m.Way;
            float skip = Mathf.Max(0f, Vector3.Dot(m.Heart - eye, way)); // nothing in between them and their own camera
            float far = skip + Hall.Free(eye + way * skip, way, 40f, 0f);
            float on = Body(o, eye, way, 0.1f);
            if (on < far && on > 0f) far = on;
            return eye + way * far;
        }

        /// <summary>How far along a line it meets somebody, or a lot if it misses them.</summary>
        static float Body(Mage o, Vector3 from, Vector3 way, float thick)
        {
            const float miss = 1e6f;
            if (o.Ghost > 0) return miss;
            Vector3 low = o.Feet + Vector3.up * Rules.Radius, up = Vector3.up * (Rules.Height - Rules.Radius * 2f), w = from - low;
            float b = Vector3.Dot(way, up), c = up.sqrMagnitude, d = Vector3.Dot(way, w), e = Vector3.Dot(up, w), den = c - b * b;
            float t = den > 1e-5f ? Mathf.Clamp01((e - b * d) / den) : 0f, s = Mathf.Max(0f, b * t - d);
            return (w + way * s - up * t).magnitude < Rules.Radius + thick ? Mathf.Max(0f, s - 0.25f) : miss;
        }

        void Launch(int who, Shot kind, float speed, int might)
        {
            var m = P[who];
            Vector3 tip = Sight.Tip(m), to = Aim(who) - tip;
            var way = Vector3.Dot(to, m.Way) > 0.8f ? to.normalized : m.Way;
            int free = 0;
            for (int i = 0; i < Air.Length; i++)
            {
                if (Air[i].Kind == Shot.None) { free = i; break; }
                if (Air[i].Kind == Shot.Spark && Air[i].Age > Air[free].Age) free = i;
            }
            Air[free] = new Missile { Kind = kind, Owner = who, Might = might, At = tip, Vel = way * speed };
        }

        /// <summary>Where on the floor a rune goes: under the crosshair, or right in the rival's way if that's what it's on.</summary>
        Vector2 Spot(int who)
        {
            var m = P[who];
            var o = P[1 - who];
            Vector3 eye = Sight.Eye(m.Feet, m.Yaw, m.Pitch), to = o.Heart - eye;
            if (!o.Aloft && Vector3.Angle(to, m.Way) < 4.5f && Hall.Free(eye, to.normalized, to.magnitude, 0f, false) >= to.magnitude - 0.01f)
                return Hall.Inside(o.Pos + o.Vel * 0.3f, 0.2f);
            var at = Aim(who);
            var off = Vector2.ClampMagnitude(new Vector2(at.x, at.z) - m.Pos, Rules.RuneReach);
            return Hall.Inside(m.Pos + off, 0.2f);
        }

        // ---------------------------------------------------------------- lightning

        /// <summary>From where, which way, and how far it is to stone, to the rival and to their barrier.</summary>
        struct Bolt
        {
            public Vector3 Tip, Way;
            public float Far, Body, Shield;
            public bool Hit, Meets; // Meets: the rival's own
        }

        /// <summary>From one of them, or from both at once.</summary>
        void Lightning(bool one, bool two)
        {
            Bolt a = Trace(0), b = Trace(1); // before anybody is hurt
            for (int i = 0; i < 2; i++) if (i == 0 ? one : two) Say(Ev.Cast, i, Spell.Lightning, (i == 0 ? a : b).Tip);
            if (one && a.Meets || two && b.Meets)
            {
                LockT = 1; LockV = 0f;
                foreach (var m in P) { m.Casting = -1; m.Wish = -1; m.Last = (int)Spell.Lightning; m.Since = 0; m.Cool[(int)Spell.Lightning] = SpellBook.Of(Spell.Lightning).Cooldown; m.Shove = Vector2.zero; }
                Say(Ev.Lock, one && a.Meets ? 0 : 1, Spell.Lightning, a.Tip, b.Tip);
                return;
            }
            if (one) Strike(0, a);
            if (two) Strike(1, b);
        }

        Bolt Trace(int who)
        {
            var m = P[who];
            var o = P[1 - who];
            Vector3 tip = Sight.Tip(m), aim = Aim(who), way = (aim - tip).normalized;
            if (Vector3.Dot(way, m.Way) < 0.3f) way = m.Way;
            float far = Hall.Free(tip, way, Rules.BoltReach, 0.05f), body = Body(o, tip, way, Rules.BoltWidth);
            float shield = Wards[1 - who].Cross(tip, tip + way * far, 0f) * far;
            bool hit = body < far && body < shield;
            // Theirs is about to go off, or just did: they meet in the middle.
            bool same = o.Casting == (int)Spell.Lightning && o.F >= SpellBook.Of(Spell.Lightning).Windup - Rules.LockWindow || o.Last == (int)Spell.Lightning && o.Since < Rules.LockWindow;
            return new Bolt { Tip = tip, Way = way, Far = far, Body = body, Shield = shield, Hit = hit, Meets = hit && same && !o.Helpless && Vector3.Angle(o.Way, -way) < 30f };
        }

        void Strike(int who, in Bolt bolt)
        {
            var m = P[who];
            Vector3 tip = bolt.Tip, way = bolt.Way;
            float far = bolt.Far, body = bolt.Body, shield = bolt.Shield;
            if (shield < far && shield < body)
            {
                var at = tip + way * shield;
                Say(Ev.Lightning, who, Spell.Lightning, tip, at);
                bool back = Wards[1 - who].Age < Rules.WardPerfect;
                Batter(1 - who, back ? 0f : Rules.BoltHurt * 2f, Spell.Lightning, at);
                if (!back) return;
                Say(Ev.Reflect, 1 - who, Spell.Lightning, at);
                Say(Ev.Lightning, 1 - who, Spell.Lightning, at, m.Heart);
                Hurt(who, Rules.BoltHurt, Spell.Lightning, m.Heart, -way * 4f);
                return;
            }
            Say(Ev.Lightning, who, Spell.Lightning, tip, tip + way * Mathf.Min(far, body));
            if (bolt.Hit) Hurt(1 - who, Rules.BoltHurt, Spell.Lightning, tip + way * body, way * 5f);
            else Say(Ev.Fizzle, who, Spell.Lightning, tip + way * far);
        }

        /// <summary>Wands locked: whoever hammers faster drives the light into the other.</summary>
        void Struggle(in Pad a, in Pad b)
        {
            LockT++;
            LockV *= 0.9985f;
            foreach (var m in P) { m.Vel = m.Shove = Vector2.zero; m.Since = Mathf.Min(m.Since, 20); }
            bool end = LockT > Rules.LockLasts;
            if (Mathf.Abs(LockV) < 1f && !end && !P[0].Down && !P[1].Down) return;
            int won = Mathf.Abs(LockV) < 0.04f ? -1 : LockV > 0f ? 0 : 1;
            LockT = 0;
            Say(Ev.Unlock, won, Spell.Lightning, P[0].Heart, P[1].Heart);
            for (int i = 0; i < 2; i++)
            {
                P[i].Busy = 20;
                if (i == won) continue;
                var way = P[i].Heart - P[1 - i].Heart;
                Hurt(i, won < 0 ? Rules.LockHurt * 0.5f : Rules.LockHurt, Spell.Lightning, P[i].Heart, way.normalized * 9f);
                P[i].Stun = 34;
            }
        }

        // ---------------------------------------------------------------- getting hurt

        void Hurt(int who, float damage, Spell what, Vector3 at, Vector3 shove)
        {
            var m = P[who];
            if (m.Down || m.Ghost > 0) return;
            bool ice = m.Frozen > 0;
            if (ice)
            {
                damage += Rules.Shatter;
                m.Frozen = 0; m.Warm = Rules.FreezeRest;
                Say(Ev.Shatter, who, what, m.Heart);
            }
            m.Hp = Mathf.Max(0f, m.Hp - damage);
            m.Hurt = 0;
            var push = new Vector2(shove.x, shove.z);
            m.HurtWay = push.sqrMagnitude > 1e-4f ? push.normalized : -Sight.Flat(m.Yaw);
            m.Shove = m.Shove * 0.5f + push;
            Say(Ev.Hit, who, what, at, at + shove);
            if (what != Spell.Spark || ice)
            {
                m.Stun = Mathf.Max(m.Stun, 14);
                if (m.Casting > 0) { m.Cool[m.Casting] = 40; m.Casting = -1; } // the spell is lost, but not for long
            }
            if (!m.Down) return;
            m.Casting = m.Wish = -1; m.Lifted = 0; m.Stun = 0;
            Say(Ev.Down, who, what, m.Heart);
        }

        void Batter(int whose, float damage, Spell what, Vector3 at)
        {
            ref var w = ref Wards[whose];
            w.Hp -= damage; w.Struck = 0;
            Say(Ev.Ward, whose, what, at);
            if (w.Hp > 0f) return;
            w.Life = 0;
            Say(Ev.WardDown, whose, what, at);
        }

        /// <summary>A blast: less further out, nothing behind a barrier or a pillar. owner: -1 if it's as much the one's as the other's.</summary>
        void Blast(int owner, Vector3 at, float reach, float damage, float shove, Spell what, int spared)
        {
            for (int i = 0; i < 2; i++)
            {
                if (i == spared) continue;
                var m = P[i];
                var off = m.Heart - at;
                float near = off.magnitude;
                off.y = 0f;
                float far = Mathf.Max(0f, Mathf.Min(near, (m.Feet + Vector3.up * 0.3f - at).magnitude) - Rules.Radius);
                if (far > reach || near > 0.01f && Hall.Free(at + (m.Heart - at) / near * 0.12f, (m.Heart - at) / near, near, 0f, false) < near - Rules.Radius - 0.15f) continue;
                if (Wards[owner < 0 ? i : 1 - owner].Cross(at, m.Heart, 0f) <= 1f) continue;
                float k = 1f - far / reach;
                if (i == owner) k *= 0.5f;
                Hurt(i, damage * (0.35f + 0.65f * k), what, m.Heart, off.normalized * shove * (0.4f + 0.6f * k));
            }
        }

        // ---------------------------------------------------------------- what flies

        void Fly()
        {
            for (int i = 0; i < Air.Length; i++)
                if (Air[i].Kind != Shot.None) Move(ref Air[i]);
            for (int i = 0; i < 2; i++)
                if (opened[i].Up) { Holes[i] = opened[i]; opened[i] = default; }

            // Two that meet wear each other down.
            for (int i = 0; i < Air.Length; i++)
                for (int j = i + 1; j < Air.Length; j++)
                {
                    ref var a = ref Air[i];
                    ref var b = ref Air[j];
                    if (a.Kind == Shot.None || b.Kind == Shot.None || a.Owner == b.Owner) continue;
                    if (Apart(a, b) > a.Size + b.Size + 0.28f) continue;
                    var at = (a.At + b.At) * 0.5f;
                    bool steam = a.Kind == Shot.Fire && b.Kind == Shot.Frost || a.Kind == Shot.Frost && b.Kind == Shot.Fire;
                    bool both = a.Kind == Shot.Fire && b.Kind == Shot.Fire;
                    int left = a.Might - b.Might;
                    Say(steam ? Ev.Steam : Ev.Clash, a.Owner, a.Spell, at);
                    if (both) Burst(-1, at, -1); // one blast, from both of them
                    if (left <= 0) End(ref a, a.Kind == Shot.Fire && !steam && !both);
                    if (left >= 0) End(ref b, b.Kind == Shot.Fire && !steam && !both);
                    if (left > 0) a.Might = left; else if (left < 0) b.Might = -left;
                }
        }

        /// <summary>How close two missiles came to each other during this tick.</summary>
        static float Apart(in Missile a, in Missile b)
        {
            Vector3 off = a.At - b.At, way = (a.Vel - b.Vel) * Dt;
            float t = Mathf.Clamp01(Vector3.Dot(off, way) / Mathf.Max(way.sqrMagnitude, 1e-6f));
            return (off - way * t).magnitude;
        }

        void End(ref Missile m, bool burst)
        {
            if (burst) Burst(ref m, -1);
            m.Kind = Shot.None;
        }

        void Burst(ref Missile m, int spared)
        {
            m.Kind = Shot.None;
            Burst(m.Owner, m.At, spared);
        }

        void Burst(int owner, Vector3 at, int spared)
        {
            Say(Ev.Burst, owner, Spell.Fireball, at);
            Blast(owner, at, Rules.Splash, Rules.SplashHurt, Rules.FireShove * 0.7f, Spell.Fireball, spared);
        }

        void Move(ref Missile m)
        {
            var o = P[1 - m.Owner];
            float speed = m.Vel.magnitude;
            var way = m.Vel / speed;
            m.Age++;

            // They bend a little towards whoever they are meant for, while that's still ahead.
            var to = o.Heart - m.At;
            float turn = m.Kind == Shot.Fire ? Rules.FireTurn : m.Kind == Shot.Frost ? Rules.FrostTurn : m.Kind == Shot.Orb ? Rules.OrbTurn : Rules.SparkTurn;
            if (!o.Down && o.Ghost == 0 && Vector3.Angle(way, to) < 25f) way = Vector3.RotateTowards(way, to.normalized, turn * Mathf.Deg2Rad * Dt, 0f);
            m.Vel = way * speed;

            // The rival's vortex pulls at it, and swallows it.
            ref var hole = ref Holes[1 - m.Owner];
            if (hole.Up)
            {
                var pull = hole.At - m.At;
                float far = pull.magnitude;
                if (far < 0.6f)
                {
                    hole.Fed++;
                    Say(Ev.Swallow, 1 - m.Owner, m.Spell, m.At);
                    m.Kind = Shot.None;
                    return;
                }
                if (far < Rules.HoleReach) m.Vel = (m.Vel + pull / far * (90f * (1f - far / Rules.HoleReach) * Dt * speed / 12f)).normalized * speed;
                way = m.Vel / speed;
            }
            // Fire into your own vortex sets it off.
            ref var own = ref Holes[m.Owner];
            if (own.Up && m.Kind == Shot.Fire && (own.At - m.At).magnitude < 0.8f) { own.Fed += 4; own.Life = 1; m.Kind = Shot.None; return; }

            float step = speed * Dt;
            float stone = Hall.Free(m.At, way, step, m.Size * 0.6f), body = Body(o, m.At, way, m.Size);
            float ward = Wards[1 - m.Owner].Cross(m.At, m.At + way * step, m.Size * 0.5f) * step;
            float next = Mathf.Min(stone, Mathf.Min(body, ward));
            if (next >= step) { m.At += way * step; if (m.Kind == Shot.Orb && (m.Age >= Rules.OrbFlight || to.magnitude < 1.5f)) Open(ref m); return; }

            m.At += way * next;
            if (m.Kind == Shot.Orb && next < ward) { Open(ref m); return; }
            if (next == ward) { Meet(ref m, way); return; }
            if (next == body)
            {
                if (m.Kind == Shot.Fire)
                {
                    Hurt(1 - m.Owner, Rules.FireHurt, Spell.Fireball, m.At, way * Rules.FireShove);
                    o.Burning = 90;
                    Burst(ref m, 1 - m.Owner);
                }
                else if (m.Kind == Shot.Frost)
                {
                    bool again = o.Frozen > 0;
                    Hurt(1 - m.Owner, Rules.FrostHurt, Spell.Freeze, m.At, way * 2f);
                    if (!again && !o.Down && o.Warm == 0)
                    {
                        o.Frozen = Rules.FrozenFor; o.Stun = 0; o.Burning = 0; o.Lifted = 0; o.Vel = o.Shove = Vector2.zero; o.Casting = o.Wish = -1;
                        Say(Ev.Freeze, 1 - m.Owner, Spell.Freeze, o.Heart);
                    }
                }
                else Hurt(1 - m.Owner, Rules.SparkHurt, Spell.Spark, m.At, way * 1.6f);
                m.Kind = Shot.None;
                return;
            }
            if (m.Kind == Shot.Fire) Burst(ref m, -1);
            else Say(Ev.Fizzle, m.Owner, m.Spell, m.At);
            m.Kind = Shot.None;
        }

        /// <summary>Into a barrier. One that has only just gone up throws it back.</summary>
        void Meet(ref Missile m, Vector3 way)
        {
            int whose = 1 - m.Owner;
            var w = Wards[whose];
            if (w.Age < Rules.WardPerfect && m.Kind != Shot.Orb)
            {
                Say(Ev.Reflect, whose, m.Spell, m.At);
                Wards[whose].Struck = 0;
                var back = P[m.Owner].Heart - m.At;
                m.Vel = Vector3.Slerp(-way, back.normalized, 0.9f) * m.Vel.magnitude * 1.1f;
                m.Owner = whose; m.Bounced = true;
                return;
            }
            float damage = m.Kind == Shot.Fire ? 26f : m.Kind == Shot.Frost ? 10f : m.Kind == Shot.Orb ? 20f : Rules.SparkHurt;
            Batter(whose, damage, m.Spell, m.At);
            m.At -= way * 0.15f;
            if (m.Kind == Shot.Fire) Burst(ref m, -1);
            else if (m.Kind == Shot.Orb) Open(ref m);
            m.Kind = Shot.None;
        }

        // ---------------------------------------------------------------- what stays

        readonly Hole[] opened = new Hole[2]; // in this tick: they pull once everything has flown on, whoever's flew first

        void Open(ref Missile m)
        {
            var at = m.At;
            at.y = Mathf.Clamp(at.y, 1.1f, 3f);
            opened[m.Owner] = new Hole { At = at, Life = Rules.HoleLife };
            Say(Ev.Hole, m.Owner, Spell.Vortex, at);
            m.Kind = Shot.None;
        }

        void Swirl(int owner)
        {
            ref var h = ref Holes[owner];
            if (!h.Up) return;
            for (int i = 0; i < 2; i++)
            {
                var m = P[i];
                if (m.Down || m.Ghost > 0 || m.Frozen > 0) continue;
                var off = new Vector2(h.At.x, h.At.z) - m.Pos;
                float far = off.magnitude;
                if (far > Rules.HoleReach || far < 0.05f || Wards[1 - owner].Cross(h.At, m.Heart, 0f) <= 1f) continue;
                float pull = Rules.HolePull * (1f - 0.55f * far / Rules.HoleReach) * Mathf.Min(1f, far / 0.7f) * (i == owner ? 0.45f : 1f);
                m.Shove += off / far * (pull * Dt);
            }
            if (--h.Life > 0) return;
            Say(Ev.Implode, owner, Spell.Vortex, h.At);
            Blast(owner, h.At, Rules.HoleEdge + (h.Fed > 3 ? 1.2f : 0f), Rules.HoleHurt + Mathf.Min(12f, h.Fed * 3f), 9f, Spell.Vortex, -1);
        }

        void Circles()
        {
            for (int i = 0; i < 2; i++) if (Runes[i].Up) { Runes[i].Life--; Runes[i].Age++; }
            for (int k = 0; k < 4; k++)
            {
                int i = k / 2;
                var m = P[i];
                var r = Runes[k % 2 == 0 ? 1 - i : i]; // whoever stands in both is caught by the rival's
                if (!r.Armed || m.Down || m.Ghost > 0 || m.Aloft || m.Light > 0 || (m.Pos - r.At).magnitude > Rules.RuneRadius) continue;
                m.Lifted = Rules.LiftFor; m.Light = Rules.LiftRest;
                m.From = r.At;
                Say(Ev.Lift, i, Spell.Levitation, m.Feet);
            }
        }

        void Shield(int owner)
        {
            ref var w = ref Wards[owner];
            if (!w.Up) return;
            w.Life--; w.Age++; w.Struck = Mathf.Min(w.Struck + 1, 999);
            if (!w.Up) { Say(Ev.WardDown, owner, Spell.Barrier, new Vector3(w.At.x + w.Front.x * Rules.WardRadius, 1.2f, w.At.y + w.Front.y * Rules.WardRadius)); return; }
            // The rival can't walk through it.
            var o = P[1 - owner];
            var off = o.Pos - w.At;
            float far = off.magnitude, gap = far - Rules.WardRadius;
            if (Mathf.Abs(gap) < Rules.Radius && o.High < Rules.WardHeight && Vector2.Angle(off, w.Front) < Rules.WardBend + 10f && far > 0.01f)
                o.Pos = Hall.Inside(w.At + off / far * (Rules.WardRadius + (gap >= 0f ? Rules.Radius : -Rules.Radius)), Rules.Radius);
        }

        // ---------------------------------------------------------------- feet

        void Walk(int who, in Pad pad)
        {
            var m = P[who];
            Vector2 f = Sight.Flat(m.Yaw), go = Vector2.ClampMagnitude(pad.Move, 1f);
            var want = (f * go.y + new Vector2(f.y, -f.x) * go.x) * Rules.Speed * (go.y < -0.3f ? 0.85f : 1f);
            if (m.Casting >= 0) want *= SpellBook.Of((Spell)m.Casting).Pace;
            if (m.Helpless || Locked || m.Lifted > 0) want = Vector2.zero;
            if (m.Lifted > 0) want = Vector2.ClampMagnitude((m.From - m.Pos) * 1.2f, 0.8f); // hangs over the circle
            float grip = m.Aloft ? 0.05f : m.Stun > 0 ? 0.12f : 0.2f;
            m.Vel = m.Frozen > 0 ? Vector2.zero : Vector2.Lerp(m.Vel, want, grip);
            m.Shove *= m.Frozen > 0 ? 0f : m.Aloft ? 0.96f : 0.91f;
            if (m.Ghost == 0) m.Pos = Hall.Inside(m.Pos + (m.Vel + m.Shove) * Dt, Rules.Radius);

            if (m.Lifted > 0)
            {
                m.Lifted--;
                float hang = Rules.LiftHeight + 0.12f * Mathf.Sin(Tick * 0.06f);
                m.Rise = Mathf.Lerp(m.Rise, (hang - m.High) * 3.2f, 0.12f);
                m.High += m.Rise * Dt;
                if (m.Lifted == 0) Say(Ev.Drop, who, Spell.Levitation, m.Feet);
            }
            else if (m.High > 0f || m.Rise > 0f)
            {
                m.Rise -= 17f * Dt;
                m.High += m.Rise * Dt;
                if (m.High > 0f) return;
                float hard = -m.Rise;
                m.High = m.Rise = 0f;
                Say(Ev.Land, who, Spell.Levitation, m.Feet);
                if (hard < 6f || m.Down) return;
                Hurt(who, Rules.DropHurt, Spell.Levitation, m.Feet, Vector3.zero);
            }
            else m.High = m.Rise = 0f;
        }

        void Apart()
        {
            Mage a = P[0], b = P[1];
            var off = b.Pos - a.Pos;
            float far = off.magnitude;
            if (far >= Rules.Radius * 2f || Mathf.Abs(a.High - b.High) > 1.5f) return;
            var push = (far > 1e-4f ? off / far : Vector2.up) * ((Rules.Radius * 2f - far) * 0.5f);
            a.Pos = Hall.Inside(a.Pos - push, Rules.Radius); b.Pos = Hall.Inside(b.Pos + push, Rules.Radius);
        }

        // ---------------------------------------------------------------- as numbers, for online

        public const int Size = 4 + 2 * (29 + SpellBook.Count) + Missiles * 11 + 2 * (7 + 4 + 5);

        class Row
        {
            public float[] D; public int At; public bool Loading;
            public void Do(ref float v) { if (Loading) v = D[At]; else D[At] = v; At++; }
            public void Do(ref int v) { if (Loading) v = (int)D[At]; else D[At] = v; At++; }
            public void Do(ref bool v) { if (Loading) v = D[At] != 0f; else D[At] = v ? 1f : 0f; At++; }
            public void Do(ref Vector2 v) { Do(ref v.x); Do(ref v.y); }
            public void Do(ref Vector3 v) { Do(ref v.x); Do(ref v.y); Do(ref v.z); }
        }

        readonly Row row = new Row();

        public void Save(float[] into, int at) => Go(into, at, false);
        public void Load(float[] from, int at) => Go(from, at, true);

        /// <summary>Returns how many numbers it took.</summary>
        int Go(float[] d, int at, bool loading)
        {
            var r = row;
            r.D = d; r.At = at; r.Loading = loading;
            r.Do(ref Tick); r.Do(ref Winner); r.Do(ref LockT); r.Do(ref LockV);
            foreach (var m in P)
            {
                r.Do(ref m.Pos); r.Do(ref m.Vel); r.Do(ref m.Shove); r.Do(ref m.High); r.Do(ref m.Rise); r.Do(ref m.Yaw); r.Do(ref m.Pitch); r.Do(ref m.Hp);
                for (int s = 0; s < m.Cool.Length; s++) r.Do(ref m.Cool[s]);
                r.Do(ref m.Casting); r.Do(ref m.F); r.Do(ref m.Busy); r.Do(ref m.Last); r.Do(ref m.Since);
                r.Do(ref m.Frozen); r.Do(ref m.Warm); r.Do(ref m.Lifted); r.Do(ref m.Light);
                r.Do(ref m.Stun); r.Do(ref m.Hurt); r.Do(ref m.Burning); r.Do(ref m.Ghost); r.Do(ref m.Held);
                r.Do(ref m.From); r.Do(ref m.HurtWay);
            }
            for (int i = 0; i < Air.Length; i++)
            {
                ref var a = ref Air[i];
                int kind = (int)a.Kind;
                r.Do(ref kind); r.Do(ref a.Owner); r.Do(ref a.Age); r.Do(ref a.Might); r.Do(ref a.At); r.Do(ref a.Vel); r.Do(ref a.Bounced);
                a.Kind = (Shot)kind;
            }
            for (int i = 0; i < 2; i++)
            {
                ref var w = ref Wards[i]; ref var c = ref Runes[i]; ref var h = ref Holes[i];
                r.Do(ref w.At); r.Do(ref w.Yaw); r.Do(ref w.Hp); r.Do(ref w.Life); r.Do(ref w.Age); r.Do(ref w.Struck);
                r.Do(ref c.At); r.Do(ref c.Life); r.Do(ref c.Age);
                r.Do(ref h.At); r.Do(ref h.Life); r.Do(ref h.Fed);
            }
            return r.At - at;
        }
    }
}
