using Sunder.Sim;
using UnityEngine;

namespace Sunder
{
    /// <summary>
    /// What is written over the fight. Along the top each fighter's health, energy, surge and forms; in each player's own part
    /// of the screen a mark on the rival, the blows landed in a row, and what can be pressed right now. Everything leans, sits on
    /// ink, and takes its colours from the fighters' own energy, like the fight itself.
    /// </summary>
    public sealed class SunderHud
    {
        static readonly Color Gold = new Color(1f, 0.76f, 0.25f), Ink = new Color(0.045f, 0.02f, 0.055f), Empty = new Color(0.17f, 0.13f, 0.20f, 0.95f);

        readonly float[] shown = { Rules.Health, Rules.Health };
        /// <summary>How far each one's list of big moves is in, 0 to 1: see DrawMoves.</summary>
        readonly float[] list = new float[2];
        float stage, since;
        int place = Stages.Open;
        int star, starForm;
        bool unleash;
        /// <summary>Players who don't want to be told what they can press.</summary>
        public readonly bool[] Quiet = new bool[2];

        public void Reset() { shown[0] = shown[1] = Rules.Health; list[0] = list[1] = stage = since = 0f; }

        public void Tick(Duel d, float dt)
        {
            if (place != d.Stage.Number) { place = d.Stage.Number; since = 0f; }
            since += dt;
            // Health drains a moment after the blow.
            for (int p = 0; p < 2; p++) shown[p] = d.P[p].Helpless && shown[p] > d.P[p].Hp ? shown[p] : Mathf.MoveTowards(shown[p], d.P[p].Hp, dt * Rules.Health * 0.45f);
            for (int p = 0; p < 2; p++) list[p] = Mathf.MoveTowards(list[p], Listing(d, p) ? 1f : 0f, dt * 7f);
            stage = Mathf.MoveTowards(stage, d.Star >= 0 ? 1f : 0f, dt * 6f);
            if (d.Star < 0) return;
            star = d.Star; unleash = d.P[star].St == St.Unleash;
            starForm = unleash ? d.P[star].Form : d.P[star].F < Rules.AscendAt ? d.P[star].Form + 1 : d.P[star].Form;
        }

        public void Draw(Duel d, SunderView view, bool open)
        {
            float w = UI.W;
            if (!open) since = Mathf.Min(since, 0.6f); // it stays up until the fight begins, and a few seconds more
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                if (stage > 0f) DrawStage(d, r);
                else if (open && !d.Over) DrawOwn(d, view, p, r);
            }
            for (int p = 0; p < 2; p++) DrawBars(d, view, p, w);
            if (stage <= 0f && !d.Over) DrawPlace(d.Stage);
        }

        // ---------------------------------------------------------------- pieces

        /// <summary>One line of slanted lettering with ink round it.</summary>
        static void Word(Rect r, string s, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, float line = 3f)
        {
            var ink = UI.Alpha(Ink, c.a);
            for (int k = 0; line > 0f && k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                UI.Title(new Rect(r.x + Mathf.Cos(a) * line, r.y + Mathf.Sin(a) * line, r.width, r.height), s, size, ink, align);
            }
            UI.Title(r, s, size, c, align);
        }

        /// <summary>A leaning bar on ink. It empties towards the middle of the screen. marks: how many pieces it is cut into.</summary>
        static void Bar(Rect r, int p, float lean, float full, Color c, Color shine, int marks = 1, float was = 0f)
        {
            lean = p == 0 ? lean : -lean;
            UI.Slab(new Rect(r.x - 4f, r.y - 3f, r.width + 8f, r.height + 6f), Ink, lean);
            UI.Slab(r, Empty, lean);
            Rect Part(float t, float y, float high) { float on = r.width * Mathf.Clamp01(t); return new Rect(p == 0 ? r.xMax - on : r.x, r.y + y, on, high); }
            if (was > full) UI.Slab(Part(was, 0f, r.height), new Color(1f, 1f, 1f, 0.85f), lean);
            if (full > 0.004f)
            {
                UI.Slab(Part(full, 0f, r.height), c, lean);
                var top = Part(full, 0f, r.height * 0.34f); // the light on its upper edge
                float slip = lean * 0.66f;
                UI.Slab(new Rect(top.x + Mathf.Max(0f, slip), top.y, Mathf.Max(0f, top.width - Mathf.Abs(slip)), top.height), shine, lean * 0.34f);
            }
            for (int k = 1; k < marks; k++) UI.Slab(new Rect(r.x + r.width * k / marks - 2f - Mathf.Abs(lean) / 2f, r.y, 4f + Mathf.Abs(lean), r.height), Ink, lean);
        }

