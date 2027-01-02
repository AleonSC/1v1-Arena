using Robbers.Sim;
using UnityEngine;

namespace Robbers
{
    /// <summary>What both have in the car, how long it is until the owner comes home, your tricks, what things are worth, and all the noise.</summary>
    public sealed class RobbersHud
    {
        static readonly string[] shapes = { "trick0", "trick1", "trick2", "trick3" }, icons = { "vase", "phone", "light", "tip" }, keys = { "Hold [Click]", "[1]", "[2]", "[3]" }, pads = { "Hold [RT]", "[LB]", "[RB]", "[Y]" }, names = { "Throw", "Phone", "Lights", "Tip-off" };
        static readonly Color[] papers = { RobbersPaper.Amber, RobbersPaper.Pink, RobbersPaper.Lime, RobbersPaper.Mint };

        readonly float[] shown = new float[2], pop = new float[2], jump = new float[4];
        readonly int[] had = new int[4];
        string news = ""; float newsT = 9f, newsFor; Color newsHue;
        float now, full;

        public void Reset(Game g) { for (int p = 0; p < 2; p++) { shown[p] = g.P[p].Banked; pop[p] = 0f; } newsT = 9f; newsFor = 0f; full = 9f; for (int i = 0; i < 4; i++) had[i] = -1; }

        void News(string text, Color hue, float lasts = 2.2f) { news = text; newsHue = hue; newsT = 0f; newsFor = lasts; }

        /// <summary>me: who sits here, or -1.</summary>
        public void Happen(Game g, Sim.Event e, int me)
        {
            bool mine = e.Who == me;
            string piece = e.N >= 0 && e.N < House.Pieces.Length ? Name(House.Pieces[e.N].Kind) : "";
            switch (e.Kind)
            {
                case Ev.Bank: pop[e.Who] = 1f; if (e.N == House.Prize) News(mine ? "The diamond is yours!" : Player(e.Who) + " got away with the diamond!", Hue(e.Who), 3f); break;
                case Ev.Take: if (e.N == House.Prize) News(mine ? "You have the diamond! Run!" : Player(e.Who) + " has the diamond!", RobbersPaper.Yellow, 3f); break;
                case Ev.Full: if (mine) { full = 0f; News(House.Pieces[Mathf.Clamp(e.N, 0, House.Pieces.Length - 1)].Big ? "Your arms are full" : "Your sack is full", RobbersPaper.Paper, 1.6f); } break;
                case Ev.Alarm: News("Alarm! Every guard is coming", RobbersPaper.Orange); break;
                case Ev.Open: News(mine ? "The vault is open. Mind the beams!" : "The vault is open!", RobbersPaper.Yellow); break;
                case Ev.Pocket: News(mine ? "Pinched: " + piece : me == 1 - e.Who || me < 0 ? "Somebody pinched your " + piece + "!" : "", mine ? RobbersPaper.Mint : RobbersPaper.Orange); break;
                case Ev.Caught: if (mine) News("Caught! You dropped it all", RobbersPaper.Orange); break;
                case Ev.No: if (mine) Refuse(e.N); break;
                case Ev.Tip: if (!mine && me >= 0) News("They called the guards on you!", RobbersPaper.Orange); break;
                case Ev.Hurry: News("The owner is nearly home!", RobbersPaper.Yellow, 3f); break;
            }
        }

        /// <summary>Why nothing came of a trick. That none are left is on its card already.</summary>
        void Refuse(int n)
        {
            var (trick, why) = Game.Refused(n);
            string say = why == Why.Outside ? "They're not in the house" : why == Why.NoPhone ? "There's no phone in the vault" : why == Why.Caught ? "The guards already have them"
                : why == Why.Already ? trick == 1 ? "Their phone is already ringing" : "Their lights are already on" : "";
            if (say != "") News(say, RobbersPaper.Paper, 1.6f);
        }

        static string Player(int p) => Make.PlayerName(p);
        static Color Hue(int p) => p == 0 ? RobbersPaper.Red : RobbersPaper.Blue;
        static string Name(Kind k)
        {
            switch (k)
            {
                case Kind.Bottle: return "rare wine";
                case Kind.Candle: return "candlestick";
                case Kind.Book: return "first edition";
                case Kind.Egg: return "jewelled egg";
                case Kind.Gold: return "gold bars";
                case Kind.Clock: return "grandfather clock";
                case Kind.Painting: return "masterpiece";
                case Kind.Silver: return "silverware";
                default: return k.ToString().ToLowerInvariant();
            }
        }

