using UnityEngine;

namespace Lair.Sim
{
    /// <summary>
    /// Plays either part. Skill 0 to 1: how quickly it reacts, how well it times things and how often it gets them wrong.
    /// As the villain it plays fair: while it talks it only guesses where the hero has got to.
    /// </summary>
    public sealed class Brain
    {
        readonly LairSim sim;
        readonly bool hero;
        readonly float skill;
        readonly System.Random dice;

        public Brain(LairSim sim, bool hero, float skill, int seed)
        {
            this.sim = sim; this.hero = hero; this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
            react = Mathf.Lerp(0.45f, 0.2f, this.skill);
        }

        float Roll(float a, float b) => Mathf.Lerp(a, b, (float)dice.NextDouble());
        bool Luck(float chance) => dice.NextDouble() < chance;

        public Pad Think(float dt) => hero ? Run(dt) : Scheme(dt);

        // ---------------------------------------------------------------- the hero

        readonly float react;
        readonly int[] mind = new int[Plan.Traps]; // what it makes of each trap: 0 hasn't noticed, 1 does it right, 2 gets it wrong
        readonly float[] seen = new float[Plan.Traps];
        float punch, chance, hop;
        bool joke, wasChance;

        Pad Run(float dt)
        {
            var h = sim.Hero;
            var pad = new Pad();
            if (h.Busy) { punch = 0f; return pad; }
            int way = Plan.Way(h.Floor);
            float go = way, jump = 0f;
            for (int k = 0; k < Plan.PerFloor; k++)
            {
                int i = h.Floor * Plan.PerFloor + k;
                var t = sim.Traps[i];
                var kind = Plan.Kind(i);
                if (kind == Trap.Henchmen) continue;
                if (t.Phase == Phase.Ready || t.Phase == Phase.Rest) { mind[i] = 0; seen[i] = 0f; continue; }
                seen[i] += dt;
                if (seen[i] < react) continue;
                if (mind[i] == 0) mind[i] = Luck(Mathf.Lerp(0.45f, 0.7f, skill)) ? 1 : 2;
                float ahead = (Plan.At(i) - h.X) * way, wide = LairSim.Wide(kind), warn = Rules.Warn(kind);
                float toStrike = t.Phase == Phase.Warn ? warn - t.Since : 0f, left = t.Phase == Phase.Warn ? 9f : Rules.Strike(kind) - t.Since;
                float near = ahead - wide, far = ahead + wide; // to its near and its far edge
                if (far < -0.2f) continue;
                switch (kind)
                {
                    case Trap.Laser:
                        if (near > 0f)
                        {
                            if (near < 0.7f && near / Rules.Pace < toStrike + left) go = 0f;
                        }
                        else if (far / Rules.Pace > toStrike && toStrike < 0.13f)
                        {
                            bool high = mind[i] == 1 ? t.High : !t.High;
                            jump = high ? -1f : 1f;
                        }
                        break;
                    case Trap.Press:
                        near -= 0.4f;
                        if (near > 0f && near < 0.6f && !(t.Phase == Phase.Warn && far / Rules.Pace < toStrike - 0.05f) && (t.Phase == Phase.Strike || mind[i] == 1)) go = 0f;
                        break;
                    default:
                        bool wait = kind == Trap.Sharks && (skill < 0.35f || mind[i] == 2);
                        if (near < 0f) { if (mind[i] == 1 && toStrike < 0.1f) jump = 1f; }
                        else if (wait) { if (near < 0.6f && left > near / Rules.Pace) go = 0f; }
                        else if (far / Rules.Pace > toStrike && near < Roll(0.1f, 0.3f)) jump = mind[i] == 1 ? 1f : 0f;
                        break;
                }
            }

            // Somebody in the way.
            bool reach = false, watched = false;
            foreach (var g in sim.Goons)
            {
                if (g.Floor != h.Floor || g.Doing == GoonDoing.Gone || g.Doing == GoonDoing.Out || g.Doing == GoonDoing.Enter) continue;
                watched = true;
                float d = (g.X - h.X) * h.Facing;
                if (d > -0.3f && d < Rules.PunchReach - 0.1f) reach = true;
            }
            punch = reach ? punch + dt : 0f;
            if (punch > react * 0.6f) { pad.Hit = true; punch = 0f; }

            // Something to say?
            if (h.Chance > 0f && !wasChance) { joke = Luck(Mathf.Lerp(0.3f, 0.75f, skill)); chance = 0f; }
            wasChance = h.Chance > 0f;
            chance += dt;
            if (wasChance && joke && chance > react * 1.5f && h.Grounded && h.Doing != Doing.Slide && jump == 0f) pad.Hit = true;

            // Waiting is no reason to stand still, with those people about.
            hop += dt;
            if (go == 0f && watched && h.Still > Rules.Still * 0.5f) go = -way;
            pad.Move = new Vector2(go, jump);
            return pad;
        }

