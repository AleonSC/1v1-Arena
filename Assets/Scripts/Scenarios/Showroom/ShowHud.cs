using Showroom.Sim;
using UnityEngine;

namespace Showroom
{
    /// <summary>The frame round the picture, and what is written on its brass: how far it is, how long, what is ready, and what has just happened.</summary>
    public sealed class ShowHud
    {
        public static readonly Color Line = new Color(0.847f, 0.671f, 0.333f), Ink = new Color(0.165f, 0.09f, 0.043f);
        static readonly Color ebony = new Color(0.114f, 0.071f, 0.047f), edge = new Color(0.49f, 0.353f, 0.125f), shine = new Color(0.953f, 0.847f, 0.569f), red = new Color(0.55f, 0.13f, 0.05f);
        const float Rim = 34f;

        string news = "";
        float newsLeft, ended, lit, begun, blink;
        bool newsRed;

        /// <summary>How brass looks across a plate, from one corner to the other.</summary>
        public static Color Polish(float t)
        {
            Color a = new Color(0.965f, 0.863f, 0.608f), b = new Color(0.784f, 0.588f, 0.247f), c = new Color(0.933f, 0.796f, 0.494f), d = new Color(0.659f, 0.478f, 0.184f);
            return t < 0.45f ? Color.Lerp(a, b, t / 0.45f) : t < 0.7f ? Color.Lerp(b, c, (t - 0.45f) / 0.25f) : Color.Lerp(c, d, (t - 0.7f) / 0.3f);
        }

        public void Reset() { news = ""; newsLeft = ended = lit = begun = 0f; }

        void Tell(string what, float lasts = 2.4f, bool warns = false) { news = what; newsLeft = lasts; newsRed = warns; }

        /// <param name="guard">For the eyes of the guard.</param>
        public void Happen(Match g, in Sim.Event e, bool guard)
        {
            switch (e.Kind)
            {
                case Ev.Dark: Tell(guard ? "Lights out. Find what moves" : "Lights out. Get to an exit", 3f); break;
                case Ev.Wrong:
                    int left = Rules.Mistakes - g.Wrong;
                    string what = Store.Name(g.Store.Pieces[Mathf.Clamp(e.N, 0, g.Store.Pieces.Count - 1)].Kind);
                    if (left <= 0) break;
                    if (guard) Tell($"Only {(what[0] == 'a' ? "an" : "a")} {what}. {(left == 1 ? "One more and you're fired" : left + " more and you're fired")}", 3.4f, true);
                    else Tell("Wrong one! Their light is out", 3f);
                    break;
                case Ev.Nothing: if (guard) Tell(g.Shines ? "Nothing to check there" : "Too dark to check", 1.1f); break;
                case Ev.Empty: if (guard) Tell("Batteries are empty. Find a green lamp", 4f, true); break;
                case Ev.Plug: if (guard) Tell("Charging", 1.6f); break;
                case Ev.Creak: if (guard) Tell("A door creaks!", 1.8f, true); break;
                case Ev.Hurry: if (e.N == 9 || e.N == 5) Tell(guard ? e.N + " seconds, then you win" : e.N + " seconds left!", 1.6f, !guard); break;
            }
        }

        public void Tick(Match g, bool guard, bool open, float dt)
        {
            newsLeft -= dt; blink += dt;
            if (open) begun += dt;
            ended = g.Over ? ended + dt : 0f;
            lit = Mathf.MoveTowards(lit, !guard && !g.Over && g.Lit ? 1f : 0f, dt * 7f);
        }

        // ---------------------------------------------------------------- pieces

        static void Plate(Rect r, float a = 1f)
        {
            UI.Fill(new Rect(r.x - 2f, r.y, r.width + 4f, r.height + 5f), new Color(0f, 0f, 0f, 0.45f * a));
            UI.Fill(r, UI.Alpha(edge, a));
            UI.Fill(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), UI.Alpha(shine, a));
            ShowType.Brass(new Rect(r.x + 5f, r.y + 5f, r.width - 10f, r.height - 10f), a);
        }

        /// <summary>A plate with one line on it. x: its left end, its right end or its middle, as how says.</summary>
        static Rect Says(string text, float x, float y, float high, int size, TextAnchor how, Color ink, float a = 1f)
        {
            float w = ShowType.Wide(text, size) + high * 0.9f;
            var r = new Rect(how == TextAnchor.MiddleLeft ? x : how == TextAnchor.MiddleRight ? x - w : x - w / 2f, y, w, high);
            Plate(r, a);
            ShowType.Write(r, text, size, UI.Alpha(ink, a));
            return r;
        }

