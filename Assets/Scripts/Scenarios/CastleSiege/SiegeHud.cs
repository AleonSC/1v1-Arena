using System.Collections.Generic;
using Siege.Sim;
using UnityEngine;

namespace Siege
{
    /// <summary>
    /// The bar with its four tabs, the kings on either side of the score, the clock, the wind, and everything written on the
    /// battlefield. Dark oak and linen. `Mockups/CastleSiege/` is where it comes from, and `Tools/SiegeFrames` draws it without Unity.
    /// </summary>
    public static class SiegeHud
    {
        static readonly Color oak = Hex(0x241a14), board = Hex(0x3b2b20), lit = Hex(0x523d2d), edge = Hex(0x6f543d), linen = Hex(0xfbf3e3), dim = Hex(0xd9c9b1), gold = Hex(0xffc94d), good = Hex(0x9be89a), warn = Hex(0xffc740), bad = Hex(0xff8a78);
        /// <summary>The red and the blue of the kings: deeper than the players' own, so that linen can be read on them.</summary>
        static readonly Color[] sides = { Hex(0xe2382f), Hex(0x2f78e0) };
        static readonly Texture2D[] faces = new Texture2D[2];

        static Color Hex(int c) => new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);

        // ---------------------------------------------------------------- what it's made of

        static void Big(Rect r, string text, float size, Color c, TextAnchor align = TextAnchor.MiddleCenter) => UI.Film(r, text, Mathf.RoundToInt(size), c, true, align);
        static void Say(Rect r, string text, float size, Color c, TextAnchor align = TextAnchor.MiddleCenter) => UI.Note(r, text, Mathf.RoundToInt(size), c, align);

        static void Boards(Rect r, float line)
        {
            UI.Panel(new Rect(r.x - line, r.y - line, r.width + 2f * line, r.height + 2f * line), edge);
            UI.Panel(r, oak);
        }

        static void Coin(Vector2 at, float size)
        {
            float r = size / 2f;
            UI.Circle(at, r, Hex(0x8a5b14));
            UI.Circle(at, r * 0.8f, gold);
            var crown = Hex(0xa86d16);
            UI.Fill(new Rect(at.x - r * 0.44f, at.y + r * 0.06f, r * 0.88f, r * 0.28f), crown);
            for (int i = -1; i <= 1; i++) UI.Triangle(new Rect(at.x + (i * 0.29f - 0.15f) * r, at.y - r * (i == 0 ? 0.4f : 0.3f), r * 0.3f, r * 0.5f), crown);
        }

        /// <summary>A coin with a price after it, in the middle of `r`.</summary>
        static void Price(Rect r, int price, float size, Color c)
        {
            string text = price.ToString();
            float wide = UI.MeasureNote(text, Mathf.RoundToInt(size)), from = r.center.x - (size + 6f + wide) / 2f;
            Coin(new Vector2(from + size / 2f, r.center.y), size);
            Say(new Rect(from + size + 6f, r.y, wide + 8f, r.height), text, size, c, TextAnchor.MiddleLeft);
        }

        /// <summary>A key as it stands on a keyboard, its name in it. Returns how wide it came out.</summary>
        static float Key(Vector2 at, string name, float size, bool on = false, bool toLeft = false)
        {
            int font = UI.Fits(name, size * 3f, Mathf.RoundToInt(size * 0.64f));
            float wide = Mathf.Max(size, UI.MeasureNote(name, font) + size * 0.5f);
            var r = new Rect(toLeft ? at.x - wide : at.x, at.y, wide, size);
            UI.Panel(r, on ? gold : linen, true);
            Say(r, name, font, oak);
            return wide;
        }

        // ---------------------------------------------------------------- the bar

        const float BarWide = 1220f, BarHigh = 184f, TabsFrom = 250f, TabsWide = 650f, TabHigh = 50f, Rise = 58f, Under = 20f;

        /// <summary>A spot on the bar, which is `BarWide` across and has 0, 0 in its upper left corner. The tabs stick out above it.</summary>
        static Rect On(float x, float y, float wide, float high)
        {
            float k = Size;
            return new Rect(UI.W / 2f + (x - BarWide / 2f) * k, UI.H - Under - (BarHigh - y) * k, wide * k, high * k);
        }
        static float Size => Mathf.Min(1f, (UI.W - 40f) / BarWide);

