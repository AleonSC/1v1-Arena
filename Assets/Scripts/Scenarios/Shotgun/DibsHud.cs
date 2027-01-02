using Dibs.Sim;
using UnityEngine;

namespace Dibs
{
    /// <summary>A film's black bars, and on them: when Mom has checked out, or how far it still is; what is in the bag; and what Mom has to say about all this.</summary>
    public sealed class DibsHud
    {
        /// <summary>How high the bars are, and where the bag is.</summary>
        const float Top = 100f, Bottom = 84f, Slot = 116f, Gap = 14f, Right = 48f;

        string line = ""; float lineT, lineFor;
        float now, paid = 9f, bars;
        readonly float[] pop = new float[Rules.Slots], gone = new float[Rules.Slots];
        readonly int[] had = { -1, -1, -1, -1 }, went = { -1, -1, -1, -1 };
        bool started;
        int scolded;

        public void Reset(Game g)
        {
            for (int k = 0; k < Rules.Slots; k++) { pop[k] = gone[k] = 0f; had[k] = went[k] = -1; }
            line = ""; lineT = 9f; lineFor = 0f; paid = g.Since > 0f ? 9f : -1f; started = false; scolded = 0;
        }

        void Mom(string says, float lasts = 3.4f) { line = says; lineT = 0f; lineFor = lasts; }

        /// <summary>me: who sits here, or -1.</summary>
        public void Happen(Game g, Sim.Event e, int me)
        {
            switch (e.Kind)
            {
                case Ev.Hurry: Mom("Last things are on the belt!"); break;
                case Ev.Paid: paid = 0f; Mom("Whoever's last sits in the back with the dog.", 4f); break;
                case Ev.Shove: if (!g.Open) Mom(scolded++ % 2 == 0 ? "No shoving in the store!" : "I saw that!", 2.4f); break;
                case Ev.Falls: Mom("Is that a car?", 2.2f); break;
                case Ev.Hurt:
                    if (e.N == (int)Hit.Car) Mom("Look both ways!", 2.4f);
                    if (e.N == (int)Hit.Bolt) Mom("Zip up your jacket!", 2.4f);
                    if (e.N == (int)Hit.Melon) Mom("I paid for that!", 2.4f);
                    if (e.N == (int)Hit.Carts) Mom("Mind the carts!", 2.4f);
                    break;
                case Ev.Splat: if (e.N == (int)Good.Bread) Mom("Don't feed the geese!", 2.4f); break;
                case Ev.Home: Mom("Seat belts, please.", 5f); break;
            }
        }

        static Color Hue(int p) => p == 0 ? DibsPaper.Red : DibsPaper.Blue;
        static string Player(int p, int me) => me < 0 ? Make.PlayerName(p) : p == me ? "You" : "Rival";
        static Color Thin(Color c, float a) => DibsPaper.Thin(c, a);

        public void Tick(Game g, int me, float dt)
        {
            now += dt; lineT += dt;
            if (paid >= 0f) paid += dt;
            if (!started && g.Tick > 0 && !g.Open) { started = true; if (g.Time < 2f) Mom("I'm paying. Grab what you need!"); }
            if (me < 0) return;
            for (int k = 0; k < Rules.Slots; k++)
            {
                int has = g.P[me].Bag[k];
                if (has != had[k]) { if (has >= 0) pop[k] = 1f; else { went[k] = had[k]; gone[k] = 1f; } had[k] = has; }
                pop[k] = Mathf.MoveTowards(pop[k], 0f, dt * 4f); gone[k] = Mathf.MoveTowards(gone[k], 0f, dt * 3f);
            }
        }

        public void Draw(Game g, DibsView view, int me, bool open)
        {
            float w = UI.W;
            if (!g.Over) Heads(g, view, me, open);
            Words(view);

            UI.Fill(new Rect(0f, 0f, w, Top), DibsPaper.Ink);
            UI.Fill(new Rect(0f, 1080f - Bottom, w, Bottom), DibsPaper.Ink);
            if (!g.Over) { if (g.Open) Track(g, view, me, w); else Till(g, w); }
            float left = me >= 0 && !g.Over ? Bag(g, me, w) : w - Right;
            Says(w, left);
            if (g.Open && paid >= 0f && paid < 1.3f && !g.Over)
            {
                float k = Mathf.Clamp01(paid * 9f), a = Mathf.Clamp01((1.3f - paid) * 4f);
                DibsPaper.Write("RUN!", new Vector2(w * 0.5f, 430f), Mathf.RoundToInt(Mathf.Lerp(330f, 210f, k)), Thin(DibsPaper.Yellow, a), 0, 7f);
            }
            if (g.Over) End(g, view, me, w);
        }

