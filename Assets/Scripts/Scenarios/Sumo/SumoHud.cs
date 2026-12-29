using Sumo.Sim;
using UnityEngine;
using Move = SumoGrapple.Move;

namespace Sumo
{
    /// <summary>
    /// What is written over it, on slips of paper. In the corners how soon each can dash and plant again, and how much longer the rice lasts.
    /// At the top, in a grapple: what to press, then what both have done.
    /// </summary>
    public static class SumoHud
    {
        public static readonly Color Paper = new Color(0.955f, 0.918f, 0.835f);
        static readonly Color Ink = SumoMarks.Ink, Gold = new Color(0.80f, 0.55f, 0.13f), Seal = new Color(0.76f, 0.13f, 0.09f), Shade = new Color(0.90f, 0.845f, 0.735f);
        static readonly string[] names = { "BRACE", "PUSH", "YANK" }; // in the order of SumoGrapple.Move
        static readonly Move[] order = { Move.Push, Move.Brace, Move.Yank };

        public static void Draw(SumoState s)
        {
            for (int i = 0; i < 2; i++) Corner(s.Balls[i], i);
            if (s.Hold.On) Grapple(s.Hold);
        }

        /// <summary>A slip of paper with a line of ink round it.</summary>
        static void Slip(Rect r, float there = 1f)
        {
            UI.Fill(new Rect(r.x + 5f, r.y + 6f, r.width, r.height), UI.Alpha(Ink, 0.30f * there));
            UI.Fill(r, UI.Alpha(Ink, there));
            UI.Fill(Within(r, 3f), UI.Alpha(Paper, there));
        }

        static Rect Within(Rect r, float by) => new Rect(r.x + by, r.y + by, r.width - by * 2f, r.height - by * 2f);

        // ---------------------------------------------------------------- in the corners

        static void Corner(Ball b, int i)
        {
            const float wide = 344f, high = 104f, band = 16f;
            bool left = i == 0;
            var c = SumoMarks.Players[i];
            var r = new Rect(left ? 40f : UI.W - 40f - wide, UI.H - 144f, wide, high);
            Slip(r);
            UI.Fill(new Rect(left ? r.x + 3f : r.xMax - 3f - band, r.y + 3f, band, high - 6f), c);
            var inside = new Rect(left ? r.x + band : r.x, r.y, wide - band, high);
            Meter(new Rect(inside.x, r.y + 8f, inside.width, 44f), "DASH", b.DashReady, b.DashReady >= 1f ? c : Dull(c));
            Meter(new Rect(inside.x, r.y + 52f, inside.width, 44f), "PLANT", b.PlantReady, b.Planted ? Gold : b.PlantReady >= 1f ? c : Dull(c));
            if (b.Giant <= 0f) return;
            var g = new Rect(r.x, r.y - 68f, wide, 56f);
            Slip(g);
            UI.Fill(new Rect(left ? g.x + 3f : g.xMax - 3f - band, g.y + 3f, band, g.height - 6f), Gold);
            Meter(new Rect(left ? g.x + band : g.x, g.y + 6f, wide - band, 44f), "GIANT", b.Giant, Color.Lerp(Gold, Seal, b.Giant < 0.25f ? UI.Pulse(14f) : 0.25f * UI.Pulse(6f)));
        }

        static Color Dull(Color c) => Color.Lerp(Color.Lerp(c, Ink, 0.35f), Paper, 0.35f);

        /// <summary>A stroke of the brush that gets longer, or shorter.</summary>
        static void Meter(Rect r, string name, float t, Color c)
        {
            UI.Title(new Rect(r.x + 18f, r.y, 110f, r.height), name, 21, Ink, TextAnchor.MiddleLeft);
            var bar = new Rect(r.x + 122f, r.center.y - 15f, r.width - 140f, 30f);
            Posts.PostsHud.Stroke(bar, 1f, UI.Alpha(Ink, 0.13f), false);
            Posts.PostsHud.Stroke(bar, t, c, false);
        }

        // ---------------------------------------------------------------- the grapple

        static Move Of(int n) => (Move)Mathf.Clamp(n, 0, 2);

