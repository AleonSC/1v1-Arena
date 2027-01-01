using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// The hatch in the garage's ceiling, and the stairs that are folded up on it: a pull on its cord brings it down, and they unfold until they stand on the floor. It stays the way somebody
    /// has put it. Whoever wants up or down opens it for themselves, and while they're on the stairs it doesn't move. Nobody walks through the stairs, and whoever stands where they come down is
    /// pushed out from under them.
    /// Like the sliding door (Slider.cs) each player has their own latest word on it, with a number that says whose is newer.
    /// </summary>
    public sealed class Ladder
    {
        /// <summary>How steep the stairs are when they're down, in degrees, how long the part on the hatch itself is, and each of the two that fold. Art/Den/attic.py builds them from these.</summary>
        public const float Lean = 57f, Long = 1.40f, Fold = 0.85f;
        /// <summary>How long it takes, in seconds: down, and up again.</summary>
        public const float Opening = 1.95f, Shutting = 1.70f;
        const float Heads = 0.36f;    // open this far, it's down to where people's heads are
        const float Patience = 3.5f;  // how long it waits there for somebody who doesn't move
        const int Most = 1 << 20;
        /// <summary>What nobody walks through once it's down: further to the left the stairs are over everybody's heads.</summary>
        public const float Left = -8.45f, Right = -7.42f, Near = Floor.LoftZ - 0.32f, Far = Floor.LoftZ + 0.37f;

        struct Word { public int Touch; public bool Open; }
        readonly Word[] of = new Word[Party.Most];
        float waited;

        Word Now
        {
            get
            {
                var now = of[0];
                foreach (var w in of) if (w.Touch > now.Touch) now = w;
                return now;
            }
        }

        /// <summary>It's to be open: maybe it's still on its way, or waits for somebody.</summary>
        public bool Open => Now.Open;
        /// <summary>How far it has come down, 0 to 1. At 1 the stairs stand on the floor.</summary>
        public float Down { get; private set; }
        /// <summary>You can climb it.</summary>
        public bool Ready => Down >= 1f;
        /// <summary>Which way it went last: true is down.</summary>
        public bool Opens { get; private set; }
        /// <summary>It's in people's way.</summary>
        public bool Blocks => Down > (Open ? 0.12f : 0.45f);

        // How the three parts turn, in degrees: the hatch from the ceiling, and each of the two that fold on the one before it, from flat on its back to straight on.
        public float Swing => Lean * Q.Ease(0f, 0.85f, Down * Opening);
        public float Knee => 180f * (1f - Q.Ease(0.80f, 1.45f, Down * Opening));
        public float Foot => 180f * (1f - Q.Ease(1.35f, 1.95f, Down * Opening));

        public void Push(int p, bool open)
        {
            if (open != Open) of[p] = new Word { Touch = Mathf.Min(Most, Now.Touch + 1), Open = open };
        }

        /// <summary>One frame. all: everybody there is.</summary>
        public void Step(Guest[] all, float dt)
        {
            float next = Mathf.MoveTowards(Down, Open ? 1f : 0f, dt / (Open ? Opening : Shutting));
            if (next == Down) { waited = 0f; return; }
            if (next < Down) { foreach (var g in all) if (g.Here && g.Climbs && g.Clock > 0f) return; } // until they're off it
            else if (Down <= Heads && next > Heads && waited < Patience)
                foreach (var g in all) if (g.Here && !g.Climbs && Under(g.At, Floor.Body * 0.6f)) { waited += dt; return; } // until they're out of the way
            Opens = next > Down;
            Down = next;
        }

        static bool Under(Vector2 p, float body) => p.x > Left - body && p.x < Right + body && p.y > Near - body && p.y < Far + body;

        /// <summary>In the gap between the stairs and the pool table, which is for folding them up: the table can be played from its other sides.</summary>
        public bool Beside(Vector2 p) => Open && p.x > Left - Floor.Body && p.x < Right + Floor.Body && p.y > Far && p.y < Floor.PoolZ - Floor.PoolDeep;

        /// <summary>Out from under it, or out of the stairs, a step at a time: to the foot of them or towards the table, whichever is nearer.</summary>
        public Vector2 Aside(Vector2 p, float dt)
        {
            const float body = Floor.Body;
            if (!Blocks || !Under(p, body - 0.004f)) return p;
            float right = Right + body - p.x, far = Far + body - p.y, left = p.x - Left + body, most = 2.4f * dt;
            Vector2 to = far <= right && far <= left ? new Vector2(p.x, p.y + Mathf.Min(most, far)) : right <= left ? new Vector2(p.x + Mathf.Min(most, right), p.y) : new Vector2(p.x - Mathf.Min(most, left), p.y);
            return Floor.Clear(to);
        }

        /// <summary>Where a step from one place to another ends: in front of the stairs, if they're in the way.</summary>
        public Vector2 Stops(Vector2 from, Vector2 to)
        {
            const float body = Floor.Body - 0.04f;
            if (!Blocks || !Under(to, body) || Under(from, body)) return to;
            // They come in over one of the sides, and slide along it.
            if (from.x >= Right + body) to.x = Right + body;
            else if (from.x <= Left - body) to.x = Left - body;
            else if (from.y >= Far + body) to.y = Far + body;
            else to.y = Near - body;
            return to;
        }

        /// <summary>The way between the two goes through the stairs.</summary>
        internal static bool Crosses(Vector2 a, Vector2 b)
        {
            const float body = Floor.Body - 0.045f;
            float from = 0f, to = 1f;
            bool Within(float at, float way, float low, float high)
            {
                if (Mathf.Abs(way) < 1e-5f) return at > low && at < high;
                float p = (low - at) / way, q = (high - at) / way;
                from = Mathf.Max(from, Mathf.Min(p, q)); to = Mathf.Min(to, Mathf.Max(p, q));
                return from < to;
            }
            return Within(a.x, b.x - a.x, Left - body, Right + body) && Within(a.y, b.y - a.y, Near - body, Far + body);
        }

        // ------------------------------------------------------------------ on the stairs

        /// <summary>How long it takes to climb them: a step up to them, the stairs, and a step off at the top.</summary>
        public const float ClimbTime = 2.9f, StepsOn = 0.35f, StepsOff = 2.35f;
        /// <summary>How many steps there are, and how high the first one and each of the others is.</summary>
        public const int Rungs = 9;
        const float Slope = 1.539865f; // tan(Lean)
        const float Out = 0.17f;       // the middle of whoever climbs is this far out from the line of the steps
        /// <summary>The n-th step, 0 to 8: the middle of its top, really.</summary>
        public static Vector3 Rung(int n)
        {
            float down = (Rungs - 1 - n + 0.72f) * Floor.GarageTall / (Rungs + 0.18f), a = Lean * Mathf.Deg2Rad;
            return new Vector3(Floor.LoftLeft + down / Slope + 0.066f * Mathf.Sin(a), Floor.GarageTall - down + 0.066f * Mathf.Cos(a) + 0.016f, Floor.LoftZ);
        }

        /// <summary>Where somebody's feet are that long after they've begun to climb: really.</summary>
        public static Vector3 OnStairs(float t)
        {
            float up = Floor.AtticUp * Mathf.Clamp01((t - StepsOn) / (StepsOff - StepsOn));
            float x = Mathf.Min(Floor.LoftLeft + (Floor.GarageTall - up) / Slope + Out, Floor.LoftFoot.x);
            if (t < StepsOn) x = Mathf.Lerp(Floor.LoftFoot.x, x, Q.Ease(t / StepsOn));
            if (t > StepsOff) x = Mathf.Lerp(x, Floor.LoftTop.x - Floor.AtticOff, Q.Ease((t - StepsOff) / (ClimbTime - StepsOff)));
            return new Vector3(x, up, Floor.LoftZ);
        }

        /// <summary>In somebody else's house, or back in our own: shut, until we hear otherwise.</summary>
        public void Forget() { for (int p = 0; p < of.Length; p++) of[p] = default; }

        /// <summary>Someone has gone, but the hatch stays as it is: from now on it's how Player 1 has it.</summary>
        public void Leave(int p) { of[0] = Now; if (p != 0) of[p] = default; }

        /// <summary>A player's own word in two numbers for the other machine.</summary>
        public void Tell(int p, out float touch, out float open) { touch = of[p].Touch; open = of[p].Open ? 1f : 0f; }
        public void Hear(int p, float touch, float open) => of[p] = new Word { Touch = (int)Mathf.Clamp(touch, 0f, Most), Open = open > 0.5f };
    }
}
