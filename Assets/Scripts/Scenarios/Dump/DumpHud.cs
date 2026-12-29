using Dump.Sim;
using UnityEngine;

namespace Dump
{
    /// <summary>What each of the two sees over their own view. Drawn from the state alone, so it's the same on both machines.</summary>
    public sealed class DumpHud
    {
        /// <summary>Where on a player's part of the screen a spot of the pit is: see DumpView.Seen.</summary>
        public delegate bool Finder(int player, Vector3 at, out Vector2 where);

        static readonly Color Gold = new Color(1f, 0.82f, 0.2f), Red = new Color(1f, 0.32f, 0.24f), Green = new Color(0.55f, 0.92f, 0.5f), Ink = new Color(0.07f, 0.06f, 0.05f, 0.74f), Pale = new Color(1f, 1f, 1f, 0.6f);

        sealed class Own { public string News = ""; public Color NewsColor; public float NewsLeft, Hurt, Hit, Fresh; }

        readonly Finder find;
        readonly Own[] own = { new Own(), new Own() };
        Texture2D banana;
        float lastTime;

        public DumpHud(Finder find) => this.find = find;

        void News(int who, string what, Color c, float seconds = 2f) { own[who].News = what; own[who].NewsColor = c; own[who].NewsLeft = seconds; }

        static string Name(Limb l) => l == Limb.LeftArm || l == Limb.RightArm ? "arm" : l == Limb.LeftLeg || l == Limb.RightLeg ? "leg" : l == Limb.Head ? "head" : "belly";

        public void React(DumpState s, Moment m)
        {
            int who = Mathf.Min(m.Who, 1), other = 1 - who;
            switch (m.Kind)
            {
                case Happening.Splashed: if (m.What == 1) News(who, "FIND A BANANA  ·  the flies know where", Gold, 5f); break;
                case Happening.Struck:
                    own[who].Hurt = 1f; own[other].Hit = own[other].Fresh = 1f;
                    News(who, "HIT BY A " + Junk.Of((Kind)(m.What >> 3)).Name.ToUpperInvariant(), Red, 1.3f);
                    break;
                case Happening.Punched: own[who].Hurt = Mathf.Max(own[who].Hurt, 0.6f); own[other].Hit = 1f; break;
                case Happening.KnockedLoose:
                    bool fruit = (Kind)m.What == Kind.Banana;
                    News(who, fruit ? "YOU DROPPED THE BANANA" : "KNOCKED OUT OF YOUR HAND", Red, 1.6f);
                    News(other, fruit ? "THEY DROPPED THE BANANA" : "THEY DROPPED IT", Green, 1.6f);
                    break;
                case Happening.Freed: if (m.What == 1) { News(who, "YOU'RE LOOSE", Green, 1.1f); News(other, "THEY GOT AWAY", UI.Muted, 1.1f); } break;
                case Happening.Slipped: News(who, "SLIPPED ON A PEEL", Red, 1.6f); News(other, "THEY SLIPPED ON A PEEL", Green, 1.6f); break;
                case Happening.Floored: if (own[who].NewsLeft <= 0.4f) News(who, "KNOCKED OVER", Red, 1.3f); own[other].Fresh = 1f; break;
                case Happening.Found: News(who, "A BANANA!  ·  take it to the incinerator", Gold, 3f); News(other, "THEY FOUND A BANANA", Red, 2.4f); break;
                case Happening.NothingIn: News(who, "THAT ONLY WORKS WITH A BANANA", UI.Muted, 1.6f); break;
                case Happening.Scored:
                    if (m.What >= Rules.ToWin) break;
                    News(who, m.What == Rules.ToWin - 1 ? "BURNT!  ·  one more" : "BURNT!  ·  " + (Rules.ToWin - m.What) + " more", Gold, 2.6f);
                    News(other, m.What == Rules.ToWin - 1 ? "THEY NEED ONE MORE" : "THEY BURNT ONE", Red, 2.2f);
                    break;
                case Happening.LastMinute: for (int i = 0; i < 2; i++) News(i, "LAST MINUTE  ·  every banana is marked", Gold, 4f); break;
            }
        }

