using System.Collections.Generic;
using Belt.Sim;
using UnityEngine;

namespace Belt
{
    /// <summary>
    /// What is written over it: what the loudspeaker says, the tools you hold, what has just been done to you, and at the end what was
    /// in the slots. While you play it never says how you're doing.
    /// </summary>
    public sealed class BeltHud
    {
        static readonly Color Back = new Color(0.10f, 0.12f, 0.14f, 0.84f);
        static readonly string[] Names = { "", "Swap labels", "Gift wrap", "Reverse" };
        static readonly string[] Does = { "", "Two of their labels trade places", "Their next " + Rules.Wraps + " things come wrapped", "Their belt runs backward" };
        static readonly string[] Hurts = { "", "LABELS SWAPPED!", "GIFT WRAPPED!", "REVERSE!" };

        float seen;

        public void Reset() => seen = 0f;
        public void Tick(bool open, float dt) { if (open) seen += dt; }

        static string Key(int p, string first, string second, string pad) => Controls.OnPad(p) ? pad : Controls.Say(Controls.SoloMachine || p == 0 ? first : second);
        static string TakeKey(int p) => Key(p, "Click", "Enter", "RT");
        static string TurnKey(int p) => Key(p, "R click", "O", "LT");
        static string ThrowKey(int p) => Key(p, "Space", "R Shift", "A");
        static string UseKey(int p) => Key(p, "E", "U", "RB");

        public void Draw(Sorting g, BeltView view, bool open)
        {
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                GUI.BeginGroup(r); // so that nothing of one player's reaches into the other's half
                var own = new Rect(0f, 0f, r.width, r.height);
                if (g.Over) Opened(g, p, own);
                else if (open) Own(g, view, p, own);
                GUI.EndGroup();
                if (part.Value.x > 0f) UI.Fill(new Rect(r.x - 2f, 0f, 4f, UI.H), Color.black);
            }
            if (open && !g.Over) Speaker(g, view);
        }

        // ---------------------------------------------------------------- while it runs

        static void Speaker(Sorting g, BeltView view)
        {
            string says = null; Color c = BeltLook.Cream; float since = 0f, lasts = 4f;
            if (view.SinceChange < 4f)
            {
                says = Things.Word(view.Going) + " and " + Things.Word(view.Coming) + " have traded places";
                c = Back; since = view.SinceChange;
            }
            else if (view.SinceSoon < Rules.SignWarns) { says = "Attention please: " + Things.Word(view.Going) + " and " + Things.Word(view.Coming) + " are about to trade places"; c = Back; since = view.SinceSoon; lasts = Rules.SignWarns; }
            else if (g.Left < 10f) { says = "Closing in " + Mathf.CeilToInt(g.Left); c = Back; since = 1f; lasts = 9f; }
            if (says == null) return;
            float a = Mathf.Clamp01((lasts - since) * 4f) * Mathf.Clamp01(since * 8f + 0.3f), wide = UI.Measure(says, 34, true) + 70f;
            var box = new Rect(UI.W / 2f - wide / 2f, 138f, wide, 58f);
            UI.Panel(box, UI.Alpha(c, 0.94f * a));
            UI.Text(box, says, 34, UI.Alpha(BeltLook.Cream, a), TextAnchor.MiddleCenter, true, 2);
        }

        static void Cap(Rect r, string key, bool on)
        {
            UI.Panel(r, on ? BeltLook.Cream : new Color(0.6f, 0.56f, 0.5f, 0.7f), true);
            UI.Text(r, key, UI.Fits(key, r.width - 8f, 21), BeltLook.Ink, TextAnchor.MiddleCenter, true, 0);
        }

