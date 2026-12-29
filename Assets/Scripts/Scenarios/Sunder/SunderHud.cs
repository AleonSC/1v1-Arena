using Sunder.Sim;
using UnityEngine;

namespace Sunder
{
    /// <summary>
    /// What is written over the fight. Along the top each fighter's health, energy, surge and forms; in each player's own part
    /// of the screen a mark on the rival, the blows landed in a row, and what can be pressed right now.
    /// </summary>
    public sealed class SunderHud
    {
        static readonly Color Gold = new Color(1f, 0.76f, 0.25f), Back = new Color(0f, 0f, 0f, 0.55f), Pale = new Color(0.92f, 0.94f, 1f);

        readonly float[] shown = { Rules.Health, Rules.Health };
        float stage;
        int star, starForm;
        bool unleash;
        /// <summary>Players who don't want to be told what they can press.</summary>
        public readonly bool[] Quiet = new bool[2];

        public void Reset() { shown[0] = shown[1] = Rules.Health; stage = 0f; }

        public void Tick(Duel d, float dt)
        {
            // Health drains a moment after the blow.
            for (int p = 0; p < 2; p++) shown[p] = d.P[p].Helpless && shown[p] > d.P[p].Hp ? shown[p] : Mathf.MoveTowards(shown[p], d.P[p].Hp, dt * Rules.Health * 0.45f);
            stage = Mathf.MoveTowards(stage, d.Star >= 0 ? 1f : 0f, dt * 6f);
            if (d.Star < 0) return;
            star = d.Star; unleash = d.P[star].St == St.Unleash;
            starForm = unleash ? d.P[star].Form : d.P[star].F < Rules.AscendAt ? d.P[star].Form + 1 : d.P[star].Form;
        }

        public void Draw(Duel d, SunderView view, bool open)
        {
            float w = UI.W;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                if (stage > 0f) DrawStage(d, r);
                else if (open && !d.Over) DrawOwn(d, view, p, r);
                if (part.Value.x > 0f) UI.Fill(new Rect(r.x - 2f, 0f, 4f, UI.H), Color.black);
            }
            for (int p = 0; p < 2; p++) DrawBars(d, view, p, w);
        }

        // ---------------------------------------------------------------- along the top

        void DrawBars(Duel d, SunderView view, int p, float w)
        {
            var f = d.P[p];
            var c = Make.PlayerColors[p];
            float wide = Mathf.Min(560f, w / 2f - 370f), x = p == 0 ? w / 2f - 340f - wide : w / 2f + 340f;
            // Everything empties towards the middle of the screen.
            Rect Part(float y, float high, float t) { float on = wide * Mathf.Clamp01(t); return new Rect(p == 0 ? x + wide - on : x, y, on, high); }
            UI.Panel(new Rect(x - 8f, 18f, wide + 16f, 104f), UI.Dark);
            bool low = f.Hp <= Rules.Health * 0.25f;
            UI.Fill(Part(26f, 28f, 1f), Back);
            UI.Fill(Part(26f, 28f, shown[p] / Rules.Health), new Color(1f, 1f, 1f, 0.75f));
            UI.Fill(Part(26f, 28f, f.Hp / Rules.Health), low ? Color.Lerp(c, Color.white, 0.45f * UI.Pulse(9f)) : c);
            UI.Fill(Part(26f, 9f, f.Hp / Rules.Health), new Color(1f, 1f, 1f, 0.16f));

            bool tired = view.Call == Ev.Tired && view.Caller == p && view.Called < 0.4f;
            UI.Fill(Part(58f, 8f, 1f), tired ? UI.Alpha(UI.Danger, 0.7f) : Back);
            UI.Fill(Part(58f, 8f, f.Energy / Rules.Full), f.Energy < Rules.BeamCost ? UI.Muted : Pale);
            bool full = f.Surge >= Rules.Full;
            UI.Fill(Part(70f, 12f, 1f), Back);
            UI.Fill(Part(70f, 12f, f.Surge / Rules.Full), full ? Color.Lerp(Gold, Color.white, 0.6f * UI.Pulse(9f)) : new Color(0.8f, 0.56f, 0.16f));

            // Its name, its form, and how far it has climbed.
            var n = Rules.Natures[p];
            var aura = Color.Lerp(SunderLook.Aura(p, f.Form), Color.white, 0.35f);
            var line = new Rect(x, 84f, wide, 34f);
            var from = p == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            UI.Text(line, n.Name, 24, Color.white, from, true, 1);
            var name = new Rect(p == 0 ? x : x + 92f, 84f, wide - 92f, 34f);
            UI.Text(name, n.Forms[f.Form], 24, aura, from, true, 1);
            for (int k = 0; k <= Rules.Top; k++)
            {
                float at = p == 0 ? x + 14f + k * 26f : x + wide - 14f - k * 26f;
                UI.Circle(new Vector2(at, 101f), 9f, Back);
                if (k <= f.Form) UI.Circle(new Vector2(at, 101f), k == f.Form ? 8f : 6f, Color.Lerp(SunderLook.Aura(p, k), Color.white, 0.2f));
            }
        }