        public void Draw(DumpState s)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                foreach (var o in own)
                {
                    o.NewsLeft -= dt;
                    o.Hurt = Mathf.MoveTowards(o.Hurt, 0f, dt * 1.8f);
                    o.Hit = Mathf.MoveTowards(o.Hit, 0f, dt * 3.4f);
                    o.Fresh = Mathf.MoveTowards(o.Fresh, 0f, dt * 1.2f);
                }
            }
            if (banana == null) banana = Resources.Load<Texture2D>("Dump/Banana");
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                Draw(s, new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H), p);
            }
            if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0.02f, 0.02f, 0.03f, 1f));
        }

        void Fruit(Vector2 at, float size, Color c) { if (banana != null) UI.Image(new Rect(at.x - size / 2f, at.y - size / 2f, size, size), banana, c); else UI.Circle(at, size * 0.3f, c); }

        void Draw(DumpState s, Rect v, int p)
        {
            Diver me = s.Divers[p], foe = s.Divers[1 - p];
            var o = own[p];
            if (!s.Going) { Ending(s, v, p); return; }
            if (o.Hurt > 0f) UI.Vignette(v, new Color(0.55f, 0.06f, 0.02f, 0.55f * o.Hurt));
            float dizzy = me.Down > 0f ? 1f : Mathf.Clamp01((0.5f - me.Balance) * 1.6f);
            if (dizzy > 0f) UI.Vignette(v, new Color(0.05f, 0.04f, 0.02f, 0.75f * dizzy));

            Marks(s, v, p);
            if (!me.Busy) Hands(s, v, p, me, foe, o);
            if (o.NewsLeft > 0f) UI.Text(new Rect(v.x, 232f, v.width, 46f), o.News, 28, UI.Alpha(o.NewsColor, Mathf.Clamp01(o.NewsLeft * 3f)), TextAnchor.MiddleCenter, true, 2);

            float wide = v.width < 1000f ? 262f : 300f;
            Tally(new Rect(v.x + 26f, UI.H - 150f, wide, 112f), me, "YOU", Make.PlayerColors[p], o.Hurt, s.HasBanana(p));
            Tally(new Rect(v.xMax - 26f - wide, UI.H - 150f, wide, 112f), foe, Make.PlayerName(1 - p).ToUpperInvariant(), Make.PlayerColors[1 - p], o.Fresh, s.HasBanana(1 - p));
        }

        // ---------------------------------------------------------------- the two of them

        void Tally(Rect r, Diver d, string name, Color color, float flash, bool has)
        {
            UI.Panel(r, Color.Lerp(Ink, new Color(0.5f, 0.14f, 0.06f, 0.85f), flash * 0.6f));
            UI.Text(new Rect(r.x + 16f, r.y + 8f, r.width - 32f, 26f), name, 18, color, TextAnchor.MiddleLeft, true, 1);
            float each = r.width < 280f ? 43f : 52f;
            for (int i = 0; i < Rules.ToWin; i++)
            {
                var at = new Vector2(r.xMax - 36f - (Rules.ToWin - 1 - i) * each, r.y + 36f);
                bool burnt = i < d.Score, next = i == d.Score && has;
                Fruit(at, each * (burnt ? 1.04f : 0.9f), burnt ? Color.white : next ? new Color(1f, 1f, 1f, 0.35f + 0.4f * UI.Pulse(6f)) : new Color(0f, 0f, 0f, 0.55f));
            }
            bool shaky = d.Balance < 0.45f || d.Down > 0f;
            UI.Text(new Rect(r.x + 16f, r.y + 60f, r.width - 32f, 22f), d.Down > 0f ? "ON THE FLOOR" : d.Stumble > 0f ? "STUMBLING" : "BALANCE", 14, shaky ? Red : UI.Muted, TextAnchor.MiddleLeft, true, 1);
            UI.Bar(new Rect(r.x + 16f, r.y + 84f, r.width - 32f, 14f), d.Down > 0f ? 0f : Mathf.Clamp01(d.Balance), shaky ? Color.Lerp(Red, Gold, UI.Pulse(9f) * 0.5f) : Color.Lerp(color, Color.white, 0.25f));
        }

        // ---------------------------------------------------------------- what the hands can do right now

        void Hands(DumpState s, Rect v, int p, Diver me, Diver foe, Own o)
        {
            bool first = p == 0 || Controls.SoloMachine;
            string grab = Controls.Say(first ? "[Right click]" : "[O]"), hit = Controls.Say(first ? "[Click]" : "[Enter]");
            var mid = new Vector2(v.center.x, UI.H / 2f);
            int near = s.Near[p];
            bool thing = near >= 0 && near < s.Kinds.Length, fruit = thing && s.Kinds[near] == Kind.Banana, close = s.On[p] != Limb.None;

            // The mark in the middle: a dot, and a ring as soon as there's something to take hold of.
            if (me.Item < 0 && (thing || close || s.Button[p]))
            {
                var c = fruit || s.Button[p] ? Gold : close ? Red : Color.white;
                UI.Circle(mid, 15f, UI.Alpha(c, 0.28f));
                UI.Circle(mid, 3.6f, c);
            }
            else UI.Circle(mid, 2.4f, Pale);
            if (o.Hit > 0f) UI.HitMarker(mid, o.Hit, 0f);

            string what = "";
            var color = Color.white;
            if (foe.Holding)
            {
                Grip(new Rect(v.center.x - 110f, UI.H / 2f + 96f, 220f, 14f), foe.FoeGrip, "THEIR GRIP ON YOU", Red);
                UI.Text(new Rect(v.x, UI.H / 2f + 46f, v.width, 40f), "THEY'VE GOT YOU", 30, Color.Lerp(Red, Color.white, UI.Pulse(9f) * 0.5f), TextAnchor.MiddleCenter, true, 2);
                what = hit + " punch the arm that holds you" + (me.Item < 0 && !me.Holding ? "   " + grab + " grab them back" : "   keep moving");
            }
            else if (me.Holding)
            {
                Grip(new Rect(v.center.x - 110f, UI.H / 2f + 96f, 220f, 14f), me.FoeGrip, "YOUR GRIP", Green);
                what = hit + " punch: arms make them drop things, legs make them stumble";
            }
            else if (s.Button[p]) { what = (s.HasBanana(p) ? hit + " burn it" : hit + " press the button"); color = Gold; }
            else if (s.HasBanana(p)) { what = "Keep holding " + grab + "  ·  to the incinerator"; color = Gold; }
            else if (me.Item >= 0) what = me.Wind > 0f ? "Let go to throw" : "Hold " + hit + " to aim the " + Junk.Of(s.Kinds[me.Item]).Name;
            else if (close) what = "Hold " + grab + " grab them   " + hit + " punch their " + Name(s.On[p]);
            else if (thing) { what = "Hold " + grab + "  " + Junk.Of(s.Kinds[near]).Name; if (fruit) color = Gold; }
            if (what != "") UI.Text(new Rect(v.x, UI.H - 208f, v.width, 34f), what, v.width < 1000f ? 19 : 21, color, TextAnchor.MiddleCenter, true, 1);
            if (me.Wind > 0f) UI.Bar(new Rect(v.center.x - 70f, UI.H - 232f, 140f, 12f), me.Wind, Gold);
        }

        static void Grip(Rect r, float t, string name, Color c)
        {
            UI.Bar(r, Mathf.Clamp01(t), c);
            UI.Text(new Rect(r.x, r.y + 16f, r.width, 24f), name, 15, c, TextAnchor.MiddleCenter, true, 1);
        }

        // ---------------------------------------------------------------- where things are

        /// <summary>The incinerator for whoever has something for it, the rival with a banana, and every banana somebody has had already.</summary>
        void Marks(DumpState s, Rect v, int p)
        {
            if (s.HasBanana(p) && !s.Button[p]) Mark(s, v, p, Pit.Button + Vector3.up * 1.2f, "INCINERATOR", Gold, false);
            if (s.HasBanana(1 - p)) Mark(s, v, p, s.Divers[1 - p].At + Vector3.up * 2.15f, "", Red, true);
            for (int i = 0; i < Rules.Bananas; i++)
                if ((s.Known[i] || s.Clock < Rules.Hints) && DumpFx.Buzzing(s, i)) Mark(s, v, p, s.At[i] + Vector3.up * 0.55f, "", Gold, true);
        }

        void Mark(DumpState s, Rect v, int p, Vector3 at, string name, Color c, bool fruit)
        {
            float far = (at - s.Divers[p].Eye).magnitude;
            bool ahead = find(p, at, out var q);
            var to = Geo.Flat(at - s.Divers[p].At);
            float off = Geo.Wrap(Geo.YawOf(to) - s.Divers[p].Yaw);
            bool inside = ahead && q.x > 0.05f && q.x < 0.95f;
            var here = inside ? new Vector2(v.x + q.x * v.width, Mathf.Clamp(q.y * UI.H, 300f, UI.H - 260f)) : new Vector2(off < 0f ? v.x + 46f : v.xMax - 46f, UI.H * 0.5f);
            float a = inside ? Mathf.Clamp01((far - 1.6f) * 0.8f) : 0.95f;
            if (a <= 0f) return;
            if (fruit)
            {
                UI.Circle(here, 21f, UI.Alpha(new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.3f), 0.75f * a));
                Fruit(here, 38f, new Color(1f, 1f, 1f, a));
            }
            else UI.Text(new Rect(here.x - 120f, here.y - 26f, 240f, 26f), inside ? name : off < 0f ? "<" : ">", inside ? 19 : 28, UI.Alpha(c, a), TextAnchor.MiddleCenter, true, 1);
            if (!inside && fruit) UI.Text(new Rect(here.x - 60f, here.y - 54f, 120f, 30f), off < 0f ? "<" : ">", 24, UI.Alpha(c, a), TextAnchor.MiddleCenter, true, 1);
            UI.Text(new Rect(here.x - 60f, here.y + (fruit ? 20f : -2f), 120f, 24f), Mathf.RoundToInt(far) + " m", 16, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 1);
        }

        void Ending(DumpState s, Rect v, int p)
        {
            bool won = s.Outcome == p + 1, draw = s.Outcome == 3;
            Diver me = s.Divers[p], foe = s.Divers[1 - p];
            UI.Vignette(v, won ? new Color(0.10f, 0.07f, 0.02f, 0.5f) : new Color(0.05f, 0.04f, 0.03f, 0.8f));
            bool full = Mathf.Max(me.Score, foe.Score) >= Rules.ToWin;
            UI.Text(new Rect(v.x, 180f, v.width, 100f), draw ? "STALEMATE" : won ? "TOP BANANA" : "LEFT IN THE DUMP", v.width < 1000f ? 58 : 80, won ? Gold : draw ? Color.white : Red, TextAnchor.MiddleCenter, true, 4);
            string why = draw ? "Just as many bananas burnt" : full ? (won ? "Three bananas burnt" : "They burnt three bananas") : me.Score == foe.Score ? (won ? "You were holding a banana when time ran out" : "They were holding a banana when time ran out") : won ? "You burnt more bananas" : "They burnt more bananas";
            UI.Text(new Rect(v.x, 272f, v.width, 44f), why, 30, Color.white, TextAnchor.MiddleCenter, true, 2);
            for (int i = 0; i < me.Score; i++) Fruit(new Vector2(v.center.x + (i - (me.Score - 1) * 0.5f) * 84f, 366f), 84f, Color.white);
        }
    }
}
