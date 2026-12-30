using Cubes.Sim;
using UnityEngine;

namespace Cubes
{
    /// <summary>What's written over the picture: how far each cube is, the thump, and what to press. In plastic and stickers: see CubeInk.</summary>
    public sealed class CubeHud
    {
        static readonly Color[] all = CubeLook.Stickers, gold = { CubeInk.Gold }, red = { UI.Danger }, green = { CubeInk.Green }, white = { CubeInk.White };

        readonly int viewer;
        readonly float[] pop = new float[2], hurt = new float[2], early = new float[2], hint = { 1f, 1f };
        readonly string[] title = { "", "" }, note = { "", "" };
        readonly Color[][] tint = { white, white };
        readonly float[] left = new float[2], lasts = new float[2];
        // Which pieces were in place, and for how long that has been so.
        readonly bool[,] there = new bool[2, Puzzle.Pieces];
        readonly float[,] since = new float[2, Puzzle.Pieces];

        /// <summary>viewer: whose machine this is.</summary>
        public CubeHud(int viewer)
        {
            this.viewer = viewer;
            for (int p = 0; p < 2; p++) for (int n = 0; n < Puzzle.Pieces; n++) { there[p, n] = true; since[p, n] = 9f; }
        }

        void Say(int p, string what, string more, Color[] c, float seconds) { title[p] = what; note[p] = more; tint[p] = c; left[p] = lasts[p] = seconds; }

        public void React(Table table, Moment m)
        {
            string rival(int p) => Make.PlayerName(1 - p);
            switch (m.Kind)
            {
                case Happening.Smashed: Say(m.Who, "SMASH!", "Now put it back together", all, 1.7f); break;
                case Happening.Early: early[m.Who] = 1f; break;
                case Happening.Fitted: pop[m.Who] = 1f; break;
                case Happening.Shaken: hurt[m.Who] = 1f; Say(m.Who, "SHAKEN!", "Hold on before the fist lands", red, 1.3f); Say(1 - m.Who, "GOT THEM!", "", gold, 1.1f); break;
                case Happening.Held: Say(m.Who, "HELD ON!", "Nothing fell off", green, 1.1f); Say(1 - m.Who, "THEY HELD ON", "", white, 1.1f); break;
                case Happening.Charged: Say(m.Who, "THUMP READY", "Hit the table when they least expect it", gold, 1.5f); break;
                case Happening.Close: Say(m.Who, "3 TO GO!", "", gold, 1.3f); Say(1 - m.Who, "3 TO GO!", rival(1 - m.Who) + " is nearly done. Slow them down", red, 1.6f); break;
                case Happening.Won: Say(m.Who, "SOLVED!", "", all, 2.4f); Say(1 - m.Who, "TOO SLOW", "", white, 2.4f); break;
                case Happening.Time:
                    for (int p = 0; p < 2; p++) Say(p, "TIME UP", m.Who < 0 ? "Nobody was further" : m.Who == p ? "You got further" : rival(p) + " got further", white, 2.4f);
                    break;
            }
        }

