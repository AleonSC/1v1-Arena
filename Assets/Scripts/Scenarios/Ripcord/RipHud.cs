using System.Collections.Generic;
using Rip.Sim;
using UnityEngine;

namespace Rip
{
    /// <summary>What's written over the picture: the cards, the gauge for the pull, how much spin is left, what can be shouted, and what has been.</summary>
    public sealed class RipHud
    {
        static readonly Color Ink = new Color(0.063f, 0.071f, 0.122f, 0.90f), White = new Color(1f, 0.98f, 0.94f), Gold = new Color(1f, 0.78f, 0.25f), Pale = new Color(0.72f, 0.77f, 0.86f);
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
                    else if (what == Outcome.Slipped) Slam("Slipped", 1.1f, 0.24f);
                    else if (what == Outcome.Braced) Slam("Braced", 1.1f, 0.24f);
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

        void Pick(Arena arena, int p)
        {
            ref var s = ref arena.Seats[p];
            var c = RipLook.Player(p);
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
            string keys = !Mine(p) ? "" : Controls.Say("Click a card, or A D and SPACE", "STICK  choose   ·   A  take");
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
            var c = RipLook.Player(p);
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
                string key = !Mine(p) ? "" : Controls.Say("CLICK or SPACE", "A");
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

        /// <summary>How much smaller everything is in a narrow window.</summary>
        static float Tight => Mathf.Clamp(UI.W / 1620f, 0.45f, 1f);

        /// <summary>How much spin is left, and what its beast is up to.</summary>
        void Gauge(Arena arena, int p)
        {
            ref var t = ref arena.Tops[p];
            var spec = arena.Specs[p];
            var beast = arena.Of(p);
            Color c = RipLook.Player(p), own = RipLook.Of(beast);
            float k = Tight, s = p == 0 ? 1f : -1f, shakes = hurt[p] * 5f * Mathf.Sin(Time.unscaledTime * 70f), top = 34f + shakes;
            // As if it were the first player's; the second one's is the mirror image.
            Rect R(float x, float y, float w, float h) => p == 0 ? new Rect(x * k, y * k, w * k, h * k) : new Rect(UI.W - (x + w) * k, y * k, w * k, h * k);
            void S(float x, float y, float w, float h, float lean, Color col) => UI.Slab(R(x, y, w + lean, h), col, lean * s * k);

            S(56f, top, 654f, 74f, 26f, UI.Alpha(RipLook.Ink, 0.80f));
            S(56f, top, 10f, 74f, 26f, c);
            // It empties towards the edge of the screen.
            const float full = 480f, x0 = 190f;
            float y0 = top + 38f, now = shown[p], wake = spec.WakeAt / Rules.FullSpin;
            S(x0, y0, full, 22f, 14f, new Color(0f, 0f, 0f, 0.55f));
            if (lag[p] > now + 0.002f) S(x0, y0, full * lag[p], 22f, 14f, UI.Alpha(RipLook.Paper, 0.85f));
            var fill = now > 0f && now < 0.2f && arena.Phase == Phase.Fight ? Color.Lerp(c, RipLook.Paper, 0.6f * UI.Pulse(14f)) : c;
            if (now > 0.004f)
            {
                S(x0, y0, full * now, 22f, 14f, fill);
                if (now > 0.03f) S(x0 + 11f, y0 + 2f, full * now - 6f, 6f, 4f, UI.Alpha(RipLook.Paper, 0.45f));
            }
            if (!t.Awake) S(x0 + full * wake - 2f, y0 - 4f, 5f, 30f, 19f, Color.Lerp(own, RipLook.Paper, 0.35f * UI.Pulse(4f))); // where it wakes
            var side = p == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            Heavy(R(204f, top + 3f, 420f, 34f), RipLook.Name(beast), 25f * k, RipLook.Paper, side);
            Numbers(R(68f, top + 6f, 120f, 62f), Mathf.CeilToInt(now * Rules.FullSpin).ToString(), 52f * k, c);

            // Under it: what the beast can do, and when.
            float y1 = top + 80f, charge = t.Awake ? arena.Charge(p) : 0f;
            string note = t.Awake ? RipLook.Power(beast).ToUpper() : "WAKES AT " + Mathf.RoundToInt(spec.WakeAt);
            float wide = 230f;
            if (t.Awake && ready[p] > 0f) S(174f, y1 - 3f, wide + 6f, 30f, 10f, UI.Alpha(RipLook.Paper, ready[p] * (0.55f + 0.45f * UI.Pulse(6f))));
            S(177f, y1, wide, 24f, 8f, UI.Alpha(RipLook.Ink, 0.80f));
            if (charge > 0f) S(177f, y1, wide * charge, 24f, 8f, UI.Alpha(own, charge >= 1f ? 1f : 0.55f));
            if (pop[p] > 0f && t.Awake) S(177f, y1, wide, 24f, 8f, UI.Alpha(RipLook.Paper, pop[p]));
            Heavy(R(192f, y1, wide - 14f, 24f), note, 15f * k, charge >= 1f ? RipLook.Ink : t.Awake ? RipLook.Paper : UI.Alpha(RipLook.Paper, 0.8f), side);
            // And how soon they can shout again.
            float breath = arena.Breath(p);
            S(177f + wide + 12f, y1 + 7f, 110f, 9f, 3f, UI.Alpha(RipLook.Ink, 0.80f));
            S(177f + wide + 14f, y1 + 9f, 106f * breath, 5f, 2f, UI.Alpha(RipLook.Paper, breath >= 1f ? 1f : 0.7f));
            // A net that is still there, if they have one.
            if (arena.Seats[p].Build.Cord == Cord.Net) Card(R(177f + wide + 140f, y1 - 2f, 30f, 30f), 3, (int)Cord.Net, t.NetUsed ? 0.25f : 1f);
        }

        static void Heavy(Rect r, string text, float size, Color c, TextAnchor align) => UI.Title(r, text, Mathf.Max(8, Mathf.RoundToInt(size)), c, align);

        /// <summary>The same with a dark line round it.</summary>
        static void Numbers(Rect r, string text, float size, Color c)
        {
            float line = Mathf.Max(1.5f, size * 0.06f);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; Heavy(new Rect(r.x + Mathf.Cos(a) * line, r.y + Mathf.Sin(a) * line, r.width, r.height), text, size, RipLook.Ink, TextAnchor.MiddleCenter); }
            Heavy(r, text, size, c, TextAnchor.MiddleCenter);
        }