        // ---------------------------------------------------------------- along the top

        void DrawBars(Duel d, SunderView view, int p, float w)
        {
            var f = d.P[p];
            var ink = SunderLook.Of(p, f.Form);
            var c = Make.PlayerColors[p];
            float wide = Mathf.Min(560f, w / 2f - 370f), x = p == 0 ? w / 2f - 340f - wide : w / 2f + 340f, side = p == 0 ? 1f : -1f;
            TextAnchor outer = p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, inner = p == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;

            // Its name, its form, and how far it has climbed.
            var n = Rules.Natures[p];
            var line = new Rect(x, 10f, wide, 40f);
            Word(line, n.Name, 34, Color.white, outer);
            float name = UI.MeasureTitle(n.Name, 34) + 16f;
            Word(new Rect(p == 0 ? x + name : x, 15f, wide - name, 34f), n.Forms[f.Form].ToUpperInvariant(), 21, ink.Line, outer);
            for (int k = 0; k <= Rules.Top; k++)
            {
                float at = p == 0 ? x + wide - 30f - (Rules.Top - k) * 27f : x + (Rules.Top - k) * 27f;
                var pip = new Rect(at, 21f, 30f, 20f);
                UI.Slab(new Rect(pip.x - 2f, pip.y - 2f, pip.width + 4f, pip.height + 4f), Ink, side * 10f);
                UI.Slab(pip, k > f.Form ? Empty : k == f.Form ? SunderLook.Of(p, k).Line : SunderLook.Of(p, k).Mid, side * 10f);
            }

            float hp = f.Hp / Rules.Health;
            bool low = hp <= 0.25f;
            Bar(new Rect(x, 54f, wide, 32f), p, 18f, hp, low ? Color.Lerp(c, Color.white, 0.45f * UI.Pulse(9f)) : c, new Color(1f, 1f, 1f, 0.28f), 1, shown[p] / Rules.Health);

            // The fuller its energy, the hotter: the same goes for the fire round the body.
            float ki = f.Energy / Rules.Full;
            bool tired = view.Call == Ev.Tired && view.Caller == p && view.Called < 0.5f;
            var at2 = new Rect(p == 0 ? x + 74f : x, 95f, wide - 74f, 17f);
            if (ki > 0.93f) UI.Glow(new Rect(at2.x - 30f, at2.y - 16f, at2.width + 60f, at2.height + 32f), UI.Alpha(ink.Mid, 0.35f + 0.25f * UI.Pulse(8f)));
            Bar(at2, p, 10f, ki, tired ? UI.Danger : ki * Rules.Full < Rules.BeamCost ? Color.Lerp(ink.Low, ink.Mid, 0.4f) : Color.Lerp(ink.Mid, ink.Hot, 0.25f * Mathf.Clamp01(ki * 2f - 1f)), UI.Alpha(ink.Hot, 0.35f + 0.55f * ki), 4);
            Word(new Rect(p == 0 ? x : x + wide - 72f, 91f, 72f, 25f), "KI", 20, tired ? UI.Danger : Color.Lerp(ink.Mid, Color.white, 0.45f), outer, 2f);

            bool full = f.Surge >= Rules.Full;
            var last = new Rect(p == 0 ? x + 74f : x, 120f, wide - 74f, 10f);
            Bar(last, p, 5f, f.Surge / Rules.Full, full ? Color.Lerp(Gold, Color.white, 0.6f * UI.Pulse(9f)) : new Color(0.86f, 0.58f, 0.14f), new Color(1f, 1f, 1f, 0.3f));
            Word(new Rect(p == 0 ? x : x + wide - 72f, 114f, 72f, 22f), "SURGE", 14, full ? Gold : new Color(0.86f, 0.66f, 0.32f), outer, 2f);
            if (full) Word(new Rect(last.x, 130f, last.width, 24f), "READY", 17, Color.Lerp(Gold, Color.white, 0.5f * UI.Pulse(9f)), inner, 2f);
        }

