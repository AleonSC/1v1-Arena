using Skate.Sim;
using UnityEngine;

namespace Skate
{
    /// <summary>
    /// What's written over the picture. Most of it is the rhythm: a light glides from the foot that pushed to the other one, and the
    /// moment to click is while it's inside that foot's circle. The circles are as wide as a perfect push allows.
    /// </summary>
    public sealed class SkateHud
    {
        static readonly Color Ink = new Color(0.02f, 0.035f, 0.07f, 0.78f), White = new Color(0.95f, 0.98f, 1f), Gold = new Color(1f, 0.76f, 0.26f), Ice = new Color(0.55f, 0.85f, 1f),
            Green = new Color(0.45f, 1f, 0.62f), Amber = new Color(1f, 0.6f, 0.25f);
        const float Span = 400f; // between the middles of the circles

        readonly float[] pop = new float[2], round = { 40f, 40f }, hit = new float[4], flow = new float[2], bump = new float[2], ready = new float[2];
        readonly Grade[] grade = new Grade[2];
        readonly string[] said = new string[2];
        readonly Color[] saidColor = new Color[2];
        readonly bool[] hot = new bool[4];
        float time;

        static string Name(Grade g) => g switch { Grade.Perfect => "PERFECT", Grade.Good => "GOOD", Grade.Start => "GO!", Grade.Soon => "TOO SOON", Grade.Late => "TOO LATE", Grade.Wrong => "WRONG FOOT", _ => "" };
        static Color Of(Grade g) => g switch { Grade.Perfect => Gold, Grade.Good => Green, Grade.Start => White, Grade.Wrong => UI.Danger, _ => Amber };

        public void React(Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Push: case Happening.Wrong:
                    grade[m.Who] = (Grade)m.What;
                    Say(m.Who, Name(grade[m.Who]), Of(grade[m.Who]));
                    hit[m.Who * 2 + m.Foot] = 1f;
                    hot[m.Who * 2 + m.Foot] = grade[m.Who] == Grade.Perfect;
                    break;
                case Happening.Burst:
                    grade[m.Who] = Grade.Perfect;
                    Say(m.Who, "BURST!", Ice);
                    hit[m.Who * 2] = hit[m.Who * 2 + 1] = 1f; hot[m.Who * 2] = hot[m.Who * 2 + 1] = true;
                    break;
                case Happening.Crack: Say(m.Who, "THIN ICE!", UI.Danger); break;
                case Happening.Bump: bump[m.Who] = bump[1 - m.Who] = 1f; break;
            }
        }

        void Say(int who, string what, Color c) { said[who] = what; saidColor[who] = c; pop[who] = 1f; }