        // ---------------------------------------------------------------- each player's own part

        void DrawOwn(Duel d, SunderView view, int p, Rect r)
        {
            Fighter me = d.P[p], other = d.P[1 - p];
            bool narrow = r.width < 1200f;
            Mark(d, view, p, r);

            // Blows landed in a row.
            int hits = view.Hits[p];
            if (hits > 1)
            {
                float left = view.HitsLeft(p), pop = 1f + 0.4f * Mathf.Clamp01((left - 1.28f) / 0.12f), a = Mathf.Clamp01(left * 3f);
                float x = p == 0 ? r.x + 60f : r.xMax - 300f;
                UI.Text(new Rect(x, 400f, 240f, 100f), hits.ToString(), Mathf.RoundToInt(88f * pop), UI.Alpha(Gold, a), TextAnchor.LowerCenter, true, 4);
                UI.Text(new Rect(x, 498f, 240f, 40f), "HITS", 30, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 2);
            }

            // What can be pressed right now.
            var low = new Rect(r.x, 900f, r.width, 60f);
            if (d.Locked) DrawLock(d, r);
            else if (Quiet[p]) { }
            else if (me.St == St.Flung && other.St == St.Chase && me.Fumble == 0) Prompt(low, Name(p, 0) + " NOW!", UI.Danger, 54);
            else if (other.St == St.Flung && me.Energy >= Rules.HomingCost && me.Met && (me.St == St.Smash && me.F <= Rules.SmashAt + Rules.ChaseWindow || me.St == St.Strike && me.Combo == Rules.Combo - 1 || me.St == St.Chase && me.F > Rules.ChaseHit))
                Prompt(low, Name(p, 1) + " VANISH   " + Name(p, 2) + " SLAM   " + Name(p, 3) + " FOLLOW", Gold, narrow ? 32 : 42);
            else if (me.St == St.Stagger && me.Chain >= 2 && me.Dur < Rules.BreakStun && me.Energy >= Rules.RevengeCost) Prompt(low, Name(p, 6) + " REVENGE", UI.Danger, narrow ? 32 : 42);
            else if (me.Surge >= Rules.Full)
            {
                var first = new Rect(r.x, 930f, r.width, 44f);
                if (me.Form < Rules.Top) UI.Text(first, Name(p, 4) + ": " + Rules.Natures[p].Forms[me.Form + 1], narrow ? 26 : 32, Color.Lerp(Gold, Color.white, 0.5f * UI.Pulse(7f)), TextAnchor.MiddleCenter, true, 2);
                first.y += narrow ? 36f : 42f;
                UI.Text(first, (me.Form < Rules.Top ? "or " : "") + Name(p, 5) + ": " + Title(Rules.Natures[p].Finale), narrow ? 22 : 26, UI.Alpha(Color.white, 0.8f), TextAnchor.MiddleCenter, true, 2);
            }
            DrawCall(view, p, r);
        }

        // Guard, blast, sense, dash, change, finale, revenge.
        static readonly string[] OnPad = { "RB", "Y", "B", "A", "D-PAD UP", "RT + B", "RIGHT STICK" }, First = { "E", "RIGHT CLICK", "Q", "F", "Z", "5", "R" }, Second = { "RIGHT CTRL", ".", "/", "RIGHT SHIFT", "O", "; + /", "P" };
        /// <summary>What a button is called on whatever this player last used.</summary>
        static string Name(int p, int which)
        {
            if (Controls.OnPad(p)) return OnPad[which];
            string name = (Controls.SoloMachine || p == 0 ? First : Second)[which];
            int plus = name.IndexOf(" + ");
            return plus < 0 ? Controls.Say(name) : Controls.Say(name.Substring(0, plus)) + " + " + Controls.Say(name.Substring(plus + 3));
        }

        static string Title(string s) => s.Substring(0, 1) + s.Substring(1).ToLowerInvariant();

        static void Prompt(Rect r, string s, Color c, int size) => UI.Text(r, s, Mathf.RoundToInt(size * (1f + 0.08f * UI.Pulse(22f))), Color.Lerp(c, Color.white, 0.4f * UI.Pulse(22f)), TextAnchor.MiddleCenter, true, 4);

        /// <summary>Four corners round the rival, so that it isn't lost against the cliffs.</summary>
        void Mark(Duel d, SunderView view, int p, Rect r)
        {
            var eye = view.Eye(p);
            var o = d.P[1 - p];
            if (o.Hidden) return;
            Vector3 heart = view.Figures[1 - p].Heart, at = eye.WorldToScreenPoint(heart);
            if (at.z < 6f) return;
            var mid = new Vector2(at.x / UI.Scale, (Screen.height - at.y) / UI.Scale);
            float size = Mathf.Clamp(1150f / at.z, 22f, 130f), arm = size * 0.32f, a = Mathf.Clamp01((at.z - 6f) / 6f) * 0.85f;
            var c = UI.Alpha(Color.Lerp(Make.PlayerColors[1 - p], Color.white, 0.35f), a);
            if (mid.x < r.x + size || mid.x > r.xMax - size) return;
            for (int k = 0; k < 4; k++)
            {
                float sx = k % 2 == 0 ? -1f : 1f, sy = k < 2 ? -1f : 1f, x = mid.x + sx * size, y = mid.y + sy * size * 1.15f;
                UI.Fill(new Rect(sx < 0f ? x : x - arm, y - 1.5f, arm, 3f), c);
                UI.Fill(new Rect(x - 1.5f, sy < 0f ? y : y - arm, 3f, arm), c);
            }
            UI.Text(new Rect(mid.x - 80f, mid.y + size * 1.15f + 4f, 160f, 28f), Mathf.RoundToInt((heart - view.Figures[p].Heart).magnitude) + " m", 20, c, TextAnchor.UpperCenter, true, 1);
        }

