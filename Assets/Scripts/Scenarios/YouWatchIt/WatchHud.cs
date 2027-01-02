using System.Collections.Generic;
using Watch.Sim;
using UnityEngine;

namespace Watch
{
    /// <summary>
    /// What is on the screen of You Watch It: tags, a tape measure with the one it's after, and the inside of the lock. With their head down nobody
    /// is told anything about the room: they have to listen. {0you} is in the colour of player 1, {1you} of player 2, and [Space] is a key.
    /// </summary>
    public sealed class WatchHud
    {
        const int Size = 30;
        const float High = 80f;
        static readonly Color paper = Rgb(0xdcc79c), ink = Rgb(0x2a1d12), cream = Rgb(0xfff6dc), steel = Rgb(0xcfd6da);
        static readonly Color[] own = { Rgb(0xb3281f), Rgb(0x1f5cae) }, bright = { Rgb(0xe8584a), Rgb(0x4a90ea) };
        static Color Rgb(int c) => new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);

        readonly int who, me;
        readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        /// <summary>How much of it has slid in: what you see while you look up, and the lock. Mark: where the arrow is, in steps.</summary>
        float room = 1f, inside, mark = Rules.Start, ends;
        string end = "";

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public WatchHud(int who) { this.who = who; me = Mathf.Max(0, who); }

        string Name(int i) => "{" + i + (who < 0 ? Make.PlayerName(i) : i == me ? "You" : "Rival") + "}";
        string Them(int i) => "{" + i + (who < 0 ? Make.PlayerName(i) : i == me ? "you" : "your rival") + "}";

        public void Reset() { room = 1f; inside = ends = 0f; mark = Rules.Start; end = ""; }

        public void Happen(Match g, in Watch.Sim.Event e)
        {
            if (e.Kind != Ev.Over) return;
            ends = 0f;
            string lost = e.Who < 0 ? "" : Them(1 - e.Who);
            switch ((End)e.N)
            {
                case End.Out: end = who < 0 ? Name(e.Who) + " got out" : e.Who == me ? "You're out! Don't look back" : Cap(Them(e.Who)) + " got out. You didn't"; break;
                case End.Grab: end = e.Who == me && who >= 0 ? "It got " + lost : who < 0 ? "It got " + lost : "You should have looked up"; break;
                default: end = e.Who < 0 ? "The bulb died, and nobody touched their lock" : "The bulb died, and it was after " + lost; break;
            }
        }
        static string Cap(string s) => s.Substring(0, 2) + char.ToUpperInvariant(s[2]) + s.Substring(3);

        public void Update(Match g, WatchView view, float dt)
        {
            bool up = view.Head < 0.5f, over = view.Fate != Fate.None;
            room = Mathf.MoveTowards(room, up && !over ? 1f : 0f, dt / 0.2f);
            inside = Mathf.MoveTowards(inside, !up && !over ? 1f : 0f, dt / 0.2f);
            mark = room <= 0f ? g.Away(me) : Mathf.Lerp(mark, g.Away(me), 1f - Mathf.Exp(-14f * dt));
            if (over) ends += dt;
        }

        // ---------------------------------------------------------------- small things

        Texture2D Get(string name)
        {
            if (!pictures.TryGetValue(name, out var t) || t == null) pictures[name] = t = Resources.Load<Texture2D>("YouWatchIt/Hud/" + name);
            return t;
        }
        void Put(string name, float x, float y, float w, float h, Color c) => WatchType.Picture(new Rect(x, y, w, h), Get(name), c);
        void Put(string name, float x, float y, float w, float h) => Put(name, x, y, w, h, Color.white);
        /// <summary>Where something is that slides in from above.</summary>
        static float Slide(float shown, float far) => (1f - Mathf.SmoothStep(0f, 1f, shown)) * -far;