        void Own(Sorting g, BeltView view, int p, Rect r)
        {
            var s = g.S[p];

            // Something was done to you
            if (view.SinceHit[p] < 1.6f)
            {
                float t = view.SinceHit[p], a = Mathf.Clamp01((1.6f - t) * 4f), big = 1f + 0.6f * Mathf.Exp(-t * 15f);
                UI.Text(new Rect(0f, r.yMax - 262f, r.width, 90f), Hurts[view.Hit[p]], Mathf.RoundToInt(58f * big), UI.Alpha(Color.Lerp(BeltLook.Gold, Color.white, Mathf.Exp(-t * 6f)), a), TextAnchor.MiddleCenter, true, 4);
            }

            // Throwing, and the tools: along the bottom
            float y = r.yMax - 92f, x = r.center.x - 300f;
            float ready = 1f - s.Wait / Rules.ThrowEvery;
            float no = view.SinceNotYet[p] < 0.3f ? Mathf.Sin(view.SinceNotYet[p] * 70f) * 7f : 0f;
            var box = new Rect(x + (view.NotYet[p] == 0 ? no : 0f), y, 270f, 58f);
            UI.Panel(box, Back);
            if (ready < 1f) UI.Panel(new Rect(box.x, box.y, Mathf.Max(24f, box.width * ready), box.height), new Color(1f, 1f, 1f, 0.10f));
            Cap(new Rect(box.x + 10f, box.y + 11f, 92f, 36f), ThrowKey(p), ready >= 1f);
            UI.Text(new Rect(box.x + 110f, box.y, 156f, box.height), "Throw over", 23, ready >= 1f ? Color.white : new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleLeft, true, 0);

            int tool = s.Tools[0];
            float pop = view.SinceTool[p] < 0.6f ? 6f * Mathf.Sin(view.SinceTool[p] * 12f) * Mathf.Exp(-view.SinceTool[p] * 5f) : 0f;
            box = new Rect(x + 286f + (view.NotYet[p] == 1 ? no : 0f), y - pop, 314f, 58f);
            UI.Panel(box, tool != 0 ? Color.Lerp(Back, Make.PlayerColors[p], 0.45f) : Back);
            Cap(new Rect(box.x + 10f, box.y + 11f, 68f, 36f), UseKey(p), tool != 0);
            UI.Text(new Rect(box.x + 90f, box.y, 210f, box.height), tool != 0 ? Names[tool] : "No sabotage yet", 23, tool != 0 ? Color.white : new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleLeft, true, 0);
            if (s.Tools[1] != 0) UI.Text(new Rect(box.x, box.y, box.width - 16f, box.height), "+1", 23, BeltLook.Gold, TextAnchor.MiddleRight, true, 0);
            if (tool != 0 && view.SinceTool[p] < 5f) Line(new Rect(0f, y - 56f, r.width, 44f), Does[tool]);
            else Help(view, s, p, new Rect(0f, y - 56f, r.width, 44f));
        }

        static void Line(Rect r, string says)
        {
            float wide = Mathf.Min(r.width - 20f, UI.Measure(says, 25, true) + 44f);
            var box = new Rect(r.center.x - wide / 2f, r.y, wide, r.height);
            UI.Panel(box, Back);
            UI.Text(box, says, 25, Color.white, TextAnchor.MiddleCenter, true, 0);
        }

        /// <summary>What to do, until they have done it once.</summary>
        void Help(BeltView view, Side s, int p, Rect r)
        {
            if (NetSession.Watching || p == 1 && Bot.Active || seen > 70f) return;
            int used = view.Used[p];
            bool odd = false;
            foreach (var it in s.Items) if (it.State == Is.Belt && it.X > Place.Mouth && (it.Shaky || it.Wrapped)) odd = true;
            string says = (used & Stick.Take) == 0 ? "Hold " + TakeKey(p) + " to pick something up. Let go over its slot"
                        : (used & Stick.Turn) == 0 && odd ? TurnKey(p) + ": turn it over. If it wobbles, look underneath"
                        : (used & Stick.Throw) == 0 && seen > 25f ? ThrowKey(p) + ": throw your trash onto their belt"
                        : null;
            if (says != null) Line(r, says);
        }

        // ---------------------------------------------------------------- the end

        static readonly List<string> lines = new List<string>();

