using Lunar.Sim;
using UnityEngine;

namespace Lunar
{
    /// <summary>What both have, how far they are, how long there is left, and what somebody in a lander or on foot has to know.</summary>
    public sealed class LunarHud
    {
        readonly float[] pop = new float[2], shown = new float[2];
        string news = ""; float newsT = 9f, newsFor; Color newsHue;
        float now, card = 99f, fuel, bag, cargo, ended;

        public void Reset(Game g) { pop[0] = pop[1] = 0f; newsT = 9f; newsFor = 0f; card = 99f; ended = 0f; bag = cargo = 0f; fuel = 100f; for (int p = 0; p < 2; p++) shown[p] = g.Points(p); }

        void News(string text, Color hue, float lasts = 2.6f) { news = text; newsHue = hue; newsT = 0f; newsFor = lasts; }

        static Color Hue(int p) => p == 0 ? LunarPaper.Red : LunarPaper.Blue;
        static string Player(int p, int me) => me < 0 ? Make.PlayerName(p) : p == me ? "You" : "Rival";

        /// <summary>me: who sits here, or -1.</summary>
        public void Happen(Game g, Sim.Event e, int me)
        {
            bool mine = e.Who == me;
            string who = Player(e.Who, me);
            switch (e.Kind)
            {
                case Ev.Down: pop[e.Who] = 1f; if (mine) card = 0f; else News(who + " landed" + (e.N >= 85 ? " like a feather!" : e.N >= 50 ? "" : " with a bump"), Hue(e.Who)); break;
                case Ev.Crash: pop[e.Who] = 1f; if (mine) { card = 0f; News("It fell to bits! Get the tape", Hue(e.Who), 3f); } else News(who + " crashed!", Hue(e.Who)); break;
                case Ev.Dug: pop[e.Who] = 0.7f; break;
                case Ev.Full: if (mine) News("Your bag is full. Empty it at your lander", LunarPaper.Ink); break;
                case Ev.Stowed: if (mine) News("Stored! Get more, or take off", LunarPaper.Green); break;
                case Ev.Fuel: News(mine ? "+" + e.N + " % fuel! You can lift more now" : who + " got more fuel", mine ? LunarPaper.Green : Hue(e.Who)); break;
                case Ev.Flag: pop[e.Who] = 1f; News((mine ? "Your flag is" : who + "'s flag is") + " on the hill", Hue(e.Who)); break;
                case Ev.Bump: News(mine ? "You knocked them over!" : me < 0 ? who + " knocked the other one over!" : "You got knocked over!", Hue(e.Who)); break;
                case Ev.Lift: if (!mine) News(who + " took off!", Hue(e.Who)); else if (Game.Needs(g.Cargo(me)) > g.Tank(me)) News("Too heavy for your fuel! " + Controls.Say("[Q]", "[B]").Trim('[', ']') + " drops a sample", LunarPaper.Red, 3.4f); else newsFor = 0f; break;
                case Ev.Fell: News(mine ? "You fell back down and lost your heaviest sample" : who + " fell back down!", Hue(e.Who), 3f); break;
                case Ev.Dry: if (mine) News("Out of fuel!", LunarPaper.Red); break;
                case Ev.Home: pop[e.Who] = 1f; if (e.N == 1) News(mine ? "You're home first!" : who + " is home! " + Mathf.RoundToInt(Rules.LastCall) + " seconds left at most", Hue(e.Who), 3.4f); break;
                case Ev.Hurry: News(Mathf.RoundToInt(Rules.HurryLeft) + " seconds! Samples only count at home", LunarPaper.Red, 3f); break;
            }
        }

        public void Tick(Game g, int me, float dt)
        {
            now += dt; newsT += dt; card += dt;
            if (g.Over) ended += dt;
            float k = 1f - Mathf.Exp(-10f * dt);
            for (int p = 0; p < 2; p++) { pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * 2.2f); shown[p] = Mathf.Abs(shown[p] - g.Points(p)) < 0.6f ? g.Points(p) : Mathf.Lerp(shown[p], g.Points(p), k); }
            if (me < 0) return;
            fuel = Mathf.Lerp(fuel, g.P[me].Landed ? g.Tank(me) : g.P[me].Fuel, k); bag = Mathf.Lerp(bag, g.Kilos(me), k); cargo = Mathf.Lerp(cargo, g.Stored(me), k);
        }

