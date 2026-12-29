using Rainbow.Sim;
using UnityEngine;

namespace Rainbow
{
    /// <summary>
    /// What is written over the race: both sacks along the top, how far each has come along the bottom, and in each player's
    /// own part of the screen what they have to know right now.
    /// </summary>
    public sealed class RainHud
    {
        static readonly Color Gold = new Color(1f, 0.77f, 0.2f), DarkGold = new Color(0.72f, 0.45f, 0.06f);
        static readonly Color[] Bands = { Make.Hex("#e8352b"), Make.Hex("#ff7d1a"), Make.Hex("#ffcf24"), Make.Hex("#35b849"), Make.Hex("#2aa5e6"), Make.Hex("#3a50dd"), Make.Hex("#9340d0") };

        readonly Course course = new Course();
        readonly float[] lost = new float[2], lostFor = new float[2], got = new float[2], gotFor = new float[2], homeFor = new float[2], shake = new float[2];
        readonly bool[] fell = new bool[2];
        readonly int[] was = { Rules.Coins, Rules.Coins };

        public void React(RainState s, Moment m)
        {
            if (m.Kind == Happening.Home) homeFor[m.Who] = 0.01f;
        }

        public void Tick(RainState s, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                var c = s.Carriers[p];
                bool falls = c.Doing == Doing.Lost;
                int d = c.Banked >= 0 || falls ? 0 : c.Count - was[p];
                was[p] = c.Count;
                if (falls && !fell[p]) { lost[p] = Rules.FallToll; lostFor[p] = 1.6f; gotFor[p] = 0f; shake[p] = 1f; } // the rest came back
                fell[p] = falls;
                // Losses that follow each other closely are one.
                if (d < 0) { lost[p] = lostFor[p] > 0f ? lost[p] - d : -d; lostFor[p] = 1.6f; shake[p] = 1f; }
                if (d > 0) { got[p] = gotFor[p] > 0f ? got[p] + d : d; gotFor[p] = 1.6f; }
                lostFor[p] = Mathf.Max(0f, lostFor[p] - dt);
                gotFor[p] = Mathf.Max(0f, gotFor[p] - dt);
                shake[p] = Mathf.Max(0f, shake[p] - dt * 2.5f);
                if (homeFor[p] > 0f) homeFor[p] += dt;
            }
        }

