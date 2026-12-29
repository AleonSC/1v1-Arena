using Rip.Sim;
using UnityEngine;

namespace Rip
{
    /// <summary>What's written over the picture: the cards, the gauge for the pull, and how much spin each blade has left.</summary>
    public sealed class RipHud
    {
        static readonly Color Ink = new Color(0.03f, 0.035f, 0.06f, 0.86f), White = new Color(1f, 0.98f, 0.94f), Gold = new Color(1f, 0.78f, 0.25f), Pale = new Color(0.72f, 0.77f, 0.86f);
        static readonly string[] rows = { "BEAST", "RING", "TIP", "CORD" };
        /// <summary>The panel of one player, before it is made smaller for a narrow window.</summary>
        const float Wide = 900f, High = 366f;

        readonly int viewer;
        readonly float[] pop = new float[2], shown = { 0f, 0f }, lag = { 0f, 0f }, slide = new float[2], hurt = new float[2], since = { 9f, 9f };
        Texture2D cards;
        string title = "", note = "";
        Color titleColor;
        float titleLeft, titleFor, titleY;
        int titleSize;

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
            float gap = 12f, wide = Mathf.Min(240f, (Wide - 40f - gap * (n - 1)) / n), from = (Wide - wide * n - gap * (n - 1)) * 0.5f;
            return Place(p, from + i * (wide + gap), 62f, wide, 186f);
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

        void Title(string what, string more, Color c, float seconds, int size, float y) { title = what; note = more; titleColor = c; titleLeft = titleFor = seconds; titleSize = size; titleY = y; }

        public void React(Arena arena, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Locked: slide[m.Who] = 1f; break;
                case Happening.Pulled: since[m.Who] = 0f; pop[m.Who] = 1f; break;
                case Happening.Landed: shown[m.Who] = 0f; break;
                case Happening.Hit: hurt[0] = hurt[1] = Mathf.Max(hurt[0], Mathf.Clamp01(m.What / 10f)); break;
                case Happening.Woke when arena.Tops[1 - m.Who].Awake && arena.Tops[1 - m.Who].AwakeFor < 0.05f: // the same hit woke both
                    Title("BOTH BEASTS AWAKE", RipLook.Power(arena.Of(0)) + " against " + RipLook.Power(arena.Of(1)).ToLowerInvariant(), White, 1.7f, 92, 0.76f); break;
                case Happening.Woke: Title(RipLook.Name(arena.Of(m.Who)) + " AWAKES", RipLook.Power(arena.Of(m.Who)), RipLook.Of(arena.Of(m.Who)), 1.7f, 92, 0.76f); break;
                case Happening.Power: pop[m.Who] = 1f; break;
                case Happening.Saved: Title("SAVED!", "The net caught it", new Color(0.4f, 0.8f, 1f), 1.2f, 92, 0.30f); break;
                case Happening.Out: Title("RING OUT!", "", White, 1.9f, 170, 0.33f); break;
                case Happening.Toppled: Title("SPUN OUT!", "", White, 1.9f, 170, 0.33f); break;
                case Happening.Won: if (arena.End == Ending.TimeUp) Title("TIME UP", "More spin wins", White, 1.9f, 150, 0.33f); break;
            }
        }

        public void Update(Arena arena, float dt)
        {
            titleLeft -= dt;
            for (int p = 0; p < 2; p++)
            {
                pop[p] = Mathf.MoveTowards(pop[p], 0f, dt * 2.2f);
                hurt[p] = Mathf.MoveTowards(hurt[p], 0f, dt * 4f);
                slide[p] = Mathf.MoveTowards(slide[p], 0f, dt * 5f);
                since[p] += dt;
                float full = arena.Phase >= Phase.Fly ? Mathf.Clamp01(arena.Tops[p].Spin / Rules.FullSpin) : 0f;
                shown[p] = Mathf.MoveTowards(shown[p], full, dt * (full > shown[p] ? 1.4f : 4f));
                lag[p] = lag[p] < shown[p] ? shown[p] : Mathf.MoveTowards(lag[p], shown[p], dt * 0.22f);
            }
        }