        public void Update(Table table, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                var side = table.Sides[p];
                left[p] -= dt;
                pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * 3f);
                hurt[p] = Mathf.MoveTowards(hurt[p], 0f, dt * 1.4f);
                early[p] = Mathf.MoveTowards(early[p], 0f, dt * 2.5f);
                // Whoever has got a few in knows how.
                if (side.Right >= 4) hint[p] = Mathf.MoveTowards(hint[p], 0f, dt);
                for (int n = 0; n < Puzzle.Pieces; n++)
                {
                    bool now = side.Pieces[n].Where == Where.Whole || side.IsRight(n);
                    since[p, n] = now == there[p, n] ? since[p, n] + dt : 0f;
                    there[p, n] = now;
                }
            }
        }

        public void Draw(Table table, Pointer[] hands)
        {
            for (int p = 0; p < 2; p++)
            {
                var view = GameManager.ViewportFor(p);
                if (view.HasValue) Around(table, p, new Rect(view.Value.x * UI.W, 0f, view.Value.width * UI.W, UI.H), hands[p]);
            }
            for (int p = 0; p < 2; p++) Count(table, p, hands[p]);
        }

        // ---------------------------------------------------------------- how far they are

        void Count(Table table, int p, Pointer hand)
        {
            const float full = 470f;
            var s = table.Sides[p];
            float room = UI.W * 0.5f - 340f - 36f, y = 20f, wide = Mathf.Min(room, full);
            if (room < 300f) { wide = Mathf.Min(full, UI.W * 0.5f - 72f); y = 150f; } // under the score in a narrow window
            float k = wide / full, x = p == 0 ? 36f : UI.W - 36f - wide;
            y += hurt[p] * 6f * Mathf.Sin(Time.unscaledTime * 70f);
            int Px(float size) => Mathf.Max(9, Mathf.RoundToInt(size * k));
            // From the outside in: the number, and the pieces next to it.
            Rect In(float from, float top, float w, float h) => new Rect(p == 0 ? x + from * k : x + wide - (from + w) * k, y + top * k, w * k, h * k);

            CubeInk.Plate(In(0f, 0f, full, 122f));

            // How many, on a sticker in their own colour.
            float big = 4f * pop[p];
            var tile = In(12f - big, 12f - big, 98f + big * 2f, 98f + big * 2f);
            CubeInk.Sticker(tile, Color.Lerp(Make.PlayerColors[p], CubeInk.White, pop[p] * 0.55f));
            int count = table.Phase == Phase.Smash ? Puzzle.Pieces : s.Right;
            UI.Title(new Rect(tile.x, tile.y + 6f * k, tile.width, 56f * k), count.ToString(), Px((count < 10 ? 48f : 40f) + 8f * pop[p]), CubeInk.White);
            UI.Note(new Rect(tile.x, tile.yMax - 36f * k, tile.width, 28f * k), "of " + Puzzle.Pieces, Px(22f), CubeInk.White, TextAnchor.MiddleCenter);

            // Every piece in its own colours: the corners above, the edges below. Both rows come to 24 stickers.
            for (int n = 0; n < Puzzle.Pieces; n++)
            {
                bool corner = n < Puzzle.Corners;
                int i = corner ? n : n - Puzzle.Corners;
                float each = 336f / (corner ? Puzzle.Corners : Puzzle.Pieces - Puzzle.Corners);
                CubeInk.Piece(In(124f + i * each, corner ? 12f : 45f, each - 5f, 27f), n, there[p, n], since[p, n]);
            }

            // The thump.
            bool ready = s.Charge >= 1f && table.Phase == Phase.Build, mine = p == viewer;
            float shy = 4f * Mathf.Sin(early[p] * 25f) * early[p], beat = UI.Pulse(7f);
            var loud = mine ? CubeInk.Gold : UI.Danger;
            var icon = In(124f + shy, 81f, 30f, 30f);
            if (ready) UI.Glow(icon.center, 34f * k, UI.Alpha(loud, 0.35f + 0.3f * beat));
            CubeInk.Fist(icon, ready ? Color.Lerp(loud, CubeInk.White, beat * 0.5f) : CubeInk.Pale);
            const int notches = 12;
            float charge = table.Phase == Phase.Smash ? 0f : s.Charge * notches;
            for (int i = 0; i < notches; i++)
            {
                var r = In(162f + shy + i * 24.6f, 88f, 21.6f, 16f);
                CubeInk.Sticker(r, CubeInk.Empty);
                float t = Mathf.Clamp01(charge - i);
                if (t > 0f) CubeInk.Sticker(r, ready ? Color.Lerp(loud, CubeInk.White, beat * 0.5f) : UI.Alpha(Color.Lerp(CubeInk.Gold, CubeInk.Plastic, 0.25f), t));
            }
            if (table.Phase != Phase.Build) return;

            bool numb = mine && table.Clock < s.Numb;
            string say = numb ? "Too early! You can't hold on" : !ready ? "" : mine && hand != null ? s.Fist < 0f ? Controls.Say("[Space]", "[Y]") + " Thump the table" : "" : s.Fist < 0f ? "Thump ready" : "";
            if (say == "") return;
            int size = Px(24f);
            float half = CubeInk.Line(0f, 0f, say, size, CubeInk.White, 0f) / 2f + size * 0.8f;
            CubeInk.Sign(new Vector2(p == 0 ? x + half : x + wide - half, y + 122f * k + 8f + size * 1.05f), say, size, numb ? UI.Danger : loud, wide, 1f, Color.Lerp(numb ? UI.Danger : loud, CubeInk.Rim, beat * 0.6f));
        }

        // ---------------------------------------------------------------- over their own picture

        void Around(Table table, int p, Rect r, Pointer hand)
        {
            var side = table.Sides[p];
            float k = Mathf.Min(1f, r.width / 1100f);
            int Px(float size) => Mathf.Max(10, Mathf.RoundToInt(size * k));
            // A sticker for each letter, and never wider than the picture.
            float Tile(string word, float most) => Mathf.Min(most * k, r.width * 0.86f / word.Length);

            if (hurt[p] > 0f) UI.Vignette(r, UI.Alpha(UI.Danger, 0.5f * hurt[p]));

            if (table.Threatened(p)) Threat(table.TimeToHold(p), r, k, hand != null, table.Clock < side.Numb);
            else if (side.Braced)
            {
                // In time. Now it only has to come down.
                CubeInk.Word(new Vector2(r.center.x, r.y + 430f), "HOLDING", Tile("HOLDING", 84f), green, 9f, 1f);
            }
            else if (left[p] > 0f)
            {
                float t = lasts[p] - left[p], a = Mathf.Clamp01(left[p] / 0.25f), tile = Tile(title[p], 96f);
                CubeInk.Word(new Vector2(r.center.x, r.y + 300f), title[p], tile, tint[p], t, a);
                if (note[p] != "") CubeInk.Sign(new Vector2(r.center.x, r.y + 300f + tile * 0.5f + Px(28f) * 1.05f + 16f), note[p], Px(28f), CubeInk.White, r.width - 40f, a * Mathf.Clamp01((t - 0.12f) / 0.12f));
            }
            if (hand == null || table.Phase != Phase.Build || table.Clock < Rules.Free) return;

            // What to press, while they still need telling.
            float show = Mathf.Clamp01(hint[p]) * Mathf.Clamp01((table.Clock - Rules.Free) * 2f);
            if (show > 0f)
            {
                string turn = Controls.Say("[W][A][S][D] Turn the cube", "[Right stick] Turn the cube");
                string line = side.Held < 0 ? Controls.Say("[Click] Pick up a piece", "[A] Pick up a piece")
                    : Controls.Say("[Click]", "[A]") + " Place it where {" + side.Held + "} meet     " + Controls.Say("[Right click] Spin it", "[LB][RB] Spin it");
                CubeInk.Sign(new Vector2(r.center.x, r.yMax - 46f), line + "     " + turn, Px(25f), CubeInk.White, r.width - 40f, show);
            }

            // The mouse has a cursor already.
            if (hand.Mouse) return;
            var at = new Vector2(r.center.x + hand.Cursor.x * UI.H, r.center.y - hand.Cursor.y * UI.H);
            UI.Circle(at, 15f, new Color(0f, 0f, 0f, 0.55f));
            UI.Circle(at, 12f, Make.PlayerColors[p]);
            UI.Circle(at, 5f, CubeInk.White);
        }

        /// <summary>Somebody's fist is up. The bar closes from both sides, and is gone when it lands. time: what's left, 1 to 0. numb: they pressed too early, and can only watch.</summary>
        static void Threat(float time, Rect r, float k, bool playing, bool numb)
        {
            float beat = UI.Pulse(22f);
            UI.Vignette(r, UI.Alpha(UI.Danger, 0.35f + 0.25f * beat));
            string word = numb ? "TOO EARLY" : "HOLD ON!";
            float tile = Mathf.Min(104f * k, r.width * 0.86f / word.Length), y = r.y + 430f;
            CubeInk.Word(new Vector2(r.center.x, y), word, tile, numb ? white : red, 9f, 1f);

            float wide = tile * 7.45f, high = 30f * k;
            var bar = new Rect(r.center.x - wide / 2f, y + tile * 0.5f + 14f, wide, high);
            CubeInk.Plate(bar);
            float now = (wide - 12f) * time;
            if (now > 1f) UI.Panel(new Rect(r.center.x - now / 2f, bar.y + 6f, now, high - 12f), Color.Lerp(UI.Danger, CubeInk.Gold, time), true);
            if (playing && !numb) CubeInk.Sign(new Vector2(r.center.x, bar.yMax + 12f + 44f * k), Controls.Say("[Space]", "[Y]"), Mathf.Max(10, Mathf.RoundToInt(42f * k)), CubeInk.White, r.width - 40f, 1f, CubeInk.Gold);
        }
    }
}