        public void Tick(Game g, int me, float dt)
        {
            now += dt; newsT += dt; full += dt;
            for (int p = 0; p < 2; p++) { shown[p] = Mathf.MoveTowards(shown[p], g.P[p].Banked, Mathf.Max(1500f, Mathf.Abs(g.P[p].Banked - shown[p]) * 4f) * dt); pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * 2.5f); }
            for (int i = 0; i < 4; i++)
            {
                jump[i] = Mathf.MoveTowards(jump[i], 0f, dt * 3f);
                if (me < 0) continue;
                int n = Left(g.P[me], i);
                if (had[i] >= 0 && n != had[i]) jump[i] = 1f;
                had[i] = n;
            }
        }
        static int Left(Thief t, int i) => i == 0 ? t.Throws : i == 1 ? t.Phones : i == 2 ? t.Lights : t.Tips;

        static string Money(float v) => "$" + (Mathf.RoundToInt(v / 50f) * 50).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        public void Draw(Game g, RobbersView view, int me, bool open)
        {
            float w = UI.W;
            Tags(g, view, me, open);
            Words(g, view);
            if (me >= 0 && open && !g.Over) Car(g, view, me);

            // What's in the cars
            for (int p = 0; p < 2; p++)
            {
                var mid = new Vector2(p == 0 ? 196f : w - 196f, 82f);
                float big = 1f + 0.12f * pop[p];
                bool mine = p == me || me < 0 || g.Over;
                RobbersPaper.Cut(p == 0 ? "money0" : "money1", mid, 340f * big, 124f * big, Hue(p), 7f);
                RobbersPaper.Cut("sack", mid + new Vector2(-104f, 0f), 62f * big, 62f * big, p == 0 ? RobbersPaper.RedDark : RobbersPaper.BlueDark);
                RobbersPaper.Write(Money(shown[p]), mid + new Vector2(22f, -20f), Mathf.RoundToInt(39f * big), RobbersPaper.Paper);
                int sack = g.Carried(p);
                string rest = g.Over ? "in the car" : !mine ? sack > 0 ? "+ ?" : "in the car" : sack > 0 ? "+ " + Money(sack) + " in the sack" : "nothing in the sack";
                RobbersPaper.Write(rest, mid + new Vector2(22f, 15f), RobbersPaper.Fits(rest, 176f, 18), RobbersPaper.Cream);
                // How full it is
                if (p == me && !g.Over) { int load = Mathf.Min(Rules.Sack, g.Load(p)); for (int i = 0; i < Rules.Sack; i++) UI.Circle(mid + new Vector2(22f + (i - (Rules.Sack - 1) * 0.5f) * 17f, 36f), i < load ? 5.5f : 3.5f, i < load ? RobbersPaper.Cream : p == 0 ? RobbersPaper.RedDark : RobbersPaper.BlueDark); }
            }

            // The clock
            bool hurry = g.Left <= Rules.HurryLeft && !g.Over;
            float beat = hurry ? 1f + 0.06f * Mathf.Max(0f, Mathf.Sin(now * 9f)) : 1f;
            int left = Mathf.CeilToInt(g.Left);
            // Beside the arena's own board, if there is room between that and the money
            float gap = w / 2f - 366f - 310f;
            var dial = gap > 176f ? new Vector2(w / 2f + 310f + gap * 0.5f, 74f) : new Vector2(w / 2f, 152f);
            float fit = Mathf.Clamp(gap / 212f, 0.86f, 1f) * beat;
            RobbersPaper.Cut("clock", dial, 206f * fit, 162f * fit, hurry ? RobbersPaper.Orange : RobbersPaper.Amber, 5f, 3f * Mathf.Sin(now * 0.8f));
            RobbersPaper.Write(left / 60 + ":" + (left % 60).ToString("00"), dial + new Vector2(0f, -8f), Mathf.RoundToInt(45f * fit), RobbersPaper.Ink);
            RobbersPaper.Write(g.Over ? "owner's home" : "owner home", dial + new Vector2(0f, 27f), 15, RobbersPaper.Ink);

            // The tricks
            if (me >= 0 && !g.Over)
                for (int i = 0; i < 4; i++)
                {
                    int n = Left(g.P[me], i);
                    var mid = new Vector2(w / 2f + (i - 1.5f) * 156f, 1080f - 70f - 10f * jump[i]);
                    float dim = n > 0 ? 1f : 0.45f;
                    var paper = Color.Lerp(RobbersPaper.Ink, papers[i], n > 0 ? 1f : 0.35f);
                    RobbersPaper.Cut(shapes[i], mid, 146f, 110f, paper, 6f);
                    RobbersPaper.Cut(icons[i], mid + new Vector2(-27f, -13f), 50f, 50f, RobbersPaper.Thin(RobbersPaper.Ink, dim));
                    RobbersPaper.Write("x" + n, mid + new Vector2(27f, -13f), 28, RobbersPaper.Thin(RobbersPaper.Ink, dim));
                    RobbersPaper.Write(names[i], mid + new Vector2(0f, 24f), 20, RobbersPaper.Thin(RobbersPaper.Ink, dim));
                    string key = Controls.Say(keys[i], pads[i]);
                    RobbersPaper.Keys(key, mid + new Vector2(0f, -66f), RobbersPaper.KeysFit(key, 150f, 22), RobbersPaper.Thin(RobbersPaper.Paper, dim), 2.5f);
                }

            if (newsT < newsFor && news != "")
            {
                float s = Mathf.Clamp01(newsT * 8f), a = Mathf.Clamp01((newsFor - newsT) * 4f);
                RobbersPaper.Write(news, new Vector2(w / 2f, 122f), Mathf.RoundToInt(Mathf.Lerp(24f, 36f, s)), RobbersPaper.Thin(newsHue, a), 0, 4f, -1.5f);
            }
            if (!g.Over) return;
            string end = g.Winner < 0 ? "A tie! Nobody will believe it" : me < 0 ? Player(g.Winner) + " made off with more" : g.Winner == me ? "You made off with more!" : "They made off with more";
            RobbersPaper.Write(end, new Vector2(w / 2f, 560f), 66, g.Winner < 0 ? RobbersPaper.Paper : Hue(g.Winner), 0, 6f, -2f);
        }