        static Rect TabRect(int tab)
        {
            const float gap = 8f;
            float wide = (TabsWide - gap * (Tool.Tabs.Length - 1)) / Tool.Tabs.Length;
            return On(TabsFrom + tab * (wide + gap), 8f - TabHigh, wide, TabHigh);
        }

        static Rect Button(int tab, int i)
        {
            const float gap = 16f;
            int many = Tool.Tabs[tab].Tools.Length;
            float wide = many > 3 ? 150f : 204f, all = many * wide + (many - 1) * gap;
            return On(TabsFrom + (TabsWide - all) / 2f + i * (wide + gap), 26f, wide, 140f);
        }

        /// <summary>Which tool of that tab is at this spot, or -1.</summary>
        public static int ToolAt(int tab, Vector2 at)
        {
            var tools = Tool.Tabs[tab].Tools;
            for (int i = 0; i < tools.Length; i++) if (Button(tab, i).Contains(at)) return tools[i];
            return -1;
        }

        /// <summary>Which tab is, or -1.</summary>
        public static int TabAt(Vector2 at)
        {
            for (int i = 0; i < Tool.Tabs.Length; i++) if (TabRect(i).Contains(at)) return i;
            return -1;
        }

        public static bool OnBar(Vector2 at) => On(0f, 0f, BarWide, BarHigh).Contains(at) || TabAt(at) >= 0;

        static void Bar(SiegeState s, SiegeHand h)
        {
            float k = Size;
            var tint = sides[h.Side];
            Boards(On(0f, 0f, BarWide, BarHigh), 3f * k);

            var purse = On(24f, 0f, 220f, BarHigh);
            Coin(new Vector2(purse.x + 25f * k, purse.center.y), 50f * k);
            Big(On(86f, 48f, 160f, 60f), ((int)s.Gold[h.Side]).ToString(), 56f * k, gold, TextAnchor.MiddleLeft);
            Say(On(86f, 106f, 160f, 26f), "+" + s.Income[h.Side].ToString("0.#") + " a second", 18f * k, dim, TextAnchor.MiddleLeft);

            // The tabs. The one with the tool in hand has a gold line under its name, unless it's open.
            int mine = h.Weapon != 0 ? 1 : Tool.TabOf(h.Picked);
            for (int i = 0; i < Tool.Tabs.Length; i++)
            {
                var r = TabRect(i);
                bool open = i == h.Tab;
                if (open) { r.y -= (Rise - TabHigh) * k; r.height += (Rise - TabHigh) * k; }
                var c = open ? tint : i == h.OverTab ? lit : board;
                UI.Panel(r, c, true);
                UI.Fill(new Rect(r.x, r.center.y, r.width, r.height / 2f), c);
                Big(r, Tool.Tabs[i].Name, 27f * k, i == 3 && !s.AtWar && !open ? dim : linen);
                if (!open && i == mine) UI.Fill(new Rect(r.center.x - 26f * k, r.yMax - 10f * k, 52f * k, 3f * k), gold);
            }
            UI.Fill(On(TabsFrom, 8f, TabsWide, 4f), tint);
            var ends = On(TabsFrom - 10f, -38f, TabsWide + 20f, 34f);
            Key(new Vector2(ends.x, ends.y), Controls.Say("Q", "LB"), 34f * k, false, true);
            Key(new Vector2(ends.xMax, ends.y), Controls.Say("E", "RB"), 34f * k);

            var tools = Tool.Tabs[h.Tab].Tools;
            for (int i = 0; i < tools.Length; i++) Card(s, h, tools[i], i, Button(h.Tab, i), tint, k);

            // What the tool does.
            int shown = h.Over >= 0 ? h.Over : h.Weapon == 0 ? h.Picked : -1;
            string name = null, what = null;
            if (shown >= 0) { name = Tool.All[shown].Name; what = Tool.All[shown].What; if (Controls.OnPad) what = what.Replace("Click ", "Press A on "); }
            else if (s.Find(h.Weapon, out var w)) { name = w.Kind == Kind.FirePot ? "Fire pots" : w.Kind.ToString(); what = "Point it, then " + Controls.Say("click", "A") + " to fire. " + Controls.Say("Right click", "B") + " puts it down"; }
            if (name == null) return;
            Big(On(924f, 28f, 280f, 44f), name, 34f * k, linen, TextAnchor.MiddleLeft);
            UI.NoteText(On(924f, 76f, 276f, 100f), what, Mathf.RoundToInt(20f * k), dim);
        }

