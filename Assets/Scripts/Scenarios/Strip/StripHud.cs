using Strip.Sim;
using UnityEngine;

namespace Strip
{
    /// <summary>
    /// What's written over the picture: the rev counter with its green, the gate with the lever in it and the gear that comes next,
    /// the start lights, how far both are, and the time slip after a run.
    /// </summary>
    public sealed class StripHud
    {
        static readonly Color Ink = new Color(0.035f, 0.025f, 0.055f, 0.82f), White = new Color(0.98f, 0.95f, 0.90f), Gold = new Color(1f, 0.78f, 0.28f), Green = new Color(0.24f, 1f, 0.45f),
            Amber = new Color(1f, 0.62f, 0.14f), Red = new Color(1f, 0.22f, 0.16f), Pink = new Color(1f, 0.30f, 0.52f);
        const float From = -120f, To = 120f, Full = 9000f; // the dial, in degrees from straight up
        const float R = 168f;

        readonly float[] pop = new float[2], needle = { Rules.Idle, Rules.Idle }, knobX = new float[2], knobY = new float[2], bump = new float[2];
        readonly string[] said = new string[2], under = new string[2];
        readonly Color[] color = new Color[2];
        float time;

        // ---------------------------------------------------------------- what happens

        public void React(Runner run, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Run: pop[0] = pop[1] = 0f; break;
                case Happening.Foul: Say(m.Who, "RED LIGHT!", "Your engine starts again in a moment", Red); break;
                case Happening.Launch:
                {
                    var c = run.Meet.Cars[m.Who];
                    string late = c.Fouls > 0 ? "" : $"Reaction {c.Gone:0.00} s";
                    switch ((Start)m.What)
                    {
                        case Start.Perfect: Say(m.Who, "PERFECT LAUNCH", late, Gold); break;
                        case Start.Good: Say(m.Who, "GOOD LAUNCH", late, Green); break;
                        case Start.Bogged: Say(m.Who, "BOGGED DOWN", "Too few revs", Amber); break;
                        case Start.Spun: Say(m.Who, "WHEELSPIN", "Too many revs. Ease off the gas!", Amber); break;
                        default: Say(m.Who, "WRONG GEAR", "Set off in 1st", Red); break;
                    }
                    break;
                }
                case Happening.Shift:
                    switch ((Grade)m.What)
                    {
                        case Grade.Perfect: Say(m.Who, "PERFECT", "", Gold); break;
                        case Grade.Good: Say(m.Who, "GOOD", "", Green); break;
                        case Grade.Early: Say(m.Who, "TOO EARLY", "", Amber); break;
                        case Grade.Late: Say(m.Who, "TOO LATE", "", Amber); break;
                        case Grade.Skipped: Say(m.Who, "SKIPPED A GEAR", "", Amber); break;
                        case Grade.Lower: Say(m.Who, "WRONG WAY", "That was a lower gear", Amber); break;
                        case Grade.Blown: Say(m.Who, "MISSED SHIFT!", "Far too low: that hurt the engine", Red); break;
                    }
                    break;
            }
        }

        void Say(int who, string what, string more, Color c) { said[who] = what; under[who] = more; color[who] = c; pop[who] = 1f; bump[who] = 1f; }