        /// <summary>What it is worth, on whatever you are near enough to see.</summary>
        void Tags(Game g, RobbersView view, int me, bool open)
        {
            if (me < 0 || g.Over) return;
            var self = g.P[me];
            int near = self.Act == Act.Free && !self.Aiming ? g.Nearest(me) : -1;
            var here = view.Where(me);
            for (int i = 0; i < House.Pieces.Length; i++)
            {
                if (i == near || !view.Lies(i, out bool sees, out var high) || !sees) continue;
                float far = (new Vector2(high.x, high.z) - here).magnitude;
                float a = House.Pieces[i].Big || g.Worth[i] >= 1500 ? 1f : Mathf.InverseLerp(5.5f, 4f, far);
                if (a <= 0.02f) continue;
                RobbersPaper.Write(Money(g.Worth[i]), view.Eye.Spot(high), 17, RobbersPaper.Thin(RobbersPaper.Yellow, a), 0, 2.2f);
            }
            if (!open || self.Act != Act.Free || self.Aiming) return;

            // What the hand would do now
            string take = Controls.Say("[Space]", "[A]"), shove = Controls.Say("[E]", "[X]");
            string say = null, more = "";
            var at = view.Head(me) + Vector3.up * 0.55f;
            if (self.On == Thief.Dial) say = "Cracking... " + Mathf.RoundToInt(g.Crack * 100f) + "%";
            else if (g.Behind(me)) { say = take + " pick their pocket"; }
            else if (g.AtDial(me)) say = "Hold " + take + " to crack the vault";
            else if (near >= 0)
            {
                view.Lies(near, out _, out at);
                bool fits = g.Fits(me, near);
                say = Name(House.Pieces[near].Kind) + "  " + Money(g.Worth[near]);
                more = fits ? take + (House.Pieces[near].Big ? " carry it" : " take it") : House.Pieces[near].Big ? "arms are full" : "sack is full";
            }
            else if (view.Shown(1 - me) && (view.Where(1 - me) - here).magnitude < 1.6f && g.P[1 - me].Safe <= 0f && self.Rest <= 0f) say = shove + " shove!";
            if (say == null) return;
            var spot = view.Eye.Spot(at) + new Vector2(0f, -26f);
            float wide = Mathf.Max(RobbersPaper.KeysWide(say, 20), more == "" ? 0f : RobbersPaper.KeysWide(more, 17)) + 64f;
            RobbersPaper.Cut("tag", spot, wide, more == "" ? 52f : 78f, RobbersPaper.Paper, 4f);
            RobbersPaper.Keys(say, spot + new Vector2(0f, more == "" ? 0f : -14f), 20, RobbersPaper.Ink);
            if (more != "") RobbersPaper.Keys(more, spot + new Vector2(0f, 14f), 17, RobbersPaper.Rust);
        }

