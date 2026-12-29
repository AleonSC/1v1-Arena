using System.Collections.Generic;
using Toys.Sim;
using UnityEngine;

namespace Toys
{
    /// <summary>The lettering: who's winning at the top, each player's three squads at the bottom of their part of the screen, and what's going on.</summary>
    public sealed class ToyHud
    {
        static readonly Color Ink = new Color(0.05f, 0.06f, 0.075f, 0.78f), Gold = new Color(1f, 0.8f, 0.36f), Red = new Color(1f, 0.34f, 0.26f), Ice = new Color(0.62f, 0.88f, 1f), Paper = new Color(0.96f, 0.93f, 0.85f);
        static readonly string[] Names = { "RIFLES", "BAZOOKAS", "CRAWLERS" }, Specials = { "Grenades", "Barrage", "Mine" };
        const float CardWide = 206f, CardHigh = 104f, CardGap = 10f, BoxWide = 104f;

        sealed class News { public string Text; public Color Color; public float Left; }
        readonly List<News>[] news = { new List<News>(), new List<News>() };
        readonly float[] scoreFlash = new float[2], cardFlash = new float[6];
        readonly float[] pipFlash = new float[3];
        float lastTime;
        bool named;
        /// <summary>What's different about each place, for whoever has never been there.</summary>
        static readonly string[] Notes = { "mind the vacuum cleaner", "send a squad to the train, and it rides", "bazookas break the thin walls" };

        static string FreezeKey(int side) => Controls.Say(side, "[Right click]", "[Right Shift]", "[B]");
        static string SpecialKey(int side) => Controls.Say(side, "[F]", "[/]", "[X]");

        // ---------------------------------------------------------------- what happened

        void Say(int side, string text, Color c, float seconds = 2.4f)
        {
            var list = news[side];
            list.RemoveAll(n => n.Text == text);
            list.Insert(0, new News { Text = text, Color = c, Left = seconds });
            if (list.Count > 3) list.RemoveAt(3);
        }
        void Both(string text, Color c, float seconds = 3f) { Say(0, text, c, seconds); Say(1, text, c, seconds); }

        public void React(ToyState s, Moment m)
        {
            int who = Mathf.Clamp(m.Who, 0, 1), side = Mathf.Clamp(m.Who / Rules.PerSide, 0, 1);
            switch (m.Kind)
            {
                case Happening.Taken: Say(who, s.Map.Names[m.What] + " IS YOURS", Gold); Say(1 - who, s.Map.Names[m.What] + " IS THEIRS", ToyView.Team[who]); pipFlash[m.What] = 1f; break;
                case Happening.Lost: pipFlash[m.What] = 1f; break;
                case Happening.Wiped: Say(who, Names[m.What] + " WIPED OUT", Red); Say(1 - who, "THEIR " + Names[m.What] + " ARE WIPED OUT", Gold); break;
                case Happening.Back: cardFlash[who * Rules.Squads + m.What] = 1f; break;
                case Happening.Caught: Say(who, "MOM TIDIED UP YOUR " + Names[m.What], Red, 3.2f); Say(1 - who, "MOM TIDIED UP THEIR " + Names[m.What], Gold, 3.2f); break;
                case Happening.DogUp: Both("THE DOG IS UP  ·  hold still, or lose someone", Gold); break;
                case Happening.DogGrab: Say(side, "THE DOG TOOK ONE OF YOURS", Red); Say(1 - side, "THE DOG TOOK ONE OF THEIRS", Gold); break;
                case Happening.VacuumUp: Both("VACUUM CLEANER  ·  out of the red lanes", Red, 3.4f); break;
                case Happening.LampClick: Both("THE LAMP IS GOING ON  ·  it melts whoever stays", Gold); break;
                case Happening.Melted: Say(side, "ONE OF YOURS MELTED", Red); break;
                case Happening.TrainCalls: Both("THE TRAIN IS LEAVING  ·  get on, or off the rails", Gold); break;
                case Happening.Boarded: Say(who, Names[m.What] + " ON THE TRAIN", Gold, 1.8f); break;
                case Happening.RunOver: Say(side, "THE TRAIN RAN OVER ONE OF YOURS", Red); Say(1 - side, "THE TRAIN RAN OVER ONE OF THEIRS", Gold); break;
                case Happening.WaterUp: Both("SPRINKLER  ·  out of the water, or behind something tall", Red, 3.4f); break;
                case Happening.Washed: Say(side, "ONE OF YOURS WAS WASHED AWAY", Red); Say(1 - side, "ONE OF THEIRS WAS WASHED AWAY", Gold); break;
                case Happening.MineFound: Say(side, "MINE FOUND", new Color(0.6f, 1f, 0.6f), 1.6f); break;
                case Happening.Leading: if (m.Who >= 0) scoreFlash[who] = 1f; break;
            }
        }

