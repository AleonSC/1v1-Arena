using System;
using Picnic.Sim;
using UnityEngine;

namespace Picnic
{
    /// <summary>Everything of No Picnic that isn't on the lawn: labels on top, a shelf at the bottom, and what floats up between them.</summary>
    public sealed class PicnicHud
    {
        /// <summary>What At says: 0 to 5 something to build, from Sends on something to send, and the two buttons of a tower.</summary>
        public const int Sends = Rules.Guns, Better = Sends + Rules.Breeds, Away = Better + 1;
        const float CardWide = 94f, CardHigh = 110f, Gap = 6f, Edge = 14f, Purse = 150f, Between = 12f;
        const float Set = 6f * CardWide + 5f * Gap + 2f * Edge, All = 2f * Set + Purse + 2f * Between, High = CardHigh + 2f * Edge;

        static readonly string[] keys = { "1", "2", "3", "4", "5", "6", "Q", "W", "E", "R", "T", "Y" };
        static readonly string[] tools = Enum.GetNames(typeof(Tool)), pests = Enum.GetNames(typeof(Pest));

        /// <summary>Who plays here, or -1.</summary>
        readonly int who;
        readonly float[] bump = new float[2];
        string said = "";
        float saidFor;
        int hint;

        public PicnicHud(int who) { this.who = who; }

        static float Small => Mathf.Min(1f, (UI.W - 24f) / All);
        static Rect Shelf() { float k = Small; return new Rect((UI.W - All * k) * 0.5f, UI.H - 12f - High * k, All * k, High * k); }
        static Rect Card(int i)
        {
            float k = Small; var r = Shelf();
            float x = Edge + i % 6 * (CardWide + Gap) + (i < 6 ? 0f : Set + Purse + 2f * Between);
            return new Rect(r.x + x * k, r.y + Edge * k, CardWide * k, CardHigh * k);
        }

        /// <summary>The two buttons under a tower.</summary>
        static Rect Tag(PicnicView view, Tower t, int side, int which, out Rect all)
        {
            const float wide = 176f, high = 66f;
            bool one = t.What == Tool.Juice;
            float w = (one ? wide : 2f * wide + 8f) + 24f;
            var at = view.OnScreen(PicnicView.World(side, t.At) + Vector3.back * 0.6f);
            all = new Rect(Mathf.Clamp(at.x - w * 0.5f, 10f, UI.W - 10f - w), Mathf.Min(at.y + 8f, UI.H - 290f), w, high + 24f);
            return new Rect(all.x + 12f + (which == 1 && !one ? wide + 8f : 0f), all.y + 12f, wide, high);
        }

        /// <summary>The button at a place, or -1.</summary>
        public int At(Game g, PicnicView view, PicnicHand hand, Vector2 p)
        {
            for (int i = 0; i < 12; i++) if (Card(i).Contains(p)) return i;
            if (hand.Held != null)
            {
                if (hand.Held.What != Tool.Juice && Tag(view, hand.Held, hand.Side, 0, out _).Contains(p)) return Better;
                if (Tag(view, hand.Held, hand.Side, 1, out var all).Contains(p)) return Away;
                if (all.Contains(p)) return Away + 1; // between the two
            }
            return Shelf().Contains(p) ? Away + 1 : -1;
        }

        public void Say(string text, float lasts) { said = text; saidFor = lasts; }

        public void Happen(in Sim.Event e)
        {
            if (e.Kind == Ev.Taken) bump[0] = bump[1] = 1f;
            if (e.Kind == Ev.Late) Say("They can smell dessert. More are coming!", 4f);
        }

        public void Update(Game g, float dt)
        {
            for (int i = 0; i < 2; i++) bump[i] = Mathf.Max(0f, bump[i] - dt * 2f);
            if (saidFor > 0f) saidFor -= dt;
            if (who < 0 || g.Over) return;
            if (hint == 0 && g.Time > 0.5f) { hint++; Say(Controls.Say("Press 1, then click your lawn. The bugs follow the white thread.", "RB picks something to build, A puts it on your lawn. The bugs follow the white thread."), 6.5f); }
            else if (hint == 1 && g.Time > 14f) { hint++; Say(Controls.OnPad ? "Press A on a bug to slap it, and on what it drops to put that back." : "Click a bug to slap it. Click what it drops to put it back.", 6.5f); }
            else if (hint == 2 && g.Time > 30f) { hint++; Say((Controls.OnPad ? "The D-pad picks bugs, and up sends them." : "The cards on the right send bugs to your rival.") + " Each time, you get paid more.", 6.5f); }
        }

