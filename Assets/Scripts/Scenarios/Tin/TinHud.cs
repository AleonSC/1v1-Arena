using Tin.Sim;
using UnityEngine;

namespace Tin
{
    /// <summary>What a camcorder writes over its picture: that it's running, how late it is, and here also who has how many kicks and what's ready to be done to the other one.</summary>
    public sealed class TinHud
    {
        static readonly Color White = new Color(0.96f, 0.96f, 0.92f), Dark = new Color(0.05f, 0.05f, 0.07f);
        static readonly Color[] Ink = { new Color(1f, 0.33f, 0.27f), new Color(0.42f, 0.63f, 1f) };
        static readonly string[] Names = { "STRING", "BUMP", "THUMB", "REWIND" };
        static readonly string[][] Keys = { new[] { "R", "Q", "E", "C" }, new[] { "U", "P", "O", "H" }, new[] { "X", "Y", "LT", "B" } };

        /// <summary>How far everything stays off the sides.</summary>
        public const float Side = 92f;

        readonly float[] pop = new float[2];
        readonly float[,] flash = new float[2, 4];
        string news = ""; int newsWho; float newsT = 9f;
        float now;

        public void Hear(Sim.Event e)
        {
            if (e.Kind == Ev.Poke || e.Kind == Ev.Boot) pop[e.Who] = 1f;
            if (e.Kind == Ev.Ready) flash[e.Who, Mathf.Clamp((int)e.N, 0, 3)] = 1f;
            if (e.Kind >= Ev.String && e.Kind <= Ev.Rewind && e.Kind != Ev.Snap) Say(e.Kind == Ev.String ? "YOINK!" : e.Kind == Ev.Bump ? "HEY, WATCH IT!" : e.Kind == Ev.Thumb ? "THUMB ON THE LENS" : "<< REW", e.Who);
            if (e.Kind == Ev.Floored) Say("OOF!", 1 - e.Who);
        }
        void Say(string what, int who) { news = what; newsWho = who; newsT = 0f; }

        public void Tick(float dt)
        {
            now += dt; newsT += dt;
            for (int p = 0; p < 2; p++) { pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * 5f); for (int i = 0; i < 4; i++) flash[p, i] = Mathf.MoveTowards(flash[p, i], 0f, dt * 1.6f); }
        }

        /// <summary>Letters with a hard shadow, as they came out of a chip.</summary>
        static void Write(float x, float y, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleLeft)
        {
            const float w = 1100f;
            float left = align == TextAnchor.MiddleLeft ? x : align == TextAnchor.MiddleRight ? x - w : x - w / 2f, off = Mathf.Max(2f, size / 18f);
            UI.Pixels(new Rect(left + off, y - size * 0.6f + off, w, size * 1.2f), text, size, UI.Alpha(Dark, c.a * 0.9f), align);
            UI.Pixels(new Rect(left, y - size * 0.6f, w, size * 1.2f), text, size, c, align);
        }

