using System.Collections.Generic;
using Split.Sim;
using UnityEngine;

namespace Split
{
    /// <summary>Everything flat: whose turn it is, what they can do, what things are worth, and the pages before and after the dungeon.</summary>
    public sealed class SplitHud
    {
        static Color Hex(int c) => SplitLook.Hex(c);
        static readonly Color ink = Hex(0x101815), ink2 = Hex(0x1b2622), line = Hex(0x38483f), bone = Hex(0xf1e8d4), dim = Hex(0xa9b3a4), gold = Hex(0xf5bb3d), red = Hex(0xe2493a), blue = Hex(0x4f97ec), bad = Hex(0xff7a62), good = Hex(0xa6dc7c), orange = Hex(0xffa24a), dark = Hex(0x0b0807);
        static readonly Color[] hue = { red, blue, Hex(0x8d877c) };

        /// <summary>Buttons: 0 to 5 what can be done, End the end of the turn. Board: on something, but not on a button.</summary>
        public const int None = -1, Board = -2, End = 6;
        static Rect Bar => new Rect(UI.W / 2f - 466f, 922f, 932f, 141f);
        static Rect Slot(int i) => new Rect(Bar.x + 283f + i * 84f + (i > 2 ? 13f : 0f), Bar.y + 46f, 77f, 77f);
        static Rect Done => new Rect(Bar.xMax - 130f, Bar.y + 12f, 118f, 111f);

        public static int Under(Vector2 p)
        {
            if (!Bar.Contains(p)) return None;
            for (int i = 0; i < 6; i++) if (Slot(i).Contains(p)) return i;
            return Done.Contains(p) ? End : Board;
        }

        static readonly Dictionary<Kind, Act[]> deeds = new Dictionary<Kind, Act[]>();
        /// <summary>What the six buttons are for them.</summary>
        public static Act[] Deeds(Unit u)
        {
            if (deeds.TryGetValue(u.Kind, out var all)) return all;
            var l = new List<Act>(u.Kit);
            l.AddRange(Deed.Extra);
            return deeds[u.Kind] = l.ToArray();
        }

        /// <summary>Who plays here, or -1.</summary>
        readonly int me;
        float bar;
        public SplitHud(int me) { this.me = me; }

        public static string Called(int side, int me) => side == me ? "You" : Make.PlayerName(side);

        // ------------------------------------------------------------ bits

        static void Words(Rect r, string text, int size, Color c, int weight = 0, TextAnchor align = TextAnchor.MiddleLeft) => UI.Tome(r, text, size, c, weight, align);
        static void Shaded(Rect r, string text, int size, Color c, int weight = 1, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var k = UI.Alpha(Color.black, 0.7f * c.a);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; UI.Tome(new Rect(r.x + Mathf.Cos(a) * 2f, r.y + 1.5f + Mathf.Sin(a) * 2f, r.width, r.height), text, size, k, weight, align); }
            UI.Tome(r, text, size, c, weight, align);
        }
        static void Board_(Rect r, Color under, float a = 1f)
        {
            UI.Panel(r, UI.Alpha(under, under.a * a), true);
            UI.Panel(new Rect(r.x, r.y, r.width, r.height - 5f), UI.Alpha(ink, a), true);
        }
        static string Wrapped(string text, int size, float width)
        {
            string all = "", now = "";
            foreach (string w in text.Split(' '))
            {
                string next = now == "" ? w : now + " " + w;
                if (now != "" && UI.MeasureTome(next, size) > width) { all += now + "\n"; now = w; }
                else now = next;
            }
            return all + now;
        }
        /// <summary>Several lines from the top down. Tells how far down it got.</summary>
        static float Lines(Rect r, string text, int size, Color c, float step, TextAnchor align = TextAnchor.MiddleLeft)
        {
            float y = r.y;
            foreach (string l in Wrapped(text, size, r.width).Split('\n')) { Words(new Rect(r.x, y, r.width, step), l, size, c, 0, align); y += step; }
            return y;
        }

        // ------------------------------------------------------------ in the dungeon

        public void Update(SplitHand hand, float dt) => bar = Mathf.MoveTowards(bar, hand.Turn ? 1f : 0f, dt * 5f);