        // ---------------------------------------------------------------- drawing

        /// <summary>The first card's place in this part of the screen.</summary>
        static Vector2 Cards(Rect v) => new Vector2(v.center.x - (CardWide * 3f + CardGap * 2f) / 2f + (BoxWide + CardGap) / 2f, UI.H - CardHigh - 50f);
        static Rect Card(Rect v, int squad) { var at = Cards(v); return new Rect(at.x + squad * (CardWide + CardGap), at.y, CardWide, CardHigh); }

        /// <summary>The squad whose card is at this place of the screen, or -1.</summary>
        public static int CardAt(Rect v, Vector2 at)
        {
            for (int i = 0; i < Rules.Squads; i++) if (Card(v, i).Contains(at)) return i;
            return -1;
        }

        public void Draw(ToyState s, ToyView view, List<ToyHand> hands)
        {
            if (Event.current.type != EventType.Repaint) return;
            float dt = Mathf.Clamp(Time.time - lastTime, 0f, 0.1f);
            lastTime = Time.time;
            for (int i = 0; i < 2; i++)
            {
                scoreFlash[i] = Mathf.MoveTowards(scoreFlash[i], 0f, dt);
                for (int k = news[i].Count - 1; k >= 0; k--) { news[i][k].Left -= dt; if (news[i][k].Left <= 0f) news[i].RemoveAt(k); }
            }
            for (int i = 0; i < 6; i++) cardFlash[i] = Mathf.MoveTowards(cardFlash[i], 0f, dt);
            for (int i = 0; i < 3; i++) pipFlash[i] = Mathf.MoveTowards(pipFlash[i], 0f, dt);

            // Where they are, as it starts.
            if (!named && s.Played > 0.2f) { named = true; if (s.Played < 5f) Both(s.Map.Name + "  ·  " + Notes[s.Map.Index], Paper, 5f); }

            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                if (!view.Cameras[p].On) continue;
                shown++;
                var part = GameManager.ViewportFor(p).Value;
                ToyHand hand = null;
                foreach (var h in hands) if (h.Side == p) hand = h;
                Side(s, view, new Rect(part.x * UI.W, 0f, part.width * UI.W, UI.H), p, hand);
            }
            var w = view.Window;
            if (shown == 2)
            {
                // Between the two halves, but not across the picture of the door.
                var dark = new Color(0.02f, 0.02f, 0.03f, 1f);
                float top = w.height > 4f ? w.y : UI.H;
                UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, top), dark);
                if (top < UI.H) UI.Fill(new Rect(UI.W / 2f - 3f, w.yMax, 6f, UI.H - w.yMax), dark);
            }
            if (w.height > 4f)
            {
                // A frame round the picture of the door.
                var c = new Color(0.03f, 0.03f, 0.04f, 1f);
                UI.Fill(new Rect(w.x - 5f, w.y - 5f, w.width + 10f, 5f), c); UI.Fill(new Rect(w.x - 5f, w.yMax, w.width + 10f, 5f), c);
                UI.Fill(new Rect(w.x - 5f, w.y, 5f, w.height), c); UI.Fill(new Rect(w.xMax, w.y, 5f, w.height), c);
            }
            Score(s);
        }

        // ---------------------------------------------------------------- the score

        void Score(ToyState s)
        {
            float mid = UI.W / 2f, y = 150f;
            for (int p = 0; p < 2; p++)
            {
                int owns = 0;
                foreach (int o in s.Owner) if (o == p) owns++;
                var r = p == 0 ? new Rect(mid - 162f - 268f, y, 268f, 42f) : new Rect(mid + 162f, y, 268f, 42f);
                UI.Panel(r, Color.Lerp(Ink, UI.Alpha(ToyView.Team[p], 0.8f), scoreFlash[p] * UI.Pulse(9f)));
                float t = Mathf.Clamp01(s.Points[p] / Rules.ToWin);
                var bar = new Rect(r.x + 12f, r.y + 13f, r.width - 82f, 16f);
                if (p == 1) bar.x = r.xMax - 12f - bar.width;
                UI.Fill(bar, new Color(1f, 1f, 1f, 0.14f));
                float full = bar.width * t;
                UI.Fill(p == 0 ? new Rect(bar.xMax - full, bar.y, full, bar.height) : new Rect(bar.x, bar.y, full, bar.height), ToyView.Team[p]);
                // While it goes up, it says so.
                if (owns >= 2 && s.Winner < 0) UI.Fill(p == 0 ? new Rect(bar.xMax - full, bar.y, full, bar.height) : new Rect(bar.x, bar.y, full, bar.height), new Color(1f, 1f, 1f, 0.35f * UI.Pulse(owns == 3 ? 12f : 6f)));
                var number = p == 0 ? new Rect(r.xMax - 68f, r.y, 56f, r.height) : new Rect(r.x + 12f, r.y, 56f, r.height);
                UI.Text(number, Mathf.FloorToInt(s.Points[p]).ToString(), 25, owns >= 2 ? Color.white : UI.Muted, p == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, 1);
            }
            for (int i = 0; i < 3; i++)
            {
                var r = new Rect(mid - 154f + i * 104f, y, 100f, 42f);
                int o = s.Owner[i];
                float much = Mathf.Abs(s.Hold[i]);
                UI.Panel(r, o >= 0 ? UI.Alpha(Color.Lerp(ToyView.Team[o], Color.black, 0.25f), 0.95f) : Ink);
                if (pipFlash[i] > 0f) UI.Panel(r, new Color(1f, 1f, 1f, 0.6f * pipFlash[i]));
                UI.Text(new Rect(r.x, r.y - 3f, r.width, r.height), s.Map.Names[i], UI.Measure(s.Map.Names[i], 17, true) > r.width - 10f ? 15 : 17, o >= 0 ? Color.white : UI.Muted, TextAnchor.MiddleCenter, true, 1);
                if (much > 0.01f && much < 0.999f) UI.Fill(new Rect(r.x + 10f, r.yMax - 9f, (r.width - 20f) * much, 4f), o >= 0 ? Color.white : ToyView.Team[s.Hold[i] < 0f ? 0 : 1]);
            }
        }

        // ---------------------------------------------------------------- one player's part

        void Side(ToyState s, ToyView view, Rect v, int p, ToyHand hand)
        {
            bool frozen = s.Frozen[p];
            if (frozen) UI.Vignette(v, UI.Alpha(Ice, 0.42f));
            Markers(s, view.Cameras[p], v, p, hand);
            if (s.Winner < 0) Mother(s, v, p, frozen);

            // The news, newest first.
            float y = s.Mom == Sim.Mom.Away || s.Winner >= 0 ? 214f : 344f;
            int size = v.width < 1000f ? 22 : 25;
            foreach (var n in news[p])
            {
                float seen = Mathf.Clamp01(n.Left * 2.5f), wide = UI.Measure(n.Text, size, true) + 36f;
                UI.Panel(new Rect(v.center.x - wide / 2f, y, wide, 36f), new Color(0.03f, 0.03f, 0.05f, 0.66f * seen));
                UI.Text(new Rect(v.x, y - 1f, v.width, 36f), n.Text, size, UI.Alpha(n.Color, seen), TextAnchor.MiddleCenter, true, 1);
                y += 41f;
            }

            if (s.Winner < 0) for (int q = 0; q < Rules.Squads; q++) Squad(s, Card(v, q), p, q, hand);
            if (s.Winner < 0) Box(s, v, p);
            if (s.Winner >= 0 && s.Winner < 2) UI.Title(new Rect(v.x, UI.H * 0.62f, v.width, 80f), s.WipedOut ? (s.Winner == p ? "NOBODY LEFT TO FIGHT" : "WIPED OUT") : s.Winner == p ? "THE FLOOR IS YOURS" : "THEY HOLD THE FLOOR", v.width < 1000f ? 40 : 52, s.Winner == p ? Gold : Red);
            if (hand == null || !hand.Playing) return;

            float said = (Time.unscaledTime - hand.SaidAt) / 1.2f;
            if (said < 1f) UI.Text(new Rect(hand.OnScreen.x - 200f, hand.OnScreen.y - 62f - 14f * said, 400f, 34f), hand.Said, 22, UI.Alpha(Red, Mathf.Clamp01((1f - said) * 3f)), TextAnchor.MiddleCenter, true, 2);
            if (!hand.NeedsCursor) return;
            UI.Circle(hand.OnScreen, 12f, new Color(0f, 0f, 0f, 0.6f));
            UI.Circle(hand.OnScreen, 9f, Color.white);
            UI.Circle(hand.OnScreen, 5.5f, ToyView.Team[p]);
        }

        /// <summary>The number of each of their squads over its heads, or at the edge if it's out of sight.</summary>
        static void Markers(ToyState s, ToyCamera camera, Rect v, int p, ToyHand hand)
        {
            for (int q = 0; q < Rules.Squads; q++)
            {
                if (!s.Middle(p, q, out var at) || s.Of(p, q).Hand >= 0f) continue;
                camera.OnScreen(new Vector3(at.x, 0.17f, at.y), out var on);
                var inside = new Vector2(Mathf.Clamp(on.x, v.x + 30f, v.xMax - 30f), Mathf.Clamp(on.y, 226f, UI.H - CardHigh - 84f));
                bool picked = hand != null && hand.Picked == q, away = (inside - on).sqrMagnitude > 900f;
                float r = picked ? 17f : 13f;
                if (away) UI.Circle(inside + (on - inside).normalized * 13f, 9f, UI.Alpha(ToyView.Team[p], 0.95f));
                UI.Circle(inside, r + 2.5f, new Color(0f, 0f, 0f, 0.55f));
                UI.Circle(inside, r, picked ? Color.white : UI.Alpha(ToyView.Team[p], 0.85f));
                UI.Text(new Rect(inside.x - 20f, inside.y - 20f, 40f, 40f), (q + 1).ToString(), picked ? 22 : 17, picked ? ToyView.Team[p] : Color.white, TextAnchor.MiddleCenter, true, picked ? 0 : 1);
            }
        }

        static void Mother(ToyState s, Rect v, int p, bool frozen)
        {
            if (s.Mom != Sim.Mom.Coming && s.Mom != Sim.Mom.Looking) return;
            bool looks = s.Mom == Sim.Mom.Looking;
            float left = looks ? 1f - s.MomT / Rules.MomLooks : 1f - s.MomT / Rules.MomWarn;
            string big = frozen ? "DON'T MOVE" : looks ? "FREEZE!" : "MOM'S COMING!", small = frozen ? (looks ? FreezeKey(p) + " to move again: she'll see it" : "Everybody holds still") : FreezeKey(p) + " to freeze";
            Color c = frozen ? Ice : looks ? Color.Lerp(Red, Color.white, UI.Pulse(14f)) : Color.Lerp(Gold, Red, UI.Pulse(9f));
            float grow = looks || frozen ? 1f : 1f + 0.35f * Mathf.Exp(-s.MomT * 7f);
            UI.Title(new Rect(v.x, 212f, v.width, 76f), big, Mathf.RoundToInt((v.width < 1000f ? 50f : 62f) * grow), c);
            UI.Text(new Rect(v.x, 282f, v.width, 32f), small, 23, Color.white, TextAnchor.MiddleCenter, true, 2);
            UI.Bar(new Rect(v.center.x - 130f, 322f, 260f, 10f), Mathf.Clamp01(left), c);
        }

        void Squad(ToyState s, Rect r, int p, int q, ToyHand hand)
        {
            var u = s.Of(p, q);
            int here = s.Alive(p, q);
            bool picked = hand != null && hand.Picked == q, over = hand != null && hand.OverCard == q, gone = here == 0;
            if (picked) UI.Panel(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), ToyView.Team[p]);
            UI.Panel(r, picked ? new Color(0.09f, 0.10f, 0.13f, 0.96f) : over ? new Color(0.15f, 0.17f, 0.22f, 0.92f) : Ink);
            if (cardFlash[p * Rules.Squads + q] > 0f) UI.Panel(r, new Color(1f, 1f, 1f, 0.5f * cardFlash[p * Rules.Squads + q]));
            UI.Text(new Rect(r.x + 12f, r.y + 7f, 30f, 28f), (q + 1).ToString(), 21, ToyView.Team[p], TextAnchor.MiddleLeft, true, 1);
            UI.Text(new Rect(r.x + 32f, r.y + 7f, r.width - 40f, 28f), Names[q], 20, gone ? UI.Muted : Color.white, TextAnchor.MiddleLeft, true, 1);

            // One for each man: as full as he is healthy.
            for (int n = 0; n < Rules.Men && (here > 0 || u.Away <= 0f); n++)
            {
                var m = s.Man(p, q, n);
                var one = new Rect(r.x + 12f + n * 19f, r.y + 39f, 13f, 20f);
                UI.Fill(one, new Color(1f, 1f, 1f, 0.13f));
                if (!m.Here) continue;
                float full = Mathf.Clamp01(m.Health / Rules.Health);
                UI.Fill(new Rect(one.x, one.yMax - one.height * full, one.width, one.height * full), m.Heat > 0.15f ? Color.Lerp(ToyView.Team[p], Gold, UI.Pulse(10f)) : ToyView.Team[p]);
            }
            string state = u.Hand >= 0f ? "MOM!" : u.Away > 0f ? (u.Tidied ? "TOY BOX " : "BACK IN ") + Mathf.CeilToInt(u.Away) : s.Frozen[p] ? "FROZEN" : "";
            bool nobody = here == 0 && u.Away > 0f;
            UI.Text(nobody ? new Rect(r.x + 12f, r.y + 35f, r.width - 24f, 28f) : new Rect(r.x + 106f, r.y + 35f, r.width - 116f, 28f), state, nobody ? 18 : 16, u.Away > 0f || u.Hand >= 0f ? Gold : Ice, nobody ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true, 1);

            float ready = 1f - Mathf.Clamp01(u.Wait / Rules.Recharge[q]);
            bool can = ready >= 1f && !gone;
            var bar = new Rect(r.x + 12f, r.yMax - 32f, r.width - 24f, 22f);
            UI.Fill(bar, new Color(1f, 1f, 1f, 0.10f));
            UI.Fill(new Rect(bar.x, bar.y, bar.width * ready, bar.height), can ? UI.Alpha(Gold, 0.9f) : new Color(1f, 1f, 1f, 0.20f));
            UI.Text(new Rect(bar.x + 8f, bar.y, bar.width - 16f, bar.height), Specials[q], 15, can ? UI.Ink : Color.white, TextAnchor.MiddleLeft, true, can ? 0 : 1);
            UI.Text(new Rect(bar.x + 8f, bar.y, bar.width - 16f, bar.height), can ? picked ? SpecialKey(p) : "" : u.Wait > 0f ? Mathf.CeilToInt(u.Wait).ToString() : "", 15, can ? UI.Ink : UI.Muted, TextAnchor.MiddleRight, true, can ? 0 : 1);
        }

        /// <summary>How many more are in the shoebox.</summary>
        static void Box(ToyState s, Rect v, int p)
        {
            var at = Cards(v);
            var r = new Rect(at.x - BoxWide - CardGap, at.y, BoxWide, CardHigh);
            UI.Panel(r, Ink);
            bool low = s.Reserve[p] <= 5;
            UI.Text(new Rect(r.x, r.y + 10f, r.width, 48f), s.Reserve[p].ToString(), 38, low ? Color.Lerp(Red, Color.white, 0.4f * UI.Pulse(5f)) : Paper, TextAnchor.MiddleCenter, true, 1);
            UI.Text(new Rect(r.x, r.y + 58f, r.width, 20f), "IN YOUR", 14, UI.Muted, TextAnchor.MiddleCenter, true, 1);
            UI.Text(new Rect(r.x, r.y + 76f, r.width, 20f), "SHOEBOX", 14, UI.Muted, TextAnchor.MiddleCenter, true, 1);
        }
    }
}