        static void Card(SiegeState s, SiegeHand h, int tool, int place, Rect r, Color tint, float k)
        {
            var t = Tool.All[tool];
            bool on = h.Picked == tool && h.Weapon == 0, over = h.Over == tool, able = t.Price <= s.Gold[h.Side];
            int have = 0, most = 0;
            float wait = 0f;
            if (t.Act == Act.Machine)
            {
                most = Rules.Of((Kind)t.Which).Limit;
                foreach (var e in s.Engines) if (e.Side == h.Side && (int)e.Kind == t.Which && !e.Falling) have++;
                able &= have < most;
            }
            else if (t.Act == Act.Troop)
            {
                wait = s.AtWar ? s.Wait[h.Side * 3 + t.Which] : 0f;
                able &= SiegeHand.CanRecruit(s, h.Side, (Troop)t.Which) == Trouble.None || wait > 0f;
            }
            if (on) UI.Panel(new Rect(r.x - 3f * k, r.y - 3f * k, r.width + 6f * k, r.height + 6f * k), linen, true);
            UI.Panel(r, on ? tint : over ? lit : board, true);
            if (wait > 0f) UI.Fill(new Rect(r.x + 2f, r.y + 2f + (r.height - 4f) * (1f - wait), r.width - 4f, (r.height - 4f) * wait), new Color(0.05f, 0.03f, 0.015f, 0.62f));
            GameArt.SiegeIcon(tool, new Rect(r.x + 13f * k, r.y + 12f * k, r.width - 26f * k, 66f * k), able ? 1f : 0.42f);
            if (!Controls.OnPad) Key(new Vector2(r.x + 6f * k, r.y + 6f * k), Controls.Say((place + 1).ToString()), 26f * k, on);
            if (have > 0) Say(new Rect(r.xMax - 58f * k, r.y + 6f * k, 50f * k, 20f * k), have + "/" + most, 16f * k, have >= most ? bad : linen, TextAnchor.MiddleRight);
            Say(new Rect(r.x, r.y + 84f * k, r.width, 26f * k), t.Name, 20f * k, linen);
            var foot = new Rect(r.x, r.y + 111f * k, r.width, 22f * k);
            string instead = t.Act == Act.Mend ? "Half price" : t.Act == Act.Raze ? "Pays half" : t.Act == Act.Troop && !s.AtWar ? "Once at war" : null;
            if (instead != null) Say(foot, instead, 17f * k, on ? linen : dim);
            else Price(foot, t.Price, 20f * k, on && able ? Color.white : t.Price <= s.Gold[h.Side] ? gold : on ? Color.Lerp(bad, Color.white, 0.6f) : bad);
        }

        // ---------------------------------------------------------------- along the top

        /// <summary>The score is in the middle, from 18 to 82: see GameManager. Each king is on his own side of it, and his health shrinks towards him.</summary>
        static void King(SiegeState s, int side)
        {
            const float score = 310f + 20f, mid = 52f, high = 28f, face = 88f;
            float way = side == 0 ? -1f : 1f, wide = Mathf.Clamp(UI.W / 2f - score - face - 36f, 120f, 430f), health = Mathf.Clamp01(s.King(side));
            float near = UI.W / 2f + way * score, far = near + way * wide;
            var bar = new Rect(Mathf.Min(near, far), mid - high / 2f, wide, high);
            var c = sides[side];
            UI.Panel(new Rect(bar.x - 4f, bar.y - 4f, bar.width + 8f, bar.height + 8f), oak, true);
            float filled = wide * health;
            if (health < 0.3f) c = Color.Lerp(c, Color.white, 0.35f * UI.Pulse(9f));
            if (filled > 1f) UI.Panel(new Rect(side == 0 ? bar.x : bar.xMax - filled, bar.y, filled, bar.height), c, true);

            var at = new Vector2(far + way * (face / 2f + 12f), mid);
            if (faces[side] == null) faces[side] = Resources.Load<Texture2D>("CastleSiege/King" + side);
            UI.Circle(at, face / 2f + 3f, oak);
            UI.Circle(at, face / 2f, sides[side]);
            if (faces[side] != null) UI.Image(new Rect(at.x - face / 2f + 5f, at.y - face / 2f + 5f, face - 10f, face - 10f), faces[side]);
        }