        public void Update(Runner run, float dt)
        {
            time += dt;
            for (int p = 0; p < 2; p++)
            {
                ref var c = ref run.Meet.Cars[p];
                pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * (under[p] == "" ? 1.1f : 0.6f));
                bump[p] = Mathf.MoveTowards(bump[p], 0f, dt * 3.5f);
                needle[p] = Mathf.Lerp(needle[p], c.Revs, 1f - Mathf.Exp(-40f * dt));
                // The knob: through the gate, and into the slot.
                float x, y;
                if (c.Shifting)
                {
                    float t = Mathf.Clamp01(c.Shift / Mathf.Max(0.05f, c.Takes)), half = Mathf.Clamp01(t * 2f), rest = Mathf.Clamp01(t * 2f - 1f);
                    int old = Rules.Lane(c.From);
                    x = c.Next > 0 ? Mathf.Lerp(old, c.Lane, Mathf.Clamp01(t * 1.6f)) : old;
                    y = half < 1f ? Mathf.Lerp(c.From == 0 ? 0f : Rules.Row(c.From), 0f, half) : c.Next > 0 ? Mathf.Lerp(0f, c.Row, rest) : 0f;
                }
                else { x = Rules.Lane(c.Gear); y = Rules.Row(c.Gear); }
                knobX[p] = Mathf.Lerp(knobX[p], x, 1f - Mathf.Exp(-45f * dt)); knobY[p] = Mathf.Lerp(knobY[p], y, 1f - Mathf.Exp(-45f * dt));
            }
        }

        // ---------------------------------------------------------------- all of it

        public void Draw(Runner run, bool racing, float dark)
        {
            var meet = run.Meet;
            for (int p = 0; p < 2; p++)
            {
                var view = GameManager.ViewportFor(p);
                if (!view.HasValue) continue;
                var r = new Rect(view.Value.x * UI.W, 0f, view.Value.width * UI.W, UI.H);
                ref var c = ref meet.Cars[p];
                if (dark > 0f) UI.Fill(r, new Color(0f, 0f, 0f, dark));
                if (c.Done || meet.Shown >= 0f) continue;
                bool narrow = r.width < 1100f;
                float cx = r.center.x - (narrow ? 118f : 0f), cy = UI.H - R - 34f;
                UI.Glow(new Rect(r.center.x - 480f, UI.H - 400f, 960f, 560f), new Color(0.01f, 0f, 0.02f, 0.62f));
                Dial(p, c, new Vector2(cx, cy));
                Gate(p, c, new Vector2(cx + (narrow ? R + 172f : p == 0 ? R + 190f : -R - 190f), cy + 6f), racing, run); // not over their own car
                Words(p, c, run, racing, r, cy);
                if (racing) Lamps(run, c, new Vector2(r.center.x, 262f));
            }
            if (GameManager.LocalPlayer < 0) UI.Fill(new Rect(UI.W / 2f - 2f, 0f, 4f, UI.H), new Color(0.02f, 0.01f, 0.03f, 1f));
            if (racing) { Progress(run); Score(meet); TimeSlip(meet); }
        }

        // ---------------------------------------------------------------- the rev counter

        static float Angle(float revs) => Mathf.Lerp(From, To, Mathf.Clamp01(revs / Full)) * Mathf.Deg2Rad;
        static Vector2 On(Vector2 at, float angle, float far) => at + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * far;

        /// <summary>A stretch of the dial's rim.</summary>
        static void Arc(Vector2 at, float from, float to, float far, float thick, Color c)
        {
            float a = Angle(from), b = Angle(to), step = thick * 0.42f / far;
            for (float t = a; t <= b; t += step) UI.Circle(On(at, t, far), thick * 0.5f, c);
        }

        static void Dial(int p, in Car c, Vector2 at)
        {
            bool off = c.Dead > 0f, line = !c.Moving;
            float low = line ? Rules.BestLow : c.Gear > 0 ? Rules.Green[c.Gear - 1] : 99999f, high = line ? Rules.BestHigh : Rules.Limit;
            if (c.Shifting && c.From > 0 && !line) low = Rules.Green[c.From - 1];
            bool hit = !off && c.Revs >= low && c.Revs <= high && !c.Shifting && c.Cut <= 0f, top = c.Cut > 0f && !line;

            UI.Glow(at, R * 1.45f, UI.Alpha(top ? Red : hit ? Green : Pink, top ? 0.55f : hit ? 0.62f : 0.10f));
            UI.Circle(at, R + 7f, top ? Red : hit ? Green : new Color(0.55f, 0.52f, 0.60f, 1f));
            UI.Circle(at, R + 2f, new Color(0.045f, 0.035f, 0.065f, 1f));

            // Where to change up, or to let the clutch in. Beside it what's still all right.
            if (low < Rules.Limit)
            {
                float ok = line ? Rules.LaunchLow : low - Rules.Nearly;
                Arc(at, ok, low, R - 15f, 12f, new Color(0.85f, 0.62f, 0.16f, 1f));
                if (line) Arc(at, high, Rules.LaunchHigh, R - 15f, 12f, new Color(0.85f, 0.62f, 0.16f, 1f));
                Arc(at, low, high, R - 15f, 22f, hit ? Color.Lerp(Green, Color.white, 0.35f) : Green);
            }
            Arc(at, Rules.Limit, Full, R - 15f, 14f, Red);
            for (int i = 0; i <= 18; i++)
            {
                float a = Angle(i * 500f);
                bool big = i % 2 == 0;
                for (float d = big ? 30f : 34f; d < 42f; d += 3f) UI.Circle(On(at, a, R - d), big ? 2.4f : 1.6f, UI.Alpha(White, big ? 0.95f : 0.5f));
                if (!big) continue;
                var n = On(at, a, R - 58f);
                UI.Text(new Rect(n.x - 20f, n.y - 18f, 40f, 36f), (i / 2).ToString(), 23, UI.Alpha(i >= 17 ? Red : White, 0.95f), TextAnchor.MiddleCenter, true, 0);
            }
        }

        void Needle(int p, in Car c, Vector2 at)
        {
            float a = Angle(needle[p] + (c.Cut > 0f ? 90f * Mathf.Sin(time * 90f) : 0f));
            for (float d = 44f; d < R - 12f; d += 3.4f) UI.Circle(On(at, a, d), Mathf.Lerp(5.2f, 2.6f, d / R), c.Dead > 0f ? UI.Muted : Color.Lerp(Pink, White, 0.12f));
        }

        // ---------------------------------------------------------------- the gate

        /// <summary>What to hold for a gear: a name for the sideways part, and one for up or down.</summary>
        static void Keys(int p, int gear, out string across, out string along)
        {
            bool arrows = GameManager.LocalPlayer < 0 && p == 1;
            int lane = Rules.Lane(gear);
            across = lane == 0 ? null : arrows ? lane < 0 ? "<" : ">" : lane < 0 ? "A" : "D";
            along = arrows ? Rules.Row(gear) > 0 ? "^" : "v" : Rules.Row(gear) > 0 ? "W" : "S";
        }

        /// <summary>A key. Arrows are drawn: not every lettering has them.</summary>
        static void Key(Rect r, string name, bool now)
        {
            UI.Panel(new Rect(r.x, r.y + 4f, r.width, r.height), new Color(0f, 0f, 0f, 0.6f), true);
            UI.Panel(r, now ? Color.Lerp(Green, Color.white, 0.25f) : new Color(0.93f, 0.90f, 0.85f, 1f), true);
            var m = r.center;
            if (name == "<" || name == ">" || name == "^" || name == "v")
            {
                bool flat = name == "<" || name == ">";
                float w = name == "<" || name == "^" ? -1f : 1f;
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f, half = 10f * (1f - t), d = w * (-4f + 13f * t);
                    UI.Fill(flat ? new Rect(m.x + d - 1f, m.y - half, 2.4f, half * 2f) : new Rect(m.x - half, m.y + d - 1f, half * 2f, 2.4f), UI.Ink);
                }
                return;
            }
            UI.Text(r, name, Mathf.RoundToInt(r.height * 0.62f), UI.Ink, TextAnchor.MiddleCenter, true, 0);
        }

        /// <summary>The gear a good driver goes for next.</summary>
        static int Wanted(in Car c)
        {
            if (!c.Moving) return 1;
            if (c.Shifting) return c.Next > 0 ? c.Next : Mathf.Min(6, c.From + 1);
            if (c.Gear > 0) return Mathf.Min(6, c.Gear + 1);
            // Out of gear: whatever suits the speed.
            for (int g = 1; g <= 6; g++) if (c.V < Rules.Top[g - 1] * 0.93f) return g;
            return 6;
        }

        void Gate(int p, in Car c, Vector2 at, bool racing, Runner run)
        {
            const float wide = 74f, high = 66f;
            int next = Wanted(c);
            bool top = c.Gear == 6 && !c.Shifting;
            float low = !c.Moving ? Rules.BestLow : c.Gear > 0 ? Rules.Green[c.Gear - 1] : 0f;
            bool now = racing && !top && !c.Shifting && c.Dead <= 0f && (c.Moving ? c.Revs >= low : run.Lights > Rules.Ambers);
            UI.Panel(new Rect(at.x - 124f, at.y - 150f, 248f, 322f), Ink);

            // The slots.
            var rail = new Color(0.30f, 0.27f, 0.36f, 1f);
            UI.Panel(new Rect(at.x - wide - 9f, at.y - 9f, wide * 2f + 18f, 18f), rail, true);
            for (int lane = -1; lane <= 1; lane++) UI.Panel(new Rect(at.x + lane * wide - 9f, at.y - high - 9f, 18f, high * 2f + 18f), rail, true);
            for (int g = 1; g <= 6; g++)
            {
                var slot = new Vector2(at.x + Rules.Lane(g) * wide, at.y - Rules.Row(g) * high);
                bool mark = g == next && !top;
                if (mark) UI.Glow(slot, 52f, UI.Alpha(now ? Green : Gold, now ? 0.9f : 0.30f + 0.15f * UI.Pulse(5f)));
                UI.Circle(slot, 23f, mark ? now ? Green : Gold : new Color(0.17f, 0.15f, 0.22f, 1f));
                UI.Text(new Rect(slot.x - 22f, slot.y - 22f, 44f, 44f), g.ToString(), 28, mark ? UI.Ink : UI.Alpha(White, g == c.Gear ? 1f : 0.62f), TextAnchor.MiddleCenter, true, 0);
            }
            // The knob.
            var knob = new Vector2(at.x + knobX[p] * wide, at.y - knobY[p] * high);
            UI.Circle(knob + new Vector2(0f, 4f), 27f, new Color(0f, 0f, 0f, 0.5f));
            UI.Circle(knob, 26f, Color.Lerp(Make.PlayerColors[p], Color.black, 0.25f));
            UI.Circle(knob, 22f, Make.PlayerColors[p]);
            UI.Circle(knob + new Vector2(-7f, -8f), 6f, new Color(1f, 1f, 1f, 0.55f));
            if (c.Gear > 0) UI.Text(new Rect(knob.x - 22f, knob.y - 22f, 44f, 44f), c.Gear.ToString(), 28, White, TextAnchor.MiddleCenter, true, 1);

            // And the keys that get it there.
            if (top) { UI.Text(new Rect(at.x - 120f, at.y + 108f, 240f, 44f), "TOP GEAR", 26, Gold, TextAnchor.MiddleCenter, true, 1); return; }
            Keys(p, next, out var across, out var along);
            float y = at.y + 112f, x = at.x + 4f;
            UI.Text(new Rect(x - 112f, y, 60f, 44f), next + ":", 28, now ? Green : Gold, TextAnchor.MiddleRight, true, 1);
            if (across != null) { Key(new Rect(x - 40f, y, 46f, 44f), across, now); UI.Text(new Rect(x + 6f, y, 24f, 44f), "+", 26, White, TextAnchor.MiddleCenter, true, 1); Key(new Rect(x + 30f, y, 46f, 44f), along, now); }
            else Key(new Rect(x - 5f, y, 46f, 44f), along, now);
        }

        // ---------------------------------------------------------------- words

        static string Gas(int p) => GameManager.LocalPlayer < 0 && p == 1 ? "ENTER" : "SPACE";

        void Words(int p, in Car c, Runner run, bool racing, Rect r, float cy)
        {
            bool narrow = r.width < 1100f;
            float cx = r.center.x - (narrow ? 118f : 0f);
            Needle(p, c, new Vector2(cx, cy));
            // The gear, and the speed.
            var hub = new Vector2(cx, cy);
            UI.Circle(hub, 47f, new Color(0.10f, 0.08f, 0.14f, 1f));
            UI.Text(new Rect(hub.x - 46f, hub.y - 45f, 92f, 88f), c.Gear > 0 ? c.Gear.ToString() : c.Shifting ? "-" : "N", 68, bump[p] > 0f ? Color.Lerp(White, color[p], bump[p]) : White, TextAnchor.MiddleCenter, true, 0);
            UI.Text(new Rect(hub.x - 90f, hub.y + 68f, 180f, 54f), Mathf.RoundToInt(c.V * 3.6f).ToString(), 46, White, TextAnchor.MiddleCenter, true, 2);
            UI.Text(new Rect(hub.x - 90f, hub.y + 114f, 180f, 28f), "km/h", 20, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            if (c.Dead > 0f && c.Moving) UI.Text(new Rect(hub.x - 90f, hub.y - 104f, 180f, 30f), "NO POWER", 20, UI.Alpha(Red, 0.5f + 0.5f * UI.Pulse(14f)), TextAnchor.MiddleCenter, true, 1);

            float y = cy - R - 92f;
            if (pop[p] > 0f && !string.IsNullOrEmpty(said[p]))
            {
                float t = 1f - pop[p], size = Mathf.Lerp(1.5f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.10f), 3f)), a = Mathf.Clamp01(pop[p] / 0.3f);
                UI.Text(new Rect(r.center.x - 420f, y - 14f, 840f, 70f), said[p], Mathf.RoundToInt((color[p] == Gold ? 50f : 42f) * size), UI.Alpha(color[p], a), TextAnchor.MiddleCenter, true, 3);
                if (under[p] != "") UI.Text(new Rect(r.center.x - 420f, y + 44f, 840f, 34f), under[p], 23, UI.Alpha(White, a), TextAnchor.MiddleCenter, true, 2);
                return;
            }
            string help = null;
            if (!racing) help = $"Hold {Gas(p)} for revs. Pick a gear with the lever.";
            else if (!c.Moving && c.Dead <= 0f)
                help = run.Lights > Rules.Ambers ? "GO!  Into 1st!" : c.Clock < Rules.RollTime ? null : c.Revs < Rules.LaunchLow ? $"Hold {Gas(p)}: bring the needle into the green" : c.Revs > Rules.LaunchHigh ? "Let go for a moment: too many revs" : "Keep it there, and wait for green...";
            else if (c.Moving && run.Meet.Run == 0 && c.Shifts < 2 && c.Gear > 0) help = c.Revs >= Rules.Green[c.Gear - 1] ? "NOW!  Change up!" : c.Gas <= 0f ? $"Keep {Gas(p)} down!" : null;
            else if (c.Moving && c.Gear == 0 && !c.Shifting && c.Dead <= 0f) help = "Out of gear! Put it back in";
            if (help != null) UI.Text(new Rect(r.center.x - 460f, y, 920f, 50f), help, 28, UI.Alpha(White, 0.78f + 0.22f * UI.Pulse(5f)), TextAnchor.MiddleCenter, true, 2);
        }

        // ---------------------------------------------------------------- the start lights, large

        static void Lamps(Runner run, in Car c, Vector2 at)
        {
            float now = run.Now;
            if (now > 1.1f || run.Clock < Rules.RollTime) return;
            float a = Mathf.Clamp01((1.1f - now) * 3f) * Mathf.Clamp01((run.Clock - Rules.RollTime) * 4f);
            int lit = run.Lights;
            bool foul = c.Fouls > 0;
            UI.Panel(new Rect(at.x - 176f, at.y - 44f, 352f, 88f), UI.Alpha(new Color(0.03f, 0.03f, 0.04f), 0.88f * a));
            for (int i = 0; i < 4; i++)
            {
                var spot = new Vector2(at.x + (i - 1.5f) * 82f, at.y);
                var color = foul ? Red : i < 3 ? Amber : Green;
                bool on = foul || (i < 3 ? lit == i + 1 : lit > Rules.Ambers);
                if (on) UI.Glow(spot, 92f, UI.Alpha(color, 0.85f * a));
                UI.Circle(spot, 33f, UI.Alpha(new Color(0.13f, 0.12f, 0.15f), a));
                UI.Circle(spot, 28f, UI.Alpha(on ? Color.Lerp(color, Color.white, 0.18f) : Color.Lerp(color, Color.black, 0.82f), a));
            }
        }

        // ---------------------------------------------------------------- the race

        /// <summary>How far both are: the strip as a line.</summary>
        static void Progress(Runner run)
        {
            var meet = run.Meet;
            if (meet.Shown >= 0f) return;
            float w = Mathf.Min(760f, UI.W * 0.46f), x = UI.W / 2f - w / 2f, y = 164f;
            UI.Panel(new Rect(x - 26f, y - 24f, w + 52f, 48f), Ink);
            UI.Panel(new Rect(x, y - 3f, w, 6f), new Color(1f, 1f, 1f, 0.20f), true);
            for (int i = 0; i < 6; i++) UI.Fill(new Rect(x + w - 8f + i % 2 * 6f, y - 15f + i / 2 * 10f, 6f, 5f), White);
            for (int i = 0; i < 6; i++) UI.Fill(new Rect(x + w - 2f - i % 2 * 6f, y - 10f + i / 2 * 10f, 6f, 5f), White);
            float one = run.At(0), two = run.At(1), gap = one - two;
            int front = gap >= 0f ? 0 : 1;
            for (int k = 0; k < 2; k++)
            {
                int p = front == 0 ? 1 - k : k; // whoever leads goes on top
                float t = Mathf.Clamp01((p == 0 ? one : two) / Rules.Length), up = p == 0 ? -7f : 7f;
                var at = new Vector2(x + t * w, y + up);
                UI.Fill(new Rect(x, at.y - 2f, Mathf.Max(4f, t * w), 4f), UI.Alpha(Make.PlayerColors[p], 0.75f));
                UI.Circle(at, 12f, White);
                UI.Circle(at, 9.5f, Make.PlayerColors[p]);
            }
            if (Mathf.Abs(gap) > 0.5f && meet.Winner < 0) UI.Text(new Rect(UI.W / 2f - 200f, y + 25f, 400f, 32f), $"{Mathf.Abs(gap):0.0} m ahead", 21, Make.PlayerColors[front], TextAnchor.MiddleCenter, true, 2);
        }

        /// <summary>Runs won so far, either side of the line.</summary>
        static void Score(Meet meet)
        {
            if (meet.Shown >= 0f) return;
            float w = Mathf.Min(760f, UI.W * 0.46f), y = 164f;
            for (int p = 0; p < 2; p++)
                for (int i = 0; i < Rules.ToWin; i++)
                {
                    var at = new Vector2(UI.W / 2f + (p == 0 ? -1f : 1f) * (w / 2f + 52f + i * 30f), y);
                    UI.Circle(at, 11f, new Color(0f, 0f, 0f, 0.6f));
                    UI.Circle(at, 9f, i < meet.Wins[p] ? Make.PlayerColors[p] : new Color(1f, 1f, 1f, 0.16f));
                    if (i < meet.Wins[p]) UI.Glow(at, 22f, UI.Alpha(Make.PlayerColors[p], 0.45f));
                }
        }

        /// <summary>What the timing tower prints after a run.</summary>
        static void TimeSlip(Meet meet)
        {
            if (meet.Shown < 0f) return;
            float t = Mathf.Clamp01(meet.Shown * 3.2f), slide = (1f - t) * (1f - t) * 90f, a = t;
            var r = new Rect(UI.W / 2f - (GameManager.LocalPlayer < 0 ? 300f : 790f), 208f - slide, 600f, 440f);
            Color paper = new Color(0.955f, 0.93f, 0.86f), ink = new Color(0.12f, 0.11f, 0.16f);
            UI.Panel(new Rect(r.x + 6f, r.y + 10f, r.width, r.height), new Color(0f, 0f, 0f, 0.45f * a), true);
            UI.Panel(r, UI.Alpha(paper, 0.97f * a), true);
            void Say(float x, float y, float w, string what, int size, Color c, TextAnchor how = TextAnchor.MiddleCenter) => UI.Text(new Rect(r.x + x, r.y + y, w, size + 14f), what, size, UI.Alpha(c, a), how, true, 0);
            Say(0f, 12f, r.width, $"TIME SLIP  -  RUN {meet.Run + 1}", 24, ink);
            UI.Fill(new Rect(r.x + 24f, r.y + 54f, r.width - 48f, 3f), UI.Alpha(ink, 0.7f * a));
            for (int p = 0; p < 2; p++)
            {
                float x = p == 0 ? 216f : 402f;
                var team = Color.Lerp(Make.PlayerColors[p], Color.black, 0.18f);
                UI.Panel(new Rect(r.x + x, r.y + 66f, 172f, 40f), UI.Alpha(team, a), true);
                Say(x, 66f, 172f, p == 0 ? "LEFT LANE" : "RIGHT LANE", 22, White);
            }
            string[] names = { "Reaction", "18 metres", "402 metres", "Speed", "Perfect shifts" };
            for (int i = 0; i < names.Length; i++)
            {
                float y = 116f + i * 40f;
                Say(28f, y, 190f, names[i], 22, ink, TextAnchor.MiddleLeft);
                ref var one = ref meet.Slips[0]; ref var two = ref meet.Slips[1];
                float v(in Slip s) => i == 0 ? s.Reaction : i == 1 ? s.Sixty : i == 2 ? s.Elapsed : i == 3 ? s.Trap * 3.6f : s.Perfects;
                float u = v(one), w = v(two);
                // The better number is underlined.
                bool more = i > 2;
                for (int p = 0; p < 2; p++)
                {
                    float mine = p == 0 ? u : w, other = p == 0 ? w : u, x = p == 0 ? 216f : 402f;
                    bool there = mine > 0f || i == 4, better = there && (more ? mine > other : mine < other || other <= 0f);
                    Say(x, y, 172f, !there ? "-" : i < 3 ? $"{mine:0.000}" : i == 3 ? $"{mine:0} km/h" : $"{mine:0}", 24, better ? ink : UI.Alpha(ink, 0.62f));
                    if (better) UI.Fill(new Rect(r.x + x + 34f, r.y + y + 36f, 104f, 3f), UI.Alpha(Color.Lerp(Make.PlayerColors[p], Color.black, 0.1f), 0.9f * a));
                }
            }
            UI.Fill(new Rect(r.x + 24f, r.y + 326f, r.width - 48f, 3f), UI.Alpha(ink, 0.7f * a));
            if (meet.Winner == Meet.Nobody || meet.Winner < 0) { Say(0f, 340f, r.width, "NOBODY WINS THIS ONE", 34, ink); return; }
            int won = meet.Winner;
            var c = Color.Lerp(Make.PlayerColors[won], Color.black, 0.18f);
            Say(0f, 336f, r.width, $"{Make.PlayerName(won).ToUpperInvariant()} WINS THE {(meet.Champion >= 0 ? "MEET" : "RUN")}", 34, c);
            ref var s0 = ref meet.Slips[won]; ref var s1 = ref meet.Slips[1 - won];
            string by = s1.Elapsed <= 0f ? "" : $"by {s1.Total - s0.Total:0.000} s   ";
            Say(0f, 386f, r.width, $"{by}{meet.Wins[0]} : {meet.Wins[1]}", 24, ink);
        }
    }
}
