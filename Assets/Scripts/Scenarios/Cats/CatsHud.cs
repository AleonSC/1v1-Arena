using Cats.Sim;
using UnityEngine;

namespace Cats
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class CatsHud
    {
        static readonly Color Gold = new Color(1f, 0.8f, 0.32f), Red = new Color(1f, 0.36f, 0.28f), Green = new Color(0.55f, 1f, 0.55f), Ink = new Color(0.10f, 0.07f, 0.05f, 0.72f), Paper = new Color(1f, 0.97f, 0.90f, 0.95f), Pen = new Color(0.24f, 0.16f, 0.12f);
        static readonly string[] names = { "MOUSE", "BUTTERFLY", "SPARROW", "GOLDFISH", "RAT" };
        // What the owner says when she's given one, in the order of Kind.
        static readonly string[][] thanks =
        {
            new[] { "Oh! A mouse. How... thoughtful.", "Another mouse! You shouldn't have.", "For me? It's still warm!", "Mousey! Good kitty!" },
            new[] { "Oh, a butterfly! It was so pretty.", "How delicate of you, dear.", "That one was my favourite!" },
            new[] { "Not the little sparrow!", "Well, that's the dawn chorus.", "Feathers. Lovely. Everywhere." },
            new[] { "That's... that's Gerald.", "They were in the pond for a reason!", "Fish! Fresh fish! Thank you?" },
            new[] { "AAAH! A RAT! ...Good cat!", "Is it dead? Is it REALLY dead?", "My hero. Please take it away." },
        };
        static readonly string[] calls = { "Coming, sweetie!", "What is it, darling?", "Yes, yes, I hear you!" }, waits = { "What have you got there?", "Show me, then!", "Psst psst psst..." };

        /// <summary>Where on a player's part of the screen something is: from 0 to 1, y down. False if it's behind them.</summary>
        public delegate bool Finder(int player, Vector3 at, out Vector2 where);
        readonly Finder find;

        /// <summary>A line of news for one of the two.</summary>
        sealed class Line { public string What = ""; public Color Color; public float Left; }
        readonly Line[] news = { new Line(), new Line() };
        readonly float[] bump = new float[2];
        float lastTime;

        public CatsHud(Finder find) { this.find = find; }

        void Say(int who, string what, Color c, float time = 2.2f) { if (who < 0 || who > 1) return; var l = news[who]; l.What = what; l.Color = c; l.Left = time; }

        public void React(CatsState s, Moment m)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(m.What), 0, names.Length - 1);
            switch (m.Kind)
            {
                case Happening.Given: Say(m.Who, "+" + Rules.Worth[n] + (Rules.Worth[n] == 1 ? "  GIFT" : "  GIFTS"), Gold); if (m.Who >= 0) bump[m.Who] = 1f; break;
                case Happening.Snatched: Say(m.Who, "MINE NOW", Green); break;
                case Happening.Tackle: Say(m.Who, "TACKLED", Green, 1.4f); Say(1 - m.Who, "BOWLED OVER", Red, 1.4f); break;
                case Happening.SwatHit: Say(m.Who, "THWACK", Green, 1f); Say(1 - m.Who, "OW", Red, 1f); break;
                case Happening.Bitten: Say(m.Who, "IT BITES  ·  get it from behind", Red, 2.6f); break;
                case Happening.Rush: for (int i = 0; i < 2; i++) Say(i, "ALL THE MICE ARE OUT", Gold, 4f); break;
                case Happening.Overtime: for (int i = 0; i < 2; i++) Say(i, "EVEN  ·  the next gift wins", Gold, 5f); break;
            }
        }

        public void Draw(CatsState s, Vector3 above, CatsCat[] cats, float over)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                for (int i = 0; i < 2; i++) { news[i].Left -= dt; bump[i] = Mathf.MoveTowards(bump[i], 0f, dt * 2.5f); }
            }
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                bool right = part.Value.x > 0f, mouse = p == 0 || Controls.SoloMachine;
                if (s.Over) { Speech(s, v, p, above); Ending(s, v, p); }
                else
                {
                    Prey_(s, v, p);
                    Speech(s, v, p, above);
                    Deliver(s, v, p, above);
                    Hints(s, v, p, mouse);
                    Tools(s, v, p, right, mouse);
                    var line = news[p];
                    if (line.Left > 0f) UI.Text(new Rect(v.x, 196f, v.width, 50f), line.What, v.width < 1000f ? 30 : 36, UI.Alpha(line.Color, Mathf.Clamp01(line.Left * 2.5f)), TextAnchor.MiddleCenter, true, 3);
                }
                Score(s, v, p, right);
            }
            if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0.05f, 0.03f, 0.02f, 1f));
        }

        /// <summary>In the outer top corner: both cats' gifts, the player's own first.</summary>
        void Score(CatsState s, Rect v, int p, bool right)
        {
            const float wide = 362f;
            float x = right ? v.xMax - wide - 26f : v.x + 26f;
            Row(s, new Rect(x, 22f, wide, 78f), p, true);
            Row(s, new Rect(x, 106f, wide, 44f), 1 - p, false);
        }

        void Row(CatsState s, Rect r, int who, bool own)
        {
            var c = s.Cats[who];
            var team = Make.PlayerColors[who];
            UI.Panel(r, Ink);
            UI.Fill(new Rect(r.x, r.y + 6f, 6f, r.height - 12f), team);
            float mid = r.center.y, k = bump[who];
            Parcel(new Vector2(r.x + (own ? 46f : 36f), mid), (own ? 25f : 14f) * (1f + 0.35f * k), team);
            UI.Text(new Rect(r.x + (own ? 82f : 60f), r.y, 90f, r.height), c.Gifts.ToString(), Mathf.RoundToInt((own ? 48 : 26) * (1f + 0.25f * k)), Color.Lerp(Color.white, Gold, k), TextAnchor.MiddleLeft, true, 2);
            if (!own) { UI.Text(new Rect(r.x + 120f, r.y, r.width - 134f, r.height), Make.PlayerName(who), 18, UI.Muted, TextAnchor.MiddleRight, true, 1); return; }
            // What they were: a little picture of each kind, and how many.
            float x = r.xMax - 20f;
            for (int i = names.Length - 1; i >= 0; i--)
            {
                if (c.Given[i] == 0) continue;
                x -= 38f;
                Icon((Kind)i, new Vector2(x + 15f, mid - 9f), 10.5f, new Color(1f, 0.95f, 0.86f, 0.95f));
                UI.Text(new Rect(x - 6f, mid + 6f, 40f, 24f), c.Given[i].ToString(), 17, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            }
        }

        static void Parcel(Vector2 mid, float size, Color ribbon)
        {
            var box = new Rect(mid.x - size * 0.72f, mid.y - size * 0.42f, size * 1.44f, size * 1.15f);
            UI.Fill(box, new Color(0.97f, 0.91f, 0.78f));
            UI.Fill(new Rect(mid.x - size * 0.15f, box.y, size * 0.30f, box.height), ribbon);
            UI.Fill(new Rect(box.x, box.y + box.height * 0.36f, box.width, size * 0.24f), ribbon);
            UI.Circle(new Vector2(mid.x - size * 0.28f, box.y - size * 0.14f), size * 0.26f, ribbon); UI.Circle(new Vector2(mid.x + size * 0.28f, box.y - size * 0.14f), size * 0.26f, ribbon);
            UI.Circle(new Vector2(mid.x, box.y - size * 0.05f), size * 0.15f, Color.Lerp(ribbon, Color.white, 0.4f));
        }

        /// <summary>Drawn from a few dots, so that nothing has to be loaded for it.</summary>
        static void Icon(Kind kind, Vector2 m, float r, Color c)
        {
            switch (kind)
            {
                case Kind.Mouse: case Kind.Rat:
                    float k = kind == Kind.Rat ? 1.2f : 0.9f;
                    UI.Circle(new Rect(m.x - r * k, m.y - r * 0.45f * k, r * 1.5f * k, r * 1.1f * k), c); UI.Circle(new Vector2(m.x + r * 0.55f * k, m.y + r * 0.12f), r * 0.40f * k, c); UI.Circle(new Vector2(m.x + r * 0.30f * k, m.y - r * 0.45f * k), r * 0.30f * k, c);
                    UI.Fill(new Rect(m.x - r * 1.7f * k, m.y + r * 0.35f * k, r * 0.9f * k, r * 0.14f), c);
                    break;
                case Kind.Butterfly:
                    UI.Circle(new Vector2(m.x - r * 0.52f, m.y - r * 0.32f), r * 0.56f, c); UI.Circle(new Vector2(m.x + r * 0.52f, m.y - r * 0.32f), r * 0.56f, c); UI.Circle(new Vector2(m.x - r * 0.40f, m.y + r * 0.48f), r * 0.40f, c); UI.Circle(new Vector2(m.x + r * 0.40f, m.y + r * 0.48f), r * 0.40f, c);
                    UI.Fill(new Rect(m.x - r * 0.09f, m.y - r * 0.7f, r * 0.18f, r * 1.5f), Pen);
                    break;
                case Kind.Sparrow:
                    UI.Circle(new Rect(m.x - r * 0.95f, m.y - r * 0.35f, r * 1.6f, r * 1.05f), c); UI.Circle(new Vector2(m.x + r * 0.55f, m.y - r * 0.45f), r * 0.44f, c);
                    UI.Triangle(new Rect(m.x - r * 1.5f, m.y - r * 0.55f, r * 0.8f, r * 0.7f), c); UI.Fill(new Rect(m.x + r * 0.9f, m.y - r * 0.50f, r * 0.42f, r * 0.17f), Gold);
                    break;
                case Kind.Fish:
                    UI.Circle(new Rect(m.x - r * 0.75f, m.y - r * 0.5f, r * 1.8f, r), c);
                    UI.Triangle(new Rect(m.x - r * 1.45f, m.y - r * 0.6f, r * 0.9f, r * 0.7f), c); UI.Triangle(new Rect(m.x - r * 1.45f, m.y + r * 0.6f, r * 0.9f, -r * 0.7f), c);
                    UI.Circle(new Vector2(m.x + r * 0.62f, m.y - r * 0.1f), r * 0.12f, Pen);
                    break;
            }
        }

        // ---------------------------------------------------------------- what's going on out there

        /// <summary>Over whatever is near: whether it has noticed. Over what's aimed at: that a pounce would get it.</summary>
        void Prey_(CatsState s, Rect v, int p)
        {
            var me = s.Cats[p];
            for (int i = 0; i < s.Prey.Length; i++)
            {
                var q = s.Prey[i];
                if (!q.Loose) continue;
                float far = (q.At - me.At).magnitude;
                bool aimed = me.Doing == Doing.Wind && me.Aim == i, flees = q.State == Life.Flee || q.State == Life.Fly, dazed = q.State == Life.Dazed;
                if (far > 7f || !aimed && !dazed && !flees && q.Alarm < 0.12f || me.Carry >= 0 && !dazed) continue;
                float tall = q.Kind == Kind.Rat ? 0.26f : q.Kind == Kind.Sparrow ? 0.24f : 0.16f;
                if (!find(p, new Vector3(q.At.x, q.High + tall, q.At.y), out var at) || at.x < 0.02f || at.x > 0.98f || at.y < 0.12f || at.y > 0.94f) continue;
                var spot = new Vector2(v.x + at.x * v.width, at.y * UI.H);
                if (Garden.Ray(new Vector3(me.At.x, me.High + 0.3f, me.At.y), new Vector3(q.At.x, q.High + 0.1f, q.At.y)) < 0.97f) continue;
                float a = Mathf.Clamp01((7f - far) * 0.8f), size = Mathf.Lerp(1f, 0.65f, far / 7f);
                if (dazed) { UI.Text(new Rect(spot.x - 100f, spot.y - 40f, 200f, 32f), "GRAB IT", Mathf.RoundToInt(24 * size), UI.Alpha(Gold, a * (0.7f + 0.3f * UI.Pulse(10f))), TextAnchor.MiddleCenter, true, 2); continue; }
                if (aimed) { UI.Text(new Rect(spot.x - 150f, spot.y - 44f, 300f, 36f), names[(int)q.Kind] + "  " + UI.Colored(me.Wind < 0.25f ? "wait" : "LET GO", me.Wind < 0.25f ? Color.white : Green), Mathf.RoundToInt(24 * size), UI.Alpha(Gold, a), TextAnchor.MiddleCenter, true, 2); continue; }
                if (flees) { UI.Text(new Rect(spot.x - 30f, spot.y - 44f, 60f, 44f), "!", Mathf.RoundToInt(40 * size), UI.Alpha(Red, a), TextAnchor.MiddleCenter, true, 2); continue; }
                // An eye that opens: how near it is to bolting.
                float w = 46f * size, h = 9f * size;
                UI.Fill(new Rect(spot.x - w / 2f - 2f, spot.y - 20f, w + 4f, h + 4f), new Color(0f, 0f, 0f, 0.45f * a));
                UI.Fill(new Rect(spot.x - w / 2f, spot.y - 18f, w * Mathf.Clamp01(q.Alarm), h), UI.Alpha(Color.Lerp(Gold, Red, q.Alarm), a));
                if (q.Alarm > Prey.Uneasy) UI.Text(new Rect(spot.x - 30f, spot.y - 54f, 60f, 34f), "?", Mathf.RoundToInt(28 * size), UI.Alpha(Gold, a), TextAnchor.MiddleCenter, true, 2);
            }
            // The rival, once they have something worth taking.
            var it = s.Cats[1 - p];
            if (it.Carry < 0 || me.Carry >= 0) return;
            Point(p, v, new Vector3(it.At.x, it.High + 0.52f, it.At.y), "HAS A " + names[(int)s.Prey[it.Carry].Kind], me.At, Make.PlayerColors[1 - p], 12f);
        }

        /// <summary>Something in the mouth: where to with it.</summary>
        void Deliver(CatsState s, Rect v, int p, Vector3 above)
        {
            var me = s.Cats[p];
            if (me.Carry < 0) return;
            var kind = s.Prey[me.Carry].Kind;
            int worth = Rules.Worth[(int)kind];
            if ((s.Owner.At - me.At).magnitude > 3.5f || !find(p, above, out var seen) || seen.x < 0f || seen.x > 1f) Point(p, v, above + Vector3.up * 0.1f, "OWNER", me.At, Gold, 99f);
            float y = UI.H - 208f;
            UI.Text(new Rect(v.x, y, v.width, 42f), names[(int)kind] + "  " + UI.Colored("+" + worth, Gold), 30, Color.white, TextAnchor.MiddleCenter, true, 2);
            bool called = s.Owner.Mood == Mood.Called && s.Owner.Cat == p;
            UI.Text(new Rect(v.x, y + 38f, v.width, 34f), called ? "She's coming to you" : "Take it to the owner", 22, UI.Alpha(Color.white, 0.85f), TextAnchor.MiddleCenter, false, 2);
        }

        /// <summary>What to press, as long as it might be new, and what's wrong when something is.</summary>
        static void Hints(CatsState s, Rect v, int p, bool mouse)
        {
            var me = s.Cats[p];
            string fire = Controls.Say(mouse ? "CLICK" : "ENTER");
            string what = null;
            if (me.Doing == Doing.Stun) what = null;
            else if (GiftSim.Wading(me)) what = "WET!  ·  fish from the edge with a " + UI.Colored("swat", Gold);
            else if (me.Carry < 0 && s.Time < 22f && me.Gifts == 0) what = me.Doing == Doing.Wind ? "Aim, then " + UI.Colored("LET GO", Gold) : "Sneak up, hold " + UI.Colored(fire, Gold) + " and let go to pounce";
            if (what != null) UI.Text(new Rect(v.x, UI.H - 176f, v.width, 40f), what, 24, UI.Alpha(Color.white, 0.92f), TextAnchor.MiddleCenter, true, 2);
        }

        /// <summary>Points at something, or to the side it's on.</summary>
        void Point(int who, Rect v, Vector3 at, string name, Vector2 from, Color c, float reach)
        {
            float far = (new Vector2(at.x, at.z) - from).magnitude;
            if (far > reach) return;
            bool ahead = find(who, at, out var q), seen = ahead && q.x > 0.05f && q.x < 0.95f && q.y > 0.16f && q.y < 0.84f;
            if (!seen)
            {
                if (!ahead) q = new Vector2(1f - q.x, 0.8f);
                q = new Vector2(Mathf.Clamp(ahead ? q.x : q.x < 0.5f ? 0f : 1f, 0.08f, 0.92f), Mathf.Clamp(q.y, 0.26f, 0.70f));
            }
            var p = new Vector2(v.x + q.x * v.width, q.y * UI.H);
            UI.Triangle(new Rect(p.x - 10f, p.y + 9f, 20f, -15f), c);
            UI.Text(new Rect(p.x - 160f, p.y - 40f, 320f, 32f), name + "  " + Mathf.CeilToInt(far) + " m", 21, Color.Lerp(c, Color.white, 0.35f), TextAnchor.MiddleCenter, true, 2);
        }

        /// <summary>What the owner has to say, in a bubble over her hat.</summary>
        void Speech(CatsState s, Rect v, int p, Vector3 above)
        {
            var o = s.Owner;
            string what = null;
            int n = Mathf.Max(0, o.Thanked);
            if (s.Over) what = s.Winner < 0 ? "You're BOTH my favourite!" : "Who's my best kitty?";
            else if (o.Mood == Mood.Admire) { var of = thanks[(int)o.Last]; what = of[n % of.Length]; }
            else if (o.Mood == Mood.Called && o.Since < 1.8f) what = calls[n % calls.Length];
            else if (o.Mood == Mood.Listen) what = waits[n % waits.Length];
            if (what == null || (o.At - s.Cats[p].At).magnitude > 13f || !find(p, above, out var at) || at.x < 0f || at.x > 1f || at.y > 1f) return;
            int size = 22;
            float wide = UI.Measure(what, size, true) + 40f, x = Mathf.Clamp(v.x + at.x * v.width, v.x + wide / 2f + 12f, v.xMax - wide / 2f - 12f), y = Mathf.Clamp(at.y * UI.H - 66f, s.Over ? 335f : 250f, UI.H - 320f); // not over what's written up there
            UI.Panel(new Rect(x - wide / 2f, y, wide, 46f), Paper);
            UI.Triangle(new Rect(Mathf.Clamp(v.x + at.x * v.width, x - wide / 2f + 24f, x + wide / 2f - 24f) - 10f, y + 60f, 20f, -16f), Paper);
            UI.Text(new Rect(x - wide / 2f, y, wide, 46f), what, size, Pen, TextAnchor.MiddleCenter, true, 0);
        }

        /// <summary>What the cat can do, and how long until it can do it again.</summary>
        static void Tools(CatsState s, Rect v, int p, bool right, bool mouse)
        {
            var c = s.Cats[p];
            const float size = 88f, gap = 12f;
            var all = new[]
            {
                ("POUNCE", Controls.Say(mouse ? "CLICK" : "ENTER"), c.Carry >= 0 ? 0f : c.Doing == Doing.Wind ? c.Wind : 1f, c.Doing == Doing.Wind),
                ("SWAT", Controls.Say(mouse ? "R CLICK" : "O"), 1f - c.SwatWait / Rules.SwatWait, c.Swat >= 0f),
                ("SNEAK", Controls.Say(mouse ? "C" : "H"), 1f, c.Sneaking),
                ("MEOW", Controls.Say(mouse ? "R" : "U"), 1f - c.MeowWait / Rules.MeowWait, false),
            };
            float x = right ? v.x + 30f : v.xMax - 30f - all.Length * (size + gap) + gap, y = UI.H - 126f;
            for (int i = 0; i < all.Length; i++)
            {
                var (name, key, ready, on) = all[i];
                var r = new Rect(x + i * (size + gap), y, size, size);
                bool can = ready >= 0.999f;
                float up = Mathf.Clamp01(ready);
                UI.Panel(r, Ink);
                if (up > 0f) UI.Fill(new Rect(r.x + 4f, r.y + 4f + (size - 8f) * (1f - up), size - 8f, (size - 8f) * up), on ? new Color(0.45f, 1f, 0.55f, 0.36f) : can ? new Color(1f, 0.8f, 0.32f, 0.22f) : new Color(1f, 1f, 1f, 0.10f));
                UI.Text(new Rect(r.x, r.y + 26f, size, 34f), name, 17, can || on ? Color.white : UI.Muted, TextAnchor.MiddleCenter, true, 1);
                UI.Text(new Rect(r.x - 20f, r.yMax + 2f, size + 40f, 24f), key, 15, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            }
        }

        static void Ending(CatsState s, Rect v, int p)
        {
            bool draw = s.Winner < 0, good = s.Winner == p;
            string what = draw ? "BOTH SPOILED ROTTEN" : good ? "BEST CAT" : "SECOND-BEST CAT";
            string more = draw ? "She'll need a bigger bin" : good ? "All she ever wanted was " + s.Cats[p].Gifts + (s.Cats[p].Gifts == 1 ? " gift" : " gifts") + " like that" : "Knock something off a shelf, that'll show them";
            UI.Vignette(v, good || draw ? new Color(0.20f, 0.10f, 0f, 0.45f) : new Color(0.10f, 0.08f, 0.20f, 0.6f));
            UI.Text(new Rect(v.x, 172f, v.width, 96f), what, v.width < 1000f ? 52 : 78, good || draw ? Gold : new Color(0.80f, 0.85f, 1f), TextAnchor.MiddleCenter, true, 4);
            UI.Text(new Rect(v.x, 262f, v.width, 44f), more, 28, Color.white, TextAnchor.MiddleCenter, true, 2);
        }
    }
}
