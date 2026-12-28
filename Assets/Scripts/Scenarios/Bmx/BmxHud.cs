using System.Collections.Generic;
using Bmx.Sim;
using UnityEngine;

namespace Bmx
{
    /// <summary>What's written over the picture: both scores, the combo that's still open, how long the flight lasts, and where the gold spot is.</summary>
    public sealed class BmxHud
    {
        static readonly Color Ink = new Color(0.06f, 0.05f, 0.09f, 0.76f), White = new Color(1f, 0.98f, 0.94f), Gold = new Color(1f, 0.80f, 0.26f), Green = new Color(0.52f, 1f, 0.58f);

        sealed class Line { public string Text; public int Much; public bool Gold; public float Age; }

        readonly List<Line>[] lines = { new List<Line>(), new List<Line>() };
        readonly string[] said = new string[2];
        readonly Color[] saidColor = new Color[2];
        readonly float[] pop = new float[2], shown = new float[2], bump = new float[2], hurt = new float[2], combo = new float[2];
        float spot = 9f, time;
        Spot named = Spot.None;

        public static string Name(Spot s) => s switch
        {
            Spot.Box => "THE BOX", Spot.Spine => "THE SPINE", Spot.Volcano => "THE VOLCANO", Spot.Rolls => "THE ROLLS", Spot.Rainbow => "THE RAINBOW", Spot.Rails => "THE RAILS",
            Spot.North => "ORANGE WALL", Spot.South => "PINK WALL", Spot.East => "GREEN WALL", Spot.West => "PURPLE WALL", _ => "",
        };

        static string Name(in Moment m)
        {
            string often = m.Turns > 2 ? m.Turns + "x " : m.Turns == 2 ? "DOUBLE " : "";
            switch (m.Kind)
            {
                case Kind.Backflip: return "BACKFLIP";
                case Kind.Frontflip: return "FRONTFLIP";
                case Kind.DoubleFlip: return (Mathf.Abs(m.Flips) > 2 ? "TRIPLE " : "DOUBLE ") + (m.Flips > 0 ? "BACKFLIP" : "FRONTFLIP");
                case Kind.Bars: return often + "BARSPIN";
                case Kind.Whip: return often + "TAILWHIP";
                case Kind.Super: return "SUPERMAN";
                case Kind.Grind: return "GRIND";
                case Kind.Rainbow: return "RAINBOW GRIND";
                case Kind.Air: return "BIG AIR";
                default: return m.Turns * 180 + " SPIN";
            }
        }

        public void Reset()
        {
            for (int p = 0; p < 2; p++) { lines[p].Clear(); said[p] = null; pop[p] = shown[p] = bump[p] = hurt[p] = combo[p] = 0f; }
            spot = 9f;
        }

        void Say(int who, string what, Color c, float how = 1.1f) { said[who] = what; saidColor[who] = c; pop[who] = how; }

        public void Happen(Game game, in Moment m)
        {
            switch (m.What)
            {
                case Happening.Launch: if (game.R[m.Who].Combo == false) lines[m.Who].Clear(); break;
                case Happening.Trick:
                    if (game.R[m.Who].Times <= 1 && lines[m.Who].Count > 0 && lines[m.Who][0].Age > 3f && !game.R[m.Who].Combo) lines[m.Who].Clear();
                    lines[m.Who].Insert(0, new Line { Text = Name(m), Much = m.Much, Gold = m.Gold });
                    if (lines[m.Who].Count > 6) lines[m.Who].RemoveAt(6);
                    combo[m.Who] = 1f;
                    break;
                case Happening.Sloppy: Say(m.Who, "SLOPPY", new Color(1f, 0.62f, 0.26f), 0.8f); break;
                case Happening.Bank:
                    lines[m.Who].Clear();
                    bump[m.Who] = 1f;
                    Say(m.Who, (m.Much >= 6000 ? "UNREAL!  +" : m.Much >= 2500 ? "HUGE!  +" : "+") + Points(m.Much), m.Much >= 2500 ? Gold : Green, m.Much >= 2500 ? 1.7f : 1.1f);
                    break;
                case Happening.Crash:
                    lines[m.Who].Clear(); hurt[m.Who] = 1f;
                    Say(m.Who, m.Much > 0 ? "BAIL!  -" + Points(m.Much) : "BAIL!", UI.Danger, 1.4f);
                    break;
                case Happening.Knock:
                    Say(m.Who, m.Much > 0 ? "STOLEN!  +" + Points(m.Much) : "OUT OF THE WAY!", Gold, 1.4f);
                    if (m.Much > 0) bump[m.Who] = 1f;
                    Say(1 - m.Who, "KNOCKED OVER!", UI.Danger, 1.4f);
                    break;
                case Happening.Hot: spot = 0f; named = (Spot)m.Much; break;
                case Happening.Time:
                    for (int p = 0; p < 2; p++) if (game.R[p].Combo || game.R[p].State == State.Air) Say(p, "LAST ONE. LAND IT!", Gold, 2f);
                    break;
            }
        }

