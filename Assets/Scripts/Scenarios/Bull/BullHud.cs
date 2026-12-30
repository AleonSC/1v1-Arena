using Bull.Sim;
using UnityEngine;

namespace Bull
{
    /// <summary>What the bull asks, and how it goes; how good your grip is, how angry the bull is, and everybody's seconds.</summary>
    public sealed class BullHud
    {
        static readonly string[] paces = { "Trot", "Buck", "Wild", "Fury" };
        // Four keys, on the keyboard and on a gamepad
        static readonly string[] keys = { "[E]", "[Shift]", "[Space]", "[F]" }, pads = { "[X]", "[LT]", "[A]", "[RT]" };

        float now, grip = 1f, anger, popped, angry, ended = 9f, lately, led = 9f;
        int how; // the last call ended: -1 missed, 1 good, 2 perfect
        Call last; bool lastMine;

        public void Reset(Match g) { grip = g.Grip; anger = 0f; popped = 0f; ended = led = 9f; }

        public void Happen(Match g, Sim.Event e, int me)
        {
            switch (e.Kind)
            {
                case Ev.Call: popped = 0f; ended = 9f; break;
                case Ev.Good: End(1); break;
                case Ev.Perfect: End(2); break;
                case Ev.Miss: End(-1); break;
                case Ev.Pace: angry = 1f; break;
                case Ev.Lead: led = 0f; break;
                case Ev.Mount: ended = led = 9f; break;
            }
        }
        void End(int what) { how = what; ended = 0f; }

        public void Tick(Match g, int me, float dt)
        {
            now += dt; popped += dt; ended += dt; led += dt;
            angry = Mathf.MoveTowards(angry, 0f, dt * 1.6f);
            grip = Mathf.Lerp(grip, g.Grip, 1f - Mathf.Exp(-11f * dt));
            float to = g.Phase == Phase.Ride ? Mathf.Clamp01(0.08f + 0.80f * Mathf.Min(1f, g.Ride / 15f) + 0.12f * Mathf.Clamp01((g.Ride - 15f) / 20f)) + 0.012f * Mathf.Sin(now * 19f) * (1 + g.Pace) : 0f;
            anger = Mathf.Lerp(anger, to, 1f - Mathf.Exp(-7f * dt));
            if (g.Call.On) { last = g.Call; lastMine = g.Rider == me; }
        }

        static Color Hue(int p) => p == 0 ? BullPaper.RedWord : BullPaper.BlueWord;
        static string Player(int p, int me) => me < 0 ? Make.PlayerName(p) : p == me ? "You" : "Rival";
        static string Num(float s) => s.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        /// <summary>What is on that key, without its brackets.</summary>
        static string Cap(int key) => Controls.Say(keys[key], pads[key]).Trim('[', ']');

