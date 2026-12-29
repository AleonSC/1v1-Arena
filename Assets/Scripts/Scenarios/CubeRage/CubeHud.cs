using Cubes.Sim;
using UnityEngine;

namespace Cubes
{
    /// <summary>What's written over the picture: how far each cube is, the thump, and what to press.</summary>
    public sealed class CubeHud
    {
        static readonly Color Ink = new Color(0.05f, 0.055f, 0.08f, 0.84f), White = new Color(1f, 0.98f, 0.94f), Gold = new Color(1f, 0.80f, 0.28f), Pale = new Color(0.78f, 0.81f, 0.88f);

        readonly int viewer;
        readonly float[] pop = new float[2], hurt = new float[2], refused = new float[2], hint = { 1f, 1f };
        readonly string[] title = { "", "" }, note = { "", "" };
        readonly Color[] tint = new Color[2];
        readonly float[] left = new float[2], lasts = new float[2];

        /// <summary>viewer: whose machine this is, or -1 if both play on it.</summary>
        public CubeHud(int viewer) => this.viewer = viewer;

        bool Shown(int p) => viewer < 0 || viewer == p;

        void Say(int p, string what, string more, Color c, float seconds) { title[p] = what; note[p] = more; tint[p] = c; left[p] = lasts[p] = seconds; }

        public void React(Table table, Moment m)
        {
            string rival(int p) => Make.PlayerName(1 - p);
            switch (m.Kind)
            {
                case Happening.Smashed: Say(m.Who, "SMASH!", "Now put it back together", White, 1.7f); break;
                case Happening.Fitted: pop[m.Who] = 1f; break;
                case Happening.Shaken: hurt[m.Who] = 1f; Say(m.Who, "SHAKEN!", "Next time, hold on tight", UI.Danger, 1.3f); Say(1 - m.Who, "GOT THEM!", "", Gold, 1.1f); break;
                case Happening.Held: Say(m.Who, "HELD ON!", "Nothing fell off", new Color(0.45f, 0.95f, 0.6f), 1.1f); Say(1 - m.Who, "THEY HELD ON", "", Pale, 1.1f); break;
                case Happening.Charged: Say(m.Who, "THUMP READY", "Hit the table when they least expect it", Gold, 1.5f); break;
                case Happening.Close: Say(m.Who, "3 TO GO!", "", Gold, 1.3f); Say(1 - m.Who, rival(1 - m.Who).ToUpper() + ": 3 TO GO!", "Slow them down", UI.Danger, 1.6f); break;
                case Happening.Won: Say(m.Who, "SOLVED!", "", Gold, 2.4f); Say(1 - m.Who, "TOO SLOW", "", Pale, 2.4f); break;
                case Happening.Time:
                    for (int p = 0; p < 2; p++) Say(p, "TIME UP", m.Who < 0 ? "Nobody was further" : m.Who == p ? "You got further" : rival(p) + " got further", White, 2.4f);
                    break;
            }
        }

        public void Refuse(int p) => refused[p] = 1f;

