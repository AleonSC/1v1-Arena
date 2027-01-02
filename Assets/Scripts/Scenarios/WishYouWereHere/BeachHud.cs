using Beach.Sim;
using UnityEngine;

namespace Beach
{
    /// <summary>What both have in their tanks, how long the sun is still up, what you carry, and what your hands would do now.</summary>
    public sealed class BeachHud
    {
        readonly float[] pop = new float[2];
        string news = ""; float newsT = 9f, newsFor; Color newsHue;
        float now, filled;

        public void Reset(Game g) { pop[0] = pop[1] = 0f; newsT = 9f; newsFor = 0f; filled = 0f; }

        void News(string text, Color hue, float lasts = 2.4f) { news = text; newsHue = hue; newsT = 0f; newsFor = lasts; }

        /// <summary>me: who sits here, or -1.</summary>
        public void Happen(Game g, Sim.Event e, int me)
        {
            switch (e.Kind)
            {
                case Ev.Pour: pop[e.Who] = 1f; break;
                case Ev.Seen: News(e.Who == me ? "The lifeguard saw you! Your water is gone" : Player(e.Who, me) + " got caught taking water!", Hue(e.Who)); break;
                case Ev.Wake: News(me < 0 ? "The lifeguard is up, and after " + Make.PlayerName(1 - e.Who) : e.Who == me ? "He's up! Now he looks for your rival" : "Your rival woke the lifeguard! He's after you", Hue(1 - e.Who), 3f); break;
                case Ev.Pop: if (e.Who != me) News(Player(e.Who, me) + " punctured the " + Shore.Vessels[Mathf.Max(0, e.N)].Name.ToLowerInvariant() + "!", Hue(e.Who)); break;
                case Ev.Hurry: News(Mathf.RoundToInt(Rules.HurryLeft) + " seconds! Only what's in the tank counts", BeachPaper.Red, 3f); break;
                case Ev.Brim: News(e.Who == me ? "Your tank is full!" : Player(e.Who, me) + "'s tank is full!", Hue(e.Who), 3f); break;
            }
        }

        static Color Hue(int p) => p == 0 ? BeachPaper.Red : BeachPaper.Blue;
        static string Player(int p, int me) => me < 0 ? Make.PlayerName(p) : p == me ? "You" : "Rival";

        public void Tick(Game g, int me, float dt)
        {
            now += dt; newsT += dt;
            for (int p = 0; p < 2; p++) pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * 2.5f);
            if (me >= 0) filled = Mathf.Lerp(filled, g.Fullness(me), 1f - Mathf.Exp(-14f * dt));
        }

        public void Draw(Game g, BeachView view, int me, bool open)
        {
            float w = UI.W;
            Heads(g, view, me, open);
            Words(g, view);

            // The tanks. The arena's own board is in the middle
            float wide = Mathf.Min(470f, w / 2f - 310f - 48f - 20f), fit = wide / 470f;
            for (int p = 0; p < 2; p++)
            {
                float big = 5f * pop[p];
                var card = new Rect((p == 0 ? 48f : w - 48f - wide) - big, 42f - big, wide + big * 2f, 92f + big * 2f);
                BeachPaper.Card(card, BeachPaper.Paper);
                string name = Player(p, me), litres = Mathf.RoundToInt(view.Level(p)) + " L";
                float mid = card.y + card.height * 0.5f, x = card.x + 122f * fit, full = card.width - 244f * fit;
                BeachPaper.Write(name, new Vector2(card.x + 62f * fit, mid), BeachPaper.Fits(name, 104f * fit, 36), Hue(p));
                var bar = new Rect(x, mid - 24f, full, 48f);
                BeachPaper.Bar(bar, view.Level(p) / Rules.Tank, Hue(p));
                for (int i = 1; i < 6; i++) UI.Fill(new Rect(bar.x + bar.width * i / 6f - 1f, bar.y + (i % 2 == 0 ? 26f : 34f), 2f, i % 2 == 0 ? 22f : 14f), BeachPaper.Thin(BeachPaper.Ink, 0.55f));
                BeachPaper.Write(litres, new Vector2(card.xMax - 61f * fit, mid), BeachPaper.Fits(litres, 108f * fit, 38), BeachPaper.Ink);
            }

            // The clock, below that board
            bool hurry = g.Left <= Rules.HurryLeft && !g.Over;
            int left = Mathf.CeilToInt(g.Left);
            float beat = hurry ? 4f * Mathf.Max(0f, Mathf.Sin(now * 9f)) : 0f;
            BeachPaper.Card(new Rect(w / 2f - 72f - beat, 98f - beat, 144f + beat * 2f, 66f + beat * 2f), hurry ? BeachPaper.Red : BeachPaper.Ink, 0f);
            BeachPaper.Write(left / 60 + ":" + (left % 60).ToString("00"), new Vector2(w / 2f, 132f), 46, BeachPaper.Paper);

            if (me >= 0 && !g.Over) Carried(g, me, w, Moves(w, g.P[me].Pokes));

            if (newsT < newsFor && news != "" && !g.Over)
            {
                float s = Mathf.Clamp01(newsT * 8f), a = Mathf.Clamp01((newsFor - newsT) * 4f);
                int size = Mathf.RoundToInt(Mathf.Lerp(24f, 32f, s));
                float across = BeachPaper.Wide(news, size) + 56f;
                BeachPaper.Card(new Rect(w / 2f - across * 0.5f, 188f, across, 58f), BeachPaper.Thin(BeachPaper.Paper, a));
                BeachPaper.Write(news, new Vector2(w / 2f, 218f), size, BeachPaper.Thin(newsHue, a));
            }
            if (!g.Over) return;
            string end = g.Winner < 0 ? "A draw! The sea has lost" : me < 0 ? Make.PlayerName(g.Winner) + " takes the sea home" : g.Winner == me ? "The sea is yours!" : "Your rival took more home", rest = Mathf.RoundToInt(g.P[0].Tank) + " L  :  " + Mathf.RoundToInt(g.P[1].Tank) + " L";
            float room = Mathf.Max(BeachPaper.Wide(end, 60), 420f) + 110f;
            BeachPaper.Card(new Rect(w / 2f - room * 0.5f, 262f, room, 190f), BeachPaper.Paper, 6f);
            BeachPaper.Write(end, new Vector2(w / 2f, 326f), 60, g.Winner < 0 ? BeachPaper.Ink : Hue(g.Winner));
            BeachPaper.Write(rest, new Vector2(w / 2f, 402f), 44, BeachPaper.Ink);
        }

