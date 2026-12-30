using Giants.Sim;
using UnityEngine;

namespace Giants
{
    /// <summary>What the big sign doesn't say: whose turn begins, how long the ball has got away with it, and what the keys do.</summary>
    public sealed class GiantsHud
    {
        float hitT = 9f, goT = 9f, timeT = 9f, ended, dash = 1f;
        int hitN;

        public void Reset(Game g) { hitT = goT = timeT = 9f; ended = 0f; }

        static string Player(int p, int me) => me < 0 ? Make.PlayerName(p) : p == me ? "You" : "Rival";

        /// <summary>me: who sits here, or -1.</summary>
        public void Happen(Game g, Sim.Event e, int me)
        {
            switch (e.Kind)
            {
                case Ev.Turn: hitT = goT = timeT = 9f; hitN = 0; break;
                case Ev.Go: goT = 0f; break;
                case Ev.Kick: hitT = 0f; hitN++; break;
                case Ev.Time: timeT = 0f; break;
            }
        }

        public void Tick(Game g, float dt)
        {
            hitT += dt; goT += dt; timeT += dt;
            if (g.Over) ended += dt;
            dash = Mathf.Clamp01(1f - g.Cool / Rules.DashEvery);
        }

        public void Draw(Game g, GiantsView view, int me)
        {
            float w = UI.W;
            if (g.Over) { End(g, me, w); return; }
            string who = Player(g.Who, me), is_ = me >= 0 && g.Who == me ? "You're the ball" : who + " is the ball";
            var hue = GiantsView.Lamp(g.Who);
            if (g.Phase == Phase.Ready)
            {
                float come = Mathf.Clamp01(g.T * 5f), go = Mathf.Clamp01((Rules.Ready - g.T) * 6f), a = come * go, x = w * 0.5f - (1f - come) * 120f;
                string more = me >= 0 && g.Who == me ? "Don't get kicked!" : me >= 0 ? "Your turn is next" : "Turn " + (g.Turn + 1) + " of " + Rules.Turns;
                if (me >= 0 && g.Who != me && g.Turn == Rules.Turns - 1) more = "Last turn";
                float wide = Mathf.Max(GiantsPaint.Wide(is_, 92), GiantsPaint.Wide(more, 40)) + 190f;
                GiantsPaint.Leaning(new Rect(x - wide * 0.5f, 404f, wide, 184f), GiantsPaint.Thin(GiantsPaint.Plate, a));
                GiantsPaint.Flat(new Rect(x - wide * 0.5f + 92f, 520f, (wide - 184f) * Mathf.Clamp01(1f - g.T / Rules.Ready), 5f), GiantsPaint.Thin(hue, a));
                GiantsPaint.Write(is_, new Vector2(x, 464f), 92, GiantsPaint.Thin(hue, a));
                GiantsPaint.Write(more, new Vector2(x, 553f), 40, GiantsPaint.Thin(GiantsPaint.White, a));
            }
            if (goT < 0.7f) Shout("Go!", w, 500f, goT, 0.7f, 150, GiantsPaint.White);
            if (timeT < Rules.After) Shout(hitN == 0 ? "Not a single kick!" : "Kicked " + (hitN == 1 ? "once" : hitN + " times"), w, 470f, timeT, Rules.After, 96, hitN == 0 ? GiantsPaint.Amber : GiantsPaint.White);
            if (hitT < 0.9f && g.Phase == Phase.Live) Shout("Kicked!", w, 430f, hitT, 0.9f, 128, GiantsPaint.Hot);

            if (g.Phase == Phase.Live)
            {
                bool best = g.Streak >= g.Best[g.Who] - 0.02f && g.Streak > 5f;
                // The big sign says how much time is left too, but there may be a man in front of it
                bool hurry = g.Clock <= Rules.LastSeconds;
                GiantsPaint.Leaning(new Rect(40f, 940f, 520f, 96f), GiantsPaint.Plate);
                GiantsPaint.Write(hurry ? g.Clock.ToString("0.0") : Mathf.CeilToInt(g.Clock).ToString(), new Vector2(178f, 987f), 64, hurry ? GiantsPaint.Hot : GiantsPaint.White, 1);
                GiantsPaint.Write("seconds", new Vector2(192f, 973f), 26, GiantsPaint.Faint, -1); GiantsPaint.Write("left", new Vector2(192f, 1001f), 28, GiantsPaint.White, -1);
                GiantsPaint.Write(g.Streak.ToString("0.0"), new Vector2(394f, 987f), 64, hitT < 0.6f ? GiantsPaint.Hot : best ? GiantsPaint.Amber : GiantsPaint.White, 1);
                GiantsPaint.Write("seconds", new Vector2(408f, 973f), 26, GiantsPaint.Faint, -1); GiantsPaint.Write(best ? "new best!" : "untouched", new Vector2(408f, 1001f), 28, best ? GiantsPaint.Amber : GiantsPaint.White, -1);
            }
            if (me >= 0 && g.Who == me) Moves(w);
        }