        public void Draw(Game g, LunarView view, int me, bool open)
        {
            float w = UI.W;
            if (!g.Over) { Tags(g, view, me, open); Words(view); }
            Score(g, me, w);
            Steps(g, me, w);
            if (me >= 0 && !g.Over)
            {
                var self = g.P[me];
                if (self.Flies || self.Stage == Stage.Fell) Heights(g, me);
                Dials(g, me);
                Moves(self, w);
                Landing(self, w);
            }
            if (newsT < newsFor && news != "" && !g.Over)
            {
                float a = Mathf.Clamp01((newsFor - newsT) * 4f), s = Mathf.Lerp(0.8f, 1f, Mathf.Clamp01(newsT * 8f));
                int size = Mathf.RoundToInt(34f * s);
                float across = LunarPaper.Wide(news, size, false) + 90f;
                LunarPaper.Tape(new Rect(w / 2f - across * 0.5f, 186f, across, 62f), 0.7f, a);
                LunarPaper.Write(news, new Vector2(w / 2f, 217f), size, LunarPaper.Thin(newsHue, a), false, 0, 0.7f);
            }
            if (g.Over) End(g, me, w);
        }

        /// <summary>In the top corners. The arena's own board is between them.</summary>
        void Score(Game g, int me, float w)
        {
            float wide = Mathf.Min(300f, w / 2f - 310f - 60f);
            for (int side = 0; side < 2; side++)
            {
                int p = me == 1 ? 1 - side : side; // yours is on the left
                float big = 7f * pop[p], x = side == 0 ? 44f : w - 44f - wide, turn = side == 0 ? -1.6f : 1.4f;
                LunarPaper.Tape(new Rect(x - big, 40f - big, wide + big * 2f, 88f + big * 2f), turn);
                string name = Player(p, me), points = Mathf.RoundToInt(shown[p]).ToString();
                int worth = g.P[p].Stage == Stage.Home ? 0 : g.Worth(p);
                string more = worth > 0 ? "+" + worth : "";
                int size = 48; float a, b, c;
                do { size--; a = LunarPaper.Wide(name, size * 3 / 4); b = LunarPaper.Wide(points, size); c = more == "" ? 0f : LunarPaper.Wide(more, size * 6 / 10, false) + 12f; } while (size > 16 && a + b + c + 20f > wide - 44f);
                float from = x + (wide - a - b - c - 20f) * 0.5f, mid = 84f;
                LunarPaper.Write(name, new Vector2(from, mid), size * 3 / 4, Hue(p), true, -1, turn);
                LunarPaper.Write(points, new Vector2(from + a + 20f, mid), size, LunarPaper.Ink, true, -1, turn);
                if (more != "") LunarPaper.Write(more, new Vector2(from + a + b + 32f, mid + 3f), size * 6 / 10, LunarPaper.Faint, false, -1, turn);
            }
        }

        static readonly string[] steps = { "Land", "Collect", "Take off" };

        /// <summary>Below the arena's board: what is done, what is next, and the clock.</summary>
        void Steps(Game g, int me, float w)
        {
            int who = Mathf.Max(0, me), at = g.P[who].Stage <= Stage.Tape ? 0 : g.P[who].Stage < Stage.Lift ? 1 : g.P[who].Stage < Stage.Home ? 2 : 3;
            int left = Mathf.CeilToInt(g.Left);
            string clock = left / 60 + ":" + (left % 60).ToString("00");
            const float high = 72f, wide = 620f;
            float x = w / 2f - wide * 0.5f, mid = 94f + high * 0.5f;
            LunarPaper.Tape(new Rect(x, 94f, wide, high), 0.3f);
            if (me < 0) LunarPaper.Write(Make.PlayerName(0) + " against " + Make.PlayerName(1), new Vector2(x + 220f, mid), 32, LunarPaper.Ink, false);
            else
                for (int i = 0; i < 3; i++)
                {
                    float c = x + (i == 0 ? 82f : i == 1 ? 208f : 366f), half = LunarPaper.Wide(steps[i], 30, i == at) * 0.5f;
                    LunarPaper.Write(steps[i], new Vector2(c, mid), 30, i == at ? LunarPaper.Ink : LunarPaper.Faint, i == at);
                    if (i == at) LunarPaper.Oval(new Rect(c - half - 18f, mid - 29f, half * 2f + 36f, 58f), LunarPaper.Red, -1f);
                    else if (i < at) LunarPaper.Line(new Vector2(c - half - 6f, mid + 2f), new Vector2(c + half + 6f, mid - 2f), 4f, LunarPaper.Ink);
                }
            bool hurry = g.Left <= Rules.HurryLeft && !g.Over;
            LunarPaper.Write(clock, new Vector2(x + wide - 78f, mid), hurry ? 40 + Mathf.RoundToInt(5f * Mathf.Max(0f, Mathf.Sin(now * 9f))) : 40, hurry ? LunarPaper.Red : LunarPaper.Ink);
        }