        public void Draw(Match g, int me)
        {
            float w = UI.W, mid = w * 0.5f;
            int left = me == 1 ? 1 : 0; // yourself on the left
            if (g.Over) { Count(g, me, left, w); return; }

            // The two. The arena's own board is in the middle
            float wide = Mathf.Min(356f, mid - 310f - 60f - 24f), fit = wide / 356f;
            Seconds(g, me, left, new Rect(60f, 46f, wide, 122f), fit);
            Seconds(g, me, 1 - left, new Rect(w - 60f - wide, 46f, wide, 122f), fit);

            // Which try, and for how long, below that board
            var top = new Rect(mid - 250f, 100f, 500f, 78f);
            BullPaper.Plate(top, BullPaper.Paper);
            float x = top.x + 32f;
            for (int i = 0; i < Rules.Tries; i++)
            {
                bool on = i == g.Try;
                string say = "Try " + (i + 1);
                int size = on ? 34 : 29;
                BullPaper.Write(say, new Vector2(x, 139f), size, on ? BullPaper.Gold : BullPaper.Faint, -1, !on);
                x += BullPaper.Wide(say, size, !on) + 24f;
            }
            BullPaper.Write(Num(Mathf.Max(0f, g.Phase == Phase.Mount ? 0f : g.Seconds(g.Rider, g.Try))), new Vector2(top.xMax - 34f, 139f), 52, BullPaper.Paper, 1);

            if (g.Phase == Phase.Ride)
            {
                Dial(new Vector2(180f, 908f), "Grip", Mathf.RoundToInt(grip * 100f) + " %", grip, 0f, 0.25f, grip < 0.3f ? 1f + 0.03f * Mathf.Sin(now * 16f) : 1f);
                Dial(new Vector2(w - 180f, 908f), "Bull", paces[g.Pace], anger, 0.76f, 1f, 1f + 0.12f * angry);
                Asked(g, me, new Vector2(mid, 838f));
                if (led < 1.9f) Shout(mid, 232f, g.Rider == me ? "You are ahead!" : Player(g.Rider, me) + (me < 0 ? " is ahead!" : " is ahead of you!"), null, Hue(g.Rider), 40);
            }
            else if (g.Phase == Phase.Mount && g.PhaseT > 0.25f)
            {
                float best = g.Total(1 - g.Rider) - g.Total(g.Rider);
                string rest = "Try " + (g.Try + 1) + " of " + Rules.Tries + ". " + (g.Rider != g.First && g.Try == Rules.Tries - 1 ? best >= 0f ? Num(best + 0.1f) + " seconds win it." : "Ahead already." : g.Rider == me ? "Hold on tight." : me < 0 ? "" : "Watch and learn.");
                Shout(mid, 930f, g.Rider == me ? "You ride" : Player(g.Rider, me) + " rides", rest, Hue(g.Rider), 66);
            }
            else if (g.Phase == Phase.Down)
            {
                string next = g.Try == Rules.Tries - 1 && g.Rider != g.First ? "" : me < 0 ? " " + Player(1 - g.Rider, me) + " rides next." : g.Rider == me ? " The rival rides next." : " You ride next.";
                Shout(mid, 930f, g.Tamed ? "Tamed!" : "Thrown!", Num(g.Seconds(g.Rider, g.Try)) + " seconds, " + Num(g.Total(g.Rider)) + " in all." + next, BullPaper.Gold, 72);
            }
        }

        static void Seconds(Match g, int me, int p, Rect r, float fit)
        {
            BullPaper.Plate(r, g.Rider == p ? BullPaper.Gold : BullPaper.Paper);
            string name = Player(p, me), all = Num(g.Total(p));
            BullPaper.Write(name, new Vector2(r.x + 30f * fit, r.y + 44f), BullPaper.Fits(name, 170f * fit, 37), Hue(p), -1);
            BullPaper.Write(all, new Vector2(r.xMax - 30f * fit, r.y + 43f), BullPaper.Fits(all, 130f * fit, 50), BullPaper.Paper, 1);
            for (int i = 0; i < Rules.Tries; i++)
            {
                float s = g.Seconds(p, i);
                string say = s < 0f ? "Try " + (i + 1) : Num(s);
                BullPaper.Write(say, new Vector2(i == 0 ? r.x + 30f * fit : i == 1 ? r.center.x : r.xMax - 30f * fit, r.y + 90f), Mathf.RoundToInt(28f * Mathf.Min(1f, fit + 0.1f)), s < 0f ? BullPaper.Faint : BullPaper.Gold, i - 1, true);
            }
        }

        static void Shout(float mid, float y, string loud, string rest, Color c, int size)
        {
            float high = rest == null ? size * 1.7f : size * 1.45f + 62f, wide = Mathf.Max(BullPaper.Wide(loud, size), rest == null ? 0f : BullPaper.Wide(rest, 35, true)) + 104f;
            BullPaper.Plate(new Rect(mid - wide * 0.5f, y - high * 0.5f, wide, high), BullPaper.Paper);
            BullPaper.Write(loud, new Vector2(mid, rest == null ? y - 1f : y - high * 0.5f + size * 0.78f), size, c);
            if (rest != null) BullPaper.Write(rest, new Vector2(mid, y + high * 0.5f - 42f), 35, BullPaper.Paper, 0, true);
        }

