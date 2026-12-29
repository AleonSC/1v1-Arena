using Bridge.Sim;
using UnityEngine;

namespace Bridge
{
    /// <summary>What's written over the picture: what they say, what to press, and what they get. Nobody gets to see here what the other one has picked.</summary>
    public sealed class BridgeHud
    {
        static readonly Color Ink = new Color(0.045f, 0.060f, 0.085f, 0.86f), White = new Color(1f, 0.98f, 0.94f), Gold = new Color(1f, 0.80f, 0.28f), Pale = new Color(0.72f, 0.79f, 0.86f), Paper = new Color(0.98f, 0.96f, 0.90f), Rose = new Color(1f, 0.42f, 0.38f);

        readonly int viewer;
        readonly Camera camera;
        readonly float[] pop = new float[2];
        readonly int[] picks = new int[2];

        /// <summary>viewer: whose machine this is, -1 if both play on it, -2 if nobody does.</summary>
        public BridgeHud(int viewer, Camera camera) { this.viewer = viewer; this.camera = camera; }

        bool Plays(int p) => viewer == -1 || viewer == p;
        /// <summary>Only somebody who has a screen to themselves is shown what they've picked.</summary>
        bool Shown(int p) => viewer == p;

        public void Update(Deal deal, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * 3f);
                if (deal.Sides[p].Picks != picks[p]) { picks[p] = deal.Sides[p].Picks; pop[p] = 1f; }
            }
        }

        public void Draw(Deal deal)
        {
            // In a window that's narrower than usual everything gets smaller.
            float k = Mathf.Min(1f, UI.W / 1700f);
            if (deal.Stage == Stage.Talk)
            {
                for (int p = 0; p < 2; p++) Panel(deal, p, k);
                for (int p = 0; p < 2; p++) Bubble(deal, p, k);
                if (deal.LastCall) LastCall(deal, k);
                else Stakes(k, Mathf.Clamp01(deal.Since * 2f));
            }
            if (deal.Open) for (int p = 0; p < 2; p++) Got(deal, p, k);
        }

        /// <summary>A spot on the bridge, on the canvas.</summary>
        Vector2 On(Vector3 world)
        {
            Vector3 v = camera.WorldToViewportPoint(world);
            return new Vector2(v.x * UI.W, (1f - v.y) * UI.H);
        }

        static int Px(float size, float k) => Mathf.Max(10, Mathf.RoundToInt(size * k));

        // ---------------------------------------------------------------- what's at stake

        static void Stakes(float k, float a)
        {
            float wide = 830f * k, high = 44f * k;
            var r = new Rect(UI.W / 2f - wide / 2f, 150f, wide, high);
            UI.Panel(r, UI.Alpha(Ink, 0.72f * a));
            string line = $"{UI.Colored("BOTH FULL", Gold)}  +1 each     {UI.Colored("ONE EMPTY", Rose)}  +1 / -1     {UI.Colored("BOTH EMPTY", Pale)}  0";
            UI.Text(r, line, Px(25f, k), UI.Alpha(White, a), TextAnchor.MiddleCenter, true, 1);
        }

        static void LastCall(Deal deal, float k)
        {
            float beat = 1f - Mathf.Repeat(deal.Left, 1f);
            int size = Px(92f + 22f * (1f - Mathf.Clamp01(beat * 4f)), k);
            UI.Text(new Rect(0f, 180f, UI.W, 60f), "LAST CALL", Px(40f, k), Gold, TextAnchor.MiddleCenter, true, 3);
            UI.Text(new Rect(0f, 226f, UI.W, 130f), Mathf.CeilToInt(deal.Left).ToString(), size, Color.Lerp(White, UI.Danger, UI.Pulse(9f) * 0.6f), TextAnchor.MiddleCenter, true, 5);
        }

        // ---------------------------------------------------------------- each player's own corner

        string Key(int p, int which)
        {
            if (Controls.OnPad(p)) return new[] { "LEFT", "RIGHT", "UP", "DOWN", "A" }[which];
            return Controls.Say((viewer == -1 && p == 1 ? new[] { "LEFT", "RIGHT", "UP", "DOWN", "ENTER" } : new[] { "A", "D", "W", "S", "SPACE" })[which]);
        }

        /// <summary>A key and what it does. Returns where the next one goes.</summary>
        static float Cap(float x, float y, string key, string what, float k, float a)
        {
            int size = Px(21f, k);
            float wide = Mathf.Max(34f * k, UI.Measure(key, size, true) + 18f * k), high = 34f * k;
            var r = new Rect(x, y, wide, high);
            UI.Panel(new Rect(r.x, r.y + 3f * k, r.width, r.height), new Color(0f, 0f, 0f, 0.5f * a), true);
            UI.Panel(r, UI.Alpha(Paper, a), true);
            UI.Text(r, key, size, UI.Alpha(UI.Ink, a), TextAnchor.MiddleCenter, true, 0);
            float next = UI.Measure(what, size, true);
            UI.Text(new Rect(r.xMax + 8f * k, y, next + 6f, high), what, size, UI.Alpha(White, 0.92f * a), TextAnchor.MiddleLeft, true, 1);
            return r.xMax + 8f * k + next + 22f * k;
        }

        void Panel(Deal deal, int p, float k)
        {
            ref var s = ref deal.Sides[p];
            bool plays = Plays(p), shown = Shown(p);
            float wide = 640f * k, high = (plays ? 224f : 76f) * k, margin = 32f;
            // Online, the corner below says who you are.
            float under = viewer == -1 ? margin : 56f;
            var r = new Rect(p == 0 ? margin : UI.W - margin - wide, UI.H - under - high, wide, high);
            if (!plays) { r.width = wide = 430f * k; if (p == 1) r.x = UI.W - margin - wide; }
            var c = Make.PlayerColors[p];
            UI.Panel(r, Ink);
            UI.Panel(new Rect(p == 0 ? r.x : r.xMax - 8f, r.y, 8f, r.height), c);

            // Who it is, and how far they've got.
            float x = r.x + 26f * k, y = r.y + 16f * k, room = wide - 52f * k;
            UI.Text(new Rect(x, y, room, 42f * k), Make.PlayerName(p), Px(30f, k), Color.Lerp(c, White, 0.35f), TextAnchor.MiddleLeft, true, 2);
            string state = s.Ready ? "READY" : s.Picks == 0 ? "hasn't picked" : "has picked";
            UI.Text(new Rect(x, y, room, 42f * k), state, Px(s.Ready ? 30f : 24f, k), s.Ready ? Color.Lerp(Gold, White, UI.Pulse(5f) * 0.4f) : Color.Lerp(s.Picks == 0 ? Pale : White, Gold, pop[p]), TextAnchor.MiddleRight, true, 2);
            if (!plays) return;

            // The two cases. With both players at one screen neither lights up, whatever was pressed.
            float each = (room - 14f * k) / 2f, top = y + 52f * k, tall = 76f * k;
            for (int i = 0; i < 2; i++)
            {
                bool full = i == 0, on = shown && s.Full == full;
                float jump = shown ? on ? pop[p] : 0f : pop[p] * 0.6f;
                var card = new Rect(x + i * (each + 14f * k), top - 5f * k * jump, each, tall);
                var paint = full ? new Color(0.78f, 0.53f, 0.12f) : new Color(0.36f, 0.42f, 0.50f);
                if (on) UI.Panel(new Rect(card.x - 4f, card.y - 4f, card.width + 8f, card.height + 8f), Gold);
                UI.Panel(card, on || !shown ? paint : UI.Alpha(paint, 0.38f));
                Suitcase(new Vector2(card.x + 48f * k, card.center.y), 27f * k, full, on || !shown ? 1f : 0.45f);
                UI.Text(new Rect(card.x + 90f * k, card.y + 6f * k, card.width - 96f * k, 40f * k), full ? "FULL" : "EMPTY", Px(33f, k), UI.Alpha(White, on || !shown ? 1f : 0.55f), TextAnchor.MiddleLeft, true, 2);
                UI.Text(new Rect(card.x + 90f * k, card.y + 41f * k, card.width - 96f * k, 28f * k), Key(p, i) + (on ? "  ·  your pick" : ""), Px(20f, k), UI.Alpha(on ? Gold : White, on || !shown ? 0.95f : 0.6f), TextAnchor.MiddleLeft, true, 1);
            }
            y = top + tall + 22f * k;
            bool may = s.Ago >= Rules.SayEvery;
            x = Cap(x, y, Key(p, 2), "Promise", k, may ? 1f : 0.45f);
            x = Cap(x, y, Key(p, 3), "Doubt", k, may ? 1f : 0.45f);
            Cap(x, y, Key(p, 4), s.Ready ? "Not ready" : "Ready", k, deal.LastCall ? 0.35f : 1f);
        }

        /// <summary>A little briefcase: with gold in it, or with nothing.</summary>
        static void Suitcase(Vector2 at, float s, bool full, float a)
        {
            var brown = UI.Alpha(new Color(0.40f, 0.22f, 0.11f), a);
            UI.Fill(new Rect(at.x - s * 0.42f, at.y - s * 0.98f, s * 0.84f, s * 0.13f), brown);
            foreach (float side in new[] { -0.42f, 0.29f }) UI.Fill(new Rect(at.x + s * side, at.y - s * 0.98f, s * 0.13f, s * 0.35f), brown);
            UI.Panel(new Rect(at.x - s, at.y - s * 0.68f, s * 2f, s * 1.42f), brown, true);
            var inside = new Rect(at.x - s * 0.82f, at.y - s * 0.50f, s * 1.64f, s * 1.06f);
            UI.Fill(inside, UI.Alpha(full ? new Color(0.62f, 0.30f, 0.06f) : new Color(0.10f, 0.08f, 0.09f), a));
            if (!full) return;
            for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) UI.Fill(new Rect(inside.x + s * (0.10f + i * 0.51f), inside.y + s * (0.10f + j * 0.46f), s * 0.42f, s * 0.36f), UI.Alpha(j == 0 ? Gold : new Color(1f, 0.70f, 0.18f), a));
        }

        // ---------------------------------------------------------------- over their heads

        void Bubble(Deal deal, int p, float k)
        {
            ref var s = ref deal.Sides[p];
            if (s.Said == 0 || s.Ago > Rules.SayTime) return;
            float grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(s.Ago / 0.16f), 3f), a = Mathf.Clamp01((Rules.SayTime - s.Ago) / 0.25f);
            string line = Lines.Text(s.Line);
            bool promise = Lines.IsPromise(s.Line);
            int size = Px(36f * Mathf.Lerp(0.6f, 1f, grow), k);
            Vector2 head = On(Scene.Face(deal, p) + new Vector3(0f, 0.36f, 0f));
            float wide = UI.Measure(line, size, true) + 52f * k, high = size * 1.95f, out_ = p == 0 ? -1f : 1f;
            var r = new Rect(Mathf.Clamp(head.x + out_ * 60f * k - wide / 2f, 24f, UI.W - 24f - wide), head.y - high - 34f * k, wide, high);
            var paper = UI.Alpha(promise ? Paper : new Color(0.93f, 0.95f, 1f), a);
            UI.Panel(new Rect(r.x + 4f, r.y + 6f, r.width, r.height), new Color(0f, 0f, 0f, 0.35f * a));
            UI.Panel(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), UI.Alpha(Make.PlayerColors[p], a));
            UI.Panel(r, paper);
            // Its tail: dots that lead to the head.
            UI.Circle(new Vector2(Mathf.Lerp(head.x, r.center.x, 0.35f), r.yMax + 13f * k), 8f * k, paper);
            UI.Circle(new Vector2(Mathf.Lerp(head.x, r.center.x, 0.15f), r.yMax + 28f * k), 5f * k, paper);
            UI.Text(r, line, size, UI.Alpha(UI.Ink, a), TextAnchor.MiddleCenter, true, 0);
        }

        static void Got(Deal deal, int p, float k, float after, Vector2 at)
        {
            bool gold = deal.Sides[1 - p].Full;
            float grow = Mathf.Clamp01(after / 0.18f), size = Mathf.Lerp(1.7f, 1f, 1f - Mathf.Pow(1f - grow, 3f));
            var c = UI.Alpha(gold ? Color.Lerp(Gold, White, UI.Pulse(6f) * 0.35f) : Pale, grow);
            UI.Text(new Rect(at.x - 320f, at.y - 74f * k, 640f, 74f * k), gold ? "GOLD!" : "A MOTH", Px((gold ? 66f : 54f) * size, k), c, TextAnchor.MiddleCenter, true, 4);
        }

        void Got(Deal deal, int p, float k)
        {
            float after = deal.Since - Rules.OpenAt - 0.35f;
            if (after <= 0f || deal.Since > Rules.SwapTime - 0.1f) return;
            Vector2 at = On(Scene.Face(deal, p) + new Vector3(0f, 0.42f, 0f));
            Got(deal, p, k, after, new Vector2(at.x, Mathf.Max(at.y, 172f))); // the camera is close by then
        }
    }
}