        /// <summary>What you have in your hands, and how much is in it.</summary>
        void Carried(Game g, int me, float w, float room)
        {
            int what = g.P[me].Holds;
            if (what < 0) return;
            var v = Shore.Vessels[what];
            float wide = Mathf.Min(620f, w * 0.40f), fit = wide / 620f;
            var card = new Rect(Mathf.Max(40f, Mathf.Min(w / 2f - wide * 0.5f, room - 24f - wide)), 968f, wide, 76f);
            BeachPaper.Card(card, BeachPaper.Paper);
            string name = g.Items[what].Holed ? v.Name + " (leaks)" : v.Name;
            BeachPaper.Write(name, new Vector2(card.x + 26f * fit, 1007f), BeachPaper.Fits(name, 262f * fit, 34), BeachPaper.Ink, -1);
            BeachPaper.Bar(new Rect(card.x + 300f * fit, 987f, 160f * fit, 38f), filled, Hue(me));
            string much = Mathf.RoundToInt(g.Items[what].Water) + " / " + Mathf.RoundToInt(v.Litres) + " L";
            BeachPaper.Write(much, new Vector2(card.xMax - 24f * fit, 1007f), BeachPaper.Fits(much, 130f * fit, 30), BeachPaper.Ink, 1);
        }

        /// <summary>At the bottom right: which key does what. Says how far to the left that goes.</summary>
        static float Moves(float w, int pokes)
        {
            const float high = 46f;
            string[] says = { Controls.Say("[Space]", "[A]") + " Use", Controls.Say("[Shift]", "[LT]") + " Sprint", Controls.Say("[E]", "[X]") + " Paddle", Controls.Say("[Q]", "[Y]") + " Puncture " + pokes };
            float x = w - 40f;
            for (int i = says.Length - 1; i >= 0; i--)
            {
                float wide = BeachPaper.KeysWide(says[i], 22) + 30f;
                x -= wide;
                BeachPaper.Card(new Rect(x, 998f, wide, high), BeachPaper.Paper, 3f);
                BeachPaper.Keys(says[i], new Vector2(x + wide * 0.5f, 998f + high * 0.5f), 22, i == 3 && pokes == 0 ? BeachPaper.Thin(BeachPaper.Ink, 0.4f) : BeachPaper.Ink);
                x -= 14f;
            }
            return x + 14f;
        }

        void Tag(string say, Vector2 spot, int size = 26)
        {
            float wide = BeachPaper.KeysWide(say, size) + 36f, high = size * 2.1f;
            spot.x = Mathf.Clamp(spot.x, wide * 0.5f + 10f, UI.W - wide * 0.5f - 10f);
            BeachPaper.Card(new Rect(spot.x - wide * 0.5f, spot.y - high, wide, high), BeachPaper.Paper, 3.5f);
            BeachPaper.Keys(say, new Vector2(spot.x, spot.y - high * 0.5f), size, BeachPaper.Ink);
        }

