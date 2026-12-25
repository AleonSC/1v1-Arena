using Den.Sim;
using UnityEngine;

namespace Cubes.Sim
{
    /// <summary>What the two of them do with their hands and heads, and where that has the cube. All of it follows from the table and its clock.</summary>
    public static class Body
    {
        static readonly Vector3
            Ready = new Vector3(0f, 0.925f, 0.265f),                          // before it begins: a good look at it from all sides
            Top = new Vector3(0f, 1.40f, 0.12f),                             // as high as short arms get
            Down = new Vector3(0f, Rules.High + Rules.Unit * 1.5f, Rules.CubeZ),
            Hold = new Vector3(0f, Rules.High + Rules.CubeY, Rules.CubeZ),
            Show = new Vector3(0f, 1.33f, 0.24f);                            // look, it's done

        /// <summary>Seconds after the smash: what's left of it lies there, and is picked up again.</summary>
        const float Lies = 0.38f;

        /// <summary>How far everything on the table still jumps after a fist came down on it.</summary>
        static float Jump(float after) => after < 0f || after > 0.5f ? 0f : Mathf.Abs(Mathf.Sin(after * 19f)) * Mathf.Exp(-after * 9f) * 0.05f;

        /// <summary>
        /// The middle of a player's cube, in their own frame on the floor. t: any clock. view: how they'd hold it by now, turning
        /// from one way to the next. thumped: seconds since a fist last came down on the table.
        /// </summary>
        public static Vector3 Cube(Table table, int who, float t, Quaternion view, float thumped, out Quaternion turn)
        {
            float clock = table.Clock;
            var upright = new Quaternion(0f, 0f, 0f, 1f);
            // Turning it over and over.
            Quaternion look = Puzzle.Askew * Q.Euler(18f * Mathf.Sin(t * 1.1f), 60f * Mathf.Sin(t * 0.7f + who), 0f);
            Vector3 ready = Ready + new Vector3(0.006f * Mathf.Sin(t * 1.3f), 0.006f * Mathf.Sin(t * 1.9f), 0f);
            if (clock <= 0f) { turn = look; return ready; }
            if (clock < Rules.Lift)
            {
                float k = Q.Ease(clock / Rules.Lift);
                turn = Q.Mix(look, Q.Euler(-25f, 0f, 0f), k);
                Vector3 up = Vector3.Lerp(ready, Top, k);
                up.y -= 0.05f * Mathf.Sin(Mathf.Clamp01(clock / (Rules.Lift * 0.45f)) * Mathf.PI); // a dip first
                return up;
            }
            if (clock < Rules.Impact)
            {
                float k = (clock - Rules.Lift) / (Rules.Impact - Rules.Lift);
                turn = Q.Mix(Q.Euler(-25f, 0f, 0f), upright, k);
                Vector3 at = Vector3.Lerp(Top, Down, k * k);
                at.z += 0.10f * Mathf.Sin(k * Mathf.PI); // in a curve, clear of the edge
                return at;
            }
            float since = clock - Rules.Impact;
            float lift = Q.Ease(Lies, Rules.Free - Rules.Impact, since);
            turn = Q.Mix(upright, view, lift);
            Vector3 there = Vector3.Lerp(Down, Hold, lift);
            if (since < Lies) there.y += Mathf.Abs(Mathf.Sin(since / Lies * Mathf.PI * 2f)) * 0.022f * (1f - since / Lies);
            there.y += Jump(thumped) * (table.Sides[who].Braced ? 0.2f : 0.6f);
            if (table.Phase == Phase.Over && table.Winner == who)
            {
                float up = Q.Ease(0.15f, 0.6f, clock - table.OverAt);
                turn = Q.Mix(turn, view * Q.Euler(0f, 40f * Mathf.Sin(t * 2.2f), 0f), up);
                there = Vector3.Lerp(there, Show + new Vector3(0f, 0.02f * Mathf.Sin(t * 13f), 0f), up);
            }
            return there;
        }

