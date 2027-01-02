using System.Collections.Generic;
using Tapes.Sim;
using UnityEngine;

namespace Tapes
{
    /// <summary>
    /// What the camcorder writes into the picture, dot by dot and as large as those of the picture: the clock, the letters, the stickers on
    /// the moves, and the card after a tape.
    /// </summary>
    public sealed class TapesOsd
    {
        const int High = TapesDeck.High;
        /// <summary>The scoreboard of the arena covers the middle down to here.</summary>
        const int Under = 26;

        static readonly Color32 White = Pix.C(0xF6F4EA), Dim = Pix.C(0xF6F4EA, 110), Yellow = Pix.C(0xFFE27A), Red = Pix.C(0xFF5A45), Green = Pix.C(0x8DFFB0), Dark = Pix.C(0x140A20), Shade = Pix.C(0x140A20, 150);
        public static readonly Color32[] Grades = { White, Green, Pix.C(0xBFE3FF), Yellow, Pix.C(0xFF7A66) };
        static readonly string[] GradeNames = { "MISSED", "PERFECT", "GOOD", "SLOPPY", "MISSED" };
        public static string Name(Grade g) => GradeNames[(int)g];
        static readonly string[] Moves = { "", "VAULT", "CLIMB", "SLIDE", "ROLL", "GAP", "RAIL", "WALL RUN", "WALL KICK", "FRONT FLIP", "BACK FLIP", "SIDE FLIP", "WALL FLIP" };
        public static string Name(Kind k) => Moves[(int)k];
        static readonly Color32[] Inks = { Dark, Pix.C(0x1D62C4), Pix.C(0x7A3FB3), Pix.C(0xC4441D), Pix.C(0xA0621A), Pix.C(0xC21D57), Pix.C(0x0F7F74), Pix.C(0x1D62C4), Pix.C(0xC21D57), Pix.C(0x23854A), Pix.C(0x7A3FB3), Pix.C(0xC4441D), Pix.C(0xC21D57) };
        static readonly string[] Wears = { "NEW TAPE", "WORN TAPE", "WRECKED TAPE" }, WearSays = { "FOLLOW THE GHOST", "NO GHOST. ONLY THE STICKERS YOU FILMED", "NOTHING LEFT ON IT. GO FROM MEMORY" };

        /// <summary>A sticker on the screen: where its middle is, in dots from the upper left.</summary>
        public struct Sticker { public int X, Y; public Kind Kind; public bool Known, Next; public float There; public int Off; }
        struct Pop { public string Text, Sub; public Color32 Ink; public float Age, Long; public int Size; }

        Pix page;
        Texture2D picture;
        readonly List<Pop> pops = new List<Pop>();
        int me;
        bool watching;
        float clock;

        public void Reset() => pops.Clear();
        public void Destroy() { if (picture != null) Object.Destroy(picture); }

        public void Say(string text, Color32 ink, string sub = "", float lasts = 1.1f, int size = 3) { if (pops.Count > 3) pops.RemoveAt(0); pops.Add(new Pop { Text = text, Sub = sub, Ink = ink, Long = lasts, Size = size }); }

        // ---------------------------------------------------------------- a picture

        void T(string s, int x, int y, Color32 c, int size = 1, int align = 0) => page.Text(s, x, y, c, size, align);
        /// <summary>In the middle, and small enough to fit.</summary>
        void Mid(string s, int y, Color32 c, int size) { while (size > 1 && Pix.Wide(s, size) > page.W - 24) size--; page.Text(s, page.W / 2, y, c, size, 1, Dark); }
        string You(int who, string you = "YOU", string they = "RIVAL") => watching ? Make.PlayerName(who).ToUpperInvariant() : who == me ? you : they;
        static string Two(float n) => Mathf.FloorToInt(n).ToString("00");
        static string Clock(float t) { t = Mathf.Max(0f, t); return $"0:00:{Two(t)}:{Two(t % 1f * 30f)}"; }

