using System.Collections.Generic;
using Strip.Sim;
using UnityEngine;

namespace Strip
{
    /// <summary>
    /// What's written over the picture. Most of all the track: notes come in from the right, and what they reach on the left is the pedal
    /// in the middle and the lever around it, so an arrow is pushed the way it points. Above it the revs, which are in the green just
    /// when an arrow is due, and the power that keeping time gives. And big words, as in any comic.
    /// </summary>
    public sealed class StripHud
    {
        static readonly Color Ink = StripPrint.Ink, Paper = new Color(1f, 0.97f, 0.88f), Yellow = new Color(1f, 0.83f, 0.16f), Mint = new Color(0.36f, 0.90f, 0.52f), Orange = new Color(1f, 0.56f, 0.16f),
            Red = new Color(1f, 0.27f, 0.23f), Grey = new Color(0.70f, 0.66f, 0.74f), Lilac = new Color(0.88f, 0.82f, 0.96f), White = Color.white;
        const float Top = 806f, High = 206f, Row = 62f; // the track; up and down from its middle are the two ends of the lever

        /// <summary>One player's own part of it, on every machine that shows them.</summary>
        sealed class Side
        {
            public float Knob = -1f, Needle = Rules.Idle, Power = Rules.GrooveAtStart, Hit, Word, Tap, Row;
            public string Said = "", Small = "", Judged = "", Count = "";
            public Color Color, Mark;
            public float Turn, Lost = float.NegativeInfinity;
        }

        readonly Side[] sides = { new Side(), new Side() };
        int said;

        public StripHud() => StripPrint.Prepare();

        // ---------------------------------------------------------------- what happens

        static readonly string[] loud = { "KA-CHUNK!", "VRROOOM!", "WHAAAM!", "KA-CHAK!", "ZZROOOM!", "BAMMM!" };

        public void React(Runner run, Moment m)
        {
            if (m.Kind == Happening.Run) { foreach (var x in sides) { x.Word = x.Tap = x.Hit = x.Row = 0f; x.Lost = float.NegativeInfinity; } return; }
            if (m.Who > 1) return;
            var s = sides[m.Who]; var c = run.Meet.Cars[m.Who]; var g = (Grade)m.What;
            switch (m.Kind)
            {
                case Happening.Foul: Say(s, "RED LIGHT!", "Too soon! Your engine is dead for a moment", Red); break;
                case Happening.Launch:
                    if (c.Fouls > 0) break;
                    if (g == Grade.Perfect) Say(s, "VRROOOOM!", "Perfect start", Yellow); else if (g == Grade.Good) Say(s, "VROOM!", "Good start", Mint); else Say(s, "ZZZ...", "Late start", Grey);
                    break;
                case Happening.Shift:
                    if (g == Grade.Perfect) Say(s, loud[said++ % loud.Length], "Perfect shift", Yellow);
                    else if (g == Grade.Good) Say(s, "KLUNK!", "Good shift", Mint);
                    else if (g == Grade.Late) Say(s, "SPUTTER...", "Late shift", Grey);
                    else Say(s, "KRRRNCH!", "Too early: wait for the arrow", Red);
                    break;
                case Happening.Tap:
                    s.Tap = 1f;
                    s.Judged = g == Grade.Perfect ? "PERFECT" : g == Grade.Good ? "GOOD" : g == Grade.Missed ? "MISSED" : "OFF BEAT";
                    s.Mark = g == Grade.Perfect ? Yellow : g == Grade.Good ? Mint : Red;
                    if (g == Grade.Perfect || g == Grade.Good) s.Hit = 1f;
                    if (g == Grade.Missed && c.Note > 0) s.Lost = run.Meet.Chart.Taps[Mathf.Min(c.Note, run.Meet.Chart.Taps.Length) - 1];
                    if (c.Streak > 0 && c.Streak % 10 == 0) { s.Row = 1f; s.Count = c.Streak + " IN A ROW!"; }
                    break;
            }
        }

