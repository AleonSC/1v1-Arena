using Rc.Sim;
using UnityEngine;

namespace Rc
{
    /// <summary>The three cards on the workbench, then who is first and in which lap, whose car is whose, the lights, and how it ended.</summary>
    public sealed class RcHud
    {
        static readonly string[] stats = { "Speed", "Grip", "Weight" };
        static readonly Color empty = new Color(0.886f, 0.863f, 0.804f);
        readonly RcPaper paper;
        readonly float[] pop = new float[2];
        float wait, first, light = 9f, news = 9f;
        int lit, leads = -1;
        string said = "";

        public RcHud(Place where) { paper = RcPaper.Of(where); }

        public void Reset(Game g) { pop[0] = pop[1] = 0f; light = news = 9f; leads = -1; }

        static string Player(int p, int me) => me < 0 ? Make.PlayerName(p) : p == me ? "You" : "Rival";

        /// <summary>Seconds until the arena lets them begin.</summary>
        public float Wait { set => wait = value; }

        /// <summary>me: who sits here, or -1.</summary>
        public void Happen(Game g, Sim.Event e, int me)
        {
            switch (e.Kind)
            {
                case Ev.Light: lit = e.N; light = 0f; break;
                case Ev.Look: case Ev.Ready: pop[e.Who] = 1f; break;
                case Ev.Lap:
                    pop[e.Who] = 1f;
                    if (e.N == Rules.Laps - 1 && !g.Over && (e.Who == me || me < 0)) { said = me < 0 ? Make.PlayerName(e.Who) + ": last lap!" : "Last lap!"; news = 0f; }
                    break;
            }
        }

        public void Tick(Game g, int me, float dt)
        {
            light += dt; news += dt; first = Mathf.MoveTowards(first, 0f, dt * 3f);
            for (int p = 0; p < 2; p++) pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * 3.5f);
            if (g.Phase != Phase.Race || g.First < 0 || g.First == leads) return;
            if (leads >= 0) first = 1f;
            leads = g.First;
        }

        public void Draw(Game g, RcView view, int me, bool open)
        {
            if (view.There < 0.5f) return;
            if (!view.Racing) { Bench(g, view, me, open); return; }
            if (g.Phase == Phase.Pick) return;
            Tags(g, view, me);
            Words(view);
            Board(g, me);
            if (me >= 0 && !g.Over) Moves(view);
            if (light < 1f && !g.Over) Lights();
            if (news < 1.8f && !g.Over) paper.Write(said, new Vector2(UI.W * 0.5f, 250f), Mathf.RoundToInt(Mathf.Lerp(40f, 58f, Mathf.Clamp01(news * 6f))), RcPaper.Thin(RcPaper.Gold, Mathf.Clamp01((1.8f - news) * 4f)), 0, 4f);
            if (g.Over) End(g, me);
        }

        // ---------------------------------------------------------------- the workbench