        public void Draw(Match m, SplitView view, SplitHand hand)
        {
            var g = m.Game;
            if (g == null) return;
            foreach (var f in view.Figures) if (!f.Gone && (f.Hp > 0 || f.Side < 2)) Tag(view, f);
            foreach (var w in view.Words) Float(view, w);
            Scores(view);
            if (view.Order.Count > 0) Faces(view);
            if (view.Rolled != null) Roll(view);
            if (bar > 0f && me >= 0) Actions(m, g, view, hand);
            Waiting(g, view, hand);
            if (view.Card > 0) Card(view);
            if (hand.Tip != null) Tips(hand.Tip, hand);
            if (m.Phase == Phase.Over && view.Settled) Sheet(m, g, hand);
            if (hand.NeedsCursor) Cursor(hand.Cursor);
        }

        static void Cursor(Vector2 at) { UI.Circle(at, 9f, UI.Alpha(Color.black, 0.75f)); UI.Circle(at, 6.5f, bone); }

        static void Tag(SplitView view, Figure f)
        {
            if (!f.Up && f.Carry == 0) return;
            var p = view.OnHud(f.Top(0.32f));
            if (f.Hp > 0)
            {
                UI.Fill(new Rect(p.x - 26f, p.y - 4f, 52f, 8f), UI.Alpha(Hex(0x0c0f0e), 0.85f));
                UI.Fill(new Rect(p.x - 25f, p.y - 3f, 50f * f.Hp / f.Max, 6f), f.Side == 2 ? Hex(0xd8cfb8) : hue[f.Side]);
            }
            if (f.Carry > 0) Shaded(new Rect(p.x - 60f, p.y - 29f, 120f, 24f), f.Carry.ToString(), 21, Hex(0xffd36b));
        }

        static void Float(SplitView view, Word w)
        {
            var p = view.OnHud(w.At + Vector3.up * (1.1f * (1f - (1f - w.T) * (1f - w.T))));
            float a = Mathf.Clamp01((1f - w.T) * 3f);
            var (size, c, weight) = w.Like switch
            {
                Say.Hurt => (36, Hex(0xff8a72), 1), Say.Big => (53, Hex(0xff5b40), 1), Say.Heal => (36, Hex(0xb9f08c), 1), Say.Gold => (34, Hex(0xffd36b), 1),
                Say.Miss => (29, Hex(0xcfd6cb), 1), Say.Roar => (56, Hex(0xffb43a), 2), _ => (29, bone, 1),
            };
            Shaded(new Rect(p.x - 300f, p.y - 40f, 600f, 80f), w.Text, size, UI.Alpha(c, a), weight);
        }

        void Scores(SplitView view)
        {
            for (int s = 0; s < 2; s++)
            {
                int carried = 0;
                foreach (var f in view.Figures) if (f.Side == s) carried += f.Carry;
                string name = Called(s, me), bank = view.Bank[s].ToString(), more = carried > 0 ? "+" + carried : "";
                float n = UI.MeasureTome(name, 22, 1), b = UI.MeasureTome(bank, 39, 1), wide = 18f + n + 12f + b + 62f;
                var r = new Rect(s == 0 ? 20f : UI.W - 20f - wide, 17f, wide, 58f);
                Board_(r, hue[s]);
                float Put(float at, float w) => s == 0 ? r.x + at : r.xMax - at - w;
                var side = s == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
                Words(new Rect(Put(18f, n + 4f), r.y + 2f, n + 4f, 50f), name, 22, bone, 1, side);
                Words(new Rect(Put(30f + n, b + 4f), r.y, b + 4f, 50f), bank, 39, gold, 1, side);
                Words(new Rect(Put(39f + n + b, 60f), r.y + 2f, 60f, 50f), more, 22, Hex(0xffd98a), 0, side);
            }
        }

        static void Face(Rect r, Kind kind, int side, float a = 1f)
        {
            UI.Fill(r, UI.Alpha(Hex(side == 0 ? 0x3a1715 : side == 1 ? 0x17273f : 0x25241f), a));
            UI.Image(r, SplitLook.Face(kind, side), UI.Alpha(Color.white, a));
        }