        /// <summary>How high both of them are, between the ground and the hoop.</summary>
        void Heights(Game g, int me)
        {
            var r = new Rect(44f, 168f, 176f, 640f);
            LunarPaper.Board(r, -0.8f);
            float x = r.x + 46f, top = r.y + 92f, low = r.yMax - 92f;
            bool up = g.P[me].Stage != Stage.Land;
            LunarPaper.Write(up ? "Hoop" : "Space", new Vector2(r.x + r.width * 0.5f, r.y + 48f), 30, LunarPaper.Ink);
            LunarPaper.Write("Ground", new Vector2(r.x + r.width * 0.5f, r.yMax - 44f), 30, LunarPaper.Ink);
            LunarPaper.Line(new Vector2(x, top), new Vector2(x, low), 9f, LunarPaper.Ink);
            for (int k = 0; k < 2; k++)
            {
                int p = k == 0 ? 1 - me : me;
                var him = g.P[p];
                float high = him.Flies || him.Stage == Stage.Home ? g.High(p) : 0f, y = Mathf.Lerp(low, top, Mathf.Clamp01(high / (up ? Rules.HoopHigh : Rules.StartHigh)));
                UI.Circle(new Vector2(x, y), 17f, new Color(0.96f, 0.95f, 0.91f)); UI.Circle(new Vector2(x, y), 12.5f, Hue(p));
                if (p == me) LunarPaper.Write(Mathf.RoundToInt(high) + " m", new Vector2(x + 27f, y), 28, LunarPaper.Ink, true, -1);
                else if (Mathf.Abs(y - Mathf.Lerp(low, top, Mathf.Clamp01(g.High(me) / (up ? Rules.HoopHigh : Rules.StartHigh)))) > 30f) LunarPaper.Write("Rival", new Vector2(x + 27f, y), 26, LunarPaper.Ink, false, -1);
            }
        }

        static Color Fine(float v, float good, float bad) => v < good ? LunarPaper.Green : v < bad ? LunarPaper.Orange : LunarPaper.Red;

        /// <summary>Kilos at which the lander's dials are full: about what a tank with both fuel cans lifts.</summary>
        const float Full = 40f;