        /// <summary>Where they are, and what is special about it: for the first few seconds.</summary>
        void DrawPlace(Stage s)
        {
            const float keep = 4.5f;
            if (s.Number == Stages.Open || since > keep) return;
            float a = Mathf.Clamp01(since * 3f) * Mathf.Clamp01((keep - since) * 2f), slide = (1f - Mathf.Clamp01(since * 3f)) * 60f, mid = UI.W / 2f;
            float wide = Mathf.Max(UI.MeasureTitle(s.Name.ToUpperInvariant(), 54), UI.MeasureTitle(s.Says, 25)) + 130f;
            UI.Slab(new Rect(mid - wide / 2f - slide, 176f, wide, 116f), UI.Alpha(Ink, 0.72f * a), 34f);
            UI.Slab(new Rect(mid - wide / 2f - slide, 292f, wide, 5f), UI.Alpha(SunderLook.Paint(s.Mid), a), 1.5f);
            Word(new Rect(mid - 900f - slide, 180f, 1800f, 66f), s.Name.ToUpperInvariant(), 54, UI.Alpha(SunderLook.Paint(s.Hot), a), TextAnchor.MiddleCenter, 4f);
            Word(new Rect(mid - 900f - slide, 246f, 1800f, 38f), s.Says, 25, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, 2f);
        }

        // ---------------------------------------------------------------- each player's own part

        void DrawOwn(Duel d, SunderView view, int p, Rect r)
        {
            Fighter me = d.P[p], other = d.P[1 - p];
            Mark(d, view, p, r);

            // Blows landed in a row.
            int hits = view.Hits[p];
            if (hits > 1)
            {
                float left = view.HitsLeft(p), pop = 1f + 0.4f * Mathf.Clamp01((left - 1.28f) / 0.12f), a = Mathf.Clamp01(left * 3f), side = p == 0 ? 1f : -1f;
                float x = p == 0 ? r.x + 50f : r.xMax - 290f;
                UI.Slab(new Rect(x - 6f, 452f, 252f, 46f), UI.Alpha(Ink, 0.8f * a), side * 24f);
                UI.Slab(new Rect(p == 0 ? x : x + 240f * (1f - Mathf.Clamp01(left / 1.4f)), 502f, 240f * Mathf.Clamp01(left / 1.4f), 6f), UI.Alpha(Gold, a), side * 3f); // how long there is left for the next one
                Word(new Rect(x, 396f, 130f, 110f), hits.ToString(), Mathf.RoundToInt(78f * pop), UI.Alpha(Gold, a), TextAnchor.MiddleRight, 5f);
                Word(new Rect(x + 140f, 452f, 100f, 46f), "HITS", 27, UI.Alpha(Color.white, a), TextAnchor.MiddleLeft, 2f);
            }

            // What can be pressed right now.
            const float y = 904f;
            bool tired = view.Call == Ev.Tired && view.Caller == p && view.Called < 0.9f;
            if (d.Locked) DrawLock(d, r);
            else if (Quiet[p]) { }
            else if (me.St == St.Flung && other.St == St.Chase && me.Fumble == 0) Press(r, y, 40, UI.Danger, true, Name(0), "NOW!");
            else if (other.St == St.Flung && me.Energy >= Rules.HomingCost && me.Met && (me.St == St.Smash && me.F <= Rules.SmashAt + Rules.ChaseWindow || me.St == St.Strike && me.Combo == Rules.Combo - 1 || me.St == St.Chase && me.F > Rules.ChaseHit))
                Press(r, y, 30, Gold, true, Name(1), "VANISH", Name(2), "SLAM", Name(3), "FOLLOW");
            else if (me.St == St.Stagger && me.Chain >= 2 && me.Dur < Rules.BreakStun && me.Energy >= Rules.RevengeCost) Press(r, y, 34, UI.Danger, true, Name(6), "REVENGE");
            else if (tired) Word(new Rect(r.x, y, r.width, 54f), "NOT ENOUGH KI", 34, UI.Alpha(UI.Danger, Mathf.Clamp01((0.9f - view.Called) * 4f)));
            else if (me.Surge >= Rules.Full && list[p] <= 0f) // the list has these as well
            {
                string finale = Rules.Natures[p].Finale;
                if (me.Form < Rules.Top) Press(r, 946f, 25, Gold, false, Name(4), Rules.Natures[p].Forms[me.Form + 1].ToUpperInvariant(), Name(5), finale); else Press(r, 946f, 25, Gold, false, Name(5), finale);
            }
            if (!Quiet[p] && !d.Locked) DrawMoves(d, p, r);
            DrawCall(view, p, me.Form, r);
        }