        // ---------------------------------------------------------------- the two parts

        /// <summary>Until Mom has paid.</summary>
        void Till(Game g, float w)
        {
            bool hurry = g.Shopping <= Rules.HurryLeft;
            float beat = hurry ? Mathf.Max(0f, Mathf.Cos(g.Shopping * Mathf.PI * 2f)) : 0f, wide = 400f + 16f * beat, y = Top + 12f;
            UI.Fill(new Rect(w * 0.5f - wide * 0.5f, y, wide, 118f), hurry ? DibsPaper.Red : Thin(DibsPaper.Ink, 0.86f));
            DibsPaper.Write("MOM'S CHECKED OUT IN", new Vector2(w * 0.5f, y + 27f), 27, hurry ? DibsPaper.Ink : DibsPaper.Yellow);
            int s = Mathf.CeilToInt(g.Shopping);
            DibsPaper.Write("0:" + s.ToString("00"), new Vector2(w * 0.5f, y + 78f), Mathf.RoundToInt(60f + 8f * beat), hurry ? DibsPaper.Ink : DibsPaper.Paper);
        }

        /// <summary>How far both have come.</summary>
        void Track(Game g, DibsView view, int me, float w)
        {
            const float half = 330f, y = Top + 38f;
            float mid = w * 0.5f;
            UI.Fill(new Rect(mid - half - 24f, y - 26f, half * 2f + 48f, 52f), Thin(DibsPaper.Ink, 0.72f));
            UI.Fill(new Rect(mid - half, y - 3f, half * 2f - 118f, 6f), Thin(DibsPaper.Paper, 0.35f));
            DibsPaper.Write("SHOTGUN", new Vector2(mid + half, y), 28, DibsPaper.Yellow, 1);
            for (int k = 0; k < 2; k++)
            {
                int p = me == 0 ? 1 - k : k; // yours on top
                float part = Mathf.Clamp01(1f - ((view.Where(p) - Place.Seat).magnitude - Rules.SeatNear * 0.5f) / (Place.Seat.y + 3f));
                var at = new Vector2(Mathf.Lerp(mid - half, mid + half - 130f, part), y);
                UI.Circle(at, p == me ? 16f : 13f, DibsPaper.Ink); UI.Circle(at, p == me ? 13f : 10f, Hue(p));
            }
            int left = Mathf.CeilToInt(g.Left);
            if (left <= 15) DibsPaper.Write("0:" + left.ToString("00"), new Vector2(mid, y + 54f), 36, left <= 5 ? DibsPaper.Red : DibsPaper.Paper, 0, 3f);
        }

        // ---------------------------------------------------------------- the bag

        static string Key(int k) => k == 0 ? Controls.Say("[1]", "[LB]") : k == 1 ? Controls.Say("[2]", "[Y]") : k == 2 ? Controls.Say("[3]", "[B]") : Controls.Say("[4]", "[RB]");
        static float Fast(Runner r, Good what) => what == Good.Drink ? r.Fast / Rules.DrinkFor : what == Good.Umbrella ? r.Shield / Rules.ShieldFor : what == Good.Balloons ? r.Float / Rules.FloatFor : 0f;

