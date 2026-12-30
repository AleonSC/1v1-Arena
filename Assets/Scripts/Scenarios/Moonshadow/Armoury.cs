using Moon.Sim;
using UnityEngine;

namespace Moon
{
    /// <summary>
    /// Before each round: one weapon, one ability, two tools. Cards to click, or to go over with the movement keys. Lives on the
    /// machine of whoever picks; the rival isn't told.
    /// </summary>
    public sealed class Armoury
    {
        const int Weapon = 0, Ability = 1, Tools = 2, Ready_ = 3;

        static readonly string[] weapons = { "KATANA", "BO STAFF", "SAI" }, abilities = { "BLINK", "SMOKE BOMB", "SHADOW" },
            tools = { "KUNAI", "CALTROPS", "CRACKERS", "HOOK", "BLOWPIPE", "DOUBLE" };
        static readonly string[] weaponText =
        {
            "Quick, light cuts. Heavy: a long, narrow stab.",
            "Long reach, harder hits. Heavy: spins all the way round.",
            "Fastest and shortest. Heavy: catches a blade, then stabs with both.",
        };
        static readonly string[] abilityText =
        {
            "Hold for a ghost where you'll end up. Let go to be there.",
            "A cloud that blinds your rival, but not you.",
            "Nothing can touch you for a moment. Your shadow can still be seen.",
        };
        static readonly string[] toolText =
        {
            "Throw it. The head hurts most. They come back.",
            "Spikes to leave behind: they hurt and slow.",
            "Loud bangs, wherever you throw them.",
            "Pulls you up onto a roof, or your rival to you.",
            "A silent dart. The poison slows.",
            "Leave a straw you behind. Hitting it stuns them.",
        };
        static readonly string[] files = { "Katana", "Bo", "Sai", "Blink", "Smoke", "Shadow", "Kunai", "Caltrops", "Firecrackers", "Hook", "Blowpipe", "Double", "Block" };
        static readonly Texture2D[] icons = new Texture2D[files.Length];

        static Texture2D Icon(int i) => icons[i] != null ? icons[i] : icons[i] = Resources.Load<Texture2D>("Moonshadow/Icon" + files[i]);
        public static Texture2D Icon(Weapon w) => Icon((int)w);
        public static Texture2D Icon(Ability a) => Icon(3 + (int)a);
        public static Texture2D Icon(Tool t) => Icon(6 + (int)t);
        public static Texture2D Block => Icon(files.Length - 1);

        readonly int who;
        readonly MoonAudio audio;
        public Kit Kit;
        public bool Ready { get; private set; }
        /// <summary>The round they are ready for, or -1.</summary>
        public int ReadyFor => Ready ? round : -1;
        int row, col, round;
        bool older; // which of the two tools goes next

        public Armoury(int who, MoonAudio audio)
        {
            this.who = who; this.audio = audio;
            Kit = Kit.From(who == 0 ? 0 | (int)Tool.Hook << 7 : (int)Sim.Weapon.Sai | (int)Sim.Ability.Shadow << 2 | (int)Tool.Kunai << 4 | (int)Tool.Hook << 7);
        }

        bool Mine => GameManager.ViewportFor(who).HasValue;
        static int Count(int row) => row == Tools ? Kit.Tools : row == Ready_ ? 1 : 3;

        public void Tick(MoonState s, float dt)
        {
            if (round != s.Round) { round = s.Round; Ready = false; }
            if (NetSession.Watching) { Kit = s.Ninjas[who].Kit; return; }
            if (s.Stage != Stage.Pick || !Mine || Ready || Time.timeScale <= 0f) return;
            int was = row;
            if (Controls.LocalPressed(Controls.Up)) row = Mathf.Max(0, row - 1);
            if (Controls.LocalPressed(Controls.Down)) row = Mathf.Min(Ready_, row + 1);
            if (row != was) { col = Mathf.Clamp(Mathf.FloorToInt((col + 0.5f) * Count(row) / Count(was)), 0, Count(row) - 1); audio.Card(1.4f); }
            int side = (Controls.LocalPressed(Controls.Right) ? 1 : 0) - (Controls.LocalPressed(Controls.Left) ? 1 : 0);
            if (side != 0) { col = (col + side + Count(row)) % Count(row); audio.Card(1.4f); }
            if (Controls.LocalPressed(Controls.Action)) Take(row, col);
        }