        /// <summary>A bit of cardboard with a hole for the string, so wide that this much fits on it.</summary>
        void Tag(float x, float y, float wide)
        {
            Put("TagLeft", x, y, 62f, High);
            Put("Paint", x + 61.5f, y, wide + 11f, High, paper);
            Put("TagRight", x + 72f + wide, y, 12f, High);
        }

        /// <summary>A sentence: how wide it is, or there it is.</summary>
        static float Say(WatchHud hud, string text, float x, float y)
        {
            float from = x;
            for (int i = 0; i < text.Length;)
            {
                char c = text[i];
                int to = c == '{' ? text.IndexOf('}', i) : c == '[' ? text.IndexOf(']', i) : text.IndexOfAny(new[] { '{', '[' }, i);
                if (to < 0) to = text.Length;
                string bit = c == '{' ? text.Substring(i + 2, to - i - 2) : c == '[' ? text.Substring(i + 1, to - i - 1) : text.Substring(i, to - i);
                float wide = WatchType.Wide(bit, Size);
                if (c == '[')
                {
                    if (hud != null) { hud.Put("Key", x, y + 18f, wide + 24f, 44f); WatchType.Write(new Rect(x + 12f, y + 3f, wide, High), bit, Size, paper); }
                    x += wide + 24f;
                }
                else { if (hud != null) WatchType.Write(new Rect(x, y + 3f, wide, High), bit, Size, c == '{' ? own[text[i + 1] - '0'] : ink); x += wide; }
                i = c == '{' || c == '[' ? to + 1 : to;
            }
            return x - from;
        }

        void Pins(float x, float y, int open, float part, Color c)
        {
            for (int i = 0; i < Rules.Pins; i++)
            {
                float full = i < open ? 1f : i == open ? part : 0f;
                Put("Paint", x + i * 24f, y, 16f, 34f, new Color(ink.r, ink.g, ink.b, 0.22f));
                if (full > 0f) Put("Paint", x + i * 24f, y + 34f * (1f - full), 16f, 34f * full, c);
            }
        }

        void Who(Match g, int i, float x, float y, float turn, float part)
        {
            var was = WatchType.Turn(new Vector2(x + 170f, y + 40f), turn);
            string name = who < 0 ? Make.PlayerName(i) : i == me ? "You" : "Rival";
            float wide = who < 0 ? 138f : 104f;
            Tag(x, y, 72f + wide + 112f);
            Put(g.P[i].Head < 0.5f ? "Open" : "Shut", x + 62f, y + 23f, 52f, 34f, own[i]);
            WatchType.Write(new Rect(x + 134f, y + 3f, wide, High), name, Size, own[i]);
            Pins(x + 134f + wide, y + 23f, g.P[i].Pins, part, own[i]);
            WatchType.Back(was);
        }

        // ---------------------------------------------------------------- all of it

        public void Draw(Match g, WatchView view, bool open)
        {
            bool over = view.Fate != Fate.None, up = view.Head < 0.5f;
            if (room > 0f)
            {
                Who(g, 1 - me, 44f, 146f + Slide(room, 260f), 1f, 0f);
                Tape(g, UI.W * 0.5f - 370f + 40f, 66f + Slide(room, 200f));
                Bulb(g, UI.W - 44f - 290f, 44f + Slide(room, 200f));
            }
            if (!over) Who(g, me, 44f, 44f, -1.5f, g.P[me].Pin);
            if (inside > 0f) Lock(g.P[me], UI.W - 64f - 448f, 40f + Slide(inside, 330f));
            if (over) { if (ends > 0.7f) Words(end, UI.W * 0.5f, UI.H - 150f - 30f * (1f - Mathf.SmoothStep(0f, 1f, (ends - 0.7f) / 0.25f)), 0.5f, -1f); return; }
            if (who >= 0) Words(Hint(g, up, open), UI.W - 44f, UI.H - 44f - High, 1f, -1.5f);
            if (up && g.After == me && g.Sees(me)) Stare(g, view);
        }