        static void Clock(SiegeState s)
        {
            bool truce = !s.AtWar;
            int left = Mathf.Max(0, Mathf.CeilToInt(truce ? Rules.Truce - s.Time : s.TimeLeft));
            var r = new Rect(UI.W / 2f - 85f, 94f, 170f, 78f);
            Boards(r, 3f);
            var c = !truce && left <= 10 ? Color.Lerp(sides[0], linen, UI.Pulse(8f)) : linen;
            Big(truce ? new Rect(r.x, r.y + 2f, r.width, 52f) : r, $"{left / 60}:{left % 60:00}", truce ? 46f : 52f, c);
            if (truce) Say(new Rect(r.x, r.y + 50f, r.width, 22f), "Truce", 18f, gold);
        }

        static void Wind(SiegeState s)
        {
            var r = new Rect(UI.W / 2f - 100f, 184f, 200f, 36f);
            UI.Panel(r, oak, true);
            Say(new Rect(r.x + 22f, r.y, 60f, r.height), "Wind", 18f, dim, TextAnchor.MiddleLeft);
            float mid = r.x + 128f, y = r.center.y, k = Mathf.Clamp(s.Wind / 1.6f, -1f, 1f), length = 34f + 56f * Mathf.Abs(k);
            if (Mathf.Abs(k) < 0.08f) { UI.Circle(new Vector2(mid, y), 5f, linen); return; }
            float way = Mathf.Sign(k);
            UI.Fill(new Rect(way > 0f ? mid - length / 2f : mid - length / 2f + 14f, y - 2.5f, length - 14f, 5f), linen);
            var keep = GUI.matrix;
            GUIUtility.RotateAroundPivot(way * 90f, new Vector2(mid + way * (length / 2f - 8f), y) * UI.Scale);
            UI.Triangle(new Rect(mid + way * (length / 2f - 8f) - 10f, y - 8f, 20f, 16f), linen);
            GUI.matrix = keep;
        }

        /// <summary>Lettering straight on the picture, with some dark behind it.</summary>
        static void Shout(string text, float size, float alpha)
        {
            var r = new Rect(UI.W / 2f - 800f, 236f, 1600f, 90f);
            float wide = UI.MeasureFilm(text, Mathf.RoundToInt(size), true);
            UI.Glow(new Rect(r.center.x - wide * 0.8f, r.y - 30f, wide * 1.6f, r.height + 60f), UI.Alpha(oak, 0.6f * alpha));
            Big(new Rect(r.x, r.y + 4f, r.width, r.height), text, size, UI.Alpha(oak, alpha));
            Big(r, text, size, UI.Alpha(linen, alpha));
        }

        static void News(SiegeState s)
        {
            float t = s.Time, left = Rules.Truce - t, since = -left, rush = t - (Rules.Length - Rules.Rush);
            float Fade(float now, float length) => Mathf.Clamp01((length - now) * 2f);
            if (t < 5f) Shout("Build your castle", 52f, Fade(t, 5f));
            else if (left > 0f && left <= 6f) Shout("War in " + Mathf.CeilToInt(left), 64f, 1f);
            else if (since >= 0f && since < 2.6f) Shout("To war!", 84f, Fade(since, 2.6f));
            else if (rush > 0f && rush < 4f) Shout("Last stand: twice the gold, faster weapons", 52f, Fade(rush, 4f));
        }

        // ---------------------------------------------------------------- on the battlefield

