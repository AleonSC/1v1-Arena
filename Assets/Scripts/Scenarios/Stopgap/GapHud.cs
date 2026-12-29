using Gap.Sim;
using UnityEngine;

namespace Gap
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class GapHud
    {
        /// <summary>Where on a player's part of the screen a spot is: see GapView.Seen.</summary>
        public delegate bool Finder(int player, Vector3 at, out Vector2 where);

        static readonly Color Gold = new Color(1f, 0.82f, 0.3f), Red = new Color(1f, 0.36f, 0.24f), Green = new Color(0.6f, 0.95f, 0.5f), Ink = new Color(0.10f, 0.06f, 0.04f, 0.74f), Pale = new Color(1f, 1f, 1f, 0.6f), Rock = new Color(0.86f, 0.52f, 0.32f);

        sealed class Own { public string News = ""; public Color NewsColor; public float NewsLeft, Hurt; }

        readonly Finder find;
        readonly Own[] own = { new Own(), new Own() };
        float lastTime;

        public GapHud(Finder find) => this.find = find;

        void News(int who, string what, Color c, float seconds = 1.8f) { own[who].News = what; own[who].NewsColor = c; own[who].NewsLeft = seconds; }

        static string Name(int kind) => kind >= 0 && kind < Junk.Kinds ? Junk.Of(kind).Name : "";
        static string A(string name) => (name.IndexOfAny("AEIOU".ToCharArray()) == 0 ? "AN " : "A ") + name;

        public void React(GapState s, Moment m)
        {
            int who = Mathf.Clamp(m.Who, 0, 1), other = 1 - who;
            switch (m.Kind)
            {
                case Happening.Struck: own[who].Hurt = 1f; break;
                case Happening.Falling: News(who, "MIND THE GAP", Red, 2.4f); News(other, "THEY FELL IN", Green); break;
                case Happening.Back: News(who, "WHAT YOU BUILT IS STILL THERE", Color.white, 2.4f); break;
                case Happening.Creaked: if (m.Way.x > 0.6f) News(who, m.Way.x > 0.8f ? "IT'S ABOUT TO GO" : "IT WON'T HOLD MUCH LONGER", Red, 1.4f); break;
                case Happening.Snapped: for (int i = 0; i < 2; i++) if ((s.Men[i].At - m.At).magnitude < 3f) News(i, "IT SNAPPED", Red); break;
                case Happening.Ripped: if (m.Who >= 0) News(who, "THE TAPE IS OFF  ·  now you can take it", Color.white); else for (int i = 0; i < 2; i++) if ((s.Men[i].At - m.At).magnitude < 5f) News(i, "THE TAPE RIPPED", Red); break;
                case Happening.Taped: News(who, m.What == 0 ? "TAPED  ·  that was the last of it" : "TAPED  ·  enough for " + m.What + " more", Green, 1.6f); break;
                case Happening.NoTape: News(who, "NO TAPE LEFT  ·  the plane brings more", UI.Muted); break;
                case Happening.NothingToTape: News(who, m.What == 0 ? "PICK IT UP, THEN TAPE SOMETHING TO IT" : m.What == 1 ? "LOOK AT SOMETHING CLOSE BY TO TAPE IT ON" : "IT DOESN'T GET ANY LONGER", UI.Muted, 2f); break;
                case Happening.Whiffed: if (m.What == 1) News(who, "YOU'RE STANDING ON IT", UI.Muted, 1.3f); break;
                case Happening.Dropped: News(who, "DELIVERY!  ·  " + A(Name(m.What)) + ", and more tape", Gold, 2.6f); break;
                case Happening.Reached:
                    if (m.What < 0) break;
                    bool over = m.What >= Canyon.Pillars;
                    News(who, over ? "YOU'RE ACROSS!  ·  run" : m.What == 0 ? "ON THE FIRST ROCK" : m.What == 1 ? "HALFWAY" : "ONE MORE GAP", Gold, 2.2f);
                    if (over) News(other, "THEY'RE ACROSS", Red, 3f);
                    break;
                case Happening.LastMinute: for (int i = 0; i < 2; i++) News(i, "LAST MINUTE  ·  whoever got farther wins", Gold, 4f); break;
            }
        }

        public void Draw(GapState s, Canyon canyon)
        {
            if (canyon == null) return;
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                foreach (var o in own) { o.NewsLeft -= dt; o.Hurt = Mathf.MoveTowards(o.Hurt, 0f, dt * 1.8f); }
            }
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                Draw(s, canyon, new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H), p);
            }
            if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0.02f, 0.02f, 0.03f, 1f));
        }

        void Draw(GapState s, Canyon canyon, Rect v, int p)
        {
            var me = s.Men[p];
            var o = own[p];
            if (!s.Going) { Ending(s, v, p); return; }
            if (o.Hurt > 0f) UI.Vignette(v, new Color(0.55f, 0.08f, 0.02f, 0.5f * o.Hurt));
            if (me.Fallen) UI.Vignette(v, new Color(0.05f, 0.03f, 0.02f, 0.9f));

            Marks(s, canyon, v, p);
            if (!me.Fallen) Hands(s, canyon, v, p);
            if (o.NewsLeft > 0f) UI.Text(new Rect(v.x, 232f, v.width, 46f), o.News, v.width < 1000f ? 26 : 28, UI.Alpha(o.NewsColor, Mathf.Clamp01(o.NewsLeft * 3f)), TextAnchor.MiddleCenter, true, 2);
            Way(s, canyon, v, p);
            Tape(new Rect(v.xMax - 26f - 174f, UI.H - 98f, 174f, 64f), me.Tape);
        }

        // ---------------------------------------------------------------- how far they are

        /// <summary>The canyon from the side, with both of them on it.</summary>
        void Way(GapState s, Canyon canyon, Rect v, int p)
        {
            float wide = Mathf.Min(460f, v.width - 430f), from = -5f, to = canyon.Width + 6.6f;
            var r = new Rect(v.center.x - wide / 2f, UI.H - 98f, wide, 64f);
            UI.Panel(r, Ink);
            float X(float z) => r.x + 16f + (r.width - 32f) * Mathf.InverseLerp(from, to, z);
            float ground = r.y + 42f;
            void Block(float a, float b, float deep, Color c) => UI.Fill(new Rect(X(a), ground, X(b) - X(a), deep), c);
            Block(from, 0f, 12f, Rock);
            Block(canyon.Width, to, 12f, Rock);
            foreach (var rock in canyon.Right) Block(rock.Near, rock.Far, 12f, Rock);
            float door = X(canyon.House.z);
            UI.Fill(new Rect(door - 6f, ground - 19f, 12f, 19f), Color.Lerp(Color.white, Gold, UI.Pulse(3f)));
            UI.Triangle(new Rect(door - 9f, ground - 26f, 18f, 8f), new Color(0.75f, 0.16f, 0.10f));
            for (int k = 0; k < 2; k++)
            {
                int i = k == 0 ? 1 - p : p; // your own on top
                var m = s.Men[i];
                float high = m.Fallen ? 5f : Mathf.Clamp(-m.At.y * 3f, -8f, 12f);
                var at = new Vector2(X(m.At.z), ground - 8f + high);
                UI.Circle(at, i == p ? 9.5f : 8f, new Color(0.05f, 0.03f, 0.02f, 0.9f));
                UI.Circle(at, i == p ? 7.5f : 6f, Make.PlayerColors[i]);
            }
        }

        static void Tape(Rect r, int left)
        {
            UI.Panel(r, Ink);
            UI.Text(new Rect(r.x + 12f, r.y + 5f, r.width - 24f, 22f), "TAPE", 14, left > 0 ? UI.Muted : Red, TextAnchor.MiddleLeft, true, 1);
            for (int i = 0; i < Rules.TapeMost; i++)
            {
                var at = new Vector2(r.x + 22f + i * 26f, r.y + 43f);
                UI.Circle(at, 10f, i < left ? new Color(0.78f, 0.80f, 0.82f) : new Color(1f, 1f, 1f, 0.12f));
                if (i < left) UI.Circle(at, 4.5f, new Color(0.45f, 0.30f, 0.18f));
            }
        }

        // ---------------------------------------------------------------- what the hands can do right now

        void Hands(GapState s, Canyon canyon, Rect v, int p)
        {
            GapState.Man me = s.Men[p], foe = s.Men[1 - p];
            bool first = p == 0 || Controls.SoloMachine;
            string grab = Controls.Say(first ? "[Click]" : "[Enter]"), hurl = Controls.Say(first ? "[Right click]" : "[O]"), turn = Controls.Say(first ? "[R]" : "[U]"), tape = Controls.Say(first ? "[Q]" : "[P]");
            var mid = new Vector2(v.center.x, UI.H / 2f);
            var load = s.Load(p);
            bool near = s.Is(me.Near);
            var to = foe.At + Vector3.up - me.Eye;
            bool close = foe.Free && load == null && to.magnitude < Rules.ShoveReach + 0.3f && Vector3.Dot(to.normalized, me.Look) > 0.8f;

            if (load == null)
            {
                if (near || close) { UI.Circle(mid, 15f, UI.Alpha(close ? Red : Color.white, 0.28f)); UI.Circle(mid, 3.6f, close ? Red : Color.white); }
                else UI.Circle(mid, 2.4f, Pale);
            }

            string what = "", also = "";
            var color = Color.white;
            if (load != null)
            {
                var how = me.Plan.How;
                string other = near ? Name(s.Kinds[me.Near]) : "";
                if (me.Wind > 0f) what = "Let go to throw";
                else if (how == Laid.Safe) { what = grab + "  lay the bridge"; color = Green; }
                else if (how == Laid.Short) { what = near ? "Too short  ·  " + tape + " tape the " + other + " to it" : me.Tape > 0 ? "Too short  ·  look at something to tape to it" : "Too short"; color = near ? Gold : Red; }
                else what = grab + "  put it down";
                if (me.Wind <= 0f) also = turn + " turn it   " + hurl + " throw it" + (near && how != Laid.Short ? "   " + tape + " tape the " + other + " to it" : "");
            }
            else if (close) { what = hurl + "  shove"; color = Red; }
            else if (near)
            {
                float wear = s.Wear[me.Near];
                what = grab + "  " + Name(s.Kinds[me.Near]) + (wear > 0.75f ? "  ·  nearly through" : wear > 0.2f ? "  ·  cracked" : "");
                if (me.CanTape) also = tape + " tape it down";
            }
            int size = v.width < 1000f ? 20 : 22;
            if (what != "") UI.Text(new Rect(v.x, UI.H - 176f, v.width, 34f), what, size, color, TextAnchor.MiddleCenter, true, 2);
            if (also != "") UI.Text(new Rect(v.x, UI.H - 142f, v.width, 28f), also, size - 5, Color.white, TextAnchor.MiddleCenter, true, 1);
            if (me.Wind > 0f) UI.Bar(new Rect(v.center.x - 70f, UI.H - 196f, 140f, 12f), me.Wind, Gold);
        }

        // ---------------------------------------------------------------- where things are

        void Marks(GapState s, Canyon canyon, Rect v, int p)
        {
            // Where to go, until they have had a good look at it.
            float fresh = Mathf.Clamp01((s.Clock - (Rules.Seconds - 9f)) * 0.7f);
            if (fresh > 0f && find(p, canyon.House + Vector3.up * 2f, out var q) && q.x > 0.04f && q.x < 0.96f && q.y > 0f && q.y < 1f)
            {
                var at = new Vector2(v.x + q.x * v.width, q.y * UI.H - 34f);
                UI.Text(new Rect(at.x - 160f, at.y - 26f, 320f, 28f), "OUTHOUSE", 20, UI.Alpha(Gold, fresh), TextAnchor.MiddleCenter, true, 2);
                UI.Triangle(new Rect(at.x - 7f, at.y + 12f, 14f, -9f), UI.Alpha(Gold, fresh));
            }
            for (int i = 0; i < s.Chute.Length; i++)
            {
                if (!s.Is(i) || !s.Chute[i] || s.At[i].x > 0f != p > 0) continue;
                bool inside = find(p, s.At[i], out q) && q.x > 0.05f && q.x < 0.95f;
                var off = Geo.Wrap(Geo.YawOf(s.At[i] - s.Men[p].At) - s.Men[p].Yaw);
                var at = inside ? new Vector2(v.x + q.x * v.width, Mathf.Clamp(q.y * UI.H, 300f, UI.H - 260f)) : new Vector2(off < 0f ? v.x + 66f : v.xMax - 66f, UI.H * 0.45f);
                UI.Text(new Rect(at.x - 120f, at.y - 30f, 240f, 26f), inside ? Name(s.Kinds[i]) : off < 0f ? "<" : ">", inside ? 17 : 28, Gold, TextAnchor.MiddleCenter, true, 1);
                if (!inside) UI.Text(new Rect(at.x - 60f, at.y - 2f, 120f, 22f), "DELIVERY", 13, Gold, TextAnchor.MiddleCenter, true, 1);
            }
        }

        void Ending(GapState s, Rect v, int p)
        {
            bool won = s.Outcome == p + 1, draw = s.Outcome == 3, made = !draw && s.Men[s.Outcome - 1].Relieved;
            UI.Vignette(v, won ? new Color(0.10f, 0.07f, 0.02f, 0.45f) : new Color(0.05f, 0.03f, 0.02f, 0.75f));
            UI.Text(new Rect(v.x, 150f, v.width, 100f), draw ? "TOO LATE FOR BOTH" : won ? (made ? "SWEET RELIEF" : "CLOSE ENOUGH") : made ? "OCCUPIED" : "TOO LATE", v.width < 1000f ? 58 : 80, won ? Gold : draw ? Color.white : Red, TextAnchor.MiddleCenter, true, 4);
            string why = made ? (won ? "You shut the door first" : "They shut the door first") : draw ? "Time ran out, and nobody got farther" : won ? "Time ran out, and you got farther" : "Time ran out, and they got farther";
            UI.Text(new Rect(v.x, 242f, v.width, 44f), why, 30, Color.white, TextAnchor.MiddleCenter, true, 2);
        }
    }
}