        string Hint(Match g, bool up, bool open)
        {
            string key = Controls.Say("[Space]", "[A]");
            if (!open) return "Hold " + key + " to look down and pick";
            if (!up) return "Let go: look up";
            return g.After == me ? "It's after {" + me + "you}. Stare it down!" : g.After < 0 ? "Hold " + key + " to pick" : "It's after {" + (1 - me) + "your rival}. " + key + " pick";
        }

        /// <param name="side">0: x is its left end, 1: the right one.</param>
        void Words(string text, float x, float y, float side, float turn)
        {
            float wide = Say(null, text, 0f, 0f);
            x -= (wide + 84f) * side;
            var was = WatchType.Turn(new Vector2(x + wide * 0.5f + 42f, y + 40f), turn);
            Tag(x, y, wide);
            Say(this, text, x + 62f, y);
            WatchType.Back(was);
        }

        /// <summary>From you to your rival, and where it stands. The arrow has the colour of whoever it's after.</summary>
        void Tape(Match g, float x, float y)
        {
            var was = WatchType.Turn(new Vector2(x + 370f, y + 38f), 0.6f);
            Put("Paint", x - 28f, y, 29f, 76f, own[me]); Put("Paint", x + 739f, y, 29f, 76f, own[1 - me]);
            Put("Tape", x, y, 740f, 76f);
            float at = x + mark / Rules.Far * 740f;
            Put("MarkEdge", at - 32f, y - 44f, 64f, 56f); Put("Mark", at - 32f, y - 44f, 64f, 56f, g.After < 0 ? ink : own[g.After]);
            WatchType.Back(was);
        }

        void Bulb(Match g, float x, float y)
        {
            var was = WatchType.Turn(new Vector2(x + 145f, y + 40f), 1.2f);
            float left = Mathf.Clamp01(g.Bulb / Rules.Bulb);
            Tag(x, y, 206f);
            Put("Bulb", x + 62f, y + 16f, 34f, 48f);
            Put("Paint", x + 116f, y + 29f, 150f, 22f, new Color(ink.r, ink.g, ink.b, 0.22f));
            Put("Paint", x + 116f, y + 29f, 150f * left, 22f, left < 0.35f ? own[0] : Rgb(0xc8871c));
            WatchType.Back(was);
        }

        /// <summary>The inside of it: five pins on springs. They're open once they're up where the two halves meet.</summary>
        void Lock(Player p, float x, float y)
        {
            var was = WatchType.Turn(new Vector2(x + 224f, y + 95f), -0.6f);
            Put("Lock", x, y, 448f, 190f);
            for (int i = 0; i < Rules.Pins; i++)
            {
                float down = i < p.Pins ? 58f : i == p.Pins ? 82f - 24f * p.Pin : 82f, at = x + 52f + i * 84f;
                Put("Spring", at - 18f, y + 20f, 36f, down - 18f);
                Put("Driver", at - 18f, y + down, 36f, 50f, steel);
                Put("Pin", at - 18f, y + down + 52f, 36f, 52f, i < p.Pins ? bright[me] : i == p.Pins ? Rgb(0xf2e2bd) : Rgb(0x9a7a3c));
            }
            WatchType.Back(was);
        }

        /// <summary>Beside its face: how long you still have to hold out.</summary>
        void Stare(Match g, WatchView view)
        {
            Vector2 way = WatchView.Way(g.Away(me)), at = view.Spot(way, 1.93f);
            float x = at.x * UI.W + 120f + 1100f / (3f + 2f * way.magnitude), y = Mathf.Max(215f, at.y * UI.H + 10f), done = g.Stared(me) * 30f;
            Put("Stare", x - 75f, y - 75f, 150f, 150f);
            for (int i = 0; i < 30; i++)
            {
                var was = WatchType.Turn(new Vector2(x, y), i * 12f + 6f);
                Put("Notch", x - 5f, y - 62f, 10f, 16f, new Color(1f, 1f, 1f, 0.22f + 0.78f * Mathf.Clamp01(done - i)));
                WatchType.Back(was);
            }
        }
    }
}
