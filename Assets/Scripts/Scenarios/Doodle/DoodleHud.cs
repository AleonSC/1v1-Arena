using Doodle.Sim;
using UnityEngine;

namespace Doodle
{
    /// <summary>What's written on the desk: who runs and who draws, how far they got, what's left of eraser and pencil, and a word where something happens.</summary>
    public sealed class DoodleHud
    {
        static readonly Color White = new Color(0.99f, 0.99f, 0.97f), Dark = new Color(0.05f, 0.22f, 0.24f), Pink = new Color(0.96f, 0.55f, 0.64f), Yellow = new Color(1f, 0.80f, 0.20f);
        static readonly Color[] Pens = { new Color(0.84f, 0.16f, 0.22f), new Color(0.14f, 0.33f, 0.84f) };

        static string Number(float v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        float held;

        public void Advance(Game g, float dt) => held = g.Held && !g.Rubbing && g.Rubber > 10f ? held + dt : Mathf.Max(0f, held - dt * 3f);

        public void Draw(Game g, DoodleView view, bool[] own, bool open)
        {
            float w = UI.W, wide = Mathf.Min(560f, w / 2f - 40f);
            for (int p = 0; p < 2; p++) Panel(g, p, new Rect(p == 0 ? 28f : w - 28f - wide, 978f, wide, 84f), own);

            foreach (var word in view.Art.Words)
            {
                var at = view.ToHud(word.At);
                UI.Hand(new Rect(at.x - 300f, at.y - 40f, 600f, 80f), word.Text, 54, UI.Alpha(Pens[word.Who], Mathf.Clamp01(word.Life * 3f)), White, TextAnchor.MiddleCenter, 5f);
            }

            var runner = view.ToHud(view.Art.Runner(g));
            if (g.Now == Stage.Run && open)
            {
                if (own[g.Runner] && held > 0.25f)
                    UI.Hand(new Rect(runner.x - 300f, runner.y - 130f, 600f, 60f), "Hold " + Key(g.Runner) + " to rub it out", 38, UI.Alpha(Pens[g.Runner], Mathf.Clamp01(held * 4f - 1f)), White);
                float early = Mathf.Clamp01(5f - (Rules.Turn - g.Left));
                if (g.Page == 0 && early > 0f)
                {
                    var exit = view.ToHud(g.Sheet.Exit);
                    UI.Hand(new Rect(exit.x - 330f, exit.y + (g.Sheet.Exit.y > 320f ? -118f : 62f), 360f, 60f), "Run here!", 46, UI.Alpha(Pens[g.Runner], early), White);
                    if (own[g.Drawer])
                    {
                        var tip = view.ToHud(view.Art.Tip(g));
                        UI.Hand(new Rect(tip.x - 300f, tip.y + 14f, 600f, 60f), "Hold " + (Controls.OnPad(g.Drawer) ? "A" : Controls.Say("Click")) + " and draw", 38, UI.Alpha(Pens[g.Drawer], early), White);
                    }
                }
            }
            if (g.Now == Stage.Swap)
            {
                var c = view.ToHud(new Vector2(500f, 300f));
                UI.Hand(new Rect(c.x - 500f, c.y - 130f, 1000f, 150f), "Swap!", 130, Pens[g.Runner], White, TextAnchor.MiddleCenter, 7f);
                UI.Hand(new Rect(c.x - 500f, c.y + 10f, 1000f, 60f), Make.PlayerName(g.Runner) + " runs, " + Make.PlayerName(g.Drawer) + " draws", 50, Pens[g.Runner], White);
                UI.Hand(new Rect(c.x - 500f, c.y + 70f, 1000f, 60f), Number(g.First) + " sheets to beat", 50, Pens[0], White);
            }
        }

        static string Key(int p) => Controls.OnPad(p) ? "A" : Controls.Say(p == 0 || Controls.SoloMachine ? "Space" : "Enter");

        static void Panel(Game g, int p, Rect r, bool[] own)
        {
            bool runs = g.Runner == p;
            UI.Panel(new Rect(r.x - 6f, r.y - 4f, r.width + 12f, r.height + 10f), new Color(0.03f, 0.20f, 0.22f, 0.55f));
            UI.Hand(new Rect(r.x + 12f, r.y, r.width - 180f, 44f), Make.PlayerName(p) + (runs ? " runs" : " draws"), 40, Color.Lerp(Make.PlayerColors[p], White, 0.35f), Dark, TextAnchor.MiddleLeft, 2f);
            // What there is to beat stays where it was
            bool scored = p == 0 || runs;
            UI.Text(new Rect(r.xMax - 170f, r.y - 2f, 158f, 60f), scored ? Number(g.ScoreOf(p)) : "-", 50, Yellow, TextAnchor.MiddleRight);
            UI.Text(new Rect(r.xMax - 170f, r.y + 52f, 158f, 26f), "sheets", 22, White, TextAnchor.MiddleRight, true, 1);

            string what = runs ? "Eraser" : g.Snapped > 0f ? "Snapped!" : "Pencil";
            UI.Hand(new Rect(r.x + 12f, r.y + 42f, 130f, 40f), what, 32, White, Dark, TextAnchor.MiddleLeft, 2f);
            UI.Bar(new Rect(r.x + 138f, r.y + 50f, r.width - 320f, 24f), runs ? g.Rubber / 100f : g.Snapped > 0f ? 1f - g.Snapped / Rules.Sharpen : g.Lead / 100f, runs ? Pink : g.Snapped > 0f ? UI.Muted : Yellow);
        }
    }
}
