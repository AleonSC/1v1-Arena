using Moon.Sim;
using UnityEngine;

namespace Moon
{
    /// <summary>What each of the two sees over their own view: how they're doing, what they have left, and what they hear.</summary>
    public sealed class MoonHud
    {
        static readonly Color Ink = new Color(0.035f, 0.045f, 0.075f, 0.72f), Moonlit = new Color(0.72f, 0.82f, 1f), Gold = new Color(1f, 0.78f, 0.4f), Blood = new Color(0.93f, 0.2f, 0.17f),
            Sick = new Color(0.55f, 0.8f, 0.25f), Steel = new Color(0.86f, 0.9f, 0.96f), Faint = new Color(1f, 1f, 1f, 0.2f);

        const int Most = 5;
        struct Arc { public Vector3 At; public float Left, Loud; }

        sealed class Own
        {
            public string News = ""; public Color Color; public float NewsLeft;
            public float Lost = 1f, Hold, Flash, Hurt, HurtFrom, Hit, Marks, Big;
            public readonly Arc[] Heard = new Arc[Most];
            public int NextArc;
            public Vector3 HurtWay;
        }

        readonly Own[] own = { new Own(), new Own() };
        public readonly Armoury[] Picks = new Armoury[2];
        bool silent; // the round ended with an assassination

        public MoonHud(MoonAudio audio) { for (int p = 0; p < 2; p++) Picks[p] = new Armoury(p, audio); }

        void News(int who, string what, Color c, float seconds = 1.3f) { own[who].News = what; own[who].Color = c; own[who].NewsLeft = seconds; }

        // ---------------------------------------------------------------- what happens

        public void React(MoonState s, Cue c)
        {
            int who = c.Who;
            switch (c.Kind)
            {
                case CueKind.Hit: case CueKind.HeavyHit: case CueKind.KunaiHit: case CueKind.DartHit: case CueKind.SpikeStep:
                    own[who].Hurt = c.Kind == CueKind.HeavyHit ? 1f : 0.7f;
                    own[who].HurtWay = c.Dir;
                    own[1 - who].Hit = 0.28f; own[1 - who].Marks = c.Kind == CueKind.KunaiHit && c.Size > 0f || c.Kind == CueKind.HeavyHit ? 1f : 0f;
                    own[1 - who].Big = 3f;
                    if (c.Kind == CueKind.DartHit) News(who, "POISONED", Sick);
                    if (c.Kind == CueKind.SpikeStep) News(who, "CALTROPS", Blood);
                    break;
                case CueKind.Parry: News(who, "PERFECT PARRY", Gold); News(1 - who, "PARRIED", Blood); break;
                case CueKind.Catch: News(who, "BLADE CAUGHT", Gold); News(1 - who, "CAUGHT", Blood); break;
                case CueKind.Clash: News(0, "CLASH", Steel, 0.7f); News(1, "CLASH", Steel, 0.7f); break;
                case CueKind.Break: News(who, "GUARD BROKEN", Blood, 1.6f); News(1 - who, "GUARD BROKEN", Gold); break;
                case CueKind.DoublePop: News(1 - who, "ONLY A LOG", UI.Muted); break;
                case CueKind.Begin: silent = false; break;
                case CueKind.Kill: silent = true; break;
                case CueKind.Marked: News(0, "NOBODY CAN HIDE NOW", Gold, 3f); News(1, "NOBODY CAN HIDE NOW", Gold, 3f); break;
                case CueKind.Heard:
                {
                    var o = own[who];
                    // Steps come one after the other: one mark that moves is easier to read than a row of them.
                    int at = -1;
                    for (int i = 0; i < Most; i++) if (o.Heard[i].Left > 0f && (o.Heard[i].At - c.At).sqrMagnitude < 12f) at = i;
                    if (at < 0) at = o.NextArc++ % Most;
                    o.Heard[at] = new Arc { At = c.At, Left = 1.1f, Loud = c.Size };
                    break;
                }
            }
        }

