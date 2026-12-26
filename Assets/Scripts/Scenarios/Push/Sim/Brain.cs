using UnityEngine;

namespace Push.Sim
{
    /// <summary>
    /// Plays one end of the table through the same Stick as a player. Skill 0 to 1: how soon it notices what you are up to,
    /// how often it has the right answer, and how well it feeds a lane before it rams it.
    /// </summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        float x, aim, pause, mood, press;
        int want = -1;
        /// <summary>What it does right after that; Shoot is nothing in particular.</summary>
        Act then;
        /// <summary>When it saw each of your moves begin, and whether it has made up its mind about it.</summary>
        readonly float[] seen = new float[(int)Act.Count];
        readonly bool[] going = new bool[(int)Act.Count];

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); pause = Any(0.3f, 1f); for (int k = 0; k < seen.Length; k++) seen[k] = -1f; }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        bool Luck(float chance) => dice.NextDouble() < chance;
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Game g, int who)
        {
            const float dt = Rules.Frame;
            var me = g.Ends[who]; var you = g.Ends[1 - who];
            float way = Game.Way(who), danger = g.Danger(who);
            var statue = g.Statue;
            float before = Rules.HalfLong + way * statue.z - Rules.StatueR; // from its edge to the statue
            var stick = new Stick();
            if (g.Over) return stick;

            // What are you up to? It takes a moment to see it
            See(Act.Ram, you.Ram >= 0f && you.Ram < 5f);
            See(Act.Tilt, you.Tilt >= 0f);
            See(Act.Gate, you.Gate >= 0f);
            See(Act.Magnet, you.Magnet >= 0f);
            bool roller = false;
            for (int i = 1; i < g.Pile.Count; i++) if (g.Pile.D[i].On && g.Pile.D[i].R > 1f && Mathf.Abs(g.Pile.D[i].Axis.y) < 0.6f && way * g.Pile.D[i].Going.z < -3f && way * g.Pile.D[i].At.z < 1f) roller = true;
            See(Act.Big, roller);

            if (want >= 0 && (press -= dt) <= 0f) { want = -1; if (then != Act.Shoot) { Do(then); then = Act.Shoot; } }
            float scared = Mathf.Clamp01(danger * 1.6f + 0.35f);
            if (want < 0)
            {
                // Answers first
                if (Due(Act.Ram) && me.Ready(Act.Gate) >= 1f && you.Ram >= 0f && you.Ram < 5f && Luck(By(0.2f, 1f) * (0.6f + scared))) Do(Act.Gate);
                else if (Due(Act.Tilt) && you.Tilt >= 0f)
                {
                    if (me.Ready(Act.Magnet) >= 1f && Luck(By(0.35f, 0.95f))) Do(Act.Magnet);
                    else if (me.Ready(Act.Tilt) >= 1f && Luck(By(0.2f, 0.8f))) Do(Act.Tilt);
                }
                else if (Due(Act.Big) && me.Ready(Act.Magnet) >= 1f && Luck(By(0.15f, 0.55f) * (0.4f + scared))) Do(Act.Magnet);
            }

            // Then moves of its own, one every now and then
            int lane = 0, near = 0;
            for (int i = 1; i < g.Pile.Count; i++)
            {
                ref var d = ref g.Pile.D[i];
                if (!d.On || Mathf.Abs(d.At.x - me.X) > Rules.RamHalf || way * d.At.z > way * statue.z) continue;
                lane++;
                if (way * (statue.z - d.At.z) < 4f) near++;
            }
            float full = Mathf.Clamp01(near / 34f);
            bool lined = Mathf.Abs(me.X - statue.x) < Rules.RamHalf * 0.8f;
            pause -= dt;
            if (want < 0 && pause <= 0f)
            {
                pause = Any(0.2f, By(2.8f, 0.35f));
                bool walled = you.Gate >= 0f && you.GateUp > 0f, held = you.Magnet >= 0f;
                bool close = before < Rules.RamReach - 0.3f, ram = me.Ready(Act.Ram) >= 1f && lined && before > 0.6f, tilt = me.Ready(Act.Tilt) >= 1f && you.Tilt < 0f;
                bool guarded = you.Ready(Act.Gate) >= 1f && !close && !g.Rushed;
                // The good ones tilt the table first, and ram while everything slides
                if (ram && tilt && !walled && !held && (you.Ready(Act.Gate) < 0.8f || you.Ready(Act.Magnet) < 0.8f || danger < -0.3f) && Luck(By(0f, 0.9f))) { Do(Act.Tilt); then = Act.Ram; }
                else if (ram && (!walled || Luck(By(0.6f, 0f))) && (close || full > By(0.1f, 0.4f)) && Luck(By(0.55f, guarded ? 0.5f : 1f))) Do(Act.Ram);
                else if (tilt && (!held || Luck(By(0.4f, 0f))) && Luck(danger > 0.35f ? 0.5f : By(0.12f, 0.03f))) Do(Act.Tilt);
                else if (me.Ready(Act.Big) >= 1f && me.Tray >= Rules.BigCost + 6 && !held && Luck(walled ? By(0.3f, 0.95f) : me.Tray > 26 ? 0.4f : 0.06f)) Do(Act.Big);
                else if (skill < 0.5f && me.Ready(Act.Gate) >= 1f && danger > 0.2f && Luck(0.1f)) Do(Act.Gate);
            }

            // Where the chute goes: behind the statue, not always spot on
            if ((mood -= dt) <= 0f) { mood = Any(0.5f, 1.4f); aim = Any(-1f, 1f) * (Luck(By(0.4f, 0.1f)) ? 2.2f : By(1.6f, 0.4f)); }
            float to = Mathf.Clamp(statue.x + (me.Ready(Act.Ram) >= 0.93f ? aim * 0.3f : aim), -Rules.ChuteReach, Rules.ChuteReach) * way / Rules.ChuteReach;
            x = Mathf.MoveTowards(x, to, dt * By(0.45f, 1.7f));
            stick.X = x;

            // Coins, as long as there are enough left for something better
            int keep = me.Ready(Act.Big) > 0.7f && you.Gate < 0f && Luck(0.5f) ? 9 : 2;
            if (me.Tray > keep && me.Ram < 0f && mood > By(0.5f, 0.08f) && g.CoinsOnTable < Rules.MostBodies - 12) stick.Held |= 1;
            if (want >= 0 && press < 0.09f) stick.Held |= 1 << want;
            return stick;

            void See(Act a, bool on)
            {
                int k = (int)a;
                if (on && !going[k]) seen[k] = Any(0.8f, 1.25f) * By(0.55f, 0.16f);
                going[k] = on;
                if (seen[k] > 0f) seen[k] -= dt;
            }
            bool Due(Act a)
            {
                int k = (int)a;
                if (seen[k] <= -0.5f || seen[k] > 0f) return false;
                seen[k] = -1f;
                return true;
            }
            void Do(Act a) { want = (int)a; press = 0.1f; }
        }
    }
}
