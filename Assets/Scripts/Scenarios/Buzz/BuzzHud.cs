using Buzz.Sim;
using UnityEngine;

namespace Buzz
{
    /// <summary>What's written over the picture: the charge, the way round the house, who is where on it, and what this place is called.</summary>
    public sealed class BuzzHud
    {
        static readonly Color Ink = new Color(0.05f, 0.03f, 0.03f, 0.74f), White = new Color(1f, 0.98f, 0.94f), Gold = new Color(1f, 0.76f, 0.26f), Green = new Color(0.45f, 1f, 0.62f), Ice = new Color(0.6f, 0.88f, 1f), Amber = new Color(1f, 0.58f, 0.24f);

        const float Shown = 2f;

        /// <summary>What it says when they come there. The order is Area's.</summary>
        static readonly (string name, string hint)[] cards =
        {
            ("UNDER THE TREE", "mind the train"), ("MOUNT PAPER", "one tunnel, two of you"), (null, null), ("UNDER THE COUCH", "the cat is awake"), ("THE CLOCK", "round the pendulum, up through the works"),
            (null, null), ("THE MANTELPIECE", "candles are hot"), ("THE DOLLHOUSE", "in at the attic, out at the front door"), (null, null), ("INSIDE THE WALL", "mind the wires"), ("UNDER THE SINK", "something leaks"),
            (null, null), ("THE WORKTOP", "toast, and coffee"), (null, null), ("GINGERBREAD HOUSE", "don't eat the walls"), (null, null), ("THE AIR DUCT", "mind the fan"), ("THE TREE", "all the way down"),
        };

        readonly float[] charge = new float[2], pop = new float[2], got = new float[2], hurt = new float[2], card = { 9f, 9f }, order = new float[2];
        readonly string[] said = new string[2];
        readonly Color[] saidColor = new Color[2];
        readonly int[] area = { -1, -1 }, place = new int[2];
        float time;

        public void Reset()
        {
            for (int p = 0; p < 2; p++) { charge[p] = Rules.StartCharge; pop[p] = got[p] = hurt[p] = order[p] = 0f; card[p] = 9f; area[p] = -1; place[p] = 0; said[p] = null; }
        }

        void Say(int who, string what, Color c, float how = 1f) { said[who] = what; saidColor[who] = c; pop[who] = how; }

        public void Happen(Race race, in Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Crash:
                    hurt[m.Who] = 1f;
                    Say(m.Who, m.What < 0f ? "CRASH!" : (Kind)(int)m.What switch { Kind.Train => "RUN OVER!", Kind.Pendulum => "TICK. TOCK.", Kind.Wheel => "CLOCKWORK!", Kind.Toast => "TOASTED!", Kind.Fan => "SLICED!", Kind.Bauble => "BAUBLED!", _ => "CRASH!" }, UI.Danger);
                    break;
                case Happening.Swat: hurt[m.Who] = 1f; Say(m.Who, "BAD KITTY!", UI.Danger); break;
                case Happening.Reach: Say(m.Who, "CAT!", Amber, 0.7f); break;
                case Happening.Hoop: got[m.Who] = 1f; break;
                case Happening.Shave: if (pop[m.Who] < 0.2f) Say(m.Who, "SO CLOSE!", Ice, 0.55f); break;
                case Happening.Drip: hurt[m.Who] = 0.6f; Say(m.Who, "COFFEE!", Amber); break;
                case Happening.Lost: Say(m.Who, "BACK TO THE COURSE", White); break;
                case Happening.Lap: if (m.What == Rules.Laps - 1) Say(m.Who, "LAST LAP!", Gold, 1.6f); break;
            }
        }

        public void Update(Race race, bool racing, float dt)
        {
            time += dt;
            int first = race.Leader;
            for (int p = 0; p < 2; p++)
            {
                ref var d = ref race.D[p];
                charge[p] = Mathf.Lerp(charge[p], d.Charge, 1f - Mathf.Exp(-16f * dt));
                pop[p] = Mathf.MoveTowards(pop[p], 0f, dt); got[p] = Mathf.MoveTowards(got[p], 0f, dt * 2.5f); hurt[p] = Mathf.MoveTowards(hurt[p], 0f, dt * 1.8f); order[p] = Mathf.MoveTowards(order[p], 0f, dt * 2.5f);
                card[p] += dt;
                if (racing && d.Flying && !d.Done)
                {
                    int here = (int)Course.Area(d.S + 6f); // half a second before they're in
                    if (here != area[p] && cards[here].name != null) { area[p] = here; card[p] = 0f; }
                }
                int now = first < 0 ? place[p] : first == p ? 1 : 2;
                if (now != place[p]) { place[p] = now; order[p] = 1f; }
            }
        }