        /// <summary>Power is held, and nothing keeps it from a big move: the states in which Duel.Choose listens.</summary>
        static bool Listing(Duel d, int p)
        {
            var f = d.P[p];
            return (f.Held & Btn.Power) != 0 && d.Star < 0 && !d.Over && (f.St == St.Fly || f.St == St.Gather || f.St == St.Dash || f.St == St.Guard || f.St == St.Sense);
        }

        /// <summary>While Power is held: every big move, the button that is still missing for it, and what it takes. What there isn't enough for is dark.</summary>
        void DrawMoves(Duel d, int p, Rect r)
        {
            float a = Mathf.SmoothStep(0f, 1f, list[p]);
            if (a <= 0f) return;
            var f = d.P[p];
            var ki = Color.Lerp(SunderLook.Of(p, f.Form).Mid, Color.white, 0.45f);
            bool full = f.Surge >= Rules.Full;
            float caps = 0f, words = 0f, costs = UI.MeasureTitle("FULL SURGE", 17);
            int rows = f.Form < Rules.Top ? 4 : 3;
            for (int k = 0; k < rows; k++) { Move(k, out string cap, out string word, out _, out _, out _); caps = Mathf.Max(caps, UI.MeasureTitle(cap, 24)); words = Mathf.Max(words, UI.MeasureTitle(word, 26)); }
            const float high = 48f, step = 56f, low = 1040f, lean = 13f;
            caps += 44f;
            float wide = caps + words + costs + 78f, x = r.xMax - 36f - wide + (1f - a) * 50f, y = low - rows * step;
            string hold = "HOLD " + (Controls.OnPad ? "RT" : Controls.Say("SHIFT")) + " AND PRESS";
            UI.Slab(new Rect(x - 4f, y - 46f, UI.MeasureTitle(hold, 20) + 50f, 38f), UI.Alpha(Ink, 0.86f * a), lean);
            UI.Title(new Rect(x + 18f, y - 46f, wide, 38f), hold, 20, UI.Alpha(Color.white, a), TextAnchor.MiddleLeft);
            for (int k = 0; k < rows; k++, y += step)
            {
                Move(k, out string cap, out string word, out string cost, out bool can, out var c);
                UI.Slab(new Rect(x - 4f, y - 4f, wide + 8f, high + 8f), UI.Alpha(Ink, 0.86f * a), lean);
                UI.Slab(new Rect(x, y, caps, high), UI.Alpha(can ? c : new Color(0.36f, 0.32f, 0.40f), a), lean);
                UI.Title(new Rect(x, y, caps, high), cap, 24, UI.Alpha(Ink, a));
                UI.Title(new Rect(x + caps + 18f, y, words + 20f, high), word, 26, can ? UI.Alpha(Color.white, a) : new Color(0.62f, 0.58f, 0.67f, a), TextAnchor.MiddleLeft);
                UI.Title(new Rect(x + wide - costs - 26f, y, costs + 4f, high), cost, 17, UI.Alpha(can ? c : UI.Danger, a), TextAnchor.MiddleRight);
            }

            void Move(int k, out string cap, out string word, out string cost, out bool can, out Color c)
            {
                c = k < 2 ? ki : Gold;
                switch (k)
                {
                    case 0: cap = Name(3); word = "DRAGON DASH"; cost = "KI"; can = f.Energy > 1f; break;
                    case 1: cap = Name(1); word = "BEAM"; cost = Mathf.RoundToInt(Rules.BeamCost) + " KI"; can = f.Energy >= Rules.BeamCost; break;
                    case 2: cap = Name(2); word = "FINALE"; cost = "FULL SURGE"; can = full && d.Zone < 0; break;
                    default: cap = Name(4); word = "TRANSFORM"; cost = "FULL SURGE"; can = full; break;
                }
            }
        }

