using Rabbit.Sim;
using UnityEngine;

namespace Rabbit
{
    /// <summary>What is written over the picture: a hand of cards for each of them, a heart on every one, and how far down it goes.</summary>
    public sealed class RabbitHud
    {
        static readonly Color cream = new Color(0.97f, 0.91f, 0.78f), edge = new Color(0.20f, 0.10f, 0.05f), gold = new Color(1f, 0.82f, 0.42f);
        static readonly string[] names = { "White Rabbit", "Alice" };
        const float Wide = 50f, High = 68f, Turning = 0.45f;

        readonly int who;
        readonly float[] turned = new float[2]; // how long ago a card of theirs was turned over
        readonly int[] hearts = new int[2];
        float flash, begun;
        int metres = -1;
        string deep = "";

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public RabbitHud(int who) { this.who = who; Reset(); }

        public void Reset() { flash = begun = 0f; for (int p = 0; p < 2; p++) { turned[p] = 9f; hearts[p] = Rules.Hearts; } }

        public void Happen(in Moment m) { if (m.Kind == Happening.Hit && (who < 0 || m.Who == who)) flash = 1f; }

        public void Update(Tumble f, bool open, float dt)
        {
            flash *= Mathf.Exp(-3.5f * dt);
            if (open) begun += dt;
            for (int p = 0; p < 2; p++)
            {
                turned[p] += dt;
                if (f.P[p].Hearts != hearts[p]) { if (f.P[p].Hearts < hearts[p]) turned[p] = 0f; hearts[p] = f.P[p].Hearts; }
            }
        }

        public void Draw(Tumble f, RabbitView view, Hands mine, bool open)
        {
            float w = UI.W, h = UI.H;
            if (flash > 0.02f) UI.Vignette(new Rect(0f, 0f, w, h), new Color(0.95f, 0.10f, 0.05f, 0.85f * flash));

            for (int p = 0; p < 2; p++)
            {
                float side = p == 0 ? -1f : 1f, x = w * 0.5f + side * 372f; // beside the score
                for (int i = 0; i < Rules.Hearts; i++) Card(new Vector2(x + side * i * (Wide + 10f), 50f), p, i < hearts[p], i == hearts[p] ? turned[p] : 9f);
                float left = p == 0 ? x - 2f * (Wide + 10f) : x;
                RabbitType.Write(new Rect(left - 60f, 88f, 2f * (Wide + 10f) + 120f, 34f), names[p], 28, Color.Lerp(Make.PlayerColors[p], Color.white, 0.55f));
            }

            int now = Mathf.FloorToInt(f.Depth);
            if (now != metres) { metres = now; deep = now >= 1000 ? now / 1000 + "," + (now % 1000).ToString("000") : now.ToString(); }
            RabbitType.Write(new Rect(w * 0.5f - 300f, h - 104f, 600f, 64f), deep, 62, cream, TextAnchor.MiddleCenter, 3f);
            RabbitType.Write(new Rect(w * 0.5f - 300f, h - 52f, 600f, 34f), f.Over ? "metres, all the way down" : "metres down", 28, UI.Alpha(gold, 0.95f));

            if (who < 0 || f.Over) return;
            float early = 1f - Mathf.Clamp01((begun - 4f) / 0.6f);
            if (early > 0f && f.P[who].Hearts > 0)
            {
                var at = view.Seen(who);
                RabbitType.Write(new Rect(at.x * w - 100f, (1f - at.y) * h - 44f, 200f, 40f), "you", 36, UI.Alpha(gold, early));
                RabbitType.Write(new Rect(w * 0.5f - 600f, h * 0.76f, 1200f, 44f), Controls.Say("Fly with [W] [A] [S] [D] or the mouse", "Fly with either stick"), 36, UI.Alpha(cream, early));
            }
            if (open && mine != null && mine.Pointing && f.P[who].Hearts > 0) // where the mouse has sent them
            {
                Vector2 to = view.At(mine.Spot), at = new Vector2(to.x * w, (1f - to.y) * h);
                float far = Mathf.Clamp01((mine.Spot - f.P[who].At).magnitude - 0.8f);
                UI.Circle(at, 7f, new Color(0.03f, 0.015f, 0.01f, 0.6f * far));
                UI.Circle(at, 4.5f, UI.Alpha(cream, 0.95f * far));
            }
        }

        /// <summary>A card with a heart on it. A lost one turns over, and lies there with its back up.</summary>
        static void Card(Vector2 at, int p, bool there, float ago)
        {
            float t = Mathf.Clamp01(ago / Turning), wide = Wide * (t < 1f ? Mathf.Abs(Mathf.Cos(t * Mathf.PI)) : 1f);
            bool front = there || t < 0.5f;
            var r = new Rect(at.x - wide * 0.5f, at.y - High * 0.5f, wide, High);
            float a = front ? 1f : 0.72f;
            UI.Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 7f), UI.Alpha(edge, 0.9f * a));
            var ink = Color.Lerp(Make.PlayerColors[p], Color.black, 0.12f);
            UI.Fill(r, front ? cream : Color.Lerp(ink, edge, 0.62f));
            if (wide < 12f) return;
            if (front) { if (wide > Wide * 0.7f) UI.Heart(at, 34f, ink); }
            else UI.Fill(new Rect(r.x + 6f, r.y + 6f, r.width - 12f, r.height - 12f), Color.Lerp(ink, edge, 0.35f));
        }
    }
}