        void Dials(Game g, int me)
        {
            var self = g.P[me];
            const float r = 92f, y = 962f;
            Vector2 a = new Vector2(138f, y), b = new Vector2(342f, y), c = new Vector2(546f, y), d = new Vector2(750f, y);
            string left = Mathf.RoundToInt(fuel) + " %";
            if (self.Stage == Stage.Land)
            {
                float fall = Mathf.Max(0f, -self.Vel.y), slide = new Vector2(self.Vel.x, self.Vel.z).magnitude;
                LunarPaper.Dial(a, r, fall / 8f, Fine(fall, 1.6f, 3f), "Falling", fall.ToString("0.0") + " m/s", fall < 3f ? LunarPaper.Ink : LunarPaper.Red);
                LunarPaper.Dial(b, r, slide / 6f, Fine(slide, 1f, 2.2f), "Sideways", slide.ToString("0.0") + " m/s", slide < 2.2f ? LunarPaper.Ink : LunarPaper.Red);
                LunarPaper.Dial(c, r, fuel / 100f, fuel < 25f ? LunarPaper.Red : LunarPaper.Orange, "Fuel", left, LunarPaper.Ink);
                return;
            }
            // Everything is in the lander by then
            if (self.Split)
            {
                float climb = self.Vel.y;
                LunarPaper.Dial(a, r, Mathf.Abs(climb) / 13f, climb < -0.5f ? LunarPaper.Red : LunarPaper.Green, climb < -0.5f ? "Falling" : "Climbing", Mathf.Abs(climb).ToString("0.0") + " m/s", climb < -0.5f ? LunarPaper.Red : LunarPaper.Ink);
                LunarPaper.Dial(b, r, cargo / Full, LunarPaper.Pink, "Samples", g.Stored(me) + " kg", LunarPaper.Ink);
                LunarPaper.Dial(c, r, fuel / 100f, fuel < 15f ? LunarPaper.Red : LunarPaper.Orange, "Fuel", left, LunarPaper.Ink);
                return;
            }
            // Red: with what they have in the bag as well it's more than the tank lifts
            int lifts = Game.Lifts(g.Tank(me));
            bool heavy = g.Cargo(me) > lifts;
            Color warn = heavy ? LunarPaper.Red : LunarPaper.Ink;
            LunarPaper.Dial(a, r, lifts / Full, heavy ? LunarPaper.Red : LunarPaper.Green, "Can lift", lifts + " kg", warn);
            LunarPaper.Dial(b, r, cargo / Full, heavy ? LunarPaper.Red : LunarPaper.Pink, "Stored", g.Stored(me) + " kg", warn);
            LunarPaper.Dial(d, r, bag / Rules.Bag, LunarPaper.Pink, "Bag", g.Kilos(me) + " / " + Rules.Bag + " kg", LunarPaper.Ink);
            LunarPaper.Dial(c, r, fuel / 100f, fuel < 15f ? LunarPaper.Red : LunarPaper.Orange, "Fuel", left, LunarPaper.Ink);
        }

        static readonly string[] says = new string[4];

        /// <summary>At the bottom right: which key does what.</summary>
        static void Moves(Racer self, float w)
        {
            int n = 0;
            if (self.Flies || self.Stage == Stage.Fell)
            {
                if (self.Split) says[n++] = Controls.Say("[Q]", "[B]") + " Drop sample";
                says[n++] = Controls.Say("[WASD]", "[Left stick]") + " Steer";
                says[n++] = "Hold " + Controls.Say("[Shift]", "[LT]") + " Soft burn";
                says[n++] = "Hold " + Controls.Say("[Space]", "[A]") + " Burn";
            }
            else if (self.Stage == Stage.Home || self.Stage == Stage.Tape) return;
            else
            {
                says[n++] = Controls.Say("[Q]", "[B]") + " Drop sample";
                says[n++] = "Hold " + Controls.Say("[E]", "[X]") + " Dig, store, climb in";
                says[n++] = Controls.Say("[Space]", "[A]") + " Hop";
            }
            for (int i = 0; i < n; i++)
            {
                float wide = LunarPaper.KeysWide(says[i], 29) + 52f, y = 1040f - (n - i) * 64f, turn = i % 2 == 0 ? -0.9f : 0.8f;
                LunarPaper.Tape(new Rect(w - 44f - wide, y, wide, 54f), turn);
                LunarPaper.Keys(says[i], new Vector2(w - 44f - wide * 0.5f, y + 27f), 29);
            }
        }