        void DrawLock(Duel d, Rect r)
        {
            float wide = Mathf.Min(620f, r.width - 160f), mid = r.center.x, at = Mathf.Clamp(d.LockV, -1f, 1f) * wide / 2f;
            const float high = 26f, y = 856f;
            UI.Text(new Rect(r.x, y - 78f, r.width, 64f), "BEAMS LOCKED", 46, Color.white, TextAnchor.MiddleCenter, true, 3);
            UI.Panel(new Rect(mid - wide / 2f - 6f, y - 6f, wide + 12f, high + 12f), UI.Dark);
            UI.Fill(new Rect(mid - wide / 2f, y, wide / 2f + at, high), Make.PlayerColors[0]);
            UI.Fill(new Rect(mid + at, y, wide / 2f - at, high), Make.PlayerColors[1]);
            UI.Glow(new Vector2(mid + at, y + high / 2f + 3f * Mathf.Sin(Time.unscaledTime * 60f)), 46f, new Color(1f, 0.95f, 0.85f, 0.9f));
            UI.Fill(new Rect(mid + at - 3f, y - 10f, 6f, high + 20f), Color.white);
            bool ready = d.LockT >= Rules.ClashReady;
            UI.Text(new Rect(r.x, y + 42f, r.width, 44f), ready ? "Hammer your attack buttons!" : "Get ready to hammer your attack buttons", 32, ready ? UI.Alpha(UI.Accent, 0.6f + 0.4f * UI.Pulse(16f)) : UI.Muted, TextAnchor.MiddleCenter, true, 2);
        }

        void DrawCall(SunderView view, int p, Rect r)
        {
            string s = view.Call == Ev.Parry ? "TURNED ASIDE" : view.Call == Ev.Break ? "GUARD BROKEN" : view.Call == Ev.Counter ? "SLIPPED AWAY" : view.Call == Ev.Revenge ? "REVENGE" : view.Call == Ev.ClashWon ? "OVERPOWERED" : null;
            float t = view.Called / 0.9f;
            // Whoever pulled it off sees it; a broken guard is the breaker's doing.
            if (s == null || t >= 1f || p != (view.Call == Ev.Break ? 1 - view.Caller : view.Caller)) return;
            float pop = 1f + 0.5f * Mathf.Exp(-t * 22f), a = Mathf.Clamp01((1f - t) * 3f);
            UI.Text(new Rect(r.x, 190f, r.width, 90f), s, Mathf.RoundToInt(54f * pop), UI.Alpha(Color.Lerp(Make.PlayerColors[p], Color.white, 0.35f), a), TextAnchor.MiddleCenter, true, 4);
        }

        // ---------------------------------------------------------------- the stage

        /// <summary>Black bars, and the name of the form or the finale.</summary>
        void DrawStage(Duel d, Rect r)
        {
            float high = 118f * Mathf.SmoothStep(0f, 1f, stage);
            UI.Fill(new Rect(r.x, 0f, r.width, high), Color.black);
            UI.Fill(new Rect(r.x, 1080f - high, r.width, high), Color.black);
            if (d.Star < 0) return;
            var f = d.P[star];
            var n = Rules.Natures[star];
            bool narrow = r.width < 1200f;
            float since = unleash ? f.F - 6 : f.F - Rules.AscendAt; // the name of a form comes as it breaks open
            if (since < 0f) return;
            float slide = 220f * Mathf.Pow(1f - Mathf.Clamp01(since / 14f), 3f) + since * 0.5f, a = Mathf.Clamp01(since / 6f), side = star == 0 ? 1f : -1f;
            var c = Color.Lerp(SunderLook.Aura(star, starForm), Color.white, 0.3f);
            int big = narrow ? 76 : 120;
            var line = new Rect(r.x + side * slide, 770f, r.width, 50f);
            UI.Text(line, unleash ? n.Name : n.Name + "  ·  FORM " + (starForm + 1), narrow ? 28 : 36, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 2);
            line = new Rect(r.x - side * slide * 0.6f, 806f, r.width, 140f);
            UI.Text(line, unleash ? n.Finale : n.Forms[starForm].ToUpperInvariant(), big, UI.Alpha(c, a), TextAnchor.MiddleCenter, true, 5);
        }
    }
}
