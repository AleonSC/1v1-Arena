using Tin.Sim;
using UnityEngine;

namespace Tin
{
    /// <summary>The scoreboard: who has how many kicks, how long there is left, and what's ready to be done to the other one. All of it is clay (TinSigns).</summary>
    public sealed class TinHud
    {
        static readonly Color White = Color.white, Dark = new Color(0.16f, 0.13f, 0.11f);
        /// <summary>For what's white on the sheet.</summary>
        static readonly Color[] Ink = { new Color(1f, 0.42f, 0.35f), new Color(0.47f, 0.68f, 1f) };
        static readonly string[] Icons = { "string", "bump", "thumb", "rewind" }, Words = { "yoink", "watchit", "thumbs", "back" };
        static readonly string[] Digits = { "d0", "d1", "d2", "d3", "d4", "d5", "d6", "d7", "d8", "d9" };
        static readonly string[][] Keys = { new[] { "R", "Q", "E", "C" }, new[] { "U", "P", "O", "H" }, new[] { "X", "Y", "LT", "B" } };

        /// <summary>How far the small pictures stay off the sides, and off the top.</summary>
        public const float Side = 64f, Top = 222f;
        /// <summary>As in TinShow: what's clay is put anew twelve times a second.</summary>
        const float Shots = 12f;

        readonly float[] pop = new float[2];
        readonly float[,] flash = new float[2, 4];
        string news = ""; int newsWho; float newsT = 9f;
        float now;

        public void Hear(Sim.Event e)
        {
            if (e.Kind == Ev.Poke || e.Kind == Ev.Boot) pop[e.Who] = 1f;
            if (e.Kind == Ev.Ready) flash[e.Who, Mathf.Clamp((int)e.N, 0, 3)] = 1f;
            if (e.Kind >= Ev.String && e.Kind <= Ev.Rewind && e.Kind != Ev.Snap) Say(Words[e.Kind == Ev.String ? 0 : e.Kind == Ev.Bump ? 1 : e.Kind == Ev.Thumb ? 2 : 3], e.Who);
            if (e.Kind == Ev.Floored) Say("oof", 1 - e.Who);
        }
        void Say(string what, int who) { news = what; newsWho = who; newsT = 0f; }

        public void Tick(float dt)
        {
            now += dt; newsT += dt;
            for (int p = 0; p < 2; p++) { pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * 5f); for (int i = 0; i < 4; i++) flash[p, i] = Mathf.MoveTowards(flash[p, i], 0f, dt * 2.2f); }
        }

        /// <summary>The same number of steps a second as everything else that's moved by hand.</summary>
        static float Step(float t) => Mathf.Floor(t * Shots) / Shots;

        /// <summary>A number in the middle of something. sign: what comes before it, or nothing.</summary>
        static void Number(int n, float x, float y, float big, Color c, string sign = null)
        {
            const float close = 0.82f; // each has some room round it that they can share
            n = Mathf.Max(0, n);
            float w = sign != null ? TinSigns.Wide(sign) : 0f;
            int ten = 1;
            while (n / ten >= 10) ten *= 10;
            for (int t = ten; t > 0; t /= 10) w += TinSigns.Wide(Digits[n / t % 10]);
            x -= w * close * big / 2f;
            if (sign != null) Next(sign, ref x, y, big, c);
            for (int t = ten; t > 0; t /= 10) Next(Digits[n / t % 10], ref x, y, big, c);

            static void Next(string name, ref float x, float y, float big, Color c)
            {
                float w = TinSigns.Wide(name) * close * big;
                TinSigns.Put(name, x + w / 2f, y, big, c);
                x += w;
            }
        }

        /// <summary>mine: whose hands are on this machine. open: it has started.</summary>
        public void Draw(Game sim, TinShow show, in Seen seen, bool[] mine, bool open)
        {
            float w = UI.W, h = 1080f, tight = Mathf.Min(1f, seen.Wide / 1.6f);

            // Their small pictures hang under their kicks
            for (int p = 0; p < 2; p++)
            {
                var at = TinLens.Inset(seen.Wide, p);
                float x = w / 2f + at.x * 540f, y = 540f - at.y * 540f;
                if (mine[p] && show.Small >= 1f) TinSigns.Put(p == 0 ? "window0" : "window1", x, y, at.z * 3f, White);
                float jump = 1f + 0.14f * Mathf.Ceil(pop[p] * 2f) / 2f;
                TinSigns.Put(p == 0 ? "plaque0" : "plaque1", x, 108f, tight * jump, White);
                Number(sim.P[p].Kicks, x, 110f, tight * jump * (sim.P[p].Kicks > 99 ? 0.75f : 1f), White);
            }

            int left = Mathf.CeilToInt(Mathf.Max(0f, sim.Left));
            bool late = open && !sim.Over && (left <= 10 || sim.Sudden);
            float beat = late && Mathf.Repeat(now, 1f) < 0.17f ? 1.12f : 1f;
            TinSigns.Put("clock", w / 2f, 106f, tight * beat, White);
            Number(left, w / 2f, 108f, tight * beat * 0.86f, late ? new Color(2f, 0.5f, 0.4f) : White, sim.Sudden ? "plus" : null);

            for (int p = 0; p < 2; p++) Tricks(sim, p, mine[p], w, h, tight);
            if (!sim.Over) for (int p = 0; p < 2; p++) if (sim.P[p].Charge > 0.08f) Meter(show, seen, mine, p, sim.P[p].Charge / Rules.Full);
            foreach (var t in show.Tags)
                if (TinLens.Place(seen, t.At + Vector3.up * (0.2f + Step(t.T) * 0.6f), out var at)) TinSigns.Put("plus1", at.x * w, (1f - at.y) * h, t.T < 0.09f ? 1.15f : t.T > Tag.Lasts - 0.12f ? 0.6f : 0.9f, Ink[t.Who]);
            Missing(show, seen, mine, show.Can, White, w, h, false);
            for (int p = 0; p < 2; p++) Missing(show, seen, mine, show.Spot(p) + Vector3.up * 0.8f, Ink[p], w, h, true);

            if (sim.Over) return;
            if (sim.Sudden && Mathf.Repeat(now, 0.6f) < 0.45f) TinSigns.Put("next", w / 2f, 270f, tight, White);
            else if (newsT < 1.25f && !sim.Sudden) TinSigns.Put(news, w / 2f, 270f, tight * (newsT < 0.08f ? 0.7f : newsT < 0.17f ? 1.12f : newsT > 1.17f ? 0.7f : 1f), Ink[newsWho]);
        }