        /// <summary>Words on a piece of oak. Their middle is at `at`, or their left end. A price goes first, after a coin.</summary>
        static void Tag(Vector2 at, int size, float alpha, bool middle, (int Gold, Color Color)? price, params (string Text, Color Color)[] words)
        {
            float gap = size * 0.45f, wide = 0f, high = size + 20f;
            string cost = price?.Gold.ToString();
            if (price.HasValue) wide = size + 6f + UI.MeasureNote(cost, size);
            foreach (var w in words) if (w.Text != "") wide += (wide > 0f ? gap : 0f) + UI.MeasureNote(w.Text, size);
            float all = wide + size * 1.5f, x = middle ? at.x - all / 2f : at.x + all > UI.W - 12f ? at.x - all - 76f : at.x;
            var r = new Rect(Mathf.Clamp(x, 12f, Mathf.Max(12f, UI.W - 12f - all)), Mathf.Max(8f, at.y - high / 2f), all, high);
            UI.Panel(r, UI.Alpha(oak, 0.94f * alpha), high < 44f);
            x = r.x + size * 0.75f;
            if (price.HasValue)
            {
                Coin(new Vector2(x + size / 2f, r.center.y), size);
                Say(new Rect(x + size + 6f, r.y, 200f, r.height), cost, size, UI.Alpha(price.Value.Color, alpha), TextAnchor.MiddleLeft);
                x += size + 6f + UI.MeasureNote(cost, size) + gap;
            }
            foreach (var w in words)
            {
                if (w.Text == "") continue;
                Say(new Rect(x, r.y, 900f, r.height), w.Text, size, UI.Alpha(w.Color, alpha), TextAnchor.MiddleLeft);
                x += UI.MeasureNote(w.Text, size) + gap;
            }
        }

        /// <summary>A small bar over something, 0 to 1.</summary>
        static void Small(Vector2 at, float wide, float t, Color c)
        {
            UI.Fill(new Rect(at.x - wide / 2f - 2f, at.y - 2f, wide + 4f, 10f), oak);
            UI.Fill(new Rect(at.x - wide / 2f, at.y, wide * Mathf.Clamp01(t), 6f), c);
        }

        static void Machines(SiegeState s, SiegeCamera cam, List<SiegeHand> hands)
        {
            float scale = cam.Scale, wide = Mathf.Clamp(1.7f * scale, 20f, 70f);
            foreach (var e in s.Engines)
            {
                if (e.Falling || e.Kind == Kind.King) continue;
                SiegeHand owner = null;
                foreach (var h in hands) if (h.Side == e.Side) owner = h;
                var top = cam.ToScreen(e.At + new Vector2(0f, 2.75f));
                if (e.Built < 1f) { Small(top, wide, e.Built, dim); continue; }
                if (e.Health < 0.99f) Small(top, wide, e.Health, e.Health < 0.4f ? bad : good);
                if (owner == null || !Rules.Of(e.Kind).Aimed) continue;
                // Ready weapons have a light on; the others show how long it takes.
                var foot = cam.ToScreen(e.At + new Vector2(0f, -0.22f));
                bool held = owner.Weapon == e.Id, near = owner.Near == e.Id;
                if (e.Reload > 0f) Small(foot, wide, 1f - e.Reload, warn);
                else if (s.AtWar) UI.Circle(foot + new Vector2(0f, 2f), 5f + 1.5f * UI.Pulse(5f), good);
                if (held || near)
                {
                    var middle = cam.ToScreen(e.Middle + new Vector2(0f, 0.3f));
                    float half = 1.55f * scale;
                    UI.Corners(new Rect(middle.x - half, middle.y - half, half * 2f, half * 2f), held ? gold : Color.white);
                    if (near) Tag(top + new Vector2(0f, -30f), 18, 1f, true, null, (Controls.OnPad ? s.AtWar ? "Hold A and move to aim, or press it" : "A to aim" : Controls.Say(s.AtWar ? "Hold and drag to aim, or click" : "Click to aim"), linen));
                }
            }
            foreach (var m in s.Men)
                if (m.Health < 0.99f) Small(cam.ToScreen(m.At + new Vector2(0f, m.Kind == Troop.Ram ? 2.9f : 2.35f)), Mathf.Clamp((m.Kind == Troop.Ram ? 2f : 0.9f) * scale, 12f, 60f), m.Health, Color.Lerp(Make.PlayerColors[m.Side], Color.white, 0.25f));
        }

