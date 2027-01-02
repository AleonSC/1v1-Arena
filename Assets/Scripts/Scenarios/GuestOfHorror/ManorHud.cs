using Manor.Sim;
using UnityEngine;

namespace Manor
{
    /// <summary>Everything flat, 854 by 480, as the menus of the time were, over a picture of 240 lines. One for each side of the game.</summary>
    public sealed class ManorHud
    {
        public const float Wide = 854f, High = 480f;
        static readonly Color ink = Hex(0xe9e0cb), dim = Hex(0xa89c86), red = Hex(0xd8402e), green = Hex(0x69e08c), gold = Hex(0xf0d070), back = Hex(0x150d10), wine = Hex(0x4a1620), edge = Hex(0x8b6a58), low = Hex(0x3a2a28), shade = Hex(0x0a0507);
        static readonly Color[] metals = { Hex(0xd8a040), Hex(0xc8d0d8), Hex(0xe8dcc0) };
        static readonly string[] key = { ".xxx....", "x...x...", "x...xxxx", "x...x.xx", ".xxx..x." };

        /// <summary>This one is for the house, or for the guest.</summary>
        readonly bool house;
        /// <summary>Who plays here, or -1.</summary>
        readonly int who;

        string text = "";
        Color tone;
        float told = 99f, clock;
        public bool Map;

        // Where on the screen, in the units of UI, and how large
        Vector2 zero;
        float s = 1f;

        public ManorHud(bool house, int who) { this.house = house; this.who = who; }

