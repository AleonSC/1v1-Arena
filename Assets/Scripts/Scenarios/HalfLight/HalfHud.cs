using HalfPipe.Sim;
using UnityEngine;

namespace HalfPipe
{
    /// <summary>What is written over the picture: how fast, who is first and by how much, how far it still is, where the rival is, and what just happened.</summary>
    public sealed class HalfHud
    {
        static readonly Color ink = new Color(0.10f, 0.13f, 0.19f), paper = new Color(1f, 1f, 1f, 0.86f), pale = new Color(0.10f, 0.13f, 0.19f, 0.16f), quiet = new Color(0.10f, 0.13f, 0.19f, 0.62f);
        /// <summary>As their light: your own, and your rival's.</summary>
        static readonly Color[] sign = { new Color(0f, 0.47f, 0.90f), new Color(0.93f, 0.22f, 0.06f) };
        const float Box = 84f, Gap = 14f, Feet = 4.889f;

        readonly int who;
        string said = "";
        Color tone;
        float news = 9f, lasts, begun, pushed, hurt, lit, by;
        bool draft;

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public HalfHud(int who) => this.who = who;

        public void Reset() { news = 9f; begun = pushed = hurt = lit = by = 0f; draft = false; }

        void Say(string text, Color c, float forSeconds = 1.3f) { said = text; tone = c; news = 0f; lasts = forSeconds; }
        string Name(int p) => who < 0 ? Make.PlayerName(p) : p == who ? "You" : "Rival";
        int Tone(int p) => who < 0 ? p : p == who ? 0 : 1;

        public void Happen(Race g, in Moment m)
        {
            bool mine = m.Who == who;
            if (m.Kind == Ev.Finish) { news = 9f; by = Mathf.Abs(g.Riders[0].S - g.Riders[1].S); return; }
            if (g.Over) return;
            if (m.Kind == Ev.Pass) { if (who < 0) Say(Name(m.Who) + " leads", sign[Tone(m.Who)]); else Say(mine ? "You lead" : "Rival leads", sign[Tone(m.Who)], 1f); return; }
            if (m.Kind == Ev.Knock && who >= 0 && !mine) { Say("You knocked them aside!", sign[0]); return; }
            if (who >= 0 && !mine) return;
            string whose = who < 0 ? Name(m.Who) + ": " : "";
            switch (m.Kind)
            {
                case Ev.Pad: pushed = 1f; if (who >= 0 && (news > lasts || said == "+32 mph")) Say("+32 mph", ink, 0.7f); break;
                case Ev.Dash: pushed = 1f; break;
                case Ev.Knock: hurt = 1f; Say(whose + "Knocked aside!", sign[1]); break;
                case Ev.Smash: hurt = 1f; Say(whose + "Crash!", sign[1]); break;
                case Ev.Touch: hurt = 1f; Say(whose + (who < 0 ? "Hit the light!" : "You hit their light!"), sign[1]); break;
                case Ev.Boom: Say(whose + "Sound barrier!", ink, 1.6f); break;
                case Ev.Top: Say(whose + "1,000 mph!", sign[0], 1.8f); break;
            }
        }

        public void Update(Race g, HalfView view, bool open, float dt)
        {
            news += dt;
            if (open) begun += dt;
            pushed = Mathf.MoveTowards(pushed, 0f, dt * 2f); hurt = Mathf.MoveTowards(hurt, 0f, dt * 2f);
            draft = open && !g.Over && g.Riders[view.Me].Draft;
            lit = Mathf.MoveTowards(lit, draft ? 1f : 0f, dt * 7f);
            if (who < 0 || g.Over || news < lasts) return;
            float s = g.Riders[who].S, ahead = s + g.Riders[who].V * Rules.Mph * 1.6f;
            foreach (var t in Track.Tunnels)
            {
                if (s < t.x - Track.Curl && ahead >= t.x - Track.Curl) { Say("Tunnel. Use the roof!", ink, 1.6f); break; }
                if (s < t.y && ahead >= t.y) { Say("The roof ends!", ink, 1.6f); break; }
            }
        }

