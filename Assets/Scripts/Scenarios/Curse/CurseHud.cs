using Cursed.Sim;
using UnityEngine;

namespace Cursed
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class CurseHud
    {
        static readonly Color Green = new Color(0.42f, 1f, 0.52f), Red = new Color(1f, 0.22f, 0.16f), Bone = new Color(0.93f, 0.89f, 0.78f), Ink = new Color(0.03f, 0.03f, 0.035f, 0.78f);

        readonly CurseView view;
        readonly string[] news = { "", "" }, more = { "", "" };
        readonly Color[] hue = { Color.white, Color.white };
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
                    Tell(n, "YOU ARE CURSED", "It's coming for you now", Green, 2.6f);
                    Tell(1 - n, "PASSED ON", "RUN!", Bone, 2.2f);
                    break;
                case Happening.Missed: missed = 0.7f; break;
                case Happening.Chime when n > 5: for (int i = 0; i < 2; i++) if (left[i] <= 0f) Tell(i, n + " SECONDS TO MIDNIGHT", s.Holder == i ? "Get rid of the curse!" : "Keep away from them!", s.Holder == i ? Green : Bone, 2f); break;
            }
        }

        void Tell(int who, string what, string then, Color c, float seconds) { news[who] = what; more[who] = then; hue[who] = c; left[who] = seconds; }

        public void Draw(CurseState s)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                missed -= dt;
                for (int i = 0; i < 2; i++) { left[i] -= dt; flash[i] = Mathf.MoveTowards(flash[i], 0f, dt * 1.5f); }
            }
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                Draw(s, new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H), p, part.Value.x > 0f);
            }
            if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0f, 0f, 0f, 1f));
        }

        void Draw(CurseState s, Rect v, int p, bool right)
        {
            bool cursed = s.Holder == p, mouse = p == 0 || Controls.SoloMachine;
            var me = s.Bodies[p];
            var mid = new Vector2(v.center.x, UI.H / 2f);
            if (s.Outcome != 0) { Ending(s, v, cursed); return; }

            float dread = view.People[p].Dread;
            if (cursed)
            {
                float beat = Mathf.Pow(UI.Pulse(5f + 6f * dread), 3f);
                UI.Vignette(v, new Color(0.02f, 0.16f, 0.06f, 0.45f));
                UI.Vignette(v, new Color(0.35f, 0f, 0.01f, dread * (0.35f + 0.5f * beat)));
            }
            if (flash[p] > 0f) UI.Fill(v, UI.Alpha(cursed ? new Color(0.35f, 1f, 0.5f) : Color.white, flash[p] * flash[p] * 0.55f));

            UI.Circle(mid, 4f, new Color(0f, 0f, 0f, 0.35f));
            UI.Circle(mid, 2.6f, cursed ? UI.Alpha(Green, 0.9f) : new Color(1f, 1f, 1f, 0.7f));

            // Who they are, in the outer top corner, clear of the scoreboard.
            var side = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            float x = right ? v.xMax - 430f : v.x + 30f;
            UI.Text(new Rect(x, 22f, 400f, 44f), cursed ? "CURSED" : "SAFE, FOR NOW", 30, cursed ? Green : Make.PlayerColors[p], side, true, 2);
            UI.Text(new Rect(x, 62f, 400f, 34f), cursed ? "Touch your rival before midnight" : "Don't let them touch you", 22, UI.Muted, side, false, 1);

            var rival = s.Bodies[1 - p];
            if (cursed)
            {
                // Where it is, when it's close; and which way the flame leans.
                if (s.Gap < 9f && s.Pause <= 0f) UI.HurtArc(mid, Mathf.DeltaAngle(me.Yaw, CurseSim.Bearing(s.It - me.At)), Mathf.InverseLerp(9f, 3f, s.Gap));
                Compass(mid, Mathf.DeltaAngle(me.Yaw, CurseSim.Bearing(rival.At - me.At)), (rival.At - me.At).magnitude);
                if (missed > 0f) UI.Text(new Rect(v.x, mid.y - 92f, v.width, 40f), "MISSED", 28, UI.Alpha(Red, Mathf.Clamp01(missed * 3f)), TextAnchor.MiddleCenter, true, 2);
            }

            if (left[p] <= 0f && s.Time < 5f) { bool c = cursed; Tell(p, c ? "YOU ARE CURSED" : (Make.PlayerName(1 - p) + " IS CURSED").ToUpper(), c ? "Something is walking towards you. Only you can see it." : "Something is walking towards them.", c ? Green : Bone, 5f - s.Time); }
            if (left[p] > 0f)
            {
                float a = Mathf.Clamp01(left[p] * 2f);
                UI.Text(new Rect(v.x, 196f, v.width, 80f), news[p], v.width < 1000f ? 46 : 58, UI.Alpha(hue[p], a), TextAnchor.MiddleCenter, true, 3);
                UI.Text(new Rect(v.x, 268f, v.width, 40f), more[p], 26, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 2);
            }

            // Doors.
            if (me.Push > 0f && me.Door >= 0)
            {
                UI.Bar(new Rect(mid.x - 150f, mid.y + 150f, 300f, 22f), me.Push, Bone);
                UI.Text(new Rect(mid.x - 400f, mid.y + 176f, 800f, 34f), "BREAKING THROUGH", 22, Color.white, TextAnchor.MiddleCenter, true, 2);
            }
            else if (me.Slam >= 0) UI.Text(new Rect(mid.x - 400f, mid.y + 92f, 800f, 40f), UI.Colored(Controls.Say(mouse ? "SPACE" : "RIGHT SHIFT"), UI.Accent) + "  slam the door", 24, Color.white, TextAnchor.MiddleCenter, true, 2);

            // What they can do.
            var box = new Rect(mid.x - 170f, UI.H - 96f, 340f, 58f);
            if (cursed)
            {
                float ready = 1f - Mathf.Max(me.LungeWait / Rules.LungeWait, me.Miss / Rules.MissTime);
                bool safe = rival.Safe > 0f, can = ready >= 0.999f && !safe;
                UI.Panel(box, Ink);
                if (safe) UI.Fill(new Rect(box.x + 4f, box.yMax - 9f, (box.width - 8f) * rival.Safe / Rules.SafeTime, 5f), UI.Alpha(Red, 0.8f));
                else UI.Fill(new Rect(box.x + 4f, box.yMax - 9f, (box.width - 8f) * Mathf.Clamp01(ready), 5f), UI.Alpha(Green, can ? 0.9f : 0.4f));
                UI.Text(new Rect(box.x, box.y + 4f, box.width, 42f), safe ? "They're safe for " + Mathf.CeilToInt(rival.Safe) : UI.Colored(Controls.Say(mouse ? "CLICK" : "ENTER"), can ? UI.Accent : UI.Muted) + "  lunge at them", 24, can || safe ? Color.white : UI.Muted, TextAnchor.MiddleCenter, true, 2);
            }
            else if (me.Safe > 0f)
            {
                UI.Panel(box, Ink);
                UI.Fill(new Rect(box.x + 4f, box.yMax - 9f, (box.width - 8f) * me.Safe / Rules.SafeTime, 5f), UI.Alpha(Bone, 0.9f));
                UI.Text(new Rect(box.x, box.y + 4f, box.width, 42f), "Can't be cursed for " + Mathf.CeilToInt(me.Safe), 24, Color.white, TextAnchor.MiddleCenter, true, 2);
            }
            if (s.Clock < 10f) UI.Text(new Rect(v.x, 330f, v.width, 130f), Mathf.CeilToInt(s.Clock).ToString(), 110, UI.Alpha(cursed ? Red : Bone, 0.3f + 0.5f * (s.Clock % 1f)), TextAnchor.MiddleCenter, true, 3);
        }

        /// <summary>A small green arrow round the middle that points at the rival, and how far off they are.</summary>
        static void Compass(Vector2 mid, float angle, float far)
        {
            float a = angle * Mathf.Deg2Rad;
            var way = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
            var side = new Vector2(-way.y, way.x);
            var at = mid + way * 196f;
            for (int k = 0; k < 7; k++)
            {
                float t = k / 6f;
                UI.Circle(at + way * 15f * (1f - t) + side * 13f * t, 3.4f, UI.Alpha(Green, 0.85f));
                if (k > 0) UI.Circle(at + way * 15f * (1f - t) - side * 13f * t, 3.4f, UI.Alpha(Green, 0.85f));
            }
            var text = mid + way * 158f;
            UI.Text(new Rect(text.x - 60f, text.y - 16f, 120f, 32f), Mathf.RoundToInt(far) + " m", 20, UI.Alpha(Green, 0.9f), TextAnchor.MiddleCenter, true, 1);
        }

        void Ending(CurseState s, Rect v, bool lost)
        {
            float t = view.Over;
            if (lost)
            {
                // Its face, and then nothing.
                UI.Vignette(v, new Color(0.3f, 0f, 0f, 0.5f));
                if (t < 0.09f) UI.Fill(v, new Color(1f, 1f, 1f, 0.35f));
                UI.Fill(v, new Color(0f, 0f, 0f, Mathf.InverseLerp(1.15f, 1.5f, t)));
            }
            else
            {
                UI.Vignette(v, new Color(0f, 0f, 0f, 0.6f));
                if (t < 0.25f) UI.Fill(v, new Color(0f, 0f, 0f, 1f - t * 4f));
            }
            float a = Mathf.InverseLerp(lost ? 1.35f : 0.5f, lost ? 1.7f : 0.8f, t);
            if (a <= 0f) return;
            UI.Text(new Rect(v.x, 180f, v.width, 100f), lost ? (s.Outcome == 1 ? "IT GOT YOU" : "MIDNIGHT") : "YOU SURVIVED", v.width < 1000f ? 60 : 80, UI.Alpha(lost ? Red : Bone, a), TextAnchor.MiddleCenter, true, 4);
            UI.Text(new Rect(v.x, 272f, v.width, 44f), lost ? (s.Outcome == 1 ? "It never stops walking" : "The curse was still yours") : (s.Outcome == 1 ? "It caught up with them" : "They still had the curse at midnight"), 30, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 2);
        }
    }
}