        /// <summary>One picture of it.</summary>
        /// <param name="wide">In dots.</param>
        /// <param name="tour">Nobody plays yet: it only shows what the game is like.</param>
        /// <param name="seen">Whoever runs is in the picture of whoever films.</param>
        public Texture2D Draw(int wide, Match g, int me, bool watching, bool tour, bool seen, List<Sticker> stickers, float dt)
        {
            this.me = me; this.watching = watching; clock += dt;
            if (page == null || page.W != wide)
            {
                if (picture != null) Object.Destroy(picture);
                page = new Pix(wide, High);
                picture = new Texture2D(wide, High, TextureFormat.RGBA32, false, true) { name = "Osd", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            }
            page.Clear();
            for (int i = stickers.Count - 1; i >= 0; i--) Stick(stickers[i]); // the next one on top
            if (tour) { T("▶", 12, 12, White, 2); T("PLAY", 28, 12, White, 2); T("SP", page.W - 12, 12, White, 2, 2); Date(); }
            else
            {
                switch (g.Phase)
                {
                    case Phase.Record: Record(g, seen); break;
                    case Phase.Copy: Copy(g, seen); break;
                    default: Card(g); break;
                }
                if (g.Phase <= Phase.Copy) { Letters(g); Date(); Keys(g); }
            }
            Pops(dt);
            page.Again(picture);
            return picture;
        }

        void Date() { T("PM 4:32", 12, High - 34, White); T("OCT 14 1996", 12, High - 23, White); }

        void Letters(Match g)
        {
            int w = Mathf.Max(Pix.Wide(You(0)), Pix.Wide(You(1))) + 55;
            page.Fill(page.W - 8 - w, 8, w, 40, Shade);
            for (int i = 0; i < 2; i++)
            {
                int who = watching ? i : i == 0 ? me : 1 - me, y = 12 + i * 18, x = page.W - 12;
                for (int k = Rules.Word.Length - 1; k >= 0; k--) { bool has = k < g.Letters[who]; T(has ? Rules.Word[k].ToString() : "-", x, y, has ? Red : Dim, 2, 2); x -= 13; }
                T(You(who), x - 3, y + 4, TapesLook.Ink[who], 1, 2);
            }
        }

        void Rec(float t)
        {
            bool off = t < 0f;
            if (off || t % 1f < 0.6f) T("●", 12, 12, off ? White : Red, 2);
            T(off ? "STBY" : "REC", 28, 12, White, 2);
            T(Clock(t), 12, 31, White);
        }

        /// <summary>3, 2, 1, and what it is about.</summary>
        void Lead(float t, string title, string says, string more = "")
        {
            Mid(title, Under + 26, White, 2);
            Mid(says, High - 74, Yellow, says.Length > 40 ? 1 : 2);
            if (more != "") Mid(more, High - 55, White, 1);
            if (t <= -Rules.Ready + 0.4f) return;
            int n = Mathf.Clamp(Mathf.CeilToInt(-t / 0.6f), 1, 3); float k = Mathf.Repeat(-t, 0.6f) / 0.6f;
            page.Text(n.ToString(), page.W / 2, High / 2 - 38 + (k > 0.8f ? -4 : 0), White, k > 0.8f ? 11 : 9, 1, Dark);
        }

        /// <summary>The corners that whoever films has to keep the other one in.</summary>
        void Corners(bool seen)
        {
            int x = Mathf.RoundToInt(High * 0.5f * 16f / 9f * Rules.InX), y = Mathf.RoundToInt(High * 0.5f * Rules.InY), cx = page.W / 2, cy = High / 2; const int l = 16;
            var c = seen ? White : Mathf.Repeat(clock, 0.3f) < 0.2f ? Red : Pix.C(0xFFB0A0);
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                {
                    int px = cx + a * x, py = cy + b * y;
                    page.Fill(a < 0 ? px : px - l, b < 0 ? py : py - 2, l, 2, c); page.Fill(a < 0 ? px : px - 2, b < 0 ? py : py - l, 2, l, c);
                }
            page.Fill(cx - 3, cy, 7, 1, Dim); page.Fill(cx, cy - 3, 1, 7, Dim);
        }

        void Record(Match g, bool seen)
        {
            int who = g.Recorder, n = g.Reel.Count; bool run = who == me && !watching;
            Rec(g.T);
            if (who != me) Corners(seen);
            if (g.T < 0f)
            {
                if (run) Lead(g.T, "YOU RECORD, RIVAL COPIES", $"{Rules.Fewest} MOVES OR MORE", "LAND THEM ALL, OR THE TAPE IS RUINED");
                else Lead(g.T, watching ? You(who) + " RECORDS" : "RIVAL RECORDS, YOU FILM", watching ? Wears[g.Wear] : "KEEP THEM IN THE PICTURE", watching ? "" : g.Wear == 0 ? "YOU COPY IT NEXT. REMEMBER THE LINE" : g.Wear == 1 ? "ONLY MOVES IN THE PICTURE GET A STICKER" : "WRECKED TAPE: YOU COPY THIS FROM MEMORY");
                return;
            }
            // How much tape is left
            float left = Mathf.Clamp01(1f - g.T / Rules.Tape); int w = 120, x = page.W / 2 - w / 2;
            page.Fill(x - 2, Under + 2, w + 4, 8, Shade); page.Fill(x, Under + 4, Mathf.RoundToInt(w * left), 4, left < 0.22f ? Red : White);
            Mid(n < Rules.Fewest ? $"MOVES {n}/{Rules.Fewest}" : $"MOVES {n}", Under + 14, n < Rules.Fewest ? Yellow : Green, 2);
        }

        void Copy(Match g, bool seen)
        {
            int who = g.Runs, n = g.Reel.Count, next = g.Copy.Next; bool run = who == me && !watching, computer = who == g.Computer, fast = computer && g.Held[1 - who].Jump && g.Running;
            bool wind = g.T < -Rules.Ready;
            T(wind ? "◀◀" : fast ? "▶▶" : "▶", 12, 12, White, 2); T(wind ? "REW" : fast ? "FF" : "PLAY", wind || fast ? 40 : 28, 12, White, 2);
            T(wind ? "0:00:--:--" : Clock(g.T), 12, 31, White);
            if (who != me) Corners(seen);
            if (g.T < 0f)
            {
                if (run) Lead(g.T, "YOUR TURN. COPY IT", Wears[g.Wear], WearSays[g.Wear]);
                else Lead(g.T, watching ? You(who) + " COPIES" : "RIVAL COPIES YOU", Wears[g.Wear], computer ? $"HOLD {Key("[Space]", "[A]")} TO FAST-FORWARD" : "");
                return;
            }
            // One mark for every move: how it went, and which is next
            int step = Mathf.Clamp(170 / Mathf.Max(1, n), 7, 14), x = page.W / 2 - n * step / 2;
            page.Fill(x - 3, Under + 1, n * step + 5, 12, Shade);
            for (int i = 0; i < n; i++)
            {
                var gr = g.Reel.Moves[i].Grade; bool now = i == next;
                page.Fill(x + i * step, Under + (now ? 2 : 4), step - 2, now ? 10 : 6, gr != Grade.None ? Grades[(int)gr] : now ? White : Dim);
            }
            if (next < n && g.End <= 0f)
            {
                var m = g.Reel.Moves[next]; bool known = !run || g.Wear == 0 || g.Wear == 1 && m.Filmed;
                Mid("NEXT: " + (known ? Name(m.Kind) : "???"), Under + 17, White, 2);
            }
        }

        // ---------------------------------------------------------------- keys, at the lower right

        static string Key(string keys, string pad) => Controls.Say(keys, pad).Replace("[", "").Replace("]", "").ToUpperInvariant();
        int row;
        void Cap(string keys, string pad, string does)
        {
            string key = Key(keys, pad); int w = Pix.Wide(key) + 6, x = page.W - 12 - w, y = High - 24 - row++ * 13;
            page.Fill(x, y, w, 11, White); page.Fill(x, y + 10, w, 1, Pix.C(0x9A94A8)); T(key, x + 3, y + 2, Dark);
            T(does, x - 5, y + 2, White, 1, 2);
        }

        void Keys(Match g)
        {
            row = 0;
            if (watching || g.End > 0f) return;
            if (g.Runs != me) { if (g.Phase == Phase.Copy && g.Runs == g.Computer) Cap("[Space]", "[A]", "FAST-FORWARD (HOLD)"); Cap("[Mouse]", "[Right stick]", "AIM"); return; }
            if (g.Phase == Phase.Record) Cap("[R]", "[X]", "STOP THE TAPE"); else Cap("[Q]", "[Y]", "SKIP A MOVE");
            Cap("[Click]", "[RT]", "FLIP"); Cap("[C]", "[B]", g.Runner.Mode == Mode.Air ? "ROLL" : "SLIDE"); Cap("[Space]", "[A]", g.Runner.Mode == Mode.Air ? "WALL (HOLD)" : "JUMP");
        }

        // ---------------------------------------------------------------- stickers

        void Stick(Sticker s)
        {
            string text = s.Known ? Name(s.Kind) : "? ? ?";
            int w = Pix.Wide(text) + 10, h = 17, x = s.X - w / 2, y = s.Y - h / 2;
            if (s.Off != 0) { x = s.Off < 0 ? 10 : page.W - 10 - w; }
            // Those that come later are further back, in the evening light
            void Put(int px, int py, int pw, int ph, Color32 c) => page.Fill(px, py, pw, ph, Pix.Mix(Pix.C(0x6A5C86), c, s.There));
            Put(x + 2, y + 2, w, h, Dark); Put(x - 1, y - 1, w + 2, h + 2, Dark); Put(x, y, w, h, Pix.C(0xFBF7EA));
            Put(x, y + 1, w, 1, Pix.C(0xE0322B)); Put(x, y + 2, w, 1, Pix.C(0xF29A2E)); Put(x, y + 3, w, 1, Pix.C(0x1EA7A0));
            page.Text(text, x + 5, y + 7, s.Next ? s.Known ? Inks[(int)s.Kind] : Pix.C(0x8A8F98) : Pix.C(0x3A3052));
            if (s.Off != 0) T(s.Off < 0 ? "◀" : "▶", s.Off < 0 ? 2 : page.W - 7, s.Y - 3, White);
            else if (s.Next) { int bob = Mathf.Repeat(clock, 0.5f) < 0.25f ? 0 : 1; for (int k = 0; k < 4; k++) page.Fill(s.X - 3 + k, y + h + 3 + k + bob, 7 - 2 * k, 1, White); }
        }

        // ---------------------------------------------------------------- what has just happened

        void Pops(float dt)
        {
            for (int i = pops.Count - 1; i >= 0; i--) { var p = pops[i]; p.Age += dt; pops[i] = p; if (p.Age > p.Long) pops.RemoveAt(i); }
            if (pops.Count == 0) return;
            var q = pops[pops.Count - 1];
            if (q.Age > q.Long - 0.25f && Mathf.Repeat(q.Age, 0.1f) > 0.05f) return; // it flickers out
            int size = q.Size + (q.Age < 0.05f ? 2 : q.Age < 0.1f ? 1 : 0), y = High * 2 / 3 + 6;
            page.Text(q.Text, page.W / 2, y - size * 7 / 2, q.Ink, size, 1, Dark);
            if (!string.IsNullOrEmpty(q.Sub)) page.Text(q.Sub, page.W / 2, y + q.Size * 4 + 3, White, 1, 1, Dark);
        }

        // ---------------------------------------------------------------- the card after a tape

        void Card(Match g)
        {
            float t = g.T; int who = g.Phase == Phase.Ruined ? g.Recorder : g.Runs, x = 18, y = 44, w = 206;
            T(g.Phase == Phase.Over ? "■ STOP" : "❚❚ PAUSE", 12, 12, White, 2);
            Letters(g);
            int h = 176;
            page.Fill(x - 6, y - 6, w, h, Pix.C(0x140A20, 205)); page.Fill(x - 6, y - 6, w, 2, Pix.C(0xE0322B)); page.Fill(x - 6, y - 4, w, 2, Pix.C(0xF29A2E)); page.Fill(x - 6, y - 2, w, 2, Pix.C(0x1EA7A0));
            y += 6;
            if (g.Phase == Phase.Over)
            {
                string won = g.Winner < 0 ? "NOBODY WINS" : watching ? You(g.Winner) + " WINS" : g.Winner == me ? "YOU WIN" : "RIVAL WINS";
                T(won, x, y, g.Winner < 0 ? White : Yellow, won.Length > 10 ? 2 : 3); y += 34;
                for (int i = 0; i < 2; i++) { int p = watching ? i : i == 0 ? me : 1 - me; T(You(p), x, y + 8, TapesLook.Ink[p]); Spelled(g.Letters[p], x + 70, y, 3, false); y += 34; }
                if (g.Winner >= 0) T(g.Letters[1 - g.Winner] >= Rules.Word.Length ? You(1 - g.Winner) + " SPELLED " + Rules.Word : "FEWER LETTERS AFTER THE LAST TAPE", x, y + 2, Yellow);
                return;
            }
            if (g.Phase == Phase.Ruined)
            {
                T(g.Reel.Bailed ? "RUINED TAPE" : "BLANK TAPE", x, y, Red, 2); y += 26;
                T(g.Reel.Bailed ? $"{You(who)} HAVE TO LAND".Replace("RIVAL HAVE", "RIVAL HAS").Replace("1 HAVE", "1 HAS").Replace("2 HAVE", "2 HAS") : $"{g.Reel.Count} {(g.Reel.Count == 1 ? "MOVE" : "MOVES")} ON IT.", x, y, White); y += 12;
                T(g.Reel.Bailed ? "EVERYTHING ON THE TAPE." : $"IT TAKES {Rules.Fewest}.", x, y, White); y += 20;
                T(You(who, "YOUR", "THEIR") + " TURN IS GONE.", x, y, Yellow);
            }
            else
            {
                bool clean = g.Score >= Rules.Pass; float up = Mathf.Clamp01(t / 0.7f); int score = Mathf.RoundToInt(g.Score * (1f - (1f - up) * (1f - up)));
                T(watching ? You(who) + "'S COPY" : who == me ? "YOUR COPY" : "RIVAL'S COPY", x, y, White, 2);
                T(score + "%", x, y + 20, up < 1f ? White : clean ? Green : Red, 5);
                if (up >= 1f)
                {
                    if (clean) { T("CLEAN", x + 122, y + 26, Green, 2); T("NO LETTER", x + 122, y + 44, White); }
                    else { T("LETTER", x + 122, y + 20, White); Spelled(g.Letters[who], x + 122, y + 32, 3, t < 1.6f); }
                }
                y += 62;
                int n = g.Reel.Count, rows = n > 7 ? (n + 1) / 2 : n, tall = rows > 9 ? 8 : 10;
                for (int i = 0; i < n; i++)
                {
                    if (t < 0.15f + i * 0.05f) break;
                    var m = g.Reel.Moves[i]; int cx = x + (i >= rows ? 98 : 0), cy = y + i % Mathf.Max(1, rows) * tall;
                    page.Fill(cx, cy + 1, 5, 5, Grades[m.Grade == Grade.None ? 4 : (int)m.Grade]);
                    T(Name(m.Kind), cx + 9, cy, White);
                    if (n <= 7) T(Name(m.Grade), x + 98, cy, Grades[m.Grade == Grade.None ? 4 : (int)m.Grade]);
                }
            }
            if (t < Rules.Card || watching) return;
            int foot = 44 - 6 + h - 15;
            if (g.Ready(me)) T("WAITING FOR RIVAL", x, foot, Dim);
            else if (Mathf.Repeat(clock, 0.8f) < 0.6f) T(Key("[Space]", "[A]") + ": NEXT TAPE", x, foot, White);
            if (g.Computer < 0 && g.Ready(1 - me)) T("RIVAL ✓", x + w - 14, foot, Green, 1, 2);
        }

        void Spelled(int many, int x, int y, int size, bool fresh)
        {
            for (int k = 0; k < Rules.Word.Length; k++)
            {
                bool has = k < many, news = fresh && k == many - 1;
                if (news && Mathf.Repeat(clock, 0.16f) < 0.07f) has = false;
                T(has ? Rules.Word[k].ToString() : "-", x + k * (6 * size + 2), y, has ? Red : Dim, size);
            }
        }
    }
}