        public void Update(Table table, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                left[p] -= dt;
                pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * 3f);
                hurt[p] = Mathf.MoveTowards(hurt[p], 0f, dt * 1.4f);
                refused[p] = Mathf.MoveTowards(refused[p], 0f, dt * 3f);
                // Whoever has got a few in knows how.
                if (table.Sides[p].Right >= 4) hint[p] = Mathf.MoveTowards(hint[p], 0f, dt);
            }
        }

        public void Draw(Table table, Pointer[] hands)
        {
            for (int p = 0; p < 2; p++)
            {
                var view = GameManager.ViewportFor(p);
                if (view.HasValue) Around(table, p, new Rect(view.Value.x * UI.W, 0f, view.Value.width * UI.W, UI.H), hands[p]);
            }
            for (int p = 0; p < 2; p++) Count(table, p);
        }

        // ---------------------------------------------------------------- how far they are

        void Count(Table table, int p)
        {
            var s = table.Sides[p];
            var c = Make.PlayerColors[p];
            float room = UI.W * 0.5f - 340f - 36f, y = 24f, wide = Mathf.Min(room, 460f);
            if (room < 260f) { wide = Mathf.Min(460f, UI.W * 0.5f - 72f); y = 100f; } // under the score in a narrow window
            float x = p == 0 ? 36f : UI.W - 36f - wide;
            float shakes = hurt[p] * 6f * Mathf.Sin(Time.unscaledTime * 70f);
            var r = new Rect(x, y + shakes, wide, 74f);
            UI.Panel(r, Ink);
            UI.Panel(new Rect(p == 0 ? r.x : r.xMax - 8f, r.y, 8f, r.height), c);

            // One little square for each piece, and the number.
            const float number = 104f;
            float from = p == 0 ? r.x + 22f : r.x + number + 10f, each = (wide - number - 34f) / 10f, size = each - 4f;
            int now = table.Phase == Phase.Smash ? Puzzle.Pieces : s.Right;
            for (int i = 0; i < Puzzle.Pieces; i++)
            {
                int col = p == 0 ? i % 10 : 9 - i % 10;
                var cell = new Rect(from + col * each, r.y + 12f + i / 10 * Mathf.Min(each, 26f), size, Mathf.Min(size, 21f));
                bool last = i == now - 1;
                UI.Fill(cell, i < now ? last ? Color.Lerp(c, White, pop[p]) : c : new Color(1f, 1f, 1f, 0.13f));
            }
            int big = Mathf.RoundToInt(36f + 12f * pop[p]);
            UI.Text(new Rect(p == 0 ? r.xMax - number - 6f : r.x + 6f, r.y, number, r.height), now + "/" + Puzzle.Pieces, table.Phase == Phase.Smash ? 34 : Mathf.Min(big, 42), White, TextAnchor.MiddleCenter, true, 2);

            // The thump.
            if (table.Phase != Phase.Build) return;
            var bar = new Rect(r.x, r.yMax + 8f - shakes, wide, 14f);
            bool full = s.Charge >= 1f;
            UI.Panel(bar, Ink, true);
            if (s.Charge > 0.01f) UI.Panel(new Rect(p == 0 ? bar.x + 2f : bar.xMax - 2f - (bar.width - 4f) * s.Charge, bar.y + 2f, (bar.width - 4f) * s.Charge, bar.height - 4f), full ? Color.Lerp(Gold, White, UI.Pulse(7f) * 0.6f) : UI.Alpha(Gold, 0.6f), true);
            string say = full ? "THUMP READY" : "THUMP";
            UI.Text(new Rect(bar.x + 4f, bar.yMax + 1f, bar.width - 8f, 28f), say, 18, full ? Gold : UI.Alpha(Pale, 0.8f), p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true, 1);
        }

        // ---------------------------------------------------------------- over their own picture

        static string Key(int p, string first, string second, string pad) => Controls.Say(p, first, second, pad);

        void Around(Table table, int p, Rect r, Pointer hand)
        {
            var side = table.Sides[p];
            float k = Mathf.Min(1f, r.width / 1100f);
            int Px(float size) => Mathf.Max(10, Mathf.RoundToInt(size * k));

            if (hurt[p] > 0f) UI.Vignette(r, UI.Alpha(UI.Danger, 0.5f * hurt[p]));

            // Somebody's fist is up.
            if (table.Threatened(p))
            {
                float beat = UI.Pulse(22f);
                UI.Vignette(r, UI.Alpha(UI.Danger, 0.32f + 0.25f * beat));
                UI.Text(new Rect(r.x, r.y + 250f, r.width, 130f), "HOLD ON!", Px(112f + 10f * beat), Color.Lerp(White, UI.Danger, 0.25f + 0.4f * beat), TextAnchor.MiddleCenter, true, 6);
                string key = Key(p, "SPACE", "RIGHT SHIFT", "Y");
                if (hand != null) UI.Text(new Rect(r.x, r.y + 250f + 118f * k + 12f, r.width, 50f), "Press " + key, Px(38f), Gold, TextAnchor.MiddleCenter, true, 3);
            }
            else if (left[p] > 0f)
            {
                float t = lasts[p] - left[p], a = Mathf.Clamp01(left[p] / 0.3f) * Mathf.Clamp01(t / 0.07f), size = Mathf.Lerp(1.5f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.16f), 3f));
                float most = Mathf.Min(1f, 15f / Mathf.Max(1, title[p].Length)); // long ones are smaller
                UI.Text(new Rect(r.x, r.y + 235f, r.width, 150f), title[p], Px(104f * size * most), UI.Alpha(tint[p], a), TextAnchor.MiddleCenter, true, 6);
                if (note[p] != "") UI.Text(new Rect(r.x, r.y + 312f + 58f * k, r.width, 46f), note[p], Px(32f), UI.Alpha(White, 0.95f * a), TextAnchor.MiddleCenter, true, 3);
            }
            if (hand == null || table.Phase != Phase.Build || table.Clock < Rules.Free) return;

            // What to press, while they still need telling.
            float show = Mathf.Clamp01(hint[p]) * Mathf.Clamp01((table.Clock - Rules.Free) * 2f);
            if (show > 0f)
            {
                bool full = side.Held >= 0;
                string first = !full ? Key(p, "CLICK a piece to pick it up", "ENTER picks a piece up", "A picks a piece up") : Key(p, "CLICK where its colours meet", "ENTER where its colours meet", "A where its colours meet");
                string second = !full ? "" : Controls.OnPad(p) ? "LB and RB spin it" : viewer < 0 && p == 1 ? Controls.Say(",") + " and " + Controls.Say(".") + " spin it" : Controls.Say("RIGHT CLICK spins it");
                string third = Key(p, "W A S D turn the cube", "I J K L the cube", "RIGHT STICK turns the cube");
                string line = second == "" ? first + "   ·   " + third : first + "   ·   " + second + "   ·   " + third;
                int size = Px(27f);
                float wide = UI.Measure(line, size, true) + 56f, high = size * 1.9f;
                if (wide > r.width - 20f) { size = Mathf.Max(10, Mathf.FloorToInt(size * (r.width - 76f) / (wide - 56f))); wide = r.width - 20f; }
                var box = new Rect(r.center.x - wide / 2f, r.yMax - 34f - high, wide, high);
                UI.Panel(box, UI.Alpha(Ink, 0.78f * show));
                UI.Text(box, line, size, UI.Alpha(White, show), TextAnchor.MiddleCenter, true, 1);
            }
            if (side.Charge >= 1f && side.Fist < 0f && !table.Threatened(p))
            {
                string key = Key(p, "SPACE", "RIGHT SHIFT", "Y");
                UI.Text(new Rect(r.x + 30f, r.yMax - 150f, r.width - 60f, 44f), key + ": thump the table", Px(30f), Color.Lerp(Gold, White, UI.Pulse(5f) * 0.5f), TextAnchor.MiddleCenter, true, 2);
            }
            else if (refused[p] > 0f && side.Charge < 1f && side.Held < 0)
                UI.Text(new Rect(r.x + 30f, r.yMax - 150f, r.width - 60f, 44f), "Not yet", Px(30f), UI.Alpha(Pale, refused[p]), TextAnchor.MiddleCenter, true, 2);

            // The mouse has a cursor already.
            if (hand.Mouse) return;
            var at = new Vector2(r.center.x + hand.Cursor.x * UI.H, r.center.y - hand.Cursor.y * UI.H);
            UI.Circle(at, 15f, new Color(0f, 0f, 0f, 0.55f));
            UI.Circle(at, 12f, Make.PlayerColors[p]);
            UI.Circle(at, 5f, White);
        }
    }
}
