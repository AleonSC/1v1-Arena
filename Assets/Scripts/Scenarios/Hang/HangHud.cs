using Hang.Sim;
using UnityEngine;

namespace Hang
{
    /// <summary>What is written over the picture: who they are, how high they hang, what is ready, and the words that go with a blow.</summary>
    public sealed class HangHud
    {
        static readonly Color cream = new Color(0.96f, 0.94f, 0.88f), dark = new Color(0.03f, 0.03f, 0.035f), grey = new Color(0.62f, 0.61f, 0.58f);
        const float Box = 84f, Gap = 14f;

        readonly int who;
        float begun, danger;

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public HangHud(int who) => this.who = who;

        public void Reset() => begun = danger = 0f;

        public void Update(Chase g, bool open, float dt)
        {
            if (open) begun += dt;
            bool low = who >= 0 && !g.Over && g.P[who].At.y < 14f && g.P[who].Speed.y < 2f;
            danger = Mathf.MoveTowards(danger, low ? 1f : 0f, dt * 6f);
        }

        public void Draw(Chase g, HangView view, bool open)
        {
            float w = UI.W, h = UI.H;
            for (int p = 0; p < 2; p++)
            {
                float x = w * 0.5f + (p == 0 ? -372f : 372f); // beside the score
                HangType.Write(new Rect(x - 200f, 20f, 400f, 40f), HangLook.Names[p], 34, HangLook.Line[p]);
                HangType.Write(new Rect(x - 200f, 58f, 400f, 30f), g.P[p].Hits == 1 ? "1 hit taken" : g.P[p].Hits + " hits taken", 22, cream, TextAnchor.MiddleCenter, 2f);
            }
            Words(view, w, h);
            if (g.Over) return;
            Height(g, h);
            if (who < 0) return;
            Rival(view, w, h);
            Moves(g.P[who], g.Time, w, h);
            if (danger > 0.01f)
            {
                UI.Vignette(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.75f * danger));
                HangType.Write(new Rect(w * 0.5f - 400f, h * 0.70f, 800f, 70f), "The street!", 58, UI.Alpha(cream, danger));
            }
            float early = 1f - Mathf.Clamp01((begun - 5f) / 0.6f);
            if (early > 0f && open && danger < 0.5f) HangType.Write(new Rect(w * 0.5f - 700f, h * 0.76f, 1400f, 44f), Controls.Say("Hold [Space] to swing. Let go on the way up.", "Hold [A] to swing. Let go on the way up."), 34, UI.Alpha(cream, early));
        }

        static void Words(HangView view, float w, float h)
        {
            foreach (var word in view.Words)
            {
                var at = view.Seen(word.At + new Vector3(0f, 1.5f + word.Age * 1.6f, 0f));
                if (at.z < 0.5f) continue;
                float pop = word.Age < 0.09f ? 0.5f + word.Age * 7.5f : 1.175f - 0.175f * Mathf.Clamp01((word.Age - 0.09f) * 9f), a = Mathf.Clamp01((0.95f - word.Age) * 4f);
                var spot = new Vector2(Mathf.Clamp(at.x, 0.16f, 0.84f) * w, Mathf.Clamp(1f - at.y, 0.18f, 0.72f) * h);
                var was = HangType.Turn(spot, -7f, pop);
                HangType.Write(new Rect(spot.x - 500f, spot.y - 80f, 1000f, 160f), word.Text, word.Big ? 104 : 62, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, word.Big ? 6f : 4f);
                GUI.matrix = was;
            }
        }

        /// <summary>How high both of them hang, down the left side: at the bottom is the street.</summary>
        void Height(Chase g, float h)
        {
            const float x = 54f;
            float top = h * 0.32f, tall = h * 0.42f;
            UI.Fill(new Rect(x - 3f, top - 2f, 10f, tall + 4f), UI.Alpha(dark, 0.7f));
            UI.Fill(new Rect(x, top, 4f, tall), UI.Alpha(cream, 0.85f));
            UI.Fill(new Rect(x - 16f, top + tall, 36f, 5f), cream);
            HangType.Write(new Rect(x - 46f, top + tall + 8f, 120f, 26f), "street", 21, cream, TextAnchor.MiddleCenter, 2f);
            for (int i = 0; i < 2; i++)
            {
                int p = who == 0 ? 1 - i : i; // their own on top
                float y = top + tall * (1f - Mathf.Clamp01(g.P[p].At.y / Rules.Ceiling));
                float r = p == who ? 13f : 9f;
                UI.Circle(new Vector2(x + 2f, y), r + 3f, dark);
                UI.Circle(new Vector2(x + 2f, y), r, HangLook.Line[p]);
            }
        }

