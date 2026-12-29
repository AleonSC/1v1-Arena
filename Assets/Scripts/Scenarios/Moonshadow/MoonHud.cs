using Moon.Sim;
using UnityEngine;

namespace Moon
{
    /// <summary>What each of the two sees over their own view: how they're doing, what they have left, and what they hear. It's all ink, moons and steel: see MoonInk.</summary>
    public sealed class MoonHud
    {
        static readonly Color Moonlit = MoonInk.Moonlit, Gold = MoonInk.Gold, Blood = MoonInk.Blood, Sick = MoonInk.Sick, Steel = MoonInk.Steel;

        const int Most = 5;
        struct Arc { public Vector3 At; public float Left, Loud; }

        sealed class Own
        {
            public string News = ""; public Color Color; public float NewsLeft, NewsAge;
            public float Lost = 1f, Hold, Hurt, Hit, Marks, Big;
            /// <summary>How much of the moon by the health is lit: the more of it, the easier they are to see.</summary>
            public float Moon;
            /// <summary>For what's on the belt: whether it could be used, and how long ago it came back.</summary>
            public readonly bool[] Could = { true, true, true, true };
            public readonly float[] Back = { 9f, 9f, 9f, 9f };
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

        void News(int who, string what, Color c, float seconds = 1.3f) { own[who].News = what; own[who].Color = c; own[who].NewsLeft = seconds; own[who].NewsAge = 0f; }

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
                o.NewsLeft -= dt; o.NewsAge += dt; o.Hit -= dt; o.Big -= dt;
                o.Hurt = Mathf.MoveTowards(o.Hurt, 0f, dt * 1.3f);
                for (int i = 0; i < Most; i++) o.Heard[i].Left -= dt;
                var f = s.Ninjas[p];
                o.Moon = Mathf.MoveTowards(o.Moon, s.Combat || f.Seen ? 1f : 0.25f, dt * 2.5f);
                for (int i = 0; i < 4; i++)
                {
                    bool can = Can(f, i);
                    o.Back[i] = can && !o.Could[i] ? 0f : o.Back[i] + dt;
                    o.Could[i] = can;
                }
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
            if (o.NewsLeft > 0f) MoonInk.Shout(new Rect(v.x, 245f, v.width, 60f), o.News, 48, o.Color, o.NewsAge);
            Life(s, me, o, v, p);
            Belt(me, o, v);
            Prompt(s, me, v, p);
        }

        /// <summary>Who has won how many: two moons each, under the clock.</summary>
        static void Rounds(MoonState s, Rect v)
        {
            for (int p = 0; p < 2; p++) Won(s, p, new Vector2(v.center.x, 172f), 30f, 20f, 50f);
        }

        /// <summary>One moon for each round they need, away from `from`: full once it's won.</summary>
        static void Won(MoonState s, int p, Vector2 from, float off, float radius, float apart)
        {
            for (int i = 0; i < MoonSim.Needed; i++)
                MoonInk.Moon(from + new Vector2((p == 0 ? -1f : 1f) * (off + i * apart), 0f), radius, i < s.Ninjas[p].Wins ? 1f : 0f, Make.PlayerColors[p], 0.74f);
        }

        /// <summary>The moon fills up behind the number, and once it's full they go.</summary>
        static void Begins(MoonState s, Rect v)
        {
            int n = Mathf.CeilToInt(s.Clock);
            float k = s.Clock - Mathf.Floor(s.Clock);
            var at = new Vector2(v.center.x, 460f);
            MoonInk.Shout(new Rect(v.x, 225f, v.width, 56f), "ROUND " + s.Round, 40, Color.white);
            MoonInk.Moon(at, 140f + MoonInk.Dot * 2f * Mathf.Floor(k * 2.99f), 1f - (n - 1) / 3f, new Color(1f, 0.93f, 0.74f), 0.86f);
            Pixel.Title(new Rect(v.x, at.y - 85f, v.width, 170f), n.ToString(), 120 + 16 * Mathf.FloorToInt(k * 4f), Color.white, Blood);
        }