        /// <summary>Dots along the way a shot will go. They fade out: the rest is up to the player.</summary>
        static void Way(SiegeCamera cam, List<Vector2> path, float seen, Color c, float radius)
        {
            float far = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                far += (path[i] - path[i - 1]).magnitude;
                float a = Mathf.Clamp01((seen - far) / (seen * 0.45f));
                if (a <= 0f) return;
                UI.Circle(cam.ToScreen(path[i], -0.7f), radius * (0.6f + 0.4f * a), UI.Alpha(c, c.a * a));
            }
        }

        static void Hand(SiegeState s, SiegeCamera cam, SiegeHand h)
        {
            var c = Make.PlayerColors[h.Side];
            float scale = cam.Scale;
            var by = h.OnScreen + new Vector2(38f, -14f);
            if (h.Weapon != 0)
            {
                if (h.LastPath != null) Way(cam, h.LastPath, 1000f, new Color(1f, 1f, 1f, 0.22f), 3f);
                Way(cam, h.Path, 46f, new Color(1f, 0.95f, 0.75f, 0.95f), 5f);
            }
            else if (h.Tool.Act == Act.Wall && h.Over < 0)
            {
                if (h.Hovering || h.Dragging)
                {
                    var from = cam.ToScreen(h.Spot(h.From.x, h.From.y));
                    UI.Circle(from, 0.34f * scale, UI.Alpha(Color.white, 0.9f));
                    UI.Circle(from, 0.24f * scale, UI.Alpha(c, 1f));
                }
                if (h.Dragging)
                {
                    foreach (var p in h.Plan) UI.Circle(cam.ToScreen(h.Spot(p.C1, p.R1)), 0.2f * scale, UI.Alpha(Color.white, 0.85f));
                    Verdict(h, by);
                }
            }
            else if (h.Tool.Act == Act.Machine && h.Hovering)
            {
                var at = cam.ToScreen((h.Spot(h.Cell.x, h.Cell.y) + h.Spot(h.Cell.x + 1, h.Cell.y)) / 2f + new Vector2(0f, 1.15f));
                float half = 0.95f * scale;
                GameArt.SiegeIcon(h.Picked, new Rect(at.x - half, at.y - half, half * 2f, half * 2f), 0.85f);
                Verdict(h, by);
            }
            else if (h.Tool.Act == Act.Mend && h.Hovering) Tag(by, 22, 1f, false, (h.Price, h.Price <= h.Gold ? gold : bad), ("Repair", linen));
            else if (h.Tool.Act == Act.Raze && h.Hovering) Tag(by, 22, 1f, false, (-h.Price, gold), ("back", linen));

            float said = (Time.unscaledTime - h.SaidAt) / 1.3f;
            if (said < 1f) Tag(h.OnScreen + new Vector2(0f, -66f - 14f * said), 24, Mathf.Clamp01((1f - said) * 3f), true, null, (h.Said, bad));

            if (!h.NeedsCursor) return;
            float r = h.Dragging || h.Weapon != 0 ? 11f : 14f;
            UI.Circle(h.OnScreen, r + 3f, new Color(0f, 0f, 0f, 0.6f));
            UI.Circle(h.OnScreen, r, Color.white);
            UI.Circle(h.OnScreen, r - 4f, c);
        }

        /// <summary>The price of a plan, and whether it will hold.</summary>
        static void Verdict(SiegeHand h, Vector2 at)
        {
            if (h.Plan.Count == 0 && h.Tool.Act == Act.Wall && h.Trouble == Trouble.None) return;
            if (h.Trouble != Trouble.None && h.Trouble != Trouble.NoGold) { Tag(at, 22, 1f, false, null, (SiegeHand.Why(h.Trouble), bad)); return; }
            // Below 0: still working it out.
            var holds = h.Strain > 1f ? ("Will break: needs a support", bad) : h.Strain > 0.8f ? ("Shaky", warn) : h.Strain >= 0f ? ("Holds", good) : ("", good);
            Tag(at, 22, 1f, false, (h.Price, h.Trouble == Trouble.NoGold ? bad : gold), holds);
        }

        // ----------------------------------------------------------------

        public static void Draw(SiegeState s, SiegeCamera cam, List<SiegeHand> hands)
        {
            if (s.Map < 0 || Event.current.type != EventType.Repaint) return;
            Machines(s, cam, hands);
            for (int side = 0; side < 2; side++) King(s, side);
            Clock(s);
            Wind(s);
            News(s);
            foreach (var h in hands) Bar(s, h);
            foreach (var h in hands) Hand(s, cam, h);
        }
    }
}