        static void Shout(string what, float w, float y, float t, float lasts, int size, Color hue)
        {
            float big = t < 0.10f ? Mathf.Lerp(0.5f, 1.16f, t / 0.10f) : Mathf.Lerp(1.16f, 1f, Mathf.Clamp01((t - 0.10f) * 9f)), a = Mathf.Clamp01((lasts - t) * 5f);
            GiantsPaint.Write(what, new Vector2(w * 0.5f, y), Mathf.RoundToInt(size * big), GiantsPaint.Thin(hue, a), 0, true);
        }

        /// <summary>At the bottom right: which key does what.</summary>
        void Moves(float w)
        {
            string roll = Controls.Say("[WASD]", "[Left stick]"), jump = Controls.Say("[Space]", "[A]");
            const float y = 988f; const int size = 34;
            float a = GiantsPaint.KeyWide(roll, size) + GiantsPaint.Wide("Roll", 38) + 16f, b = GiantsPaint.KeyWide(jump, size) + GiantsPaint.Wide("Dash", 38) + 16f + 74f, wide = a + b + 46f + 110f, x = w - 40f - wide;
            GiantsPaint.Leaning(new Rect(x, 940f, wide, 96f), GiantsPaint.Plate);
            x += 55f;
            x += GiantsPaint.Key(roll, x, y, size) + 16f; GiantsPaint.Write("Roll", new Vector2(x, y), 38, GiantsPaint.White, -1); x += GiantsPaint.Wide("Roll", 38) + 46f;
            bool ready = dash >= 1f;
            x += GiantsPaint.Key(jump, x, y, size, ready ? 1f : 0.55f) + 16f; GiantsPaint.Write("Dash", new Vector2(x, y), 38, ready ? GiantsPaint.White : GiantsPaint.Faint, -1); x += GiantsPaint.Wide("Dash", 38) + 16f + 29f;
            GiantsPaint.Ring(new Vector2(x, y), 27f, 9f, dash, ready ? GiantsPaint.Amber : GiantsPaint.White, new Color(1f, 1f, 1f, 0.16f));
            if (ready) GiantsPaint.Round(new Vector2(x, y), 10f, GiantsPaint.Amber);
        }

        void End(Game g, int me, float w)
        {
            float come = Mathf.Clamp01(ended * 4f), a = come;
            int first = me == 1 ? 1 : 0;
            const float wide = 940f, high = 470f;
            var r = new Rect(w * 0.5f - wide * 0.5f, 300f + 50f * (1f - come), wide, high);
            GiantsPaint.Flat(r, GiantsPaint.Thin(GiantsPaint.Plate, a * 1.08f));
            var hue = g.Winner < 0 ? GiantsPaint.White : GiantsView.Lamp(g.Winner);
            GiantsPaint.Flat(new Rect(r.x, r.y, r.width, 8f), GiantsPaint.Thin(hue, a));
            string end = g.Winner < 0 ? "A draw!" : me < 0 ? Make.PlayerName(g.Winner) + " wins!" : g.Winner == me ? "You win!" : "Your rival wins";
            GiantsPaint.Write(end, new Vector2(w * 0.5f, r.y + 84f), 100, GiantsPaint.Thin(hue, a));
            for (int side = 0; side < 2; side++)
            {
                int p = side == 0 ? first : 1 - first;
                float x = w * 0.5f + (side == 0 ? -190f : 190f) + 60f, on = Mathf.Clamp01((ended - 0.4f) * 4f);
                GiantsPaint.Write(Player(p, me), new Vector2(x, r.y + 176f), 44, GiantsPaint.Thin(GiantsView.Lamp(p), on));
                GiantsPaint.Write(g.Kicks[p].ToString(), new Vector2(x, r.y + 266f), 130, GiantsPaint.Thin(GiantsPaint.Amber, on));
                GiantsPaint.Write(g.Best[p].ToString("0.0") + " s", new Vector2(x, r.y + 394f), 60, GiantsPaint.Thin(GiantsPaint.White, Mathf.Clamp01((ended - 0.9f) * 4f)));
            }
            GiantsPaint.Write("Kicks", new Vector2(r.x + 60f, r.y + 270f), 42, GiantsPaint.Thin(GiantsPaint.White, a), -1);
            GiantsPaint.Write("Longest", new Vector2(r.x + 60f, r.y + 376f), 36, GiantsPaint.Thin(GiantsPaint.White, a), -1); GiantsPaint.Write("untouched", new Vector2(r.x + 60f, r.y + 412f), 36, GiantsPaint.Thin(GiantsPaint.White, a), -1);
        }
    }
}