        public void Draw(Race g, HalfView view, bool open)
        {
            float w = UI.W, h = UI.H;
            Rival(g, view, w, h);
            Speed(view, h);
            Map(view, w, h);
            Place(view, h);
            if (who >= 0 && !g.Over) Moves(g.Riders[who], w, h);
            if (g.Over)
            {
                int feet = Mathf.RoundToInt(by * Feet);
                string gap = feet < 3 ? "" : " by " + feet.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " ft";
                if (g.Winner < 0) Slip(new Vector2(w * 0.5f, h * 0.25f), "A dead heat", 64, ink, 1f);
                else Slip(new Vector2(w * 0.5f, h * 0.25f), Name(g.Winner) + (g.Winner == who ? " win" : " wins") + gap, 64, sign[Tone(g.Winner)], 1f);
            }
            else if (news < lasts) { float a = Mathf.Clamp01((lasts - news) * 5f), grown = news < 0.08f ? 0.7f + news * 4f : 1f; Slip(new Vector2(w * 0.5f, h * 0.25f), said, Mathf.RoundToInt(54f * grown), tone, a); }
            else if (lit > 0.01f) Slip(new Vector2(w * 0.5f, h * 0.25f), "Slipstream", 44, sign[1], lit);
            float early = 1f - Mathf.Clamp01((begun - 5f) / 0.6f);
            if (who >= 0 && open && early > 0f) Slip(new Vector2(w * 0.5f, h * 0.34f), Controls.Say("[A] [D] to steer. It speeds up by itself.", "[Left stick] to steer. It speeds up by itself."), 32, ink, early);
        }

        /// <summary>White letters on a strip of that colour.</summary>
        static void Slip(Vector2 middle, string text, int size, Color c, float a)
        {
            float wide = UI.MeasureSign(text, size) + size * 1.1f, high = size * 1.36f;
            UI.Fill(new Rect(middle.x - wide * 0.5f, middle.y - high * 0.5f, wide, high), UI.Alpha(c, 0.92f * a));
            UI.Sign(new Rect(middle.x - wide * 0.5f, middle.y - high * 0.5f, wide, high), text, size, UI.Alpha(Color.white, a));
        }

        void Speed(HalfView view, float h)
        {
            const float wide = 340f, high = 124f;
            float v = view.V[view.Me], x = 48f, y = h - 158f, full = wide - 32f;
            UI.Fill(new Rect(x, y, wide, high), paper);
            UI.Sign(new Rect(x + 16f, y + 2f, 214f, 94f), Mathf.RoundToInt(v).ToString("N0", System.Globalization.CultureInfo.InvariantCulture), 92, Color.Lerp(Color.Lerp(ink, sign[0], pushed), sign[1], hurt), TextAnchor.MiddleRight);
            UI.Sign(new Rect(x + 242f, y + 26f, 80f, 60f), "mph", 40, quiet, TextAnchor.MiddleLeft);
            UI.Fill(new Rect(x + 16f, y + 102f, full, 10f), pale);
            UI.Fill(new Rect(x + 16f, y + 102f, full * Mathf.Clamp01(v / Rules.Top), 10f), sign[Tone(view.Me)]);
            UI.Fill(new Rect(x + 15f + full * Rules.Sound / Rules.Top, y + 98f, 3f, 18f), ink); // the speed of sound
        }

        /// <summary>The whole track as a line. It is thick where there is a roof.</summary>
        void Map(HalfView view, float w, float h)
        {
            const float wide = 720f;
            float x = w * 0.5f - wide * 0.5f, y = h - 44f;
            float At(float s) => x + wide * Mathf.Clamp01(s / Track.Long);
            UI.Fill(new Rect(x - 22f, y - 19f, wide + 44f, 38f), paper);
            UI.Fill(new Rect(x, y - 1.5f, wide, 3f), ink);
            foreach (var t in Track.Tunnels) UI.Fill(new Rect(At(t.x), y - 6f, At(t.y) - At(t.x), 12f), quiet);
            UI.Fill(new Rect(x + wide - 1.5f, y - 12f, 3f, 24f), ink);
            for (int i = 0; i < 2; i++)
            {
                int p = i == 0 ? 1 - view.Me : view.Me; // your own on top
                UI.Circle(new Vector2(At(view.S[p]), y), i == 0 ? 11f : 14f, Color.white);
                UI.Circle(new Vector2(At(view.S[p]), y), i == 0 ? 8f : 11f, sign[Tone(p)]);
            }
        }

