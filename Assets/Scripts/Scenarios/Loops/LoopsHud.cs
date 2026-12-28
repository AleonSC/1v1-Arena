using Loops.Sim;
using UnityEngine;

namespace Loops
{
    /// <summary>
    /// What is written over it all: which loop it is and how much of it is left, a map of the ship with everybody on it, what there is
    /// to do where they stand, and a word of advice for as long as they need one.
    /// </summary>
    public sealed class LoopsHud
    {
        static readonly Color Cream = LoopsLook.Cream, Ink = LoopsLook.Ink, Gold = LoopsLook.Gold, Bad = new Color(0.95f, 0.32f, 0.22f);
        static readonly Color[] Soft = { new Color(1f, 0.55f, 0.47f), new Color(0.55f, 0.74f, 1f) };

        // How long each player has seen each piece of advice
        const int Tips = 4;
        const float Enough = 5.5f;
        readonly float[] seen = new float[2 * Tips];
        readonly int[] tip = { -1, -1 };
        readonly float[] tipFor = new float[2];
        readonly string[] tipSays = { "", "" };

        /// <summary>What to do next, for each of them.</summary>
        readonly Guide guide = new Guide();

        public void Reset() { System.Array.Clear(seen, 0, seen.Length); tip[0] = tip[1] = -1; guide.Reset(); }

        // ---------------------------------------------------------------- advice

        void Advise(Voyage v, LoopsView view, int p, float dt)
        {
            var me = v.Live[p];
            int found = -1;
            string says = null;
            float z = me.At.y;
            void Tip(int n, bool when, string text) { if (found < 0 && when && seen[p * Tips + n] < Enough) { found = n; says = text; } }
            if (v.Phase == Phase.Run && !v.Over)
            {
                Tip(0, v.Loop == 1 && z < 9f, "In 20 seconds it all starts again. Whatever you do now, you'll do again.");
                Tip(1, me.Act == Act.Hold && me.Station >= 0 && Deck.KindOf(me.Station) == Kind.Wheel, "The more of you turn it, the faster it opens.");
                Tip(2, z < Deck.EndZ && view.SinceStuck[p] < 4f, "You used to get through here. Something was different this time.");
                Tip(3, v.Loop > 1 && Close(v, p), "Shove one of their past selves with " + Push(p) + ", and it's gone for this loop.");
            }
            if (found >= 0) { seen[p * Tips + found] += dt; tipSays[p] = says; }
            if (found == tip[p]) { if (found >= 0) tipFor[p] = Mathf.Min(1f, tipFor[p] + dt * 5f); }
            else if ((tipFor[p] -= dt * 6f) <= 0f) { tip[p] = found; tipFor[p] = 0f; }
        }

        static bool Close(Voyage v, int p)
        {
            for (int i = 0; i < v.Loop - 1; i++) { var o = v.Past[1 - p][i]; if (o.On && (o.At - v.Live[p].At).sqrMagnitude < 12f && Deck.Sees(o.At, v.Live[p].At)) return true; }
            return false;
        }

        public void Tick(Voyage v, LoopsView view, bool open, float dt)
        {
            guide.Watch(v);
            if (open) for (int p = 0; p < 2; p++) if (GameManager.ViewportFor(p).HasValue) Advise(v, view, p, dt);
        }

        // ---------------------------------------------------------------- small helpers

        static string Key(int player, string first, string second, string pad) => Controls.OnPad(player) ? pad : Controls.SoloMachine || player == 0 ? first : second;
        static string Use(int p) => Key(p, "[E]", "[O]", "[LT]");
        static string Push(int p) => Key(p, "[click]", "[Enter]", "[RT]");

        /// <summary>Where something is on the screen. False if it is behind the eye.</summary>
        static bool Spot(Camera eye, Vector3 world, float left, out Vector2 at)
        {
            var p = eye.WorldToScreenPoint(world);
            at = new Vector2(p.x / UI.Scale - left, (Screen.height - p.y) / UI.Scale);
            return p.z > 0.1f;
        }