        void Take(int r, int c)
        {
            row = r; col = c;
            if (r == Weapon) Kit.Weapon = (Weapon)c;
            else if (r == Ability) Kit.Ability = (Ability)c;
            else if (r == Ready_) Ready = true;
            else
            {
                var t = (Tool)c;
                if (Kit.First == t || Kit.Second == t) return;
                if (older) Kit.Second = t; else Kit.First = t; // the one that was picked longest ago makes room
                older = !older;
            }
            audio.Card(r == Ready_ ? 0.7f : 1f);
        }

        bool Has(int r, int c) => r == Weapon ? (int)Kit.Weapon == c : r == Ability ? (int)Kit.Ability == c : r == Tools && ((int)Kit.First == c || (int)Kit.Second == c);

        // ---------------------------------------------------------------- drawing

        static readonly string[] rows = { "WEAPON", "ABILITY", "TWO TOOLS" };

        public void Draw(Rect v, MoonState s)
        {
            float wide = Mathf.Min(v.width - 56f, 900f), x = v.x + 70f;
            MoonInk.Sheet(v, x + wide + 30f, new Color(0.03f, 0.035f, 0.1f, 0.84f));
            MoonInk.Moon(new Vector2(x + 55f, 150f), 75f, 1f, new Color(1f, 0.93f, 0.74f, 0.95f));
            Pixel.Title(new Rect(x + 25f, 108f, wide, 74f), "ROUND " + s.Round, 56, Color.white, Pixel.Team[who], TextAnchor.MiddleLeft);
            Pixel.Say(new Rect(x + 150f, 180f, wide, 40f), NetSession.Watching ? "What they take along. Their rival can't see it." : "Pick what you take along. Your rival can't see it.", 37, MoonInk.Moonlit, TextAnchor.MiddleLeft);
            if (Ready) { Packed(x, wide); return; }

            const float tall = 130f;
            float y = 248f;
            int hotRow = row, hotCol = col;
            for (int r = 0; r < 3; r++)
            {
                Heading(new Rect(x, y, wide, 28f), rows[r]);
                y += 36f;
                int n = Count(r);
                float gap = 15f, w = (wide - gap * (n - 1)) / n;
                for (int c = 0; c < n; c++)
                {
                    var card = new Rect(x + c * (w + gap), y, w, tall);
                    if (Card(card, r, c, out bool over)) Take(r, c);
                    if (over) { hotRow = r; hotCol = c; }
                }
                y += tall + 14f;
            }
            if (hotRow != Ready_) About(new Rect(x, y + 4f, wide, 112f), hotRow, hotCol);
            else Kit_(new Rect(x, y + 4f, wide, 112f));
            var go = new Rect(x, y + 136f, wide, 66f);
            bool clicked = UI.Hit(go, out bool hot) && Alone;
            bool on = row == Ready_ || hot;
            MoonInk.Box(go, on ? Pixel.Team[who] : MoonInk.Back, on ? Color.white : MoonInk.Line);
            if (on) MoonInk.Corners(go, Pixel.Gold);
            MoonInk.Write(go, "READY", 40, on ? Color.white : MoonInk.Moonlit);
            if (on) for (int k = -1; k <= 1; k += 2) Pixel.Arrow(new Vector2(go.center.x + k * (150f + (Pixel.Tick(0.7f) ? 0f : 5f)), go.center.y), 28f, k < 0 ? 1 : 3, Pixel.Gold);
            if (clicked) Take(Ready_, 0);
        }

