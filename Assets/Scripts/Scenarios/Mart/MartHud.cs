using Mart.Sim;
using UnityEngine;

namespace Mart
{
    /// <summary>What is written over the shop, in each player's own part of the screen: their list, what they can take, their breath, and how far the other one is.</summary>
    public sealed class MartHud
    {
        static readonly Color Paper = new Color(0.985f, 0.965f, 0.90f, 0.96f), Line = new Color(0.45f, 0.62f, 0.80f, 0.35f), Pencil = new Color(0.17f, 0.18f, 0.24f), Done = new Color(0.60f, 0.60f, 0.58f);
        static readonly Color Green = new Color(0.10f, 0.62f, 0.33f), Yellow = new Color(1f, 0.80f, 0.16f);

        readonly float[] shortFor = new float[2], spiltFor = new float[2], rush = new float[2];
        readonly int[] missing = new int[2], spilt = new int[2];
        readonly float[,] ticked = new float[2, Rules.Items];
        readonly bool[,] had = new bool[2, Rules.Items];
        float called;

        public void React(MartState s, Moment m)
        {
            int p = Mathf.Clamp(m.Who, 0, 1);
            if (m.Kind == Happening.Short) { shortFor[p] = 2.4f; missing[p] = Mathf.RoundToInt(m.Much); }
            if (m.Kind == Happening.Spill) { spilt[p] = spiltFor[p] > 1f ? spilt[p] + 1 : 1; spiltFor[p] = 1.8f; }
            if (m.Kind == Happening.LastCall) called = 3f;
        }

        public void Tick(MartState s, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                var c = s.Shoppers[p];
                shortFor[p] = Mathf.Max(0f, shortFor[p] - dt);
                spiltFor[p] = Mathf.Max(0f, spiltFor[p] - dt);
                rush[p] = c.Full ? rush[p] + dt : 0f;
                for (int i = 0; i < Rules.Items; i++)
                {
                    if (c.Has[i] != had[p, i]) { had[p, i] = c.Has[i]; ticked[p, i] = 0f; }
                    ticked[p, i] += dt;
                }
            }
            called = Mathf.Max(0f, called - dt);
        }