        /// <summary>Buttons in a row, each on a cap of its own with what it does beside it. now: it has to be quick.</summary>
        static void Press(Rect r, float y, int size, Color c, bool now, params string[] what)
        {
            float beat = now ? UI.Pulse(22f) : 0f, high, all;
            while (true) // as large as there is room for
            {
                high = size * 1.75f; all = 0f;
                for (int k = 0; k < what.Length; k += 2) all += UI.MeasureTitle(what[k], size) + UI.MeasureTitle(what[k + 1], size) + size * 3.1f;
                if (all <= r.width - 60f || size <= 12) break;
                size--;
            }
            float x = r.center.x - all / 2f, lean = high * 0.28f;
            for (int k = 0; k < what.Length; k += 2)
            {
                float cap = UI.MeasureTitle(what[k], size) + size * 1.3f, word = UI.MeasureTitle(what[k + 1], size) + size * 1.4f;
                UI.Slab(new Rect(x - 4f, y - 4f, cap + word + 8f, high + 8f), UI.Alpha(Ink, 0.86f), lean);
                UI.Slab(new Rect(x, y, cap, high), Color.Lerp(c, Color.white, 0.55f * beat), lean);
                UI.Title(new Rect(x, y, cap, high), what[k], size, Ink);
                UI.Title(new Rect(x + cap, y, word - size * 0.3f, high), what[k + 1], size, Color.Lerp(Color.white, c, 0.5f * beat));
                x += cap + word + size * 0.4f;
            }
        }