        /// <summary>At the bottom right. Says how far to the left it goes.</summary>
        float Bag(Game g, int me, float w)
        {
            float x0 = w - Right - Slot * Rules.Slots - Gap * (Rules.Slots - 1), y = 1080f - Bottom - 30f - Slot;
            for (int k = 0; k < Rules.Slots; k++)
            {
                int has = g.P[me].Bag[k];
                float big = 9f * pop[k], pad = 10f;
                var r = new Rect(x0 + k * (Slot + Gap) - big, y - big, Slot + big * 2f, Slot + big * 2f);
                var inner = new Rect(r.x + pad, r.y + pad + 4f, r.width - pad * 2f, r.height - pad * 2f);
                bool ready = has >= 0 && g.Open;
                UI.Fill(r, Thin(new Color(0.012f, 0.030f, 0.042f), has >= 0 ? 0.82f : 0.5f));
                if (has >= 0) UI.Image(inner, DibsLook.Icon(has), Color.white);
                float on = 0f;
                if (has < 0 && went[k] >= 0)
                {
                    // It was used: it goes up, and what it still does goes down
                    if (gone[k] > 0f) UI.Image(new Rect(inner.x, inner.y - 60f * (1f - gone[k]), inner.width, inner.height), DibsLook.Icon(went[k]), Thin(Color.white, gone[k]));
                    if (g.Open && (on = Fast(g.P[me], (Good)went[k])) > 0f) UI.Image(inner, DibsLook.Icon(went[k]), Thin(Color.white, 0.45f));
                }
                UI.Fill(new Rect(r.x, r.yMax, r.width * (on > 0f ? on : 1f), 4f), ready || on > 0f ? DibsPaper.Yellow : Thin(DibsPaper.Paper, has >= 0 ? 0.6f : 0.25f));
                string key = Key(k).Trim('[', ']');
                DibsPaper.Write(key, new Vector2(r.x + 11f, r.y + 21f), 27, Thin(DibsPaper.Yellow, has >= 0 ? 1f : 0.5f), -1, 2.5f);
            }
            // The other two keys, on the bar below
            float x = w - Right;
            string[] says = { Controls.Say("[Space]", "[A]") + (g.Open ? " Jump" : " Take"), Controls.Say("[E]", "[X]") + " Shove" };
            for (int i = 1; i >= 0; i--) { float wide = DibsPaper.KeysWide(says[i], 24); DibsPaper.Keys(says[i], new Vector2(x - wide * 0.5f, 1080f - Bottom * 0.5f), 24, DibsPaper.Paper); x -= wide + 34f; }
            return x + 34f;
        }

        /// <summary>What Mom says, on the lower bar, like a film's subtitles.</summary>
        void Says(float w, float until)
        {
            if (lineT >= lineFor || line == "") return;
            float a = Mathf.Clamp01(lineT * 7f) * Mathf.Clamp01((lineFor - lineT) * 4f);
            string text = "Mom: " + line;
            DibsPaper.Spoken = true;
            float room = until - 60f;
            int size = DibsPaper.Fits(text, room - 40f, 34);
            float wide = DibsPaper.Wide(text, size);
            // In the middle, if there is room for that
            DibsPaper.Write(text, new Vector2(Mathf.Min(w * 0.5f, until - 40f - wide * 0.5f), 1080f - Bottom * 0.5f), size, Thin(DibsPaper.Paper, a));
            DibsPaper.Spoken = false;
        }

        // ---------------------------------------------------------------- in the picture

        void Tag(string say, string more, Vector2 at)
        {
            float wide = Mathf.Max(DibsPaper.KeysWide(say, 27), more == null ? 0f : DibsPaper.Wide(more, 22)) + 34f, high = more == null ? 54f : 86f;
            at.x = Mathf.Clamp(at.x, wide * 0.5f + 12f, UI.W - wide * 0.5f - 12f); at.y = Mathf.Max(at.y, Top + high + 8f);
            UI.Fill(new Rect(at.x - wide * 0.5f, at.y - high, wide, high), Thin(DibsPaper.Ink, 0.88f));
            DibsPaper.Keys(say, new Vector2(at.x, at.y - high + 28f), 27, DibsPaper.Paper);
            if (more != null) DibsPaper.Write(more, new Vector2(at.x, at.y - 21f), 22, DibsPaper.Yellow);
        }