        static void Dial(Vector2 mid, string name, string value, float at, float from, float to, float size)
        {
            float Way(float v) => -120f + 240f * v;
            var was = BullPaper.Turn(mid, 0f, size);
            BullPaper.Disc(mid, 118f, BullPaper.Bronze); BullPaper.Disc(mid, 114f, BullPaper.Brass); BullPaper.Disc(mid, 102f, BullPaper.Bronze); BullPaper.Disc(mid, 98f, BullPaper.Ivory);
            for (int i = 0; i <= 12; i++) BullPaper.Arc(mid, i % 3 == 0 ? 86f : 90f, i % 3 == 0 ? 17f : 9f, Way(i / 12f) - (i % 3 == 0 ? 1.3f : 0.7f), Way(i / 12f) + (i % 3 == 0 ? 1.3f : 0.7f), BullPaper.Ink);
            BullPaper.Arc(mid, 70f, 11f, Way(from), Way(to), BullPaper.Red);
            BullPaper.Hand(mid, 80f, 17f, Way(Mathf.Clamp01(at)), BullPaper.Ink);
            BullPaper.Disc(mid, 13f, BullPaper.Ink); BullPaper.Disc(mid, 10f, BullPaper.Brass);
            BullPaper.Write(name, new Vector2(mid.x, mid.y + 40f), 27, BullPaper.Ink, 0, true);
            BullPaper.Write(value, new Vector2(mid.x, mid.y + 71f), 33, BullPaper.Ink);
            GUI.matrix = was;
        }

        // ---------------------------------------------------------------- the calls

        void Asked(Match g, int me, Vector2 mid)
        {
            bool on = g.Call.On, mine = g.Rider == me;
            if (!on && ended > 0.42f) return;
            var c = on ? g.Call : last;
            // It jumps up, shakes if it was missed, and is gone
            float pop = on ? Mathf.Min(1f, 0.55f + popped * 5f) + 0.12f * Mathf.Max(0f, 1f - Mathf.Abs(popped - 0.13f) * 12f) : 1f - 0.5f * Mathf.Pow(Mathf.Clamp01(ended / 0.42f), 3f), size = (mine ? 0.92f : 0.74f) * pop;
            var at = mid + new Vector2(!on && how < 0 ? 11f * Mathf.Sin(ended * 70f) * (1f - ended * 2.2f) : c.Wrong > 0f ? 7f * Mathf.Sin(now * 60f) : 0f, 0f);
            var was = BullPaper.Turn(at, 0f, size);
            if (!on) BullPaper.Disc(at, 118f, how < 0 ? BullPaper.Red : BullPaper.Gold);
            Shown(c, g.Held, at, c.Lasts > 0f ? Mathf.Clamp01(1f - c.T / c.Lasts) : 0f, on);
            GUI.matrix = was;

            string say = on ? mine ? Yours(c) : (me < 0 ? Player(g.Rider, me) : "Rival") + " must " + Theirs(c) : how < 0 ? "Missed!" : how > 1 ? "Perfect!" : "Good";
            int letters = mine || !on ? 39 : 32;
            float wide = BullPaper.Wide(say, letters) + 60f, high = letters * 1.6f;
            BullPaper.Slip(new Rect(mid.x - wide * 0.5f, 1004f - high * 0.5f, wide, high));
            BullPaper.Write(say, new Vector2(mid.x, 1003f), letters, on ? mine ? BullPaper.Gold : Hue(g.Rider) : how < 0 ? BullPaper.RedWord : BullPaper.Gold);
        }

        static string Yours(in Call c)
        {
            string what = c.Kind switch
            {
                Kind.Tap => "Tap", Kind.Hold => c.Down ? "Let go on the red" : "Hold", Kind.Mash => "Mash", Kind.Lean => "Stay on the gold", Kind.Row => "Follow the row",
                Kind.Spin => Controls.Say("Circle the mouse", "Circle the right stick"), _ => "Hands off that key",
            };
            return c.Also < 0 ? what : "Hold " + Cap(c.Also) + " and " + char.ToLowerInvariant(what[0]) + what.Substring(1);
        }
        static string Theirs(in Call c)
        {
            string what = c.Kind switch { Kind.Tap => "tap", Kind.Hold => "hold on", Kind.Mash => "mash", Kind.Lean => "lean", Kind.Row => "follow the row", Kind.Spin => "go round", _ => "keep off" };
            return c.Also < 0 ? what : "hold on and " + what;
        }