        /// <summary>A piece of card with a thick line round it, not quite straight.</summary>
        static void Card(Rect r, Color c, float a = 1f, float line = 4f)
        {
            UI.Panel(new Rect(r.x - line + 3f, r.y - line + 5f, r.width + 2f * line, r.height + 2f * line), UI.Alpha(Ink, 0.45f * a));
            UI.Panel(new Rect(r.x - line, r.y - line, r.width + 2f * line, r.height + 2f * line), UI.Alpha(Ink, a));
            UI.Panel(r, UI.Alpha(c, a));
        }

        /// <summary>Big letters with ink round them. They jump a little, 8 times a second.</summary>
        static void Big(Vector2 at, string text, int size, Color c, float a, float jump = 1f)
        {
            float f = Mathf.Floor(Time.unscaledTime * 8f), dx = (f * 0.618f % 1f - 0.5f) * 6f * jump, dy = (f * 0.755f % 1f - 0.5f) * 6f * jump;
            var r = new Rect(at.x - 900f + dx, at.y - size + dy, 1800f, size * 2f);
            float o = Mathf.Max(2f, size * 0.055f);
            for (int k = 0; k < 8; k++)
            {
                float t = k * Mathf.PI / 4f;
                UI.Title(new Rect(r.x + Mathf.Cos(t) * o, r.y + Mathf.Sin(t) * o + o * 0.6f, r.width, r.height), text, size, UI.Alpha(Ink, a));
            }
            UI.Title(r, text, size, UI.Alpha(c, a));
        }

        /// <summary>A line on a strip of card, as long as it is.</summary>
        static void Say(Vector2 at, string text, int size, float a, Color? card = null)
        {
            float wide = UI.Measure(text, size, true) + size * 1.4f;
            var r = new Rect(at.x - wide / 2f, at.y - size * 0.85f, wide, size * 1.7f);
            Card(r, card ?? Cream, a, 3f);
            UI.Text(r, text, size, UI.Alpha(card.HasValue ? Color.white : Ink, a), TextAnchor.MiddleCenter, true, 0);
        }

        // ---------------------------------------------------------------- all of it

