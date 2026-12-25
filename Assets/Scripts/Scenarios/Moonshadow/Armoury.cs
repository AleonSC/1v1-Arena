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
        static readonly string[] files = { "Katana", "Bo", "Sai", "Blink", "Smoke", "Shadow", "Kunai", "Caltrops", "Firecrackers", "Hook", "Blowpipe", "Double" };
        static readonly Texture2D[] icons = new Texture2D[files.Length];

        static Texture2D Icon(int i) => icons[i] != null ? icons[i] : icons[i] = Resources.Load<Texture2D>("Moonshadow/Icon" + files[i]);
        public static Texture2D Icon(Weapon w) => Icon((int)w);
        public static Texture2D Icon(Ability a) => Icon(3 + (int)a);
        public static Texture2D Icon(Tool t) => Icon(6 + (int)t);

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
            int on = Controls.SoloMachine ? -1 : who, was = row;
            if (Controls.LocalPressed(on, Controls.Up)) row = Mathf.Max(0, row - 1);
            if (Controls.LocalPressed(on, Controls.Down)) row = Mathf.Min(Ready_, row + 1);
            if (row != was) { col = Mathf.Clamp(Mathf.FloorToInt((col + 0.5f) * Count(row) / Count(was)), 0, Count(row) - 1); audio.Card(1.4f); }
            int side = (Controls.LocalPressed(on, Controls.Right) ? 1 : 0) - (Controls.LocalPressed(on, Controls.Left) ? 1 : 0);
            if (side != 0) { col = (col + side + Count(row)) % Count(row); audio.Card(1.4f); }
            if (Controls.LocalPressed(on, Controls.Action)) Take(row, col);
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

        public void Draw(Rect v, MoonState s)
        {
            bool narrow = v.width < 1000f;
            float wide = Mathf.Min(v.width - 56f, 900f), x = narrow ? v.center.x - wide / 2f : v.x + 70f, tall = narrow ? 108f : 138f;
            float whole = 3f * (tall + 40f) + 150f, y = UI.H - whole - (narrow ? 26f : 96f);
            if (!narrow) UI.Fill(new Rect(v.x, 0f, x + wide + 40f - v.x, UI.H), new Color(0.01f, 0.015f, 0.03f, 0.45f));
            else UI.Fill(new Rect(v.x, y - 14f, v.width, UI.H - y + 14f), new Color(0.01f, 0.015f, 0.03f, 0.55f));
            if (!narrow)
            {
                UI.Title(new Rect(x, 120f, wide, 74f), "ROUND " + s.Round, 60, Color.white, TextAnchor.MiddleLeft);
                UI.Note(new Rect(x, 186f, wide, 34f), NetSession.Watching ? "What they take along. Their rival can't see it." : "Pick what you take along. Your rival can't see it.", 24, UI.Muted);
            }
            if (Ready)
            {
                var wait = new Rect(x, UI.H - 150f, wide, 74f);
                UI.Panel(wait, new Color(0.035f, 0.045f, 0.075f, 0.8f));
                UI.Text(wait, "READY  ·  waiting for " + Make.PlayerName(1 - who), 26, Make.PlayerColors[who]);
                return;
            }
            int hotRow = row, hotCol = col;
            for (int r = 0; r < 3; r++)
            {
                UI.Text(new Rect(x, y, wide, 32f), r == Weapon ? "WEAPON" : r == Ability ? "ABILITY" : "TWO TOOLS", 19, UI.Muted, TextAnchor.MiddleLeft, true, 1);
                y += 32f;
                int n = Count(r);
                float gap = 10f, w = (wide - gap * (n - 1)) / n;
                for (int c = 0; c < n; c++)
                {
                    var card = new Rect(x + c * (w + gap), y, w, tall);
                    if (Card(card, r, c, out bool over)) Take(r, c);
                    if (over) { hotRow = r; hotCol = c; }
                }
                y += tall + 8f;
            }
            string text = hotRow == Weapon ? weaponText[hotCol] : hotRow == Ability ? abilityText[hotCol] : hotRow == Tools ? toolText[hotCol] : "";
            UI.Text(new Rect(x, y, wide, 48f), text, narrow ? 21 : 24, Color.white, TextAnchor.MiddleLeft, false, 1);
            var go = new Rect(x, y + 54f, wide, 66f);
            bool clicked = UI.Hit(go, out bool hot) && Alone;
            bool on = row == Ready_ || hot;
            if (on) UI.Glow(new Rect(go.x - 40f, go.y - 26f, go.width + 80f, go.height + 52f), UI.Alpha(Make.PlayerColors[who], 0.3f));
            UI.Panel(go, on ? Make.PlayerColors[who] : new Color(0.12f, 0.15f, 0.22f, 0.92f));
            UI.Title(go, "READY", 34, Color.white);
            if (clicked) Take(Ready_, 0);
        }

        /// <summary>A click counts wherever it lands: there is only one mouse, and each has their own half.</summary>
        static bool Alone => Time.timeScale > 0f && !NetSession.Watching;

        bool Card(Rect r, int line, int c, out bool over)
        {
            bool clicked = UI.Hit(r, out over) && Alone, has = Has(line, c), at = row == line && col == c;
            var mine = Make.PlayerColors[who];
            if (at || over) UI.Panel(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), Color.white);
            UI.Panel(r, has ? Color.Lerp(mine, new Color(0.05f, 0.06f, 0.1f), 0.45f) : new Color(0.06f, 0.075f, 0.12f, 0.96f));
            var icon = Icon(line * 3 + c);
            float s = r.height - 34f;
            if (icon != null) UI.Image(new Rect(r.center.x - s / 2f, r.y + 4f, s, s), icon, new Color(1f, 1f, 1f, has || at || over ? 1f : 0.75f));
            string name = line == Weapon ? weapons[c] : line == Ability ? abilities[c] : tools[c];
            UI.Text(new Rect(r.x, r.yMax - 32f, r.width, 28f), name, 18, has ? Color.white : UI.Muted, TextAnchor.MiddleCenter, true, 1);
            if (has) { UI.Circle(new Vector2(r.xMax - 18f, r.y + 18f), 11f, mine); UI.Tick(new Vector2(r.xMax - 18f, r.y + 18f), 15f, Color.white); }
            return clicked;
        }
    }
}
