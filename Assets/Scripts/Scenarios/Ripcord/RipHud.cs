using System.Collections.Generic;
using Rip.Sim;
using UnityEngine;

namespace Rip
{
    /// <summary>What's written over the picture: the cards, the gauge for the pull, how much spin is left, what can be shouted, and what has been. All of it is paper and ink, cut at a slant.</summary>
    public sealed class RipHud
    {
        static readonly Color Ink = RipLook.Ink, Paper = RipLook.Paper, Gold = new Color(1f, 0.78f, 0.25f), Pale = new Color(0.72f, 0.77f, 0.86f), Night = new Color(0.115f, 0.13f, 0.21f);
        static readonly string[] rows = { "BEAST", "RING", "TIP", "CORD" };
        /// <summary>The panel of one player, before it is made smaller for a narrow window.</summary>
        const float Wide = 900f, High = 366f;

        readonly int viewer;
        readonly float[] pop = new float[2], shown = { 0f, 0f }, lag = { 0f, 0f }, slide = new float[2], hurt = new float[2], since = { 9f, 9f }, saidFor = { 9f, 9f }, ready = new float[2];
        readonly Shout[] said = new Shout[2];
        readonly Dictionary<string, Texture2D> words = new Dictionary<string, Texture2D>();
        Texture2D cards, slam;
        Vector2 slamAt;
        float slamLeft, slamFor, slamSize, slamTurn, wheel;

        public RipHud(int viewer)
        {
            this.viewer = viewer;
            cards = Resources.Load<Texture2D>("Ripcord/Cards");
        }

        // ---------------------------------------------------------------- what is on the cards

        static string Name(int row, int what) => row switch
        {
            0 => RipLook.Name((Beast)what),
            1 => ((Ring)what).ToString().ToUpper(), 2 => ((Tip)what).ToString().ToUpper(),
            _ => (Cord)what switch { Cord.Long => "LONG CORD", Cord.Left => "LEFT TURN", Cord.Double => "DOUBLE CORD", Cord.Bell => "BELL", Cord.Horn => "HORN", _ => "SAFETY NET" },
        };

        static string Does(int row, int what)
        {
            switch (row)
            {
                case 0:
                    switch ((Beast)what)
                    {
                        case Beast.Phoenix: return "Gust: its wings blow your rival away";
                        case Beast.Wyvern: return "Dive: throws your blade at your rival";
                        case Beast.Tortoise: return "Shell: hits barely count, and bounce back";
                        case Beast.Stag: return "Second wind: gives you some spin back";
                        case Beast.Mammoth: return "Quake: shakes spin out of your rival";
                        default: return "Whirlpool: drags them in, drinks their spin";
                    }
                case 1:
                    switch ((Ring)what)
                    {
                        case Ring.Iron: return "Heavier: harder to push";
                        case Ring.Saw: return "Your hits cost them more spin";
                        case Ring.Rubber: return "Steals spin with every hit";
                        default: return "Bigger: takes hits better";
                    }
                case 2:
                    switch ((Tip)what)
                    {
                        case Tip.Flat: return "Fast: hits harder";
                        case Tip.Round: return "Calm: stays near the middle";
                        case Tip.Needle: return "Loses spin more slowly";
                        default: return "Grips: is pushed less";
                    }
                default:
                    switch ((Cord)what)
                    {
                        case Cord.Long: return "A wider gold zone for the pull";
                        case Cord.Left: return "Spins the other way round";
                        case Cord.Double: return "A little extra spin";
                        case Cord.Bell: return "Your beast wakes earlier";
                        case Cord.Horn: return "Your beast's power is stronger";
                        default: return "Catches you once if you fly out";
                    }
            }
        }

        static int Chosen(in Build b, int row) => row switch { 0 => (int)b.Beast, 1 => (int)b.Ring, 2 => (int)b.Tip, _ => (int)b.Cord };

        /// <summary>One picture off the sheet that Art/Ripcord/export.py makes.</summary>
        void Card(Rect r, int row, int what, float alpha = 1f)
        {
            if (cards == null) return;
            var old = GUI.color; GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTextureWithTexCoords(r, cards, new Rect(what / 6f, 1f - (row + 1) / 4f, 1f / 6f, 1f / 4f));
            GUI.color = old;
        }

        /// <summary>The sign of a shout, this large, with its middle there.</summary>
        void Sign(Vector2 middle, float size, Shout s, Color c)
        {
            var t = Word("Icon" + s);
            if (t == null) return;
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(middle.x - size * 0.5f, middle.y - size * 0.5f, size, size), t);
            GUI.color = old;
        }

        /// <summary>A piece of paper cut at a slant, with a thick line round it and its shadow under it.</summary>
        static void Cut(Rect r, float lean, Color fill, float line, float a = 1f, float drop = 0f)
        {
            float more = line * 1.3f, tilt = lean * (r.height + line * 2f) / Mathf.Max(1f, r.height);
            var round = new Rect(r.x - more, r.y - line, r.width + more * 2f, r.height + line * 2f);
            if (drop > 0f) UI.Slab(new Rect(round.x + drop * 0.6f, round.y + drop, round.width, round.height), UI.Alpha(Ink, 0.45f * a), tilt);
            UI.Slab(round, UI.Alpha(Ink, a), tilt);
            UI.Slab(r, UI.Alpha(fill, fill.a * a), lean);
        }

