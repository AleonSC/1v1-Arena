using Cursed.Sim;
using UnityEngine;

namespace Cursed
{
    /// <summary>
    /// What each of the two sees over their own view: what a camcorder writes in the corners, and a film's subtitles. Drawn
    /// from the state alone, so it's the same on both machines.
    /// </summary>
    public sealed class CurseHud
    {
        static readonly Color Pale = new Color(0.945f, 0.925f, 0.95f), Blue = new Color(0.56f, 0.75f, 1f), Red = new Color(1f, 0.36f, 0.32f), Dark = new Color(0.05f, 0.03f, 0.07f, 0.8f);

        /// <summary>How close it is when the red arc shows, in metres.</summary>
        const float ArcFrom = 14f;

        readonly CurseView view;
        readonly string[] said = { "", "" }, then = { "", "" };
        readonly float[] left = new float[2], flash = new float[2];
        float lastTime, missed;

        public CurseHud(CurseView view) => this.view = view;

        public void React(CurseState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                case Happening.Passed:
                    flash[n] = 1f; flash[1 - n] = 0.3f;
                    Tell(n, "It walks towards you now.", "Only you can see it.", 2.6f);
                    Tell(1 - n, "It walks towards them now.", "Run.", 2.2f);
                    break;
                case Happening.Missed: missed = 0.7f; break;
                case Happening.Pulse: Tell(1 - n, "Your rival sent out a pulse.", "They can see you through the walls.", 2.2f); break;
                case Happening.Chime when n > 5: for (int i = 0; i < 2; i++) if (left[i] <= 0f) Tell(i, n + " seconds to midnight.", s.Holder == i ? "Pass it on." : "Keep away from them.", 2.4f); break;
            }
        }

        void Tell(int who, string what, string more, float seconds) { said[who] = what; then[who] = more; left[who] = seconds; }