        /// <summary>First what to press, then what both did. Whoever is ahead fills more of the bar.</summary>
        static void Grapple(Hold h)
        {
            Move did0 = Of(h.Did[0]), did1 = Of(h.Did[1]);
            var r = new Rect(UI.W / 2f - 430f, 148f, 860f, 304f); // below the round's clock
            Slip(r);

            // The names, or what they just did
            for (int p = 0; p < 2; p++)
            {
                string text = h.Showing ? names[(int)(p == 0 ? did0 : did1)] : Make.PlayerName(p).ToUpper();
                var c = !h.Showing || h.Won == p ? SumoMarks.Players[p] : UI.Alpha(Ink, h.Won < 0 ? 1f : 0.45f);
                UI.Title(new Rect(r.x + 28f, r.y + 16f, r.width - 56f, 46f), text, h.Showing ? 31 : 23, c, p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            }
            string title = "PICK A MOVE";
            if (h.Showing) title = h.Won < 0 ? "EVEN" : names[(int)(h.Won == 0 ? did0 : did1)] + " BEATS " + names[(int)(h.Won == 0 ? did1 : did0)];
            UI.Title(new Rect(r.x, r.y + 12f, r.width, 34f), title, 28, h.Showing && h.Won >= 0 ? SumoMarks.Players[h.Won] : Ink);
            UI.Note(new Rect(r.x, r.y + 45f, r.width, 24f), "Grapple  ·  " + Mathf.Min(h.Showing ? h.Played : h.Played + 1, SumoGrapple.Beats) + " of " + SumoGrapple.Beats, 19, UI.Alpha(Ink, 0.7f), TextAnchor.MiddleCenter);

            // Whoever is ahead fills the bar with their colour
            var bar = new Rect(r.x + 28f, r.y + 78f, r.width - 56f, 28f);
            float split = bar.x + bar.width * (0.5f + 0.5f * Mathf.Clamp(h.Lead, -1f, 1f));
            UI.Fill(Within(bar, -3f), Ink);
            UI.Fill(new Rect(bar.x, bar.y, split - bar.x, bar.height), SumoMarks.Players[0]);
            UI.Fill(new Rect(split, bar.y, bar.xMax - split, bar.height), SumoMarks.Players[1]);
            UI.Fill(new Rect(bar.center.x - 1.5f, bar.y, 3f, bar.height), UI.Alpha(Ink, 0.55f));
            var mark = new Rect(split - 5f, bar.y - 8f, 10f, bar.height + 16f);
            UI.Fill(Within(mark, -3f), Ink);
            UI.Fill(mark, Paper);

            // Time left to choose, and the choices
            var time = new Rect(bar.x, bar.yMax + 13f, bar.width, 18f);
            Posts.PostsHud.Stroke(time, 1f, UI.Alpha(Ink, 0.13f), false);
            Posts.PostsHud.Stroke(time, Mathf.Clamp01(h.Left), h.Left < 0.35f ? Seal : Gold, false);
            int me = GameManager.LocalPlayer;
            const float wide = 258f, gap = 15f;
            for (int i = 0; i < order.Length; i++)
            {
                var move = order[i];
                // Your own choice lights up, but only on a screen that's yours alone. Afterwards, the one that won the beat
                int lit = -1;
                if (h.Showing) { if (h.Won >= 0 && move == (h.Won == 0 ? did0 : did1)) lit = h.Won; }
                else if (me >= 0 && move == Of(h.Will[me])) lit = me;
                Choice(new Rect(bar.x + i * (wide + gap), r.y + 148f, wide, 134f), move, h.Axis, me, lit, h.Showing);
            }
        }

        /// <summary>lit: whose colour it has round it, or -1.</summary>
        static void Choice(Rect r, Move move, Vector2 axis, int me, int lit, bool showing)
        {
            float a = showing && lit < 0 ? 0.4f : 1f;
            if (lit >= 0) UI.Fill(Within(r, -6f), SumoMarks.Players[lit]);
            else UI.Fill(Within(r, -2f), UI.Alpha(Ink, 0.55f * a));
            UI.Fill(r, lit >= 0 ? Color.Lerp(Paper, Color.white, 0.6f) : Shade);
            var ink = UI.Alpha(Ink, a);
            UI.Title(new Rect(r.x, r.y + 9f, r.width, 34f), names[(int)move], 26, lit >= 0 ? SumoMarks.Players[lit] : ink);
            if (move == Move.Brace) UI.Text(new Rect(r.x, r.y + 47f, r.width, 36f), "press nothing", 24, ink, TextAnchor.MiddleCenter, true, 0);
            else if (me >= 0) UI.Text(new Rect(r.x, r.y + 47f, r.width, 36f), How(me, move, axis), 24, ink, TextAnchor.MiddleCenter, true, 0);
            else // both on one screen: a line for each
                for (int p = 0; p < 2; p++) UI.Text(new Rect(r.x, r.y + 41f + 26f * p, r.width, 26f), How(p, move, axis), 21, UI.Alpha(SumoMarks.Players[p], a), TextAnchor.MiddleCenter, true, 0);
            UI.Note(new Rect(r.x, r.y + 97f, r.width, 28f), "beats " + names[(int)Loser(move)].ToLower(), 21, UI.Alpha(Ink, 0.75f * a), TextAnchor.MiddleCenter);
        }

        /// <summary>The move that this one beats.</summary>
        static Move Loser(Move m) => SumoGrapple.Beater(SumoGrapple.Beater(m));

        /// <summary>"hold D": the very key that points at their rival.</summary>
        static string How(int p, Move move, Vector2 axis)
        {
            bool pad = Controls.OnPad(p), first = Controls.SoloMachine || p == 0;
            if (move == Move.Yank) return "tap " + (pad ? "A" : Controls.Say(first ? "SPACE" : "ENTER"));
            var way = p == 0 ? axis : -axis;
            int i = Mathf.Abs(way.x) >= Mathf.Abs(way.y) ? way.x < 0f ? 0 : 1 : way.y > 0f ? 2 : 3;
            string key = (pad || !first ? new[] { "LEFT", "RIGHT", "UP", "DOWN" } : new[] { "A", "D", "W", "S" })[i];
            return "hold " + (pad ? key : Controls.Say(key));
        }
    }
}