        void Bench(Game g, RcView view, int me, bool open)
        {
            var toy = RcPaper.Toy;
            float w = UI.W, between = view.Eye.Spot(view.Shelf(1, false)).x - view.Eye.Spot(view.Shelf(0, false)).x, wide = Mathf.Min(470f, between - 36f), k = wide / 470f;
            toy.Write("Pick your car", new Vector2(w / 2f, 150f), 74, Color.white, 0, 4f);
            for (int i = 0; i < 3; i++)
            {
                var kit = Rules.Kits[i];
                bool a = (int)g.Cars[0].Model == i, b = (int)g.Cars[1].Model == i;
                int mine = Mathf.Max(0, me), who = (mine == 0 ? a : b) ? mine : a ? 0 : b ? 1 : -1;
                float x = view.Eye.Spot(view.Shelf(i, false)).x, top = 742f, high = 258f, grow = who >= 0 ? 4f * pop[who] : 0f;
                var card = new Rect(x - wide * 0.5f - grow, top - grow, wide + grow * 2f, high + grow * 2f);
                if (who >= 0) toy.Sheet(new Rect(card.x - 7f, card.y - 7f, card.width + 14f, card.height + 14f), RcPaper.Sign[who]);
                toy.Board(card);
                toy.Write(kit.Name, new Vector2(x, top + 44f), toy.Fits(kit.Name, wide - 40f, 45), toy.Ink);
                toy.Write(kit.Says, new Vector2(x, top + 89f), toy.Fits(kit.Says, wide - 36f, 25), toy.Quiet);
                for (int s = 0; s < 3; s++)
                {
                    float y = top + 134f + s * 40f; int n = s == 0 ? kit.Speed : s == 1 ? kit.Grip : kit.Weight;
                    toy.Write(stats[s], new Vector2(x - 192f * k, y), Mathf.RoundToInt(26f * Mathf.Min(1f, k + 0.1f)), toy.Ink, -1);
                    for (int j = 0; j < 5; j++) UI.Panel(new Rect(x + (-62f + 52f * j) * k, y - 11f, 44f * k, 22f), j < n ? who >= 0 ? RcPaper.Sign[who] : new Color(0.90f, 0.66f, 0.11f) : empty, true);
                }
            }
            for (int p = 0; p < 2; p++)
            {
                var c = g.Cars[p];
                bool same = g.Cars[0].Model == g.Cars[1].Model;
                var spot = view.Eye.Spot(view.Shelf((int)c.Model, true)) + new Vector2(same ? (p == 0 ? -1f : 1f) * Mathf.Min(120f, between * 0.24f) : 0f, 0f);
                Sign(toy, spot, Player(p, me) + (c.Ready ? " - ready" : ""), p, 26 + Mathf.RoundToInt(4f * pop[p]));
            }
            if (!open) { if (wait > 0f) toy.Write(Mathf.CeilToInt(wait).ToString(), new Vector2(w / 2f, 214f), 46, RcPaper.Gold, 0, 3f); return; }
            if (me < 0) return;
            if (g.Cars[me].Ready) { toy.Write(g.Cars[1 - me].Ready ? "Off we go!" : "Waiting for your rival", new Vector2(w / 2f, 1044f), 30, Color.white, 0, 3f); return; }
            string choose = Controls.Say("[A] [D]", "[Left stick]") + " Choose", ready = Controls.Say("[Space]", "[A]") + " Ready", left = Mathf.CeilToInt(Rules.PickFor - g.Age).ToString();
            float one = toy.KeysWide(choose, 28), two = toy.KeysWide(ready, 28), from = w / 2f - (one + two + 50f) * 0.5f;
            toy.Keys(choose, new Vector2(from, 1044f), 28, Color.white, 3f);
            toy.Keys(ready, new Vector2(from + one + 50f, 1044f), 28, Color.white, 3f);
            if (Rules.PickFor - g.Age < 10f) toy.Write(left, new Vector2(w / 2f, 214f), 46, RcPaper.Gold, 0, 3f);
        }

        /// <summary>A sign with a point at the bottom, that's in a player's colour.</summary>
        static void Sign(RcPaper with, Vector2 tip, string text, int who, int points)
        {
            float wide = with.Wide(text, points) + 30f, high = points * 1.62f;
            UI.Fang(new Rect(tip.x - 11f, tip.y - 17f, 22f, 17f), RcPaper.Sign[who]);
            with.Sheet(new Rect(tip.x - wide * 0.5f, tip.y - 16f - high, wide, high), RcPaper.Sign[who]);
            with.Write(text, new Vector2(tip.x, tip.y - 16f - high * 0.5f), points, Color.white);
        }

        // ---------------------------------------------------------------- the race

        void Tags(Game g, RcView view, int me)
        {
            for (int k = 0; k < 2; k++)
            {
                int p = me == 0 ? 1 - k : k; // yours on top
                if (g.Cars[p].Act == Act.Fetched && g.Cars[p].T < 0.35f) continue;
                Sign(paper, view.Eye.Spot(view.Head(p)), Player(p, me), p, 22);
            }
        }

        void Words(RcView view)
        {
            foreach (var word in view.Words)
            {
                float a = Mathf.Clamp01((word.Lasts - word.T) * 5f), grown = word.T < 0.1f ? Mathf.Lerp(0.5f, 1.15f, word.T / 0.1f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((word.T - 0.1f) * 8f));
                var at = view.Eye.Spot(word.At) + new Vector2(0f, -26f - 40f * word.T);
                paper.Write(word.Text, at, Mathf.RoundToInt(32f * word.Size * grown), RcPaper.Thin(word.Who == 2 ? Color.white : RcPaper.Gold, a), 0, 3.5f);
            }
        }