        static string Points(int v) => v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        public void Update(Game game, float dt)
        {
            time += dt; spot += dt;
            for (int p = 0; p < 2; p++)
            {
                pop[p] = Mathf.MoveTowards(pop[p], 0f, dt); bump[p] = Mathf.MoveTowards(bump[p], 0f, dt * 2f); hurt[p] = Mathf.MoveTowards(hurt[p], 0f, dt * 1.5f); combo[p] = Mathf.MoveTowards(combo[p], 0f, dt * 4f);
                shown[p] = Mathf.MoveTowards(shown[p], game.R[p].Score, dt * Mathf.Max(400f, Mathf.Abs(game.R[p].Score - shown[p]) * 6f));
                foreach (var l in lines[p]) l.Age += dt;
            }
        }

        public void Draw(Game game, BmxView view, bool open)
        {
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                GUI.BeginGroup(r); // so that nothing of one player's reaches into the other's half
                Own(game, view.Eye(p), p, r.width, open);
                GUI.EndGroup();
            }
            if (GameManager.LocalPlayer < 0) UI.Fill(new Rect(UI.W / 2f - 2f, 0f, 4f, UI.H), new Color(0.06f, 0.05f, 0.09f, 1f));
            if (open) Scores(game);
        }

        void Scores(Game game)
        {
            float mid = UI.W / 2f;
            const float y = 146f, wide = 236f, high = 54f;
            for (int p = 0; p < 2; p++)
            {
                var at = new Rect(p == 0 ? mid - wide - 6f : mid + 6f, y, wide, high);
                bool ahead = game.Leader == p;
                UI.Panel(at, Ink);
                UI.Fill(new Rect(at.x + 12f, at.yMax - 7f, wide - 24f, 4f), UI.Alpha(Make.PlayerColors[p], ahead ? 1f : 0.45f));
                UI.Text(new Rect(at.x + 14f, at.y, wide - 28f, high - 6f), Points(Mathf.RoundToInt(shown[p])), Mathf.RoundToInt(34f * (1f + 0.22f * bump[p])), Color.Lerp(White, Gold, Mathf.Max(bump[p], ahead ? 0.35f : 0f)), p == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, 2);
            }
            if (game.Sudden && !game.Over) UI.Title(new Rect(mid - 400f, y + high + 8f, 800f, 48f), "LEVEL! NEXT POINTS WIN", 34, UI.Alpha(Gold, 0.6f + 0.4f * UI.Pulse(8f)));
            else if (game.Hot != Spot.None && !game.Over)
            {
                float a = game.HotLeft < 3f ? 0.45f + 0.55f * UI.Pulse(12f) : 1f;
                string what = Name(game.Hot) + "  x2";
                float w = UI.Measure(what, 24, true) + 64f;
                UI.Panel(new Rect(mid - w / 2f, y + high + 8f, w, 40f), Ink);
                UI.Circle(new Vector2(mid - w / 2f + 24f, y + high + 28f), 9f, UI.Alpha(Gold, a));
                UI.Text(new Rect(mid - w / 2f + 40f, y + high + 8f, w - 48f, 40f), what, 24, UI.Alpha(Gold, a), TextAnchor.MiddleLeft, true, 1);
            }
        }

        void Own(Game game, Camera eye, int p, float w, bool open)
        {
            ref var r = ref game.R[p];
            float cx = w / 2f;
            if (hurt[p] > 0f) UI.Vignette(new Rect(0f, 0f, w, UI.H), new Color(0.9f, 0.12f, 0.06f, 0.42f * hurt[p]));
            if (!open) return;
            Where(game, eye, p, w);
            Combo(r, p, w);

            if (pop[p] > 0f && !string.IsNullOrEmpty(said[p]))
            {
                float a = Mathf.Clamp01(pop[p] / 0.3f);
                UI.Title(new Rect(cx - 460f, UI.H * 0.30f, 920f, 80f), said[p], w < 1200f ? 48 : 58, UI.Alpha(saidColor[p], a));
            }
            if (spot < 2.6f && named != Spot.None && pop[p] <= 0f)
            {
                float a = Mathf.Clamp01(spot * 5f) * Mathf.Clamp01((2.6f - spot) * 2f);
                UI.Title(new Rect(cx - 460f, UI.H * 0.30f, 920f, 60f), named == Spot.None ? "" : Name(named), w < 1200f ? 42 : 50, UI.Alpha(Gold, a));
                UI.Text(new Rect(cx - 460f, UI.H * 0.30f + 62f, 920f, 34f), "tricks there count double", 24, UI.Alpha(White, a), TextAnchor.MiddleCenter, true, 2);
            }
            if (game.Left > Rules.Seconds - 7f && r.State == State.Ride && !r.Combo)
            {
                float a = Mathf.Clamp01(game.Left - (Rules.Seconds - 7f));
                UI.Text(new Rect(cx - 460f, UI.H - 74f, 920f, 36f), "It pedals by itself. Crouch on the way up, let go at the top, and do tricks before you land.", 22, UI.Alpha(White, 0.92f * a), TextAnchor.MiddleCenter, false, 2);
            }
        }