        /// <summary>Where a player looks from in their own frame, how far down, and how much they see from top to bottom, both in degrees.</summary>
        public struct Gaze
        {
            public Vector3 At;
            public float Down, Wide;
            public Gaze(float y, float z, float down, float wide) { At = new Vector3(0f, y, z); Down = down; Wide = wide; }
            public static Gaze Mix(Gaze a, Gaze b, float t) => new Gaze(Mathf.Lerp(a.At.y, b.At.y, t), Mathf.Lerp(a.At.z, b.At.z, t), Mathf.Lerp(a.Down, b.Down, t), Mathf.Lerp(a.Wide, b.Wide, t));
        }

        /// <summary>A player's eyes. They stay further back than their head is, or they'd see too little. aspect: how wide the picture is next to its height.</summary>
        public static Gaze Eye(Table table, int who, float aspect)
        {
            // Across, all of their half of the table has to fit, whatever the picture's shape.
            float across = 2f * Mathf.Atan(0.60f / Mathf.Max(0.4f, aspect)) * Mathf.Rad2Deg, more = Mathf.Max(0f, across - 56f);
            Gaze ready = new Gaze(1.36f, -0.34f, 17f, 56f + more * 0.5f), lift = new Gaze(1.28f, -0.30f, 3f, 62f + more * 0.5f), work = new Gaze(1.32f, -0.13f, 39f, 56f + more);
            float clock = table.Clock;
            if (clock < Rules.Lift) return Gaze.Mix(ready, lift, Q.Ease(clock / Rules.Lift));
            var now = Gaze.Mix(lift, work, Q.Ease(Rules.Lift, Rules.Impact + 0.12f, clock));
            var other = table.Sides[1 - who];
            if (table.Phase == Phase.Over)
            {
                bool won = table.Winner == who;
                return Gaze.Mix(now, won ? new Gaze(1.36f, -0.36f, 9f, 58f + more * 0.5f) : new Gaze(1.34f, -0.25f, 13f, 56f + more * 0.5f), Q.Ease(0.2f, 0.9f, clock - table.OverAt));
            }
            if (other.Fist >= 0f) now = Gaze.Mix(now, new Gaze(1.33f, -0.19f, 27f, 60f + more), Q.Ease(0f, 0.25f, clock - other.Fist));
            return now;
        }

