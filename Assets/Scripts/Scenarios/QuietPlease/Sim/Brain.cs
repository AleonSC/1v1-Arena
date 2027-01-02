using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Quiet.Sim
{
    /// <summary>The bot. It looks along a few wrong shelves before it finds its book, holds its breath when she comes near, and throws things at whoever is winning.</summary>
    public sealed class Brain
    {
        const float dt = Rules.Frame;

        readonly Dice dice;
        readonly float wit;
        readonly List<Vector2> look = new List<Vector2>();
        int after = -1;
        float cool, read, still, charge = -1f;
        bool held;
        Vector2 aim, was;

        /// <param name="skill">0 is easy, 1 is hard.</param>
        public Brain(float skill, int seed)
        {
            dice = new Dice(seed);
            wit = Mathf.Lerp(0.12f, 0.92f, skill);
            cool = 7f + Luck() * 5f;
        }

        float Luck() => (float)dice.NextDouble();

        /// <summary>A stick that walks this way. What comes out of the line is what the game gets too.</summary>
        static Stick To(Vector2 way, float yaw)
        {
            float a = (Hall.Turn(way) - yaw) * Mathf.Deg2Rad;
            return new Stick { Yaw = yaw, Move = way == Vector2.zero ? Vector2.zero : new Vector2(Mathf.Sin(a), Mathf.Cos(a)) };
        }

        public Stick Think(Match g, int who)
        {
            Player p = g.P[who], o = g.P[1 - who];
            var h = g.Her;
            if (p.Out > 0f || g.Over) { charge = -1f; held = false; return Stick.Unpack(Stick.Idle(p).Pack()); }
            var s = Walk(g, p, o, h);
            Toss(g, p, o, h, ref s);
            return Stick.Unpack(s.Pack());
        }

        Stick Walk(Match g, Player p, Player o, Librarian h)
        {
            float d = (h.At - p.At).magnitude;
            bool mine = h.After && (h.To - p.At).magnitude < 2.6f;
            Vector2 goal = p.At;
            bool found = false;
            int got = g.Got(p.Who);
            if (got == Rules.Books) { goal = Hall.Desk; found = true; }
            else
            {
                float best = 1e9f;
                for (int i = p.Who * Rules.Books; i < (p.Who + 1) * Rules.Books; i++)
                {
                    if (!g.Books[i].There) continue;
                    var at = Hall.Places[g.Books[i].Place].Stand;
                    float far = Hall.Far(p.At, at) + ((at - h.At).magnitude < 3f ? 6f : 0f);
                    if (far < best) { best = far; goal = at; found = true; }
                }
                // It doesn't know at once: first it looks along a few other shelves
                int now = got * 100 + p.Shushes;
                if (after != now)
                {
                    after = now; look.Clear(); read = 0f;
                    for (int i = Mathf.RoundToInt(3.4f - wit * 2f + Luck()); i > 0; i--) look.Add(Hall.Places[dice.Next(Hall.Places.Length)].Stand);
                }
                if (look.Count > 0)
                {
                    goal = look[0];
                    if ((goal - p.At).magnitude < 0.5f) { goal = p.At; if ((read += dt) > 1.1f) { read = 0f; look.RemoveAt(0); } }
                }
            }

            // Too close: not a sound, until she's gone or it can't be held any longer
            float near = 2f + wit * 1.2f;
            held = held ? d < near + 1f && p.Breath > 0.06f : d < near && p.Breath > 0.35f;
            if (held)
            {
                var off = Vector2.zero;
                if (mine || d < 1.2f)
                {
                    off = (p.At - h.At).normalized;
                    if (!Hall.Free(p.At + off * 0.6f)) off = new Vector2(off.y, -off.x);
                    if (!Hall.Free(p.At + off * 0.6f)) off = -off;
                }
                var s = To(off, p.Yaw);
                s.Hold = true; s.Sneak = true;
                return s;
            }

            bool can = p.AtDesk || p.Book >= 0 && look.Count == 0;
            if (can && (d > 2.2f || wit < 0.3f)) { var s = To(Vector2.zero, p.Yaw); s.Take = true; return s; }
            var way = found && (goal - p.At).magnitude > 0.15f && !can ? Hall.Go(p.At, goal) : Vector2.zero;
            // Against a corner: a step to the side
            still = way != Vector2.zero && (p.At - was).magnitude < 0.004f ? still + dt : Mathf.Max(0f, still - dt * 2f);
            was = p.At;
            if (still > 0.5f) way = new Vector2(way.y, -way.x);
            if (still > 1f) still = 0f;
            var walk = To(way, way == Vector2.zero || charge >= 0f ? p.Yaw : Mathf.MoveTowardsAngle(p.Yaw, Hall.Turn(way), 420f * dt));
            walk.Sneak = d < 4.6f + wit || mine;
            walk.Run = !walk.Sneak && d > 11f && !h.After && wit > 0.35f;
            if (wit > 0.5f) foreach (var c in Hall.Creaks) if ((c - p.At).magnitude < Hall.CreakWide + 0.5f) { walk.Sneak = true; walk.Run = false; }
            return walk;
        }

        /// <summary>Turns to where it wants it, holds the throw as long as that takes, and lets go.</summary>
        void Toss(Match g, Player p, Player o, Librarian h, ref Stick s)
        {
            if (charge >= 0f)
            {
                var way = aim - p.At;
                float turn = Hall.Turn(way), yaw = Mathf.MoveTowardsAngle(p.Yaw, turn, 540f * dt);
                // The feet keep going where they went
                var walks = Hall.Way(s.Yaw) * s.Move.y + Hall.Way(s.Yaw + 90f) * s.Move.x;
                var again = To(walks, yaw);
                s.Yaw = yaw; s.Move = again.Move; s.Run = false;
                float need = Mathf.Clamp01((way.magnitude - Rules.Short) / (Rules.Of(p.Ready).Far - Rules.Short));
                bool there = Mathf.Abs(Mathf.DeltaAngle(yaw, turn)) < 3f && p.Charge >= need - 0.02f && p.Charge > 0f;
                s.Throw = !there;
                if (there || p.Ready == Thing.None || (charge += dt) > 2.5f) charge = -1f;
                return;
            }
            if ((cool -= dt) > 0f || p.Carries == 0 || o.Out > 0f || p.Doing != Doing.Nothing) return;
            float d = (o.At - p.At).magnitude;
            bool mine = h.Mood != Mood.Wander && (h.To - p.At).magnitude < 3f;
            if (mine && (h.At - p.At).magnitude < 7f) aim = Hall.Floor(p.At + Hall.Way(Hall.Turn(p.At - h.At) + 90f) * 8f); // off its own trail
            else if (d > 3.5f && d < 12f && (h.At - o.At).magnitude < 11f) { float e = 2.6f - wit * 1.8f; aim = Hall.Floor(o.At + new Vector2((Luck() * 2f - 1f) * e, (Luck() * 2f - 1f) * e)); }
            else return;
            int pick = dice.Next(Rules.Pockets);
            for (int i = 0; i < Rules.Pockets && p.Bag[pick] == Thing.None; i++) pick = (pick + 1) % Rules.Pockets;
            s.Pick = pick + 1;
            charge = 0f;
            cool = 9f + Luck() * 9f - wit * 3f;
        }
    }
}