        /// <summary>How the landing was.</summary>
        void Landing(Racer self, float w)
        {
            if (card > 4.6f) return;
            float a = Mathf.Clamp01((4.6f - card) * 3f), come = 1f - Mathf.Clamp01(card * 5f);
            var r = new Rect(w - 44f - 430f + 60f * come, 190f, 430f, 262f);
            LunarPaper.Page(r, -1.2f, a * (1f - come));
            LunarPaper.Write(self.Wreck ? "Crash landing" : self.Smooth >= 90 ? "Perfect landing!" : self.Smooth >= 65 ? "Soft landing" : self.Smooth >= 30 ? "Bumpy landing" : "Hard landing", new Vector2(r.x + 230f, r.y + 48f), 36, LunarPaper.Thin(self.Wreck ? LunarPaper.Red : LunarPaper.Ink, a));
            string[] names = { "How soft", "Fuel left", "On target" };
            int[] points = { self.Smooth, self.Gas, self.Ring };
            for (int i = 0; i < 3; i++)
            {
                float on = Mathf.Clamp01((card - 0.35f - i * 0.35f) * 6f) * a, y = r.y + 104f + i * 50f;
                LunarPaper.Write(names[i], new Vector2(r.x + 62f, y), 34, LunarPaper.Thin(LunarPaper.Ink, on), false, -1);
                LunarPaper.Write("+" + points[i], new Vector2(r.xMax - 42f, y), 38, LunarPaper.Thin(points[i] > 0 ? LunarPaper.Green : LunarPaper.Red, on), true, 1);
            }
        }

        // ---------------------------------------------------------------- over the moon

        static void Tag(string say, Vector2 spot, int size, float a = 1f, float turn = -0.8f, bool stalk = true)
        {
            float wide = LunarPaper.KeysWide(say, size) + size * 1.6f, high = size * 1.75f;
            spot.x = Mathf.Clamp(spot.x, wide * 0.5f + 10f, UI.W - wide * 0.5f - 10f);
            if (stalk) LunarPaper.Line(new Vector2(spot.x, spot.y - 4f), new Vector2(spot.x, spot.y + size * 0.9f), 2.5f, LunarPaper.Thin(new Color(0.93f, 0.87f, 0.70f), a * 0.8f));
            LunarPaper.Tape(new Rect(spot.x - wide * 0.5f, spot.y - high, wide, high), turn, a);
            LunarPaper.Keys(say, new Vector2(spot.x, spot.y - high * 0.5f), size, a);
        }

        /// <summary>Where they have to go. It stays on the screen, with an arrow if the place itself is not.</summary>
        static void Way(LunarView view, Vector3 to, string name, float far)
        {
            var s = view.Eye.Spot(to);
            float w = UI.W;
            string say = name + " " + Mathf.RoundToInt(far) + " m";
            if (s.z > 0f && s.x > 60f && s.x < w - 60f && s.y > 262f && s.y < 790f) { Tag(say, new Vector2(s.x, s.y), 26); return; }
            var mid = new Vector2(w * 0.5f, 520f);
            var way = (new Vector2(s.x, s.y) - mid) * (s.z > 0f ? 1f : -1f);
            if (way.sqrMagnitude < 1f) way = Vector2.up;
            way = way.normalized;
            // On an ellipse round the middle, clear of what is in the corners
            var at = mid + new Vector2(way.x * (w * 0.5f - 300f), way.y * 235f);
            Tag(say, at + new Vector2(0f, 23f), 26, 1f, 0f, false);
            var tip = at + way * 78f + new Vector2(way.x * LunarPaper.KeysWide(say, 26) * 0.42f, 0f);
            var side = new Vector2(-way.y, way.x);
            var hue = new Color(0.93f, 0.87f, 0.70f);
            LunarPaper.Line(tip, tip - way * 26f + side * 20f, 9f, hue); LunarPaper.Line(tip, tip - way * 26f - side * 20f, 9f, hue);
        }

        void Tags(Game g, LunarView view, int me, bool open)
        {
            // The other one
            for (int p = 0; p < 2; p++)
            {
                if (p == view.Star) continue;
                var him = g.P[p];
                bool walks = view.Out(p);
                var s = view.Eye.Spot(walks ? view.Head(p) : view.Lander(p) + Vector3.up * 4f);
                if (s.z < 0.5f || s.x < 0f || s.x > UI.W) continue;
                string name = Player(p, me);
                int size = Mathf.RoundToInt(Mathf.Lerp(30f, 20f, Mathf.InverseLerp(8f, 45f, s.z)));
                float wide = LunarPaper.Wide(name, size) + size * 1.5f;
                LunarPaper.Tape(new Rect(s.x - wide * 0.5f, s.y - size * 1.8f, wide, size * 1.7f), 1.2f);
                LunarPaper.Write(name, new Vector2(s.x, s.y - size * 0.95f), size, Hue(p));
            }
            if (me < 0) return;
            var self = g.P[me];
            switch (self.Stage)
            {
                case Stage.Land:
                {
                    var pad = Luna.Pads[me];
                    float off = (self.Flat - pad).magnitude;
                    if (off > Rules.RingRadius[0]) Way(view, LunarView.On(pad, 0.4f), "Land here", off);
                    break;
                }
                case Stage.Lift: Way(view, g.Hoops[me] + Vector3.up * 0.3f, "Hoop", (g.Hoops[me] - self.Pos).magnitude); break;
                case Stage.Foot: case Stage.Dig: case Stage.Plant: case Stage.Stow: Near(g, view, me, open); break;
            }
        }