        public void Draw(Voyage v, LoopsView view, bool open)
        {
            float w = UI.W;
            if (view.Tour.enabled) { End(v, w); return; }
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * w, 0f, part.Value.width * w, UI.H);
                GUI.BeginGroup(r); // so that nothing of one player's reaches into the other's half
                if (open) Own(v, view, p, r.width, r.x);
                GUI.EndGroup();
                if (part.Value.x > 0f) UI.Fill(new Rect(r.x - 4f, 0f, 8f, UI.H), Ink);
            }
        }

        void Own(Voyage v, LoopsView view, int p, float w, float left)
        {
            float top = w < 1400f ? 152f : 28f; // clear of the score and the clock
            float hurt = Mathf.Clamp01(1f - view.SinceHit[p] / 0.5f);
            if (hurt > 0f) UI.Vignette(new Rect(0f, 0f, w, UI.H), new Color(0.95f, 0.25f, 0.1f, 0.35f * hurt));
            bool back = view.Back > 0.02f || v.Phase == Phase.Rewind;

            // Which loop
            var card = new Rect(28f, top, 214f, 74f);
            Card(card, Cream);
            UI.Text(new Rect(card.x + 16f, card.y, 80f, card.height), "LOOP", 26, Ink, TextAnchor.MiddleLeft, true, 0);
            UI.Title(new Rect(card.x + 92f, card.y, 62f, card.height), v.Loop.ToString(), 54, LoopsLook.Whose(p));
            UI.Text(new Rect(card.x + 148f, card.y + 8f, 52f, card.height - 8f), "of " + Rules.Loops, 22, UI.Alpha(Ink, 0.65f), TextAnchor.MiddleRight, true, 0);

            Leader(new Vector2(w - 84f, top + 54f), left, v, view, back);
            if (!back && !v.Over) { Names(v, view, p, w, left); Prompt(v, view, p, w, left); Next(v, view, p, w, left); }
            Map(v, view, p, w);

            if (back)
            {
                float k = Mathf.Clamp01(v.Since * 6f);
                Big(new Vector2(w / 2f, UI.H * 0.42f), "AGAIN", Mathf.RoundToInt(Mathf.Min(w * 0.16f, 190f) * (1.25f - 0.25f * k)), Cream, k, 2f);
                if (v.Phase == Phase.Rewind) Say(new Vector2(w / 2f, UI.H * 0.42f + 150f), Kept(p), w < 1100f ? 26 : 34, k, LoopsLook.Whose(p));
            }
            else if (v.Loop > 1 && view.Woke < 1.5f && !v.Over)
            {
                float a = Mathf.Clamp01((1.5f - view.Woke) * 4f), k = Mathf.Clamp01(view.Woke * 7f);
                Big(new Vector2(w / 2f, UI.H * 0.33f), v.Loop == Rules.Loops ? "LAST LOOP" : "LOOP " + v.Loop, Mathf.RoundToInt(Mathf.Min(w * 0.10f, 120f) * (1.35f - 0.35f * k)), v.Loop == Rules.Loops ? Gold : Cream, a);
            }
            if (back || v.Over) return;

            // What happened to those they were
            float y = 300f;
            if (view.SinceErased[p] < 2.4f) Say(new Vector2(w / 2f, y), "You from loop " + view.Erased[p] + " got rubbed out!", 28, Mathf.Clamp01((2.4f - view.SinceErased[p]) * 4f), Bad);
            else if (view.SinceStuck[p] < 2.4f) Say(new Vector2(w / 2f, y), view.Stuck[p] < 0 ? "You from loop " + -view.Stuck[p] + " missed the bridge" : "You from loop " + view.Stuck[p] + " found a door shut", 28, Mathf.Clamp01((2.4f - view.SinceStuck[p]) * 4f));
            else if (view.SinceRubbed[p] < 1.4f) Say(new Vector2(w / 2f, y), "Gone, until the next loop", 28, Mathf.Clamp01((1.4f - view.SinceRubbed[p]) * 4f));
            else if (v.Hurried) Say(new Vector2(w / 2f, y), "Both of you wait: time flies", 28, 1f);

            if (tip[p] >= 0 && tipFor[p] > 0f) Say(new Vector2(w / 2f, UI.H - 170f + 14f * (1f - tipFor[p])), tipSays[p], w < 1100f ? 24 : 28, tipFor[p]);
        }

        /// <summary>What is left of this loop, on the piece of film that runs before every film.</summary>
        static void Leader(Vector2 at, float edge, Voyage v, LoopsView view, bool back)
        {
            const float r = 52f;
            float left = Mathf.Max(0f, Rules.Loop - view.Time);
            bool late = left < 5f && !back;
            float beat = late ? 1f + 0.10f * Mathf.Clamp01(1f - left % 1f * -1f - 0.6f) : 1f;
            UI.Circle(at + new Vector2(2f, 4f), (r + 5f) * beat, UI.Alpha(Ink, 0.45f));
            UI.Circle(at, (r + 5f) * beat, Ink);
            UI.Circle(at, r * beat, late ? Color.Lerp(Bad, Gold, UI.Pulse(12f) * 0.5f) : Cream);
            UI.Fill(new Rect(at.x - r, at.y - 1.5f, 2f * r, 3f), UI.Alpha(Ink, 0.35f));
            UI.Fill(new Rect(at.x - 1.5f, at.y - r, 3f, 2f * r), UI.Alpha(Ink, 0.35f));
            // The hand goes round once in every loop
            var was = GUI.matrix;
            var pivot = new Vector2(at.x + edge, at.y); // GUI.matrix counts from the edge of the screen, not of the half it's in
            GUI.matrix = was * Matrix4x4.TRS(pivot, Quaternion.Euler(0f, 0f, (1f - left / Rules.Loop) * 360f), Vector3.one) * Matrix4x4.Translate(-pivot);
            UI.Fill(new Rect(at.x - 2.5f, at.y - r, 5f, r), Ink);
            GUI.matrix = was;
            UI.Circle(at, r * 0.62f, late ? Bad : Cream);
            UI.Title(new Rect(at.x - 60f, at.y - 40f, 118f, 80f), Mathf.CeilToInt(left).ToString(), 42, late ? Color.white : Ink);
        }

        /// <summary>The ship from above, bow to the right: red's side is the upper one.</summary>
        void Map(Voyage v, LoopsView view, int p, float w)
        {
            float wide = Mathf.Min(w - 90f, 860f), high = 54f;
            var r = new Rect((w - wide) / 2f, UI.H - 96f, wide, high);
            Card(r, new Color(0.17f, 0.155f, 0.27f));
            const float from = -1.5f, to = 63.6f;
            float X(float z) => r.x + 8f + (r.width - 16f) * Mathf.InverseLerp(from, to, z);
            float Y(float x) => r.center.y + x / Deck.HalfWide * (high * 0.5f - 6f);
            float half = high * 0.5f;
            var ship = view.Ship.Now;
            for (int s = 0; s < 2; s++)
            {
                float y = s == 0 ? r.y : r.center.y;
                // The hole, and what there is of a bridge
                UI.Fill(new Rect(X(Deck.GapFrom), y + (s == 0 ? 3f : 0f), X(Deck.GapTo) - X(Deck.GapFrom), half - 3f), new Color(0.05f, 0.045f, 0.10f));
                float o = ship.Open(Deck.Station(Kind.Plate, s));
                UI.Fill(new Rect(X(Deck.GapFrom), y + half * 0.5f - 7f, (X(Deck.GapTo) - X(Deck.GapFrom)) * o, 14f), new Color(0.80f, 0.60f, 0.25f));
                for (int wall = 0; wall < 3; wall++)
                {
                    float open = ship.Open(Deck.Station(Deck.Opens(wall), s)), x = X(Deck.WallZ(wall));
                    UI.Fill(new Rect(x - 3f, y, 6f, half), UI.Alpha(Cream, 0.32f));
                    float gate = (half - 10f) * (1f - open);
                    if (gate > 1f) UI.Fill(new Rect(x - 3f, y + 5f + (half - 10f - gate) * 0.5f, 6f, gate), Soft[s]);
                }
                for (int kind = 0; kind < 4; kind++)
                {
                    int station = Deck.Station((Kind)kind, s);
                    Vector2 at = Deck.At(station, 0);
                    bool held = v.Held[station] > 0;
                    float size = held ? 11f : 8f;
                    UI.Fill(new Rect(X(at.y) - size / 2f, Y(at.x) - size / 2f, size, size), held ? Gold : UI.Alpha(Cream, 0.45f));
                }
            }
            for (int i = 0; i <= LoopsView.Live; i++)
                for (int who = 0; who < 2; who++)
                {
                    var m = view.Shown(who, i);
                    if (!m.Here || !view.Body(who, i).Seen) continue;
                    bool live = i == LoopsView.Live;
                    var at = new Vector2(Mathf.Clamp(X(m.At.y), r.x + 8f, r.xMax - 8f), Y(m.At.x));
                    if (live) { UI.Circle(at, who == p ? 11f : 9f, who == p ? Color.white : Ink); UI.Circle(at, who == p ? 8f : 7f, LoopsLook.Whose(who)); }
                    else UI.Circle(at, 5f, UI.Alpha(Soft[who], Mathf.Max(0.35f, 0.95f - 0.12f * (v.Loop - i - 1))));
                }
        }

        /// <summary>A question mark over whoever finds a door shut, an exclamation mark over whoever finds no floor, and who that is over there.</summary>
        void Names(Voyage v, LoopsView view, int p, float w, float left)
        {
            Vector3 eye = view.Eye(p).transform.position;
            for (int who = 0; who < 2; who++)
                for (int i = 0; i < Mathf.Min(LoopsView.Live, v.Loop - 1); i++)
                {
                    var m = view.Shown(who, i);
                    var b = view.Body(who, i);
                    if (!m.Here || !b.Seen) continue;
                    Vector3 top = b.Figure.Top + Vector3.up * 0.42f;
                    float far = (top - eye).magnitude;
                    if (far > 16f || !Deck.Sees(new Vector2(top.x, top.z), v.Live[p].At) || !Spot(view.Eye(p), top, left, out var at) || at.x < 20f || at.x > w - 20f || at.y < 120f) continue;
                    if (m.Act == Act.Shrug && m.Since > 0.3f) Big(at, "?", Mathf.RoundToInt(Mathf.Clamp(420f / far, 24f, 90f)), Gold, 1f, 0.5f);
                    else if (m.Act == Act.Drop && m.Since > 0.38f) Big(at, "!", Mathf.RoundToInt(Mathf.Clamp(420f / far, 24f, 90f)), Bad, 1f, 1.5f);
                    // The first time one meets oneself, it says so
                    else if (who == p && v.Loop <= 3 && far < 9f && view.Woke > 1.2f) Say(at, "You, loop " + (i + 1), 20, 0.9f * Mathf.Clamp01((9f - far) * 0.8f), LoopsLook.Whose(p));
                }
        }

        // ---------------------------------------------------------------- what to do next

        static readonly Color Do = new Color(0.93f, 0.52f, 0.12f), Go = new Color(0.20f, 0.62f, 0.33f);
        static readonly string[] Holds = { "Hold the lever for your next self", "Stand on the plate for your next self", "Hold the shutter up for your next self", "Turn the wheel" };
        static readonly string[] Passes = { "Run through the open door", "Run over the bridge", "Run under the shutter", "Into the pod!" };
        static readonly string[] Things = { "The door", "The bridge", "The shutter", "The hatch" };

        /// <summary>What they did in this loop that will help them in the next.</summary>
        string Kept(int p)
        {
            for (int g = 2; g >= 0; g--) if (guide.Did(p, g)) return "Your past self will " + (g == 0 ? "hold the door" : g == 1 ? "keep the bridge out" : "hold the shutter up") + ". Run through!";
            return "Hold something open, and you can run through it next loop";
        }

        /// <summary>One line that always says what to do next, and a number over the place. The four things on the way are 1 to 4.</summary>
        void Next(Voyage v, LoopsView view, int p, float w, float left)
        {
            var me = v.Live[p];
            if (me.Act == Act.Down || me.Act == Act.Fall || me.Act == Act.Out) return;
            var a = guide.For(v, p);
            string says;
            Color? card = null;
            switch (a.Task)
            {
                case Task.Hold: says = Holds[a.Gate]; card = Do; break;
                case Task.Stay: says = "Stay there: " + Mathf.CeilToInt(a.Left); card = Do; break;
                case Task.Done: says = "Done! Next loop, you can run through"; card = Go; break;
                case Task.Go: says = Passes[a.Gate]; card = Go; break;
                case Task.Soon: says = Things[a.Gate] + " opens in " + Mathf.CeilToInt(a.Left); break;
                default: says = "Last loop: get as far as you can"; break;
            }
            Say(new Vector2(w / 2f, 236f), says, w < 1100f ? 28 : 34, 1f, card);

            if (a.Task == Task.Stay || a.Task == Task.Done || a.Task == Task.Far || v.Near(me) >= 0 && a.Task == Task.Hold) return;
            // Behind them it goes to the edge that is nearer
            bool ahead = Spot(view.Eye(p), new Vector3(a.At.x, a.Gate == 1 && a.Task == Task.Hold ? 1f : 2.1f, a.At.y), left, out var at);
            if (!ahead) at = new Vector2(at.x > w / 2f ? 0f : w, UI.H * 0.5f);
            at.x = Mathf.Clamp(at.x, 60f, w - 60f); at.y = Mathf.Clamp(at.y, 350f, UI.H - 240f) + Mathf.Sin(UnityEngine.Time.unscaledTime * 5f) * 6f;
            UI.Circle(at + new Vector2(2f, 4f), 31f, UI.Alpha(Ink, 0.45f));
            UI.Circle(at, 31f, Ink);
            UI.Circle(at, 26f, card ?? Cream);
            UI.Title(new Rect(at.x - 40f, at.y - 30f, 80f, 60f), (a.Gate + 1).ToString(), 36, card.HasValue ? Color.white : Ink);
        }

        /// <summary>What there is to do where they stand.</summary>
        void Prompt(Voyage v, LoopsView view, int p, float w, float left)
        {
            var me = v.Live[p];
            if (me.Act != Act.Run && me.Act != Act.Wait && me.Act != Act.Hold) return;
            int near = me.Act == Act.Hold ? me.Station : v.Near(me);
            if (near < 0) return;
            int side = Deck.SideOf(near);
            var kind = Deck.KindOf(near);
            Vector3 there = kind == Kind.Lever ? view.Ship.Handle(side) + Vector3.up * 0.35f : kind == Kind.Shutter ? new Vector3(Deck.At(near, 0).x, view.Ship.Bar(side) + 0.35f, LoopsShip.BarZ) : LoopsShip.Hub(side) + Vector3.up * 0.75f;
            if (!Spot(view.Eye(p), there, left, out var at)) return;
            at.x = Mathf.Clamp(at.x, 130f, w - 130f); at.y = Mathf.Clamp(at.y, 300f, UI.H - 240f);
            if (me.Act != Act.Hold) { Say(at, "Hold " + Use(p), 28, 1f, new Color(0.93f, 0.52f, 0.12f)); return; }
            if (kind != Kind.Wheel) return;
            Big(at, Mathf.RoundToInt(100f * (side == 0 ? view.Ship.Now.C0 : view.Ship.Now.C1)) + "%", 44, Gold, 1f, 0.4f);
        }

        // ---------------------------------------------------------------- the end

        void End(Voyage v, float w)
        {
            float t = v.Since, mid = w / 2f;
            if (v.Escaped && t < LoopsTour.Second)
            {
                float s = t - LoopsTour.First;
                if (s > 0.9f) Big(new Vector2(mid, 840f), Make.PlayerName(v.Winner).ToUpper() + " GETS AWAY", 84, Soft[v.Winner], Mathf.Clamp01((s - 0.9f) * 5f), 0.6f);
                if (s > 1.7f) Say(new Vector2(mid, 942f), "It only took " + (v.Loop == 1 ? "one loop" : v.Loop + " loops"), 32, Mathf.Clamp01((s - 1.7f) * 5f));
                return;
            }
            float into = t - (v.Escaped ? LoopsTour.Second : LoopsTour.First);
            if (v.Escaped)
            {
                int loser = 1 - v.Winner;
                if (into > 0.5f) Big(new Vector2(mid, 210f), "AGAIN", 170, Cream, Mathf.Clamp01((into - 0.5f) * 6f), 1.4f);
                // It goes on. And on
                int n = v.Loop + 1 + Mathf.FloorToInt(Mathf.Pow(Mathf.Max(0f, into - 1.4f), 3.2f) * 2.2f);
                if (into > 1.1f) Say(new Vector2(mid, 950f), Make.PlayerName(loser) + ", loop " + n, 40, Mathf.Clamp01((into - 1.1f) * 5f), LoopsLook.Whose(loser));
                return;
            }
            if (into > 0.3f) Big(new Vector2(mid, 210f), "NOBODY GETS AWAY", 104, Cream, Mathf.Clamp01((into - 0.3f) * 6f));
            if (into < 1.1f) return;
            string first = v.Winner < 0 ? "Neither got further" : Make.PlayerName(v.Winner) + " got further";
            Say(new Vector2(mid, 900f), first, 40, Mathf.Clamp01((into - 1.1f) * 5f), v.Winner < 0 ? (Color?)null : LoopsLook.Whose(v.Winner));
            Say(new Vector2(mid, 980f), Make.PlayerName(0) + ": " + Far(v.Best[0]) + "     " + Make.PlayerName(1) + ": " + Far(v.Best[1]), 26, Mathf.Clamp01((into - 1.5f) * 5f));
        }

        static string Far(float best) => best > Deck.WheelZ - 0.01f ? "at the wheel, " + Mathf.RoundToInt(Mathf.Clamp01((best - Deck.WheelZ) / 10f) * 100f) + "%" : Mathf.RoundToInt(best) + " of " + Mathf.RoundToInt(Deck.EndZ) + " m";
    }
}
