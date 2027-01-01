using System.Collections.Generic;
using Quiet.Sim;
using UnityEngine;

namespace Quiet
{
    /// <summary>
    /// What is on the screen of Quiet Please: whole sentences on strips of black, typed as they happen. In a sentence [E] is a key,
    /// {0you} is in the colour of player 1, {1you} of player 2, {dso} is faint and {kso} is black on paper.
    /// </summary>
    public sealed class QuietHud
    {
        const int Size = 34;
        const float High = 47f, Edge = 9f, Side = 56f, Top = 52f, Letters = 34f;
        static readonly Color strip = new Color(0.05f, 0.043f, 0.039f), faint = new Color(0.64f, 0.61f, 0.53f);

        readonly int who;
        string first = "", second = "";
        float typed, told = 99f, since, over;
        int showed, hint;
        float[] got = new float[2];
        int[] had = new int[2];
        /// <summary>Goes up with every letter that has been typed.</summary>
        public int Typed { get; private set; }

        readonly struct Bit { public readonly string Text; public readonly char How; public readonly float X, Wide; public Bit(string t, char h, float x, float w) { Text = t; How = h; X = x; Wide = w; } }
        sealed class Line { public readonly List<Bit> Bits = new List<Bit>(); public float Wide; public int Count; }
        readonly Dictionary<(string, int), Line> lines = new Dictionary<(string, int), Line>();

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public QuietHud(int who) { this.who = who; }

        string Name(int i) => "{" + i + (who < 0 ? Make.PlayerName(i) : i == who ? "you" : "your rival") + "}";
        static string Books(int n) => n == 1 ? "1 book" : n + " books";
        static string Times(int n) => n == 0 ? "never shushed" : n == 1 ? "shushed once" : $"shushed {n} times";

        public void Reset(Match g)
        {
            since = over = 0f; told = 99f; hint = 0;
            for (int i = 0; i < 2; i++) { had[i] = g.Got(i); got[i] = 9f; }
            Tell("the library is closed.", "she is not.");
        }

        void Tell(string a, string b = "") { first = a; second = b; typed = 0f; showed = 0; told = 0f; }

        public void Happen(Match g, in Quiet.Sim.Event e)
        {
            bool mine = e.Who == who;
            string them = e.Who >= 0 ? Name(e.Who) : "";
            switch (e.Kind)
            {
                case Ev.Threw:
                    string what = "[" + Rules.Of((Thing)e.N).Name + "]";
                    if (mine || who < 0) Tell($"{them} threw {what}.");
                    else if ((e.At - g.P[who].At).sqrMagnitude < 49f) Tell($"{them} threw {what} at you.");
                    break;
                case Ev.Heard:
                    if ((e.N & 2) != 0) { if (first.Contains(" threw ") && second == "") second = "she heard it."; }
                    else if (mine && (told > 3.5f || (e.N & 1) != 0 && !first.StartsWith("she heard"))) Tell((e.N & 1) != 0 ? $"she heard {them}." : "you made a sound.", (e.N & 1) != 0 ? "run." : "she turned her head.");
                    break;
                case Ev.Took:
                    got[e.Who] = 0f;
                    if (mine || who < 0) Tell($"{them} took {{{e.Who}{Rules.Titles[g.Books[e.N].Title]}}}.", g.Got(e.Who) == Rules.Books ? "that is all of them." : "");
                    else Tell($"{them} found a book,", g.Got(e.Who) == Rules.Books ? "and that is all of them." : "somewhere in the dark.");
                    break;
                case Ev.Found: if (mine) Tell($"{them} found [{Rules.Of((Thing)e.N).Name}]."); break;
                case Ev.Shush: got[e.Who] = 0f; Tell($"[shhh!] she caught {them}.", e.N > 0 ? $"{Rules.Titles[g.Books[e.N - 1].Title]} goes back on a shelf." : "there was no book to take back."); break;
            }
        }