        // ---------------------------------------------------------------- drawing

        /// <summary>A piece of paper with a pencil line round it.</summary>
        static void Sheet(Rect r, Color c)
        {
            UI.Panel(new Rect(r.x - 2.5f, r.y - 2.5f, r.width + 5f, r.height + 5f), UI.Alpha(PicnicLook.Ink, 0.62f));
            UI.Panel(r, c);
        }

        /// <summary>A cube of sugar, seen from a bit above.</summary>
        static void Cube(Vector2 middle, float size, float alpha = 1f)
        {
            var r = new Rect(middle.x - size * 0.5f, middle.y - size * 0.5f, size, size);
            UI.Fill(new Rect(r.x - size * 0.09f, r.y - size * 0.09f, size * 1.18f, size * 1.18f), UI.Alpha(PicnicLook.Hex(0xb7a78a), alpha));
            UI.Fill(r, UI.Alpha(PicnicLook.Hex(0xcfc4ae), alpha));
            UI.Fill(new Rect(r.x, r.y, size * 0.84f, size * 0.84f), UI.Alpha(Color.white, alpha));
        }

        /// <summary>So much sugar, in the middle of r.</summary>
        static void Sugar(Rect r, string text, int size, Color c, float edge = 0f)
        {
            float cube = size * 0.68f, wide = PicnicType.Wide(text, size, true) + cube + size * 0.34f, x = r.center.x - wide * 0.5f;
            Cube(new Vector2(x + cube * 0.5f, r.center.y), cube, c.a);
            PicnicType.Write(new Rect(x + cube + size * 0.34f, r.y, wide, r.height), text, size, true, c, TextAnchor.MiddleLeft, edge);
        }

        public void Draw(Game g, PicnicView view, PicnicHand hand, bool going)
        {
            foreach (var m in view.Marks)
            {
                var at = view.OnScreen(m.At + Vector3.up * (m.Age * 0.9f));
                var c = UI.Alpha(m.Color, Mathf.Clamp01((1.1f - m.Age) * 4f));
                var r = new Rect(at.x - 200f, at.y - 30f, 400f, 60f);
                if (m.Sugar) Sugar(r, m.Text, 24, c, 3f); else PicnicType.Write(r, m.Text, 36, true, c, TextAnchor.MiddleCenter, 3.5f);
            }
            for (int s = 0; s < 2; s++) Label(g, s);
            if (!g.Over) Clock(g, going);
            if (hand != null && !g.Over) Shelf(g, hand);
            if (hand != null && hand.Held != null) Tags(g, view, hand);
            bool no = hand != null && hand.SaidFor > 0f;
            if (!g.Over && (no || saidFor > 0f) && going) Note(no ? hand.Said : said);
            if (hand != null && hand.OnStick && going && !g.Over) Pointer(hand.Cursor);
        }