        public void Update(Race race, float dt)
        {
            time += dt;
            for (int p = 0; p < 2; p++)
            {
                pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * 1.7f);
                bump[p] = Mathf.MoveTowards(bump[p], 0f, dt * 2f);
                ready[p] = Mathf.MoveTowards(ready[p], race.S[p].Ready ? 1f : 0f, dt * 6f);
                flow[p] = Mathf.Lerp(flow[p], race.S[p].Flow, 1f - Mathf.Exp(-14f * dt));
                round[p] = Mathf.Lerp(round[p], Rules.Perfect / Mathf.Max(0.2f, race.S[p].Beat) * Span, 1f - Mathf.Exp(-10f * dt));
            }
            for (int i = 0; i < 4; i++) hit[i] = Mathf.MoveTowards(hit[i], 0f, dt * 3.2f);
        }

        public void Draw(Runner run, bool racing)
        {
            var race = run.Race;
            for (int p = 0; p < 2; p++)
            {
                var view = GameManager.ViewportFor(p);
                if (!view.HasValue) continue;
                var r = new Rect(view.Value.x * UI.W, 0f, view.Value.width * UI.W, UI.H);
                ref var s = ref race.S[p];
                if (!s.Done) Rhythm(p, s, r, racing);
                Speed(s, r);
                if (racing) Bend(race.Course, run.At(p).x, s, r);
                Finish(race, p, r);
            }
            Progress(run);
            // Where this is, until they're off.
            if (race.Time < 2.2f)
            {
                float a = Mathf.Clamp01((2.2f - race.Time) / 0.6f);
                UI.Text(new Rect(UI.W / 2f - 400f, 196f, 800f, 56f), race.Course.Name.ToUpperInvariant(), 40, UI.Alpha(White, a), TextAnchor.MiddleCenter, true, 3);
            }
        }

        // ---------------------------------------------------------------- the rhythm

        static string Key(int foot) => foot == 0 ? Controls.Say("LEFT CLICK", "LT") : Controls.Say("RIGHT CLICK", "RT");

        void Rhythm(int p, in Skater s, Rect r, bool racing)
        {
            float cx = r.center.x, y = UI.H - 128f, reach = round[p], good = reach * Rules.Good / Rules.Perfect;
            var one = new Vector2(cx - Span / 2f, y); var two = new Vector2(cx + Span / 2f, y);
            var mine = Make.PlayerColors[p];
            bool either = s.Foot < 0 || s.Since > s.Beat * Rules.Forget, down = s.Wobble > 0.1f;
            float off = s.Since - s.Beat;

            UI.Glow(new Rect(cx - 430f, y - 130f, 860f, 260f), new Color(0f, 0.01f, 0.03f, 0.55f));
            UI.Panel(new Rect(one.x, y - 5f, Span, 10f), Ink);
            // The better the streak, the brighter the track.
            float streak = flow[p] / Rules.MostFlow;
            UI.Panel(new Rect(one.x, y - 2.5f, Span, 5f), UI.Alpha(Color.Lerp(Ice, Gold, streak), 0.35f + 0.5f * streak));

            for (int f = 0; f < 2; f++)
            {
                var at = f == 0 ? one : two;
                bool next = !down && (either || f != s.Foot);
                float close = next && !either ? Mathf.Clamp01(1f - Mathf.Abs(off) / Rules.Good) : 0f, h = hit[p * 2 + f];
                bool now = next && !either && Mathf.Abs(off) <= Rules.Perfect;
                if (either && next) { close = racing ? 0.4f + 0.6f * UI.Pulse(9f) : 0.25f; now = false; }
                if (next) UI.Glow(at, good * 2.4f, UI.Alpha(now ? Gold : Ice, 0.10f + 0.5f * close));
                if (h > 0f) UI.Glow(at, 90f + 130f * (1f - h), UI.Alpha(hot[p * 2 + f] ? Gold : mine, 0.8f * h * h));
                UI.Circle(at, good, UI.Alpha(next ? Ice : White, next ? 0.16f : 0.06f));
                UI.Circle(at, reach + 5f, next ? now ? Gold : UI.Alpha(White, 0.92f) : UI.Alpha(White, 0.28f));
                UI.Circle(at, reach, now ? Color.Lerp(Gold, White, 0.45f) : next ? new Color(0.05f, 0.13f, 0.22f, 1f) : new Color(0.05f, 0.07f, 0.11f, 0.92f));
                UI.Text(new Rect(at.x - 60f, at.y - 40f, 120f, 80f), f == 0 ? "L" : "R", Mathf.RoundToInt(reach * 0.98f), now ? UI.Ink : UI.Alpha(White, next ? 1f : 0.35f), TextAnchor.MiddleCenter, true, now ? 0 : 2);
                UI.Text(new Rect(at.x - 110f, at.y + Mathf.Max(58f, reach + 12f), 220f, 30f), Key(f), 19, UI.Alpha(next ? White : UI.Muted, next ? 1f : 0.6f), TextAnchor.MiddleCenter, true, 1);
            }

            // The light, on its way to the other foot. Past the circle it fades: too late.
            if (!either && !down)
            {
                float g = s.Glide, way = s.Foot == 0 ? 1f : -1f, x = (s.Foot == 0 ? one.x : two.x) + way * Span * Mathf.Min(g, 1.32f), late = Mathf.Clamp01((off - Rules.Perfect) / 0.18f);
                var c = off > Rules.Perfect ? Color.Lerp(Gold, Amber, late) : Color.Lerp(White, Gold, Mathf.Clamp01(g * g));
                for (int i = 1; i <= 7; i++)
                {
                    float back = x - way * i * 13f * Mathf.Clamp01(g * 4f);
                    if ((back - (s.Foot == 0 ? one.x : two.x)) * way > 0f) UI.Circle(new Vector2(back, y), 15f - i * 1.6f, UI.Alpha(c, 0.34f * (1f - i / 8f) * (1f - late)));
                }
                UI.Glow(new Vector2(x, y), 62f, UI.Alpha(c, 0.75f * (1f - 0.7f * late)));
                UI.Circle(new Vector2(x, y), 17f, UI.Alpha(c, 1f - 0.75f * late));
                UI.Circle(new Vector2(x, y), 9f, UI.Alpha(Color.white, 1f - late));
            }

            if (s.Burst > 0f)
            {
                // What is left of a sprint, and then of catching their breath: until that's full again no new streak begins.
                const float wide = 160f;
                float left = s.Sprints ? (s.Burst - Rules.Breath) / Rules.BurstTime : 1f - s.Burst / Rules.Breath;
                var c = s.Sprints ? Ice : UI.Alpha(White, 0.4f);
                UI.Panel(new Rect(cx - wide / 2f, y + 29f, wide, 10f), new Color(1f, 1f, 1f, 0.14f));
                if (s.Sprints) UI.Glow(new Rect(cx - wide / 2f - 20f, y + 9f, wide * left + 40f, 50f), UI.Alpha(Ice, 0.35f));
                if (left > 0.04f) UI.Panel(new Rect(cx - wide / 2f, y + 29f, wide * left, 10f), c);
            }
            else
                // Perfect pushes in a row. All eight, and they can be spent.
                for (int i = 0; i < Rules.MostFlow; i++)
                {
                    float on = Mathf.Clamp01(flow[p] - i), full = ready[p] * (0.5f + 0.5f * Mathf.Sin(time * 9f - i * 0.7f));
                    var at = new Vector2(cx + (i - (Rules.MostFlow - 1) / 2f) * 21f, y + 34f);
                    UI.Circle(at, 6f, new Color(1f, 1f, 1f, 0.16f));
                    if (on > 0f) { UI.Glow(at, 18f + 10f * full, UI.Alpha(Color.Lerp(Gold, Ice, full), (0.4f + 0.4f * full) * on)); UI.Circle(at, (6.5f + 1.5f * full) * on, Color.Lerp(Gold, White, full)); }
                }
            if (ready[p] > 0f)
            {
                UI.Text(new Rect(cx - 150f, y + 48f, 300f, 34f), "BURST READY", 25, UI.Alpha(Ice, ready[p] * (0.7f + 0.3f * UI.Pulse(6f))), TextAnchor.MiddleCenter, true, 2);
                UI.Text(new Rect(cx - 150f, y + 80f, 300f, 26f), Controls.Say("LEFT CLICK + RIGHT CLICK", "LT + RT"), 18, UI.Alpha(White, 0.85f * ready[p]), TextAnchor.MiddleCenter, true, 1);
            }

            if (pop[p] > 0f && !string.IsNullOrEmpty(said[p]))
            {
                float t = 1f - pop[p], size = Mathf.Lerp(1.45f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.12f), 3f)), a = Mathf.Clamp01(pop[p] / 0.35f);
                UI.Text(new Rect(cx - 300f, y - 128f - 12f * t, 600f, 70f), said[p], Mathf.RoundToInt((grade[p] == Grade.Perfect ? 46f : 38f) * size), UI.Alpha(saidColor[p], a), TextAnchor.MiddleCenter, true, 3);
            }
            else if (racing && s.Pushes < 7) Help(either ? "Push off:  left,  right,  left,  right" : Controls.OnPad ? "Pull the trigger when the light is inside the circle" : Controls.Say("Click when the light is inside the circle"), cx, y);
            else if (racing && either && !down) Help(s.V < 0.5f ? "Push off with either foot" : "Keep pushing!", cx, y);
            if (s.Shelter > 0.5f) UI.Text(new Rect(cx - 200f, y - 158f, 400f, 32f), "SLIPSTREAM", 22, UI.Alpha(Ice, 0.6f + 0.4f * UI.Pulse(6f)), TextAnchor.MiddleCenter, true, 2);
        }

        static void Help(string what, float cx, float y) => UI.Text(new Rect(cx - 340f, y - 116f, 680f, 50f), what, 28, UI.Alpha(White, 0.75f + 0.25f * UI.Pulse(5f)), TextAnchor.MiddleCenter, true, 2);

        static void Speed(in Skater s, Rect r)
        {
            var at = new Rect(r.xMax - 226f, UI.H - 118f, 190f, 80f);
            UI.Panel(at, Ink);
            UI.Text(new Rect(at.x + 8f, at.y + 2f, 96f, 74f), Mathf.RoundToInt(s.V * 3.6f).ToString(), 52, White, TextAnchor.MiddleRight, true, 2);
            UI.Text(new Rect(at.x + 112f, at.y + 22f, 76f, 44f), "km/h", 24, UI.Muted, TextAnchor.MiddleLeft, true, 1);
            UI.Bar(new Rect(at.x + 14f, at.yMax - 13f, at.width - 28f, 6f), Mathf.Clamp01(s.V / Rules.Top), Color.Lerp(Ice, Gold, Mathf.Clamp01(s.V / Rules.Top)));
        }

        /// <summary>A bend is coming, and with it a quicker beat.</summary>
        void Bend(Course course, float at, in Skater s, Rect r)
        {
            int turn = course.NextBend(at, out float from);
            float ahead = from - at;
            if (turn == 0 || ahead > 34f || ahead < -14f || s.Done) return;
            float a = Mathf.Clamp01((34f - ahead) / 8f) * Mathf.Clamp01((ahead + 14f) / 6f), cx = r.center.x, y = UI.H * 0.27f;
            for (int i = 0; i < 3; i++)
            {
                float blink = Mathf.Repeat(time * 2.4f - i * 0.22f, 1f) < 0.5f ? 1f : 0.3f;
                UI.Text(new Rect(cx + turn * (92f + i * 30f) - 40f, y - 34f, 80f, 60f), turn > 0 ? ">" : "<", 54, UI.Alpha(Gold, a * blink), TextAnchor.MiddleCenter, true, 3);
                UI.Text(new Rect(cx - turn * (92f + (2 - i) * 30f) - 40f, y - 34f, 80f, 60f), turn > 0 ? ">" : "<", 54, UI.Alpha(Gold, a * blink), TextAnchor.MiddleCenter, true, 3);
            }
            UI.Text(new Rect(cx - 160f, y - 34f, 320f, 44f), "BEND", 38, UI.Alpha(White, a), TextAnchor.MiddleCenter, true, 3);
            UI.Text(new Rect(cx - 200f, y + 10f, 400f, 30f), "quicker beat", 22, UI.Alpha(White, 0.85f * a), TextAnchor.MiddleCenter, false, 2);
        }

        // ---------------------------------------------------------------- the race

        /// <summary>How far they are: the canal as a line, from the start to the finish.</summary>
        void Progress(Runner run)
        {
            float w = Mathf.Min(760f, UI.W * 0.46f), x = UI.W / 2f - w / 2f, y = 152f;
            UI.Panel(new Rect(x - 26f, y - 26f, w + 52f, 52f), Ink);
            UI.Panel(new Rect(x, y - 3f, w, 6f), new Color(1f, 1f, 1f, 0.22f));
            // The finish, chequered.
            for (int i = 0; i < 6; i++) UI.Fill(new Rect(x + w - 8f + i % 2 * 6f, y - 15f + i / 2 * 10f, 6f, 5f), White);
            for (int i = 0; i < 6; i++) UI.Fill(new Rect(x + w - 2f - i % 2 * 6f, y - 10f + i / 2 * 10f, 6f, 5f), White);
            var race = run.Race;
            int front = race.Leader;
            for (int k = 0; k < 2; k++)
            {
                int p = front == 0 ? 1 - k : k; // whoever leads goes on top
                float t = Mathf.Clamp01(run.At(p).x / Course.Length), up = p == 0 ? -7f : 7f;
                var at = new Vector2(x + t * w, y + up);
                UI.Panel(new Rect(x, at.y - 2f, Mathf.Max(4f, t * w), 4f), UI.Alpha(Make.PlayerColors[p], 0.75f));
                if (bump[p] > 0f) UI.Glow(at, 40f, UI.Alpha(White, bump[p] * 0.7f));
                UI.Circle(at, 12f, White);
                UI.Circle(at, 9.5f, Make.PlayerColors[p]);
            }
            float gap = Mathf.Abs(run.At(0).x - run.At(1).x);
            if (front >= 0 && gap > 0.5f && race.Winner < 0)
                UI.Text(new Rect(UI.W / 2f - 200f, y + 28f, 400f, 32f), $"{gap:0.0} m ahead", 21, Make.PlayerColors[front], TextAnchor.MiddleCenter, true, 2);
        }

        static string Clock(float t) => $"{(int)(t / 60f)}:{t % 60f:00.00}";

        static void Finish(Race race, int p, Rect r)
        {
            ref var s = ref race.S[p];
            if (!s.Done) return;
            bool won = race.Winner == p;
            float a = Mathf.Clamp01((race.Time - s.Finished) * 3f), y = UI.H - 210f;
            UI.Panel(new Rect(r.center.x - 210f, y, 420f, 108f), UI.Alpha(Ink, 0.84f * a));
            UI.Fill(new Rect(r.center.x - 186f, y + 98f, 372f, 4f), UI.Alpha(Make.PlayerColors[p], a));
            UI.Text(new Rect(r.center.x - 200f, y + 8f, 400f, 34f), won ? "FINISH" : "SECOND", 24, UI.Alpha(won ? Gold : UI.Muted, a), TextAnchor.MiddleCenter, true, 1);
            UI.Text(new Rect(r.center.x - 200f, y + 36f, 400f, 62f), Clock(s.Finished), 50, UI.Alpha(White, a), TextAnchor.MiddleCenter, true, 2);
        }
    }
}