        void Near(Game g, LunarView view, int me, bool open)
        {
            var self = g.P[me];
            string use = "Hold " + Controls.Say("[E]", "[X]") + " ";
            int near = g.Nearest(me);
            bool ladder = g.AtLadder(me), fits = near >= 0 && g.Fits(me, near), hill = near < 0 && g.AtHill(me);
            // What they are busy with
            if (self.Stage != Stage.Foot)
            {
                var head = view.Eye.Spot(view.Head(me));
                float part = Mathf.Clamp01(self.T / g.Takes(me));
                LunarPaper.Tape(new Rect(head.x - 74f, head.y - 34f, 148f, 34f), -0.8f);
                LunarPaper.Line(new Vector2(head.x - 58f, head.y - 17f), new Vector2(head.x + 58f, head.y - 17f), 12f, LunarPaper.Track);
                LunarPaper.Line(new Vector2(head.x - 58f, head.y - 17f), new Vector2(head.x - 58f + 116f * part, head.y - 17f), 12f, Hue(me));
            }
            for (int i = 0; i < g.Samples.Length; i++)
            {
                if (g.Samples[i].By >= 0 || self.Digs == i) continue;
                float far = (g.Samples[i].Pos - self.Flat).magnitude;
                if (far > 15f && i != near) continue;
                var s = view.Eye.Spot(LunarView.On(g.Samples[i].Pos, 1.05f));
                if (s.z < 0.6f || s.x < 0f || s.x > UI.W || s.y < 250f || s.y > 1000f) continue;
                var what = Luna.Stuffs[(int)g.Samples[i].Kind];
                string say = (g.Samples[i].Kind == Kind.Fuel ? "+" + Mathf.RoundToInt(Rules.Can) + " % fuel  " : "+" + what.Points + "  ") + what.Kilos + " kg";
                if (i == near && open) say = fits ? use + what.Name + " " + say : what.Name + " " + what.Kilos + " kg: bag too full";
                Tag(say, s, i == near ? 28 : Mathf.RoundToInt(Mathf.Lerp(25f, 17f, far / 15f)), i == near ? 1f : Mathf.Clamp01((15f - far) / 3f));
            }
            if (self.Stage != Stage.Foot) return;
            if (hill && open) { Tag(use + "Plant flag +" + Rules.Flag, view.Eye.Spot(LunarView.On(Luna.Hill, 1.6f)), 28); return; }
            if (g.Flagged < 0)
            {
                var s = view.Eye.Spot(LunarView.On(Luna.Hill, 2.2f));
                if (s.z > 1f && s.x > 0f && s.x < UI.W && s.y > 250f) Tag("First flag +" + Rules.Flag, s, 22);
            }
            float home = (self.Flat - self.Site).magnitude;
            if (ladder) { if (!fits && open && (g.Many(me) > 0 || g.Cargo(me) > 0 || g.Left < Rules.LastCall)) { var s = view.Eye.Spot(LunarView.On(self.Site + (self.Flat - self.Site).normalized * 2f, 3.6f)); Tag(use + (g.Many(me) == 0 ? "Climb in and take off" : g.Cans(me) == 0 ? "Store samples" : g.Many(me) == g.Cans(me) ? "Fill your tank" : "Store samples and fuel"), s.z > 0.5f ? new Vector2(s.x, Mathf.Clamp(s.y, 330f, 800f)) : new Vector2(UI.W * 0.5f, 700f), 28); } }
            else Way(view, LunarView.On(self.Site, 7.2f), "Your lander", home);
        }