        void Heads(Game g, DibsView view, int me, bool open)
        {
            bool seen;
            var seat = view.Eye.Spot(new Vector3(0.45f, 1.15f, Place.Goal - 0.7f), out bool there);
            if (g.Open && there && view.Eye.Swoop >= 1f)
            {
                // The front seat, wherever it is, in a finder's corners
                float far = me >= 0 ? g.Away(me) : Mathf.Min(g.Away(0), g.Away(1)), half = Mathf.Clamp(1500f / Mathf.Max(far + 6f, 8f), 24f, 120f), arm = half * 0.45f, thick = 4f;
                seat.x = Mathf.Clamp(seat.x, half + 20f, UI.W - half - 20f); seat.y = Mathf.Clamp(seat.y, Top + 130f, 1080f - Bottom - half);
                for (int k = 0; k < 4; k++)
                {
                    float x = k % 2 == 0 ? -1f : 1f, y = k < 2 ? -1f : 1f;
                    UI.Fill(new Rect(seat.x + x * half - (x > 0f ? arm : 0f), seat.y + y * half - (y > 0f ? thick : 0f), arm, thick), DibsPaper.Yellow);
                    UI.Fill(new Rect(seat.x + x * half - (x > 0f ? thick : 0f), seat.y + y * half - (y > 0f ? arm : 0f), thick, arm), DibsPaper.Yellow);
                }
                bool shut = me >= 0 && g.P[me].Locked > 0f;
                if (far > 5f || shut) DibsPaper.Write(shut ? "LOCKED " + Mathf.CeilToInt(g.P[me].Locked) : Mathf.CeilToInt(far) + " m", new Vector2(seat.x, seat.y - half - 24f), shut ? 44 : 32, shut ? DibsPaper.Red : DibsPaper.Yellow, 0, 3f);
                for (int p = 0; p < 2; p++) if (g.P[p].Seat > 0f) { DibsPaper.Bar(new Rect(seat.x - half, seat.y + half + 12f + 22f * p, half * 2f, 14f), g.P[p].Seat, Hue(p)); }
            }
            for (int p = 0; p < 2; p++)
            {
                var top = view.Eye.Spot(view.Head(p), out seen);
                if (!seen) continue;
                var it = g.P[p];
                if (p == me ? g.Time < 5f && open : g.Open || g.Time < 5f) DibsPaper.Write(Player(p, me), top + new Vector2(0f, -16f), 26, Hue(p), 0, 3f);
                if (it.Aerial > 0f) DibsPaper.Write("!", top + new Vector2(0f, -66f), Mathf.RoundToInt(58f + 14f * Mathf.Sin(now * 30f)), DibsPaper.Yellow, 0, 4f);
            }
            if (me < 0 || !open || g.Open || g.P[me].Act != Act.Free) return;
            int near = g.Nearest(me);
            if (near < 0) return;
            int kind = (int)g.Items[near].Kind;
            bool full = g.P[me].Free < 0;
            var spot = view.Eye.Spot(view.Shown(g, near), out seen);
            if (full) Tag("Bag full", "Put one back: " + (Controls.OnPad ? "LB Y B RB" : "1 to 4"), spot + new Vector2(0f, -14f));
            else Tag(Controls.Say("[Space]", "[A]") + " " + Goods.Names[kind], Goods.Does[kind], spot + new Vector2(0f, -14f));
        }

        void Words(DibsView view)
        {
            foreach (var word in view.Words)
            {
                var at = view.Eye.Spot(word.At, out bool seen);
                if (!seen) continue;
                float a = Mathf.Clamp01((word.Lasts - word.T) * 5f), grown = word.T < 0.1f ? Mathf.Lerp(0.4f, 1.2f, word.T / 0.1f) : Mathf.Lerp(1.2f, 1f, Mathf.Clamp01((word.T - 0.1f) * 9f));
                DibsPaper.Write(word.Text, at + new Vector2(0f, -40f * word.T), Mathf.RoundToInt(56f * word.Size * grown), Thin(word.Hue == 1 ? DibsPaper.Yellow : word.Hue == 2 ? DibsPaper.Red : DibsPaper.Paper, a), 0, 4f, -4f);
            }
        }

        /// <summary>Who sits where.</summary>
        void End(Game g, DibsView view, int me, float w)
        {
            string big = g.Winner < 0 ? "NOBODY" : me < 0 ? Make.PlayerName(g.Winner).ToUpperInvariant() + " GOT SHOTGUN" : g.Winner == me ? "SHOTGUN!" : "BACK SEAT", small = g.Winner < 0 ? "Mom drives alone" : me < 0 ? Make.PlayerName(1 - g.Winner) + " sits with the dog" : g.Winner == me ? "Your rival sits with the dog" : "You sit with the dog";
            float k = Mathf.Clamp01(1f - view.Eye.End * 1.4f), shift = 500f * k * k;
            int size = DibsPaper.Fits(big, w * 0.55f, 170);
            DibsPaper.Write(big, new Vector2(70f - shift, 1080f - Bottom - 170f), size, g.Winner < 0 || me >= 0 && g.Winner != me ? DibsPaper.Paper : Hue(g.Winner), -1, 6f);
            DibsPaper.Write(small, new Vector2(76f - shift, 1080f - Bottom - 52f), 44, DibsPaper.Paper, -1, 3.5f);
        }
    }
}