        static void Frame(float w, float h)
        {
            UI.Fill(new Rect(0f, 0f, w, Rim), ebony); UI.Fill(new Rect(0f, h - Rim, w, Rim), ebony);
            UI.Fill(new Rect(0f, Rim, Rim, h - 2f * Rim), ebony); UI.Fill(new Rect(w - Rim, Rim, Rim, h - 2f * Rim), ebony);
            const float s = 9f;
            ShowType.Squares(new Rect(s, s, w - 2f * s, 10f), false); ShowType.Squares(new Rect(s, h - s - 10f, w - 2f * s, 10f), false);
            ShowType.Squares(new Rect(s, s + 10f, 10f, h - 2f * s - 20f), true); ShowType.Squares(new Rect(w - s - 10f, s + 10f, 10f, h - 2f * s - 20f), true);
            Ring(new Rect(Rim - 8f, Rim - 8f, w - 2f * Rim + 16f, h - 2f * Rim + 16f), 3f, Line); Ring(new Rect(Rim - 1f, Rim - 1f, w - 2f * Rim + 2f, h - 2f * Rim + 2f), 2f, Line);
        }

        static void Ring(Rect r, float t, Color c)
        {
            UI.Fill(new Rect(r.x, r.y, r.width, t), c); UI.Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
            UI.Fill(new Rect(r.x, r.y + t, t, r.height - 2f * t), c); UI.Fill(new Rect(r.xMax - t, r.y + t, t, r.height - 2f * t), c);
        }

        static string Clock(float left) { int s = Mathf.CeilToInt(left - 0.001f); return s / 60 + ":" + (s % 60).ToString("00"); }

