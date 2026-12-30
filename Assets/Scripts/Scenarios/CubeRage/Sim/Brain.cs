using UnityEngine;

namespace Cubes.Sim
{
    /// <summary>
    /// The bot. It does everything a hand does and at a hand's pace: reach for a piece, carry it over, turn the cube, spin the piece,
    /// click it in. It gets some wrong, notices after a while, and thumps when that hurts most.
    /// </summary>
    public sealed class Brain
    {
        enum Doing { Think, Reach, Carry, Spin, Look }

        readonly Table table;
        readonly int me;
        readonly float skill;
        readonly System.Random dice;
        Doing doing;
        float wait, flinch = -1f, grudge = -1f, slow = 1f;
        int goal = -1, slot = -1, twist;
        Hand hand = new Hand { At = new Vector2(0.2f, 0.3f), High = 0.1f };

        /// <summary>skill: 0 to 1.</summary>
        public Brain(Table table, int me, float skill, int seed) { this.table = table; this.me = me; this.skill = skill; dice = new System.Random(seed); }

        float Any(float from, float to) => from + (to - from) * (float)dice.NextDouble();
        float Between(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        /// <summary>Whether a slot is on a side that shows, for a view.</summary>
        public static bool Shows(int slot, int view)
        {
            // From above and in front, the sides that show are the top, the front and the right one.
            var at = Puzzle.Facing[view] * Puzzle.Cells[slot];
            return at.x > 0.5f || at.y > 0.5f || at.z < -0.5f;
        }

        public void Step(float dt)
        {
            Side mine = table.Sides[me], other = table.Sides[1 - me];
            if (table.Phase != Phase.Build) return;

            // Somebody's fist is up: hold on, if it noticed. Slow ones may be too late.
            if (table.Threatened(me))
            {
                if (flinch < 0f) flinch = Any(0f, 1f) < Between(0.2f, 0.75f) ? Between(0.6f, 0.36f) + Any(0f, 0.25f) : 99f;
                flinch -= dt;
                if (flinch < 0f) table.Do(me, new Order { Verb = Verb.Act });
            }
            else flinch = -1f;

            if (!table.Able(me)) { if (mine.Held < 0) doing = Doing.Think; table.Steer(me, hand); return; }

            if (mine.Charge >= 1f)
            {
                if (grudge < 0f) grudge = Between(14f, 5f) * Any(0.5f, 1.4f);
                grudge -= dt * (other.Right >= Puzzle.Pieces - 4 ? 6f : other.Held >= 0 ? 1.5f : 0.6f);
                if (grudge < 0f) { table.Do(me, new Order { Verb = Verb.Act }); return; }
            }

            wait -= dt;
            Vector2 to = hand.At;
            float high = 0.10f;
            switch (doing)
            {
                case Doing.Think:
                    if (mine.Held >= 0) { goal = mine.Held; Aim(mine); doing = Doing.Carry; break; }
                    if (wait > 0f) break;
                    goal = Pick(mine);
                    if (goal >= 0) doing = Doing.Reach;
                    break;

                case Doing.Reach:
                {
                    if (goal < 0 || mine.Held >= 0 || mine.IsRight(goal)) { doing = Doing.Think; break; }
                    ref var p = ref mine.Pieces[goal];
                    bool wrong = p.Where == Where.Fitted;
                    if (wrong && !Shows(p.Slot, hand.View)) { Turn(p.Slot); break; }
                    to = wrong ? OnCube(p.Slot) : p.At;
                    high = wrong ? 0.15f : 0.05f;
                    if ((to - hand.At).magnitude > 0.012f || wait > 0f || !wrong && !p.Landed(table.Clock)) break;
                    if (!table.Do(me, new Order { Verb = wrong ? Verb.Pull : Verb.Take, What = wrong ? p.Slot : goal })) { doing = Doing.Think; break; }
                    hand.Twist = mine.Hand.Twist;
                    Aim(mine);
                    doing = Doing.Carry;
                    wait = Any(0.5f, 1.5f) * Between(2.6f, 1.5f); // where does it go?
                    break;
                }
                case Doing.Carry:
                    if (mine.Held < 0) { doing = Doing.Think; break; }
                    to = new Vector2(0.10f, Rules.CubeZ - 0.11f);
                    if (wait > 0f) break;
                    if (!Shows(slot, hand.View)) { Turn(slot); break; }
                    to = OnCube(slot); high = 0.15f;
                    if ((to - hand.At).magnitude < 0.012f) { doing = Doing.Spin; wait = Between(0.7f, 0.22f) * Any(0.7f, 1.3f); }
                    break;

                case Doing.Spin:
                    if (mine.Held < 0) { doing = Doing.Think; break; }
                    to = OnCube(slot); high = 0.15f;
                    if (wait > 0f) break;
                    if (hand.Twist != twist) { hand.Twist = (hand.Twist + 1) % Puzzle.Kinds(goal); wait = Between(0.55f, 0.2f); break; }
                    bool done = table.Do(me, new Order { Verb = Verb.Fit, What = slot, Twist = twist });
                    slow = Any(0.6f, 1.5f);
                    wait = Between(3.2f, 1.6f) * slow;
                    if (!done) { doing = Doing.Carry; Aim(mine); break; }
                    doing = Doing.Think;
                    break;
            }
            float pace = Between(0.5f, 0.85f) * dt;
            hand.At = Vector2.MoveTowards(hand.At, to, pace);
            hand.High = Mathf.MoveTowards(hand.High, high, pace * 0.6f);
            table.Steer(me, hand);
        }

        /// <summary>The next piece: something that's in the wrong place once it is noticed, or else one that lies near.</summary>
        int Pick(Side mine)
        {
            int best = -1;
            float least = float.MaxValue;
            for (int n = 0; n < Puzzle.Pieces; n++)
            {
                ref var p = ref mine.Pieces[n];
                if (mine.IsRight(n)) continue;
                float far = p.Where == Where.Fitted ? (Any(0f, 1f) < Between(0.35f, 0.9f) ? 0f : 9f) : (p.At - hand.At).magnitude + Any(0f, 0.25f);
                if (far < least) { least = far; best = n; }
            }
            return best;
        }

        /// <summary>Works out where the piece in the hand goes. Now and then that's wrong.</summary>
        void Aim(Side mine)
        {
            goal = mine.Held;
            slot = goal; twist = 0;
            if (Any(0f, 1f) < Between(0.16f, 0.03f))
            {
                // The right spot the wrong way round, or another spot.
                if (Any(0f, 1f) < 0.6f) twist = 1;
                else for (int k = 0; k < 6; k++)
                {
                    int s = goal < Puzzle.Corners ? dice.Next(Puzzle.Corners) : dice.Next(Puzzle.Corners, Puzzle.Pieces);
                    if (mine.In(s) < 0) { slot = s; break; }
                }
            }
            int there = mine.In(slot);
            if (there >= 0 && mine.IsRight(there)) { slot = goal; twist = 0; }
        }

        /// <summary>One push towards a view that shows the slot.</summary>
        void Turn(int to)
        {
            if (wait > 0f) return;
            wait = Between(0.6f, 0.22f);
            for (int k = 0; k < 4; k++)
            {
                int next = Puzzle.Pushed(hand.View, (Puzzle.Push)k);
                if (Shows(to, next)) { hand.View = next; return; }
            }
            hand.View = Puzzle.Pushed(hand.View, Puzzle.Push.Up);
        }

        Vector2 OnCube(int s)
        {
            var at = Puzzle.Held(hand.View) * (Puzzle.Cells[s] * Rules.Unit);
            return new Vector2(at.x, Rules.CubeZ + at.z);
        }
    }
}
