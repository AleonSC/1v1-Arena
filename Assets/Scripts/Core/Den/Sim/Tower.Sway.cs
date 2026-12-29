using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// How the tower sways, and what a hand does to it. Whoever's turn it is pulls for as long as they hold on: the tighter the block,
    /// the slower it comes and the more it drags the tower along, and that swings back and forth. So you pull, let go, wait, and pull
    /// again. Then the block swings over the top until it's put down, and one that sticks out gives the tower a shove.
    ///
    /// None of this is in Save. The machine of whoever's turn it is works it out and says how far they are with Guest.Hover; the others
    /// shake their own tower the same way from that, but never so far that it falls: that's a move.
    /// </summary>
    public sealed partial class Tower
    {
        /// <summary>How far out a block may be to be pushed back in, for another one instead.</summary>
        public const float Commit = 0.25f;
        const float Damp = 0.11f, Warn = 0.06f;

        Vector2 lean, rate, rest;
        float pulled, off, swung, handling, tremble, strain, soft = 1f;
        int grabbed = -1, slot = 1, ready = -1, lived = -1, livedSeed = -1, asked = -1, puller;
        bool tug, armed, follows;
        Vector3 cameAt; Quaternion cameTurn = Quaternion.identity; // where the block in their hand came out
        float shown;
        readonly int[] favourite = { Begins(0), Begins(1) };
        readonly float[] now = new float[Ways], gone = new float[Ways], limit = new float[Ways], every = new float[Ways * Most];
        readonly int[] weak = new int[Ways];

        /// <summary>How far it leans along the even levels' blocks and along the odd ones', in radians.</summary>
        public Vector2 Lean => lean;
        /// <summary>And how fast.</summary>
        public Vector2 Rate => rate;
        /// <summary>The block somebody has their hand on, or -1, and how far out it is, 0 to 1.</summary>
        public int Grabbed => Held || Over ? -1 : grabbed;
        public float Pulled => pulled;
        /// <summary>It's being pulled just now.</summary>
        public bool Tugged { get; private set; }
        /// <summary>The place on top that the block is held over, and how far off its middle, -1 to 1.</summary>
        public int Slot => slot;
        public float Swing => off;

        // ------------------------------------------------------------------ pointing

        /// <summary>A block and how far it's out, or a place on top and how far off its middle.</summary>
        public static int Point(int cell, float far) => cell * Fine + Mathf.Clamp(Mathf.RoundToInt(far * (Fine - 1)), 0, Fine - 1);
        public static int Pointed(int hover) => Mathf.Clamp(hover / Fine, 0, Cells - 1);

        public override int Far => Cells * Fine - 1;
        static int Begins(int side) => 7 * 3 + (side == 0 ? 2 : 0);
        public override int Start(int side) => Point(Begins(side), 0f);

        public override int Aim(int hover)
        {
            int move = Held ? Lay + Mathf.Clamp(hover, 0, 3 * Fine - 1) : Pointed(hover);
            return Fits(move) ? move : -1;
        }

        public override int Hint(int move, float left, System.Random dice)
        {
            if (move < Lay)
            {
                // Here and there first, on their own way to the one they want.
                if (left > 0.9f) for (int i = 0; i < 6; i++) { int cell = dice.Next(Start0 * 3); if (Loose(cell)) return Point(cell, 0f); }
                return Point(move, 0f);
            }
            return move < Spill ? move - Lay : move < Topple ? (move - Spill) / 4 * Fine + Fine / 2 : 0;
        }

        // ------------------------------------------------------------------ a hand

        /// <summary>
        /// What whoever's turn it is does in this frame, on their own machine: what they point at (which comes back with how far they are
        /// in it), whether they hold on, and whether they've begun to just now. Returns the move that this has come to, or -1.
        /// </summary>
        public int Handle(int side, ref int hover, bool down, bool pressed)
        {
            handling = 0.6f;
            if (!down) armed = false;
            if (Over) return -1;
            if (asked != Count || puller != side)
            {
                asked = Count; puller = side; armed = false;
                if (Held) hover = Point(Nearest(1), 0.5f);
                else { hover = Point(Near(favourite[side]), 0f); grabbed = Pointed(hover); pulled = 0f; }
            }
            if (pressed) armed = true;
            if (Held)
            {
                slot = Nearest(Mathf.Clamp(hover / Fine, 0, 2));
                hover = Point(slot, (off + 1f) * 0.5f);
                if (!pressed || swung < Lifting) return -1;
                return Down(slot, Fined(off));
            }
            int cell = Pointed(hover);
            if (cell != grabbed)
            {
                if (pulled > Commit) cell = grabbed;
                else { grabbed = cell; pulled = 0f; if (down && !pressed) armed = false; }
            }
            favourite[side] = cell;
            tug = down && armed && Loose(cell);
            hover = Point(cell, pulled);
            return Fits(ready) ? ready : -1;
        }

        /// <summary>This side points there, says another machine.</summary>
        public override void Heed(int side, int hover)
        {
            if (handling > 0f || Over) return;
            follows = true; puller = side;
            if (Held) { slot = Nearest(Mathf.Clamp(hover / Fine, 0, 2)); shown = Off(hover % Fine); return; }
            int cell = Pointed(hover);
            if (cell != grabbed) { grabbed = cell; pulled = 0f; }
            shown = hover % Fine / (Fine - 1f);
        }

        /// <summary>The free place on top that's nearest to this one.</summary>
        int Nearest(int to)
        {
            int best = Mathf.Clamp(to, 0, 2);
            for (int far = 0; far < 3; far++) { if (best - far >= 0 && Free(best - far)) return best - far; if (best + far < 3 && Free(best + far)) return best + far; }
            return best;
        }

        /// <summary>The block that's nearest to a cell, of those that can be pulled out.</summary>
        int Near(int to)
        {
            int best = to, least = int.MaxValue;
            for (int c = 0; c < Cells; c++)
            {
                if (!Loose(c)) continue;
                int far = Mathf.Abs(c / 3 - to / 3) * 4 + Mathf.Abs(c % 3 - to % 3) + ((c / 3 ^ to / 3) & 1) * 3;
                if (far < least) { least = far; best = c; }
            }
            return best;
        }

        /// <summary>Which way a block comes out: to whoever pulls.</summary>
        public static Vector2 Out(int cell, int side) => (cell / 3 % 2 == 0 ? Vector2.right : Vector2.up) * (side == 0 ? -1f : 1f);

        // ------------------------------------------------------------------ the tower

        /// <summary>How fast it swings, in radians a second: the higher, the slower.</summary>
        float Pace => 7.2f * Mathf.Sqrt(Start0 / (float)Mathf.Max(Start0, Levels));

        /// <summary>How much it gives: more the higher it is, and the more that's missing.</summary>
        void Weigh()
        {
            Reserve(-1, now, weak, every);
            float all = 0f;
            for (int l = 1; l < Levels; l++)
            {
                float least = Mathf.Min(Mathf.Min(every[l], every[Most + l]), Mathf.Min(every[2 * Most + l], every[3 * Most + l]));
                all += Mathf.Clamp01(0.10f / Mathf.Max(0.02f, least) - 0.35f) * (1f - 0.5f * l / Levels);
            }
            soft = (0.75f + 0.16f * all) * Mathf.Lerp(1f, 1.5f, (Levels - Start0) / 12f);
            bool some = Grabbed >= 0 && Has(grabbed);
            if (some) Reserve(grabbed, gone, probed);
            float k = some ? Mathf.SmoothStep(0f, 1f, (pulled - 0.1f) / 0.85f) : 0f;
            for (int w = 0; w < Ways; w++) limit[w] = Mathf.Lerp(now[w], Mathf.Min(now[w], some ? gone[w] : 9f), k);
            rest = Rests(limit);
        }

        /// <summary>It hangs a little to where there isn't much left.</summary>
        static Vector2 Rests(float[] room)
        {
            Vector2 to = Vector2.zero;
            for (int w = 0; w < Ways; w++) to += Way(w) * (Mathf.Clamp(Warn - room[w], 0f, 0.2f) * 0.5f);
            return to;
        }

        /// <summary>How near it is to falling, 1 being too near, and which way.</summary>
        public float Danger(out int way) => Close(lean, limit, out way);
        public float Danger() => Close(lean, limit, out _);
        static float Close(Vector2 at, float[] room, out int way)
        {
            float most = -1f;
            way = 0;
            for (int w = 0; w < Ways; w++)
            {
                float near = room[w] <= Edge * 0.5f ? 2f - room[w] : Vector2.Dot(at, Way(w)) / room[w];
                if (near > most) { most = near; way = w; }
            }
            return most;
        }

        /// <summary>How near it will come if nobody touches it any more, with this much room.</summary>
        float Ahead(Vector2 from, Vector2 fast, float[] room, out int way)
        {
            Vector2 to = Rests(room), e = from - to;
            float pace = Pace, x = Mathf.Sqrt(e.x * e.x + fast.x * fast.x / (pace * pace)), y = Mathf.Sqrt(e.y * e.y + fast.y * fast.y / (pace * pace));
            float most = -1f;
            way = 0;
            for (int w = 0; w < Ways; w++)
            {
                float near = room[w] <= Edge ? 2f - room[w] : (Vector2.Dot(to, Way(w)) + (w < 2 ? x : y) * 0.92f) / room[w];
                if (near > most) { most = near; way = w; }
            }
            return most;
        }

        /// <summary>The shove that a block gives which is put down this far off its place.</summary>
        Vector2 Shove(int level, float far) => (level % 2 == 0 ? Vector2.right : Vector2.up) * (far * Mathf.Abs(far) * 0.10f * soft * Pace);

        /// <summary>The move of putting it down there: it stays, or it was too much.</summary>
        int Down(int slot, int fine)
        {
            int cell = Top * 3 + slot;
            byte was = slips[cell - Blocks];
            Vector2 shove = Shove(Top, Off(fine));
            slips[cell - Blocks] = (byte)fine; rows[cell / 3] |= 1 << slot; Placed++;
            Reserve(-1, probe, probed);
            bool falls = Ahead(lean, rate + shove, probe, out int way) >= 1f;
            Placed--; rows[cell / 3] &= ~(1 << slot); slips[cell - Blocks] = was;
            return falls ? Spill + slot * 4 + way : Lay + slot * Fine + fine;
        }

        /// <summary>Something uneven that goes on, about 0 to 1.</summary>
        float Rough(float t, int salt) => 0.5f + 0.27f * Mathf.Sin(t * 7.3f + salt * 2.1f + seed) + 0.23f * Mathf.Sin(t * 12.9f + salt * 5.7f + seed * 0.7f);

        void Calm()
        {
            lean = rate = rest = Vector2.zero;
            pulled = off = swung = tremble = strain = shown = 0f;
            grabbed = ready = asked = -1; slot = 1; armed = tug = Tugged = false;
            favourite[0] = Begins(0); favourite[1] = Begins(1);
        }

        /// <summary>It's another tower than the one that swayed.</summary>
        void Wake() { if (livedSeed != seed || Count < lived - 1 || lived < 0) { Calm(); livedSeed = seed; lived = Count; } }

        /// <summary>Nobody is there: it comes to rest.</summary>
        public override void Idle(float dt)
        {
            rate = Vector2.zero;
            lean = Vector2.MoveTowards(lean, rest, dt * 0.05f);
            Stand();
        }

        public override void Tick(float dt, bool ours)
        {
            Sway(dt);
            Stand();
        }

        void Sway(float dt)
        {
            dt = Mathf.Min(dt, 0.1f);
            Wake();
            if (Count != lived)
            {
                // One has come out: it lets go of the tower all at once. Or one has been put down.
                bool one = Count == lived + 1;
                lived = Count; ready = -1;
                if (Held)
                {
                    if (one && grabbed >= 0) Slid(grabbed, puller, 1f, out cameAt, out cameTurn); else Atop(1, -1f, out cameAt, out cameTurn);
                    if (one) rate += Out(Mathf.Max(grabbed, 0), puller) * (0.012f * soft * Pace);
                    swung = 0f; off = -1f;
                }
                else { if (one && !Over) rate += Shove(Placed % 3 == 0 ? Top - 1 : Top, off); pulled = 0f; grabbed = -1; }
            }
            Weigh();
            handling = Mathf.Max(0f, handling - dt);
            bool mine = handling > 0f;
            swung += dt;
            if (Held)
            {
                // It swings over its place, a little less all the time, and the faster the higher that is.
                float often = 2.7f + 0.09f * Mathf.Max(0, Levels - Start0), much = Mathf.Lerp(1f, 0.62f, swung / 5f);
                if (mine) off = -Mathf.Cos(swung * often) * much;
                else if (follows) off = Mathf.Lerp(off, shown, 1f - Mathf.Exp(-18f * dt));
            }
            Vector2 push = Vector2.zero;
            bool pulls = false;
            if (!Held && !Over && grabbed >= 0 && Has(grabbed))
            {
                float grip = Grip(grabbed);
                pulls = mine ? tug : follows && shown > pulled + 0.004f;
                tremble = pulls || pulled > 0.05f ? tremble + dt : 0f;
                strain = pulls ? strain + dt : Mathf.Max(0f, strain - dt * 3f); // the longer in one go, the more of the tower comes along
                if (mine)
                {
                    if (tug) pulled = Mathf.Min(1f, pulled + dt * (0.35f + 1.3f * Rough(tremble, 1)) / (0.95f + 2.9f * grip));
                    else if (pulled < Commit) pulled = Mathf.Max(0f, pulled - dt * 1.4f);
                }
                else if (follows) pulled = Mathf.MoveTowards(pulled, shown, dt * 2.2f);
                Vector2 way = Out(grabbed, puller);
                if (pulls) push = way * ((0.010f + 0.070f * grip) * soft * (0.55f + 0.9f * Rough(tremble, 2)) * Mathf.Lerp(0.5f, 2.3f, strain / 1.6f)) + new Vector2(way.y, way.x) * (0.012f * soft * (Rough(tremble, 3) - 0.5f));
                else if (pulled > Commit) push = way * (0.012f * soft * (Rough(tremble, 4) - 0.5f) * Mathf.Min(1f, tremble * 0.2f)); // a hand is never quite still
            }
            Tugged = pulls;
            tug = false; follows = false;

            float pace = Pace;
            for (float left = dt; left > 0.00001f; left -= 1f / 120f)
            {
                float d = Mathf.Min(left, 1f / 120f);
                rate += ((rest + push - lean) * (pace * pace) - rate * (2f * Damp * pace)) * d;
                lean += rate * d;
            }
            if (Over) return;
            if (mine && !Held)
            {
                if (Danger(out int way) >= 1f) ready = Topple + way;
                else if (pulled >= 1f) ready = Ahead(lean, rate, gone, out way) >= 1f ? Topple + way : grabbed;
            }
            else
                for (int w = 0; w < Ways; w++)
                {
                    // Whoever does it hasn't said that it falls: so it doesn't.
                    Vector2 to = Way(w);
                    float over = Vector2.Dot(lean, to) - Mathf.Max(0.01f, limit[w]) * 0.92f;
                    if (over > 0f) { lean -= to * over; rate -= to * Mathf.Max(0f, Vector2.Dot(rate, to)); }
                }
        }
    }
}