        void Ends(MoonState s, Rect v, int p)
        {
            float t = s.Stage == Stage.Over ? 1f : Mathf.Clamp01((s.Clock - 0.9f) / 0.35f);
            if (t <= 0f) return;
            bool draw = s.RoundWinner < 0, won = s.RoundWinner == p;
            string head = draw ? "DRAW" : won ? "YOU WIN THE ROUND" : Make.PlayerName(1 - p).ToUpperInvariant() + " WINS THE ROUND";
            // Ink from side to side, between two lines in the colour of whoever won.
            var c = draw ? MoonInk.Moonlit : Make.PlayerColors[s.RoundWinner];
            var band = new Rect(v.x - 60f, 750f, v.width * 1.4f, 190f); // where the brush ran dry is out of sight
            MoonInk.Stroke(band, new Color(0.03f, 0.03f, 0.09f, 0.9f), t);
            MoonInk.Stroke(new Rect(band.x, band.y - 5f, band.width, 15f), c, t); MoonInk.Stroke(new Rect(band.x, band.yMax - 10f, band.width, 15f), c, t);
            if (t < 1f) return;
            var line = new Rect(v.x, band.y + 32f, v.width, 60f);
            int size = Pixel.Fitting(head, v.width - 60f, 48);
            if (draw) Pixel.Title(line, head, size, Color.white, Pixel.Blue); else Pixel.Title(line, head, size, s.RoundWinner);
            var under = new Vector2(v.center.x, band.y + 134f);
            if (silent) MoonInk.Write(new Rect(v.x, under.y - 25f, v.width, 50f), "ASSASSINATED", 28, Blood);
            else MoonInk.Write(new Rect(v.x, under.y - 25f, v.width, 50f), s.Ninjas[0].Wins + ":" + s.Ninjas[1].Wins, 32, Color.white);
            for (int i = 0; i < 2; i++) Won(s, i, under, silent ? 210f : 90f, 22f, 55f);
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
            for (int i = 0; i < Rules.Flow && me.Flow > 0; i++)
            {
                var at = mid + new Vector2((i - (Rules.Flow - 1) * 0.5f) * 30f, 55f);
                bool full = me.Flow >= Rules.Flow;
                for (int k = -2; k <= 2; k++) UI.Fill(new Rect(at.x - k * 5f - 10f, at.y + k * 5f - 7.5f, 20f, 15f), Pixel.Ink);
                for (int k = -2; k <= 2; k++) UI.Fill(new Rect(at.x - k * 5f - 5f, at.y + k * 5f - 2.5f, 10f, 5f), i >= me.Flow ? new Color(0.3f, 0.33f, 0.48f) : !full ? Steel : Pixel.Tick(0.2f) ? Color.white : Gold);
            }
            if (me.Held && me.Stun > 0f)
            {
                var r = new Rect(MoonInk.Snap(mid.x - 110f), mid.y + 150f, 220f, 15f);
                MoonInk.Shout(new Rect(mid.x - 300f, r.y - 60f, 600f, 44f), me.Act == Act.Downed ? "DOWN" : "STUNNED", 32, Blood);
                Pixel.Ring(r, 0f, 5f, Pixel.Ink);
                MoonInk.Bar(r, (me.Stun - me.ActFor) / Rules.BreakStun, Blood);
                // The way out, and how far along it is.
                bool down = Pixel.Tick(0.15f);
                MoonInk.Hint(new Vector2(mid.x, r.y + 58f), "SPAM", Keys.Of(Key.Light), "", 37, down ? Color.white : Gold, Under, down);
                for (int i = 0; i < Rules.Shakes; i++) Pip(new Vector2(mid.x + (i - (Rules.Shakes - 1) * 0.5f) * 30f, r.y + 112f), 15f, i < me.Shaken, Gold);
            }
            else if (me.Firm > 0f)
            {
                var r = new Rect(MoonInk.Snap(mid.x - 75f), mid.y + 95f, 150f, 10f);
                Pixel.Ring(r, 0f, 5f, Pixel.Ink);
                MoonInk.Bar(r, me.Firm / Rules.Firm, Steel);
                Pixel.Say(new Rect(r.x - 60f, r.y + 12f, r.width + 120f, 36f), "STUN-PROOF", 28, Steel);
            }
        }