        /// <summary>At the bottom right: what each move is on. The last one comes first.</summary>
        static float Moves(float x, float y, params (string Key, string Says, bool Ready)[] all)
        {
            for (int i = all.Length - 1; i >= 0; i--)
            {
                string key = all[i].Key.Replace("[", "").Replace("]", "");
                float k = Mathf.Max(38f, ShowType.Wide(key, 21) + 20f), w = k + ShowType.Wide(all[i].Says, 25) + 34f, a = all[i].Ready ? 1f : 0.45f;
                x -= w;
                var r = new Rect(x, y, w, 50f);
                UI.Fill(new Rect(r.x, r.y, r.width, r.height), UI.Alpha(Line, a)); UI.Fill(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), ebony);
                ShowType.Brass(new Rect(r.x + 8f, r.y + 8f, k, 34f), a);
                ShowType.Write(new Rect(r.x + 8f, r.y + 8f, k, 34f), key, 21, UI.Alpha(Ink, a));
                ShowType.Write(new Rect(r.x + k + 18f, r.y, w, 50f), all[i].Says, 25, UI.Alpha(shine, a), TextAnchor.MiddleLeft);
                x -= 12f;
            }
            return x;
        }

        // ---------------------------------------------------------------- both sides

        /// <param name="mine">Whoever plays here, or -1 for somebody who only watches.</param>
        /// <param name="open">It has begun.</param>
        public void Draw(Match g, ShowView view, int mine, bool open)
        {
            float w = UI.W, h = UI.H, low = h - Rim - 24f;
            bool guard = mine >= 0 && mine == g.Guards;
            Frame(w, h);
            if (g.Over) { if (ended > 0.7f) Ending(g, guard, mine < 0, w, h); return; }

            // How long
            bool late = !g.Lights && g.Left < 10f && Mathf.Repeat(g.Left, 1f) > 0.55f;
            float right = w - Rim - 26f, top = low - 50f - 14f - 62f;
            Says(g.Lights ? $"Lights out in {Mathf.CeilToInt(g.Opening)}" : Clock(g.Left) + " left", right, top, 62f, 33, TextAnchor.MiddleRight, late ? red : Ink);

            if (guard)
            {
                Moves(right, low - 50f, (Controls.Say("[Click]", "[RT]"), "Check", g.Shines), (Controls.Say("[Right click]", "[LT]"), "Light", !g.Lights && g.Battery > 0f), (Controls.Say("[Left Shift]", "[A]"), "Run (Hold)", true));
                Battery(g, Rim + 26f, low - 62f);
                // Where a check goes
                bool any = open && g.Before() != -2;
                var c = new Vector2(w / 2f, h / 2f);
                UI.Circle(c, any ? 9f : 5f, new Color(0f, 0f, 0f, 0.5f)); UI.Circle(c, any ? 7f : 3f, any ? shine : UI.Alpha(shine, 0.7f));
                if (any) ShowType.Write(new Rect(c.x - 200f, c.y + 18f, 400f, 36f), Controls.Say("Click to check", "RT to check"), 25, shine);
            }
            else
            {
                Moves(right, low - 50f, (Controls.Say("[Click]", "[RT]"), $"Cushion ({g.Cushions})", g.Cushions > 0 && g.Wait <= 0f && !g.Lights), (Controls.Say("[Left Shift]", "[A]"), "Run, loud (Hold)", !g.Lights));
                Exit(g, Rim + 26f, low - 62f);
                if (lit > 0.01f)
                {
                    bool moves = g.Up > 0.15f;
                    Says(moves ? "They can see you move!" : "In the light. Hold still", w / 2f, 128f, 66f, 36, TextAnchor.MiddleCenter, moves ? red : Ink, lit);
                }
            }

            string hint = !open ? "" : g.Lights ? guard ? "Remember where everything stands" : $"You are the bright {Store.Name(g.Store.Is)}. The guard sees you like any other" : begun < Rules.Opening + 9f && begun > Rules.Opening + 3.2f ? guard ? "Check what has moved. Three wrong checks and you're fired" : "Walk while the light is elsewhere. Push a door until it opens" : "";
            if (mine >= 0 && hint != "" && newsLeft <= 0f) Says(hint, w / 2f, h * 0.76f, 60f, 31, TextAnchor.MiddleCenter, Ink);
            if (newsLeft > 0f && news != "") Says(news, w / 2f, h * 0.76f, 64f, 34, TextAnchor.MiddleCenter, newsRed ? red : Ink, Mathf.Clamp01(newsLeft * 4f));
        }

        void Battery(Match g, float x, float y)
        {
            var r = new Rect(x, y, 300f, 62f);
            Plate(r);
            bool low = g.Battery < 0.2f && Mathf.Repeat(blink, 0.5f) < 0.25f;
            var cell = new Rect(r.x + 22f, r.y + 18f, 200f, 26f);
            UI.Fill(cell, Ink); UI.Fill(new Rect(cell.xMax, cell.y + 7f, 6f, 12f), Ink);
            UI.Fill(new Rect(cell.x + 4f, cell.y + 4f, (cell.width - 8f) * g.Battery, cell.height - 8f), low ? red : g.Plugged ? new Color(0.55f, 0.72f, 0.5f) : shine);
            ShowType.Write(new Rect(r.xMax - 72f, r.y, 60f, r.height), Mathf.CeilToInt(g.Battery * 100f) + "%", 23, Ink);
            // Wrong checks
            var b = new Rect(x, y - 62f, 300f, 50f);
            Plate(b);
            ShowType.Write(new Rect(b.x + 22f, b.y, 180f, b.height), "Wrong checks", 24, Ink, TextAnchor.MiddleLeft);
            for (int i = 0; i < Rules.Mistakes; i++)
            {
                var c = new Vector2(b.xMax - 92f + i * 33f, b.y + 25f);
                UI.Circle(c, 11f, Ink); UI.Circle(c, 8f, i < g.Wrong ? red : new Color(0.93f, 0.8f, 0.5f));
            }
        }

        /// <summary>How far it is to the nearer door, and how far the doors are open already.</summary>
        void Exit(Match g, float x, float y)
        {
            int one = (g.Store.Doors[0].At - g.At).sqrMagnitude < (g.Store.Doors[1].At - g.At).sqrMagnitude ? 0 : 1, at = g.AtDoor();
            float far = Mathf.Max(0f, (g.Store.Doors[one].At - g.At).magnitude - 0.4f);
            string says = at >= 0 ? g.Pushes ? "Pushing the door" : "Push the door" : Mathf.CeilToInt(far) + " m to the exit";
            var r = Says(says, x, y, 62f, 33, TextAnchor.MiddleLeft, Ink);
            int k = at >= 0 ? at : g.Open[0] > g.Open[1] ? 0 : 1;
            if (g.Open[k] <= 0f && at < 0) return;
            float t = g.Open[k] / Rules.Push;
            var b = new Rect(x, y - 44f, Mathf.Max(r.width, 300f), 32f);
            Plate(b);
            UI.Fill(new Rect(b.x + 10f, b.y + 10f, b.width - 20f, 12f), Ink);
            UI.Fill(new Rect(b.x + 12f, b.y + 12f, (b.width - 24f) * t, 8f), shine);
        }

        void Ending(Match g, bool guard, bool watching, float w, float h)
        {
            string big, small, name = Store.Name(g.Store.Is);
            switch (g.End)
            {
                case End.Out: big = guard || watching ? "It got away" : "You're out!"; small = $"The {name} walked out with {Clock(g.Left)} left"; break;
                case End.Fired: big = guard ? "You're fired" : "The guard is fired"; small = "Three wrong checks"; break;
                case End.Caught: big = guard ? "Caught it!" : "Caught!"; small = $"It was the {name}"; break;
                default: big = "Morning"; small = guard ? "Nothing has left the store" : $"The {name} is still here"; break;
            }
            float k = Mathf.Clamp01((ended - 0.7f) * 6f), wide = Mathf.Max(ShowType.Wide(big, 78), ShowType.Wide(small, 32)) + 120f;
            var r = new Rect(w / 2f - wide / 2f, h * 0.85f - 84f * k, wide, 168f * k);
            Plate(r);
            if (k < 1f) return;
            ShowType.Write(new Rect(r.x, r.y + 14f, r.width, 92f), big, 78, Ink);
            ShowType.Write(new Rect(r.x, r.y + 104f, r.width, 44f), small, 32, Ink);
        }
    }
}