        public void Draw(Arena arena)
        {
            for (int p = 0; p < 2; p++)
            {
                if (arena.Phase == Phase.Pick) Pick(arena, p);
                else if (arena.Phase == Phase.Pull || arena.Phase == Phase.Fly) Pull(arena, p);
                if (arena.Phase >= Phase.Fly) Spin(arena, p);
            }
            Banner();
        }

        static int Px(float size) => Mathf.Max(8, Mathf.RoundToInt(size * Small));

        bool Mine(int p) => viewer < 0 || viewer == p;

        // ---------------------------------------------------------------- choosing

        void Pick(Arena arena, int p)
        {
            ref var s = ref arena.Seats[p];
            var c = Make.PlayerColors[p];
            var all = Place(p, 0f, 0f, Wide, High);
            UI.Panel(all, Ink);
            UI.Panel(Place(p, p == 0 ? 0f : Wide - 10f, 0f, 10f, High), c);
            bool done = arena.Done(p);

            // What they are at, and what they have.
            for (int i = 0; i < Rules.Rows; i++)
            {
                bool now = i == s.Row, have = i < s.Row;
                var r = Place(p, 26f + i * 212f, 10f, 204f, 42f);
                if (now) UI.Panel(r, UI.Alpha(c, 0.30f));
                if (have) Card(new Rect(r.x + 4f, r.y - 3f * Small, 48f * Small, 48f * Small), i, Chosen(s.Build, i));
                string text = have ? Name(i, Chosen(s.Build, i)) : rows[i];
                UI.Text(new Rect(r.x + (have ? 52f : 0f) * Small, r.y, r.width - (have ? 52f : 0f) * Small, r.height), text, Px(have ? 18f : 22f), now ? White : have ? Pale : UI.Alpha(Pale, 0.45f), have ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, true, 0);
            }

            if (done)
            {
                for (int i = 0; i < Rules.Rows; i++) Card(Place(p, 116f + i * 172f, 74f, 152f, 152f), i, Chosen(s.Build, i));
                UI.Text(Place(p, 0f, 244f, Wide, 60f), "READY", Px(50f), c, TextAnchor.MiddleCenter, true, 2);
                bool wait = !arena.Done(1 - p);
                UI.Text(Place(p, 0f, 304f, Wide, 36f), wait ? "Waiting for the other blade" : "To the cord!", Px(24f), Pale, TextAnchor.MiddleCenter, false, 1);
                return;
            }

            int cards_ = Arena.Cards(s.Row), what = arena.Offer(s.Row, s.Card);
            var own = s.Row == 0 ? RipLook.Of((Beast)what) : Gold;
            for (int i = 0; i < cards_; i++)
            {
                bool on = i == s.Card;
                int which = arena.Offer(s.Row, i);
                var r = Spot(p, s.Row, i);
                float drop = slide[p] * (30f + i * 14f) * Small;
                r.y += drop - (on ? 6f * Small : 0f);
                if (on)
                {
                    UI.Glow(new Rect(r.x - r.width * 0.35f, r.y - r.height * 0.25f, r.width * 1.7f, r.height * 1.5f), UI.Alpha(own, 0.34f + 0.08f * UI.Pulse(5f)));
                    UI.Panel(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), own);
                }
                UI.Panel(r, on ? new Color(0.10f, 0.115f, 0.17f, 1f) : new Color(0.085f, 0.095f, 0.14f, 0.95f));
                float side = Mathf.Min(r.width - 6f * Small, r.height - 38f * Small);
                Card(new Rect(r.center.x - side * 0.5f, r.y + 4f * Small, side, side), s.Row, which, on ? 1f : 0.72f);
                UI.Text(new Rect(r.x - 6f, r.yMax - 38f * Small, r.width + 12f, 34f * Small), s.Row == 0 ? Short((Beast)which) : Name(s.Row, which), Px(s.Row == 0 ? 17f : 21f), on ? White : Pale, TextAnchor.MiddleCenter, true, 0);
            }
            UI.Text(Place(p, 10f, 262f, Wide - 20f, 48f), Does(s.Row, what), Px(33f), Color.Lerp(own, White, 0.55f), TextAnchor.MiddleCenter, true, 1);
            string keys = !Mine(p) ? "" : Controls.Say(p, viewer >= 0 ? "Click a card, or A D and SPACE" : "A  D  choose   ·   SPACE  take", "LEFT  RIGHT  choose   ·   ENTER  take", "STICK  choose   ·   A  take");
            UI.Text(Place(p, 0f, 316f, Wide, 34f), keys, Px(21f), UI.Alpha(Pale, 0.8f), TextAnchor.MiddleCenter, false, 1);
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
            const float left = 60f, wide = Wide - 120f, y = 150f, high = 84f;
            float middle = left + wide * 0.5f;
            var c = Make.PlayerColors[p];
            UI.Panel(Place(p, 0f, 24f, Wide, High - 60f), UI.Alpha(Ink, 0.86f * a));
            UI.Panel(Place(p, p == 0 ? 0f : Wide - 10f, 24f, 10f, High - 60f), UI.Alpha(c, a));

