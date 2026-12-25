using Masked.Sim;
using UnityEngine;

namespace Masked
{
    /// <summary>The errand lists, the chimes, and who it was in the end.</summary>
    public static class BallHud
    {
        /// <summary>In the order of Place: the errand, and what everybody hears about it.</summary>
        static readonly string[] Errands = { "Sip the punch", "Study the painting", "Wind the clock", "Play the piano", "Smell the roses" };
        static readonly string[] Heard = { "Somebody sipped the punch", "Somebody studied the painting", "Somebody wound the clock", "Somebody played the piano", "Somebody smelled the roses" };

        public static void Draw(BallState s, BallView view)
        {
            for (int p = 0; p < 2; p++) List(s, p);

            if (s.End == Ending.None && view.SinceChime < 3.5f && s.LastChime >= 0)
            {
                float a = Mathf.Clamp01(3.5f - view.SinceChime);
                var r = new Rect(UI.W / 2f - 290f, UI.H - 92f, 580f, 60f);
                UI.Panel(r, UI.Alpha(UI.Dark, 0.92f * a));
                UI.Text(r, Heard[s.LastChime], 30, UI.Alpha(UI.Accent, a), TextAnchor.MiddleCenter, true, 1);
            }
            foreach (var g in s.Guests)
            {
                if (g.Gun <= 0f || s.End != Ending.None) continue;
                var at = view.OnHud(g.At, 2.2f);
                UI.Circle(at + Vector2.down * 14f, 21f, UI.Danger);
                UI.Text(new Rect(at.x - 30f, at.y - 34f, 60f, 40f), "!", 34, Color.white);
            }
            if (s.End != Ending.None) Over(s, view);
        }

        static void List(BallState s, int p)
        {
            var c = Make.PlayerColors[p];
            var r = new Rect(p == 0 ? 30f : UI.W - 370f, 18f, 340f, 176f);
            UI.Panel(r, UI.Dark);
            UI.Fill(new Rect(p == 0 ? r.x + 14f : r.xMax - 18f, r.y + 16f, 4f, r.height - 32f), c);
            for (int i = 0; i < s.List.Length; i++)
            {
                bool done = (s.Done[p] & 1 << i) != 0;
                float y = r.y + 12f + i * 36f;
                var spot = new Vector2(r.x + 46f, y + 17f);
                UI.Circle(spot, 13f, done ? c : new Color(1f, 1f, 1f, 0.12f));
                if (done) UI.Tick(spot, 18f, Color.white);
                UI.Text(new Rect(r.x + 72f, y, r.width - 90f, 34f), Errands[s.List[i]], 24, done ? UI.Muted : Color.white, TextAnchor.MiddleLeft, true, 0);
            }
            var foot = new Rect(r.x + 34f, r.yMax - 48f, r.width - 68f, 32f);
            if (s.LieLow[p] > 0f)
            {
                UI.Bar(new Rect(foot.x + 116f, foot.y + 6f, foot.width - 116f, 20f), s.LieLow[p] / Rules.LieLow, UI.Muted);
                UI.Text(foot, "LIE LOW", 20, UI.Muted, TextAnchor.MiddleLeft, true, 0);
            }
            else UI.Text(foot, "NEXT ERRAND COUNTS", 20, c, TextAnchor.MiddleLeft, true, 0);
        }

        static void Over(BallState s, BallView view)
        {
            for (int p = 0; p < 2; p++)
            {
                if (s.Who[p] < 0) continue;
                var at = view.OnHud(s.Guests[s.Who[p]].At, s.Guests[s.Who[p]].Down ? 0.9f : 2.1f);
                var tag = new Rect(at.x - 80f, at.y - 44f, 160f, 38f);
                UI.Panel(tag, Make.Shade(Make.PlayerColors[p], 0.6f));
                UI.Text(tag, Make.PlayerName(p).ToUpper(), 22, Color.white, TextAnchor.MiddleCenter, true, 1);
            }
            string won = s.Winner >= 0 ? Make.PlayerName(s.Winner) : "", lost = s.Winner >= 0 ? Make.PlayerName(1 - s.Winner) : "";
            string text;
            switch (s.End)
            {
                case Ending.Errands: text = s.Winner < 0 ? "Both ran every errand" : won + " ran every errand"; break;
                case Ending.Caught: text = s.Winner < 0 ? "They shot each other" : won + " shot " + lost; break;
                case Ending.WrongGuest: text = s.Winner < 0 ? "Both shot an innocent guest" : lost + " shot an innocent guest"; break;
                default: text = s.Winner < 0 ? "Midnight, and nobody is ahead" : "Midnight: " + won + " did more errands"; break;
            }
            var r = new Rect(UI.W / 2f - 420f, UI.H - 112f, 840f, 78f);
            UI.Panel(r, UI.Dark);
            UI.Text(r, text, 36, s.Winner >= 0 ? Make.PlayerColors[s.Winner] : Color.white);
        }
    }
}