        /// <summary>Where to take it.</summary>
        void Car(Game g, RobbersView view, int me)
        {
            int sack = g.Carried(me);
            if (g.Time < 5f) RobbersPaper.Write("you", view.Eye.Spot(view.Head(me) + Vector3.up * 0.4f), 24, RobbersPaper.Paper, 0, 3.5f);
            if (g.Time > 9f && sack == 0) return;
            bool eager = sack >= 2500 || full < 4f || g.Left < Rules.HurryLeft || g.Load(me) >= Rules.Sack;
            if (g.Time > 9f && !eager) return;
            var car = House.Cars[me];
            var spot = view.Eye.Spot(new Vector3(car.x, 1.9f, car.y));
            spot.x = Mathf.Clamp(spot.x, 96f, UI.W - 96f);
            float hop = 10f * Mathf.Abs(Mathf.Sin(now * 4f));
            RobbersPaper.Cut("arrow", spot + new Vector2(0f, -36f - hop), 46f, 46f, Hue(me), 4f);
            RobbersPaper.Write("your car", spot + new Vector2(0f, -78f - hop), 20, RobbersPaper.Paper, 0, 3f);
        }

        void Words(Game g, RobbersView view)
        {
            foreach (var word in view.Words)
            {
                var at = view.Eye.Spot(word.At);
                float a = Mathf.Clamp01((word.Lasts - word.T) * 5f), grown = word.T < 0.12f ? Mathf.Lerp(0.4f, 1.15f, word.T / 0.12f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((word.T - 0.12f) * 10f));
                float size = word.Size * grown;
                if (!word.Star) { RobbersPaper.Write(word.Text, at + new Vector2(0f, -14f * word.T), Mathf.RoundToInt(30f * size), RobbersPaper.Thin(RobbersPaper.Amber, a), 0, 2f); continue; }
                float wide = Mathf.Max(196f * size, RobbersPaper.Wide(word.Text, Mathf.Max(8, Mathf.RoundToInt(32f * size))) * 1.5f);
                if (word.Hue == 2)
                {
                    float across = RobbersPaper.Wide(word.Text, 22) + 70f;
                    at.x = Mathf.Clamp(at.x, across * 0.5f, UI.W - across * 0.5f);
                    RobbersPaper.Cut("tag", at, across, 58f, RobbersPaper.Thin(RobbersPaper.Mint, a), 5f, -3f);
                    RobbersPaper.Write(word.Text, at, 22, RobbersPaper.Thin(RobbersPaper.Ink, a), 0, 0f, -3f);
                    continue;
                }
                float high = Mathf.Min(wide * 0.8f, 160f * size);
                at = new Vector2(Mathf.Clamp(at.x, wide * 0.5f, UI.W - wide * 0.5f), Mathf.Max(high * 0.5f, at.y - high * 0.5f)); // over their heads
                RobbersPaper.Cut(word.Hue == 1 ? "bang1" : "bang0", at, wide, high, RobbersPaper.Thin(RobbersPaper.Amber, a), 5f);
                RobbersPaper.Write(word.Text, at, Mathf.RoundToInt(32f * size), RobbersPaper.Thin(word.Hue == 1 ? RobbersPaper.Red : RobbersPaper.Ink, a), 0, word.Hue == 1 ? 2.5f : 0f, -8f);
            }
            for (int i = 0; i < Rules.Guards; i++)
            {
                var x = g.G[i];
                if (g.Over || !view.Shown(2 + i)) continue;
                var at = view.Eye.Spot(view.Head(2 + i) + Vector3.up * 0.45f);
                float pop = 1f + 0.5f * Mathf.Clamp01(1f - x.T * 5f);
                if (x.Mode == Mode.Sleep) for (int k = 0; k < 3; k++) { float u = Mathf.Repeat(now * 0.45f + k / 3f, 1f); RobbersPaper.Write("z", at + new Vector2(u * 44f, 14f - u * 48f), Mathf.RoundToInt(20f + 18f * u), RobbersPaper.Thin(RobbersPaper.Paper, Mathf.Clamp01((1f - u) * 4f)), 0, 3f, 12f); }
                else if (x.Mode == Mode.Chase) RobbersPaper.Write("!", at, Mathf.RoundToInt(66f * pop), RobbersPaper.Orange, 0, 5f, 10f);
                else if (x.Alert) RobbersPaper.Write("?", at, Mathf.RoundToInt(54f * pop), RobbersPaper.Yellow, 0, 4.5f, 8f);
                else
                {
                    // He's getting suspicious
                    float sure = Mathf.Max(x.Sure[0], x.Sure[1]);
                    if (sure > 0.05f) RobbersPaper.Write("?", at, Mathf.RoundToInt(20f + 34f * sure), RobbersPaper.Thin(RobbersPaper.Yellow, Mathf.Clamp01(sure * 3f)), 0, 3f, 8f);
                }
            }
        }
    }
}