        /// <summary>What is written, as large as it can be there.</summary>
        static void Fit(Rect r, string text, float size, Color c, TextAnchor align)
        {
            int n = Mathf.Max(8, Mathf.RoundToInt(size));
            while (n > 8 && UI.MeasureTitle(text, n) > r.width) n--;
            UI.Title(r, text, n, c, align);
        }

        // ---------------------------------------------------------------- where things are

        static float Small => Mathf.Min(1f, (UI.W * 0.5f - 30f) / Wide);
        static Vector2 Corner(int p)
        {
            float k = Small, middle = UI.W * (p == 0 ? 0.25f : 0.75f);
            return new Vector2(middle - Wide * 0.5f * k, UI.H - 54f - High * k);
        }

        static Rect Place(int p, float x, float y, float w, float h)
        {
            float k = Small;
            var c = Corner(p);
            return new Rect(c.x + x * k, c.y + y * k, w * k, h * k);
        }

        static Rect Spot(int p, int row, int i)
        {
            int n = Arena.Cards(row);
            float gap = 13f, wide = Mathf.Min(236f, (Wide - 84f - gap * (n - 1)) / n), from = (Wide - wide * n - gap * (n - 1)) * 0.5f + (p == 0 ? 12f : -12f);
            return Place(p, from + i * (wide + gap), 66f, wide, 182f);
        }

        /// <summary>Which card, counted from 1, is at a spot given as Controls.Pointer does. 0: none.</summary>
        public static int CardAt(Arena arena, int p, Vector2 pointer)
        {
            if (arena.Phase != Phase.Pick || arena.Done(p)) return 0;
            var at = new Vector2(UI.W * 0.5f + pointer.x * UI.H, UI.H * 0.5f - pointer.y * UI.H);
            int row = arena.Seats[p].Row;
            for (int i = 0; i < Arena.Cards(row); i++) if (Spot(p, row, i).Contains(at)) return i + 1;
            return 0;
        }

        // ---------------------------------------------------------------- what happens

        /// <summary>A word that slams onto the picture: which one, how large, where its middle is, and for how long.</summary>
        void Slam(string what, float seconds, float y, float size = 1f, float x = 0.5f, float turn = -4f) { slam = Word(what); slamLeft = slamFor = seconds; slamAt = new Vector2(x, y); slamSize = size; slamTurn = turn; }

        Texture2D Word(string name) => words.TryGetValue(name, out var t) ? t : words[name] = Resources.Load<Texture2D>("Ripcord/Words/" + name);

        const float Low = 0.865f;