        public void Draw(MartState s)
        {
            float w = UI.W;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                if (part.Value.x > 0f) UI.Fill(new Rect(r.x - 2f, 0f, 4f, UI.H), Color.black);
                if (s.Outcome != 0) continue;
                List(s, p, r);
                Rival(s, p, r);
                Now(s, p, r);
            }
        }

        // ---------------------------------------------------------------- the list

        void List(MartState s, int p, Rect r)
        {
            const float wide = 272f, row = 43f, top = 142f, head = 50f;
            var c = s.Shoppers[p];
            var paper = new Rect(r.x + 18f, top, wide, head + row * Rules.Items + 12f);
            UI.Fill(new Rect(paper.x + 5f, paper.y + 6f, paper.width, paper.height), new Color(0f, 0f, 0f, 0.28f));
            UI.Fill(paper, Paper);
            UI.Fill(new Rect(paper.x, paper.y, paper.width, 8f), Make.PlayerColors[p]);
            UI.Text(new Rect(paper.x + 14f, paper.y + 12f, 160f, 34f), "SHOPPING", 23, Pencil, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(paper.xMax - 104f, paper.y + 12f, 92f, 34f), $"{c.Count}/{Rules.Items}", 25, c.Full ? Green : Pencil, TextAnchor.MiddleRight, true, 0);
            for (int i = 0; i < Rules.Items; i++)
            {
                var at = new Rect(paper.x, paper.y + head + row * i, wide, row);
                UI.Fill(new Rect(at.x, at.y, wide, 1.5f), Line);
                bool has = c.Has[i], near = c.Near == i && c.Hand != i;
                float since = ticked[p, i];
                if (near) UI.Fill(new Rect(at.x, at.y + 1.5f, wide, row - 1.5f), UI.Alpha(Make.PlayerColors[p], 0.20f + 0.18f * UI.Pulse(9f)));
                else if (has && since < 0.6f) UI.Fill(new Rect(at.x, at.y + 1.5f, wide, row - 1.5f), UI.Alpha(Green, 0.45f * (1f - since / 0.6f)));
                else if (!has && since < 1.2f && s.Time > 2f) UI.Fill(new Rect(at.x, at.y + 1.5f, wide, row - 1.5f), UI.Alpha(UI.Danger, 0.55f * (1f - since / 1.2f)));
                float pop = has && since < 0.25f ? 1f + 0.35f * Mathf.Sin(since / 0.25f * Mathf.PI) : 1f, size = 38f * pop;
                GUI_Icon(new Rect(at.x + 27f - size / 2f, at.center.y - size / 2f, size, size), c.List[i], has ? 0.45f : 1f);
                string name = Goods.Name[c.List[i]];
                UI.Text(new Rect(at.x + 52f, at.y, 170f, row), name, name.Length > 14 ? 18 : 21, has ? Done : Pencil, TextAnchor.MiddleLeft, true, 0);
                if (has)
                {
                    UI.Fill(new Rect(at.x + 50f, at.center.y + 1f, Mathf.Clamp01(since / 0.2f) * (UI.Measure(name, name.Length > 14 ? 18 : 21, true) + 6f), 2.5f), Done);
                    UI.Tick(new Vector2(at.xMax - 27f, at.center.y), 30f * pop, Green);
                    continue;
                }
                // The number that hangs over the aisle.
                int aisle = s.Shop.BayOf(c.List[i]).Aisle;
                bool lies = false;
                foreach (var it in s.Floor) lies |= it.Product == c.List[i];
                if (lies) UI.Text(new Rect(at.xMax - 70f, at.y, 62f, row), "FLOOR", 17, UI.Danger, TextAnchor.MiddleRight, true, 0);
                else if (aisle == 0) UI.Text(new Rect(at.xMax - 70f, at.y, 62f, row), "BACK", 17, new Color(0.20f, 0.42f, 0.72f), TextAnchor.MiddleRight, true, 0);
                else
                {
                    var sign = new Rect(at.xMax - 40f, at.center.y - 15f, 27f, 30f);
                    UI.Fill(sign, new Color(0.05f, 0.28f, 0.18f));
                    UI.Text(sign, aisle.ToString(), 22, Yellow, TextAnchor.MiddleCenter, true, 0);
                }
            }
        }

        static void GUI_Icon(Rect r, int product, float alpha)
        {
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTextureWithTexCoords(r, MartLook.Icons, MartLook.Icon(product));
            GUI.color = old;
        }

        // ---------------------------------------------------------------- the other one

        void Rival(MartState s, int p, Rect r)
        {
            var c = s.Shoppers[1 - p];
            var colour = Make.PlayerColors[1 - p];
            var box = new Rect(r.xMax - 18f - 216f, 142f, 216f, 62f);
            bool hot = c.Full;
            UI.Panel(box, hot ? Color.Lerp(UI.Dark, UI.Alpha(colour, 0.9f), 0.55f * UI.Pulse(8f)) : UI.Dark);
            UI.Text(new Rect(box.x + 14f, box.y + 4f, 140f, 30f), Make.PlayerName(1 - p), 21, colour, TextAnchor.MiddleLeft, true, 1);
            UI.Text(new Rect(box.xMax - 94f, box.y + 4f, 80f, 30f), $"{c.Count}/{Rules.Items}", 21, Color.white, TextAnchor.MiddleRight, true, 1);
            for (int i = 0; i < Rules.Items; i++) UI.Fill(new Rect(box.x + 14f + i * 19f, box.y + 39f, 15f, 11f), i < c.Count ? colour : new Color(1f, 1f, 1f, 0.16f));
            if (hot && UI.Pulse(6f) > 0.25f) UI.Text(new Rect(box.x - 100f, box.yMax + 2f, box.width + 100f, 32f), c.Lane >= 0 ? "IS PAYING!" : "HAS EVERYTHING!", 23, colour, TextAnchor.MiddleRight);
        }

        // ---------------------------------------------------------------- right now

        static readonly string[] keyboard = { "[E]", "[Shift]" }, second = { "[Right Ctrl]", "[Right Shift]" }, pad = { "[X]", "[A]" };
        static string Key(int p, int which) => Controls.OnPad(p) ? pad[which] : Controls.Say((p == 0 || Controls.SoloMachine ? keyboard : second)[which]);

        void Now(MartState s, int p, Rect r)
        {
            var c = s.Shoppers[p];
            float x = r.center.x, y = r.height * 0.235f;
            void Say(string text, int size, Color colour) { UI.Text(new Rect(x - 460f, y, 920f, size * 1.4f), text, size, colour); y += size * 1.35f; }

            // The register.
            if (c.Full && c.Lane >= 0)
            {
                var box = new Rect(x - 190f, y, 380f, 86f);
                UI.Panel(box, UI.Dark);
                UI.Text(new Rect(box.x, box.y + 6f, box.width, 42f), "SCANNING", 32, Color.white);
                for (int i = 0; i < Rules.Items; i++) UI.Fill(new Rect(box.x + 26f + i * 33f, box.y + 54f, 29f, 18f), i < c.Scanned ? Green : new Color(1f, 1f, 1f, 0.18f));
                y += 100f;
            }
            else if (c.Full) Say("GO TO A REGISTER!", 44 + (int)(4f * UI.Pulse(6f)), Color.Lerp(Yellow, Color.white, 0.3f * UI.Pulse(6f)));
            else if (shortFor[p] > 0f) Say($"{missing[p]} STILL MISSING", 40, UI.Alpha(UI.Danger, Mathf.Clamp01(shortFor[p] * 2f)));
            if (spiltFor[p] > 0f && s.Pace > 0f) Say(spilt[p] == 1 ? "YOU DROPPED ONE!" : $"YOU DROPPED {spilt[p]}!", 36, UI.Alpha(UI.Danger, Mathf.Clamp01(spiltFor[p] * 2f)));
            if (called > 0f) Say($"SHOP CLOSES IN {Rules.LastCall:0} SECONDS", 32, UI.Alpha(Yellow, Mathf.Clamp01(called)));

            // What's within reach.
            float low = r.height - 92f;
            if (c.Near >= 0 && c.Hand < 0 && c.Silly <= 0f)
            {
                int product = c.List[c.Near];
                string text = $"{UI.Colored(Key(p, 0), Yellow)}  {Goods.Name[product]}";
                float wide = UI.Measure(UI.StripTags(text), 30, true) + 96f;
                var box = new Rect(x - wide / 2f, low - 82f, wide, 66f);
                UI.Panel(box, UI.Dark);
                GUI_Icon(new Rect(box.x + 12f, box.y + 6f, 54f, 54f), product, 1f);
                UI.Text(new Rect(box.x + 74f, box.y, wide - 80f, 66f), text, 30, Color.white, TextAnchor.MiddleLeft, true, 1);
            }

            // Breath.
            bool can = c.Breath > Rules.Breath || c.Riding;
            var bar = new Rect(x - 130f, low + 22f, 260f, 16f);
            UI.Bar(bar, c.Breath, c.Riding ? Yellow : can ? Make.PlayerColors[p] : UI.Danger);
            UI.Text(new Rect(x - 200f, bar.yMax + 2f, 400f, 30f), $"{Key(p, 1)} ride", 20, UI.Alpha(Color.white, can ? 0.9f : 0.45f), TextAnchor.MiddleCenter, true, 1);
        }
    }
}