            // The gauge: worth more towards the middle.
            UI.Panel(Place(p, left - 8f, y - 8f, wide + 16f, high + 16f), new Color(0f, 0f, 0f, 0.75f * a));
            const int bars = 44;
            for (int i = 0; i < bars; i++)
            {
                float u = (i + 0.5f) / bars * 2f - 1f, off = Mathf.Abs(u), k = Mathf.Clamp01((off - gold) / (1f - gold));
                var tone = Color.Lerp(new Color(0.95f, 0.55f, 0.16f), new Color(0.42f, 0.09f, 0.16f), Mathf.Sqrt(k));
                float near = swinging && !s.Pulled ? Mathf.Clamp01(1f - Mathf.Abs(u - at) * 5f) : 0f;
                UI.Fill(Place(p, left + wide * i / bars + 2f, y + 8f * k, wide / bars - 4f, high - 16f * k), UI.Alpha(Color.Lerp(tone, White, near * 0.35f), 0.85f * a));
            }
            float half = wide * 0.5f * gold;
            float glow = s.Pulled && s.Clean ? 1f : 0.35f + 0.25f * UI.Pulse(8f);
            UI.Glow(Place(p, middle - half - 60f, y - 50f, half * 2f + 120f, high + 100f), UI.Alpha(Gold, 0.55f * glow * a));
            UI.Panel(Place(p, middle - half, y - 6f, half * 2f, high + 12f), UI.Alpha(Gold, a));
            UI.Panel(Place(p, middle - half + 5f, y, half * 2f - 10f, high * 0.42f), new Color(1f, 1f, 0.9f, 0.45f * a));

            // The needle.
            if (swinging || s.Pulled)
            {
                float n = s.Pulled ? s.Needle : at, x = middle + wide * 0.5f * Mathf.Clamp(n, -1f, 1f);
                UI.Glow(Place(p, x - 34f, y - 40f, 68f, high + 80f), new Color(1f, 1f, 1f, 0.45f * a));
                UI.Fill(Place(p, x - 6f, y - 22f, 12f, high + 44f), new Color(0f, 0f, 0f, 0.8f * a));
                UI.Fill(Place(p, x - 3.5f, y - 20f, 7f, high + 40f), UI.Alpha(White, a));
                UI.Triangle(Place(p, x - 16f, y + high + 14f, 32f, 24f), UI.Alpha(s.Pulled ? c : White, a));
            }