        /// <summary>One call, about its middle. left: how much of its time is left, 1 to 0.</summary>
        void Shown(in Call c, in Stick held, Vector2 mid, float left, bool on)
        {
            Vector2 P(float x, float y) => new Vector2(mid.x + x, mid.y + y);
            bool down = on && held.Key(c.Key);
            var hurry = left < 0.3f ? BullPaper.Red : BullPaper.Paper;
            switch (c.Kind)
            {
                case Kind.Tap:
                {
                    // The gold ring closes on the light one. That is as wide as you may be early or late
                    const float home = 60f, far = 92f;
                    BullPaper.Dial(mid, 106f);
                    BullPaper.Ring(mid, home, Mathf.Max(6f, 2f * c.Wide / c.Lasts * far), BullPaper.Trough);
                    BullPaper.Ring(mid, home, 5f, BullPaper.Paper);
                    if (on) BullPaper.Ring(mid, Mathf.Max(40f, home + c.Ring * far), 8f, c.Ring < -0.01f ? BullPaper.Red : BullPaper.Gold);
                    BullPaper.Key(Cap(c.Key), P(0f, -3f), 64f, Mathf.Abs(c.T - c.Lasts) < c.Wide, down);
                    break;
                }
                case Kind.Hold:
                    BullPaper.Dial(mid, 106f);
                    BullPaper.Ring(mid, 84f, 18f, BullPaper.Trough);
                    BullPaper.Arc(mid, 84f, 18f, c.Mark * 360f, (c.Mark + c.Wide) * 360f, BullPaper.Red);
                    BullPaper.Arc(mid, 84f, 18f, 0f, Mathf.Clamp01(c.Done) * 360f, BullPaper.Gold);
                    BullPaper.Key(Cap(c.Key), P(0f, -3f), 60f, down, down);
                    break;
                case Kind.Mash:
                    for (int i = 0; i < 16; i++) BullPaper.Spike(mid, 100f, (i % 2 == 0 ? 142f : 127f) + (down ? 8f : 0f), 22f, i * 22.5f, BullPaper.Red);
                    BullPaper.Dial(mid, 108f);
                    BullPaper.Arc(mid, 101f, 5f, 0f, left * 360f, hurry);
                    BullPaper.Ring(mid, 84f, 17f, BullPaper.Trough);
                    BullPaper.Arc(mid, 84f, 17f, 0f, Mathf.Clamp01(c.Done) * 360f, BullPaper.Gold);
                    BullPaper.Key(Cap(c.Key), P(0f, -3f), 60f, !down, down);
                    break;
                case Kind.Lean:
                {
                    const float reach = 56f;
                    var foot = P(0f, 86f);
                    BullPaper.Arc(foot, 150f, 62f, -reach - 2f, reach + 2f, BullPaper.Dark); BullPaper.Arc(foot, 180f, 5f, -reach - 1f, reach + 1f, BullPaper.Paper); BullPaper.Arc(foot, 120f, 3f, -reach - 1f, reach + 1f, BullPaper.Paper);
                    BullPaper.Arc(foot, 150f, 36f, -reach, reach, new Color(0.45f, 0.39f, 0.29f));
                    bool good = Mathf.Abs(c.Needle - c.Gold) < c.Wide;
                    BullPaper.Arc(foot, 150f, 36f, Mathf.Max(-1f, c.Gold - c.Wide) * reach, Mathf.Min(1f, c.Gold + c.Wide) * reach, BullPaper.Gold);
                    BullPaper.Arc(foot, 190f, 9f, -reach, -reach + 2f * reach * Mathf.Clamp01(c.Done), BullPaper.Gold); // how long they have been on it
                    BullPaper.Hand(foot, 174f, 24f, c.Needle * reach, BullPaper.Ink); BullPaper.Hand(foot, 168f, 17f, c.Needle * reach, good ? BullPaper.Ivory : BullPaper.RedWord);
                    BullPaper.Disc(foot, 20f, BullPaper.Ink); BullPaper.Disc(foot, 17f, BullPaper.Brass);
                    BullPaper.Arc(foot, 28f, 5f, 0f, left * 360f, hurry);
                    Side(P(-118f, 62f), "[A]", 270f, on && held.Lean < -0.3f); Side(P(118f, 62f), "[D]", 90f, on && held.Lean > 0.3f);
                    break;
                }
                case Kind.Row:
                {
                    int n = Mathf.RoundToInt(c.Need);
                    for (int i = 0; i < n; i++)
                    {
                        var m = P((i - (n - 1) * 0.5f) * 96f, -22f);
                        bool done = i < c.Step, next = i == c.Step;
                        if (next) BullPaper.Round(new Rect(m.x - 47f, m.y - 53f, 94f, 106f), 17f, c.Wrong > 0f ? BullPaper.Red : BullPaper.Gold);
                        BullPaper.Round(new Rect(m.x - 40f, m.y - 46f, 80f, 92f), 12f, BullPaper.Ink);
                        if (done) BullPaper.Round(new Rect(m.x - 38f, m.y - 44f, 76f, 88f), 10f, BullPaper.Gold);
                        BullPaper.Round(new Rect(m.x - 35f, m.y - 41f, 70f, 82f), 8f, done ? BullPaper.Dark : BullPaper.Ivory);
                        if (done) BullPaper.Tick(m, 54f, BullPaper.Gold); else BullPaper.Arrow(m, 54f, c.Arrow(i) * 90f, BullPaper.Ink);
                    }
                    float wide = n * 96f - 10f;
                    var bar = new Rect(mid.x - wide * 0.5f, mid.y + (c.Also >= 0 ? 50f : 56f), wide, c.Also >= 0 ? 58f : 26f);
                    BullPaper.Slip(bar);
                    float from = c.Also >= 0 ? 150f : 14f, thick = c.Also >= 0 ? 26f : 10f;
                    var trough = new Rect(bar.x + from, bar.center.y - thick * 0.5f, bar.width - from - 14f, thick);
                    BullPaper.Round(trough, thick * 0.5f, BullPaper.Trough);
                    BullPaper.Round(new Rect(trough.x, trough.y, Mathf.Max(thick, trough.width * left), thick), thick * 0.5f, left < 0.3f ? BullPaper.Red : BullPaper.Gold);
                    if (c.Also >= 0) { bool has = held.Key(c.Also); BullPaper.Key(Cap(c.Also), new Vector2(bar.x + 74f, bar.center.y - 3f), 58f, has, has); }
                    return;
                }
                case Kind.Spin:
                {
                    BullPaper.Dial(mid, 106f);
                    BullPaper.Arc(mid, 98f, 5f, 0f, left * 360f, hurry);
                    BullPaper.Ring(mid, 77f, 17f, BullPaper.Trough);
                    float way = -c.Way, full = Mathf.Clamp01(c.Done) * 360f;
                    BullPaper.Arc(mid, 77f, 17f, 0f, way * full, BullPaper.Gold);
                    BullPaper.Point(mid, 77f, 46f, way * (now * 250f % 360f), way > 0 ? 1 : -1, BullPaper.Ivory);
                    if (Controls.OnPad) { BullPaper.Disc(mid, 34f, BullPaper.Ivory); BullPaper.Disc(mid, 26f, BullPaper.Ink); BullPaper.Disc(mid, 23f, BullPaper.Ivory); BullPaper.Write("R", P(0f, 0f), 34, BullPaper.Ink, 0, true); }
                    else
                    {
                        BullPaper.Round(new Rect(mid.x - 26f, mid.y - 38f, 52f, 76f), 26f, BullPaper.Ink); BullPaper.Round(new Rect(mid.x - 23f, mid.y - 35f, 46f, 70f), 23f, BullPaper.Ivory);
                        BullPaper.Fill(new Rect(mid.x - 23f, mid.y - 9f, 46f, 3f), BullPaper.Ink); BullPaper.Fill(new Rect(mid.x - 1.5f, mid.y - 35f, 3f, 27f), BullPaper.Ink);
                    }
                    break;
                }
                case Kind.Dont:
                    BullPaper.Disc(mid, 116f, BullPaper.Dark); BullPaper.Disc(mid, 113f, BullPaper.Red); BullPaper.Disc(mid, 96f, BullPaper.Dark);
                    BullPaper.Arc(mid, 88f, 6f, 0f, left * 360f, BullPaper.Paper);
                    BullPaper.Key(Cap(c.Key), P(0f, -3f), 68f, false, down);
                    { var was = BullPaper.Turn(mid, -45f); BullPaper.Fill(new Rect(mid.x - 100f, mid.y - 6.5f, 200f, 13f), BullPaper.Red); GUI.matrix = was; }
                    break;
            }
            if (c.Also < 0) return;
            // And meanwhile
            bool on2 = held.Key(c.Also);
            float x = c.Kind == Kind.Lean ? -262f : -216f;
            BullPaper.Slip(new Rect(mid.x + x - 74f, mid.y - 62f, 148f, 124f));
            BullPaper.Key(Cap(c.Also), P(x, -18f), 58f, on2, on2);
            BullPaper.Write(on2 ? "Hold on" : "Hold", P(x, 37f), 30, c.Loose > 0.12f && c.Has ? BullPaper.RedWord : BullPaper.Paper, 0, true);
        }