        /// <summary>What isn't theirs yet: the tricks, times how many, and the line that runs out while they ride on.</summary>
        void Combo(in Rider r, int p, float w)
        {
            float cx = w / 2f, y = UI.H - 128f;
            if (r.State == State.Air && r.AirLong > 0.7f)
            {
                // How much of the flight is left
                float left = 1f - Mathf.Clamp01(r.AirTime / r.AirLong), wide = 300f;
                bool late = (r.AirLong - r.AirTime) < 0.4f, busy = r.Trick != Trick.None || Mathf.Abs(r.SpinV) > 200f || Mathf.Abs(r.FlipV) > 200f;
                UI.Panel(new Rect(cx - wide / 2f - 5f, y + 56f, wide + 10f, 18f), Ink);
                UI.Fill(new Rect(cx - wide / 2f * left, y + 60f, wide * left, 10f), late ? busy ? UI.Danger : Green : White);
            }
            if (!r.Combo) return;
            string sum = Points(Mathf.RoundToInt(r.Pot)), times = r.Times > 1 ? "x" + r.Times : "";
            int size = Mathf.RoundToInt(46f * (1f + 0.25f * combo[p]));
            float a = UI.Measure(sum, 46, true), b = times == "" ? 0f : UI.Measure(times, 46, true) + 18f, all = a + b;
            UI.Panel(new Rect(cx - all / 2f - 30f, y - 14f, all + 60f, 64f), Ink);
            UI.Text(new Rect(cx - all / 2f - 60f, y - 16f, a + 120f, 64f), sum, size, White, TextAnchor.MiddleCenter, true, 2);
            if (times != "") UI.Text(new Rect(cx + all / 2f - b - 50f, y - 16f, b + 118f, 64f), times, size, Gold, TextAnchor.MiddleCenter, true, 2);
            if (r.Linking && r.State == State.Ride)
            {
                float left = Mathf.Clamp01(r.LinkLeft / Rules.Link);
                UI.Fill(new Rect(cx - (all / 2f + 18f) * left, y + 42f, (all + 36f) * left, 5f), Green);
            }
            for (int i = 0; i < lines[p].Count; i++)
            {
                var l = lines[p][i];
                float fade = 1f - i * 0.13f, enter = Mathf.Clamp01(l.Age * 8f);
                UI.Text(new Rect(cx - 400f, y - 54f - i * 33f - 10f * (1f - enter), 800f, 34f), l.Text + "  " + Points(l.Much) + (l.Gold ? "  x2" : ""), i == 0 ? 27 : 23, UI.Alpha(l.Gold ? Gold : White, fade * enter), TextAnchor.MiddleCenter, true, 2);
            }
        }

        /// <summary>An arrow to the gold spot when it's out of the picture, and a mark over the rival.</summary>
        static void Where(Game game, Camera eye, int p, float w)
        {
            float left = eye.rect.x * UI.W;
            if (game.Hot != Spot.None)
            {
                var to = Park.Middle(game.Hot) + Vector3.up * 1.5f;
                var local = eye.transform.InverseTransformPoint(to);
                var s = eye.WorldToScreenPoint(to);
                float x = s.x / UI.Scale - left;
                if (local.z < 0.5f || x < 40f || x > w - 40f)
                {
                    bool right = local.x > 0f;
                    float ax = right ? w - 52f : 52f, y = UI.H * 0.46f, nudge = 8f * UI.Pulse(7f);
                    UI.Circle(new Vector2(ax, y), 30f, Ink);
                    UI.Text(new Rect(ax - 30f + (right ? nudge : -nudge) * 0.5f, y - 32f, 60f, 60f), right ? ">" : "<", 44, Gold, TextAnchor.MiddleCenter, true, 1);
                }
            }
            ref var o = ref game.R[1 - p];
            var at = eye.WorldToScreenPoint(o.Pos + Vector3.up * 2.15f);
            if (at.z < 4f) return;
            var mark = new Vector2(at.x / UI.Scale - left, (Screen.height - at.y) / UI.Scale);
            if (mark.x < 20f || mark.x > w - 20f || mark.y < 250f || mark.y > UI.H - 200f) return;
            int worth = o.Worth;
            if (worth > 0) UI.Text(new Rect(mark.x - 90f, mark.y - 48f, 180f, 26f), Points(worth), 20, Gold, TextAnchor.MiddleCenter, true, 1); // worth ramming
            UI.Text(new Rect(mark.x - 20f, mark.y - 26f, 40f, 28f), "v", 26, Make.PlayerColors[1 - p], TextAnchor.MiddleCenter, true, 2);
        }
    }
}