        void Label(Game g, int s)
        {
            string name = s == who ? "You" : s == 0 ? "Red" : "Blue", left = g.Sides[s].Left.ToString();
            float wide = 78f + PicnicType.Wide(left, 36, true) + 16f + PicnicType.Wide(name, 21, false) + 22f, down = Mathf.Sin(bump[s] * Mathf.PI) * 9f;
            var r = new Rect(s == 0 ? 22f : UI.W - 22f - wide, -14f + down, wide, 74f);
            Sheet(r, PicnicLook.Label[s]);
            var c = PicnicLook.Hex(0xfff6e6);
            float y = r.y + 14f, x = s == 0 ? r.x + 14f : r.xMax - 14f - 52f;
            UI.Image(new Rect(x, y + 4f, 52f, 52f), PicnicLook.Picture("Sandwich"));
            var t = new Rect(s == 0 ? r.x + 78f : r.x, y, r.width - 78f, 60f);
            PicnicType.Write(t, left, 36, true, c, s == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            float over = PicnicType.Wide(left, 36, true) + 16f;
            PicnicType.Write(new Rect(t.x + (s == 0 ? over : 0f), y + 2f, t.width - over, 60f), name, 21, false, c, s == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
        }

        static void Clock(Game g, bool going)
        {
            float left = Mathf.Max(0f, Rules.Seconds - g.Time);
            string text = g.Time >= Rules.Seconds ? "Next one" : $"{(int)(left / 60f)}:{(int)(left % 60f):00}";
            float wide = Mathf.Max(138f, PicnicType.Wide(text, 31, true) + 44f);
            var r = new Rect((UI.W - wide) * 0.5f, -14f, wide, 70f);
            Sheet(r, PicnicLook.Cloth);
            PicnicType.Write(new Rect(r.x, 0f, r.width, 56f), text, 31, true, left < 20f && going ? PicnicLook.Red : PicnicLook.Ink);
        }

        static void Note(string text)
        {
            float wide = PicnicType.Wide(text, 21, false) + 40f;
            var r = new Rect((UI.W - wide) * 0.5f, 78f, wide, 44f);
            UI.Panel(r, PicnicLook.Ink);
            PicnicType.Write(r, text, 21, false, PicnicLook.Hex(0xfbf1dc));
        }

        static void Pointer(Vector2 at)
        {
            UI.Circle(at, 15f, PicnicLook.Ink);
            UI.Circle(at, 11.5f, PicnicLook.Hex(0xfff6df));
            UI.Circle(at, 4f, PicnicLook.Red);
        }

        void Shelf(Game g, PicnicHand hand)
        {
            float k = Small;
            int S(float size) => Mathf.Max(8, Mathf.RoundToInt(size * k));
            var r = Shelf();
            var me = g.Sides[hand.Side];
            Sheet(new Rect(r.x, r.y, Set * k, r.height), PicnicLook.Cloth);
            Sheet(new Rect(r.x + (Set + Between) * k, r.y, Purse * k, r.height), PicnicLook.Cloth);
            Sheet(new Rect(r.x + (Set + Purse + 2f * Between) * k, r.y, Set * k, r.height), PicnicLook.Cloth);

            int tip = hand.Button >= 0 && hand.Button < 12 ? hand.Button : -1;
            for (int i = 0; i < 12; i++)
            {
                bool send = i >= Sends, picked = send ? hand.OnStick && hand.Sending == i - Sends : hand.Building == i;
                int cost = send ? Rules.Of((Pest)(i - Sends)).Cost : Rules.Of((Tool)i).Cost;
                var can = send ? g.CanSend(hand.Side, (Pest)(i - Sends)) : me.Sugar < cost ? Answer.NoSugar : Answer.Done;
                float a = can == Answer.Later ? 0.25f : can == Answer.NoSugar ? 0.42f : 1f;
                var c = Card(i);
                if (picked) c.y -= 8f * k; else if (hand.Button == i) c.y -= 4f * k;
                UI.Panel(c, picked ? UI.Alpha(PicnicLook.Gold, Mathf.Max(a, 0.6f)) : UI.Alpha(send ? PicnicLook.Leaf : PicnicLook.Card, a), true);
                UI.Image(new Rect(c.x + 6f * k, c.y, 82f * k, 82f * k), PicnicLook.Picture(send ? pests[i - Sends] : tools[i]), a);
                if (!hand.OnStick) PicnicType.Write(new Rect(c.x + 8f * k, c.y + 4f * k, 60f * k, 20f * k), Controls.Say(keys[i]), S(17f), false, UI.Alpha(PicnicLook.Dim, a), TextAnchor.UpperLeft);
                if (send && Rules.Of((Pest)(i - Sends)).Pays > 0) PicnicType.Write(new Rect(c.x, c.y + 4f * k, c.width - 7f * k, 20f * k), "+" + Rules.Of((Pest)(i - Sends)).Pays, S(16f), false, UI.Alpha(PicnicLook.Green, a), TextAnchor.UpperRight);
                Sugar(new Rect(c.x, c.y + 80f * k, c.width, 26f * k), cost.ToString(), S(19f), UI.Alpha(PicnicLook.Ink, a));
            }

            var p = new Rect(r.x + (Set + Between) * k, r.y, Purse * k, r.height);
            Sugar(new Rect(p.x, p.y + 20f * k, p.width, 44f * k), me.Sugar.ToString(), S(38f), PicnicLook.Ink);
            string pays = "+" + me.Income, every = $" every {Rules.PayEvery:0} s";
            float w1 = PicnicType.Wide(pays, S(18f), false), w2 = PicnicType.Wide(every, S(18f), false), x = p.center.x - (w1 + w2) * 0.5f;
            PicnicType.Write(new Rect(x, p.y + 74f * k, w1 + 9f, 24f * k), pays, S(18f), false, PicnicLook.Green, TextAnchor.MiddleLeft);
            PicnicType.Write(new Rect(x + w1, p.y + 74f * k, w2 + 9f, 24f * k), every, S(18f), false, PicnicLook.Dim, TextAnchor.MiddleLeft);
            var bar = new Rect(p.center.x - 50f * k, p.y + 108f * k, 100f * k, 8f * k);
            UI.Panel(bar, PicnicLook.Hex(0xdcc9a0), true);
            float full = Mathf.Clamp01(1f - g.Pay / Rules.PayEvery);
            if (full > 0.1f) UI.Panel(new Rect(bar.x, bar.y, bar.width * full, bar.height), PicnicLook.Hex(0x7ba843), true);

            if (tip >= 0) Tip(tip, r.y);
        }

        static void Tip(int i, float below)
        {
            const float wide = 256f, edge = 16f;
            string name, text, more = "";
            if (i < Sends) { var t = Rules.Of((Tool)i); name = t.Name; text = t.Says; }
            else
            {
                var b = Rules.Of((Pest)(i - Sends));
                name = b.Name; text = b.Says;
                more = b.Pays > 0 ? $"Pays you {b.Pays} more every {Rules.PayEvery:0} seconds." : b.From > 0 ? $"After {b.From / 60}:{b.From % 60:00}." : "";
            }
            float a = PicnicType.High(text, wide - 2f * edge, 18), m = more == "" ? 0f : PicnicType.High(more, wide - 2f * edge, 18) + 6f, high = 50f + a + m + 12f;
            var r = new Rect(Mathf.Clamp(Card(i).center.x - wide * 0.5f, 10f, UI.W - 10f - wide), below - 12f - high, wide, high);
            UI.Panel(r, PicnicLook.Ink);
            PicnicType.Write(new Rect(r.x + edge, r.y + 12f, wide, 30f), name, 20, true, PicnicLook.Hex(0xfbf1dc), TextAnchor.MiddleLeft);
            PicnicType.Write(new Rect(r.x + edge, r.y + 46f, wide - 2f * edge, a), text, 18, false, PicnicLook.Hex(0xfbf1dc), TextAnchor.UpperLeft, 0f, true);
            if (more != "") PicnicType.Write(new Rect(r.x + edge, r.y + 52f + a, wide - 2f * edge, m), more, 18, false, PicnicLook.Hex(0xbfe29a), TextAnchor.UpperLeft, 0f, true);
        }

        static void Tags(Game g, PicnicView view, PicnicHand hand)
        {
            var t = hand.Held;
            var right = Tag(view, t, hand.Side, 1, out var all);
            Sheet(all, PicnicLook.Cloth);
            void Button(Rect r, string what, string key, string sugar, bool can, bool hot)
            {
                float a = can ? 1f : 0.45f;
                UI.Panel(r, UI.Alpha(hot && can ? PicnicLook.Hex(0xf6e7c4) : PicnicLook.Card, a), true);
                float w = PicnicType.Wide(what, 19, false), k = PicnicType.Wide(key, 19, false), x = r.center.x - (w + 9f + k) * 0.5f;
                PicnicType.Write(new Rect(x, r.y + 8f, w + 9f, 24f), what, 19, false, UI.Alpha(PicnicLook.Ink, a), TextAnchor.MiddleLeft);
                PicnicType.Write(new Rect(x + w + 9f, r.y + 8f, k + 9f, 24f), key, 19, false, UI.Alpha(PicnicLook.Dim, a), TextAnchor.MiddleLeft);
                Sugar(new Rect(r.x, r.y + 34f, r.width, 24f), sugar, 18, UI.Alpha(PicnicLook.Ink, a));
            }
            Button(right, "Take away", Controls.Say("X", "Y"), "+" + Game.Worth(t), true, hand.Button == Away);
            if (t.What == Tool.Juice) return;
            var left = Tag(view, t, hand.Side, 0, out _);
            int price = Game.Price(t);
            if (price >= 0) Button(left, "Stronger", Controls.Say("F", "X"), price.ToString(), g.Sides[hand.Side].Sugar >= price, hand.Button == Better);
            else
            {
                UI.Panel(left, UI.Alpha(PicnicLook.Card, 0.45f), true);
                PicnicType.Write(left, "As good as it gets", 18, false, PicnicLook.Dim);
            }
        }
    }
}