        public void Draw(RainState s, RainView view)
        {
            float w = UI.W;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                if (part.Value.x > 0f) UI.Fill(new Rect(r.x - 2f, 0f, 4f, UI.H), Color.black);
                if (s.Outcome == 0) Own(s, p, r);
            }
            for (int p = 0; p < 2; p++) Purse(s, p, w);
            Way(s, w);
        }

        /// <summary>A player's gold: a coin and how many of them.</summary>
        void Purse(RainState s, int p, float w)
        {
            var c = s.Carriers[p];
            bool home = c.Banked >= 0;
            const float wide = 322f, high = 92f;
            var r = new Rect(p == 0 ? 22f : w - 22f - wide, 18f, wide, high);
            UI.Panel(r, UI.Dark);
            UI.Fill(new Rect(p == 0 ? r.x : r.xMax - 6f, r.y, 6f, r.height), Make.PlayerColors[p]);
            float jog = shake[p] * 7f * Mathf.Sin(Time.unscaledTime * 55f);
            var coin = new Vector2(r.x + 62f + jog, r.y + high / 2f);
            UI.Circle(coin, 30f, DarkGold);
            UI.Circle(coin + new Vector2(-1.5f, -2f), 27f, Gold);
            UI.Circle(coin + new Vector2(-1.5f, -2f), 20f, new Color(0.9f, 0.62f, 0.12f));
            for (int k = 0; k < 3; k++) // a clover
            {
                float a = (90f + 120f * k) * Mathf.Deg2Rad;
                UI.Circle(coin + new Vector2(-1.5f + Mathf.Cos(a) * 6.5f, -2f - Mathf.Sin(a) * 6.5f), 6.4f, new Color(1f, 0.88f, 0.5f));
            }
            int n = home ? s.Total(p) : c.Count;
            bool few = !home && n <= 10;
            UI.Text(new Rect(r.x + 100f + jog, r.y + 4f, 92f, high - 8f), n.ToString(), n > 99 ? 46 : 60, few ? Color.Lerp(UI.Danger, Color.white, UI.Pulse(8f) * 0.5f) : Color.white, TextAnchor.MiddleLeft);
            var note = new Rect(r.x + 184f, r.y, wide - 194f, high);
            if (home) UI.Text(note, s.First == p ? $"IN THE POT\n<color=#{UI.Hex(Gold)}>+{Rules.FirstBonus} first</color>" : "IN THE POT", 20, Color.white, TextAnchor.MiddleLeft, true, 1);
            else if (lostFor[p] > 0f) UI.Text(note, "-" + lost[p], 42, UI.Alpha(UI.Danger, Mathf.Clamp01(lostFor[p] * 2f)), TextAnchor.MiddleLeft);
            else if (gotFor[p] > 0f) UI.Text(note, "+" + got[p], 42, UI.Alpha(Gold, Mathf.Clamp01(gotFor[p] * 2f)), TextAnchor.MiddleLeft);
            else UI.Text(note, "coins", 24, UI.Muted, TextAnchor.MiddleLeft, true, 1);
        }

        /// <summary>The way from the start to the pot, with its flags and both of them on it.</summary>
        void Way(RainState s, float w)
        {
            float wide = Mathf.Min(980f, w - 620f), x = w / 2f - wide / 2f, y = UI.H - 46f;
            UI.Panel(new Rect(x - 34f, y - 22f, wide + 84f, 44f), UI.Dark);
            for (int k = 0; k < 7; k++) UI.Fill(new Rect(x + wide * k / 7f, y - 4f, wide / 7f + 1f, 8f), Bands[k]);
            foreach (var f in course.Flags) UI.Fill(new Rect(x + wide * course.Along(f) - 1.5f, y - 9f, 3f, 18f), new Color(1f, 1f, 1f, 0.75f));
            var pot = new Vector2(x + wide + 24f, y);
            UI.Circle(pot + new Vector2(0f, -7f), 11f, Gold);
            UI.Circle(pot + new Vector2(0f, 2f), 14f, new Color(0.16f, 0.17f, 0.21f));
            UI.Fill(new Rect(pot.x - 15f, pot.y - 9f, 30f, 5f), new Color(0.3f, 0.32f, 0.38f));
            int me = GameManager.LocalPlayer;
            for (int i = 0; i < 2; i++)
            {
                int p = me == 0 ? 1 - i : i; // whoever sits here goes on top
                var c = s.Carriers[p];
                float along = c.Doing == Doing.Pour ? 1f : course.Along(c.At);
                var at = new Vector2(x + wide * along, y);
                UI.Circle(at, 15f, UI.Ink);
                UI.Circle(at, 12f, Make.PlayerColors[p]);
            }
        }

        void Own(RainState s, int p, Rect r)
        {
            var c = s.Carriers[p];
            float x = r.center.x;
            var rival = Make.PlayerColors[1 - p];
            string name = p == 0 ? "BLUE" : "RED";
            if (homeFor[p] > 0f && homeFor[p] < 4f)
            {
                float a = Mathf.Clamp01(4f - homeFor[p]);
                UI.Text(new Rect(x - 400f, 190f, 800f, 80f), $"{c.Banked} COINS HOME", 58, UI.Alpha(Gold, a));
                if (s.First == p) UI.Text(new Rect(x - 400f, 262f, 800f, 46f), $"First at the pot: +{Rules.FirstBonus}", 30, UI.Alpha(Color.white, a));
            }
            if (c.Banked >= 0)
            {
                if (homeFor[p] >= 4f) UI.Text(new Rect(x - 400f, 190f, 800f, 50f), $"Waiting for {UI.Colored(name, rival)}", 32, Color.white);
                return;
            }
            float y = 176f;
            if (s.First == 1 - p)
            {
                int left = Mathf.CeilToInt(s.LastCall);
                float beat = 1f - Mathf.Repeat(s.LastCall, 1f);
                UI.Text(new Rect(x - 400f, y, 800f, 50f), $"{UI.Colored(name, rival)} IS HOME WITH {s.Total(1 - p)}", 32, Color.white);
                UI.Text(new Rect(x - 200f, y + 40f, 400f, 110f), left.ToString(), left <= 5 ? 92 + (int)(14f * (1f - beat)) : 74, left <= 5 ? UI.Danger : UI.Accent);
                y += 160f;
            }
            if (c.EmptyFor > 0f)
            {
                float left = Mathf.Max(0f, Rules.EmptyFor - c.EmptyFor);
                var box = new Rect(x - 270f, y, 540f, 118f);
                UI.Panel(box, UI.Alpha(new Color(0.34f, 0.04f, 0.05f), 0.72f + 0.2f * UI.Pulse(9f)));
                UI.Text(new Rect(box.x, box.y + 8f, box.width, 54f), $"EMPTY SACK  {left:0.0}", 42, Color.white);
                UI.Text(new Rect(box.x, box.y + 64f, box.width, 40f), "Pick up a coin!", 27, UI.Accent, TextAnchor.MiddleCenter, true, 1);
            }
            else if (c.Doing == Doing.Lost) UI.Text(new Rect(x - 400f, y, 800f, 60f), $"-{Rules.FallToll} COINS", 46, UI.Danger);
        }
    }
}