        static readonly Color Under = new Color(0.03f, 0.03f, 0.09f, 0.72f);

        /// <summary>One of a few: there, or gone.</summary>
        static void Pip(Vector2 at, float size, bool there, Color c)
        {
            var r = new Rect(at.x - size / 2f, at.y - size / 2f, size, size);
            UI.Fill(Pixel.Grow(r, 4f), Pixel.Ink);
            UI.Fill(r, there ? c : new Color(0.22f, 0.24f, 0.38f));
            if (there) UI.Fill(new Rect(r.x, r.y, size, 4f), new Color(1f, 1f, 1f, 0.45f));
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
            var r = new Rect(MoonInk.Snap(at.x - 60f), MoonInk.Snap(at.y - 10f), 120f, 15f);
            bool guards = foe.Guard < 0.98f;
            UI.Fill(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, guards ? 35f : 25f), Pixel.Ink);
            MoonInk.Bar(r, foe.Health / Rules.Health, Make.PlayerColors[1 - p]);
            if (guards) MoonInk.Bar(new Rect(r.x, r.yMax + 5f, r.width, 5f), foe.Guard, Steel);
        }

        /// <summary>A moon that says how well they can be seen, and out of it a blade: as long as their health.</summary>
        static void Life(MoonState s, Figure me, Own o, Rect v, int p)
        {
            var moon = new Vector2(v.x + 100f, UI.H - 125f);
            float x = moon.x + 85f, wide = 420f, y = UI.H - 145f, k = Mathf.Clamp01(me.Health / Rules.Health);
            bool hid = !me.Seen;
            MoonInk.Stroke(new Rect(v.x + 60f, UI.H - 205f, 600f, 160f), Under);

            // What it's drawn from
            var steel = new Rect(x + 15f, y, wide, 30f);
            float blink = k < 0.3f && Pixel.Tick(0.4f) ? 0.4f : 0f;
            MoonInk.Blade(steel, k, Color.Lerp(me.Poison > 0f ? Sick : Make.PlayerColors[p], Color.white, blink), o.Lost);
            UI.Fill(new Rect(x - 25f, y, 30f, 35f), Pixel.Ink); UI.Fill(new Rect(x - 25f, y + 5f, 30f, 25f), new Color(0.2f, 0.17f, 0.3f));
            UI.Fill(new Rect(x, y - 15f, 20f, 65f), Pixel.Ink);
            UI.Fill(new Rect(x + 5f, y - 10f, 10f, 55f), Gold); UI.Fill(new Rect(x + 5f, y - 10f, 5f, 55f), Color.Lerp(Gold, Color.white, 0.5f));

            MoonInk.Moon(moon, 65f, o.Moon, s.Combat ? Blood : hid ? Moonlit : new Color(1f, 0.93f, 0.74f), 0.8f);
            if (s.Combat && Armoury.Block != null) UI.Image(new Rect(moon.x - 48f, moon.y - 48f, 96f, 96f), Armoury.Block, 1f);

            var line = new Rect(x + 30f, y - 52f, wide - 35f, 40f);
            MoonInk.Write(line, s.Combat ? "COMBAT" : hid ? "UNSEEN" : "SEEN", 28, s.Combat ? Color.Lerp(Blood, Color.white, 0.25f) : hid ? Moonlit : Gold, TextAnchor.MiddleLeft);
            MoonInk.Write(line, Mathf.CeilToInt(Mathf.Max(0f, me.Health)).ToString(), 32, k < 0.3f ? Color.Lerp(Blood, Color.white, 0.35f) : Color.white, TextAnchor.MiddleRight);

            float half = 180f, low = y + 50f;
            Small(new Rect(x + 30f, low, half, 10f), "GUARD", me.Guard, me.Act == Act.Broken || me.Guard < 0.3f && Pixel.Tick(0.3f) ? Blood : Steel, 6);
            Small(new Rect(x + 30f + half + 20f, low, half, 10f), "BREATH", me.Breath, Gold, 6);
        }