        // ---------------------------------------------------------------- the villain

        float lastX, lastSeen, plan, tap, wait, think;
        int lastFloor, aim = -1, tried;
        bool looking = true;

        Pad Scheme(float dt)
        {
            var v = sim.Villain;
            var pad = new Pad();
            tap -= dt; lastSeen += dt;
            if (sim.Hero.Doing == Doing.Down || sim.Hero.Doing == Doing.Flat || sim.Hero.Doing == Doing.Hot) tried = 0; // that worked
            if (v.Lost > 0f) return pad;
            if (v.Busy > 0f)
            {
                if (looking) { looking = false; think = Roll(1f, 1.7f) + tried * 0.4f; tried++; }
                return pad;
            }
            if (!looking)
            {
                // Now and then it may be time to look up from the cards.
                think -= dt;
                if (think <= 0f)
                {
                    think = Roll(0.2f, 0.5f);
                    if (Next(lastFloor, lastX, out float eta) >= 0 && eta - lastSeen < 1.5f) { looking = true; wait = 0f; aim = -1; }
                    if (sim.Hero.Heading != lastFloor) { looking = true; wait = 0f; aim = -1; } // the number of the floor is on his desk
                    // Nearly there: never mind him.
                    float left = 0f;
                    for (int i = v.Sentence; i < sim.Words.Length; i++) left += sim.Words[i].Long;
                    if (left < 4f && Plan.Left(lastFloor, lastX) / Rules.Pace - lastSeen > left) looking = false;
                }
                if (!looking) { pad.Act = true; return pad; }
            }

            var h = sim.Hero;
            lastX = h.X; lastFloor = h.Heading; lastSeen = 0f;
            if (h.Doing == Doing.Tube && lastFloor > h.Floor) lastX = -Plan.Tube * Plan.Way(lastFloor);
            wait += dt;
            int target = Next(lastFloor, lastX, out float until);
            if (target != aim) { aim = target; plan = Roll(-1f, 1f) * Mathf.Lerp(0.4f, 0.08f, skill); }
            // Nothing to be done for now: back to the speech.
            if (target < 0 || until > 2.3f || wait > 3.2f) { looking = false; think = Roll(0.4f, 0.9f); pad.Act = true; return pad; }
            int hand = target % Plan.PerFloor;
            if (v.Hand != hand)
            {
                if (tap <= 0f) { pad.Move.x = Mathf.Sign(hand - v.Hand); tap = Mathf.Lerp(0.26f, 0.12f, skill); }
                else if (tap < 0.06f) pad.Move.x = 0f;
                return pad;
            }
            var kind = Plan.Kind(target);
            float when = kind == Trap.Laser ? Rules.Warn(kind) * 0.8f : kind == Trap.Henchmen ? 2.2f : Rules.Warn(kind) + 0.02f;
            if (until < when + plan && tap <= 0f) { pad.Move.y = Luck(0.5f) ? 1f : -1f; tap = 0.2f; }
            return pad;
        }

        /// <summary>The next trap in his way that is ready, and in how many seconds he gets there.</summary>
        int Next(int floor, float x, out float eta)
        {
            int way = Plan.Way(floor), best = -1;
            eta = 99f;
            for (int k = 0; k < Plan.PerFloor; k++)
            {
                int i = floor * Plan.PerFloor + k;
                var kind = Plan.Kind(i);
                float ahead = (Plan.At(i) - x) * way - (kind == Trap.Laser ? Plan.Reach : 0f);
                if (!sim.CanSpring(i) || ahead < (kind == Trap.Laser ? -4f : 0.4f)) continue;
                if (ahead / Rules.Pace < eta) { eta = ahead / Rules.Pace; best = i; }
            }
            if (best >= 0 && looking) eta += sim.Hero.Doing == Doing.Tube ? Rules.TubeTime - sim.Hero.Since : sim.Hero.Busy ? 0.6f : 0f;
            return best;
        }
    }
}