        /// <summary>Their buttons: in colour when it's ready, and with the seconds until then when it isn't.</summary>
        void Tricks(Game sim, int p, bool mine, float w, float h, float tight)
        {
            var k = sim.P[p];
            // Two on one keyboard have half of it each. Alone, it's the left half
            bool pad = Controls.OnPad(p);
            var keys = Keys[pad ? 2 : Controls.SoloMachine ? 0 : p];
            float step = 116f * tight, edge = 48f + step / 2f;
            for (int i = 0; i < 4; i++)
            {
                float x = p == 0 ? edge + i * step : w - edge - (3 - i) * step, y = h - 52f - step / 2f, wait = k.Wait[i], big = tight * (1f + 0.22f * Mathf.Ceil(flash[p, i] * 3f) / 3f);
                bool ready = wait <= 0f;
                TinSigns.Put(ready ? p == 0 ? "ring0" : "ring1" : "ring2", x, y, big * 0.92f, White);
                TinSigns.Put(Icons[i], x, y, big * 0.80f, ready ? White : new Color(1f, 1f, 1f, 0.22f));
                if (!ready) Number(Mathf.CeilToInt(wait), x, y, tight * 0.58f, White);
                if (!mine) continue;
                TinSigns.Put("key", x, y + 56f * tight, tight * 0.92f, White);
                string key = pad ? keys[i] : Controls.Say(keys[i]);
                UI.Comic(new Rect(x - 50f, y + 34f * tight, 100f, 44f * tight), key, UI.Fits(key, 50f * tight, Mathf.RoundToInt(30f * tight)), Dark);
            }
        }

        /// <summary>That high, or right under a small picture if one is in the way.</summary>
        static float Clear(TinShow show, in Seen seen, bool[] mine, float x, float y, float room)
        {
            for (int p = 0; p < 2; p++)
            {
                if (!mine[p] || show.Small <= 0f) continue;
                var at = TinLens.Inset(seen.Wide, p) * 540f;
                float down = 540f - at.y + at.w + 58f;
                if (Mathf.Abs(x - UI.W / 2f - at.x) < at.z + room && y < down) return down;
            }
            return y;
        }

        /// <summary>How far the foot is back, over the head it belongs to: a row of balls.</summary>
        void Meter(TinShow show, in Seen seen, bool[] mine, int p, float full)
        {
            if (!TinLens.Place(seen, show.Spot(p) + Vector3.up * 1.95f, out var at)) return;
            float x = Mathf.Clamp(at.x * UI.W, 90f, UI.W - 90f), y = Clear(show, seen, mine, x, Mathf.Clamp((1f - at.y) * 1080f, 225f, 830f), 70f);
            for (int i = 0; i < 5; i++)
            {
                bool on = full * 5f > i;
                TinSigns.Put("ball", x + (i - 2) * 27f, y, on ? full >= 1f && Mathf.Repeat(now, 0.17f) < 0.085f ? 1.15f : 0.95f : 0.72f, on ? full >= 1f ? new Color(1f, 0.85f, 0.35f) : Ink[p] : new Color(0.35f, 0.32f, 0.30f));
            }
        }

        /// <summary>Whoever isn't in the picture, at the edge where they'd come in.</summary>
        static void Missing(TinShow show, in Seen seen, bool[] mine, Vector3 at, Color c, float w, float h, bool round)
        {
            bool front = TinLens.Place(seen, at, out var p);
            if (front && p.x > 0.0f && p.x < 1.0f && p.y > -0.15f && p.y < 1.15f) return;
            var d = new Vector2((p.x - 0.5f) * seen.Wide, p.y - 0.5f);
            // Where the line from the middle to it leaves the picture
            float k = Mathf.Min((0.5f - 0.035f) * seen.Wide / Mathf.Max(0.001f, Mathf.Abs(d.x)), 0.30f / Mathf.Max(0.001f, Mathf.Abs(d.y)));
            float x = (0.5f + d.x * k / seen.Wide) * w, y = (0.5f - d.y * k) * h;
            y = Clear(show, seen, mine, x, y, 40f);
            if (round) TinSigns.Put("ball", x - (d.x > 0f ? 44f : -44f), y, 1.3f, c);
            TinSigns.Put(d.x > 0f ? "right" : "left", x, y, 0.85f, c);
        }
    }
}