        static void Opened(Sorting g, int p, Rect r)
        {
            var s = g.S[p];
            int box = g.Box;
            if (box < 0) { UI.Text(new Rect(0f, 210f, r.width, 90f), "Time's up! Let's look inside", 40, BeltLook.Cream, TextAnchor.MiddleCenter, true, 3); return; }

            // The score so far
            int score = Report.Score(g, p);
            bool total = box >= Place.Outs, told = Report.Told(g);
            var c = Make.PlayerColors[p];
            float wide = Mathf.Min(r.width - 40f, 660f), high = total ? 340f : 250f;
            var card = new Rect(r.center.x - wide / 2f, r.yMax - high - 40f, wide, high);
            UI.Panel(card, Back);
            if (!total)
            {
                string word = box == Place.Trash ? "TRASH" : Things.Word(s.Words[box]);
                UI.Panel(new Rect(card.x + 16f, card.y + 16f, 300f, 56f), box == Place.Trash ? new Color(0.28f, 0.25f, 0.23f) : BeltLook.Plate(s.Words[box]), true);
                UI.Text(new Rect(card.x + 16f, card.y + 16f, 300f, 56f), word, 30, box == Place.Trash ? BeltLook.Gold : Color.white, TextAnchor.MiddleCenter, true, 2);
                int right = Report.Right(g, p, box), wrong = Report.Wrong(g, p, box);
                UI.Text(new Rect(card.x + 330f, card.y + 16f, 90f, 56f), "+" + right, 40, BeltLook.Good, TextAnchor.MiddleCenter, true, 2);
                if (wrong > 0) UI.Text(new Rect(card.x + 420f, card.y + 16f, 90f, 56f), "\u2212" + wrong, 40, BeltLook.Bad, TextAnchor.MiddleCenter, true, 2);
                UI.Text(new Rect(card.xMax - 130f, card.y + 10f, 114f, 68f), score.ToString(), 52, c, TextAnchor.MiddleRight, true, 3);

                // What was wrong, and why
                lines.Clear();
                for (int k = 0; k < Mathf.Min(wrong, Side.Shows); k++)
                {
                    int at = box * Side.Shows + k;
                    lines.Add(Things.All[s.Wrong[at]].Name + ": " + Things.Why(s.Wrong[at], box, s.Under[at]));
                }
                bool two = lines.Count > 3;
                for (int k = 0; k < lines.Count; k++)
                    UI.Text(new Rect(card.x + 24f + (two && k > 2 ? wide / 2f : 0f), card.y + 92f + k % 3 * 48f, two ? wide / 2f - 30f : wide - 48f, 44f), lines[k], two ? 20 : 27, Color.white, TextAnchor.MiddleLeft, true, 0);
                if (wrong == 0 && g.InBox > 1.5f) UI.Text(new Rect(card.x, card.y + 92f, wide, 120f), s.Good[box] > 0 ? "Not one mistake" : "Nothing in it", 32, BeltLook.Cream, TextAnchor.MiddleCenter, true, 0);
                return;
            }

            UI.Text(new Rect(card.x, card.y + 14f, wide, 50f), told ? g.Winner < 0 ? "Exactly level" : g.Winner == p ? "Employee of the month" : "See me in my office" : "Adding it all up...", 36, BeltLook.Cream, TextAnchor.MiddleCenter, true, 2);
            UI.Text(new Rect(card.x, card.y + 62f, wide, 130f), score.ToString(), 104, c, TextAnchor.MiddleCenter, true, 4);
            Row(card, 200f, "Right", "+" + s.Right, BeltLook.Good);
            Row(card, 240f, "Wrong", "\u2212" + s.Off, BeltLook.Bad);
            if (g.InBox > 0.8f) Row(card, 280f, "Your trash they fell for", "+" + s.Fooled, BeltLook.Gold);
        }

        static void Row(Rect card, float y, string what, string much, Color c)
        {
            UI.Text(new Rect(card.x + 90f, card.y + y, card.width - 180f, 40f), what, 26, Color.white, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(card.x + 90f, card.y + y, card.width - 180f, 40f), much, 28, c, TextAnchor.MiddleRight, true, 2);
        }
    }
}