        public void Tick(MoonState s, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                var o = own[p];
                float health = s.Ninjas[p].Health / Rules.Health;
                if (health < o.Lost - 0.001f) { if ((o.Hold += dt) > 0.5f) o.Lost = Mathf.MoveTowards(o.Lost, health, dt * 0.6f); }
                else { o.Lost = health; o.Hold = 0f; }
                o.NewsLeft -= dt; o.Hit -= dt; o.Big -= dt;
                o.Hurt = Mathf.MoveTowards(o.Hurt, 0f, dt * 1.3f);
                for (int i = 0; i < Most; i++) o.Heard[i].Left -= dt;
                if (s.Stage == Stage.Pick || s.Stage == Stage.Count) { o.Hurt = o.NewsLeft = o.Big = 0f; for (int i = 0; i < Most; i++) o.Heard[i].Left = 0f; }
                Picks[p].Tick(s, dt);
            }
        }

        // ---------------------------------------------------------------- drawing

        public void Draw(MoonState s, MoonView view)
        {
            int shown = 0;
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                shown++;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                if (s.Stage == Stage.Pick) Picks[p].Draw(v, s);
                else Draw(s, view, v, p);
            }
            if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0.01f, 0.012f, 0.02f, 1f));
        }

        void Draw(MoonState s, MoonView view, Rect v, int p)
        {
            Figure me = s.Ninjas[p], foe = s.Ninjas[1 - p];
            var o = own[p];
            float fog = view.Fog(p);
            if (fog > 0f) { UI.Fill(v, new Color(0.13f, 0.14f, 0.17f, 0.96f * fog)); UI.Glow(new Rect(v.x - 200f, v.y - 200f, v.width + 400f, v.height + 400f), new Color(0.3f, 0.32f, 0.37f, 0.25f * fog)); }
            if (o.Hurt > 0f) UI.Vignette(v, new Color(0.55f, 0.02f, 0.02f, 0.6f * o.Hurt));
            if (me.Poison > 0f) UI.Vignette(v, new Color(0.16f, 0.3f, 0.03f, 0.35f + 0.15f * UI.Pulse(5f)));

            Rounds(s, v);
            if (s.Stage == Stage.Count) { Begins(s, v); return; }
            if (s.Stage != Stage.Fight) { Ends(s, v, p); return; }

            Vector2 mid = v.center;
            Ears(view.Camera(p), o, me, mid);
            if (o.Hurt > 0f && o.HurtWay.sqrMagnitude > 0.01f)
                UI.HurtArc(mid, Mathf.DeltaAngle(me.Yaw, Mathf.Atan2(-o.HurtWay.x, -o.HurtWay.z) * Mathf.Rad2Deg), o.Hurt);
            Sight(me, o, mid);
            Rival(view, foe, o, v, p);
            if (o.NewsLeft > 0f) UI.Title(new Rect(v.x, 250f, v.width, 56f), o.News, 42, UI.Alpha(o.Color, Mathf.Clamp01(o.NewsLeft * 3f)));
            Life(me, o, v, p);
            Belt(me, v, p);
            Prompt(s, me, v, p);
        }

        /// <summary>Who has won how many: two moons each, under the clock.</summary>
        static void Rounds(MoonState s, Rect v)
        {
            float y = 170f;
            for (int p = 0; p < 2; p++)
                for (int i = 0; i < MoonSim.Needed; i++)
                {
                    var at = new Vector2(v.center.x + (p == 0 ? -1f : 1f) * (22f + i * 28f), y);
                    bool won = i < s.Ninjas[p].Wins;
                    UI.Circle(at, 11f, new Color(0f, 0f, 0f, 0.55f));
                    UI.Circle(at, 8.5f, won ? Make.PlayerColors[p] : UI.Alpha(Color.Lerp(Make.PlayerColors[p], Color.black, 0.6f), 0.7f));
                    if (won) UI.Glow(at, 20f, UI.Alpha(Make.PlayerColors[p], 0.4f));
                }
        }

        static void Begins(MoonState s, Rect v)
        {
            float k = s.Clock - Mathf.Floor(s.Clock);
            UI.Text(new Rect(v.x, 300f, v.width, 40f), "ROUND " + s.Round, 26, UI.Alpha(Color.white, 0.85f));
            UI.Text(new Rect(v.x, 330f, v.width, 170f), Mathf.CeilToInt(s.Clock).ToString(), Mathf.RoundToInt(96 + 34 * k), UI.Alpha(Color.white, Mathf.Clamp01(k * 3f)), TextAnchor.MiddleCenter, true, 4);
        }

        void Ends(MoonState s, Rect v, int p)
        {
            float t = s.Stage == Stage.Over ? 1f : Mathf.Clamp01((s.Clock - 0.9f) / 0.35f);
            if (t <= 0f) return;
            bool draw = s.RoundWinner < 0, won = s.RoundWinner == p;
            string head = draw ? "DRAW" : won ? "YOU WIN THE ROUND" : Make.PlayerName(1 - p).ToUpperInvariant() + " WINS THE ROUND";
            var band = new Rect(v.x, 770f, v.width, 132f);
            UI.Fill(band, new Color(0.01f, 0.015f, 0.03f, 0.72f * t));
            UI.Title(new Rect(band.x, band.y + 18f, band.width, 60f), head, v.width < 1000f ? 42 : 52, UI.Alpha(draw ? Color.white : Make.PlayerColors[s.RoundWinner], t));
            UI.Text(new Rect(band.x, band.y + 80f, band.width, 34f), silent ? "ASSASSINATED" : s.Ninjas[0].Wins + "  :  " + s.Ninjas[1].Wins, 24, UI.Alpha(UI.Muted, t), TextAnchor.MiddleCenter, true, 1);
        }

        /// <summary>What it hears but doesn't see: arcs round the middle, thicker the louder.</summary>
        static void Ears(Camera cam, Own o, Figure me, Vector2 mid)
        {
            foreach (var a in o.Heard)
            {
                if (a.Left <= 0f) continue;
                Vector3 off = a.At - me.Pos;
                float to = Mathf.DeltaAngle(cam.transform.eulerAngles.y, Mathf.Atan2(off.x, off.z) * Mathf.Rad2Deg), seen = Mathf.Clamp01(a.Left * 1.6f) * (0.35f + 0.6f * a.Loud), far = 205f + 26f * (1f - Mathf.Clamp01(a.Left));
                for (int ring = 0; ring < 3; ring++)
                {
                    if (ring > 0 && a.Loud < ring * 0.33f) break;
                    int half = 6 - ring;
                    for (int k = -half; k <= half; k++)
                    {
                        float r = (to + k * 2.1f) * Mathf.Deg2Rad;
                        UI.Circle(mid + new Vector2(Mathf.Sin(r), -Mathf.Cos(r)) * (far + ring * 13f), 3.4f - Mathf.Abs(k) * 0.25f, UI.Alpha(Moonlit, seen * (1f - ring * 0.25f)));
                    }
                }
            }
        }

        static void Sight(Figure me, Own o, Vector2 mid)
        {
            if (!me.Alive) return;
            if (!me.IsShadow) { UI.Circle(mid, 3.6f, new Color(0f, 0f, 0f, 0.5f)); UI.Circle(mid, 2.3f, new Color(1f, 1f, 1f, 0.85f)); }
            UI.HitMarker(mid, o.Hit, o.Marks);
            // Three cuts in a row, and the heavy is at its best.
            for (int i = 0; i < me.Flow; i++)
            {
                var at = mid + new Vector2((i - (me.Flow - 1) * 0.5f) * 22f, 46f);
                bool full = me.Flow >= Rules.Flow;
                if (full) UI.Glow(at, 18f + 6f * UI.Pulse(9f), UI.Alpha(Gold, 0.55f));
                UI.Circle(at, 7f, new Color(0f, 0f, 0f, 0.6f));
                UI.Circle(at, 5f, full ? Gold : Steel);
            }
            if (me.Held && me.Stun > 0f)
            {
                var r = new Rect(mid.x - 70f, mid.y + 74f, 140f, 12f);
                UI.Bar(r, me.Stun / Rules.BreakStun, Blood);
                UI.Text(new Rect(r.x - 60f, r.y + 12f, r.width + 120f, 30f), me.Act == Act.Downed ? "DOWN" : "STUNNED", 20, Blood, TextAnchor.MiddleCenter, true, 1);
            }
        }

        static bool On(Camera cam, Rect v, Vector3 world, out Vector2 at)
        {
            var q = cam.WorldToViewportPoint(world);
            at = new Vector2(v.x + q.x * v.width, (1f - q.y) * UI.H);
            return q.z > 0f && q.x > 0f && q.x < 1f && q.y > 0f && q.y < 1f;
        }

        /// <summary>How the rival is doing, over their head, for a moment after they were hit.</summary>
        static void Rival(MoonView view, Figure foe, Own o, Rect v, int p)
        {
            if (o.Big <= 0f || !foe.Seen || !foe.Alive || !On(view.Camera(p), v, view.HeadOf(1 - p) + Vector3.up * 0.42f, out var at)) return;
            float a = Mathf.Clamp01(o.Big * 2f);
            var r = new Rect(at.x - 52f, at.y - 7f, 104f, 9f);
            UI.Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), new Color(0f, 0f, 0f, 0.6f * a));
            UI.Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(foe.Health / Rules.Health), r.height), UI.Alpha(Make.PlayerColors[1 - p], a));
            if (foe.Guard < 0.98f) UI.Fill(new Rect(r.x, r.yMax + 3f, r.width * Mathf.Clamp01(foe.Guard), 4f), UI.Alpha(Steel, a));
        }

        static void Life(Figure me, Own o, Rect v, int p)
        {
            var r = new Rect(v.x + 34f, UI.H - 92f, 330f, 24f);
            float k = Mathf.Clamp01(me.Health / Rules.Health);
            UI.Panel(new Rect(r.x - 12f, r.y - 42f, r.width + 24f, 104f), Ink);
            bool hid = !me.Seen;
            UI.Text(new Rect(r.x, r.y - 36f, r.width, 30f), hid ? "UNSEEN" : "SEEN", 18, hid ? Moonlit : Blood, TextAnchor.MiddleLeft, true, 1);
            UI.Text(new Rect(r.x, r.y - 36f, r.width, 30f), Mathf.CeilToInt(Mathf.Max(0f, me.Health)).ToString(), 24, Color.white, TextAnchor.MiddleRight, true, 1);
            UI.Fill(r, new Color(0f, 0f, 0f, 0.55f));
            UI.Fill(new Rect(r.x, r.y, r.width * o.Lost, r.height), new Color(0.95f, 0.85f, 0.75f, 0.75f));
            var c = me.Poison > 0f ? Sick : k < 0.3f ? Color.Lerp(Blood, Color.white, 0.25f * UI.Pulse(8f)) : Make.PlayerColors[p];
            UI.Fill(new Rect(r.x, r.y, r.width * k, r.height), c);
            UI.Fill(new Rect(r.x, r.y, r.width * k, r.height * 0.4f), new Color(1f, 1f, 1f, 0.16f));
            Thin(new Rect(r.x, r.yMax + 8f, r.width, 9f), me.Guard, me.Act == Act.Broken ? Blood : me.Guard < 0.3f ? Color.Lerp(Blood, Steel, UI.Pulse(10f)) : Steel);
            Thin(new Rect(r.x, r.yMax + 22f, r.width, 6f), me.Breath, Gold);
        }

        static void Thin(Rect r, float t, Color c)
        {
            UI.Fill(r, new Color(0f, 0f, 0f, 0.5f));
            UI.Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(t), r.height), UI.Alpha(c, 0.92f));
        }

        // ---------------------------------------------------------------- what is on the belt

        static void Belt(Figure me, Rect v, int p)
        {
            const float size = 92f, gap = 14f;
            float x = v.xMax - 34f - size * 3f - gap * 2f, y = UI.H - 134f;
            float whole = Rules.Recharge(me.Kit.Ability);
            Slot(new Rect(x, y, size, size), Armoury.Icon(me.Kit.Ability), Keys.Of(p, Key.Ability), me.Cool <= 0f, me.Cool > 0f ? me.Cool / whole : 0f, me.Cool > 0f ? Mathf.CeilToInt(me.Cool).ToString() : "", me.IsShadow || me.Aiming);
            for (int i = 0; i < 2; i++)
            {
                float refill = Rules.Refill(me.Kit[i]);
                bool full = me.Left[i] >= Rules.Carried(me.Kit[i]);
                bool one = Rules.Carried(me.Kit[i]) == 1;
                Slot(new Rect(x + (size + gap) * (i + 1), y, size, size), Armoury.Icon(me.Kit[i]), Keys.Of(p, i == 0 ? Key.First : Key.Second), me.Left[i] > 0,
                    refill > 0f && !full ? 1f - Mathf.Clamp01(me.Filling[i] / refill) : 0f, one ? "" : me.Left[i].ToString(), false);
            }
        }

        static void Slot(Rect r, Texture2D icon, string key, bool ready, float wait, string count, bool on)
        {
            if (on) UI.Glow(r.center, r.width * 0.95f, UI.Alpha(Moonlit, 0.5f));
            UI.Panel(r, on ? new Color(0.16f, 0.22f, 0.36f, 0.9f) : Ink);
            if (icon != null) UI.Image(new Rect(r.x + 8f, r.y + 6f, r.width - 16f, r.height - 16f), icon, new Color(1f, 1f, 1f, ready ? 1f : 0.32f));
            if (wait > 0f)
            {
                var bar = new Rect(r.x + 10f, r.yMax - 12f, r.width - 20f, 5f);
                UI.Fill(bar, new Color(0f, 0f, 0f, 0.5f));
                UI.Fill(new Rect(bar.x, bar.y, bar.width * (1f - wait), 5f), Moonlit);
            }
            if (count.Length > 0) UI.Text(new Rect(r.x, r.y + 2f, r.width - 8f, 28f), count, 22, ready ? Color.white : UI.Muted, TextAnchor.MiddleRight, true, 1);
            UI.Text(new Rect(r.x - 10f, r.yMax + 2f, r.width + 20f, 26f), key, 17, UI.Muted, TextAnchor.MiddleCenter, true, 1);
        }

        static void Prompt(MoonState s, Figure me, Rect v, int p)
        {
            if (!me.Alive || me.Held) return;
            var r = new Rect(v.x, UI.H * 0.62f, v.width, 44f);
            if (me.CanKill)
            {
                UI.Glow(new Rect(r.center.x - 280f, r.y - 26f, 560f, 96f), UI.Alpha(Blood, 0.3f + 0.2f * UI.Pulse(7f)));
                UI.Title(r, Keys.Of(p, Key.Light) + "  ASSASSINATE", 38, Color.Lerp(Blood, Color.white, 0.25f + 0.25f * UI.Pulse(7f)));
                return;
            }
            if (me.Aiming) { UI.Text(r, me.SpotGood ? "let go to blink" : "no room there", 21, me.SpotGood ? Moonlit : Blood, TextAnchor.MiddleCenter, true, 1); return; }
            if (me.IsShadow) { UI.Bar(new Rect(r.center.x - 90f, r.y + 14f, 180f, 12f), me.Shadow / Rules.ShadowFor, new Color(0.6f, 0.45f, 1f)); return; }
            if (me.AtHand < 0) return;
            bool lamp = me.AtHand < 100;
            string what = lamp ? s.Lit[me.AtHand] ? "put out" : "light" : s.Open[me.AtHand - 100] > 0.5f ? "shut" : "open";
            UI.Text(r, Keys.Of(p, Key.Use) + " " + what, 21, UI.Alpha(Color.white, 0.8f), TextAnchor.MiddleCenter, true, 1);
        }
    }

    public enum Key { Light, Heavy, Guard, Ability, First, Second, Use }

    /// <summary>What the buttons are called for whoever is asking.</summary>
    public static class Keys
    {
        static readonly string[] mouse = { "[Click]", "[Right click]", "[Q]", "[E]", "[R]", "[F]", "[X]" }, keys = { "[Enter]", "[O]", "[U]", "[H]", "[Y]", "[P]", "[N]" }, pad = { "[RB]", "[RT]", "[LT]", "[LB]", "[X]", "[Y]", "[R3]" };

        public static string Of(int player, Key k) => (Controls.OnPad(player) ? pad : player == 0 || Controls.SoloMachine ? mouse : keys)[(int)k];
    }
}
