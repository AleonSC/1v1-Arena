using Moon.Sim;
using UnityEngine;

namespace Moon
{
    /// <summary>What each of the two sees over their own view: how they're doing, what they have left, and what they hear. All of it is square: see MoonInk.</summary>
    public sealed class MoonHud
    {
        static readonly Color Moonlit = MoonInk.Moonlit, Gold = MoonInk.Gold, Blood = MoonInk.Blood, Sick = MoonInk.Sick, Steel = MoonInk.Steel;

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

        /// <summary>Which of the two tools F uses, on this machine.</summary>
        public int Picked;
        readonly MoonAudio audio;

        public void Pick(int tool)
        {
            if (tool != Picked) audio.Card(1.4f);
            Picked = tool;
        }

        public MoonHud(MoonAudio audio) { this.audio = audio; for (int p = 0; p < 2; p++) Picks[p] = new Armoury(p, audio); }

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
                case CueKind.Freed: News(0, "SHOOK IT OFF", Steel, 0.9f); News(1, "SHOOK IT OFF", Steel, 0.9f); break;
                case CueKind.DoublePop: News(1 - who, "ONLY A LOG", UI.Muted); break;
                case CueKind.Begin: silent = false; break;
                case CueKind.Noticed:
                    if (c.Index > 0) { News(0, "COMBAT", Steel); News(1, "COMBAT", Steel); break; }
                    News(who, "RIVAL NOTICED", Gold, 1.8f); News(1 - who, "THEY'VE NOTICED YOU", Blood, 1.8f);
                    own[1 - who].Heard[own[1 - who].NextArc++ % Most] = new Arc { At = c.At, Left = 1.8f, Loud = 1f }; // and from where
                    break;
                case CueKind.Lost: News(0, "OUT OF SIGHT", Moonlit, 1.8f); News(1, "OUT OF SIGHT", Moonlit, 1.8f); break;
                case CueKind.Ambush: News(who, "SNEAK ATTACK", Gold, 1.6f); News(1 - who, "AMBUSHED", Blood, 1.6f); break;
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
            for (int p = 0; p < 2; p++)
            {
                var part = GameManager.ViewportFor(p);
                if (!part.HasValue) continue;
                var v = new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H);
                if (s.Stage == Stage.Pick) Picks[p].Draw(v, s);
                else Draw(s, view, v, p);
            }
        }

        void Draw(MoonState s, MoonView view, Rect v, int p)
        {
            Figure me = s.Ninjas[p], foe = s.Ninjas[1 - p];
            var o = own[p];
            float fog = view.Fog(p);
            if (fog > 0f) UI.Fill(v, new Color(0.17f, 0.18f, 0.22f, 0.96f * fog));
            if (me.Poison > 0f) MoonInk.Edges(v, new Color(0.22f, 0.42f, 0.04f, 0.4f + 0.15f * UI.Pulse(5f)));
            if (o.Hurt > 0f) MoonInk.Edges(v, new Color(0.72f, 0.03f, 0.03f, 0.55f * o.Hurt));

            Rounds(s, v);
            if (s.Stage == Stage.Count) { Begins(s, v); return; }
            if (s.Stage != Stage.Fight) { Ends(s, v, p); return; }

            Vector2 mid = v.center;
            Ears(view.Camera(p), o, me, mid);
            if (o.Hurt > 0f && o.HurtWay.sqrMagnitude > 0.01f)
                MoonInk.Bow(mid, 150f, Mathf.DeltaAngle(me.Yaw, Mathf.Atan2(-o.HurtWay.x, -o.HurtWay.z) * Mathf.Rad2Deg), 24f, 2, UI.Alpha(UI.Danger, 0.8f * Mathf.Clamp01(o.Hurt)));
            Sight(me, o, mid, p);
            Rival(view, foe, o, v, p);
            if (o.NewsLeft > 0f) MoonInk.Shout(new Rect(v.x, 245f, v.width, 60f), o.News, 48, o.Color);
            Life(s, me, o, v, p);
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
                    var at = new Vector2(v.center.x + (p == 0 ? -1f : 1f) * (30f + i * 45f), y);
                    bool won = i < s.Ninjas[p].Wins;
                    Pixel.Disc(at, 17.5f, Pixel.Ink, MoonInk.Dot);
                    Pixel.Disc(at, 12.5f, won ? Make.PlayerColors[p] : Color.Lerp(Make.PlayerColors[p], Pixel.Ink, 0.78f), MoonInk.Dot);
                    if (won) UI.Fill(new Rect(at.x - 7.5f, at.y - 7.5f, 5f, 5f), new Color(1f, 1f, 1f, 0.8f));
                }
        }

        static void Begins(MoonState s, Rect v)
        {
            float k = s.Clock - Mathf.Floor(s.Clock);
            MoonInk.Write(new Rect(v.x, 290f, v.width, 50f), "ROUND " + s.Round, 40, Color.white);
            Pixel.Title(new Rect(v.x, 350f, v.width, 170f), Mathf.CeilToInt(s.Clock).ToString(), 120 + 16 * Mathf.FloorToInt(k * 4f));
        }

        void Ends(MoonState s, Rect v, int p)
        {
            float t = s.Stage == Stage.Over ? 1f : Mathf.Clamp01((s.Clock - 0.9f) / 0.35f);
            if (t <= 0f) return;
            bool draw = s.RoundWinner < 0, won = s.RoundWinner == p;
            string head = draw ? "DRAW" : won ? "YOU WIN THE ROUND" : Make.PlayerName(1 - p).ToUpperInvariant() + " WINS THE ROUND";
            // It opens from its middle, a step at a time.
            float high = MoonInk.Snap(150f * Mathf.Ceil(t * 5f) / 5f);
            var band = new Rect(v.x, 840f - high / 2f, v.width, high);
            UI.Fill(band, MoonInk.Back);
            UI.Fill(new Rect(band.x, band.y, band.width, 5f), MoonInk.Line); UI.Fill(new Rect(band.x, band.yMax - 5f, band.width, 5f), MoonInk.Line);
            if (t < 1f) return;
            var line = new Rect(band.x, band.y + 22f, band.width, 60f);
            int size = Pixel.Fitting(head, band.width - 60f, 48);
            if (draw) Pixel.Title(line, head, size, Color.white, Pixel.Blue); else Pixel.Title(line, head, size, s.RoundWinner);
            UI.Pixels(new Rect(band.x, band.y + 92f, band.width, 40f), silent ? "ASSASSINATED" : s.Ninjas[0].Wins + "  :  " + s.Ninjas[1].Wins, 37, MoonInk.Moonlit);
        }

        /// <summary>What it hears but doesn't see: bows round the middle, more of them the louder.</summary>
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
                    MoonInk.Bow(mid, far + ring * 15f, to, 13f - ring * 2f, 1, UI.Alpha(Moonlit, seen * (1f - ring * 0.25f)));
                }
            }
        }

        static void Sight(Figure me, Own o, Vector2 mid, int p)
        {
            if (!me.Alive) return;
            if (!me.IsShadow) { UI.Fill(new Rect(mid.x - 5f, mid.y - 5f, 10f, 10f), new Color(0f, 0f, 0f, 0.5f)); UI.Fill(new Rect(mid.x - 2.5f, mid.y - 2.5f, 5f, 5f), Color.white); }
            if (o.Hit > 0f)
                for (int k = 0; k < 4; k++)
                    for (int i = 3; i < (o.Marks > 0f ? 7 : 6); i++) MoonInk.Spot(mid + new Vector2(k % 2 == 0 ? i : -i, k < 2 ? i : -i) * 5f, 1, o.Marks > 0f ? Gold : Color.white);
            // Three cuts in a row, and the heavy is at its best.
            for (int i = 0; i < me.Flow; i++)
            {
                var at = mid + new Vector2((i - (me.Flow - 1) * 0.5f) * 25f, 50f);
                bool full = me.Flow >= Rules.Flow;
                UI.Fill(new Rect(at.x - 10f, at.y - 10f, 20f, 20f), Pixel.Ink);
                UI.Fill(new Rect(at.x - 5f, at.y - 5f, 10f, 10f), !full ? Steel : Pixel.Tick(0.2f) ? Color.white : Gold);
            }
            if (me.Held && me.Stun > 0f)
            {
                var r = new Rect(mid.x - 75f, mid.y + 75f, 150f, 15f);
                Pixel.Ring(r, 0f, 5f, Pixel.Ink);
                MoonInk.Bar(r, (me.Stun - me.ActFor) / Rules.BreakStun, Blood);
                Pixel.Say(new Rect(r.x - 60f, r.y + 20f, r.width + 120f, 36f), me.Act == Act.Downed ? "DOWN" : "STUNNED", 37, Blood);
                // The way out, and how far along it is.
                Pixel.Say(new Rect(r.x - 60f, r.y + 56f, r.width + 120f, 36f), "spam " + Keys.Of(Key.Light), 37, Pixel.Tick(0.15f) ? Color.white : Gold);
                for (int i = 0; i < Rules.Shakes; i++)
                {
                    var at = new Vector2(mid.x + (i - (Rules.Shakes - 1) * 0.5f) * 25f, r.y + 110f);
                    UI.Fill(new Rect(at.x - 10f, at.y - 10f, 20f, 20f), Pixel.Ink);
                    UI.Fill(new Rect(at.x - 5f, at.y - 5f, 10f, 10f), i < me.Shaken ? Gold : MoonInk.Dim);
                }
            }
            else if (me.Firm > 0f)
            {
                var r = new Rect(mid.x - 75f, mid.y + 75f, 150f, 15f);
                Pixel.Ring(r, 0f, 5f, Pixel.Ink);
                MoonInk.Bar(r, me.Firm / Rules.Firm, Steel);
                Pixel.Say(new Rect(r.x - 60f, r.y + 20f, r.width + 120f, 36f), "STUN-PROOF", 28, Steel);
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
            var r = new Rect(MoonInk.Snap(at.x - 50f), MoonInk.Snap(at.y - 10f), 100f, 10f);
            bool guards = foe.Guard < 0.98f;
            UI.Fill(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, guards ? 30f : 20f), Pixel.Ink);
            MoonInk.Bar(r, foe.Health / Rules.Health, Make.PlayerColors[1 - p]);
            if (guards) MoonInk.Bar(new Rect(r.x, r.yMax + 5f, r.width, 5f), foe.Guard, Steel);
        }

        static void Life(MoonState s, Figure me, Own o, Rect v, int p)
        {
            var box = new Rect(v.x + 35f, UI.H - 180f, 460f, 145f);
            var r = new Rect(box.x + 20f, box.y + 65f, box.width - 40f, 30f);
            float k = Mathf.Clamp01(me.Health / Rules.Health);
            MoonInk.Box(box, MoonInk.Back, MoonInk.Line);
            bool hid = !me.Seen;
            var line = new Rect(r.x, box.y + 15f, r.width, 45f);
            UI.Blocks(line, s.Combat ? "COMBAT" : hid ? "UNSEEN" : "SEEN", 32, s.Combat ? Gold : hid ? Moonlit : Blood, TextAnchor.MiddleLeft);
            UI.Blocks(line, Mathf.CeilToInt(Mathf.Max(0f, me.Health)).ToString(), 32, Color.white, TextAnchor.MiddleRight);
            MoonInk.Bar(r, k, me.Poison > 0f ? Sick : k < 0.3f && Pixel.Tick(0.4f) ? Color.Lerp(Blood, Color.white, 0.4f) : Make.PlayerColors[p], o.Lost);
            MoonInk.Bar(new Rect(r.x, r.yMax + 10f, r.width, 10f), me.Guard, me.Act == Act.Broken ? Blood : me.Guard < 0.3f && Pixel.Tick(0.3f) ? Blood : Steel);
            MoonInk.Bar(new Rect(r.x, r.yMax + 25f, r.width, 5f), me.Breath, Gold);
        }

        // ---------------------------------------------------------------- what is on the belt

        void Belt(Figure me, Rect v, int p)
        {
            const float size = 110f, gap = 15f;
            float x = v.xMax - 35f - size * 3f - gap * 2f, y = UI.H - 180f;
            Slot(new Rect(x - size - gap, y, size, size), Armoury.Block, Keys.Of(Key.Guard), me.Guard > 0.08f && me.Act != Act.Broken, me.Guard < 0.98f ? 1f - me.Guard : 0f, "", me.Guarding);
            float whole = Rules.Recharge(me.Kit.Ability);
            Slot(new Rect(x, y, size, size), Armoury.Icon(me.Kit.Ability), Keys.Of(Key.Ability), me.Cool <= 0f, me.Cool > 0f ? me.Cool / whole : 0f, me.Cool > 0f ? Mathf.CeilToInt(me.Cool).ToString() : "", me.IsShadow || me.Aiming);
            for (int i = 0; i < 2; i++)
            {
                float refill = Rules.Refill(me.Kit[i]);
                bool full = me.Left[i] >= Rules.Carried(me.Kit[i]);
                bool one = Rules.Carried(me.Kit[i]) == 1;
                Slot(new Rect(x + (size + gap) * (i + 1), y, size, size), Armoury.Icon(me.Kit[i]), Keys.Tool(i, Picked), me.Left[i] > 0,
                    refill > 0f && !full ? 1f - Mathf.Clamp01(me.Filling[i] / refill) : 0f, one ? "" : me.Left[i].ToString(), i == Picked && !Controls.OnPad);
            }
        }

        static void Slot(Rect r, Texture2D icon, string key, bool ready, float wait, string count, bool on)
        {
            MoonInk.Box(r, on ? new Color(0.2f, 0.27f, 0.5f, 0.95f) : MoonInk.Back, on ? Color.white : MoonInk.Line);
            if (icon != null) UI.Image(Pixel.Grow(r, -7f), icon, new Color(1f, 1f, 1f, ready ? 1f : 0.3f));
            if (wait > 0f) MoonInk.Bar(new Rect(r.x + 10f, r.yMax - 20f, r.width - 20f, 10f), 1f - wait, Moonlit);
            if (count.Length > 0) MoonInk.Write(new Rect(r.x, r.y + 8f, r.width - 8f, 32f), count, 32, ready ? Color.white : MoonInk.Dim, TextAnchor.MiddleRight);
            Pixel.Say(new Rect(r.x - 20f, r.yMax + 2f, r.width + 40f, 32f), key, 28, MoonInk.Moonlit);
        }

        static void Prompt(MoonState s, Figure me, Rect v, int p)
        {
            if (!me.Alive || me.Held) return;
            var r = new Rect(v.x, UI.H * 0.62f, v.width, 44f);
            if (me.CanKill)
            {
                MoonInk.Shout(r, Keys.Of(Key.Light) + " ASSASSINATE", 40, Pixel.Tick(0.3f) ? Color.white : Blood);
                return;
            }
            if (me.Aiming) { Pixel.Say(r, me.SpotGood ? "let go to blink" : "no room there", 37, me.SpotGood ? Moonlit : Blood); return; }
            if (me.IsShadow) { var left = new Rect(r.center.x - 90f, r.y + 15f, 180f, 15f); Pixel.Ring(left, 0f, 5f, Pixel.Ink); MoonInk.Bar(left, me.Shadow / Rules.ShadowFor, new Color(0.6f, 0.45f, 1f)); return; }
            if (me.AtHand < 0)
            {
                if (!s.Combat && s.Clock > Rules.Seconds - 7f) Pixel.Say(r, "creep up, or point at them and " + Keys.Of(Key.Light) + " to notice them", 37, Moonlit);
                return;
            }
            bool lamp = me.AtHand < 100;
            string what = lamp ? s.Lit[me.AtHand] ? "put out" : "light" : s.Open[me.AtHand - 100] > 0.5f ? "shut" : "open";
            Pixel.Say(r, Keys.Of(Key.Use) + " " + what, 37, Color.white);
        }
    }

    public enum Key { Light, Heavy, Guard, Ability, First, Second, Use }

    /// <summary>What the buttons are called on whatever was used last.</summary>
    public static class Keys
    {
        static readonly string[] mouse = { "[Click]", "[Right click]", "[Q]", "[E]", "[1]", "[2]", "[X]" }, pad = { "[RB]", "[RT]", "[LT]", "[LB]", "[X]", "[Y]", "[R3]" };

        /// <summary>For a tool on the belt: what uses the one that is picked, and what picks the other. On a gamepad each has a button of its own.</summary>
        public static string Tool(int slot, int picked) => slot == picked && !Controls.OnPad ? Controls.Say("[F]") : Of(slot == 0 ? Key.First : Key.Second);

        public static string Of(Key k) => Controls.OnPad ? pad[(int)k] : Controls.Say(mouse[(int)k]);
    }
}