        // ---------------------------------------------------------------- all of it

        public void Draw(Race race, BuzzView view, Hands[] hands, bool racing)
        {
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var r = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                GUI.BeginGroup(r); // so that nothing of one player's reaches into the other's half
                Own(race, view, view.Eye(p), hands[p], p, new Rect(0f, 0f, r.width, r.height), r.x, racing);
                GUI.EndGroup();
            }
            if (GameManager.LocalPlayer < 0) UI.Fill(new Rect(UI.W / 2f - 2f, 0f, 4f, UI.H), new Color(0.03f, 0.02f, 0.02f, 1f));
            Way(race);
        }

        void Own(Race race, BuzzView view, BuzzCamera eye, Hands hand, int p, Rect r, float left, bool racing)
        {
            ref var d = ref race.D[p];
            var mine = Make.PlayerColors[p];
            float cx = r.center.x;
            if (hurt[p] > 0f) UI.Vignette(r, new Color(0.9f, 0.12f, 0.04f, 0.4f * hurt[p]));
            if (eye != null && eye.Goggles && racing && !d.Done) Goggles(d, r);
            if (!d.Done) Charge(race, p, r);
            if (racing && !d.Done) Mouse(hand, r);
            if (racing) Place(race, p, r);
            if (racing && race.Winner < 0) Rival(race, view, eye, p, r, left);

            if (card[p] < Shown && area[p] >= 0 && !d.Done)
            {
                float a = Mathf.Clamp01(card[p] * 5f) * Mathf.Clamp01((Shown - card[p]) * 2.5f), y = UI.H * 0.24f - 10f * (1f - Mathf.Clamp01(card[p] * 5f));
                UI.Title(new Rect(cx - 420f, y, 840f, 60f), cards[area[p]].name, r.width < 1200f ? 38 : 46, UI.Alpha(White, a));
                UI.Fill(new Rect(cx - 60f * a, y + 60f, 120f * a, 3f), UI.Alpha(mine, a));
                UI.Text(new Rect(cx - 420f, y + 66f, 840f, 34f), cards[area[p]].hint, 22, UI.Alpha(White, 0.85f * a), TextAnchor.MiddleCenter, false, 2);
            }
            if (pop[p] > 0f && !string.IsNullOrEmpty(said[p]) && !d.Done)
            {
                float a = Mathf.Clamp01(pop[p] / 0.3f), big = 1f + 0.35f * Mathf.Clamp01(1f - (1f - Mathf.Min(1f, pop[p])) * 8f);
                UI.Text(new Rect(cx - 400f, UI.H * 0.62f, 800f, 74f), said[p], Mathf.RoundToInt(46f * big), UI.Alpha(saidColor[p], a), TextAnchor.MiddleCenter, true, 3);
            }
            if (racing && d.Towing) UI.Text(new Rect(cx - 220f, UI.H - 206f, 440f, 34f), "TAKING THEIR CHARGE", 23, UI.Alpha(Green, 0.6f + 0.4f * UI.Pulse(8f)), TextAnchor.MiddleCenter, true, 2);
            else if (racing && race.D[1 - p].Towing) UI.Text(new Rect(cx - 220f, UI.H - 206f, 440f, 34f), "THEY'RE TAKING YOURS", 23, UI.Alpha(Amber, 0.6f + 0.4f * UI.Pulse(8f)), TextAnchor.MiddleCenter, true, 2);
            else if (racing && race.Time < 7f) UI.Text(new Rect(cx - 380f, UI.H - 206f, 760f, 34f), "Let go and it follows the lights by itself. Hold boost on the straights.", 22, UI.Alpha(White, 0.9f * Mathf.Clamp01(7f - race.Time)), TextAnchor.MiddleCenter, false, 2);
            if (d.Done && race.Winner >= 0) Finish(race, p, r); // the joiner is there a moment before the host says who was first
        }

        /// <summary>The charge: a battery along the bottom.</summary>
        void Charge(Race race, int p, Rect r)
        {
            ref var d = ref race.D[p];
            const float w = 420f, h = 30f; float x = r.center.x - w / 2f, y = UI.H - 92f, k = Mathf.Clamp01(charge[p]);
            bool low = d.Charge < 0.08f;
            var c = d.Fizz > 0f ? Amber : d.Boosting ? Color.Lerp(Gold, White, 0.4f * UI.Pulse(22f)) : low ? UI.Danger : Color.Lerp(Amber, Green, Mathf.Clamp01(k * 1.6f));
            if (got[p] > 0f || d.Shaved > 0f) UI.Glow(new Rect(x - 70f, y - 70f, w + 140f, h + 140f), UI.Alpha(got[p] > 0f ? Gold : Ice, 0.5f * Mathf.Max(got[p], d.Shaved > 0f ? 0.6f : 0f)));
            UI.Panel(new Rect(x - 7f, y - 7f, w + 14f, h + 14f), Ink);
            UI.Panel(new Rect(x + w + 8f, y + 5f, 9f, h - 10f), Ink);
            UI.Panel(new Rect(x, y, w, h), new Color(1f, 1f, 1f, 0.10f));
            const int cells = 12;
            for (int i = 0; i < cells; i++)
            {
                float on = Mathf.Clamp01(k * cells - i);
                if (on > 0.02f) UI.Fill(new Rect(x + 4f + i * (w - 8f) / cells + 1.5f, y + 4f, ((w - 8f) / cells - 3f) * on, h - 8f), UI.Alpha(c, 0.92f));
            }
            UI.Text(new Rect(x, y + h + 6f, w, 26f), d.Boosting ? "BOOST" : low ? "HOOPS AND NARROW GAPS CHARGE IT" : "CHARGE", 17, UI.Alpha(White, 0.75f), TextAnchor.MiddleCenter, true, 1);
        }

        /// <summary>Where the mouse holds the stick: only while it does.</summary>
        static void Mouse(Hands hand, Rect r)
        {
            float far = hand.Mouse.magnitude, a = Mathf.Clamp01((far - 0.06f) * 4f) * 0.7f;
            if (a <= 0f) return;
            Vector2 mid = new Vector2(r.center.x, r.height * 0.5f), at = mid + new Vector2(hand.Mouse.x, -hand.Mouse.y) * 130f;
            for (int i = 1; i < 6; i++) UI.Circle(Vector2.Lerp(mid, at, i / 6f), 2.5f, UI.Alpha(White, a * 0.4f));
            UI.Circle(at, 9f, UI.Alpha(Color.black, a * 0.5f));
            UI.Circle(at, 6.5f, UI.Alpha(White, a));
        }

        void Place(Race race, int p, Rect r)
        {
            ref var d = ref race.D[p];
            var at = new Rect(r.x + 26f, UI.H - 150f, 170f, 112f);
            UI.Panel(at, Ink);
            bool first = place[p] == 1;
            int size = Mathf.RoundToInt(66f * (1f + 0.4f * order[p]));
            UI.Title(new Rect(at.x, at.y + 2f, at.width, 74f), place[p] == 0 ? "-" : first ? "1st" : "2nd", size, place[p] == 0 ? UI.Muted : first ? Gold : White);
            UI.Text(new Rect(at.x, at.y + 76f, at.width, 28f), "LAP " + Mathf.Min(Rules.Laps, d.Lap + 1) + " OF " + Rules.Laps, 19, UI.Alpha(White, 0.8f), TextAnchor.MiddleCenter, true, 1);
        }

        /// <summary>A mark over the rival, and how far they are.</summary>
        static void Rival(Race race, BuzzView view, BuzzCamera eye, int p, Rect r, float left)
        {
            if (eye == null) return;
            ref var o = ref race.D[1 - p];
            var s = eye.Camera.WorldToScreenPoint(o.Pos + view.Drone(1 - p).Off + Vector3.up * 0.34f);
            float apart = (o.Pos - race.D[p].Pos).magnitude; // side by side nobody needs telling
            if (s.z < 0.6f || apart < 1.5f || o.State == State.Tumbling) return;
            var at = new Vector2(s.x / UI.Scale - left, (Screen.height - s.y) / UI.Scale);
            if (at.x < 20f || at.x > r.width - 20f || at.y < 200f || at.y > r.height - 170f) return;
            float a = Mathf.Clamp01((apart - 1.5f) * 1.4f) * Mathf.Clamp01((46f - s.z) / 10f);
            UI.Text(new Rect(at.x - 60f, at.y - 34f, 120f, 24f), (apart * 0.1f).ToString("0.0") + " m", 17, UI.Alpha(White, 0.9f * a), TextAnchor.MiddleCenter, true, 1);
            UI.Text(new Rect(at.x - 20f, at.y - 18f, 40f, 26f), "v", 24, UI.Alpha(Make.PlayerColors[1 - p], a), TextAnchor.MiddleCenter, true, 2);
        }

        /// <summary>What a pilot sees in their goggles, on top of the picture.</summary>
        void Goggles(in Drone d, Rect r)
        {
            var c = new Color(0.9f, 1f, 0.92f, 0.55f);
            float cx = r.center.x, cy = r.height / 2f;
            for (int i = -1; i <= 1; i += 2) { UI.Fill(new Rect(cx + i * 46f - (i < 0 ? 40f : 0f), cy - 1.5f, 40f, 3f), c); UI.Fill(new Rect(cx - 1.5f, cy + i * 22f - (i < 0 ? 12f : 0f), 3f, 12f), c); }
            UI.Corners(new Rect(r.x + 60f, 210f, r.width - 120f, r.height - 420f), UI.Alpha(c, 0.4f));
            if (Mathf.Repeat(time, 1.2f) < 0.8f) UI.Circle(new Vector2(r.x + 96f, 246f), 7f, new Color(1f, 0.15f, 0.1f, 0.9f));
            UI.Text(new Rect(r.x + 112f, 230f, 120f, 32f), "REC", 20, c, TextAnchor.MiddleLeft, true, 1);
            UI.Text(new Rect(r.xMax - 300f, 230f, 204f, 32f), (d.Speed * 0.36f).ToString("0.0") + " km/h", 20, c, TextAnchor.MiddleRight, true, 1);
            UI.Text(new Rect(r.xMax - 300f, 258f, 204f, 32f), (d.Pos.y * 0.1f).ToString("0.00") + " m up", 20, c, TextAnchor.MiddleRight, true, 1);
        }

        /// <summary>The way round, as a line: each place a piece of it, and the two of them on it.</summary>
        static void Way(Race race)
        {
            float w = Mathf.Min(760f, UI.W * 0.46f), x = UI.W / 2f - w / 2f, y = 152f;
            UI.Panel(new Rect(x - 26f, y - 24f, w + 52f, 48f), Ink);
            int all = cards.Length;
            for (int i = 0; i < all; i++)
            {
                float from = Course.Start((Area)i) / Course.Length, to = i + 1 < all ? Course.Start((Area)(i + 1)) / Course.Length : 1f;
                UI.Fill(new Rect(x + from * w + 1f, y - 3f, (to - from) * w - 2f, 6f), new Color(1f, 1f, 1f, cards[i].name != null ? 0.38f : 0.16f));
            }
            for (int i = 0; i < 6; i++) UI.Fill(new Rect(x + w - 6f + i % 2 * 6f, y - 15f + i / 2 * 10f, 6f, 5f), White); // the line is chequered
            for (int i = 0; i < 6; i++) UI.Fill(new Rect(x + w - i % 2 * 6f, y - 10f + i / 2 * 10f, 6f, 5f), White);
            int front = race.Leader;
            for (int k = 0; k < 2; k++)
            {
                int p = front == 0 ? 1 - k : k; // whoever leads on top
                ref var d = ref race.D[p];
                float t = d.Done ? 1f : Mathf.Repeat(Mathf.Max(0f, d.S) / Course.Length, 1f);
                var at = new Vector2(x + w * t, y);
                UI.Circle(at, 12f, White);
                UI.Circle(at, 9.5f, Make.PlayerColors[p]);
            }
            float gap = Mathf.Abs(race.D[0].Best - race.D[1].Best);
            if (front >= 0 && gap > 1f && race.Winner < 0)
                UI.Text(new Rect(UI.W / 2f - 200f, y + 26f, 400f, 32f), $"{gap * 0.1f:0.0} m ahead", 21, Make.PlayerColors[front], TextAnchor.MiddleCenter, true, 2);
        }

        static string Clock(float t) => $"{(int)(t / 60f)}:{t % 60f:00.00}";

        static void Finish(Race race, int p, Rect r)
        {
            ref var d = ref race.D[p];
            bool won = race.Winner == p;
            float a = Mathf.Clamp01((race.Time - d.Finished) * 3f), y = UI.H - 210f;
            UI.Panel(new Rect(r.center.x - 210f, y, 420f, 108f), UI.Alpha(Ink, 0.84f * a));
            UI.Fill(new Rect(r.center.x - 186f, y + 98f, 372f, 4f), UI.Alpha(Make.PlayerColors[p], a));
            UI.Text(new Rect(r.center.x - 200f, y + 8f, 400f, 34f), won ? "FIRST HOME" : "SECOND", 24, UI.Alpha(won ? Gold : UI.Muted, a), TextAnchor.MiddleCenter, true, 1);
            UI.Text(new Rect(r.center.x - 200f, y + 36f, 400f, 62f), Clock(d.Finished), 50, UI.Alpha(White, a), TextAnchor.MiddleCenter, true, 2);
        }
    }
}
