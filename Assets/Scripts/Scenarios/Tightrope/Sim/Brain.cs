using UnityEngine;

namespace Wire.Sim
{
    /// <summary>The computer's player. It presses the same buttons as a person, and sees everything a moment late, like a person.</summary>
    public sealed class Brain
    {
        struct Glimpse { public float Lean, Tilt, Gap; public int Side, Guard; public float Swing; public bool Live; }

        readonly WireSim sim;
        readonly int me;
        readonly float skill; // 0 easy, 1 hard
        readonly System.Random dice;

        readonly Glimpse[] seen = new Glimpse[64]; // the last second or so of the rival
        readonly Vector2[] felt = new Vector2[64]; // and of the own balance, which takes no looking
        int frame;

        float hold, wait = 0.8f, stand = 1.6f, standLeft, slip;
        float guardFor;
        int lean, answered = -1, swings, guard;
        int last;

        public Brain(WireSim sim, int me, float skill, int seed)
        {
            this.sim = sim; this.me = me; this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
        }

        float Roll() => (float)dice.NextDouble();
        float Range(float a, float b) => a + (b - a) * Roll();
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Pad Think(float dt)
        {
            var pad = new Pad();
            Walker w = sim.Walkers[me], r = sim.Walkers[1 - me];
            seen[frame & 63] = new Glimpse { Lean = r.Lean, Tilt = r.Tilt, Gap = sim.Gap, Side = r.Side, Guard = r.Guard, Swing = r.Swing, Live = r.Live };
            felt[frame & 63] = new Vector2(w.Lean, w.Tilt);
            var see = seen[Mathf.Max(0, frame - Mathf.RoundToInt(By(0.3f, 0.17f) / dt)) & 63];
            var feel = felt[Mathf.Max(0, frame - Mathf.RoundToInt(By(0.225f, 0.14f) / dt)) & 63];
            frame++;
            hold -= dt; wait -= dt; standLeft -= dt; guardFor -= dt;

            pad.Move.x = KeepUp(feel);

            // Close in to where a swing lands, and now and then step back out of it.
            if (standLeft <= 0f)
            {
                bool away = Roll() < By(0.12f, 0.24f);
                stand = away ? Range(2.15f, 2.6f) : Range(1.45f, 1.85f);
                standLeft = away ? Range(0.4f, 0.9f) : Range(0.9f, 2.4f);
            }
            float off = sim.Gap - (Mathf.Abs(feel.x) > 17f ? 2.4f : stand);
            pad.Move.y = off > 0.12f ? 1f : off < -0.12f ? -1f : 0f;

            int swing = 0;
            // A stick on its way: meet it on the side of the rope that it comes from.
            if (see.Live && see.Gap < Rules.ClashReach + 0.2f)
            {
                if (answered != swings && Roll() < 0.35f + 0.4f * skill * skill)
                {
                    int side = Roll() < By(0.75f, 0.94f) ? -see.Side : see.Side;
                    if (Roll() < 0.5f) swing = side;
                    else { guard = side; guardFor = Range(0.3f, 0.55f); }
                }
                answered = swings;
            }
            if (r.Side != 0 && last == 0) swings++;
            last = r.Side;

            // It stopped one: hit back while they're still at it.
            if (w.Jarred < dt * 0.5f && Roll() < By(0.3f, 0.8f)) { guardFor = 0f; wait = Range(0.02f, By(0.3f, 0.12f)); }
            if (swing == 0 && guardFor <= 0f && wait <= 0f && sim.Gap < Rules.Reach - 0.05f + slip && Mathf.Abs(feel.x) < By(13f, 18f) && w.Side == 0)
            {
                // Tip them further the way they're already going.
                float going = see.Lean + see.Tilt * 0.3f;
                swing = Mathf.Abs(going) > 3f && Roll() < By(0.6f, 0.92f) ? (int)Mathf.Sign(going) : Roll() < 0.5f ? -1 : 1;
                if (see.Guard != 0 && Roll() < By(0.45f, 0.9f)) swing = see.Guard; // round the other side of their stick
                slip = Range(-0.1f, By(0.3f, 0.08f)); // how well it judges the distance
                wait = Range(By(0.75f, 0.4f), By(1.9f, 1.25f));
            }
            if (swing != 0 && w.Side == 0)
            {
                pad.Left = swing < 0; pad.Right = swing > 0;
                wait = Mathf.Max(wait, Range(0.35f, 0.9f));
            }
            else if (guardFor > 0f) { pad.BlockLeft = guard < 0; pad.BlockRight = guard > 0; }
            return pad;
        }

        /// <summary>Holds the key against the lean, and lets go again in time. Not all that evenly.</summary>
        float KeepUp(Vector2 feel)
        {
            float going = feel.x + feel.y * By(0.16f, 0.24f);
            if (hold <= 0f)
            {
                float slack = By(7.5f, 5f);
                lean = going > slack ? -1 : going < -slack ? 1 : 0;
                hold = Range(0.04f, By(0.15f, 0.1f)); // fingers don't change their mind every frame
            }
            return lean;
        }
    }
}