        /// <summary>One of the two keys you lean with. A stick only has a direction.</summary>
        static void Side(Vector2 mid, string key, float turn, bool down)
        {
            BullPaper.Key(Controls.OnPad ? " " : Controls.Say(key, "").Trim('[', ']'), mid, 60f, down, down);
            if (Controls.OnPad) BullPaper.Arrow(mid + new Vector2(0f, down ? 5f : 0f), 36f, turn, BullPaper.Ink);
        }

        // ---------------------------------------------------------------- the end

        static void Count(Match g, int me, int left, float w)
        {
            float t = g.PhaseT, wide = Mathf.Min(880f, w * 0.5f - 90f), fit = wide / 880f;
            var r = new Rect(80f, 112f, wide, 850f);
            if (t < 0.5f) return;
            BullPaper.Plate(r, BullPaper.Paper);
            int S(float s) => Mathf.RoundToInt(s * fit);
            float a = r.xMax - 300f * fit, b = r.xMax - 64f * fit, x = r.x + 64f * fit;
            BullPaper.Write("The Final Count", new Vector2(r.center.x, r.y + 84f), S(72f), BullPaper.Gold);
            string you = Player(left, me), other = Player(1 - left, me);
            BullPaper.Write(you, new Vector2(a, r.y + 186f), BullPaper.Fits(you, 220f * fit, S(46f)), Hue(left), 1);
            BullPaper.Write(other, new Vector2(b, r.y + 186f), BullPaper.Fits(other, 220f * fit, S(46f)), Hue(1 - left), 1);
            for (int i = 0; i < Rules.Tries && t > 0.9f + i * 0.45f; i++)
            {
                float y = r.y + 268f + i * 80f, p = g.Seconds(left, i), q = g.Seconds(1 - left, i);
                BullPaper.Write("Try " + (i + 1), new Vector2(x, y), S(42f), BullPaper.Paper, -1, true);
                BullPaper.Write(Num(p), new Vector2(a, y), S(50f), p > q ? BullPaper.Gold : BullPaper.Paper, 1);
                BullPaper.Write(Num(q), new Vector2(b, y), S(50f), q > p ? BullPaper.Gold : BullPaper.Paper, 1);
            }
            if (t < 2.4f) return;
            BullPaper.Fill(new Rect(x, r.y + 498f, b - x, 3f), BullPaper.Paper);
            BullPaper.Write("Seconds in all", new Vector2(x, r.y + 566f), S(43f), BullPaper.Paper, -1, true);
            BullPaper.Write(Num(g.Total(left)), new Vector2(a, r.y + 564f), S(72f), Hue(left), 1);
            BullPaper.Write(Num(g.Total(1 - left)), new Vector2(b, r.y + 564f), S(72f), Hue(1 - left), 1);
            if (t < 2.9f) return;
            float by = Mathf.Abs(g.Total(0) - g.Total(1));
            string end = g.Winner < 0 ? "A draw! The bull wins" : (g.Winner == me ? "You win by " : (me < 0 ? Player(g.Winner, me) + " wins by " : "Your rival wins by ")) + Num(by) + (by < 0.95f ? " of a second" : by < 1.05f ? " second" : " seconds");
            BullPaper.Write(end, new Vector2(r.center.x, r.y + 730f), BullPaper.Fits(end, wide - 100f, S(50f)), g.Winner < 0 ? BullPaper.Gold : Hue(g.Winner));
        }
    }
}