        void Board(Game g, int me)
        {
            // The arena's own board is in the middle
            float w = UI.W, wide = Mathf.Min(380f, w / 2f - 310f - 44f - 20f), k = Mathf.Min(1f, wide / 340f);
            for (int side = 0; side < 2; side++)
            {
                int p = me == 1 ? 1 - side : side;
                float big = 4f * pop[p];
                var card = new Rect((side == 0 ? 44f : w - 44f - wide) - big, 36f - big, wide + big * 2f, 82f + big * 2f);
                paper.Board(card);
                UI.Fill(paper.Bare ? new Rect(card.x, card.yMax - 5f, card.width, 5f) : new Rect(card.x + (side == 0 ? 0f : card.width - 10f), card.y + 16f, 10f, card.height - 32f), paper.Bare ? paper.Hue[p] : RcPaper.Sign[p]);
                bool ranks = g.Phase == Phase.Race && g.First >= 0;
                paper.Write(Player(p, me), new Vector2(card.x + 28f, card.center.y), Mathf.RoundToInt(36f * k), paper.Hue[p], -1);
                if (ranks) paper.Write(g.First == p ? "1st" : "2nd", new Vector2(card.x + card.width * 0.47f, card.center.y), Mathf.RoundToInt(32f * k * (1f + 0.35f * first)), g.First == p && paper.Bare ? RcPaper.Gold : g.First == p ? paper.Ink : paper.Quiet);
                paper.Write(g.Cars[p].Laps >= Rules.Laps ? "Finished" : "Lap " + g.LapOf(p) + "/" + Rules.Laps, new Vector2(card.xMax - 28f, card.center.y), Mathf.RoundToInt(32f * k), paper.Ink, 1);
            }
            if (g.Phase != Phase.Race) return;
            // Only once it matters
            if (g.Left < 30f) paper.Write("0:" + Mathf.CeilToInt(g.Left).ToString("00"), new Vector2(w / 2f, 128f), 40, g.Left < 10f ? new Color(1f, 0.45f, 0.35f) : Color.white, 0, 3f);
        }

        /// <summary>At the bottom right, beside the remote: which key does what.</summary>
        void Moves(RcView view)
        {
            string[] says = { Controls.Say("[Space]", "[B]") + " Drift", Controls.Say("[Shift]", "[A]") + " Boost" };
            float x = view.HandsLeft - 30f, wide = 0f;
            foreach (string s in says) wide = Mathf.Max(wide, paper.KeysWide(s, 24));
            for (int i = 0; i < says.Length; i++) paper.Keys(says[i], new Vector2(x - wide, 992f + 46f * i), 24, Color.white, 3f);
        }

        void Lights()
        {
            float a = Mathf.Clamp01((1f - light) * 3f), s = Mathf.Lerp(1.5f, 1f, Mathf.Clamp01(light * 7f));
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector2(UI.W * 0.5f + (i - 1) * 104f, 400f);
                UI.Circle(at, 47f, new Color(0.07f, 0.08f, 0.11f, 0.9f * a));
                bool on = lit == 0 || i < 4 - lit;
                UI.Circle(at, 38f, on ? RcPaper.Thin(lit == 0 ? new Color(0.30f, 0.90f, 0.36f) : new Color(1f, 0.26f, 0.20f), a) : new Color(0.20f, 0.21f, 0.25f, a));
            }
            paper.Write(lit == 0 ? "GO!" : lit.ToString(), new Vector2(UI.W * 0.5f, 520f), Mathf.RoundToInt(100f * s), RcPaper.Thin(lit == 0 ? RcPaper.Gold : Color.white, a), 0, 5f);
        }

        void End(Game g, int me)
        {
            float a = Mathf.Clamp01(g.Age * 4f), w = UI.W;
            string end = g.Winner < 0 ? "Dead heat!" : me < 0 ? Make.PlayerName(g.Winner) + " wins the race!" : g.Winner == me ? "You win the race!" : "Your rival wins the race";
            float behind = Mathf.Abs(g.Cars[0].Far - g.Cars[1].Far);
            string by = g.Winner < 0 ? "Not a hair between them" : behind < g.Track.Long ? "by " + Mathf.Max(1, Mathf.RoundToInt(behind)) + (Mathf.RoundToInt(behind) <= 1 ? " car length" : " car lengths") : "by more than a lap";
            float room = Mathf.Max(paper.Wide(end, 62), 420f) + 110f;
            var r = new Rect(w / 2f - room * 0.5f, 400f + 40f * (1f - a), room, 180f);
            if (paper.Bare) UI.Fill(r, new Color(0.09f, 0.10f, 0.12f, 0.7f * a)); else paper.Sheet(r, RcPaper.Thin(paper.Card, a));
            paper.Write(end, new Vector2(w / 2f, r.y + 66f), 62, RcPaper.Thin(g.Winner < 0 ? paper.Ink : paper.Hue[g.Winner], a));
            paper.Write(by, new Vector2(w / 2f, r.y + 134f), 32, RcPaper.Thin(paper.Ink, a));
        }
    }
}