            // How tight the cord is by now.
            string head;
            var tint = White;
            float big = 38f;
            if (s.Pulled)
            {
                head = s.Clean ? s.Power > 0.995f ? "PERFECT PULL!" : "CLEAN PULL" : s.Power > 0.8f ? "GOOD PULL" : s.Power > 0.55f ? "SHAKY PULL" : s.Power <= Rules.Missed + 0.001f ? "TOO LATE" : "WEAK PULL";
                tint = s.Clean ? Gold : White;
                big = 46f + 26f * pop[p] * pop[p];
            }
            else head = arena.Age < Rules.PullLead ? "GET READY" : Mine(p) ? "PULL IN THE GOLD!" : "PULLING...";
            UI.Text(Place(p, 0f, 46f, Wide, 66f), head, Px(big), UI.Alpha(tint, a), TextAnchor.MiddleCenter, true, 3);
            if (s.Pulled) UI.Text(Place(p, 0f, 272f, Wide, 50f), $"Launch power {Mathf.RoundToInt(s.Power * 100f)}%", Px(30f), UI.Alpha(Color.Lerp(tint, White, 0.4f), a), TextAnchor.MiddleCenter, true, 2);
            else
            {
                string key = !Mine(p) ? "" : Controls.Say(p, viewer >= 0 ? "CLICK or SPACE" : "SPACE", "ENTER", "A");
                UI.Text(Place(p, 60f, 272f, 380f, 44f), key, Px(26f), UI.Alpha(Pale, a), TextAnchor.MiddleLeft, true, 1);
                UI.Text(Place(p, Wide - 600f, 272f, 380f, 44f), "CORD", Px(22f), UI.Alpha(Pale, a), TextAnchor.MiddleRight, true, 0);
                for (int i = 0; i < 4; i++)
                {
                    bool lit = swinging && tight >= Rules.Tight[i] - 0.001f;
                    UI.Panel(Place(p, Wide - 208f + i * 38f, 280f, 30f, 28f), lit ? UI.Alpha(i == 3 ? Gold : White, a) : new Color(1f, 1f, 1f, 0.14f * a));
                }
            }
        }

        // ---------------------------------------------------------------- fighting

        void Spin(Arena arena, int p)
        {
            ref var t = ref arena.Tops[p];
            ref var s = ref arena.Seats[p];
            var spec = arena.Specs[p];
            var c = Make.PlayerColors[p];
            var own = RipLook.Of(s.Build.Beast);
            float room = UI.W * 0.5f - 340f - 36f, y = 24f, wide = Mathf.Min(room, 580f);
            if (room < 300f) { wide = UI.W * 0.5f - 120f; y = 100f; } // under the score in a narrow window
            const float high = 40f;
            float shakes = hurt[p] * 5f * Mathf.Sin(Time.unscaledTime * 70f);
            var r = new Rect(p == 0 ? 36f : UI.W - 36f - wide, y + shakes, wide, high);

            // It empties towards the edge of the screen.
            Rect Part(float from, float to) => p == 0 ? new Rect(r.x + 4f + (wide - 8f) * from, r.y + 4f, (wide - 8f) * (to - from), high - 8f) : new Rect(r.xMax - 4f - (wide - 8f) * to, r.y + 4f, (wide - 8f) * (to - from), high - 8f);
            float now = shown[p], wake = spec.WakeAt / Rules.FullSpin;
            var fill = c;
            if (now > 0f && now < 0.2f && arena.Phase == Phase.Fight) fill = Color.Lerp(fill, UI.Danger, UI.Pulse(14f));
            if (t.Awake) UI.Panel(new Rect(r.x - 3f, r.y - 3f, wide + 6f, high + 6f), UI.Alpha(own, 0.55f + 0.35f * UI.Pulse(5f)));
            UI.Panel(r, new Color(Ink.r, Ink.g, Ink.b, 0.95f));
            if (lag[p] > now + 0.002f) UI.Fill(Part(now, lag[p]), new Color(1f, 1f, 1f, 0.75f));
            if (now > 0.004f)
            {
                UI.Fill(Part(0f, now), fill);
                var top = Part(0f, now); top.height *= 0.4f;
                UI.Fill(top, new Color(1f, 1f, 1f, 0.22f));
            }
            if (!t.Awake)
            {
                var mark = Part(wake, wake);
                UI.Fill(new Rect(mark.x - 2f, r.y - 4f, 4f, high + 8f), own);
                UI.Glow(new Vector2(mark.x, r.center.y), 26f, UI.Alpha(own, 0.4f + 0.3f * UI.Pulse(4f)));
            }
            UI.Text(new Rect(r.x + 14f, r.y, wide - 28f, high), Mathf.CeilToInt(now * Rules.FullSpin) + "", 26, White, p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true, 2);

            // The beast, and how long until it does something again; then the other three choices.
            float line = r.yMax + 10f - shakes, side = 84f, x = p == 0 ? r.x : r.xMax - side;
            var face = new Rect(x, line, side, side);
            if (t.Awake) UI.Glow(face.center, side * (0.75f + 0.35f * pop[p]), UI.Alpha(own, 0.45f + 0.5f * pop[p]));
            UI.Panel(face, Ink);
            Card(new Rect(face.x + 3f, face.y + 3f, side - 6f, side - 6f), 0, (int)s.Build.Beast, t.Awake ? 1f : 0.45f);
            float textX = p == 0 ? face.xMax + 14f : face.x - 14f - 300f;
            var align = p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            if (t.Awake)
            {
                float every = Rules.Every[(int)s.Build.Beast], ready = Mathf.Clamp01(t.SincePower / every);
                UI.Text(new Rect(textX, line + 2f, 300f, 34f), RipLook.Power(s.Build.Beast).ToUpper(), 26, Color.Lerp(own, White, 0.3f + 0.7f * pop[p]), align, true, 2);
                UI.Bar(new Rect(p == 0 ? textX : textX + 300f - 190f, line + 40f, 190f, 16f), t.SincePower < 0f ? 1f : ready, own);
            }
            else UI.Text(new Rect(textX, line + 8f, 300f, 34f), $"wakes at {Mathf.RoundToInt(spec.WakeAt)}", 22, Pale, align, false, 2);
            for (int i = 1; i < Rules.Rows; i++)
            {
                const float small = 40f;
                bool tight = wide < 480f; // no room beside the words: under them
                float cx = p == 0 ? tight ? textX + (i - 1) * (small + 6f) : r.xMax - (Rules.Rows - i) * (small + 6f) : tight ? textX + 300f - (Rules.Rows - i) * (small + 6f) : r.x + (i - 1) * (small + 6f) + 6f, cy = tight ? line + 62f : line;
                bool used = i == 3 && s.Build.Cord == Cord.Net && t.NetUsed;
                UI.Panel(new Rect(cx, cy, small, small), UI.Alpha(Ink, 0.7f));
                Card(new Rect(cx, cy, small, small), i, Chosen(s.Build, i), used ? 0.25f : 0.9f);
            }
        }

        void Banner()
        {
            if (titleLeft <= 0f) return;
            float t = titleFor - titleLeft, a = Mathf.Clamp01(titleLeft / 0.35f) * Mathf.Clamp01(t / 0.08f), size = Mathf.Lerp(1.6f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.18f), 3f));
            float k = Mathf.Min(1f, UI.W / 1500f), y = UI.H * titleY;
            UI.Glow(new Rect(UI.W * 0.5f - 700f * k, y - 170f, 1400f * k, 340f), UI.Alpha(titleColor, 0.30f * a));
            UI.Text(new Rect(0f, y - 120f, UI.W, 240f), title, Mathf.RoundToInt(titleSize * size * k), UI.Alpha(Color.Lerp(titleColor, White, 0.35f), a), TextAnchor.MiddleCenter, true, 6);
            if (note != "") UI.Text(new Rect(0f, y + titleSize * 0.55f * k, UI.W, 50f), note, Mathf.RoundToInt(34f * k), UI.Alpha(White, 0.9f * a), TextAnchor.MiddleCenter, true, 3);
        }
    }
}
