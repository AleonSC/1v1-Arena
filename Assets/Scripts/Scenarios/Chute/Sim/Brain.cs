using UnityEngine;

namespace Chute.Sim
{
    /// <summary>Plays Golden Parachute with the same buttons as a player, and sees no more than what is on the screen.</summary>
    public sealed class Brain
    {
        ChuteSim sim;
        readonly int who;
        readonly float skill;
        readonly System.Random dice;
        float think, tugIn, grabIn = -1f, wander, sway;
        bool dive, dodged, wide;
        Vector3 wish;

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Chance => (float)dice.NextDouble();

        public Brain(ChuteSim sim, int who, float skill, int seed)
        {
            this.sim = sim; this.who = who; this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
        }

        /// <summary>On another machine's copy of the game: that one may be replaced.</summary>
        public Pad Think(ChuteSim on, float dt) { sim = on; return Think(dt); }

        public Pad Think(float dt)
        {
            Diver me = sim.Divers[who], foe = sim.Divers[1 - who];
            var pad = new Pad();
            if (sim.Phase != Phase.Fall) return pad;
            bool mine = sim.Holder == who;

            if (me.Now == Doing.Tug)
            {
                // Tugs as fast as a thumb does, and drags the other towards what is coming up.
                grabIn = -1f; // too late to roll
                if ((tugIn -= dt) <= 0f) { tugIn = 1f / By(3.8f, 6.8f) * (0.75f + 0.5f * Chance); pad.Grab = true; }
                pad.Move = Steer(me, wish);
                return pad;
            }

            wander -= dt;
            if ((think -= dt) <= 0f)
            {
                think = By(0.30f, 0.08f);
                if (mine) Flee(me, foe); else Chase(me, foe);
                Dodge(me);
            }

            if (mine)
            {
                // Here they come: out of the way, if one sees it in time.
                bool coming = foe.Now == Doing.Lunge && (foe.At - me.At).magnitude < 11f;
                if (!coming) dodged = false;
                else if (!dodged)
                {
                    dodged = true;
                    if (me.RollWait <= 0.1f && Chance < By(0.22f, 0.72f)) grabIn = By(0.20f, 0.06f) + 0.10f * Chance;
                }
            }
            if (grabIn >= 0f && (grabIn -= dt) < 0f) pad.Grab = true;
            pad.Move = Steer(me, wish);
            pad.Dive = dive;
            return pad;
        }

        static Vector2 Steer(Diver me, Vector3 to)
        {
            Vector3 ahead = ChuteSim.Way(me.Yaw), right = new Vector3(ahead.z, 0f, -ahead.x);
            return Vector2.ClampMagnitude(new Vector2(Vector3.Dot(to, right), Vector3.Dot(to, ahead)), 1f);
        }

        void Chase(Diver me, Diver foe)
        {
            bool loose = sim.Holder < 0;
            Vector3 at = sim.Pack, going = loose ? sim.PackGoing : foe.Going, to = at - me.At;
            float far = to.magnitude;
            // Where it will be, not where it is.
            Vector3 aim = ChuteSim.Flat(to + (going - me.Going) * Mathf.Min(far / 24f, 0.6f));
            wish = aim.magnitude > 0.4f ? aim / Mathf.Max(aim.magnitude, 4f) : Vector3.zero;

            // Head first until it's level, and early enough out of it.
            float under = -to.y, closing = going.y - me.Going.y;
            dive = under - closing * By(0.15f, 0.42f) > (dive ? 0.5f : 2f);

            if (grabIn >= 0f || me.LungeWait > 0f || !me.Able) return;
            if (loose)
            {
                // From here arms are quicker than falling, but so are the other's.
                if (far < By(5f, 9f) && far > Rules.Reach && me.Butter <= 0f) grabIn = By(0.3f, 0.05f) * Chance;
                else if (far > 7f && (foe.At - me.At).magnitude < 7f && (foe.At - at).magnitude < far && Chance < By(0.1f, 0.35f)) grabIn = 0.05f;
                return;
            }
            float reach = By(7f, 10.5f);
            if (far > reach || foe.Safe > 0.15f) return;
            // The good ones wait until there's no roll left, or go when it's too close for one.
            bool open = foe.RollWait > 0.35f || foe.Now == Doing.Tumble || far < 4.5f;
            if (open || Chance < By(0.30f, 0.10f)) grabIn = By(0.35f, 0.03f) * Chance;
        }

        void Flee(Diver me, Diver foe)
        {
            Vector3 off = me.At - foe.At, flat = ChuteSim.Flat(off);
            if (wander <= 0f)
            {
                wander = 0.6f + 1.2f * Chance;
                sway = Chance < 0.5f ? -1f : 1f;
                // Up when they're down, and the other way round. Or not, or they'd know.
                wide = Chance < By(0.4f, 0.12f) ? Chance < 0.5f : off.y > 0f;
            }
            Vector3 away = flat.sqrMagnitude > 0.2f ? flat.normalized : ChuteSim.Way(me.Yaw), side = new Vector3(away.z, 0f, -away.x) * sway;
            float home = ChuteSim.Flat(me.At).magnitude / Rules.Wide;
            wish = (away + side * 0.9f).normalized - ChuteSim.Flat(me.At) / Rules.Wide * Mathf.Max(0f, home - 0.55f) * 2.5f;
            dive = off.magnitude < 45f ? !wide : off.y < 0f;
        }

        /// <summary>Some things nobody sees coming.</summary>
        bool Missed(int id) => ((id + sim.Seed) * 7919 + who * 104729 & 1023) / 1024f < By(0.42f, 0.10f);

        /// <summary>What is below, and whether that's where one is going.</summary>
        void Dodge(Diver me)
        {
            Vector3 push = Vector3.zero;
            float sight = By(1.1f, 2.4f);
            foreach (var t in sim.Things)
            {
                float down = me.At.y - t.At.y, closing = t.Going.y - me.Going.y;
                if (down < -2f || closing < 1f) continue;
                float when = down / closing;
                if (when > sight || (t.Met & 1 << who) != 0 || Missed(t.Id)) continue;
                Vector3 miss = ChuteSim.Flat(me.At + me.Going * when - t.At - t.Going * when);
                float room = Rules.Size(t.Kind) * (t.Kind == Kind.Blimp ? 1.7f : 1f) + Rules.Body + By(0.6f, 1.6f);
                if (miss.magnitude > room) continue;
                if (miss.sqrMagnitude < 0.02f) miss = ChuteSim.Way(me.Yaw + 90f);
                push += miss.normalized * (1f + (room - miss.magnitude) / room) * Mathf.Clamp01(1.6f - when / sight);
            }
            if (push.sqrMagnitude < 0.01f) return;
            wish = push.magnitude > 0.8f ? push : wish + push;
        }
    }
}