        static readonly Shout[] shouts = { Shout.Attack, Shout.Counter, Shout.Defend, Shout.Flee };
        static readonly string[] keys = { "W", "D", "A", "S" }, beats = { "beats FLEE", "beats ATTACK", "beats COUNTER", "beats DEFEND" };
        static readonly Vector2[] spots = { new Vector2(0f, -66f), new Vector2(124f, 0f), new Vector2(-124f, 0f), new Vector2(0f, 66f) };

        /// <summary>The four shouts, one for each way, and the beast. Whoever has just shouted has to breathe in first.</summary>
        void Wheel(Arena arena, int p)
        {
            ref var t = ref arena.Tops[p];
            float k = Tight, show = wheel, breath = arena.Breath(p);
            var middle = new Vector2(p == 0 ? 300f * k : UI.W - 300f * k, UI.H - 142f * k + (1f - show) * 60f);
            void S(float x, float y, float w, float h, float lean, Color col) => UI.Slab(new Rect(middle.x + (x - (w + lean) * 0.5f) * k, middle.y + (y - h * 0.5f) * k, (w + lean) * k, h * k), UI.Alpha(col, col.a * show), lean * k);

            var doing = arena.Doing(p);
            for (int i = 0; i < 4; i++)
            {
                var what = shouts[i];
                var c = RipLook.Of(what);
                var o = spots[i];
                bool on = what == doing, dim = !on && !arena.CanShout(p);
                float w = on ? 236f : 222f, h = on ? 56f : 50f, a = dim ? 0.42f : 1f;
                S(o.x, o.y, w + 6f, h + 6f, 12f, on ? RipLook.Paper : UI.Alpha(c, a));
                S(o.x, o.y, w, h, 12f, on ? c : UI.Alpha(RipLook.Ink, dim ? 0.72f : 0.93f));
                float kx = o.x - w * 0.5f + 26f;
                S(kx, o.y, 34f, h - 16f, 7f, on ? RipLook.Ink : UI.Alpha(c, a));
                Key(new Vector2(middle.x + (kx + 0.5f) * k, middle.y + o.y * k), i, k, UI.Alpha(on ? c : RipLook.Ink, show));
                var words_ = new Rect(middle.x + (o.x - w * 0.5f + 48f) * k, middle.y + (o.y - h * 0.5f) * k, (w - 58f) * k, h * k);
                var ink = UI.Alpha(on ? RipLook.Ink : RipLook.Paper, show * (dim ? 0.6f : 1f));
                Heavy(new Rect(words_.x, words_.y + 3f * k, words_.width, h * 0.58f * k), RipLook.Word(what), 22f * k, ink, TextAnchor.MiddleCenter);
                UI.Note(new Rect(words_.x, words_.y + h * 0.56f * k, words_.width, h * 0.34f * k), beats[i], Mathf.Max(8, Mathf.RoundToInt(14f * k)), UI.Alpha(on ? RipLook.Ink : Color.Lerp(c, RipLook.Paper, 0.35f), show * (dim ? 0.6f : 1f)), TextAnchor.MiddleCenter);
            }
            S(0f, 110f, 236f, 12f, 4f, UI.Alpha(RipLook.Ink, 0.82f));
            if (breath > 0.01f) { float w = 230f * breath; S((w - 230f) * 0.5f, 110f, w, 8f, 3f, RipLook.Paper); }

            // Once it is awake: its own key, over the others.
            if (!t.Awake) return;
            var own = RipLook.Of(arena.Of(p));
            float charge = arena.Charge(p), up = -132f, glow = ready[p] * UI.Pulse(6f);
            bool can = arena.CanCall(p);
            S(0f, up, 300f + 6f + 8f * glow, 58f + 6f + 8f * glow, 14f, can ? RipLook.Paper : UI.Alpha(own, 0.5f));
            S(0f, up, 300f, 58f, 14f, UI.Alpha(RipLook.Ink, 0.93f));
            if (charge > 0.02f) { float w = 300f * charge; S((w - 300f) * 0.5f, up, w, 58f, 14f, UI.Alpha(own, can ? 1f : 0.4f)); }
            string key = Controls.Say("SPACE", "A");
            float cap = Mathf.Max(38f, UI.MeasureTitle(key, 17) + 18f);
            S(-150f + cap * 0.5f + 14f, up, cap, 40f, 9f, UI.Alpha(can ? RipLook.Ink : own, can ? 1f : 0.55f));
            Heavy(new Rect(middle.x + (-150f + 14f) * k, middle.y + (up - 20f) * k, (cap + 9f) * k, 40f * k), key, 17f * k, UI.Alpha(can ? own : RipLook.Ink, show), TextAnchor.MiddleCenter);
            string call = RipLook.Power(arena.Of(p)).ToUpper() + "!";
            float left = -150f + 14f + cap + 14f, room = 300f - (cap + 14f + 26f);
            int size = 26;
            while (size > 12 && UI.MeasureTitle(call, size) > room) size--;
            Heavy(new Rect(middle.x + left * k, middle.y + (up - 29f) * k, room * k, 58f * k), call, size * k, UI.Alpha(can ? RipLook.Ink : RipLook.Paper, show * (can ? 1f : 0.7f)), TextAnchor.MiddleCenter);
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
            var at = new Vector2(Mathf.Clamp(mouth.x * UI.W + s * 34f * k, 6f, UI.W - 6f), Mathf.Clamp((1f - mouth.y) * UI.H - 4f * k, 150f * Tight + h - point.y * k, UI.H * 0.62f));
            // With somebody high up it hangs below its point, clear of what is written along the top.
            bool under = at.y - point.y * k < 150f * Tight;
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