        /// <summary>Which way the rival is, while they are out of the picture.</summary>
        void Rival(HangView view, float w, float h)
        {
            var at = view.Seen(view.At[1 - who]);
            if (at.z > 0f && at.x > 0.02f && at.x < 0.98f && at.y > 0.02f && at.y < 0.98f) return;
            var way = new Vector2(at.x - 0.5f, 0.5f - at.y);
            if (at.z < 0f) way = new Vector2(-way.x, Mathf.Abs(way.y) + 0.3f);
            way /= Mathf.Max(Mathf.Abs(way.x) / 0.45f, Mathf.Abs(way.y) / 0.36f, 0.001f);
            var spot = new Vector2((0.5f + way.x) * w, (0.5f + way.y) * h);
            if (spot.x > w - 48f - 4f * (Box + Gap)) spot.y = Mathf.Min(spot.y, h - 220f); // not under the moves
            float far = (view.At[0] - view.At[1]).magnitude;
            UI.Circle(spot, 25f, dark);
            UI.Circle(spot, 21f, HangLook.Line[1 - who]);
            HangType.Write(new Rect(spot.x - 60f, spot.y - 20f, 120f, 40f), Mathf.RoundToInt(far).ToString(), 24, Color.white, TextAnchor.MiddleCenter, 2f);
        }

        /// <summary>At the bottom right: how much the line still holds, what each move is on, and when it is ready again.</summary>
        static void Moves(in Flyer p, float time, float w, float h)
        {
            float x = w - 48f - 4f * Box - 3f * Gap, y = h - 158f;
            bool weak = p.On && p.Left < 0.28f, now = weak && Mathf.Repeat(time, 0.2f) < 0.1f;
            Move(new Rect(x, y, Box, Box), "Swing", Controls.Say("Space", "A"), p.On ? p.Left : 1f, p.On, now);
            Move(new Rect(x + (Box + Gap), y, Box, Box), "Kick", Controls.Say("Click", "X"), 1f - p.Kick / Rules.KickWait, p.Doing == Doing.Kick, false);
            Move(new Rect(x + (Box + Gap) * 2f, y, Box, Box), "Yank", Controls.Say("R-Click", "Y"), 1f - p.Yank / Rules.YankWait, p.Shot, false);
            Move(new Rect(x + (Box + Gap) * 3f, y, Box, Box), "Dodge", Controls.Say("Left Shift", "B"), 1f - p.Dodge / Rules.DodgeWait, p.Doing == Doing.Dodge, false);
            if (weak) HangType.Write(new Rect(x - 40f, y - 50f, Box + 80f, 40f), "Let go!", 32, now ? Color.white : cream);
        }

        static void Move(Rect r, string name, string key, float ready, bool busy, bool blink)
        {
            ready = Mathf.Clamp01(ready);
            bool there = ready >= 1f || busy;
            UI.Fill(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), there ? cream : grey);
            UI.Fill(r, dark);
            float full = r.height * ready;
            UI.Fill(new Rect(r.x, r.yMax - full, r.width, full), blink ? Color.white : there ? new Color(0.36f, 0.36f, 0.37f) : new Color(0.20f, 0.20f, 0.21f));
            HangType.Write(r, name, 25, there ? Color.white : grey, TextAnchor.MiddleCenter, 2f);
            int size = 24;
            while (size > 13 && HangType.Wide(key, size) > r.width + 2f) size--;
            float wide = Mathf.Max(40f, HangType.Wide(key, size) + 8f);
            var k = new Rect(r.center.x - wide / 2f, r.yMax + 14f, wide, 34f);
            UI.Fill(new Rect(k.x - 2f, k.y - 2f, k.width + 4f, k.height + 4f), dark);
            UI.Fill(k, cream);
            HangType.Write(k, key, size, dark, TextAnchor.MiddleCenter, 0f);
        }
    }
}