        static void Words(LunarView view)
        {
            foreach (var word in view.Words)
            {
                float a = Mathf.Clamp01((word.Lasts - word.T) * 5f), grown = word.T < 0.12f ? Mathf.Lerp(0.4f, 1.15f, word.T / 0.12f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((word.T - 0.12f) * 10f));
                var at = view.Eye.Spot(word.At);
                if (at.z < 0.5f) continue;
                int size = Mathf.Max(8, Mathf.RoundToInt(38f * word.Size * grown));
                float wide = LunarPaper.Wide(word.Text, size) + size * 1.3f;
                var mid = new Vector2(at.x, Mathf.Max(at.y - 40f * word.T, 290f));
                LunarPaper.Tape(new Rect(mid.x - wide * 0.5f, mid.y - size * 0.85f, wide, size * 1.7f), -2.5f, a);
                LunarPaper.Write(word.Text, mid, size, LunarPaper.Thin(word.Hue == 1 ? LunarPaper.Red : word.Hue == 2 ? LunarPaper.Blue : word.Hue == 3 ? LunarPaper.Green : LunarPaper.Ink, a), true, 0, -2.5f);
            }
        }

        // ---------------------------------------------------------------- the end

        static readonly string[] rows = { "Soft landing", "Fuel left", "On target", "First flag", "First home", "Samples" };
        static int Of(Game g, int p, int row)
        {
            var u = g.P[p];
            switch (row) { case 0: return u.Smooth; case 1: return u.Gas; case 2: return u.Ring; case 3: return u.Flag; case 4: return u.First; default: return u.Stage == Stage.Home ? g.Worth(p) : 0; }
        }

        void End(Game g, int me, float w)
        {
            float come = 1f - Mathf.Clamp01(ended * 4f), a = 1f - come;
            int first = me == 1 ? 1 : 0;
            var r = new Rect(Mathf.Max(24f, w * 0.5f - 790f), 206f + 60f * come, 700f, 600f);
            LunarPaper.Page(r, -0.8f, a);
            string end = g.Winner < 0 ? "A draw!" : me < 0 ? Make.PlayerName(g.Winner) + " wins the race!" : g.Winner == me ? "You win the race!" : "Your rival wins";
            LunarPaper.Write(end, new Vector2(r.center.x + 20f, r.y + 62f), 52, LunarPaper.Thin(g.Winner < 0 ? LunarPaper.Ink : Hue(g.Winner), a));
            float left = r.x + 88f, one = r.x + 450f, two = r.x + 610f, y = r.y + 138f;
            LunarPaper.Write(Player(first, me), new Vector2(one, y), 32, LunarPaper.Thin(Hue(first), a)); LunarPaper.Write(Player(1 - first, me), new Vector2(two, y), 32, LunarPaper.Thin(Hue(1 - first), a));
            for (int i = 0; i < rows.Length; i++)
            {
                float on = Mathf.Clamp01((ended - 0.3f - i * 0.16f) * 6f);
                y = r.y + 190f + i * 51f;
                LunarPaper.Write(rows[i], new Vector2(left, y), 34, LunarPaper.Thin(LunarPaper.Ink, on), false, -1);
                LunarPaper.Write(Of(g, first, i).ToString(), new Vector2(one, y), 32, LunarPaper.Thin(LunarPaper.Ink, on)); LunarPaper.Write(Of(g, 1 - first, i).ToString(), new Vector2(two, y), 32, LunarPaper.Thin(LunarPaper.Ink, on));
            }
            float all = Mathf.Clamp01((ended - 1.4f) * 6f);
            LunarPaper.Line(new Vector2(left, r.y + 494f), new Vector2(two + 60f, r.y + 490f), 5f, LunarPaper.Thin(LunarPaper.Ink, all));
            LunarPaper.Write("Points", new Vector2(left, r.y + 534f), 40, LunarPaper.Thin(LunarPaper.Ink, all), true, -1);
            LunarPaper.Write(g.Points(first).ToString(), new Vector2(one, r.y + 534f), 46, LunarPaper.Thin(Hue(first), all)); LunarPaper.Write(g.Points(1 - first).ToString(), new Vector2(two, r.y + 534f), 46, LunarPaper.Thin(Hue(1 - first), all));
        }
    }
}