        void Faces(SplitView view)
        {
            var all = new List<Figure>();
            foreach (int id in view.Order) { var f = view.Find(id); if (f != null && (f.Side < 2 || f.Hp > 0)) all.Add(f); }
            if (all.Count == 0) return;
            float wide = -5f;
            foreach (var f in all) wide += (f.Id == view.TurnOf ? 72f : 53f) + 5f;
            float x = UI.W / 2f - wide / 2f;
            var room = Room.All[Mathf.Max(0, view.Room)];
            int round = Mathf.Min(view.Round, room.Rounds);
            bool last = round >= room.Rounds;
            string say = last ? "Last round" : $"Round {round} of {room.Rounds}";
            float w = UI.MeasureTome(say, 20, last ? 1 : 0) + 30f;
            UI.Panel(new Rect(x - 14f - w, 25f, w, 33f), ink, true);
            Words(new Rect(x - 14f - w, 25f, w, 31f), say, 20, last ? bad : dim, last ? 1 : 0, TextAnchor.MiddleCenter);
            foreach (var f in all)
            {
                bool on = f.Id == view.TurnOf, gone = !f.Up;
                var r = new Rect(x, 14f, on ? 72f : 53f, on ? 84f : 62f);
                float a = gone ? 0.3f : on ? 1f : 0.88f;
                if (on) UI.Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), bone);
                Face(new Rect(r.x, r.y, r.width, r.height - 5f), f.Kind, f.Side, a);
                float hurt = 1f - (float)Mathf.Max(0, f.Hp) / f.Max;
                UI.Fill(new Rect(r.x, r.yMax - 5f - (r.height - 5f) * hurt, r.width, (r.height - 5f) * hurt), UI.Alpha(Hex(0xa8140c), 0.69f * a));
                UI.Fill(new Rect(r.x, r.yMax - 5f, r.width, 5f), UI.Alpha(hue[f.Side], a));
                x += r.width + 5f;
            }
        }

        static void Roll(SplitView view)
        {
            var e = view.Rolled;
            var p = view.OnHud(view.RolledAt);
            float y = Mathf.Max(180f, p.y - 89f);
            string big, small; Color c; int size = 38, weight = 1;
            if (e.What == Ev.Creak) { big = ((int)e.A).ToString(); c = e.C > 0.5f ? bad : Hex(0xb9f08c); small = e.C > 0.5f ? "It wakes up" : $"It wakes on {(int)e.B} or less"; }
            else
            {
                int die = (int)e.B, plus = (int)e.D;
                bool ok = e.F > 0.5f, crit = e.F > 1.5f;
                big = crit ? "Twenty!" : die == 1 ? "A one" : ok ? "Yes" : "No";
                c = crit ? Hex(0xffd36b) : ok ? Hex(0xb9f08c) : bad;
                if (crit) { size = 53; weight = 2; }
                small = $"{die} {(plus < 0 ? "− " + -plus : "+ " + plus)} = {die + plus}, needs {(int)e.E}";
            }
            Shaded(new Rect(p.x - 300f, y - 50f, 600f, 60f), big, size, c, weight);
            Shaded(new Rect(p.x - 300f, y + 4f, 600f, 34f), small, 24, bone);
        }

        void Actions(Match m, Game g, SplitView view, SplitHand hand)
        {
            var u = g.Now;
            if (u == null || u.Side != me) { if (!hand.Turn) return; u = g.Find(view.TurnOf); if (u == null || u.Side != me) return; }
            float down = (1f - bar) * (1f - bar) * 190f;
            Rect Low(Rect r) => new Rect(r.x, r.y + down, r.width, r.height);
            int hp = view.Find(u.Id)?.Hp ?? u.Hp;
            var b = Low(Bar);
            Board_(b, hue[me]);
            Face(new Rect(b.x + 12f, b.y + 13f, 94f, 108f), u.Kind, me);
            Words(new Rect(b.x + 119f, b.y + 22f, 150f, 34f), u.Name, 30, bone, 1);
            Words(new Rect(b.x + 119f, b.y + 55f, 150f, 24f), $"{hp} of {u.Max}", 19, dim);
            UI.Panel(new Rect(b.x + 119f, b.y + 86f, 134f, 11f), Hex(0x050807), true);
            if (hp > 0) UI.Panel(new Rect(b.x + 119f, b.y + 86f, Mathf.Max(11f, 134f * hp / u.Max), 11f), hue[me], true);

            float x = b.x + 283f, y = b.y + 12f;
            UI.Panel(new Rect(x, y + 7f, 154f, 11f), Hex(0x050807), true);
            float legs = Mathf.Clamp01((float)(u.Left / u.Is.Speed));
            if (legs > 0.02f) UI.Panel(new Rect(x, y + 7f, Mathf.Max(11f, 154f * legs), 11f), bone, true);
            Words(new Rect(x + 162f, y, 80f, 24f), u.Held != 0 ? "Stuck" : $"{u.Left:0.0} m", 19, bone, 1);
            float a = u.Act ? 1f : 0.3f;
            UI.Circle(new Vector2(x + 251f, y + 13f), 8.5f, UI.Alpha(good, a));
            Words(new Rect(x + 267f, y, 70f, 24f), "Action", 19, UI.Alpha(dim, u.Act ? 1f : 0.6f));
            a = u.Bonus ? 1f : 0.3f;
            UI.Triangle(new Rect(x + 340f, y + 4f, 19f, 16f), UI.Alpha(orange, a));
            Words(new Rect(x + 367f, y, 70f, 24f), "Bonus", 19, UI.Alpha(dim, u.Bonus ? 1f : 0.6f));

            var all = Deeds(u);
            for (int i = 0; i < 6; i++)
            {
                var r = Low(Slot(i));
                var d = Deed.Of(all[i]);
                bool can = hand.Mine && g.Can(u, all[i]), on = hand.Mode == all[i];
                float k = can ? 1f : hand.Turn && !hand.Mine && g.Can(u, all[i]) ? 0.6f : 0.32f;
                UI.Panel(r, UI.Alpha(line, k), true);
                UI.Panel(new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3f, r.height - 3f), on ? bone : can && hand.Over == i ? Hex(0x2a3a33) : ink2, true);
                UI.Image(new Rect(r.x + 16f, r.y + 15f, 45f, 45f), SplitLook.Icon(all[i]), UI.Alpha(on ? ink : bone, k));
                if (!hand.NeedsCursor) Words(new Rect(r.x + 7f, r.y + 2f, 20f, 20f), (i + 1).ToString(), 17, UI.Alpha(on ? Hex(0x4a5a50) : dim, k));
                if (d.Uses > 0) Words(new Rect(r.xMax - 27f, r.y + 2f, 20f, 20f), g.Uses(u, all[i]).ToString(), 17, UI.Alpha(on ? Hex(0x4a5a50) : gold, k), 0, TextAnchor.MiddleRight);
                UI.Fill(new Rect(r.x + 10f, r.yMax - 10f, r.width - 20f, 4f), UI.Alpha(d.Bonus ? orange : good, k));
            }
            var end = Low(Done);
            float lit = hand.Mine ? 1f : 0.45f;
            UI.Panel(end, UI.Alpha(hand.Mine && hand.Over == End ? Hex(0xfff8e6) : bone, lit), true);
            Words(new Rect(end.x, end.y + 24f, end.width, 32f), "End turn", 24, ink, 1, TextAnchor.MiddleCenter);
            Words(new Rect(end.x, end.y + 56f, end.width, 24f), hand.NeedsCursor ? "Y" : Key("[Space]"), 18, Hex(0x4e5c54), 0, TextAnchor.MiddleCenter);
            if (m.Clock >= 0f) UI.Fill(new Rect(end.x, end.yMax - 6f, end.width * Mathf.Clamp01(m.Clock / Rules.Turn), 6f), red);

            if (hand.Hint == null || view.Card > 0 || hand.Tip != null && hand.Tip.Button >= 0) return;
            float w = UI.MeasureTome(hand.Hint, 22) + 36f;
            UI.Panel(new Rect(UI.W / 2f - w / 2f, 866f + down, w, 40f), UI.Alpha(ink, 0.9f), true);
            Words(new Rect(UI.W / 2f - w / 2f, 866f + down, w, 37f), hand.Hint, 22, bone, 0, TextAnchor.MiddleCenter);
        }

        static string Key(string key) => Controls.Say(key, "[Y]").Trim('[', ']');

        void Waiting(Game g, SplitView view, SplitHand hand)
        {
            var f = view.Find(view.TurnOf);
            if (f == null || hand.Turn || bar > 0f || g.Over && view.Settled) return;
            bool person = f.Side < 2 && (f.Side != 1 || !Bot.Active);
            string who = f.Name, what = (f.Side == 2 ? " moves." : person ? $" and {Called(f.Side, me)} {(f.Side == me ? "think" : "thinks")}." : " thinks.") + (me >= 0 ? $" Hold {(hand.NeedsCursor ? "Y" : Key("[Space]"))} to hurry" : "");
            if (person) what = $" thinks.{(me >= 0 ? $" Hold {(hand.NeedsCursor ? "Y" : Key("[Space]"))} to hurry" : "")}";
            float a = UI.MeasureTome(who, 22, 1), w = a + UI.MeasureTome(what, 22) + 44f;
            var r = new Rect(UI.W / 2f - w / 2f, 1000f, w, 49f);
            Board_(r, hue[f.Side]);
            Words(new Rect(r.x + 22f, r.y, a + 4f, 41f), who, 22, bone, 1);
            Words(new Rect(r.x + 22f + a, r.y, w, 41f), what, 22, dim);
        }

        void Card(SplitView view)
        {
            float all = view.Card == 1 ? 2.3f : 1.6f, a = Mathf.Min(1f, (all - view.CardLeft) * 3f) * Mathf.Clamp01(view.CardLeft * 3f);
            UI.Glow(new Rect(UI.W / 2f - 900f, 540f - 420f, 1800f, 840f), UI.Alpha(dark, 0.95f * a));
            UI.Glow(new Rect(UI.W / 2f - 900f, 540f - 420f, 1800f, 840f), UI.Alpha(dark, 0.7f * a));
            if (view.Card == 1)
            {
                var r = Room.All[Mathf.Max(0, view.Room)];
                Words(new Rect(0f, 440f, UI.W, 130f), r.Name, 125, UI.Alpha(bone, a), 2, TextAnchor.MiddleCenter);
                Words(new Rect(0f, 580f, UI.W, 40f), r.Say, 30, UI.Alpha(Hex(0xdccfae), a), 0, TextAnchor.MiddleCenter);
                return;
            }
            var e = view.Left;
            Words(new Rect(UI.W / 2f - 430f, 410f, 400f, 50f), $"{Called(0, me)} +{(int)e.B}", 38, UI.Alpha(Hex(0xff8472), a), 1, TextAnchor.MiddleRight);
            Words(new Rect(UI.W / 2f + 30f, 410f, 400f, 50f), $"{Called(1, me)} +{(int)e.C}", 38, UI.Alpha(Hex(0x84b9ff), a), 1);
            Words(new Rect(0f, 470f, UI.W, 130f), e.F > 0.5f ? "Out!" : "On we go", 125, UI.Alpha(bone, a), 2, TextAnchor.MiddleCenter);
        }

        static void Tips(Tip t, SplitHand hand)
        {
            const int size = 20, title = 24;
            const float step = 23f, most = 300f;
            var rows = new List<(string, Color)>();
            if (t.Gold != "") rows.Add((t.Gold, Hex(0xffd36b)));
            foreach (string l in t.Lines) foreach (string w in Wrapped(l, size, most).Split('\n')) rows.Add((w, dim));
            foreach (string l in t.Bad) foreach (string w in Wrapped(l, size, most).Split('\n')) rows.Add((w, bad));
            string percent = t.Percent >= 0 ? t.Percent + "%" : "";
            float side = percent != "" ? UI.MeasureTome(percent, 41, 1) + 18f : 0f, wide = UI.MeasureTome(t.Title, title, 1) + side;
            foreach (var (l, _) in rows) wide = Mathf.Max(wide, UI.MeasureTome(l, size));
            wide += 32f;
            float tall = 22f + (percent != "" ? 42f : 29f) + rows.Count * step;
            float x = hand.Cursor.x + 26f, y = hand.Cursor.y + 22f;
            if (t.Button >= 0) { var b = Slot(t.Button); x = b.x - 24f; y = b.y - 62f - tall; }
            else { if (x + wide > UI.W - 10f) x = hand.Cursor.x - wide - 19f; if (y + tall > 912f) y = hand.Cursor.y - tall - 17f; }
            var r = new Rect(Mathf.Clamp(x, 10f, UI.W - wide - 10f), Mathf.Max(10f, y), wide, tall);
            UI.Panel(new Rect(r.x - 3f, r.y + 2f, r.width + 6f, r.height + 6f), UI.Alpha(Color.black, 0.35f), true);
            UI.Panel(r, ink, true);
            float top = r.y + 8f;
            Words(new Rect(r.x + 16f, top, wide, percent != "" ? 42f : 29f), t.Title, title, bone, 1);
            if (percent != "") Words(new Rect(r.xMax - 176f, top - 1f, 160f, 42f), percent, 41, t.Percent >= 65 ? good : t.Percent >= 40 ? gold : bad, 1, TextAnchor.MiddleRight);
            top += percent != "" ? 44f : 31f;
            foreach (var (l, c) in rows) { Words(new Rect(r.x + 16f, top, wide, step), l, size, c); top += step; }
        }

        // ------------------------------------------------------------ afterwards

        void Sheet(Match m, Game g, SplitHand hand)
        {
            float a = Mathf.Clamp01((Rules.Sheet - m.Clock - 1.4f) * 3f);
            if (m.Clock < 0f || a <= 0f) return;
            UI.Fill(new Rect(0f, 0f, UI.W, UI.H), UI.Alpha(dark, 0.55f * a));
            var r = new Rect(UI.W / 2f - 516f, 235f, 1032f, 500f);
            UI.Panel(r, UI.Alpha(ink, a));
            int w = g.Winner;
            string say = w < 0 ? "Dead level" : w == me ? "You win" : me >= 0 && Bot.Active ? "The bot wins" : Make.PlayerName(w) + " wins";
            Words(new Rect(r.x, r.y + 28f, r.width, 100f), say, 94, UI.Alpha(w < 0 ? bone : hue[w], a), 2, TextAnchor.MiddleCenter);
            for (int s = 0; s < 2; s++)
            {
                float x = r.x + 41f + s * 498f, y = r.y + 152f, wide = 452f;
                Words(new Rect(x, y, wide, 44f), Called(s, me), 30, UI.Alpha(bone, a), 1);
                Words(new Rect(x, y, wide, 44f), g.Bank[s].ToString(), 41, UI.Alpha(gold, a), 1, TextAnchor.MiddleRight);
                UI.Fill(new Rect(x, y + 50f, wide, 5f), UI.Alpha(hue[s], a));
                var all = new List<Item>(g.Out[s]);
                all.Sort((p, q) => q.Value.CompareTo(p.Value));
                y += 66f;
                int rest = 0;
                for (int i = 0; i < all.Count; i++)
                {
                    if (i >= 6) { rest += all[i].Value; continue; }
                    Words(new Rect(x, y, wide - 50f, 32f), Names.Of(all[i].Name), 22, UI.Alpha(bone, a));
                    Words(new Rect(x, y, wide, 32f), all[i].Value.ToString(), 22, UI.Alpha(Hex(0xffd36b), a), 1, TextAnchor.MiddleRight);
                    y += 35f;
                }
                if (all.Count > 6)
                {
                    Words(new Rect(x, y, wide - 50f, 32f), all.Count == 7 ? "and one smaller thing" : $"and {all.Count - 6} smaller things", 22, UI.Alpha(dim, a));
                    Words(new Rect(x, y, wide, 32f), rest.ToString(), 22, UI.Alpha(dim, a), 0, TextAnchor.MiddleRight);
                }
            }
        }

        // ------------------------------------------------------------ before it

        static Rect Plate(Vector2 at) => new Rect(at.x - 80f, at.y + 7f, 160f, 74f);
        static Rect Under_ => new Rect(UI.W / 2f - Mathf.Min(1344f, UI.W - 40f) / 2f, 894f, Mathf.Min(1344f, UI.W - 40f), 162f);
        static Rect Start => new Rect(Under_.xMax - 233f, Under_.y + 53f, 211f, 56f);

        /// <summary>Which name the cursor is on, or None; and whether it's on the button.</summary>
        public static int OnPlate(Vector2 p, SplitPick pick) { for (int i = 0; i < Rules.Heroes; i++) if (Plate(pick.Foot(i)).Contains(p)) return i; return None; }
        public static bool OnStart(Vector2 p) => Start.Contains(p);

        public void Draw(Match m, SplitPick pick, int picks, SplitHand hand)
        {
            int side = Mathf.Max(0, me), left = Rules.Party - Match.Count(picks);
            bool waits = me >= 0 && m.Ready[me], online = !Bot.Active;
            Words(new Rect(0f, 30f, UI.W, 92f), "Split the Party", 91, bone, 2, TextAnchor.MiddleCenter);
            string say = me < 0 ? "They’re picking their heroes" : waits ? $"{Make.PlayerName(1 - me)} is still picking"
                : left > 0 ? $"Pick {(left == 3 ? "three heroes" : left == 2 ? "two more" : "one more")}. Whoever carries the most loot out wins." : "That’s a party. Whoever carries the most loot out wins.";
            Words(new Rect(0f, 124f, UI.W, 36f), say, 26, Hex(0xdccfae), 0, TextAnchor.MiddleCenter);
            if (m.Clock >= 0f) Words(new Rect(0f, 160f, UI.W, 30f), $"{Mathf.CeilToInt(m.Clock)} seconds{(me >= 0 && !waits && m.Ready[1 - me] ? $". {Make.PlayerName(1 - me)} is ready" : "")}", 22, m.Clock < 10f ? bad : dim, 0, TextAnchor.MiddleCenter);

            for (int i = 0; i < Rules.Heroes; i++)
            {
                var k = Breed.Of((Kind)i);
                var r = Plate(pick.Foot(i));
                bool on = (picks & 1 << i) != 0 && me >= 0;
                if (on) UI.Panel(r, hue[side], true); else if (pick.Over == i && me >= 0) UI.Panel(r, UI.Alpha(ink2, 0.9f), true);
                Words(new Rect(r.x, r.y + 6f, r.width, 36f), k.Name, 34, on ? Color.white : bone, 1, TextAnchor.MiddleCenter);
                Words(new Rect(r.x, r.y + 42f, r.width, 24f), k.Job, 21, on ? Color.white : dim, 0, TextAnchor.MiddleCenter);
                if (me < 0) for (int s = 0; s < 2; s++) if ((m.Picks[s] & 1 << i) != 0) UI.Circle(new Vector2(r.center.x + (s * 2 - 1) * 12f, r.yMax + 8f), 7f, hue[s]);
            }

            var b = Under_;
            UI.Panel(b, ink, true);
            var h = Breed.Of((Kind)pick.Shows);
            Words(new Rect(b.x + 22f, b.y + 32f, 300f, 36f), $"{h.Name}, {h.Job}", 31, bone, 1);
            Lines(new Rect(b.x + 22f, b.y + 74f, 280f, 80f), h.Line, 21, dim, 24f);
            float wide = (b.width - 330f - (me >= 0 ? 255f : 20f)) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var d = Deed.Of(h.Kit[i]);
                float x = b.x + 330f + i * wide;
                UI.Image(new Rect(x, b.y + 34f, 43f, 43f), SplitLook.Icon(h.Kit[i]), bone);
                Words(new Rect(x + 54f, b.y + 31f, wide, 28f), d.Name, 23, bone, 1);
                Lines(new Rect(x + 54f, b.y + 60f, wide - 72f, 100f), d.Text + (d.Uses > 0 ? $". {(d.Uses == 1 ? "Once" : "Twice")} a room" : ""), 19, dim, 21f);
            }
            if (me < 0) return;
            bool ok = left == 0 && !waits, lit = ok && OnStart(hand.Cursor);
            UI.Panel(Start, UI.Alpha(lit ? Hex(0xffd06a) : gold, ok ? 1f : 0.35f), true);
            Words(new Rect(Start.x, Start.y - 2f, Start.width, Start.height), waits ? "Waiting" : online ? "Ready" : "Into the dungeon", 23, Hex(0x241503), 1, TextAnchor.MiddleCenter);
            if (ok) Words(new Rect(Start.x, Start.yMax + 3f, Start.width, 24f), hand.NeedsCursor ? "Y" : Key("[Space]"), 18, dim, 0, TextAnchor.MiddleCenter);
            if (hand.NeedsCursor) Cursor(hand.Cursor);
        }
    }
}