        /// <summary>What a row is, and a line to its end.</summary>
        static void Heading(Rect r, string text)
        {
            MoonInk.Moon(new Vector2(r.x + 10f, r.center.y + 1f), 7.5f, 1f, MoonInk.Gold);
            UI.Pixels(new Rect(r.x + 30f, r.y, r.width, r.height), text, 28, MoonInk.Moonlit, TextAnchor.MiddleLeft);
            float from = MoonInk.Snap(r.x + 45f + UI.MeasurePixels(text, 28));
            UI.Fill(new Rect(from, r.center.y, r.xMax - from, 3f), UI.Alpha(MoonInk.Line, 0.35f));
        }

        static string NameOf(int line, int c) => line == Weapon ? weapons[c] : line == Ability ? abilities[c] : tools[c];

        /// <summary>What it's for, and how it compares.</summary>
        static void About(Rect r, int line, int c)
        {
            MoonInk.Box(r, UI.Alpha(MoonInk.Back, 0.96f), UI.Alpha(MoonInk.Line, 0.55f));
            const float facts = 290f;
            float x = r.x + 22f, wide = r.width - facts - 60f;
            UI.Blocks(new Rect(x, r.y + 14f, wide, 26f), NameOf(line, c), 24, MoonInk.Gold, TextAnchor.MiddleLeft);
            UI.PixelText(new Rect(x, r.y + 44f, wide, 62f), line == Weapon ? weaponText[c] : line == Ability ? abilityText[c] : toolText[c], 28, Color.white);
            var at = new Rect(r.xMax - facts - 20f, r.y + 12f, facts, 28f);
            UI.Fill(new Rect(at.x - 20f, r.y + 15f, 3f, r.height - 30f), UI.Alpha(MoonInk.Line, 0.35f));
            if (line == Weapon)
            {
                // Next to the best of the three
                float Best(System.Func<Blow, float> of) { float most = 0f; for (int i = 0; i < Kit.Weapons; i++) most = Mathf.Max(most, of(Rules.Light((Weapon)i, 0))); return most; }
                var b = Rules.Light((Weapon)c, 0);
                Measure(at, 0, "REACH", b.Reach / Best(q => q.Reach));
                Measure(at, 1, "SPEED", 1f / b.Whole / Best(q => 1f / q.Whole));
                Measure(at, 2, "POWER", b.Damage / Best(q => q.Damage));
            }
            else if (line == Ability) Fact(at, 0, "READY AGAIN IN", Rules.Recharge((Ability)c).ToString("0.#") + " s");
            else
            {
                float refill = Rules.Refill((Tool)c);
                Fact(at, 0, "YOU CARRY", Rules.Carried((Tool)c).ToString());
                Fact(at, 1, refill > 0f ? "ONE MORE IN" : "NO MORE AFTER THAT", refill > 0f ? refill.ToString("0.#") + " s" : "");
            }
        }

        static void Measure(Rect r, int line, string name, float t)
        {
            const int parts = 6;
            r.y += line * 30f;
            UI.Pixels(r, name, 28, MoonInk.Moonlit, TextAnchor.MiddleLeft);
            int full = Mathf.Clamp(Mathf.RoundToInt(t * parts), 1, parts);
            for (int i = 0; i < parts; i++) UI.Fill(new Rect(r.x + 100f + i * 32f, r.center.y - 6f, 27f, 14f), i < full ? MoonInk.Gold : new Color(0.2f, 0.22f, 0.36f));
        }

        static void Fact(Rect r, int line, string name, string value)
        {
            r.y += 14f + line * 32f;
            UI.Pixels(r, name, 28, MoonInk.Moonlit, TextAnchor.MiddleLeft);
            UI.Pixels(r, value, 37, MoonInk.Gold, TextAnchor.MiddleRight);
        }