        public void Draw(CurseState s)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                missed -= dt;
                for (int i = 0; i < 2; i++) { left[i] -= dt; flash[i] = Mathf.MoveTowards(flash[i], 0f, dt * 1.5f); }
            }
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                if (s.Outcome != 0) Ending(s, v, p);
                else Draw(s, v, p);
            }
            Grain();
        }

        void Draw(CurseState s, Rect v, int p)
        {
            bool cursed = s.Holder == p;
            CurseState.Body me = s.Bodies[p], rival = s.Bodies[1 - p];
            var mid = new Vector2(v.center.x, UI.H / 2f);
            var ink = cursed ? Blue : Pale;

            float dread = view.People[p].Dread;
            if (dread > 0f) UI.Vignette(v, new Color(0.04f, 0.01f, 0.05f, dread * (0.3f + 0.5f * Mathf.Pow(UI.Pulse(5f + 6f * dread), 3f))));
            if (flash[p] > 0f) UI.Fill(v, UI.Alpha(cursed ? Blue : Color.white, flash[p] * flash[p] * 0.55f));
            UI.Circle(mid, 4f, new Color(0f, 0f, 0f, 0.35f));
            UI.Circle(mid, 2.6f, UI.Alpha(ink, 0.7f));
            // Which side it's on, when it's getting close and not in plain sight.
            float way = Mathf.DeltaAngle(me.Yaw, CurseSim.Bearing(s.It - me.At));
            if (cursed && s.Gap < ArcFrom && s.Pause <= 0f && s.Frozen <= 0f && (Mathf.Abs(way) > 30f || !House.Sees(me.At, s.It, s.Shut))) UI.HurtArc(mid, way, Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(ArcFrom, 3f, s.Gap)));

            // The top left corner: who they are, and the way to the other one and to it.
            const float edge = 50f, wide = 560f;
            var side = TextAnchor.MiddleLeft;
            float x = v.x + edge;
            Write(new Rect(x, 28f, wide, 76f), cursed ? "CURSED" : "SAFE", 75, ink, side);
            // The safe one only knows after a pulse.
            if (cursed || s.Shows(p, rival.At) > 0f) Find("RIVAL", rival.At, 102f, Blue);
            if (cursed || s.Shows(p, s.It) > 0f) Find("IT", s.It, 154f, Red);

            void Find(string who, Vector2 there, float top, Color c)
            {
                Write(new Rect(x + 48f, top, wide - 48f, 50f), who + " " + Mathf.RoundToInt((there - me.At).magnitude) + " M", 47, c, side);
                Arrow(new Vector2(x + 18f, top + 27f), Mathf.DeltaAngle(me.Yaw, CurseSim.Bearing(there - me.At)), c);
            }

            // What the clock says: at the top right.
            int c = Mathf.Max(0, Mathf.CeilToInt(s.Clock));
            bool low = c <= 10;
            var at = TextAnchor.MiddleRight;
            float cx = v.xMax - edge - wide, cy = 28f;
            Write(new Rect(cx, cy, wide, 66f), c == 0 ? "AM 12:00:00" : $"PM 11:{59 - (c - 1) / 60:00}:{(60 - c % 60) % 60:00}", 65, low ? Red : Pale, at);
            Write(new Rect(cx, cy + 74f, wide, 50f), c == 0 ? "NOV 1 1995" : "OCT 31 1995", 47, Pale, at);
            if (low) Write(new Rect(v.x, 320f, v.width, 170f), c.ToString(), 168, UI.Alpha(Red, 0.3f + 0.5f * (s.Clock % 1f)), TextAnchor.MiddleCenter);

            // The bottom corner: what they can do.
            float y = UI.H - 94f;
            if (cursed)
            {
                float ready = 1f - Mathf.Max(me.LungeWait / Rules.LungeWait, me.Miss / Rules.MissTime);
                bool safe = rival.Safe > 0f, can = ready >= 0.999f && !safe;
                Write(new Rect(x, y, wide, 50f), safe ? "THEY'RE SAFE FOR " + Mathf.CeilToInt(rival.Safe) : Key("CLICK", "RT", can) + "LUNGE", 47, UI.Alpha(Pale, can || safe ? 1f : 0.45f), side);
                if (!can) Gauge(new Rect(x, y + 50f, 240f, 8f), safe ? rival.Safe / Rules.SafeTime : ready, Pale);
            }
            else if (me.Safe > 0f)
            {
                Write(new Rect(x, y, wide, 50f), "CAN'T BE CURSED FOR " + Mathf.CeilToInt(me.Safe), 47, Pale, side);
                Gauge(new Rect(x, y + 50f, 240f, 8f), me.Safe / Rules.SafeTime, Pale);
            }

            // The other corner: what they can do only now and then.
            Ability(y - 76f, "Q", "Y", "PULSE", me.Pulse, Rules.PulseTime, me.PulseWait, Rules.PulseWait, true);
            if (cursed) Ability(y, "E", "LT", s.Frozen > 0f || me.TrickWait > 0f || s.Gap < Rules.FreezeReach ? "FREEZE IT" : "FREEZE IT (TOO FAR)", s.Frozen, Rules.FreezeTime, me.TrickWait, Rules.FreezeWait, s.Gap < Rules.FreezeReach && s.Pause <= 0f);
            else Ability(y, "E", "LT", "SPRINT", me.Sprint, Rules.SprintTime, me.TrickWait, Rules.SprintWait, true);

            void Ability(float top, string key, string pad, string what, float going, float lasts, float wait, float waits, bool can)
            {
                bool ready = wait <= 0f && can;
                Write(new Rect(cx, top, wide, 50f), Key(key, pad, ready) + what, 47, UI.Alpha(going > 0f ? Blue : Pale, ready || going > 0f ? 1f : 0.45f), at);
                if (going > 0f) Gauge(new Rect(v.xMax - edge - 240f, top + 50f, 240f, 8f), going / lasts, Blue);
                else if (wait > 0f) Gauge(new Rect(v.xMax - edge - 240f, top + 50f, 240f, 8f), 1f - wait / waits, Pale);
            }

            // The middle: doors, and an arm that caught nothing.
            if (cursed && missed > 0f) Write(new Rect(v.x, mid.y - 100f, v.width, 56f), "MISSED", 56, UI.Alpha(Red, Mathf.Clamp01(missed * 3f)), TextAnchor.MiddleCenter);
            if (me.Push > 0f && me.Door >= 0)
            {
                Write(new Rect(v.x, mid.y + 130f, v.width, 50f), "BREAKING THROUGH", 47, Pale, TextAnchor.MiddleCenter);
                Gauge(new Rect(mid.x - 150f, mid.y + 184f, 300f, 14f), me.Push, Pale);
            }
            else if (me.Slam >= 0) Write(new Rect(v.x, mid.y + 92f, v.width, 50f), Key("SPACE", "A", true) + "SLAM THE DOOR", 47, Pale, TextAnchor.MiddleCenter);

            if (left[p] <= 0f && s.Time < 5f) Tell(p, cursed ? "Something is walking towards you." : "It walks towards them.", cursed ? "Only you can see it." : "Don't let them touch you.", 5f - s.Time);
            if (left[p] > 0f) Subtitles(v, said[p], then[p], Mathf.Clamp01(left[p] * 3f), 0f);
        }

        void Ending(CurseState s, Rect v, int p)
        {
            bool lost = s.Holder == p, caught = s.Outcome == 1;
            float t = view.Over;
            if (lost && t < 0.09f) UI.Fill(v, new Color(1f, 1f, 1f, 0.35f));
            if (!lost && t < 0.25f) UI.Fill(v, new Color(0f, 0f, 0f, 1f - t * 4f));
            float a = Mathf.InverseLerp(lost ? 1.35f : 0.5f, lost ? 1.6f : 0.75f, t);
            if (a <= 0f) return;
            if (lost) Subtitles(v, caught ? "It got you." : "Midnight.", caught ? "It never stops walking." : "The curse was still yours.", a);
            else Subtitles(v, caught ? "It caught up with them." : "They were still cursed at midnight.", "You survived.", a);
        }

        // ---------------------------------------------------------------- how it's written

        static string Key(string keys, string pad, bool can) => "<color=#" + ColorUtility.ToHtmlStringRGB(can ? UI.Accent : Pale) + ">[" + Controls.Say(keys, pad) + "]</color>  ";

        static void Write(Rect r, string text, int size, Color c, TextAnchor align)
        {
            string plain = text.Contains("<") ? System.Text.RegularExpressions.Regex.Replace(text, "<[^>]*>", "") : text;
            UI.Pixels(new Rect(r.x + 3f, r.y + 3f, r.width, r.height), plain, size, UI.Alpha(Dark, Dark.a * c.a), align);
            UI.Pixels(r, text, size, c, align);
        }

        static void Subtitles(Rect v, string first, string second, float alpha, float up = 0f)
        {
            var c = UI.Alpha(new Color(0.97f, 0.965f, 0.93f), alpha);
            UI.Text(new Rect(v.x, UI.H - 146f - up, v.width, 54f), first, 40, c, TextAnchor.MiddleCenter, false, 2);
            UI.Text(new Rect(v.x, UI.H - 92f - up, v.width, 54f), second, 40, c, TextAnchor.MiddleCenter, false, 2);
        }

        /// <summary>Ten bars, as when the sound is turned up.</summary>
        static void Gauge(Rect r, float t, Color c)
        {
            float step = (r.width + 4f) / 10f;
            for (int i = 0; i < 10; i++) UI.Fill(new Rect(r.x + i * step, r.y, step - 4f, r.height), UI.Alpha(c, i < t * 10f ? 0.95f : 0.25f));
        }

        /// <summary>Points at someone. angle: 0 is straight ahead.</summary>
        static void Arrow(Vector2 at, float angle, Color c)
        {
            var old = GUI.matrix;
            for (int i = 1; i >= 0; i--)
            {
                GUI.matrix = old;
                var mid = at + Vector2.one * (3f * i);
                GUIUtility.RotateAroundPivot(angle, mid * UI.Scale); // it wants real pixels
                UI.Triangle(new Rect(mid.x - 14f, mid.y - 18f, 28f, 34f), i > 0 ? Dark : c);
            }
            GUI.matrix = old;
        }

        static Texture2D grain;

        /// <summary>The words are on the same tape as the picture.</summary>
        static void Grain()
        {
            const int size = 128;
            if (grain == null)
            {
                var dots = new Color32[size * size];
                for (int i = 0; i < dots.Length; i++)
                {
                    float o = Carpenter.Odd(i % size + 0.37f, i / size * 0.713f) * 2f - 1f;
                    byte v = o > 0f ? (byte)255 : (byte)0;
                    dots[i] = new Color32(v, v, v, (byte)(o * o * 60f));
                }
                grain = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Curse grain", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontUnloadUnusedAsset };
                grain.SetPixels32(dots);
                grain.Apply(false, true);
            }
            float tick = Mathf.Floor(Time.unscaledTime * 24f);
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, UI.W, UI.H), grain, new Rect(Carpenter.Odd(tick % 997f), Carpenter.Odd(tick % 991f, 3f), UI.W / (size * 2.2f), UI.H / (size * 3f)));
        }
    }
}