        /// <summary>A thin bar in so many parts, with its name under it.</summary>
        static void Small(Rect r, string name, float t, Color c, int parts)
        {
            UI.Fill(Pixel.Grow(r, 4f), Pixel.Ink);
            UI.Fill(r, new Color(0.17f, 0.19f, 0.31f));
            if (t > 0f) UI.Fill(new Rect(r.x, r.y, Mathf.Max(MoonInk.Dot, MoonInk.Snap(r.width * Mathf.Clamp01(t))), r.height), c);
            for (int i = 1; i < parts; i++) UI.Fill(new Rect(r.x + r.width * i / parts - 2.5f, r.y, 5f, r.height), Pixel.Ink);
            Pixel.Say(new Rect(r.x, r.yMax + 3f, r.width, 28f), name, 24, UI.Alpha(MoonInk.Moonlit, 0.9f), TextAnchor.MiddleLeft);
        }

        // ---------------------------------------------------------------- what is on the belt

        /// <summary>From left to right: the guard, the ability, both tools.</summary>
        static bool Can(Figure me, int slot) => slot == 0 ? me.Guard > 0.08f && me.Act != Act.Broken : slot == 1 ? me.Cool <= 0f : me.Left[slot - 2] > 0;

        void Belt(Figure me, Own o, Rect v)
        {
            const float size = 110f, gap = 20f;
            float x = v.xMax - 40f - size * 4f - gap * 3f, y = UI.H - 185f;
            // The cord they hang on
            UI.Fill(new Rect(x - 30f, y + 50f, size * 4f + gap * 3f + 60f, 15f), Pixel.Ink);
            for (float at = x - 25f; at < v.xMax - 20f; at += 10f) UI.Fill(new Rect(at, y + 55f, 5f, 5f), new Color(0.62f, 0.2f, 0.2f));
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(x + (size + gap) * i, y, size, size);
                if (i == 0) Slot(r, Armoury.Block, Keys.Of(Key.Guard), me.Guard, "", 0, 0, me.Guarding, Can(me, i), o.Back[i]);
                else if (i == 1) Slot(r, Armoury.Icon(me.Kit.Ability), Keys.Of(Key.Ability), me.Cool > 0f ? 1f - me.Cool / Rules.Recharge(me.Kit.Ability) : 1f, me.Cool > 0f ? Mathf.CeilToInt(me.Cool).ToString() : "", 0, 0, me.IsShadow || me.Aiming, Can(me, i), o.Back[i]);
                else
                {
                    var tool = me.Kit[i - 2];
                    int left = me.Left[i - 2], most = Rules.Carried(tool);
                    float refill = Rules.Refill(tool), part = refill > 0f && left < most ? Mathf.Clamp01(me.Filling[i - 2] / refill) : left > 0 ? 1f : 0f;
                    Slot(r, Armoury.Icon(tool), Keys.Tool(i - 2, Picked), part, "", left, most, false, Can(me, i), o.Back[i], i - 2 == Picked && !Controls.OnPad);
                }
            }
        }

        /// <summary>full: how much of it is back, from the bottom up. left, most: for things there are a few of. back: seconds since it could be used again. picked: the tool that F uses.</summary>
        static void Slot(Rect r, Texture2D icon, string key, float full, string count, int left, int most, bool on, bool ready, float back, bool picked = false)
        {
            bool flash = ready && back < 0.35f;
            var line = on || picked ? Color.white : flash ? Gold : ready ? MoonInk.Line : new Color(0.27f, 0.29f, 0.43f);
            MoonInk.Box(r, on || picked ? new Color(0.2f, 0.27f, 0.5f, 0.95f) : flash ? new Color(0.45f, 0.36f, 0.2f, 0.95f) : MoonInk.Back, line);
            var inside = Pixel.Grow(r, -MoonInk.Dot);
            if (full < 1f && !on)
            {
                float high = MoonInk.Snap(inside.height * Mathf.Clamp01(full));
                UI.Fill(new Rect(inside.x, inside.yMax - high, inside.width, high), new Color(0.35f, 0.45f, 0.78f, 0.38f));
                if (high > 0f) UI.Fill(new Rect(inside.x, inside.yMax - high, inside.width, MoonInk.Dot), UI.Alpha(Moonlit, 0.8f));
            }
            bool few = most > 1;
            var at = new Rect(r.center.x - 48f, r.y + (few ? 0f : 7f), 96f, 96f); // three to a dot of the icon
            if (icon != null) UI.Image(at, icon, new Color(1f, 1f, 1f, ready ? 1f : 0.32f));
            if (few) for (int i = 0; i < most; i++) Pip(new Vector2(r.center.x + (i - (most - 1) * 0.5f) * 19f, r.yMax - 17f), 9f, i < left, Gold);
            if (count.Length > 0) MoonInk.Write(new Rect(r.x, r.y, r.width, r.height), count, 48, Color.white);
            int size = MoonInk.KeySize(key, 28, r.width + 10f);
            MoonInk.Key(r.center.x - MoonInk.KeyWidth(key, size) / 2f, r.yMax + 23f, key, size);
        }

        static void Prompt(MoonState s, Figure me, Rect v, int p)
        {
            if (!me.Alive || me.Held) return;
            var at = new Vector2(v.center.x, UI.H * 0.64f);
            var r = new Rect(v.x, at.y - 22f, v.width, 44f);
            if (me.CanKill)
            {
                bool now = Pixel.Tick(0.3f);
                MoonInk.Hint(at, "", Keys.Of(Key.Light), "ASSASSINATE", 56, now ? Color.white : new Color(1f, 0.8f, 0.76f), new Color(0.62f, 0.05f, 0.07f, 0.92f), now);
                return;
            }
            if (me.Aiming) { Note(at, me.SpotGood ? "let go to blink" : "no room there", me.SpotGood ? Moonlit : Blood); return; }
            if (me.IsShadow) { var left = new Rect(MoonInk.Snap(at.x - 90f), r.y + 15f, 180f, 15f); Pixel.Ring(left, 0f, 5f, Pixel.Ink); MoonInk.Bar(left, me.Shadow / Rules.ShadowFor, new Color(0.6f, 0.45f, 1f)); return; }
            if (me.AtHand < 0)
            {
                if (!s.Combat && s.Clock > Rules.Seconds - 7f) MoonInk.Hint(at, "creep up, or point at them and", Keys.Of(Key.Light), "to notice them", 37, Moonlit, Under);
                return;
            }
            bool lamp = me.AtHand < 100;
            string what = lamp ? s.Lit[me.AtHand] ? "put out" : "light" : s.Open[me.AtHand - 100] > 0.5f ? "shut" : "open";
            MoonInk.Hint(at, "", Keys.Of(Key.Use), what, 37, Color.white, Under);
        }

        static void Note(Vector2 at, string text, Color c)
        {
            float wide = UI.MeasurePixels(text, 37) + 110f;
            MoonInk.Stroke(new Rect(at.x - wide / 2f, at.y - 35f, wide, 70f), Under);
            Pixel.Say(new Rect(at.x - wide / 2f, at.y - 22f, wide, 44f), text, 37, c);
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