        void Place(HalfView view, float h)
        {
            int me = view.Me;
            float gap = view.S[me] - view.S[1 - me];
            int feet = Mathf.RoundToInt(Mathf.Abs(gap) * Feet);
            var r = new Rect(48f, h - 296f, 340f, 124f);
            UI.Fill(r, paper);
            UI.Fill(new Rect(r.x, r.y, 8f, r.height), sign[Tone(me)]);
            UI.Sign(new Rect(r.x + 26f, r.y + 4f, 200f, 72f), feet < 3 ? "Even" : gap > 0f ? "1st" : "2nd", 70, ink, TextAnchor.MiddleLeft);
            UI.Sign(new Rect(r.x + 26f, r.y + 76f, 216f, 38f), who < 0 ? Name(me) : feet < 3 ? "side by side" : feet.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + (gap > 0f ? " ft ahead" : " ft behind"), 32, quiet, TextAnchor.MiddleLeft);
        }

        /// <summary>A sign over the rival, or at the edge they are beyond.</summary>
        void Rival(Race g, HalfView view, float w, float h)
        {
            if (g.Over) return;
            int p = 1 - view.Me;
            var at = view.Seen(p);
            float far = view.S[p] - view.S[view.Me];
            string text = Name(p);
            if (Mathf.Abs(far) > 12f) text += "  " + Mathf.RoundToInt(Mathf.Abs(far) * Feet).ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " ft";
            bool behind = at.z < 1f;
            var spot = behind ? new Vector2(w * 0.5f, h - 88f) : new Vector2(Mathf.Clamp(at.x, 0.08f, 0.92f) * w, Mathf.Clamp(1f - at.y, 0.16f, 0.70f) * h);
            float wide = UI.MeasureSign(text, 28) + 28f;
            var r = new Rect(spot.x - wide * 0.5f, spot.y - (behind ? 19f : 54f), wide, 38f);
            UI.Fill(r, UI.Alpha(sign[Tone(p)], 0.92f));
            UI.Sign(r, text, 28, Color.white);
            if (!behind) UI.Fang(new Rect(spot.x - 9f, r.yMax, 18f, 13f), UI.Alpha(sign[Tone(p)], 0.92f));
        }

        /// <summary>At the bottom right: what there is to press.</summary>
        static void Moves(Rider b, float w, float h)
        {
            float x = w - 48f - 3f * Box - 2f * Gap, y = h - 158f;
            Move(new Rect(x, y, Box, Box), "Steer", Controls.Say("A D", "Stick"), Mathf.Abs(b.Held.Steer) > 0.2f);
            Move(new Rect(x + Box + Gap, y, Box, Box), "Brake", Controls.Say("S", "LT"), b.Held.Brake > 0.1f);
            Move(new Rect(x + 2f * (Box + Gap), y, Box, Box), "Dash", Controls.Say("Space", "A"), b.Dashing, 1f - b.Wait / Rules.DashWait);
        }

        static void Move(Rect r, string name, string key, bool busy, float ready = 1f)
        {
            UI.Fill(r, busy ? sign[0] : paper);
            if (!busy && ready < 1f) { float high = r.height * Mathf.Clamp01(ready); UI.Fill(new Rect(r.x, r.yMax - high, r.width, high), pale); } // it fills up
            UI.Sign(r, name, 30, busy ? Color.white : ready < 1f ? quiet : ink);
            UI.Fill(new Rect(r.x, r.yMax + 6f, r.width, 34f), UI.Alpha(ink, 0.88f));
            UI.Sign(new Rect(r.x, r.yMax + 6f, r.width, 34f), key, 26, Color.white);
        }
    }
}
