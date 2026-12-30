using System.Collections.Generic;
using UnityEngine;

namespace Pointed.Sim
{
    /// <summary>
    /// The bot, on either side. Hiding, it walks from ticket to ticket and minds the pointer. Seeking, it looks at one spot after the
    /// other and only knows what it has noticed there: the longer somebody is in view, and the odder they behave, the sooner.
    /// </summary>
    public sealed class Brain
    {
        const int Side = 94; // squares of a metre, from the middle of the hall
        static readonly bool[] free = Squares();

        readonly System.Random dice;
        readonly float skill;

        // Hiding
        readonly List<Vector2> path = new List<Vector2>();
        readonly int[] far = new int[Side * Side];
        readonly Queue<int> queue = new Queue<int>();
        int ticket = -1, wanted;
        float plan, yaw, pitch, stop, think, brave, stuck, lazy, startle;
        bool begun, bolt, asked, along;
        Vector2 last;

        // Seeking
        Vector2 hand, glance, lead;
        float look, sure, seen = -99f, press, trap, calm;
        int suspect = Match.Nobody;
        bool knows;

        /// <param name="skill">0 is easy, 1 is hard.</param>
        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); lazy = Any(0.4f, 1.6f); }

        float Any() => (float)dice.NextDouble();
        float Any(float a, float b) => a + (b - a) * Any();
        float Of(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Of(float easy, float normal, float hard) => skill < 0.5f ? Mathf.Lerp(easy, normal, skill * 2f) : Mathf.Lerp(normal, hard, skill * 2f - 1f);
        Vector2 Way() { float a = Any(0f, 2f * Mathf.PI); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }

        public Stick Think(Match g, int who) => Stick.Unpack((who == g.Seeks ? Seek(g) : Hide(g)).Pack());

        // ---------------------------------------------------------------- finding the way

        static bool[] Squares()
        {
            var all = new bool[Side * Side];
            for (int i = 0; i < all.Length; i++) { var m = Middle(i); all[i] = Hall.Free(Mathf.RoundToInt(m.x * 100f), Mathf.RoundToInt(m.y * 100f), 45) && m.magnitude < Rules.Edge - 0.5f; }
            return all;
        }
        static Vector2 Middle(int i) => new Vector2(i % Side + 0.5f - Side / 2, i / Side + 0.5f - Side / 2);
        static int Square(Vector2 at) => Mathf.Clamp(Mathf.FloorToInt(at.x) + Side / 2, 0, Side - 1) + Side * Mathf.Clamp(Mathf.FloorToInt(at.y) + Side / 2, 0, Side - 1);
        static int Free(Vector2 at)
        {
            int best = Square(at);
            if (free[best]) return best;
            float least = 1e9f;
            for (int i = 0; i < free.Length; i++) if (free[i] && (Middle(i) - at).sqrMagnitude < least) { least = (Middle(i) - at).sqrMagnitude; best = i; }
            return best;
        }
        static bool Clear(Vector2 a, Vector2 b) => Hall.Clear(Mathf.RoundToInt(a.x * 100f), Mathf.RoundToInt(a.y * 100f), Mathf.RoundToInt(b.x * 100f), Mathf.RoundToInt(b.y * 100f), 40);

        /// <summary>Whether one can get there at all, from the middle of the way in. For the tests.</summary>
        public static int Reached(Vector2 from) { var b = new Brain(0f, 1); b.Spread(from); int n = 0; foreach (int f in b.far) if (f >= 0) n++; return n; }
        public static int Open { get { int n = 0; foreach (bool f in free) if (f) n++; return n; } }

        void Spread(Vector2 goal)
        {
            for (int i = 0; i < far.Length; i++) far[i] = -1;
            int g = Free(goal);
            far[g] = 0; queue.Clear(); queue.Enqueue(g);
            while (queue.Count > 0)
            {
                int n = queue.Dequeue(), x = n % Side, z = n / Side;
                for (int k = 0; k < 4; k++)
                {
                    int u = x + (k == 0 ? 1 : k == 1 ? -1 : 0), v = z + (k == 2 ? 1 : k == 3 ? -1 : 0), m = u + v * Side;
                    if (u < 0 || v < 0 || u >= Side || v >= Side || !free[m] || far[m] >= 0) continue;
                    far[m] = far[n] + 1; queue.Enqueue(m);
                }
            }
        }

        void Plan(Vector2 from, Vector2 goal)
        {
            Spread(goal);
            path.Clear();
            var squares = new List<Vector2>();
            for (int n = Free(from), i = 0; far[n] > 0 && i < 400; i++)
            {
                int best = n;
                for (int v = -1; v < 2; v++)
                    for (int u = -1; u < 2; u++)
                    {
                        int x = n % Side + u, z = n / Side + v, m = x + z * Side;
                        if (x < 0 || z < 0 || x >= Side || z >= Side || far[m] < 0 || far[m] >= far[best]) continue;
                        if (u != 0 && v != 0 && (!free[n + u] || !free[n + v * Side])) continue;
                        best = m;
                    }
                if (best == n) break;
                squares.Add(Middle(n = best));
            }
            squares.Add(goal);
            // Straight on wherever that is possible
            var at = from;
            for (int i = 0; i < squares.Count;)
            {
                int j = i;
                for (int k = i + 1; k < squares.Count; k++) if (Clear(at, squares[k])) j = k;
                path.Add(at = squares[j]);
                i = j + 1;
            }
        }

        // ---------------------------------------------------------------- hiding

        Stick Hide(Match g)
        {
            const float dt = Rules.Frame;
            var s = new Stick();
            if (!begun) { begun = true; yaw = g.Yaw; pitch = 5f; last = g.At; }
            float danger = g.Glass > 0f ? 99f : (g.Pointer - g.At).magnitude;
            bool worn = g.Wear > 0f, ready = g.Copied != Match.Nobody && !worn && g.Wait <= 0f;
            think -= dt; stop -= dt; plan -= dt; brave -= dt;

            // Somebody else's look, as soon as there is one to be had, and another one now and then
            if (think <= 0f && !worn)
            {
                think = Any(0.4f, 1.1f);
                if (g.Copied == Match.Nobody ? Any() < Of(0.35f, 0.9f) : Any() < 0.03f) s.Copy = true;
                // It goes on when the pointer comes near
                if (ready && danger < Of(3.5f, 7f) && Any() < Of(0.45f, 0.95f)) s.Wear = true;
            }

            if (ticket < 0 || g.Gone[ticket])
            {
                bool first = ticket < 0;
                ticket = Next(g);
                plan = 0f; stuck = 0f;
                if (!first && Any() < Of(0.65f, 0.75f)) { bolt = Any() < Of(0.95f, 0.6f, 0.3f); brave = Any(1.5f, 3f) * Of(1.8f, 1.2f, 1f); } // away from where the seeker looks now
                else stop = Any(0.2f, 1.2f) * lazy * Of(3f, 1.5f, 1f);
            }
            if (plan <= 0f || path.Count == 0 && g.Beside() != ticket) { plan = Any(2.5f, 5f); Plan(g.At, g.Crowd.Tickets[ticket]); }
            if (brave <= 0f) bolt = false;

            // Under the pointer: those who stand still are one of many
            if (danger < Of(1.6f, 3.2f) && !worn && stop <= 0f && brave <= 0f) { if (Any() < Of(0.55f, 0.9f)) stop = Any(0.8f, 1.8f); else brave = Any(1f, 2f); }

            // Those next to them step away from it: so do they, unless they forget, or there is a ticket to wait for
            if (danger < Rules.Shy + 0.6f && !worn && (startle += dt) > 0.4f) { if (!asked) { asked = true; along = Any() < Of(0.4f, 0.9f); } }
            else if (danger > Rules.Shy + 0.6f) { startle = 0f; asked = along = false; }

            var move = Vector2.zero;
            bool aside = along && danger < Rules.Shy && g.Beside() != ticket;
            if (aside) move = danger > 0.05f ? (g.At - g.Pointer) / danger : Vector2.up;
            else if (g.Beside() == ticket) stop = Mathf.Max(stop, 0f); // and wait for it
            else if (stop <= 0f)
            {
                while (path.Count > 0 && (path[0] - g.At).magnitude < 0.5f) path.RemoveAt(0);
                if (path.Count > 0) move = (path[0] - g.At).normalized;
                if ((g.At - last).magnitude < 0.3f * Rules.Walk * dt) stuck += dt; else stuck = Mathf.Max(0f, stuck - dt);
                if (stuck > 0.6f) { stuck = 0f; plan = 0f; if (++wanted % 3 == 0) ticket = Next(g); }
            }
            last = g.At;

            // They look where they go, and up at the pointer when it is near
            var to = danger < 12f && danger > 0.5f && move == Vector2.zero ? g.Pointer - g.At : move;
            if (to != Vector2.zero) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, 1f - Mathf.Exp(-4f * dt));
            pitch = Mathf.Lerp(pitch, danger < 12f && move == Vector2.zero ? 22f : 3f, 2f * dt);
            s.Yaw = Mathf.Repeat(yaw + 180f, 360f) - 180f; s.Pitch = pitch;
            float sin = Mathf.Sin(yaw * Mathf.Deg2Rad), cos = Mathf.Cos(yaw * Mathf.Deg2Rad);
            s.Move = new Vector2(move.x * cos - move.y * sin, move.x * sin + move.y * cos) * (bolt ? 1f : Of(0.75f, 0.9f, 0.95f));
            s.Run = bolt && move != Vector2.zero;
            return s;
        }

        /// <summary>A ticket that isn't far, and not where the pointer is.</summary>
        int Next(Match g)
        {
            int best = -1;
            float least = 1e9f;
            for (int i = 0; i < g.Gone.Length; i++)
            {
                if (g.Gone[i]) continue;
                var at = g.Crowd.Tickets[i];
                float cost = (at - g.At).magnitude + Any(0f, Of(14f, 6f)) + Mathf.Max(0f, 9f - (at - g.Pointer).magnitude) * 2f + (i == ticket ? 25f : 0f);
                if (cost < least) { least = cost; best = i; }
            }
            return best;
        }

        // ---------------------------------------------------------------- seeking

        Stick Seek(Match g)
        {
            const float dt = Rules.Frame;
            if (!begun) { begun = true; hand = glance = g.Pointer; calm = Any(2f, 4f); }
            var s = new Stick { Seeks = true, Who = Match.Nobody };
            look -= dt; press -= dt; calm -= dt; seen -= dt;
            bool free_ = g.Stab <= 0f && g.Glass <= 0f;

            if (free_ && calm <= 0f)
            {
                float off = (g.At - hand).magnitude;
                // What there is to notice: somebody who goes where nobody goes, runs, or stays where most step aside
                float odd = (g.Speed > 2.6f ? 3.2f : off < Rules.Shy ? g.Speed > 0.3f ? 0.72f : 0.6f : g.Speed > 0.3f ? 1f : 0.42f) * (g.Wear > 0f ? 0.05f : 1f), wide = Of(3.2f, 4.6f);
                bool near = off < wide;
                if (near) sure += dt * odd * Of(0.8f, 0.64f, 0.4f) * (1.25f - off / wide); else sure = Mathf.Max(0f, sure - dt * 0.35f);
                if (g.Wear > 0f) sure = Mathf.Max(0f, sure - dt * 0.6f);
                if (sure > 0.55f) { knows = true; lead = g.At; suspect = Match.Hider; look = Mathf.Max(look, 0.5f); }
                else if (suspect == Match.Hider) { suspect = Match.Nobody; knows = false; look = 0f; }

                // Or it takes somebody for them who isn't
                if (suspect == Match.Nobody && (trap -= dt) <= 0f)
                {
                    trap = 0.5f;
                    foreach (int i in g.Crowd.Lookalikes)
                        if ((g.Crowd.All[i].At(g.Time) - hand).magnitude < 2.2f && Any() < Of(0.34f, 0.10f)) { suspect = i; press = Any(0.3f, 0.7f); trap = 6f; }
                    if (suspect == Match.Nobody && Any() < Of(0.012f, 0.004f)) { suspect = Someone(g); press = 0.4f; trap = 5f; }
                }

                if (suspect == Match.Hider)
                {
                    glance = g.At;
                    if (sure > 1f && (hand - g.At).magnitude < 0.9f && press <= 0f) { s.Click = true; s.Who = Match.Hider; sure = 0.2f; press = 1f; }
                }
                else if (suspect != Match.Nobody)
                {
                    glance = g.Crowd.All[suspect].At(g.Time);
                    if ((hand - glance).magnitude < 0.8f && press <= 0f) { s.Click = true; s.Who = suspect; suspect = Match.Nobody; look = 0f; }
                }
                else if (look <= 0f) Glance(g);
            }

            // A hand that moves from spot to spot, slows down there, and is never quite still
            float quick = Of(3.2f, 5.5f);
            hand += Vector2.ClampMagnitude((glance - hand) * (quick * dt), Of(16f, 26f) * dt);
            s.Hand = hand;
            return s;
        }

        int Someone(Match g)
        {
            for (int i = 0; i < 40; i++) { int n = dice.Next(g.Crowd.All.Count); if ((g.Crowd.All[n].At(g.Time) - hand).magnitude < 5f) return n; }
            return Match.Nobody;
        }

        void Glance(Match g)
        {
            look = Any(0.5f, 1.3f) * Of(1.3f, 0.9f);
            if (g.Hinted > 0f) { knows = true; lead = g.Hint; seen = 9f; }
            if (seen <= 0f) knows = false;
            if (knows && Any() < Of(0.78f, 0.85f))
            {
                // They can have walked on since
                float wide = Mathf.Min(16f, 3f + (9f - seen) * 1.7f);
                glance = lead + Way() * (Mathf.Sqrt(Any()) * wide);
            }
            else if (Any() < 0.45f) glance = hand + Way() * Any(3f, 8f); // the next bit
            else glance = new Vector2(Any(-1f, 1f), Any(-1f, 1f)) * (Rules.Crowd * 0.9f);
            glance = Vector2.ClampMagnitude(glance, Rules.Crowd);
        }
    }
}