        // Guard, blast, sense, dash, change, finale, revenge.
        static readonly string[] OnPad = { "RB", "Y", "B", "A", "D-PAD UP", "RT + B", "RIGHT STICK" }, Keys = { "E", "RIGHT CLICK", "Q", "F", "Z", "5", "R" };
        /// <summary>What a button is called on whatever was used last.</summary>
        static string Name(int which)
        {
            if (Controls.OnPad) return OnPad[which];
            string name = Keys[which];
            int plus = name.IndexOf(" + ");
            return plus < 0 ? Controls.Say(name) : Controls.Say(name.Substring(0, plus)) + " + " + Controls.Say(name.Substring(plus + 3));
        }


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
            for (int pass = 0; pass < 2; pass++) // ink first
                for (int k = 0; k < 4; k++)
                {
                    float sx = k % 2 == 0 ? -1f : 1f, sy = k < 2 ? -1f : 1f, x = mid.x + sx * size, y = mid.y + sy * size * 1.15f, t = pass == 0 ? 3.5f : 1.75f, more = pass == 0 ? 2f : 0f;
                    var ink = pass == 0 ? UI.Alpha(Ink, a) : c;
                    UI.Fill(new Rect((sx < 0f ? x : x - arm) - more, y - t, arm + more * 2f, t * 2f), ink);
                    UI.Fill(new Rect(x - t, (sy < 0f ? y : y - arm) - more, t * 2f, arm + more * 2f), ink);
                }
            // How much it has left, and how far away it is.
            float low = mid.y + size * 1.15f + 10f, wide = Mathf.Max(70f, size * 1.5f);
            var bar = new Rect(mid.x - wide / 2f, low, wide, 7f);
            UI.Slab(new Rect(bar.x - 2f, bar.y - 2f, bar.width + 4f, bar.height + 4f), UI.Alpha(Ink, a), 5f);
            if (o.Hp > 0f) UI.Slab(new Rect(bar.x, bar.y, bar.width * o.Hp / Rules.Health, bar.height), c, 4f);
            UI.Text(new Rect(mid.x - 80f, low + 11f, 160f, 24f), Mathf.RoundToInt((heart - view.Figures[p].Heart).magnitude) + " m", 18, UI.Alpha(Color.white, a), TextAnchor.UpperCenter, true, 2);
        }

        void DrawLock(Duel d, Rect r)
        {
            float wide = Mathf.Min(620f, r.width - 160f), mid = r.center.x, at = Mathf.Clamp(d.LockV, -1f, 1f) * wide / 2f;
            const float high = 26f, y = 856f;
            Word(new Rect(r.x, y - 84f, r.width, 64f), "BEAMS LOCKED", 48, Color.white, TextAnchor.MiddleCenter, 4f);
            Color a = SunderLook.Of(0, d.P[0].Form).Mid, b = SunderLook.Of(1, d.P[1].Form).Mid;
            UI.Slab(new Rect(mid - wide / 2f - 8f, y - 6f, wide + 16f, high + 12f), Ink, 16f);
            UI.Slab(new Rect(mid - wide / 2f, y, wide / 2f + at + 6f, high), a, 12f);
            UI.Slab(new Rect(mid + at - 6f, y, wide / 2f - at + 6f, high), b, 12f);
            UI.Glow(new Vector2(mid + at, y + high / 2f + 3f * Mathf.Sin(Time.unscaledTime * 60f)), 52f, new Color(1f, 0.97f, 0.9f, 0.95f));
            UI.Slab(new Rect(mid + at - 12f, y - 10f, 24f, high + 20f), Color.white, 18f);
            bool ready = d.LockT >= Rules.ClashReady;
            Word(new Rect(r.x, y + 42f, r.width, 46f), ready ? "HAMMER YOUR ATTACK BUTTONS!" : "GET READY TO HAMMER YOUR ATTACK BUTTONS", ready ? 32 : 24, ready ? Color.Lerp(Gold, Color.white, 0.7f * UI.Pulse(16f)) : Color.white);
        }

        void DrawCall(SunderView view, int p, int form, Rect r)
        {
            string s = view.Call == Ev.Parry ? "TURNED ASIDE" : view.Call == Ev.Break ? "GUARD BROKEN" : view.Call == Ev.Counter ? "SLIPPED AWAY" : view.Call == Ev.Revenge ? "REVENGE" : view.Call == Ev.ClashWon ? "OVERPOWERED" : null;
            float t = view.Called / 0.9f;
            // Whoever pulled it off sees it; a broken guard is the breaker's doing.
            if (s == null || t >= 1f || p != (view.Call == Ev.Break ? 1 - view.Caller : view.Caller)) return;
            float pop = 1f + 0.5f * Mathf.Exp(-t * 22f), a = Mathf.Clamp01((1f - t) * 3f);
            // A stroke of ink that shoots in, and the word on it.
            float side = p == 0 ? 1f : -1f, wide = (UI.MeasureTitle(s, 46) + 150f) * (1f - Mathf.Exp(-t * 16f)), x = r.center.x - side * 90f * Mathf.Exp(-t * 14f);
            UI.Slab(new Rect(x - wide / 2f, 200f, wide, 70f), UI.Alpha(Ink, 0.85f * a), 34f);
            UI.Slab(new Rect(x - wide / 2f + 20f, 266f, wide - 24f, 6f), UI.Alpha(SunderLook.Aura(p, form), a), 3f);
            Word(new Rect(r.x + x - r.center.x, 200f, r.width, 68f), s, Mathf.RoundToInt(46f * pop), UI.Alpha(Color.white, a));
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
            float since = unleash ? f.F - 6 : f.F - Rules.AscendAt; // the name of a form comes as it breaks open
            if (since < 0f) return;
            float slide = 220f * Mathf.Pow(1f - Mathf.Clamp01(since / 14f), 3f) + since * 0.5f, a = Mathf.Clamp01(since / 6f), side = star == 0 ? 1f : -1f;
            var ink = SunderLook.Of(star, starForm);
            string s = unleash ? n.Finale : n.Forms[starForm].ToUpperInvariant();
            int big = 104;
            while (big > 40 && UI.MeasureTitle(s, big) > r.width - 130f) big -= 4;
            float wide = Mathf.Min(r.width + 200f, UI.MeasureTitle(s, big) + 260f) * Mathf.SmoothStep(0f, 1f, since / 9f), at = r.center.x - side * slide * 0.6f;
            UI.Slab(new Rect(at - wide / 2f, 812f, wide, 118f), UI.Alpha(Ink, 0.9f * a), side * 60f);
            UI.Slab(new Rect(at - wide / 2f + 10f, 926f, wide - 20f, 9f), UI.Alpha(ink.Mid, a), side * 5f);
            Word(new Rect(r.x + side * slide, 764f, r.width, 50f), unleash ? n.Name : n.Name + "  ·  FORM " + (starForm + 1), 32, UI.Alpha(Color.white, a));
            Word(new Rect(r.x + at - r.center.x, 806f, r.width, 128f), s, big, UI.Alpha(Color.Lerp(ink.Mid, ink.Hot, 0.45f), a), TextAnchor.MiddleCenter, 5f);
        }
    }
}
