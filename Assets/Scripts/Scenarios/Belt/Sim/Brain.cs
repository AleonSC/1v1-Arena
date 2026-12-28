using UnityEngine;

namespace Belt.Sim
{
    /// <summary>
    /// The bot. It takes whatever is closest to the end, has a look at it if it seems odd, and carries it off. The better it is, the
    /// quicker its hand and the fewer things it takes for something else. skill: 0 to 1.
    /// </summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        float x, z = 0.3f, wait, toX, toZ, idle;
        int about = -1, to, held;
        bool looked, sure, over;

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); }

        float Any() => (float)dice.NextDouble();
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Sorting g, int me)
        {
            const float dt = Rules.Frame;
            var s = g.S[me];
            int press = 0;
            if (g.Over) return new Stick { X = x, Z = z };
            wait -= dt; idle += dt;

            if (s.Holding < 0)
            {
                if ((held & Stick.Take) != 0) { held = 0; about = -1; wait = Mathf.Max(wait, By(0.35f, 0.08f)); }
                int i = Next(s);
                if (i >= 0)
                {
                    ref var it = ref s.Items[i];
                    if (it.Id != about) { about = it.Id; looked = false; }
                    toX = it.X; toZ = it.Z - s.Speed * 0.05f;
                    if (wait <= 0f && Near(0.16f)) { held = Stick.Take; wait = By(0.45f, 0.14f) * (0.7f + 0.6f * Any()); sure = false; }
                }
                else { toX = 0.3f; toZ = 0f; }
            }
            else if (wait <= 0f)
            {
                ref var it = ref s.Items[s.Holding];
                bool odd = it.Shaky || it.Sent;
                if (it.Wrapped && Any() < By(0.75f, 1f)) { press = Stick.Turn; wait = By(0.7f, 0.3f); }
                else if (odd && !looked && Any() < By(0.35f, 0.95f)) { press = Stick.Turn; looked = true; wait = By(0.7f, 0.32f); }
                else if (!sure)
                {
                    to = Decide(s, it);
                    sure = true;
                    over = Things.All[it.Kind].Trash && to == Place.Trash && s.Wait <= 0f && Any() < By(0.15f, 0.35f);
                    toX = Place.OutX(to) + (Any() - 0.5f) * 0.3f; toZ = Place.OutZ(to) + (Any() - 0.5f) * 0.4f;
                    wait = By(0.25f, 0.05f);
                }
                else if (over) { press = Stick.Throw; over = false; sure = false; wait = 0.3f; }
                else if (Place.At(x, z) == to && Near(0.35f)) held = 0;
            }

            // A tool, once it has thought about it
            if (s.Tools[0] == 0) idle = 0f;
            else if (idle > By(9f, 3f)) { press |= Stick.Use; idle = 0f; }

            float run = By(2.6f, 6.0f) * dt;
            var way = new Vector2(toX - x, toZ - z);
            float far = way.magnitude, go = Mathf.Min(far, Mathf.Min(run, far * dt * 14f + 0.002f));
            if (far > 1e-4f) { x += way.x / far * go; z += way.y / far * go; }
            return new Stick { X = x, Z = z, Held = held | press };
        }

        bool Near(float close) { float dx = toX - x, dz = toZ - z; return dx * dx + dz * dz < close * close; }

        /// <summary>The one that will be gone first, of those it doesn't mean to leave.</summary>
        static int Next(Side s)
        {
            int best = -1; float least = 1.7f;
            for (int i = 0; i < Side.Most; i++)
                if (s.Items[i].State == Is.Belt && s.Items[i].Z < least && s.Items[i].Z > Place.End + 0.2f && (Wanted(s, s.Items[i]) || s.Items[i].Wrapped)) { least = s.Items[i].Z; best = i; }
            return best;
        }

        static bool Wanted(Side s, Item it)
        {
            var t = Things.All[it.Kind];
            if (t.LooksLike >= 0) t = Things.All[t.LooksLike];
            if (t.Trash) return true;
            foreach (int w in s.Words) if ((t.Fits & Things.Of(w)) != 0) return true;
            return false;
        }

        int Decide(Side s, Item it)
        {
            if (Any() < By(0.16f, 0.02f)) return dice.Next(Place.Outs);
            var t = Things.All[it.Kind];
            if (t.LooksLike >= 0 && !it.Back) t = Things.All[t.LooksLike]; // all it can see
            if (t.Trash) return Place.Trash;
            // It takes the signs for where they were a moment ago
            for (int k = 0; k < Place.Signs; k++) if ((t.Fits & Things.Of(s.Words[k])) != 0) return s.Flipped[k] < By(2.5f, 0.5f) ? dice.Next(Place.Signs) : k;
            return Place.Trash;
        }
    }
}