        /// <summary>What the hands would do now, and what is over people's heads.</summary>
        void Heads(Game g, BeachView view, int me, bool open)
        {
            if (g.Over) return;
            for (int p = 0; p < 2; p++)
            {
                var u = g.P[p];
                var top = view.Eye.Spot(view.Head(p));
                if (u.Fills || u.Pours)
                {
                    // How full it is
                    BeachPaper.Card(new Rect(top.x - 46f, top.y - 16f, 92f, 14f), BeachPaper.Trough, 3f);
                    UI.Fill(new Rect(top.x - 46f, top.y - 16f, 92f * g.Fullness(p), 14f), Hue(p));
                }
                if (u.Seen > 0.05f && u.Fills) BeachPaper.Write("!", top + new Vector2(0f, -56f), Mathf.RoundToInt(40f + 44f * u.Seen), BeachPaper.Red, 0, 4f);
            }
            if (me < 0 || !open) return;
            var self = g.P[me];
            var head = view.Eye.Spot(view.Head(me));
            if (g.Time < 7f)
            {
                BeachPaper.Write("you", head + new Vector2(0f, self.Fills || self.Pours ? -36f : -10f), 30, BeachPaper.Paper, 0, 3.5f);
                var tank = view.Eye.Spot(new Vector3(Shore.Tanks[me].x, 2.0f + 0.08f * Mathf.Abs(Mathf.Sin(now * 4f)), Shore.Tanks[me].y));
                BeachPaper.Write("your tank", tank, 30, BeachPaper.Paper, 0, 3.5f);
            }
            if (self.Act != Act.Free) return;
            string use = Controls.Say("[Space]", "[A]"), hit = Controls.Say("[E]", "[X]"), poke = Controls.Say("[Q]", "[Y]");
            int hole = g.Target(me);
            int near = g.Nearest(me);
            var foe = g.P[1 - me];
            if (g.CanHit(me) && foe.Act == Act.Free && foe.Safe <= 0f && (foe.Pos - self.Pos).magnitude < Rules.SwingReach) { Tag(hit + " Whack!" + (hole >= 0 && hole == foe.Holds ? " " + poke + " Puncture" : ""), view.Eye.Spot(view.Head(1 - me)) + new Vector2(0f, -26f)); return; }
            if (g.CanPour(me)) { if (!self.Pours) Tag("Hold " + use + " Pour", head); return; }
            if (g.CanFill(me)) { if (!self.Fills) Tag("Hold " + use + " Fill", head); return; }
            if (g.CanWake(me)) { Tag(use + " Wake him!", head); return; }
            if (hole >= 0 && hole == foe.Holds) { Tag(poke + " Puncture", view.Eye.Spot(view.Head(1 - me)) + new Vector2(0f, -26f)); return; }
            if (near < 0 || Shore.Wet(self.Pos)) return;
            var it = g.Items[near];
            var v = Shore.Vessels[near];
            Tag(use + " " + v.Name + " " + Mathf.RoundToInt(v.Litres) + " L" + (it.Holed ? " (leaks)" : hole == near ? " " + poke + " Puncture" : ""), view.Eye.Spot(new Vector3(it.Pos.x, near == (int)Kind.Tub || near == (int)Kind.Barrow ? 1.15f : 0.85f, it.Pos.y)));
        }

        void Words(Game g, BeachView view)
        {
            foreach (var word in view.Words)
            {
                float a = Mathf.Clamp01((word.Lasts - word.T) * 5f), grown = word.T < 0.12f ? Mathf.Lerp(0.4f, 1.15f, word.T / 0.12f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((word.T - 0.12f) * 10f));
                var at = view.Eye.Spot(word.At) + new Vector2(0f, -36f * word.T);
                var c = word.Hue == 1 ? BeachPaper.Red : word.Hue == 3 ? BeachPaper.Blue : word.Hue == 2 ? BeachPaper.Pick : BeachPaper.Paper;
                Poster(word.Text, at, Mathf.RoundToInt(36f * word.Size * grown), BeachPaper.Thin(c, a), word.Hue == 1 || word.Hue == 3);
            }
            // Asleep
            if (g.Over || !g.Dozes) return;
            var bird = view.Eye.Spot(view.Bird);
            for (int k = 0; k < 3; k++) { float u = Mathf.Repeat(now * 0.45f + k / 3f, 1f); BeachPaper.Write("z", bird + new Vector2(24f + u * 50f, 20f - u * 54f), Mathf.RoundToInt(24f + 20f * u), BeachPaper.Thin(BeachPaper.Paper, Mathf.Clamp01((1f - u) * 4f)), 0, 3f); }
        }

        /// <summary>Dark colours go on a card, light ones get a dark line round them.</summary>
        static void Poster(string text, Vector2 at, int size, Color c, bool dark)
        {
            if (dark)
            {
                float wide = BeachPaper.Wide(text, size) + size * 0.9f;
                BeachPaper.Card(new Rect(at.x - wide * 0.5f, at.y - size * 0.8f, wide, size * 1.6f), BeachPaper.Thin(BeachPaper.Paper, c.a));
                BeachPaper.Write(text, at, size, c);
            }
            else BeachPaper.Write(text, at, size, c, 0, 4f);
        }
    }
}