        public void Update(Match g, bool open, float dt)
        {
            if (!open) return;
            since += dt; told += dt; typed += dt * Letters;
            for (int i = 0; i < 2; i++) got[i] += dt;
            if (g.Over) over += dt;
            int all = Cut(first).Count + Cut(second).Count, n = Mathf.Min((int)typed, all);
            if (n > showed) { Typed++; showed = n; }
            if (who < 0 || g.Over || told < 4.5f) return;
            // What a newcomer has to know, while nothing else happens
            if (hint == 0) { hint++; Tell("she can't see you.", "she can hear you."); }
            else if (hint == 1) { hint++; Tell($"find your {{{who}{Rules.Books} books}}.", $"when you're near, they whisper {{{who}here}}."); }
            else if (hint == 2) { hint++; Tell("throw something, and she goes there.", Controls.Say("hold [Click] and let go.", "hold [RT] and let go.")); }
        }

        // ---------------------------------------------------------------- letters

        Line Cut(string s, int size = Size)
        {
            if (lines.TryGetValue((s, size), out var l)) return l;
            if (lines.Count > 400) lines.Clear();
            l = new Line();
            string now = "";
            char how = 'p';
            void Put() { if (now.Length == 0) return; float w = QuietType.Wide(now, size); l.Bits.Add(new Bit(now, how, l.Wide, w)); l.Wide += w; l.Count += now.Length; now = ""; }
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '[') { Put(); how = 'g'; } else if (s[i] == '{') { Put(); how = s[++i]; } else if (s[i] == ']' || s[i] == '}') { Put(); how = 'p'; } else now += s[i];
            }
            Put();
            return lines[(s, size)] = l;
        }

        static Color Ink(char how) => how == '0' || how == '1' ? QuietLook.Own[how - '0'] : how == 'g' ? QuietLook.Gold : how == 'd' ? faint : how == 'k' ? strip : QuietLook.Paper;

        /// <param name="side">0: x is its left end, 0.5: its middle, 1: its right end.</param>
        /// <param name="most">So many letters of it.</param>
        void Say(string s, float x, float y, float side = 0f, int most = 9999, int size = Size, float show = 1f)
        {
            if (s.Length == 0 || most <= 0 || show <= 0f) return;
            var l = Cut(s, size);
            float wide = l.Wide, grow = size / (float)Size;
            if (most < l.Count) { wide = 0f; int k = most; foreach (var b in l.Bits) { if (k >= b.Text.Length) { wide = b.X + b.Wide; k -= b.Text.Length; } else { if (k > 0) wide = b.X + QuietType.Wide(b.Text.Substring(0, k), size); break; } } }
            x -= wide * side;
            UI.Fill(new Rect(x - Edge * grow, y, wide + Edge * 2f * grow, High * grow), UI.Alpha(strip, 0.94f * show));
            foreach (var b in l.Bits)
            {
                if (most <= 0) break;
                string t = most < b.Text.Length ? b.Text.Substring(0, most) : b.Text;
                most -= t.Length;
                if (b.How == 'k') UI.Fill(new Rect(x + b.X - 5f, y + 4f * grow, b.Wide + 10f, (High - 8f) * grow), UI.Alpha(QuietLook.Paper, show));
                QuietType.Write(new Rect(x + b.X, y + 5f * grow, b.Wide + 20f, (High - 4f) * grow), t, size, UI.Alpha(Ink(b.How), show));
            }
        }

        // ---------------------------------------------------------------- the whole of it

        public void Draw(Match g, bool open)
        {
            float w = UI.W, h = UI.H;
            int seconds = Mathf.CeilToInt(g.Left);
            string left = $"{seconds / 60}:{seconds % 60:00}";
            int me = Mathf.Max(0, who);
            float line = High + 6f;
            Say($"{Name(me)} {(who < 0 ? "has" : "have")} {Books(g.Got(me))} of {Rules.Books}.", Side, Top);
            Say($"{Name(1 - me)} has {g.Got(1 - me)}.", Side, Top + line);
            Say(g.Over && g.Midnight ? "it is [midnight]." : g.Left < 30f ? $"it is [{left}] to midnight." : $"{{dit is {left} to midnight.}}", Side, Top + line * 2f);
            float low = h - Top - High;
            if (open && !g.Over)
            {
                int n = Cut(first).Count, now = (int)typed;
                float fade = Mathf.Clamp01((7f - told) * 2f);
                Say(first, w - Side, low - (second != "" ? line : 0f), 1f, now, Size, fade);
                Say(second, w - Side, low, 1f, now - n - 6, Size, fade);
            }
            if (g.Over) End(g, w, h);
            if (who < 0 || g.Over) return;

            var p = g.P[who];
            for (int i = 0; i < Rules.Pockets; i++)
                Say(p.Bag[i] == Thing.None ? $"{{d{i + 1} nothing}}" : i == p.Pick ? $"{{k{i + 1}}} {Rules.Of(p.Bag[i]).Name}" : $"{{d{i + 1}}} {Rules.Of(p.Bag[i]).Name}", w - Side, Top + line * i, 1f);
            if (!open) return;

            int breath = Mathf.CeilToInt(p.Breath * 12f);
            string air = new string('h', Mathf.Max(0, breath));
            if (p.Gasping > 0f) Say("you [gasp] for air.", Side, low);
            else if (p.Holding) Say($"you hold your breath {(breath < 4 ? "[" + air + "]" : "{" + who + air + "}")}", Side, low);
            else if (breath < 12) Say($"{{dyour breath {air}}}", Side, low);
            else if (p.Held.Sneak) Say("{dyou sneak.}", Side, low);

            string ask = "";
            string key = Controls.Say("[E]", "[A]");
            if (p.Out > 0f) ask = "she puts you out at the front door.";
            else if (p.Doing == Doing.Taking && p.Book >= 0) ask = $"{{{who}taking {Rules.Titles[g.Books[p.Book].Title]}{Dots(p.Busy)}}}";
            else if (p.Doing == Doing.Stamping) ask = $"{{{who}stamping {Mathf.Min(p.Stamps + 1, Rules.Books)} of {Rules.Books}{Dots(p.Busy)}}}";
            else if (p.Book >= 0) ask = $"hold {key} to take {{{who}{Rules.Titles[g.Books[p.Book].Title]}}}";
            else if (p.AtDesk) ask = $"hold {key} to stamp them out";
            else if (g.Got(who) == Rules.Books) ask = "now to the [front desk]";
            if (ask != "") Say(ask, w * 0.5f, h * 0.77f, 0.5f);
        }

        static string Dots(float busy) => new string('.', 1 + Mathf.Min(4, (int)(busy * 5f)));

        /// <summary>Who got out, in the middle.</summary>
        void End(Match g, float w, float h)
        {
            string head = g.Winner < 0 ? "nobody got out." : g.Winner == who ? $"{{{who}you got out.}}" : who < 0 ? $"{Name(g.Winner)} got out." : $"{{{g.Winner}they got out.}}";
            if (g.Midnight) head = g.Winner < 0 ? "nobody won." : g.Winner == who ? $"{{{who}you win.}}" : who < 0 ? $"{Name(g.Winner)} wins." : $"{{{g.Winner}they win.}}";
            int n = (int)(over * Letters);
            Say(head, w * 0.5f, h * 0.60f, 0.5f, n, 92);
            for (int i = 0; i < 2; i++)
            {
                int p = i == 0 ? Mathf.Max(0, who) : 1 - Mathf.Max(0, who);
                Say($"{Name(p)} had {Books(g.Got(p))}, {Times(g.P[p].Shushes)}.", w * 0.5f, h * 0.60f + 138f + i * (High + 6f), 0.5f, n - 14 - i * 30);
            }
        }
    }
}