        /// <summary>mine: whose hands are on this machine. open: it has started.</summary>
        public void Draw(Game sim, TinShow show, in Seen seen, bool[] mine, bool open)
        {
            float w = UI.W, h = 1080f;
            bool blink = Mathf.Repeat(now, 1.1f) < 0.7f;
            if (blink || !open) UI.Circle(new Vector2(Side + 15f, 104f), 15f, open ? new Color(1f, 0.16f, 0.13f) : UI.Alpha(White, 0.5f));
            Write(Side + 44f, 104f, open ? "REC" : "STBY", 52, White);

            // The tape runs from 7:51
            int left = Mathf.CeilToInt(Mathf.Max(0f, sim.Left));
            bool late = open && !sim.Over && left <= 10;
            Write(w - Side, 104f, sim.Sudden ? "+" + left : left / 60 + ":" + (left % 60).ToString("00"), 52, late && Mathf.Repeat(now, 0.5f) < 0.25f ? new Color(1f, 0.4f, 0.3f) : White, TextAnchor.MiddleRight);
            for (int p = 0; p < 2; p++) Write(p == 0 ? Side : w - Side, 172f, "KICKS " + sim.P[p].Kicks, 68 + Mathf.RoundToInt(pop[p] * 16f), Color.Lerp(Ink[p], Color.white, pop[p] * 0.7f), p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            int minute = 51 + (int)(sim.Time / 60f);
            Write(w / 2f, h - 74f, "JUL 14 1996  7:" + minute + " PM", 40, White, TextAnchor.MiddleCenter);

            for (int p = 0; p < 2; p++) Tricks(sim, p, mine[p], p == 0 ? Side : w - Side, h);
            if (!sim.Over) for (int p = 0; p < 2; p++) if (sim.P[p].Charge > 0.08f) Meter(show, seen, p, sim.P[p].Charge / Rules.Full);
            foreach (var t in show.Tags)
                if (TinLens.Place(seen, t.At + Vector3.up * (0.2f + t.T * 0.5f), out var at)) Write(at.x * w, (1f - at.y) * h, "+1", 60 + Mathf.RoundToInt(20f * Mathf.Max(0f, 1f - t.T * 6f)), UI.Alpha(Ink[t.Who], Mathf.Clamp01((Tag.Lasts - t.T) * 4f)), TextAnchor.MiddleCenter);
            Missing(seen, show.Can, White, w, h, false);
            for (int p = 0; p < 2; p++) Missing(seen, show.Spot(p) + Vector3.up * 0.8f, Ink[p], w, h, true);

            if (sim.Over) return;
            if (sim.Sudden && Mathf.Repeat(now, 0.6f) < 0.4f) Write(w / 2f, 250f, "NEXT KICK WINS", 68, White, TextAnchor.MiddleCenter);
            else if (newsT < 1.3f && !sim.Sudden) Write(w / 2f, 250f, news, 60, UI.Alpha(Ink[newsWho], Mathf.Clamp01((1.3f - newsT) * 4f)), TextAnchor.MiddleCenter);
        }

        void Tricks(Game sim, int p, bool mine, float x, float h)
        {
            var k = sim.P[p];
            var align = p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            // Two on one keyboard have half of it each. Alone, it's the left half
            var keys = Keys[Controls.OnPad(p) ? 2 : Controls.SoloMachine ? 0 : p];
            for (int i = 0; i < 4; i++)
            {
                float y = h - 74f - (3 - i) * 44f, wait = k.Wait[i];
                bool ready = wait <= 0f;
                string key = mine ? "[" + keys[i] + "]" : "", state = ready ? "" : Mathf.CeilToInt(wait).ToString();
                string text = p == 0 ? (mine ? key + " " : "") + Names[i] + (ready ? "" : "  " + state) : (ready ? "" : state + "  ") + Names[i] + (mine ? " " + key : "");
                Write(x, y, text, 38, ready ? Color.Lerp(Ink[p], Color.white, flash[p, i]) : UI.Alpha(new Color(0.72f, 0.72f, 0.72f), 0.62f), align);
            }
        }

        /// <summary>How far the foot is back, over the head it belongs to.</summary>
        void Meter(TinShow show, in Seen seen, int p, float full)
        {
            if (!TinLens.Place(seen, show.Spot(p) + Vector3.up * 1.95f, out var at)) return;
            float x = Mathf.Clamp(at.x * UI.W, 90f, UI.W - 90f), y = Mathf.Clamp((1f - at.y) * 1080f, 225f, 830f);
            UI.Fill(new Rect(x - 54f, y - 9f, 108f, 18f), Dark);
            for (int i = 0; i < 8; i++) if (full * 8f > i) UI.Fill(new Rect(x - 50f + i * 12.6f, y - 5f, 10.6f, 10f), i >= 5 ? Color.Lerp(White, Ink[p], full >= 1f && Mathf.Repeat(now, 0.16f) < 0.08f ? 1f : 0f) : Ink[p]);
        }

        /// <summary>Whoever isn't in the picture, at the edge where they'd come in.</summary>
        static void Missing(in Seen seen, Vector3 at, Color c, float w, float h, bool round)
        {
            bool front = TinLens.Place(seen, at, out var p);
            if (front && p.x > 0.0f && p.x < 1.0f && p.y > -0.15f && p.y < 1.15f) return;
            var d = new Vector2((p.x - 0.5f) * seen.Wide, p.y - 0.5f);
            // Where the line from the middle to it leaves the picture
            float k = Mathf.Min((0.5f - 0.035f) * seen.Wide / Mathf.Max(0.001f, Mathf.Abs(d.x)), 0.30f / Mathf.Max(0.001f, Mathf.Abs(d.y)));
            float x = (0.5f + d.x * k / seen.Wide) * w, y = (0.5f - d.y * k) * h;
            if (round) UI.Circle(new Vector2(x, y), 20f, Dark);
            if (round) UI.Circle(new Vector2(x, y), 16f, c);
            Write(x + (d.x > 0f ? 30f : -30f), y, d.x > 0f ? ">" : "<", 60, c, TextAnchor.MiddleCenter);
        }
    }
}