        void Say(Side s, string what, string small, Color c) { s.Said = what; s.Small = small; s.Color = c; s.Word = 1f; s.Turn = said++ % 2 == 0 ? -7f : 5f; }

        public void Update(Runner run, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                ref var c = ref run.Meet.Cars[p]; var s = sides[p];
                float go(float now, float speed) => Mathf.MoveTowards(now, 0f, dt * speed);
                s.Word = go(s.Word, 1.05f); s.Tap = go(s.Tap, 2.2f); s.Hit = go(s.Hit, 6f); s.Row = go(s.Row, 0.8f);
                s.Needle = Mathf.Lerp(s.Needle, c.Revs, 1f - Mathf.Exp(-40f * dt));
                s.Power = Mathf.Lerp(s.Power, c.Groove, 1f - Mathf.Exp(-14f * dt));
                s.Knob = Mathf.MoveTowards(s.Knob, c.Gear < 1 ? -1f : Rules.Row(c.Gear), dt * 26f);
            }
        }

        // ---------------------------------------------------------------- bits and pieces

        static void Put(Texture t, Vector2 at, float size, Color c, float turn = 0f, float tall = 1f)
        {
            var was = GUI.matrix;
            if (turn != 0f) GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, turn), Vector3.one) * Matrix4x4.Translate(-at);
            UI.Image(new Rect(at.x - size, at.y - size * tall, size * 2f, size * 2f * tall), t, c);
            GUI.matrix = was;
        }

        static Color Faded(Color c, float a) { c.a *= a; return c; }

        /// <summary>A box with a line of ink around it, and its shadow.</summary>
        static void Box(Rect r, Color c, float a = 1f, float shadow = 7f)
        {
            if (shadow > 0f) UI.Fill(new Rect(r.x + shadow, r.y + shadow, r.width, r.height), Faded(Ink, 0.55f * a));
            UI.Fill(r, Faded(Ink, a));
            UI.Fill(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), Faded(c, a));
        }

        /// <summary>What the storyteller says, in a box as wide as that takes. Words in [brackets] are keys.</summary>
        static void Caption(float x, float y, string text, Color c, int size = 32, float a = 1f)
        {
            string plain = text.Replace("[", " ").Replace("]", " ");
            float wide = UI.MeasureComic(plain, size) + 44f;
            var r = new Rect(x - wide / 2f, y, wide, size + 24f);
            Box(r, c, a);
            float at = r.x + 22f;
            foreach (var bit in text.Replace("]", "[").Split('['))
            {
                bool key = bit.Length > 0 && text.Contains("[" + bit + "]");
                string word = key ? " " + bit + " " : bit;
                float w = UI.MeasureComic(word, size);
                if (key) UI.Fill(new Rect(at + 2f, r.y + 9f, w - 4f, r.height - 18f), Faded(Ink, a));
                UI.Comic(new Rect(at, r.y, w, r.height), word, size, Faded(key ? White : Ink, a), TextAnchor.MiddleLeft);
                at += w;
            }
        }

        static string Gas => Controls.Say("SPACE", "RT");
        static string Push(int gear)
        {
            bool up = Rules.Row(gear) > 0;
            return Controls.OnPad ? up ? "STICK UP" : "STICK DOWN" : Controls.Say(up ? "W" : "S");
        }

        // ---------------------------------------------------------------- all of it

        public void Draw(Runner run, bool racing, float turned)
        {
            var meet = run.Meet;
            for (int p = 0; p < 2; p++)
            {
                var view = GameManager.ViewportFor(p);
                if (!view.HasValue) continue;
                var r = new Rect(view.Value.x * UI.W, 0f, view.Value.width * UI.W, UI.H);
                ref var c = ref meet.Cars[p];
                if (racing && turned < 0.5f && !c.Done && meet.Shown < 0f)
                {
                    var track = new Rect(r.x + r.width * 0.09f, Top, r.width * 0.82f, High);
                    float dial = 112f;
                    Revs(p, c, new Vector2(track.xMax - dial - 6f, Top - dial - 4f), dial);
                    float from = p == 0 ? r.center.x + 60f : track.x + 290f; // beside the car
                    Power(p, c, new Rect(from, Top - 58f, Mathf.Clamp(track.xMax - dial * 2f - 96f - from, 190f, 330f), 44f));
                    Track(p, c, run, track);
                    Lamps(run, c, new Vector2(r.center.x, 270f));
                    Help(p, c, run, new Vector2(r.x + r.width * (p == 0 ? 0.64f : 0.36f), 0f));
                }
                if (racing && turned < 0.5f) Where(run, r);
                if (turned < 0.5f) Words(p, r);
                Frame(r);
            }
            if (racing && turned < 0.6f) { Progress(run); Score(meet); TimeSlip(meet); }
        }

        /// <summary>Every picture has a margin of paper.</summary>
        static void Frame(Rect r)
        {
            const float white = 9f, line = 5f;
            void Edge(float w, float to, Color c)
            {
                UI.Fill(new Rect(r.x + to, r.y + to, r.width - 2f * to, w), c); UI.Fill(new Rect(r.x + to, r.yMax - w - to, r.width - 2f * to, w), c);
                UI.Fill(new Rect(r.x + to, r.y + to, w, r.height - 2f * to), c); UI.Fill(new Rect(r.xMax - w - to, r.y + to, w, r.height - 2f * to), c);
            }
            Edge(line, white, Ink); Edge(white, 0f, Paper);
        }

        // ---------------------------------------------------------------- the track

        void Track(int p, in Car c, Runner run, Rect r)
        {
            var chart = run.Meet.Chart; var s = sides[p]; var team = StripLook.Paint(p);
            float now = run.Now, beat = chart.Beat, middle = r.center.y, hit = r.x + 150f, pace = 262f; // pixels a beat
            float At(float when) => hit + (when - now) / beat * pace;
            float pulse = Mathf.Exp(-5f * Mathf.Repeat(now / beat, 1f));
            Box(r, Paper);
            var inner = new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f);
            UI.Fill(inner, new Color(1f, 0.92f, 0.70f));
            for (float x = inner.x; x < inner.xMax; x += 184f) Clipped(new Rect(x, inner.yMax - 92f, 184f, 92f), inner, StripPrint.Dots, new Color(1f, 0.74f, 0.36f, 0.55f));

            // Beats, and a thicker line for the first of every four.
            for (int k = Mathf.CeilToInt((now + (inner.x - hit) / pace * beat) / beat); ; k++)
            {
                float x = At(k * beat);
                if (x > inner.xMax - 4f) break;
                if (k < -Chart.Intro) continue;
                bool one = (k % 4 + 4) % 4 == 0;
                UI.Fill(new Rect(x - (one ? 2f : 1f), inner.y, one ? 4f : 2f, inner.height), Faded(Ink, one ? 0.30f : 0.14f));
            }

            // The pedal, with the lever's slot behind it. The end to push it to next is open.
            int next = Mathf.Min(c.Gear + 1, Rules.Gears), way = c.Gear < Rules.Gears ? Rules.Row(next) : 0;
            float due = chart.Due(c.Gear), left = due - now;
            bool soon = way != 0 && left < beat * 0.5f, late = way != 0 && left < -Rules.ShiftGood;
            UI.Fill(new Rect(hit - 15f, middle - Row, 30f, Row * 2f), Ink); UI.Fill(new Rect(hit - 9f, middle - Row, 18f, Row * 2f), new Color(0.42f, 0.36f, 0.56f));
            foreach (int end in new[] { 1, -1 }) Put(StripPrint.Ring, new Vector2(hit, middle - end * Row), end == way ? 42f + 5f * pulse : 34f, end == way ? soon ? Yellow : White : Grey);
            if (way != 0) Put(way > 0 ? StripPrint.Up : StripPrint.Down, new Vector2(hit, middle - way * (Row + 4f)), 19f, soon ? Yellow : White);
            Put(StripPrint.Disc, new Vector2(hit, middle), 45f + 5f * pulse, new Color(0.30f, 0.24f, 0.44f));
            UI.Comic(new Rect(hit - 40f, middle - 22f, 80f, 44f), "GAS", 28, White);
            Put(StripPrint.Ring, new Vector2(hit, middle), 48f + 5f * pulse + 10f * s.Hit, s.Hit > 0f ? Color.Lerp(White, s.Mark, s.Hit) : White);
            if (s.Hit > 0f) Put(StripPrint.Burst, new Vector2(hit, middle), 40f + 46f * (1f - s.Hit), Faded(s.Mark, s.Hit), 40f * s.Hit);
            Put(StripPrint.Disc, new Vector2(hit, middle - s.Knob * Row), 34f, team);
            if (c.Gear > 0) UI.Comic(new Rect(hit - 30f, middle - s.Knob * Row - 30f, 60f, 60f), c.Gear.ToString(), 40, White, TextAnchor.MiddleCenter, 2.5f);

            // One that got away.
            if (now - s.Lost < 0.6f && At(s.Lost) > inner.x + 30f) Put(StripPrint.Disc, new Vector2(At(s.Lost), middle), 30f, Faded(Grey, 0.8f));
            // The gas: from the last to come to the first.
            int last = c.Note;
            while (last < chart.Taps.Length && At(chart.Taps[last]) < inner.xMax - 34f) last++;
            for (int i = last - 1; i >= c.Note; i--) Put(StripPrint.Disc, new Vector2(Mathf.Max(At(chart.Taps[i]), inner.x + 34f), middle), 33f, team);
            // And the gears. One that is overdue stays where it is until it's in.
            for (int g = Rules.Gears - 1; g >= c.Gear; g--)
            {
                float x = Mathf.Max(At(chart.Shifts[g]), hit);
                if (x > inner.xMax - 50f) continue;
                bool first = g == c.Gear, up = Rules.Row(g + 1) > 0;
                var color = first && late ? UI.Pulse(24f) > 0.5f ? Red : Yellow : Yellow;
                var at = new Vector2(x, middle - Rules.Row(g + 1) * Row);
                if (x > hit + 8f) { UI.Fill(new Rect(x - 9f, inner.y, 18f, inner.height), Ink); UI.Fill(new Rect(x - 5f, inner.y, 10f, inner.height), color); }
                Put(StripPrint.Burst, at, 62f + (first ? 6f * pulse : 0f), color, x * 0.12f);
                Put(up ? StripPrint.Up : StripPrint.Down, at, 34f, White);
                if (x > hit + 90f) UI.Comic(new Rect(x + 14f, middle + Rules.Row(g + 1) * (Row - 6f) - 24f, 120f, 48f), Name(g + 1), 34, Ink, TextAnchor.MiddleLeft);
            }
            if (s.Tap > 0f)
            {
                float a = Mathf.Clamp01(s.Tap * 3f), jump = 14f * Mathf.Clamp01((1f - s.Tap) * 7f);
                UI.Comic(new Rect(hit - 150f, r.y - 38f - jump, 300f, 50f), s.Judged, 36, Faded(s.Mark, a), TextAnchor.MiddleCenter, 3.5f);
            }
        }

        static string Name(int gear) => gear == 1 ? "1ST" : gear == 2 ? "2ND" : gear == 3 ? "3RD" : gear + "TH";

        /// <summary>A picture, or as much of its left side as fits.</summary>
        static void Clipped(Rect r, Rect within, Texture t, Color c)
        {
            float wide = Mathf.Min(r.width, within.xMax - r.x);
            var was = GUI.color; GUI.color = c;
            GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, wide, r.height), t, new Rect(0f, 0f, wide / r.width, 0.5f));
            GUI.color = was;
        }

        // ---------------------------------------------------------------- the engine

        void Revs(int p, in Car c, Vector2 at, float size)
        {
            var s = sides[p];
            bool green = c.Moving && c.Dead <= 0f && c.Revs >= Rules.GreenLow && c.Revs <= Rules.GreenHigh, over = c.Cut > 0f && c.Moving;
            if (green || over) Put(StripPrint.Burst, at, size * 1.52f, over ? Red : Mint, UI.Pulse(20f) > 0.5f ? 0f : 12f);
            Put(StripPrint.Disc, at + new Vector2(6f, 7f), size, Faded(Ink, 0.5f));
            Put(StripPrint.Dial, at, size, White);
            for (int i = 1; i < 9; i += 1)
            {
                float a = Mathf.Lerp(StripPrint.From, StripPrint.To, i * 1000f / StripPrint.Full) * Mathf.Deg2Rad;
                UI.Comic(new Rect(at.x + Mathf.Sin(a) * size * 0.56f - 20f, at.y - Mathf.Cos(a) * size * 0.56f - 20f, 40f, 40f), i.ToString(), 22, Ink);
            }
            float turn = Mathf.Lerp(StripPrint.From, StripPrint.To, (s.Needle + (over ? 110f * Mathf.Sin(Time.time * 90f) : 0f)) / StripPrint.Full);
            Put(StripPrint.Needle, at, size, c.Dead > 0f ? Grey : Red, turn);
            Put(StripPrint.Disc, at, 34f, StripLook.Paint(p));
            UI.Comic(new Rect(at.x - 34f, at.y - 34f, 68f, 68f), c.Gear > 0 ? c.Gear.ToString() : "N", 44, White, TextAnchor.MiddleCenter, 3f);
            UI.Comic(new Rect(at.x - 100f, at.y + size * 0.30f, 200f, 44f), Mathf.RoundToInt(c.V * 3.6f).ToString(), 38, White, TextAnchor.MiddleCenter, 3.5f);
            UI.Comic(new Rect(at.x - 100f, at.y + size * 0.30f + 34f, 200f, 26f), "KM/H", 20, White, TextAnchor.MiddleCenter, 2.5f);
        }

        /// <summary>How well the engine is fed, and how many beats in a row did that.</summary>
        void Power(int p, in Car c, Rect r)
        {
            var s = sides[p];
            Box(r, Lilac);
            const int parts = 12;
            float x = r.x + 100f, wide = (r.width - 110f) / parts;
            UI.Comic(new Rect(r.x + 12f, r.y, 90f, r.height), "POWER", 30, Ink, TextAnchor.MiddleLeft);
            var color = c.Push > 0f ? Yellow : s.Power < 0.3f ? Red : s.Power < 0.7f ? Orange : Mint;
            for (int i = 0; i < parts; i++)
            {
                float full = Mathf.Clamp01(s.Power * parts - i);
                var bit = new Rect(x + i * wide, r.y + 9f, wide - 3f, r.height - 18f);
                UI.Fill(bit, Faded(Ink, 0.22f));
                if (full > 0f) UI.Fill(new Rect(bit.x, bit.y, bit.width * full, bit.height), Ink);
                if (full > 0.5f) UI.Fill(new Rect(bit.x + 2f, bit.y + 2f, bit.width - 4f, bit.height - 4f), color);
            }
            if (c.Dead > 0f && c.Fouls > 0) UI.Comic(new Rect(r.x, r.y - 44f, r.width, 40f), "ENGINE DEAD", 32, Red, TextAnchor.MiddleLeft, 3f);
            else if (s.Row > 0f) UI.Comic(new Rect(r.x, r.y - 50f - 8f * s.Row, r.width, 44f), s.Count, 40, Faded(Yellow, Mathf.Clamp01(s.Row * 3f)), TextAnchor.MiddleLeft, 4f);
            else if (c.Streak > 2) UI.Comic(new Rect(r.xMax + 18f, r.y, 120f, r.height), "x" + c.Streak, 36, White, TextAnchor.MiddleLeft, 3f);
        }

        // ---------------------------------------------------------------- words

        void Words(int p, Rect r)
        {
            var s = sides[p];
            if (s.Word <= 0f) return;
            float t = 1f - s.Word, grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.09f), 3f), size = Mathf.Lerp(0.4f, 1f, grow) * (1f + 0.10f * Mathf.Sin(Mathf.Clamp01(t / 0.22f) * Mathf.PI)), a = Mathf.Clamp01(s.Word * 5f);
            var at = new Vector2(r.center.x, 400f);
            var was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, s.Turn), Vector3.one * size) * Matrix4x4.Translate(-at);
            bool big = s.Color == Yellow;
            float wide = UI.MeasureComic(s.Said, big ? 108 : 86) * 0.5f + 90f;
            Put(StripPrint.Burst, at + new Vector2(8f, 9f), wide * 1.12f, Faded(Ink, 0.5f * a), 0f, 0.46f);
            Put(StripPrint.Burst, at, wide * 1.12f, Faded(s.Color == Grey ? Lilac : s.Color, a), 0f, 0.46f);
            UI.Comic(new Rect(at.x - 500f, at.y - 80f, 1000f, 150f), s.Said, big ? 108 : 86, Faded(s.Color == Yellow ? Red : White, a), TextAnchor.MiddleCenter, 7f);
            GUI.matrix = was;
            if (s.Small != "") Caption(at.x + 30f, at.y + 76f * size, s.Small.ToUpperInvariant(), White, 27, a);
        }

        /// <summary>As a new page of a comic begins: where this is. And what's on the radio.</summary>
        static void Where(Runner run, Rect r)
        {
            var meet = run.Meet;
            if (meet.Seed == 0 || meet.Shown >= 0f) return;
            float left = -run.Now / meet.Chart.Beat - 2f, a = Mathf.Clamp01(left * 2.5f); // gone before the last yellow light
            if (a <= 0f) return;
            float come(float after) { float t = Mathf.Clamp01((run.Clock - after) * 3f); return (1f - t) * (1f - t) * (1f - t) * -900f; }
            string where = Tour.Where[meet.Place], song = "SONG: " + Tour.Songs[meet.Place];
            float wide = UI.MeasureComic(where, 44) + 48f, less = UI.MeasureComic(song, 28) + 36f, x = r.x + 56f + come(0.5f), y = 246f;
            Box(new Rect(x, y, wide, 68f), Yellow, a);
            UI.Comic(new Rect(x, y, wide, 68f), where, 44, Faded(Ink, a));
            x = r.x + 86f + come(0.8f);
            Box(new Rect(x, y + 78f, less, 46f), Paper, a);
            UI.Comic(new Rect(x, y + 78f, less, 46f), song, 28, Faded(Ink, a));
        }

        /// <summary>What to do now, for as long as it's new.</summary>
        void Help(int p, in Car c, Runner run, Vector2 at)
        {
            var chart = run.Meet.Chart;
            float now = run.Now, beat = chart.Beat;
            bool learning = run.Meet.Run == 0;
            string what = null; var color = Yellow;
            if (!c.Moving)
            {
                if (c.Fouls > 0) what = c.Dead > 0f ? null : $"NOW PUSH [{Push(1)}]!";
                else if (now > Rules.ShiftGood) what = $"GO! PUSH [{Push(1)}]!";
                else if (learning) what = now > -beat * 0.85f ? $"NOW PUSH [{Push(1)}]!" : $"TAP [{Gas}] ON YELLOW, THEN PUSH [{Push(1)}] ON GREEN";
                else if (now < -beat * 4f) what = $"RUN {run.Meet.Run + 1}: FASTER! {chart.Tempo} BEATS A MINUTE";
            }
            else if (c.Gear < Rules.Gears)
            {
                float left = chart.Due(c.Gear) - now;
                if (left < -Rules.ShiftGood) { what = $"OUT OF REVS! PUSH [{Push(c.Gear + 1)}]!"; color = UI.Pulse(20f) > 0.5f ? Red : Yellow; }
                else if (learning && c.Gear < 4 && left < beat * 1.6f) what = $"SHIFT {(Rules.Row(c.Gear + 1) > 0 ? "UP" : "DOWN")} WITH THE ARROW: [{Push(c.Gear + 1)}]";
                else if (learning && c.Gear == 1) what = $"TAP [{Gas}] WHEN A DISC FILLS THE RING";
            }
            if (what == null) return;
            int size = at.y < 0f ? 28 : 32;
            if (at.y < 0f) at.x += UI.MeasureComic(what.Replace("[", " ").Replace("]", " "), size) / 2f + 22f; // it starts there
            Caption(at.x, Top - 126f, what, color, size);
        }

        // ---------------------------------------------------------------- the start lights, large

        static void Lamps(Runner run, in Car c, Vector2 at)
        {
            float now = run.Now;
            if (now > 0.9f || run.Clock < Rules.RollTime * 0.6f) return;
            float a = Mathf.Clamp01((0.9f - now) * 4f);
            int lit = run.Lights;
            bool foul = c.Fouls > 0;
            Box(new Rect(at.x - 190f, at.y - 50f, 380f, 100f), new Color(0.24f, 0.19f, 0.36f), a);
            for (int i = 0; i < 4; i++)
            {
                var spot = new Vector2(at.x + (i - 1.5f) * 88f, at.y);
                var color = foul ? Red : i < 3 ? Yellow : Mint;
                bool on = foul || (i < 3 ? lit >= i + 1 && lit <= Rules.Ambers : lit > Rules.Ambers), just = on && !foul && lit == i + 1;
                if (just) Put(StripPrint.Burst, spot, 40f + 44f * Mathf.Exp(-3f * Mathf.Repeat(now / run.Meet.Chart.Beat, 1f)), Faded(White, a), i * 30f);
                Put(StripPrint.Disc, spot, 37f, Faded(on ? color : Color.Lerp(color, new Color(0.14f, 0.10f, 0.24f), 0.78f), a));
            }
        }

        // ---------------------------------------------------------------- the race

        /// <summary>How far both are: the strip as a line.</summary>
        static void Progress(Runner run)
        {
            var meet = run.Meet;
            if (meet.Shown >= 0f) return;
            float w = Mathf.Min(700f, UI.W * 0.42f), x = UI.W / 2f - w / 2f, y = 174f;
            Box(new Rect(x - 30f, y - 27f, w + 60f, 54f), Paper);
            UI.Fill(new Rect(x, y - 2f, w, 4f), Faded(Ink, 0.35f));
            for (int i = 0; i < 5; i++) UI.Fill(new Rect(x + w + (i % 2 == 0 ? 0f : 8f), y - 20f + i * 8f, 8f, 8f), Ink);
            float one = run.At(0), two = run.At(1), gap = one - two;
            int front = gap >= 0f ? 0 : 1;
            for (int k = 0; k < 2; k++)
            {
                int p = front == 0 ? 1 - k : k; // whoever leads goes on top
                float t = Mathf.Clamp01((p == 0 ? one : two) / Rules.Length), up = p == 0 ? -7f : 7f;
                var at = new Vector2(x + t * w, y + up);
                UI.Fill(new Rect(x, at.y - 3f, Mathf.Max(4f, t * w), 6f), StripLook.Paint(p));
                Put(StripPrint.Disc, at, 15f, StripLook.Paint(p));
            }
            if (Mathf.Abs(gap) > 0.5f && meet.Winner < 0) UI.Comic(new Rect(UI.W / 2f - 200f, y + 28f, 400f, 34f), $"{Mathf.Abs(gap):0.0} M AHEAD", 27, Make.PlayerColors[front], TextAnchor.MiddleCenter, 3f);
        }

        /// <summary>Runs won so far, either side of the line.</summary>
        static void Score(Meet meet)
        {
            if (meet.Shown >= 0f) return;
            float w = Mathf.Min(700f, UI.W * 0.42f), y = 174f;
            for (int p = 0; p < 2; p++)
                for (int i = 0; i < Rules.ToWin; i++)
                {
                    var at = new Vector2(UI.W / 2f + (p == 0 ? -1f : 1f) * (w / 2f + 60f + i * 44f), y);
                    bool won = i < meet.Wins[p];
                    Put(won ? StripPrint.Burst : StripPrint.Disc, at, won ? 27f : 16f, won ? StripLook.Paint(p) : Faded(Lilac, 0.8f));
                }
        }

        /// <summary>What the timing tower prints after a run.</summary>
        static void TimeSlip(Meet meet)
        {
            if (meet.Shown < 0f) return;
            float t = Mathf.Clamp01(meet.Shown * 3.2f), slide = (1f - t) * (1f - t) * 90f, a = t;
            var r = new Rect(UI.W / 2f - 790f, 232f - slide, 620f, 470f);
            Box(r, Paper, a, 11f);
            void Say(float x, float y, float w, string what, int size, Color c, TextAnchor how = TextAnchor.MiddleCenter, float line = 0f) => UI.Comic(new Rect(r.x + x, r.y + y, w, size + 12f), what, size, Faded(c, a), how, line);
            UI.Fill(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, 56f), Faded(Yellow, a)); UI.Fill(new Rect(r.x, r.y + 60f, r.width, 4f), Faded(Ink, a));
            Say(0f, 8f, r.width, $"RUN {meet.Run + 1}", 40, Ink);
            for (int p = 0; p < 2; p++)
            {
                float x = p == 0 ? 222f : 416f;
                UI.Fill(new Rect(r.x + x, r.y + 78f, 178f, 42f), Faded(Ink, a)); UI.Fill(new Rect(r.x + x + 3f, r.y + 81f, 172f, 36f), Faded(StripLook.Paint(p), a));
                Say(x, 80f, 178f, p == 0 ? "LEFT LANE" : "RIGHT LANE", 26, White);
            }
            string[] names = { "TIME", "BEATS HIT", "IN A ROW", "PERFECT SHIFTS", "TOP SPEED" };
            for (int i = 0; i < names.Length; i++)
            {
                float y = 128f + i * 43f;
                Say(28f, y, 200f, names[i], 27, Ink, TextAnchor.MiddleLeft);
                float v(in Slip s) => i == 0 ? s.Time : i == 1 ? s.Hits / Mathf.Max(1f, s.Chances) : i == 2 ? s.Best : i == 3 ? s.Perfects : s.Trap * 3.6f;
                float one = v(meet.Slips[0]), two = v(meet.Slips[1]);
                for (int p = 0; p < 2; p++)
                {
                    ref var s = ref meet.Slips[p];
                    float mine = p == 0 ? one : two, other = p == 0 ? two : one, x = p == 0 ? 222f : 416f;
                    bool there = i > 0 || mine > 0f, better = there && (i > 0 ? mine > other : mine < other || other <= 0f);
                    // The better one is marked.
                    if (better) UI.Fill(new Rect(r.x + x + 14f, r.y + y + 2f, 150f, 36f), Faded(Yellow, 0.75f * a));
                    Say(x, y, 178f, !there ? "-" : i == 0 ? $"{mine:0.000}" : i == 1 ? $"{s.Hits} / {s.Chances}" : i == 4 ? $"{mine:0} KM/H" : $"{mine:0}", 29, better ? Ink : Faded(Ink, 0.62f));
                }
            }
            UI.Fill(new Rect(r.x, r.y + 356f, r.width, 4f), Faded(Ink, a));
            if (meet.Winner == Meet.Nobody || meet.Winner < 0) { Say(0f, 384f, r.width, "NOBODY WINS THIS ONE", 44, Ink); return; }
            int won = meet.Winner;
            UI.Fill(new Rect(r.x + 4f, r.y + 360f, r.width - 8f, r.height - 364f), Faded(StripLook.Paint(won), a));
            Say(0f, 364f, r.width, $"{Make.PlayerName(won).ToUpperInvariant()} WINS THE {(meet.Champion >= 0 ? "MEET" : "RUN")}!", 46, White, TextAnchor.MiddleCenter, 4f);
            ref var s0 = ref meet.Slips[won]; ref var s1 = ref meet.Slips[1 - won];
            string by = s1.Time <= 0f ? "" : $"BY {s1.Time - s0.Time:0.000} S     ";
            Say(0f, 420f, r.width, $"{by}{meet.Wins[0]} : {meet.Wins[1]}", 30, White, TextAnchor.MiddleCenter, 3f);
        }
    }
}
