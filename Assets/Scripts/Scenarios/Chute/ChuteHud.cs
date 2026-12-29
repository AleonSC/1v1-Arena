using Chute.Sim;
using UnityEngine;

namespace Chute
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class ChuteHud
    {
        /// <summary>Where on a player's part of the screen a spot in the air is: see ChuteView.Seen.</summary>
        public delegate bool Finder(int player, Vector3 at, out Vector2 where);

        static readonly Color Gold = new Color(1f, 0.80f, 0.28f), Red = new Color(1f, 0.34f, 0.24f), Green = new Color(0.45f, 0.95f, 0.55f), Ink = new Color(0.04f, 0.07f, 0.13f, 0.72f);

        sealed class Own { public string News = ""; public Color NewsColor; public float NewsLeft, Hurt, Glad, Press; }

        readonly Finder find;
        readonly Own[] own = { new Own(), new Own() };
        float lastTime, buckled;

        public ChuteHud(Finder find) => this.find = find;

        void News(int who, string what, Color c, float seconds = 1.5f) { own[who].News = what; own[who].NewsColor = c; own[who].NewsLeft = seconds; }

        static readonly string[] Names = { "GOOSE!", "BOING!", "BOING!", "COW!", "PIANO!", "SOFA!", "BATHTUB!" };

        public void React(ChuteState s, Moment m)
        {
            int who = Mathf.Clamp(m.Who, 0, 1), other = 1 - who;
            switch (m.Kind)
            {
                case Happening.Caught: News(who, "YOU HAVE IT!  Keep away", Gold, 2f); News(other, "THEY HAVE IT!  Go and get it", Red, 2f); own[who].Glad = 1f; break;
                case Happening.Lost: News(who, "YOU DROPPED IT!", Red); News(other, "THEY DROPPED IT!", Gold); own[who].Hurt = 1f; break;
                case Happening.Buckled: buckled = 1f; if (m.What == Rules.Buckles - 1) { News(who, "ONE MORE BUCKLE", Green, 2f); News(other, "ONE MORE AND THEY'RE SAFE", Red, 2.4f); } break;
                case Happening.Unbuckled: News(who, "A BUCKLE CAME UNDONE", Red); News(other, "THEY LOST A BUCKLE", Gold); break;
                case Happening.Whiffed: News(who, "ROLLED AWAY!", Red, 1.1f); News(other, "NICE ROLL", Green, 1.1f); break;
                case Happening.Shoved: News(who, "SHOVED!", Red, 1f); own[who].Hurt = 0.7f; break;
                case Happening.Ripped: News(who, "RIPPED IT OFF!", Gold, 1.8f); News(other, "THEY TOOK IT!", Red, 1.8f); own[who].Glad = 1f; own[other].Hurt = 1f; break;
                case Happening.KickedOff: News(who, "HELD ON!", Green); News(other, "KICKED OFF!", Red); own[other].Hurt = 1f; break;
                case Happening.Hit: own[who].Hurt = 1f; if (own[who].NewsLeft < 1f) News(who, Names[Mathf.Clamp(m.What, 0, Names.Length - 1)], Red, 1.1f); break;
                case Happening.Bounced: News(who, "BOING!", Color.white, 0.8f); break;
                case Happening.Close: if (own[who].NewsLeft <= 0f) News(who, "CLOSE!", Color.white, 0.7f); break;
                case Happening.Tugged: own[who].Press = 1f; break;
            }
        }

        // ---------------------------------------------------------------- every frame

        public void Draw(ChuteState s)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                buckled = Mathf.MoveTowards(buckled, 0f, dt * 1.6f);
                foreach (var o in own)
                {
                    o.NewsLeft -= dt;
                    o.Hurt = Mathf.MoveTowards(o.Hurt, 0f, dt * 1.6f);
                    o.Glad = Mathf.MoveTowards(o.Glad, 0f, dt * 1.4f);
                    o.Press = Mathf.MoveTowards(o.Press, 0f, dt * 9f);
                }
            }
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                Draw(s, new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H), p);
            }
            if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0.02f, 0.03f, 0.05f, 1f));
        }

        void Draw(ChuteState s, Rect v, int p)
        {
            var o = own[p];
            if (s.Phase == Phase.Fall)
            {
                if (o.Hurt > 0f) UI.Vignette(v, new Color(0.6f, 0.06f, 0.03f, 0.55f * o.Hurt));
                if (o.Glad > 0f) UI.Vignette(v, new Color(1f, 0.75f, 0.2f, 0.45f * o.Glad));
                Marks(s, v, p);
                Height(s, new Rect(v.x + 30f, 250f, 26f, 600f), p);
                Straps(s, v, p);
                if (s.Grabber >= 0) Tug(s, v, p); else Moves(s, new Rect(v.xMax - 26f - 214f, UI.H - 92f, 214f, 50f), p);
                if (o.NewsLeft > 0f) UI.Text(new Rect(v.x, 262f, v.width, 52f), o.News, v.width < 1000f ? 32 : 40, UI.Alpha(o.NewsColor, Mathf.Clamp01(o.NewsLeft * 4f)), TextAnchor.MiddleCenter, true, 2);
            }
            // From the sky to the field in the blink of an eye.
            float cut = s.Phase == Phase.Open ? Mathf.Clamp01((s.PhaseTime - Rules.OpenTime + ChuteView.Cut) / ChuteView.Cut) : s.Phase == Phase.Land ? 1f - Mathf.Clamp01(s.PhaseTime / ChuteView.Cut) : 0f;
            if (cut > 0f) UI.Fill(v, new Color(1f, 0.98f, 0.92f, cut));
            if (s.Phase == Phase.Open && s.PhaseTime > 0.35f)
            {
                bool won = s.Winner == p;
                UI.Text(new Rect(v.x, 190f, v.width, 80f), won ? "SAFE!" : "UH-OH", v.width < 1000f ? 64 : 80, UI.Alpha(won ? Gold : Red, Mathf.Clamp01((s.PhaseTime - 0.35f) * 6f)), TextAnchor.MiddleCenter, true, 3);
            }
        }

        // ---------------------------------------------------------------- where the others are

        void Marks(ChuteState s, Rect v, int p)
        {
            Vector3 me = s.Divers[p].At;
            if (s.Holder != p && s.Grabber < 0) Mark(v, p, s.Pack, me, s.Holder < 0 ? "PARACHUTE" : "GET IT", Gold, true);
            if (s.Grabber < 0 && s.Holder != 1 - p) Mark(v, p, s.Divers[1 - p].At, me, "", Make.PlayerColors[1 - p], s.Holder == p);
        }

        /// <summary>Over something in view; or on the edge of it, with an arrow to where it is.</summary>
        void Mark(Rect v, int p, Vector3 at, Vector3 me, string name, Color c, bool always)
        {
            float far = (at - me).magnitude, up = at.y - me.y;
            if (far < 3f) return;
            bool front = find(p, at + Vector3.up * 0.9f, out var q);
            var spot = new Vector2(v.x + q.x * v.width, q.y * UI.H);
            var box = new Rect(v.x + 100f, 330f, v.width - 200f, UI.H - 330f - 190f);
            bool inside = front && spot.x > v.x + 40f && spot.x < v.xMax - 40f && spot.y > 224f && spot.y < UI.H - 60f;
            string where = Mathf.RoundToInt(far) + " m";
            if (inside)
            {
                float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 7f);
                UI.Fang(new Rect(spot.x - 13f * pulse, spot.y - 30f, 26f * pulse, 22f * pulse), c);
                UI.Text(new Rect(spot.x - 120f, spot.y - 60f, 240f, 28f), name.Length > 0 && far > 9f ? name + "  " + where : where, 20, c, TextAnchor.MiddleCenter, true, 1);
                return;
            }
            if (!always) return;
            // Which way to turn, and whether it's above or below.
            Vector2 mid = box.center, way = spot - mid;
            if (!front) way = -way;
            if (way.sqrMagnitude < 1f) way = Vector2.down;
            way.Normalize();
            float reach = Mathf.Min(box.width * 0.5f / Mathf.Max(0.001f, Mathf.Abs(way.x)), box.height * 0.5f / Mathf.Max(0.001f, Mathf.Abs(way.y)));
            var on = mid + way * reach;
            UI.Glow(on, 74f, UI.Alpha(c, 0.35f));
            UI.Circle(on, 33f, Ink);
            UI.Circle(on, 28f, UI.Alpha(c, 0.92f));
            var was = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(way.x, -way.y) * Mathf.Rad2Deg, on * UI.Scale);
            UI.Triangle(new Rect(on.x - 12f, on.y - 22f, 24f, 35f), new Color(0.05f, 0.05f, 0.08f));
            GUI.matrix = was;
            UI.Text(new Rect(on.x - 90f, on.y + 33f, 180f, 26f), (up > 4f ? where + " up" : up < -4f ? where + " down" : where), 19, c, TextAnchor.MiddleCenter, true, 1);
        }

        // ---------------------------------------------------------------- how high they still are

        void Height(ChuteState s, Rect r, int p)
        {
            float At(float y) => r.yMax - Mathf.Clamp01(y / Rules.Top) * r.height;
            float mine = s.Divers[p].At.y, line = At(Rules.Line);
            bool late = mine < 1100f;
            UI.Panel(new Rect(r.x - 6f, r.y - 6f, r.width + 12f, r.height + 12f), Ink);
            UI.Fill(new Rect(r.x + 9f, r.y, 8f, r.height), new Color(1f, 1f, 1f, 0.18f));
            UI.Fill(new Rect(r.x + 9f, At(mine), 8f, r.yMax - At(mine)), new Color(0.65f, 0.85f, 1f, 0.55f));
            UI.Fill(new Rect(r.x + 1f, line, r.width - 2f, r.yMax - line), UI.Alpha(Red, late ? 0.45f + 0.3f * UI.Pulse(7f) : 0.35f));
            UI.Fill(new Rect(r.x - 6f, line - 2f, r.width + 12f, 4f), Red);
            UI.Text(new Rect(r.xMax + 10f, line - 14f, 130f, 28f), "OPENS HERE", 15, UI.Alpha(Red, late ? 1f : 0.75f), TextAnchor.MiddleLeft, true, 1);
            for (int i = 1; i >= 0; i--)
            {
                int who = i == 0 ? p : 1 - p;
                UI.Circle(new Vector2(r.x + 13f, At(s.Divers[who].At.y)), who == p ? 12f : 9f, Make.PlayerColors[who]);
            }
            if (s.Holder < 0) UI.Circle(new Vector2(r.x + 13f, At(s.Pack.y)), 6f, Gold);
            UI.Text(new Rect(r.xMax + 10f, At(mine) - 18f, 140f, 36f), Mathf.Max(0, Mathf.RoundToInt(mine / 10f) * 10) + " m", 24, late ? Color.Lerp(Color.white, Red, UI.Pulse(7f)) : Color.white, TextAnchor.MiddleLeft, true, 1);
        }

        // ---------------------------------------------------------------- who has it, and how far they are

        void Straps(ChuteState s, Rect v, int p)
        {
            var r = new Rect(v.center.x - 158f, 148f, 316f, 78f); // below the round's clock
            bool mine = s.Holder == p, loose = s.Holder < 0;
            var c = loose ? Gold : Make.PlayerColors[s.Holder];
            UI.Panel(r, Color.Lerp(Ink, UI.Alpha(c, 0.8f), loose ? 0.12f : 0.30f + 0.4f * buckled));
            UI.Text(new Rect(r.x, r.y + 5f, r.width, 30f), loose ? "NOBODY HAS THE PARACHUTE" : mine ? "YOU HAVE THE PARACHUTE" : "THEY HAVE THE PARACHUTE", 19, loose ? Gold : Color.Lerp(c, Color.white, 0.45f), TextAnchor.MiddleCenter, true, 1);
            const float gap = 8f;
            float wide = (r.width - 28f - gap * (Rules.Buckles - 1)) / Rules.Buckles;
            for (int i = 0; i < Rules.Buckles; i++)
            {
                var b = new Rect(r.x + 14f + i * (wide + gap), r.y + 42f, wide, 24f);
                bool done = !loose && i < s.Buckles;
                UI.Fill(b, new Color(0f, 0f, 0f, 0.5f));
                if (done) UI.Fill(new Rect(b.x + 2f, b.y + 2f, b.width - 4f, b.height - 4f), Color.Lerp(Green, Color.white, i == s.Buckles - 1 ? buckled : 0f));
                else if (!loose && i == s.Buckles) UI.Fill(new Rect(b.x + 2f, b.y + 2f, (b.width - 4f) * Mathf.Clamp01(s.Fasten), b.height - 4f), UI.Alpha(Green, 0.6f));
                UI.Fill(new Rect(b.center.x - 6f, b.y + 7f, 12f, 10f), done ? new Color(0.05f, 0.25f, 0.1f, 0.9f) : new Color(1f, 1f, 1f, 0.18f));
            }
        }

        // ---------------------------------------------------------------- hammer it

        void Tug(ChuteState s, Rect v, int p)
        {
            float wide = Mathf.Min(620f, v.width - 180f);
            var r = new Rect(v.center.x - wide / 2f, UI.H - 236f, wide, 46f);
            // Red pulls to the left and blue to the right, on either screen.
            float blue = 0.5f + 0.5f * Mathf.Clamp(s.Grabber == 0 ? -s.Tug : s.Tug, -1f, 1f), x = r.xMax - r.width * blue;
            UI.Panel(new Rect(r.x - 10f, r.y - 10f, r.width + 20f, r.height + 20f), Ink);
            UI.Fill(new Rect(r.x, r.y, x - r.x, r.height), Make.PlayerColors[0]);
            UI.Fill(new Rect(x, r.y, r.xMax - x, r.height), Make.PlayerColors[1]);
            UI.Fill(new Rect(r.center.x - 1.5f, r.y - 6f, 3f, r.height + 12f), new Color(1f, 1f, 1f, 0.6f));
            UI.Glow(new Vector2(x, r.center.y), 62f, UI.Alpha(Gold, 0.7f));
            UI.Circle(new Vector2(x, r.center.y), 27f, Gold);
            UI.Circle(new Vector2(x, r.center.y), 19f, new Color(0.35f, 0.20f, 0.03f));
            UI.Bar(new Rect(r.x, r.yMax + 16f, r.width, 9f), s.TugLeft / Rules.TugTime, Color.white);
            bool first = p == 0 || Controls.SoloMachine;
            string key = Controls.OnPad(p) ? "[RT]" : Controls.Say(first ? "[Click]" : "[Enter]");
            float hop = 7f * own[p].Press;
            bool ready = s.TugLeft <= Rules.TugTime - Rules.TugReady;
            UI.Text(new Rect(v.x, r.y - 78f + hop, v.width, 56f), ready ? "HAMMER  " + key + " !" : "GET READY TO HAMMER  " + key, ready ? 40 : 32, ready ? Color.Lerp(Color.white, Gold, own[p].Press) : UI.Muted, TextAnchor.MiddleCenter, true, 3);
        }

        void Moves(ChuteState s, Rect r, int p)
        {
            bool has = s.Holder == p;
            float wait = has ? s.Divers[p].RollWait / Rules.RollEvery : s.Divers[p].LungeWait / Rules.LungeEvery, t = 1f - Mathf.Clamp01(wait);
            bool ready = t >= 0.999f;
            UI.Panel(r, Ink);
            UI.Text(new Rect(r.x + 16f, r.y + 10f, 90f, 30f), has ? "ROLL" : "LUNGE", 20, ready ? Color.white : UI.Muted, TextAnchor.MiddleLeft, true, 1);
            UI.Bar(new Rect(r.x + 100f, r.y + 19f, r.width - 116f, 12f), t, ready ? (has ? Green : Gold) : Color.Lerp(Gold, Ink, 0.5f));
        }
    }
}