        /// <summary>Everything that's chosen, side by side, with the keys it's on.</summary>
        void Kit_(Rect r)
        {
            const float gap = 15f;
            float w = (r.width - gap * 3f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                var c = new Rect(r.x + i * (w + gap), r.y, w, r.height);
                int line = Mathf.Min(i, Tools), which = i == 0 ? (int)Kit.Weapon : i == 1 ? (int)Kit.Ability : (int)Kit[i - 2];
                MoonInk.Box(c, Color.Lerp(Pixel.Team[who], Pixel.Ink, 0.55f), UI.Alpha(Pixel.TeamInk[who], 0.8f));
                var icon = Icon(line * 3 + which);
                if (icon != null) UI.Image(new Rect(c.x + 6f, c.y + 2f, 64f, 64f), icon, 1f);
                string key = Keys.Of(i == 0 ? Key.Light : i == 1 ? Key.Ability : i == 2 ? Key.First : Key.Second);
                int size = MoonInk.KeySize(key, 28, c.width - 90f);
                MoonInk.Key(c.xMax - 14f - MoonInk.KeyWidth(key, size), c.y + 34f, key, size);
                UI.Pixels(new Rect(c.x, c.yMax - 42f, c.width, 30f), NameOf(line, which), 28, Color.white);
            }
        }

        /// <summary>They have chosen: what it came to, until the other one has.</summary>
        void Packed(float x, float wide)
        {
            Heading(new Rect(x, 262f, wide, 28f), "YOU TAKE ALONG");
            Kit_(new Rect(x, 302f, wide, 112f));
            var wait = new Rect(x, 438f, wide, 66f);
            MoonInk.Box(wait, MoonInk.Back, Pixel.TeamInk[who]);
            UI.Pixels(wait, "READY  ·  waiting for " + Make.PlayerName(1 - who) + new string('.', (int)(Time.unscaledTime * 2f) % 4), 37, Pixel.TeamInk[who]);
        }

        /// <summary>A click counts wherever it lands: there is only one mouse, and each has their own half.</summary>
        static bool Alone => Time.timeScale > 0f && !NetSession.Watching;

        bool Card(Rect r, int line, int c, out bool over)
        {
            bool clicked = UI.Hit(r, out over) && Alone, has = Has(line, c), at = row == line && col == c;
            bool lit = at || over;
            if (lit) r = Pixel.Grow(r, MoonInk.Dot); // it comes closer
            MoonInk.Box(r, has ? Color.Lerp(Pixel.Team[who], Pixel.Ink, 0.45f) : UI.Alpha(MoonInk.Back, 0.96f), lit ? Color.white : has ? Pixel.TeamInk[who] : UI.Alpha(MoonInk.Line, 0.55f));
            if (has) MoonInk.Corners(r, Pixel.Gold);
            var icon = Icon(line * 3 + c);
            const float s = 96f; // they are 32 dots wide
            if (icon != null) UI.Image(new Rect(r.center.x - s / 2f, r.y + (lit ? 8f : 3f), s, s), icon, new Color(1f, 1f, 1f, has || lit ? 1f : 0.7f));
            UI.Pixels(new Rect(r.x, r.yMax - (lit ? 40f : 35f), r.width, 28f), NameOf(line, c), 28, has || lit ? Color.white : MoonInk.Dim);
            if (!has) return clicked;
            // Which key it will be on; the weapon has no key of its own.
            if (line == Weapon) Pixel.Check(new Vector2(r.xMax - 30f, r.y + 26f), 28f, Pixel.Gold);
            else
            {
                string key = Keys.Of(line == Ability ? Key.Ability : (int)Kit.First == c ? Key.First : Key.Second);
                int size = MoonInk.KeySize(key, 24, r.width - 20f);
                MoonInk.Key(r.xMax - 10f - MoonInk.KeyWidth(key, size), r.y + 26f, key, size);
            }
            return clicked;
        }
    }
}