        static Color Hex(int c) => new Color((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);

        public void Say(string what, Color? c = null) { text = what; tone = c ?? ink; told = 0f; }
        public void Update(float dt) { told += dt; clock += dt; }

        // ---------------------------------------------------------------- what is where

        /// <summary>Where a card lies. An open one is pulled up a little.</summary>
        public static Rect CardAt(int i) => new Rect(13f + i * 104f, 384f, 100f, 88f);
        const float planX = 642f, planY = 18f, planW = 196f;
        /// <summary>Where a room is on the house's plan.</summary>
        public static Rect RoomAt(int r) { var q = House.Chambers[r]; const float k = planW / 28f; return new Rect(planX + q.At.x * k, planY + q.At.y * k, q.Size.x * k, q.Size.y * k); }

        // ---------------------------------------------------------------- pens

        void Fill(float x, float y, float w, float h, Color c) => UI.Fill(new Rect(zero.x + x * s, zero.y + y * s, w * s, h * s), c);
        void Plain(string t, float x, float y, Color c, TextAnchor side, int size) { float h = size * s * 1.4f; int big = Mathf.Max(6, Mathf.RoundToInt(size * s)); UI.Pixels(new Rect(zero.x + x * s - (side == TextAnchor.MiddleLeft ? 0f : side == TextAnchor.MiddleCenter ? 1000f : 2000f), zero.y + (y - size * 0.3f) * s - h * 0.5f, 2000f, h), t, big, c, side); }
        /// <param name="y">Where the letters stand.</param>
        void Text(string t, float x, float y, Color c, TextAnchor side = TextAnchor.MiddleLeft, int size = 20) { Plain(t, x + 2f, y + 2f, UI.Alpha(shade, c.a), side, size); Plain(t, x, y, c, side, size); }
        void Mid(string t, float x, float y, Color c, int size = 20) => Text(t, x, y, c, TextAnchor.MiddleCenter, size);
        float Length(string t, int size = 20) => UI.MeasurePixels(t, Mathf.Max(6, Mathf.RoundToInt(size * s))) / s;
        void Box(float x, float y, float w, float h, Color c, float a = 0.86f)
        {
            Fill(x, y, w, h, UI.Alpha(c, a));
            Fill(x, y, w, 2f, edge); Fill(x, y, 2f, h, edge); Fill(x, y + h - 2f, w, 2f, low); Fill(x + w - 2f, y, 2f, h, low);
        }
        void Frame(float x, float y, float w, float h, float thick, Color c) { Fill(x, y, w, thick, c); Fill(x, y + h - thick, w, thick, c); Fill(x, y + thick, thick, h - 2f * thick, c); Fill(x + w - thick, y + thick, thick, h - 2f * thick, c); }
        void Key(float x, float y, float size, Color c) { for (int j = 0; j < key.Length; j++) for (int i = 0; i < 8; i++) if (key[j][i] == 'x') Fill(x + i * size, y + j * size, size, size, c); }
        static string Clock(float t) => $"{(int)t / 60}:{(int)t % 60:00}";
        /// <summary>A box with a few lines in it, whose last one stands at y.</summary>
        void Lines(string t, float y, Color c, int size = 20)
        {
            if (string.IsNullOrEmpty(t)) return;
            var all = t.Split('\n');
            float w = 0f;
            foreach (string l in all) w = Mathf.Max(w, Length(l, size));
            w += 32f;
            Box((Wide - w) * 0.5f, y - all.Length * size - 12f, w, all.Length * size + 14f, back);
            for (int i = 0; i < all.Length; i++) Mid(all[i], Wide * 0.5f, y - (all.Length - 1 - i) * size - 9f, c, size);
        }

        // ---------------------------------------------------------------- what happens, in words

        public static string Lower(string name) => char.ToLowerInvariant(name[0]) + name.Substring(1);
        static string Keys(int n) => n == 1 ? "1 key" : n + " keys";

        public void Happen(Match g, in Sim.Event e)
        {
            var mine = g.Guest;
            switch (e.Kind)
            {
                case Ev.Begin:
                    Map = false;
                    if (house) Say("A guest has arrived. Don't let them leave.\nPick a card, then point at the floor."); else Say("You were invited to dinner.\nFind three keys and leave before midnight.");
                    told = -2f;
                    break;
                case Ev.Pop: Say(house ? "They shot your gift." : "It had teeth."); break;
                case Ev.Bite: if (house) Say("The gift bit them.", green); else Say("It bites!", red); break;
                case Ev.Snap: if (house) Say("The snare has them.", green); else Say($"Your leg! Hammer {Controls.Say("[E]", "[A]").Trim('[', ']')}.", red); break;
                case Ev.Rattle: if (!house) Say("Bolted. It won't hold for long."); break;
                case Ev.Take:
                    var what = (Loot)e.N;
                    if (what >= Loot.Key0)
                    {
                        string name = Lower(House.KeyNames[what - Loot.Key0]);
                        bool all = mine.Count == Rules.Keys;
                        if (house) Say(all ? "They have all three keys!" : $"They've found the {name}.", red); else Say($"You've found the {name}." + (all ? "\nThat's all three. The front door!" : ""));
                    }
                    else if (!house) Say(what == Loot.Ammo ? $"{Rules.Box} rounds for the pistol." : what == Loot.Tonic ? $"A tonic. {Controls.Say("[H]", "[Y]").Trim('[', ']')} to drink it." : "Nothing but dust.");
                    break;
                case Ev.Shut: if (!house) Say($"Three locks. You need {(e.N == 1 ? "one more key" : e.N + " more keys")}."); break;
                case Ev.Unlock: if (house) Say("They're at the front door!", red); else Say("The locks are turning."); break;
                case Ev.Open: if (!house) { Map = false; told = 99f; } break;
                case Ev.Chime:
                    string there = Lower(House.Of(e.Room).Name);
                    if (house) Say($"The clock gave it away:\nthey know of the key in the {there}.", red); else Say(e.Room == mine.Room && !mine.Away ? "The clock strikes.\nThere's a key in this room." : $"The clock strikes.\nThere's a key in the {there}.", gold);
                    break;
                case Ev.Candle: if (!house) Say("The candle has burnt down.\nThis room isn't safe any more."); break;
                case Ev.Enter: if (!house && House.Of(e.Room).Safe && g.Candle > 1f) Say("While the candle burns, nothing gets in here."); break;
                case Ev.Follow: if (!house && e.Room == mine.Room && !mine.Away) Say("It followed you.", red); break;
                case Ev.Play: if (!house && e.N == (int)Card.Dark && e.Room == mine.Room && !mine.Away) Say("The lights are out."); break;
            }
        }

        static string Prompt(Match g)
        {
            var use = g.Near(out int on);
            if (use == Use.None || g.Guest.Speed > 2.5f) return "";
            string press = Controls.Say("[E]", "[A]").Trim('[', ']') + "  ";
            switch (use)
            {
                case Use.Door: return g.Locks[on] > 0f ? "The door is bolted" : press + "To the " + Lower(House.Of(House.Doors[on].Other(g.Guest.Room)).Name);
                case Use.Exit: return press + "The front door";
                case Use.Snare: return press + "Spring the snare";
                default: return press + "Open the present";
            }
        }

        /// <summary>What the second guest is up against.</summary>
        static string Against(Match g)
        {
            if (g.Visit == 0) return "";
            var a = g.Scores[0];
            return a.How == Sim.How.Out ? $"To beat: out by {Clock(a.Time)}" : $"To beat: {Keys(a.Keys)}, {Clock(a.Time)}";
        }

        /// <param name="you">It is about whoever reads it.</param>
        static string How(in Score a, bool you, bool won) => a.How == Sim.How.Out ? "got out" : a.How == Sim.How.Dead ? (you ? "stay for good" : "stays for good") : a.How == Sim.How.Midnight ? "didn't make it by midnight" : won ? (you ? "have done enough" : "has done enough") : you ? "were too slow" : "was too slow";

        // ---------------------------------------------------------------- the screen

        /// <summary>Takes its place: where its picture is, 0 to 1 from the top left.</summary>
        void Into(Rect r) { zero = new Vector2(r.x * UI.W, r.y * UI.H); s = r.height * UI.H / High; }

        public void Draw(Match g, Rect place, Hands hands)
        {
            Into(place);
            if (g.Phase != Phase.Visit) { After(g); return; }
            Box(Wide * 0.5f - 56f, 8f, 112f, 52f, back);
            Mid(Clock(g.Left), Wide * 0.5f, 34f, g.Left < 30f ? red : ink, 30);
            if (house) Host(g, hands); else Guest(g);
            string against = Against(g);
            if (against != "" && !(Map && !house)) Mid(against, Wide * 0.5f, 78f, gold);
        }

        void Guest(Match g)
        {
            var p = g.Guest;
            bool bad = p.Hp <= 35f, so = p.Hp <= 65f;
            var c = bad ? red : so ? Hex(0xe0b040) : green;
            Mid("to midnight", Wide * 0.5f, 52f, dim);
            const float y = 412f;
            Box(16f, y, 190f, 52f, back);
            float fast = bad ? 1.9f : so ? 1.3f : 0.9f, last = 0f;
            for (int i = 0; i < 90; i += 2)
            {
                float k = Mathf.Repeat(i / 90f * 1.6f - clock * fast, 1f), v = (k < 0.06f ? -k * 90f : k < 0.12f ? -5f + (k - 0.06f) * 400f : k < 0.2f ? 19f - (k - 0.12f) * 300f : k < 0.26f ? -5f + (k - 0.2f) * 83f : 0f) * (bad ? 0.5f : 0.8f);
                if (i == 0) last = v;
                Fill(24f + i, y + 27f - Mathf.Max(v, last) - 1f, 2f, Mathf.Abs(v - last) + 2f, c);
                last = v;
            }
            Text(bad ? "Dying" : so ? "Shaken" : "Steady", 122f, y + 22f, c);
            Text("Life " + Mathf.CeilToInt(p.Hp), 122f, y + 42f, dim);
            Box(212f, y, 62f, 52f, back); Mid(p.Ammo.ToString(), 243f, y + 27f, p.Ammo > 0 ? ink : red, 30); Mid("rounds", 243f, y + 43f, dim);
            Box(280f, y, 62f, 52f, back); Mid(p.Tonics.ToString(), 311f, y + 27f, ink, 30); Mid("tonics", 311f, y + 43f, dim);
            for (int i = 0; i < Rules.Keys; i++) { float x = Wide - 16f - (Rules.Keys - i) * 54f; Box(x, y, 48f, 52f, back); Key(x + 8f, y + 17f, 4f, (p.Keys >> i & 1) != 0 ? metals[i] : Hex(0x33262a)); }
            string next = p.Count == Rules.Keys ? "To the front door" : g.Lead >= 0 ? "Key: " + House.Of((Room)g.Lead).Name : "";
            if (next != "") Text(next, Wide - 16f, y - 8f, gold, TextAnchor.MiddleRight);
            if (Map)
            {
                Plan(g, 237f, 78f, 380f);
                Mid("Key: one is there. Green: nothing left. Dark: not been there.", Wide * 0.5f, 378f, ink);
            }
            else if (told < 3.2f) Lines(told < 0f ? text : text.Substring(0, Mathf.Min(text.Length, Mathf.CeilToInt(told * 48f) + (told < 0.02f ? 1 : 0))), 396f, tone);
            else Lines(Prompt(g), 396f, ink);
            if (p.Forced > 0f) Mid("The view isn't yours", Wide * 0.5f, 100f, green);
        }

        void Plan(Match g, float x, float y, float w, int over = -1)
        {
            float k = w / 28f;
            var p = g.Guest; var h = g.Host;
            Box(x - 6f, y - 6f, w + 12f, 20f * k + 12f, back);
            for (int r = 0; r < House.Rooms; r++)
            {
                var q = House.Chambers[r];
                float a = Mathf.Round(x + q.At.x * k) + 1f, b = Mathf.Round(y + q.At.y * k) + 1f, rw = Mathf.Round(x + (q.At.x + q.Size.x) * k) - a - 1f, rh = Mathf.Round(y + (q.At.y + q.Size.y) * k) - b - 1f;
                bool mine = house ? (int)h.Room == r : (int)p.Room == r && !p.Away, left = false;
                for (int i = 0; i < g.Loot.Length; i++) left |= g.Loot[i] != Loot.Gone && (int)House.Spots[i].Room == r;
                Fill(a, b, rw, rh, mine ? (house ? Hex(0x2f5a40) : Hex(0x7a2c26)) : house ? (q.Safe && g.Candle > 0f ? Hex(0x3b3650) : wine) : (g.Seen >> r & 1) == 0 ? Hex(0x1d1517) : left ? wine : Hex(0x2c4636));
                if (house && (int)h.Bell == r && (int)(clock * 4f) % 2 == 0) Frame(a, b, rw, rh, 3f, red);
                if (over == r) Fill(a, b, rw, rh, new Color(1f, 1f, 1f, 0.25f));
            }
            foreach (var d in House.Doors) { float a = x + d.At.x * k, b = y + d.At.y * k; var c = g.Locks[d.Id] > 0f ? red : dim; if (d.Side) Fill(a - 1f, b - 3f, 3f, 6f, c); else Fill(a - 3f, b - 1f, 6f, 3f, c); }
            Fill(x + House.Exit.x * k - 5f, y + House.Exit.y * k - 2f, 10f, 4f, green);
            if (!house && g.Lead >= 0) { var q = House.Chambers[g.Lead]; Key(x + (q.At.x + q.Size.x * 0.5f) * k - 16f, y + (q.At.y + q.Size.y * 0.5f) * k - 10f, 4f, gold); }
            if (!house) { if (!p.Away) Fill(x + p.At.x * k - 3f, y + p.At.y * k - 3f, 6f, 6f, ink); return; }
            for (int i = 0; i < g.Loot.Length; i++) if (g.Loot[i] >= Loot.Key0 && ((int)House.Spots[i].Room != g.Lead || clock % 0.8f < 0.55f)) Key(x + House.Spots[i].At.x * k - 6f, y + House.Spots[i].At.y * k - 4f, 2f, gold);
            foreach (var t in g.Traps) if (t.Id != 0) Fill(x + t.At.x * k - 1f, y + t.At.y * k - 1f, 3f, 3f, Hex(0xd08a50));
            foreach (var f in g.Foes) if (f.Alive) Fill(x + f.At.x * k - 2f, y + f.At.y * k - 2f, 4f, 4f, Hex(0xb9a8ff));
            if (h.Since >= 2.5f) return;
            {
                float a = x + h.Heard.x * k, b = y + h.Heard.y * k, r = 3f + (int)(h.Since * 9f);
                Fill(a - 2f, b - 2f, 5f, 5f, ink);
                Frame(a - r, b - r, 2f * r, 2f * r, 1f, UI.Alpha(ink, 1f - h.Since / 2.5f));
            }
        }

        static readonly int[] faces = { 0, 1, 2, 3, 4, 5 };

        void Face(int card, float x, float y, float a)
        {
            if (card < faces.Length) { Face(new Rect(zero.x + x * s, zero.y + y * s, 48f * s, 48f * s), faces[card], a); return; }
            float m = x + 24f, n = y + 24f;
            void Bit(float bx, float by, float w, float h, int c) => Fill(m + bx, n + by, w, h, UI.Alpha(Hex(c), a));
            if (card == (int)Card.Dark)
            {
                Bit(-5f, -2f, 10f, 22f, 0xd8c8a0); Bit(2f, -2f, 3f, 22f, 0x8c7c58); Bit(-1f, -8f, 2f, 6f, 0x2a1c18);
                for (int i = 0; i < 9; i++) Bit(-1f + Mathf.Round(Mathf.Sin(i * 0.9f) * 2f) * 2f, -12f - i * 2f, 2f, 2f, 0x7f7a78);
                return;
            }
            Bit(-17f, -8f, 24f, 18f, 0x77787a); Bit(-17f, -8f, 24f, 3f, 0xa5a7aa); Bit(7f, -4f, 5f, 10f, 0x4c4d50); Bit(12f, -7f, 5f, 16f, 0x4c4d50); Bit(-13f, -1f, 4f, 4f, 0xd8402e); Bit(-7f, 10f, 4f, 10f, 0x4c4d50);
        }

        static void Face(Rect r, int n, float a)
        {
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTextureWithTexCoords(r, ManorLook.Cards, new Rect(n / (float)faces.Length, 0f, 1f / faces.Length, 1f));
            GUI.color = old;
        }

        void Host(Match g, Hands hands)
        {
            var h = g.Host; var p = g.Guest;
            string name = House.Of(h.Room).Name;
            Box(12f, 12f, Mathf.Max(150f, Length(name, 30) + 24f), 56f, back);
            Text(name, 24f, 38f, ink, TextAnchor.MiddleLeft, 30);
            Text($"Angle {h.Cam + 1} of {House.Shots[(int)h.Room].Length}", 24f, 58f, dim);
            Mid(p.Away ? "A door opens" : $"{p.Count} of 3 keys", Wide * 0.5f, 52f, p.Count == Rules.Keys ? red : dim);
            Plan(g, planX, planY, planW, hands?.OverRoom ?? -1);
            Text("Bell: " + House.Of(h.Bell).Name, Wide - 16f, planY + planW * 20f / 28f + 28f, ink, TextAnchor.MiddleRight);

            int chosen = hands != null && hands.Picked >= 0 ? hands.Picked : -1, over = hands?.OverCard ?? -1;
            float x0 = CardAt(0).x, bw = CardAt(7).xMax - x0, y = 358f, each = (bw - 8f) / Rules.Most, cost = chosen >= 0 ? Rules.Deck[chosen].Cost : 0f, whole = Mathf.Floor(h.Dread);
            Box(x0, y, bw, 20f, back);
            for (int i = 0; i < (int)Rules.Most; i++)
            {
                float f = Mathf.Clamp01(h.Dread - i), x = x0 + 4f + i * each + 1f;
                Fill(x, y + 5f, each - 2f, 10f, Hex(0x2a171c));
                Fill(x, y + 5f, (each - 2f) * f, 10f, f < 1f ? Hex(0x7c2a26) : cost > 0f && h.Dread >= cost && i >= whole - cost ? gold : red);
            }
            Text("Dread " + (int)whole, x0 + 2f, y - 5f, ink);
            for (int i = 0; i < Rules.Deck.Length; i++)
            {
                var c = Rules.Deck[i];
                var at = CardAt(i);
                float wait = h.Back[i], top = at.y - (chosen == i ? 8f : 0f);
                bool can = h.Dread >= c.Cost && wait <= 0f;
                Box(at.x, top, at.width, at.height, chosen == i ? Hex(0x2f5a40) : can ? wine : Hex(0x231519), 0.94f);
                Face(i, at.x + 30f, top + 6f, can ? 1f : 0.4f);
                if (wait > 0f) { Fill(at.x + 2f, top + 2f, at.width - 4f, (at.height - 4f) * wait / c.Back, UI.Alpha(shade, 0.69f)); Mid(Mathf.CeilToInt(wait).ToString(), at.x + at.width * 0.5f + 4f, top + 40f, ink, 30); }
                Text((i + 1).ToString(), at.x + 6f, top + 19f, dim);
                for (int k = 0; k < c.Cost; k++) Fill(at.x + 7f, top + at.height - 29f - k * 5f, 6f, 3f, k + 1 <= h.Dread ? red : Hex(0x5a3034));
                Mid(c.Name, at.x + at.width * 0.5f, top + at.height - 8f, can ? ink : dim);
                if (chosen == i) Frame(at.x + 1f, top + 1f, at.width - 2f, at.height - 2f, 2f, green);
                else if (over == i) Frame(at.x + 1f, top + 1f, at.width - 2f, at.height - 2f, 2f, dim);
            }
            string tip = hands?.Tip;
            var tone = hands != null && hands.Bad ? red : ink;
            if (string.IsNullOrEmpty(tip) && told < 3.4f) { tip = text; tone = this.tone; }
            if (!string.IsNullOrEmpty(tip)) Lines(tip, 92f + tip.Split('\n').Length * 20f + 6f, tone);
            if (hands != null && hands.Pushed) Pointer(hands.Cursor, hands.Ready);
        }

        void Pointer(Vector2 at, bool ready)
        {
            var c = ready ? green : ink;
            foreach (var (o, q) in new[] { (2f, shade), (0f, c) })
            {
                Fill(at.x - 1f + o, at.y - 11f + o, 2f, 7f, q); Fill(at.x - 1f + o, at.y + 4f + o, 2f, 7f, q); Fill(at.x - 11f + o, at.y - 1f + o, 7f, 2f, q); Fill(at.x + 4f + o, at.y - 1f + o, 7f, 2f, q); Fill(at.x - 1f + o, at.y - 1f + o, 2f, 2f, q);
            }
        }

        // ---------------------------------------------------------------- when a visit is over

        string Name(int player) => player == who ? "You" : who >= 0 ? "Your rival" : Make.PlayerName(player);

        void After(Match g)
        {
            Fill(0f, 0f, Wide, High, new Color(0f, 0f, 0f, 0.45f));
            bool over = g.Phase == Phase.Over;
            var a = g.Scores[0]; var b = g.Scores[1];
            int first = g.First, second = 1 - first;
            float y = over ? 170f : 180f;
            string title = !over ? "The visit is over" : g.Winner < 0 ? "Nobody wins" : who < 0 ? Make.PlayerName(g.Winner) + " wins" : g.Winner == who ? "You win" : "You lose";
            Box(177f, y - 52f, 500f, over ? 186f : 176f, back, 0.92f);
            Mid(title, Wide * 0.5f, y, over && who >= 0 && g.Winner >= 0 ? (g.Winner == who ? green : red) : ink, 50);
            Row(first, a, false, y + 44f);
            if (over) { Row(second, b, g.Winner == second, y + 92f); return; }
            string next = Name(second) + (second == who ? " are the guest now." : " is the guest now.") + (who == first ? " You are the house." : "");
            Mid(next, Wide * 0.5f, y + 92f, gold);
            Mid(a.How == Sim.How.Out ? $"To win: get out before {Clock(a.Time)}." : $"To win: get out, or beat {Keys(a.Keys)} and {Clock(a.Time)}.", Wide * 0.5f, y + 114f, dim);
        }

        void Row(int player, in Score a, bool won, float y)
        {
            Mid($"{Name(player)} {How(a, player == who, won)}", Wide * 0.5f, y, ink, 24);
            Mid($"{Keys(a.Keys)}, {Clock(a.Time)}", Wide * 0.5f, y + 20f, dim);
        }
    }
}