        public void React(Arena arena, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Locked: slide[m.Who] = 1f; break;
                case Happening.Pulled: since[m.Who] = 0f; pop[m.Who] = 1f; break;
                case Happening.Landed: shown[m.Who] = 0f; break;
                case Happening.Hit: hurt[0] = hurt[1] = Mathf.Max(hurt[0], Mathf.Clamp01(m.What / 10f)); break;
                case Happening.Shouted: said[m.Who] = (Shout)(int)m.What; saidFor[m.Who] = 0f; break;
                case Happening.Read:
                    var what = (Outcome)(int)m.What;
                    if (what == Outcome.Clash) Slam("Clash", Rules.ClashHold + 0.45f, Low);
                    else if (what == Outcome.Slipped) Slam("Slipped", 1.1f, 0.40f);
                    else if (what == Outcome.Braced) Slam("Braced", 1.1f, 0.40f);
                    else Slam(arena.Tops[m.Who].Shout.ToString(), Rules.ReadHold + 0.45f, Low);
                    break;
                case Happening.Called: Slam("Power" + (int)arena.Of(m.Who), Rules.CallHold + 0.15f, Low); saidFor[m.Who] = 9f; break;
                case Happening.Woke when arena.Tops[1 - m.Who].Awake && arena.Tops[1 - m.Who].AwakeFor < 0.05f: Slam("WakeBoth", Rules.WakeHold, Low); break; // the same hit woke both
                case Happening.Woke: Slam("Wake" + (int)arena.Of(m.Who), Rules.WakeHold, Low); break;
                case Happening.Power: pop[m.Who] = 1f; break;
                case Happening.Saved: Slam("Saved", 1.2f, 0.26f); break;
                case Happening.Out: Slam(m.What > 0.5f ? "Lava" : "RingOut", 1.9f, 0.30f); break;
                case Happening.Toppled: Slam("SpunOut", 1.9f, 0.30f); break;
                case Happening.Won: if (arena.End == Ending.TimeUp) Slam("TimeUp", 1.9f, 0.30f); break;
            }
        }

        public void Reset()
        {
            slam = null; slamLeft = 0f;
            for (int p = 0; p < 2; p++) { said[p] = Shout.None; saidFor[p] = 9f; shown[p] = lag[p] = 0f; since[p] = 9f; ready[p] = 0f; }
        }

        public void Update(Arena arena, float dt)
        {
            slamLeft -= dt;
            for (int p = 0; p < 2; p++)
            {
                pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * 2.2f);
                hurt[p] = Mathf.MoveTowards(hurt[p], 0f, dt * 4f);
                slide[p] = Mathf.MoveTowards(slide[p], 0f, dt * 5f);
                since[p] += dt; saidFor[p] += dt;
                ready[p] = Mathf.MoveTowards(ready[p], arena.CanCall(p) ? 1f : 0f, dt * 5f);
                float full = arena.Phase >= Phase.Fly ? Mathf.Clamp01(arena.Tops[p].Spin / Rules.FullSpin) : 0f;
                shown[p] = Mathf.MoveTowards(shown[p], full, dt * (full > shown[p] ? 1.4f : 4f));
                lag[p] = lag[p] < shown[p] ? shown[p] : Mathf.MoveTowards(lag[p], shown[p], dt * 0.22f);
            }
        }

        /// <summary>view: knows where the players' mouths are.</summary>
        public void Draw(Arena arena, RipView view)
        {
            for (int p = 0; p < 2; p++)
            {
                if (arena.Phase == Phase.Pick) Pick(arena, p);
                else if (arena.Phase == Phase.Pull || arena.Phase == Phase.Fly) Pull(arena, p);
                if (arena.Phase >= Phase.Fly) Gauge(arena, p);
                if (arena.Phase >= Phase.Fight) Balloon(view, p);
            }
            // The keys give way to a word that comes down on them.
            float low = slamLeft > 0f && slamAt.y > 0.6f ? 1f : 0f;
            wheel = Mathf.MoveTowards(wheel, arena.Phase == Phase.Fight && low == 0f ? 1f : 0f, Time.deltaTime * (low > 0f ? 9f : 4f));
            if (viewer < 2 && wheel > 0f) Wheel(arena, viewer);
            Slammed();
        }

        static int Px(float size) => Mathf.Max(8, Mathf.RoundToInt(size * Small));

        bool Mine(int p) => viewer == p;

        // ---------------------------------------------------------------- choosing

        /// <summary>What a player's cards or gauge lie on: ink, with an edge in their colour, and a tag on one's own.</summary>
        void Board(int p, float y, float high, float a = 1f)
        {
            float k = Small, s = p == 0 ? 1f : -1f, lean = 26f * k * s;
            var c = RipLook.Player(p);
            var r = Place(p, -14f, y, Wide + 28f, high);
            UI.Slab(new Rect(r.x + 7f * k, r.y + 9f * k, r.width, r.height), UI.Alpha(Ink, 0.40f * a), lean);
            UI.Slab(new Rect(r.x - 5f * k, r.y - 5f * k, r.width + 10f * k, r.height + 10f * k), UI.Alpha(Paper, a), lean);
            UI.Slab(r, UI.Alpha(Ink, a), lean);
            UI.Slab(p == 0 ? new Rect(r.x, r.y, 14f * k + 26f * k, r.height) : new Rect(r.xMax - 40f * k, r.y, 40f * k, r.height), UI.Alpha(c, a), lean);
            if (viewer < 2) Tag(p == 0 ? new Rect(r.x + 44f * k, r.y - 30f * k, 112f * k, 32f * k) : new Rect(r.xMax - 156f * k, r.y - 30f * k, 112f * k, 32f * k), p, k, a);
        }

        /// <summary>Whose it is.</summary>
        void Tag(Rect r, int p, float k, float a)
        {
            Cut(r, 9f * k * (p == 0 ? 1f : -1f), RipLook.Player(p), 4f * k, a);
            Fit(new Rect(r.x + 10f * k, r.y, r.width - 20f * k, r.height), Mine(p) ? "YOU" : "RIVAL", 19f * k, UI.Alpha(Ink, a), TextAnchor.MiddleCenter);
        }

        void Pick(Arena arena, int p)
        {
            ref var s = ref arena.Seats[p];
            var c = RipLook.Player(p);
            float k = Small, way = p == 0 ? 1f : -1f;
            Board(p, 0f, High);

            // What they are at, and what they have.
            for (int i = 0; i < Rules.Rows; i++)
            {
                bool now = i == s.Row, have = i < s.Row;
                var r = Place(p, 32f + i * 211f, 10f, 204f, 42f);
                UI.Slab(r, now ? c : have ? Night : UI.Alpha(Night, 0.55f), 12f * k * way);
                if (have) Card(new Rect(r.x + 10f * k, r.y - 4f * k, 50f * k, 50f * k), i, Chosen(s.Build, i));
                string text = have ? Name(i, Chosen(s.Build, i)) : (i + 1) + "  " + rows[i];
                Fit(new Rect(r.x + (have ? 62f : 14f) * k, r.y, r.width - (have ? 74f : 28f) * k, r.height), text, 19f * k, now ? Ink : have ? Paper : UI.Alpha(Pale, 0.55f), have ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            }

            if (arena.Done(p))
            {
                for (int i = 0; i < Rules.Rows; i++)
                {
                    var r = Place(p, 88f + i * 186f, 72f, 166f, 150f);
                    Cut(r, 14f * k * way, i == 0 ? RipLook.Of(s.Build.Beast) : Paper, 5f * k);
                    float big = 146f * k;
                    Card(new Rect(r.center.x - big * 0.5f, r.center.y - big * 0.5f, big, big), i, Chosen(s.Build, i));
                }
                bool wait = !arena.Done(1 - p);
                Fit(Place(p, 0f, 238f, Wide, 66f), "READY!", 54f * k, c, TextAnchor.MiddleCenter);
                UI.Note(Place(p, 0f, 304f, Wide, 40f), wait ? "Waiting for the other blade" : "To the cord!", Px(25f), Paper, TextAnchor.MiddleCenter);
                return;
            }

            int cards_ = Arena.Cards(s.Row), what = arena.Offer(s.Row, s.Card);
            var own = s.Row == 0 ? RipLook.Of((Beast)what) : Gold;
            for (int pass = 0; pass < 2; pass++) // the one they are on lies on top
                for (int i = 0; i < cards_; i++)
                {
                    bool on = i == s.Card;
                    if (on != (pass == 1)) continue;
                    int which = arena.Offer(s.Row, i);
                    var r = Spot(p, s.Row, i);
                    r.y += slide[p] * (30f + i * 14f) * k;
                    float lean = 10f * k * way, name = 34f * k;
                    if (on) { r = new Rect(r.x - 5f * k, r.y - 9f * k, r.width + 10f * k, r.height + 12f * k); UI.Glow(new Rect(r.x - r.width * 0.3f, r.y - r.height * 0.2f, r.width * 1.6f, r.height * 1.4f), UI.Alpha(own, 0.30f + 0.10f * UI.Pulse(5f))); }
                    Cut(r, lean, on ? own : new Color(0.80f, 0.79f, 0.78f), (on ? 6f : 4f) * k);
                    if (on) UI.Slab(new Rect(r.x + 5f * k, r.y + 5f * k, r.width - 10f * k, r.height - name - 8f * k), UI.Alpha(Paper, 0.55f), lean * 0.75f);
                    float side = Mathf.Min(r.width + 4f * k, r.height - name + 4f * k);
                    Card(new Rect(r.center.x - side * 0.5f, r.y + (r.height - name - side) * 0.5f, side, side), s.Row, which, on ? 1f : 0.88f);
                    UI.Slab(new Rect(r.x, r.yMax - name, r.width, name), on ? Ink : Night, lean * name / r.height);
                    Fit(new Rect(r.x + 7f * k, r.yMax - name, r.width - 14f * k, name), s.Row == 0 ? Short((Beast)which) : Name(s.Row, which), (cards_ > 3 ? 17f : 22f) * k, on ? own : Paper, TextAnchor.MiddleCenter);
                }

            // What it does: in a word, and then in a few.
            string does = Does(s.Row, what);
            int colon = does.IndexOf(':');
            var line = Place(p, 30f, 262f, Wide - 60f, 50f);
            UI.Slab(line, Paper, 14f * k * way);
            if (colon < 0) UI.Note(new Rect(line.x + 20f * k, line.y, line.width - 40f * k, line.height), does, Px(27f), Ink, TextAnchor.MiddleCenter);
            else
            {
                string word = does.Substring(0, colon).ToUpper();
                float w = Mathf.Min(UI.MeasureTitle(word, Px(23f)) + 44f * k, 300f * k);
                UI.Slab(new Rect(line.x, line.y, w, line.height), own, 14f * k * way);
                Fit(new Rect(line.x + 16f * k, line.y, w - 32f * k, line.height), word, 23f * k, Ink, TextAnchor.MiddleCenter);
                string rest = char.ToUpper(does[colon + 2]) + does.Substring(colon + 3);
                float room = line.width - w - 30f * k;
                UI.Note(new Rect(line.x + w + 8f * k, line.y, room, line.height), rest, UI.Fits(rest, room, Px(26f)), Ink, TextAnchor.MiddleCenter);
            }
            string keys = !Mine(p) ? "Choosing..." : Controls.Say("Click a card, or A D and SPACE", "STICK  choose   ·   A  take");
            UI.Note(Place(p, 0f, 318f, Wide, 38f), keys, Px(22f), Mine(p) ? Paper : UI.Alpha(Pale, 0.7f), TextAnchor.MiddleCenter);
        }

        /// <summary>So that it fits under its picture.</summary>
        static string Short(Beast b) => b == Beast.Stag ? "STAG" : RipLook.Name(b);

        // ---------------------------------------------------------------- pulling

        void Pull(Arena arena, int p)
        {
            ref var s = ref arena.Seats[p];
            float a = arena.Phase == Phase.Fly ? 1f - Mathf.Clamp01(arena.Age / 0.35f) : 1f;
            if (a <= 0f) return;
            bool swinging = Arena.Needle(arena.Age, out float at, out int swing, out float tight) && arena.Phase == Phase.Pull;
            float gold = arena.Specs[p].Gold;
            const float left = 74f, wide = Wide - 148f, y = 142f, high = 88f;
            float middle = left + wide * 0.5f, k = Small, way = p == 0 ? 1f : -1f;
            var c = RipLook.Player(p);
            Board(p, 24f, High - 60f, a);

            // The gauge: worth more towards the middle.
            Cut(Place(p, left - 12f, y - 10f, wide + 24f, high + 20f), 12f * k * way, Night, 4f * k, a);
            const int bars = 40;
            for (int i = 0; i < bars; i++)
            {
                float u = (i + 0.5f) / bars * 2f - 1f, off = Mathf.Abs(u), far = Mathf.Clamp01((off - gold) / (1f - gold));
                var tone = Color.Lerp(new Color(1f, 0.56f, 0.20f), new Color(0.50f, 0.12f, 0.24f), Mathf.Sqrt(far));
                float near = swinging && !s.Pulled ? Mathf.Clamp01(1f - Mathf.Abs(u - at) * 5f) : 0f, low = high * (0.92f - 0.62f * far);
                UI.Slab(Place(p, left + wide * i / bars + 1f, y + high - low, wide / bars - 1f, low), UI.Alpha(Color.Lerp(tone, Paper, near * 0.5f), a), 4f * k * way);
            }
            float half = wide * 0.5f * gold;
            float glow = s.Pulled && s.Clean ? 1f : 0.35f + 0.25f * UI.Pulse(8f);
            UI.Glow(Place(p, middle - half - 60f, y - 50f, half * 2f + 120f, high + 100f), UI.Alpha(Gold, 0.55f * glow * a));
            Cut(Place(p, middle - half, y - 14f, half * 2f, high + 28f), 0f, Gold, 5f * k, a);
            UI.Fill(Place(p, middle - half, y - 14f, half * 2f, (high + 28f) * 0.42f), new Color(1f, 1f, 0.92f, 0.50f * a));

            // The needle.
            if (swinging || s.Pulled)
            {
                float n = s.Pulled ? s.Needle : at, x = middle + wide * 0.5f * Mathf.Clamp(n, -1f, 1f);
                UI.Fill(Place(p, x - 8f, y - 26f, 16f, high + 52f), UI.Alpha(Ink, a));
                UI.Triangle(Place(p, x - 25f, y + high + 6f, 50f, 36f), UI.Alpha(Ink, a));
                UI.Fang(Place(p, x - 25f, y - 42f, 50f, 36f), UI.Alpha(Ink, a));
                var tip = UI.Alpha(s.Pulled ? c : Paper, a);
                UI.Fill(Place(p, x - 4f, y - 24f, 8f, high + 48f), tip);
                UI.Triangle(Place(p, x - 17f, y + high + 13f, 34f, 25f), tip);
                UI.Fang(Place(p, x - 17f, y - 38f, 34f, 25f), tip);
            }

            string head;
            var tint = Paper;
            float big = 36f;
            if (s.Pulled)
            {
                head = s.Clean ? s.Power > 0.995f ? "PERFECT PULL!" : "CLEAN PULL!" : s.Power > 0.8f ? "GOOD PULL" : s.Power > 0.55f ? "SHAKY PULL" : s.Power <= Rules.Missed + 0.001f ? "TOO LATE" : "WEAK PULL";
                tint = s.Clean ? Gold : Paper;
                big = 42f + 22f * pop[p] * pop[p];
            }
            else head = arena.Age < Rules.PullLead ? "GET READY" : Mine(p) ? "PULL IN THE GOLD!" : "PULLING...";
            Heavy(Place(p, 0f, 34f, Wide, 66f), head, big * k, UI.Alpha(tint, a), TextAnchor.MiddleCenter);
            if (s.Pulled) { Heavy(Place(p, 0f, 268f, Wide, 54f), $"LAUNCH POWER {Mathf.RoundToInt(s.Power * 100f)}%", 27f * k, UI.Alpha(Color.Lerp(tint, Paper, 0.4f), a), TextAnchor.MiddleCenter); return; }
            if (Mine(p))
            {
                string key = Controls.Say("CLICK or SPACE", "A");
                float w = UI.MeasureTitle(key, Px(20f)) + 44f * k;
                var cap = Place(p, 62f, 274f, 10f, 42f);
                cap.width = w;
                UI.Slab(cap, UI.Alpha(Paper, a), 10f * k * way);
                Heavy(cap, key, 20f * k, UI.Alpha(Ink, a), TextAnchor.MiddleCenter);
            }
            // How tight the cord is by now, and so what a pull in the gold is worth.
            UI.Note(Place(p, Wide - 520f, 274f, 270f, 42f), $"Worth up to {Mathf.RoundToInt((swinging ? tight : Rules.Tight[0]) * 100f)}%", Px(24f), UI.Alpha(Paper, a), TextAnchor.MiddleRight);
            for (int i = 0; i < 4; i++)
            {
                bool lit = swinging && tight >= Rules.Tight[i] - 0.001f;
                float tall = 15f + i * 9f;
                UI.Slab(Place(p, Wide - 232f + i * 40f, 316f - tall, 36f, tall), lit ? UI.Alpha(i == 3 ? Gold : Paper, a) : UI.Alpha(Night, a), 5f * k * way);
            }
        }

        // ---------------------------------------------------------------- fighting

        /// <summary>How much smaller everything is in a narrow window.</summary>
        static float Tight => Mathf.Clamp(UI.W / 1620f, 0.45f, 1f);

        /// <summary>How much spin is left, and what its beast is up to.</summary>
        void Gauge(Arena arena, int p)
        {
            ref var t = ref arena.Tops[p];
            var spec = arena.Specs[p];
            var beast = arena.Of(p);
            Color c = RipLook.Player(p), own = RipLook.Of(beast);
            float k = Tight, s = p == 0 ? 1f : -1f, shakes = hurt[p] * 5f * Mathf.Sin(Time.unscaledTime * 70f), top = 28f + shakes;
            // As if it were the first player's; the second one's is the mirror image.
            Rect R(float x, float y, float w, float h) => p == 0 ? new Rect(x * k, y * k, w * k, h * k) : new Rect(UI.W - (x + w) * k, y * k, w * k, h * k);
            void S(float x, float y, float w, float h, float lean, Color col) => UI.Slab(R(x, y, w + lean, h), col, lean * s * k);
            var side = p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            var other = p == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;

            // The bar, on a strip of ink: who it is, how much spin is left, and that as a number.
            const float x0 = 172f, full = 520f;
            float y0 = top + 44f, now = shown[p], wake = spec.WakeAt / Rules.FullSpin;
            S(150f, top + 5f, 566f, 88f, 30f, UI.Alpha(Ink, 0.40f));
            S(146f, top - 2f, 566f, 88f, 30f, Ink);
            S(x0 - 4f, y0, full + 4f, 32f, 11f, new Color(0.25f, 0.26f, 0.34f));
            if (lag[p] > now + 0.002f) S(x0, y0, full * lag[p], 32f, 11f, Paper);
            var fill = now > 0f && now < 0.2f && arena.Phase == Phase.Fight ? Color.Lerp(c, Paper, 0.6f * UI.Pulse(14f)) : c;
            if (now > 0.004f)
            {
                S(x0, y0, full * now, 32f, 11f, fill);
                if (now > 0.04f) S(x0 + 9f, y0 + 4f, full * now - 12f, 8f, 3f, UI.Alpha(Paper, 0.50f));
            }
            if (!t.Awake) { S(x0 + full * wake - 6f, y0 - 5f, 13f, 42f, 14f, Ink); S(x0 + full * wake - 2f, y0 - 3f, 6f, 38f, 13f, Color.Lerp(own, Paper, 0.35f * UI.Pulse(4f))); } // where it wakes
            Heavy(R(196f, top + 3f, 360f, 38f), RipLook.Name(beast), 28f * k, Paper, side);
            Heavy(R(560f, top + 1f, 140f, 42f), Mathf.CeilToInt(now * Rules.FullSpin).ToString(), 38f * k, now < 0.2f && now > 0f ? fill : Paper, other);

            // Its beast: asleep it is dark, awake it shines.
            var face = R(36f, top - 6f, 136f, 112f);
            Cut(face, 22f * s * k, t.Awake ? Color.Lerp(own, Paper, 0.45f * ready[p] * UI.Pulse(6f)) : Color.Lerp(own, Night, 0.62f), 6f * k, 1f, 5f * k);
            UI.Slab(R(36f, top + 97f, 116f, 9f), c, 2f * s * k);
            Picture(R(38f, top - 14f, 124f, 124f), (int)beast, p == 0);

            // Under it: what the beast can do, and when.
            float y1 = top + 92f, charge = t.Awake ? arena.Charge(p) : 0f;
            const float wide = 262f;
            string note = t.Awake ? charge >= 1f ? RipLook.Power(beast).ToUpper() + " READY" : RipLook.Power(beast).ToUpper() : "WAKES AT " + Mathf.RoundToInt(spec.WakeAt);
            S(176f, y1 - 4f, wide + 8f, 36f, 11f, t.Awake && ready[p] > 0f ? Color.Lerp(Ink, Paper, ready[p]) : Ink);
            S(180f, y1, wide, 28f, 9f, Night);
            if (charge > 0f) S(180f, y1, wide * charge, 28f, 9f, UI.Alpha(own, charge >= 1f ? 1f : 0.60f));
            if (pop[p] > 0f && t.Awake) S(180f, y1, wide, 28f, 9f, UI.Alpha(Paper, pop[p]));
            Fit(R(196f, y1, wide - 22f, 28f), note, 17f * k, charge >= 1f ? Ink : Paper, side);
            // And whether they can shout, or how soon again.
            float breath = arena.Breath(p);
            const float x2 = 456f, broad = 176f;
            S(x2 - 4f, y1 - 4f, broad + 8f, 36f, 11f, Ink);
            S(x2, y1, broad, 28f, 9f, Night);
            if (breath > 0.02f) S(x2, y1, broad * breath, 28f, 9f, breath >= 1f ? Paper : new Color(0.42f, 0.44f, 0.54f));
            Fit(R(x2 + 14f, y1, broad - 18f, 28f), breath >= 1f ? "CAN SHOUT" : "BREATH", 17f * k, breath >= 1f ? Ink : Paper, TextAnchor.MiddleCenter);
            // A net that is still there, if they have one.
            if (arena.Seats[p].Build.Cord == Cord.Net) Card(R(652f, y1 - 6f, 40f, 40f), 3, (int)Cord.Net, t.NetUsed ? 0.25f : 1f);
        }

        /// <summary>A beast off the cards, looking to the right or to the left.</summary>
        void Picture(Rect r, int beast, bool right)
        {
            if (cards == null) return;
            GUI.DrawTextureWithTexCoords(r, cards, new Rect((beast + (right ? 0f : 1f)) / 6f, 0.75f, (right ? 1f : -1f) / 6f, 0.25f));
        }

        static void Heavy(Rect r, string text, float size, Color c, TextAnchor align) => UI.Title(r, text, Mathf.Max(8, Mathf.RoundToInt(size)), c, align);

        static readonly Shout[] shouts = { Shout.Attack, Shout.Counter, Shout.Defend, Shout.Flee };
        static readonly string[] keys = { "W", "D", "A", "S" }, beats = { "beats FLEE", "beats ATTACK", "beats COUNTER", "beats DEFEND" };
        static readonly Shout[] beaten = { Shout.Flee, Shout.Attack, Shout.Counter, Shout.Defend };
        static readonly Vector2[] spots = { new Vector2(0f, -78f), new Vector2(138f, 0f), new Vector2(-138f, 0f), new Vector2(0f, 78f) };

        /// <summary>The corner that they and the beast's lie over, so that the camera keeps the blades out from behind them: see Shots.Keys.</summary>
        public Vector2 Keys(Arena arena)
        {
            if (viewer > 1) return default;
            float k = Tight, high = arena.Tops[viewer].Awake ? 370f : 288f;
            return new Vector2((viewer == 0 ? -580f : 580f) * k / UI.W, high * k / UI.H);
        }

        /// <summary>The four shouts, one for each way, and the beast. Whoever has just shouted has to breathe in first.</summary>
        void Wheel(Arena arena, int p)
        {
            ref var t = ref arena.Tops[p];
            float k = Tight, show = wheel, breath = arena.Breath(p);
            var middle = new Vector2(p == 0 ? 306f * k : UI.W - 306f * k, UI.H - 166f * k + (1f - show) * 60f);
            Rect At(float x, float y, float w, float h) => new Rect(middle.x + (x - w * 0.5f) * k, middle.y + (y - h * 0.5f) * k, w * k, h * k);
            void S(float x, float y, float w, float h, float lean, Color col) => UI.Slab(At(x, y, w + lean, h), UI.Alpha(col, col.a * show), lean * k);

            var doing = arena.Doing(p);
            bool can = arena.CanShout(p);
            for (int i = 0; i < 4; i++)
            {
                var what = shouts[i];
                var c = RipLook.Of(what);
                var o = spots[i];
                bool on = what == doing, dim = !on && !can;
                float w = on ? 246f : 234f, h = on ? 74f : 68f, a = show * (dim ? 0.55f : 1f), left = o.x - w * 0.5f;
                const float lean = 14f, block = 66f;
                Cut(At(o.x, o.y, w + lean, h), lean * k, on ? c : dim ? Night : Paper, 5f * k, show, 4f * k);
                S(left + block * 0.5f, o.y, block, h, lean, on ? Ink : UI.Alpha(c, dim ? 0.45f : 1f));
                Sign(new Vector2(middle.x + (left + block * 0.5f + 1f) * k, middle.y + (o.y + 1f) * k), 44f * k, what, UI.Alpha(on ? c : Ink, a));
                // The key sticks out over its corner.
                Cut(At(left + 6f, o.y - h * 0.5f + 7f, 36f, 32f), 5f * k, dim ? Pale : Color.white, 3.5f * k, show);
                Key(new Vector2(middle.x + (left + 6f) * k, middle.y + (o.y - h * 0.5f + 7f) * k), i, k, UI.Alpha(Ink, show));
                var ink = on || !dim ? Ink : Paper;
                float x = o.x + block * 0.5f + 4f, room = w - block - 20f;
                Fit(At(x, o.y - 12f, room, h * 0.6f), RipLook.Word(what), 25f * k, UI.Alpha(ink, a), TextAnchor.MiddleCenter);
                Sign(new Vector2(middle.x + (x - room * 0.5f + 11f) * k, middle.y + (o.y + 18f) * k), 19f * k, beaten[i], UI.Alpha(ink, a));
                UI.Note(At(x + 12f, o.y + 18f, room - 24f, 24f), beats[i], Mathf.Max(8, Mathf.RoundToInt(16f * k)), UI.Alpha(ink, a), TextAnchor.MiddleCenter);
            }
            // How soon they can shout again.
            const float wide = 300f;
            S(0f, 134f, wide + 8f, 24f, 8f, Ink);
            S(0f, 134f, wide, 16f, 5f, Night);
            if (breath > 0.01f) { float w = wide * breath; S((w - wide) * 0.5f, 134f, w, 16f, 5f, can ? Gold : Paper); }

            // Once it is awake: its own key, over the others.
            if (!t.Awake) return;
            var own = RipLook.Of(arena.Of(p));
            float charge = arena.Charge(p), up = -160f, glow = ready[p] * UI.Pulse(6f);
            bool call = arena.CanCall(p);
            const float long_ = 372f, high = 70f;
            if (call) UI.Glow(At(0f, up, long_ * 1.4f, high * 2.6f), UI.Alpha(own, 0.55f * show * (0.6f + 0.4f * glow)));
            Cut(At(0f, up, long_ + 16f + 8f * glow, high + 5f * glow), 16f * k, Night, 6f * k, show, 5f * k);
            if (charge > 0.02f) { float w = long_ * charge; S((w - long_) * 0.5f, up, w, high, 16f, UI.Alpha(own, call ? 1f : 0.45f)); }
            var old = GUI.color; GUI.color = new Color(1f, 1f, 1f, show * (call ? 1f : 0.6f));
            Picture(At(-long_ * 0.5f + 44f, up - 6f, 96f, 96f), (int)arena.Of(p), true);
            GUI.color = old;
            string key = Controls.Say("SPACE", "A");
            float cap = Mathf.Max(38f, UI.MeasureTitle(key, 17) + 20f);
            Cut(At(long_ * 0.5f - cap * 0.5f - 12f, up, cap, 36f), 6f * k, call ? Color.white : Pale, 3.5f * k, show);
            Heavy(At(long_ * 0.5f - cap * 0.5f - 12f, up, cap, 36f), key, 17f * k, UI.Alpha(Ink, show), TextAnchor.MiddleCenter);
            float from = -long_ * 0.5f + 92f, to = long_ * 0.5f - cap - 26f;
            Fit(At((from + to) * 0.5f, up, to - from, high), RipLook.Power(arena.Of(p)).ToUpper() + "!", 28f * k, UI.Alpha(call ? Ink : Paper, show), TextAnchor.MiddleCenter);
        }

        /// <summary>The letter of one of the four, or an arrow for whoever holds a gamepad.</summary>
        static void Key(Vector2 at, int which, float k, Color c)
        {
            if (!Controls.OnPad)
            {
                string key = Controls.Say(keys[which]);
                UI.Note(new Rect(at.x - 30f * k, at.y - 20f * k, 60f * k, 40f * k), key, Mathf.Max(8, UI.Fits(key, 30f * k, Mathf.RoundToInt(22f * k))), c, TextAnchor.MiddleCenter);
                return;
            }
            var was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, which == 0 ? 0f : which == 1 ? 90f : which == 2 ? -90f : 180f), Vector3.one);
            UI.Triangle(new Rect(-9f * k, -10f * k, 18f * k, 11f * k), c);
            UI.Fill(new Rect(-3.5f * k, 0f, 7f * k, 9f * k), c);
            GUI.matrix = was;
        }

        /// <summary>What somebody has just shouted, with its point at them.</summary>
        void Balloon(RipView view, int p)
        {
            float t = saidFor[p];
            if (said[p] == Shout.None || t > 1.45f || view.Cutting >= 0) return;
            string what = said[p].ToString();
            bool long_ = said[p] == Shout.Counter;
            Texture2D shape = Word(long_ ? "BalloonWide" : "Balloon"), text = Word("Say" + what);
            if (shape == null || text == null) return;
            // Off to the side: then it comes in from there.
            if (!view.Mouth(p, out var mouth)) mouth = new Vector2(p == 0 ? 0f : 1f, 0.72f);
            float s = p == 0 ? 1f : -1f, k = Tight * (1f + 0.35f * Mathf.Pow(1f - Mathf.Clamp01(t / 0.16f), 2f)) * Mathf.Clamp01(t / 0.05f), a = Mathf.Clamp01((1.45f - t) / 0.15f);
            float w = shape.width * k, h = shape.height * k;
            // See Art/Ripcord/words.py: its point is there, and its middle there.
            Vector2 point = long_ ? new Vector2(14f, 154.6f) : new Vector2(14f, 171.6f), centre = long_ ? new Vector2(470f, 91.9f) : new Vector2(318f, 101.3f);
            var at = new Vector2(Mathf.Clamp(mouth.x * UI.W + s * 34f * k, 6f, UI.W - 6f), Mathf.Clamp((1f - mouth.y) * UI.H - 4f * k, 158f * Tight + h - point.y * k, UI.H * 0.62f));
            // With somebody high up it hangs below its point, clear of what is written along the top.
            bool under = at.y - point.y * k < 158f * Tight;
            if (under) { point.y = shape.height - point.y; centre.y = shape.height - centre.y; }
            float left = p == 0 ? at.x - point.x * k : at.x + point.x * k - w;
            float shake = t < 0.5f ? 3f * (0.5f - t) * 2f : 0f;
            var r = new Rect(left + shake * Mathf.Sin(t * 90f), at.y - point.y * k + shake * Mathf.Sin(t * 77f), w, h);
            var old = GUI.color; GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTextureWithTexCoords(r, shape, new Rect(p == 0 ? 0f : 1f, under ? 1f : 0f, p == 0 ? 1f : -1f, under ? -1f : 1f));
            float mx = p == 0 ? r.x + centre.x * k : r.xMax - centre.x * k, my = r.y + centre.y * k;
            GUI.DrawTexture(new Rect(mx - text.width * k * 0.5f, my - text.height * k * 0.5f, text.width * k, text.height * k), text);
            GUI.color = old;
        }

        void Slammed()
        {
            if (slamLeft <= 0f || slam == null) return;
            float t = slamFor - slamLeft, in_ = Mathf.Clamp01(t / 0.13f), out_ = Mathf.Clamp01(slamLeft / 0.13f);
            // From far too large, down hard, and then hardly at all.
            float size = slamSize * Mathf.Min(1f, UI.W / 1700f) * (Mathf.Lerp(2.1f, 1f, 1f - (1f - in_) * (1f - in_)) + 0.02f * t + 0.12f * (1f - out_));
            float shake = t > 0.13f && t < 0.45f ? 9f * (0.45f - t) / 0.32f : 0f;
            float w = slam.width * size, h = slam.height * size;
            var at = new Vector2(slamAt.x * UI.W + shake * Mathf.Sin(t * 95f), slamAt.y * UI.H + shake * Mathf.Sin(t * 83f + 1f));
            var was = GUI.matrix;
            var old = GUI.color; GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / 0.06f) * out_);
            GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, slamTurn), Vector3.one);
            GUI.DrawTexture(new Rect(-w * 0.5f, -h * 0.5f, w, h), slam);
            GUI.matrix = was; GUI.color = old;
        }
    }
}