        /// <summary>
        /// The rest of them. cube: as Cube() says. tip: where the fingertips of the busy hand are, or were a moment ago. face: the
        /// other one's face. hit: seconds since the other one's fist came down, for whoever didn't hold on. lefty: 1 if the busy hand
        /// is the left one, and the right one has the cube.
        /// </summary>
        public static Cuber Do(Table table, int who, float t, Vector3 cube, Vector3 tip, Vector3 face, float hit, float lefty = 0f)
        {
            Side s = table.Sides[who], other = table.Sides[1 - who];
            float clock = table.Clock;
            var c = new Cuber { T = t, Cube = cube, Left = 1f, Right = 1f, TipL = tip, TipR = tip, Eyes = cube, Mouth = Mouth.Smile };
            if (clock <= 0f)
            {
                // Now and then a look at who they're up against.
                if (Mathf.Repeat(t * 0.23f, 1f) > 0.72f) c.Eyes = face;
                return c;
            }
            if (clock < Rules.Impact)
            {
                float up = Q.Ease(clock / Rules.Lift), down = Mathf.Clamp01((clock - Rules.Lift) / (Rules.Impact - Rules.Lift));
                c.Hunch = Mathf.Lerp(-1.1f * up, 1f, down * down);
                c.Eyes = clock < 0.35f ? face : cube;
                c.Angry = clock > 0.25f; c.Mouth = c.Angry ? Mouth.Grit : Mouth.Smile;
                return c;
            }
            float since = clock - Rules.Impact;
            float work = Q.Ease(Rules.Free - Rules.Impact - 0.15f, Rules.Free - Rules.Impact + 0.25f, since);
            c.Hunch = Mathf.Lerp(1f, 0.35f, Q.Ease(0.1f, 0.8f, since));
            c.Right = 1f - work * (1f - lefty); c.Left = 1f - work * lefty;
            c.Angry = since < 0.5f;
            c.Mouth = since < 0.5f ? Mouth.Grit : since < 1.3f ? Mouth.Oh : Mouth.Smile;
            if (since < Rules.Free - Rules.Impact) c.Eyes = since < 0.5f ? cube : new Vector3(0.18f * Mathf.Sin(since * 9f), Rules.High, 0.35f); // what have we done?
            else c.Eyes = s.Held >= 0 ? cube : Vector3.Lerp(cube, tip, 0.7f);
            if (table.Phase == Phase.Over)
            {
                float k = Q.Ease(0.1f, 0.6f, clock - table.OverAt);
                bool won = table.Winner == who, lost = table.Winner == 1 - who;
                if (won) { c.Right = Mathf.Max(c.Right, k); c.Left = Mathf.Max(c.Left, k); c.Cheer = k; c.Hunch = Mathf.Lerp(c.Hunch, -0.6f, k); c.Mouth = Mouth.Grin; c.Eyes = clock - table.OverAt < 1.2f ? cube : face; }
                else { c.Sulk = lost ? k : 0f; c.TipR = Vector3.Lerp(tip, new Vector3(0.2f, Rules.High + 0.02f, 0.26f), k); c.TipL = Vector3.Lerp(tip, new Vector3(-0.2f, Rules.High + 0.02f, 0.26f), k); c.Mouth = Mouth.Oh; c.Eyes = lost && Mathf.Repeat(clock, 1.6f) < 0.7f ? face : cube; }
                return c;
            }

            if (s.Fist >= 0f)
            {
                // Up, a moment there, and down.
                float up = clock - s.Fist, fall = Mathf.Clamp01((up - Rules.WindUp + 0.13f) / 0.13f), raised = Q.Ease(0f, 0.28f, up);
                float shake = Mathf.Sin(t * 41f) * 0.006f * raised * (1f - fall);
                Vector3 high = new Vector3(0.27f + shake, 1.27f, 0.10f), low = new Vector3(0.26f, Rules.High - 0.02f, 0.30f);
                c.TipR = Vector3.Lerp(Vector3.Lerp(tip, high, raised), low, fall * fall);
                c.Pound = raised; c.Right = Mathf.Min(c.Right, 1f - raised); c.Left = Mathf.Max(c.Left, raised);
                c.Hunch = Mathf.Lerp(Mathf.Lerp(c.Hunch, -0.7f, raised), 0.9f, fall);
                c.Angry = true; c.Mouth = Mouth.Grit; c.Eyes = face;
                return c;
            }
            float after = clock - (s.Busy - Rules.Recover);
            if (s.Charge < 0.05f && clock > Rules.Free + 1f && after < Rules.Recover)
            {
                // The fist stays there for a moment.
                float back = Q.Ease(0.18f, Rules.Recover, after);
                c.TipR = Vector3.Lerp(new Vector3(0.26f, Rules.High - 0.02f, 0.30f), tip, back);
                c.Pound = 1f - back; c.Right = Mathf.Min(c.Right, back); c.Left = Mathf.Max(c.Left, 1f - back);
                c.Hunch = Mathf.Lerp(0.9f, 0.35f, back); c.Angry = true; c.Mouth = Mouth.Grin; c.Eyes = face;
                return c;
            }
            if (s.Braced)
            {
                float hold = Q.Ease(0f, 0.16f, clock - other.Fist - 0.02f);
                c.Right = Mathf.Max(c.Right, hold); c.Left = Mathf.Max(c.Left, hold); c.Hunch = Mathf.Lerp(c.Hunch, 1.25f, hold); c.Mouth = Mouth.Grit; c.Eyes = face;
                return c;
            }
            if (other.Fist >= 0f && clock - other.Fist > 0.18f) { c.Eyes = face + new Vector3(0f, 0.15f, 0f); c.Mouth = Mouth.Oh; }
            if (hit < Rules.Shaken)
            {
                float k = 1f - Q.Ease(hit / Rules.Shaken);
                c.Hunch = Mathf.Lerp(c.Hunch, -0.9f, k); c.TipR = tip + new Vector3(0.05f, 0.16f, -0.05f) * k; c.TipL = tip + new Vector3(-0.05f, 0.16f, -0.05f) * k; c.Mouth = Mouth.Oh; c.Eyes = new Vector3(0f, Rules.High, 0.4f);
            }
            else if (s.Held < 0 && Mathf.Repeat(t * 0.11f, 1f) < 0.09f) c.Eyes = face; // how far are they?
            return c;
        }
    }
}
