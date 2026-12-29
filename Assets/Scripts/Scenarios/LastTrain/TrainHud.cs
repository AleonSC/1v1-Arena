using Train.Sim;
using UnityEngine;

namespace Train
{
    /// <summary>
    /// While they plan: each one's three cards, the keys and the time that's left. While it plays out: both cards of the move, and in
    /// a word who got the better of it. Drawn from the state alone, so it's the same on both machines. What somebody has picked is
    /// only shown to them; two on one screen just see how many.
    /// </summary>
    public sealed class TrainHud
    {
        static readonly Color Gold = new Color(1f, 0.80f, 0.34f), Red = new Color(1f, 0.34f, 0.24f), Pale = new Color(1f, 0.94f, 0.84f), Night = new Color(0.10f, 0.06f, 0.07f, 0.72f), Lamp = new Color(1f, 0.62f, 0.20f);
        static readonly Color[] faces = { new Color(0.42f, 0.36f, 0.34f), new Color(0.80f, 0.28f, 0.20f), new Color(0.26f, 0.52f, 0.40f), new Color(0.86f, 0.58f, 0.18f), new Color(0.42f, 0.40f, 0.72f) };
        static readonly string[] names = { "NOTHING", "SHOOT", "DUCK", "KICK", "SWITCH" };
        static readonly Move[] order = { Move.Shoot, Move.Duck, Move.Kick, Move.Switch };
        static readonly Texture2D[] pictures = new Texture2D[5];

        string news = "", why = "";
        Color tone;
        float left, full = 1f, lastTime;
        readonly float[] refused = new float[2], fresh = new float[2];
        readonly string[] refusal = { "", "" };

        public TrainHud()
        {
            for (int i = 1; i < names.Length; i++)
                if (pictures[i] == null && (pictures[i] = Resources.Load<Texture2D>("Train/Card" + (Move)i)) == null) Debug.LogError("Missing picture: Resources/Train/Card" + (Move)i);
        }

        void News(string what, string because, Color c, float seconds = 1.15f) { news = what; why = because; tone = c; left = full = seconds; }

        static bool Shared => !Controls.SoloMachine;

        public void React(TrainState s, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Pick: case Happening.Locked: fresh[m.Who] = 1f; break;
                case Happening.Refused:
                    refused[m.Who] = 1f;
                    refusal[m.Who] = Shared ? "CAN'T DO THAT NOW" : m.What == (int)Move.Shoot ? "NO BULLET LEFT: DUCK TO LOAD" : "ONLY ONE SWITCH A TURN";
                    break;
                case Happening.Turn: left = 0f; break;
                case Happening.Uncouple: News("RUN!", "That carriage has been let go", Lamp, 2.2f); break;
                case Happening.NextHit: News("NEXT HIT WINS", "Both guns are loaded at the start of every turn", Lamp, 3.2f); break;
                case Happening.Shot: case Happening.Click: case Happening.Kick: case Happening.Hurt: case Happening.Met: case Happening.Clash: if (s.Showing) Judge(s, m); break;
            }
        }

        /// <summary>Who got the better of it, and by which rule.</summary>
        void Judge(TrainState s, Moment m)
        {
            var b = s.Beats[s.Beat(out _)];
            Move mine = b.Move(m.Who), theirs = b.Move(1 - m.Who);
            Color Of(int who) => Color.Lerp(Make.PlayerColors[who], Color.white, 0.25f);
            switch (m.Kind)
            {
                case Happening.Met: News("BULLET MEETS BULLET", "You both shot", Pale); break;
                case Happening.Clash: News("BOOT MEETS BOOT", "You both kicked", Pale); break;
                case Happening.Click: News("CLICK!", "The gun was empty", UI.Muted, 0.9f); break;
                case Happening.Shot:
                    if (b.Met) break;
                    if (theirs == Move.Duck) News("MISSED!", "Duck beats shoot", Of(1 - m.Who));
                    else if (theirs == Move.Switch) News("MISSED!", "They switched sides", Of(1 - m.Who));
                    break;
                case Happening.Kick:
                    if (theirs == Move.Switch && Mathf.Abs(b.Met1 - b.Met0) <= 2) News("DODGED!", "They switched sides", Of(1 - m.Who));
                    else if (Mathf.Abs(b.Met1 - b.Met0) > 2) News("CLOSER...", "Too far away to kick", UI.Muted, 0.9f);
                    break;
                case Happening.Hurt:
                    if (b.Spared) { News("BOTH HANG ON", "Nobody wins together", Pale, 1.4f); break; }
                    switch ((Hurt)m.What)
                    {
                        case Hurt.Shot: News("SHOT!", mine == Move.Kick ? "Shoot beats kick" : mine == Move.Shoot ? "Their gun was empty" : "They just stood there", Of(1 - m.Who)); break;
                        case Hurt.Kicked: News("KICKED!", mine == Move.Duck ? "Kick beats duck" : mine == Move.Shoot ? "Their gun was empty" : "They just stood there", Of(1 - m.Who)); break;
                        case Hurt.Struck: News("TUNNEL!", b.Clash ? "You kicked each other back up" : b.Hurt(1 - m.Who) == Hurt.Struck ? "Neither of you was down" : "Only duck and kick get under it", Lamp); break;
                    }
                    break;
            }
        }

        public void Draw(TrainState s, bool filming)
        {
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                lastTime = now;
                left -= dt;
                for (int i = 0; i < 2; i++) { refused[i] = Mathf.MoveTowards(refused[i], 0f, dt * 0.9f); fresh[i] = Mathf.MoveTowards(fresh[i], 0f, dt * 5f); }
            }
            for (int i = 0; i < 2; i++) Plate(s, i);
            if (filming) Film(s);
            else
            {
                int shown = 0;
                for (int p = 0; p < 2; p++)
                {
                    var part = GameManager.ViewportFor(p);
                    if (!part.HasValue) continue;
                    shown++;
                    Plan(s, new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H), p);
                }
                if (shown == 2) UI.Fill(new Rect(UI.W / 2f - 3f, 0f, 6f, UI.H), new Color(0.05f, 0.03f, 0.03f, 1f));
            }
            if (left <= 0f || s.Outcome != 0) return;
            float t = 1f - left / full, pop = t < 0.10f ? 1.35f - 3.5f * t : 1f, a = Mathf.Clamp01(left / full * 4f);
            UI.Text(new Rect(0f, 168f, UI.W, 90f), news, Mathf.RoundToInt(66f * pop), UI.Alpha(tone, a), TextAnchor.MiddleCenter, true, 4);
            UI.Text(new Rect(0f, 246f, UI.W, 40f), why, 28, UI.Alpha(Pale, a), TextAnchor.MiddleCenter, true, 2);
        }

        // ---------------------------------------------------------------- hearts and bullet

        /// <summary>In the top corners, always: who has how many hearts left, and whether their gun is loaded.</summary>
        static void Plate(TrainState s, int who)
        {
            const float wide = 268f;
            var r = new Rect(who == 0 ? 24f : UI.W - 24f - wide, 24f, wide, 74f);
            UI.Panel(r, Night);
            int hearts = s.HeartsNow(who);
            bool loaded = s.LoadedNow(who);
            for (int k = 0; k < Rules.Hearts; k++)
            {
                var at = new Vector2(who == 0 ? r.x + 38f + k * 52f : r.xMax - 38f - k * 52f, r.center.y);
                UI.Heart(at, 38f, k < hearts ? Make.PlayerColors[who] : new Color(1f, 1f, 1f, 0.12f));
            }
            float x = who == 0 ? r.x + 212f : r.xMax - 212f;
            UI.Fill(new Rect(who == 0 ? r.x + 180f : r.xMax - 182f, r.y + 14f, 2f, r.height - 28f), new Color(1f, 1f, 1f, 0.14f));
            UI.Cartridge(new Rect(x - 9f, r.y + 11f, 18f, 52f), new Color(0.86f, 0.52f, 0.34f), !loaded);
            if (!loaded) UI.Text(new Rect(x - 40f, r.y, 80f, r.height), "EMPTY", 15, Red, TextAnchor.MiddleCenter, true, 2);
        }

        // ---------------------------------------------------------------- the cards

        /// <summary>One move as a card. what: None is a card that lies face down, or an empty place.</summary>
        static void Card(Rect r, Move what, bool down, float alpha)
        {
            var c = down ? new Color(0.34f, 0.18f, 0.15f) : faces[(int)what];
            UI.Panel(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), new Color(0.10f, 0.06f, 0.05f, 0.85f * alpha));
            UI.Panel(r, UI.Alpha(c, alpha));
            UI.Glow(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height * 0.86f), new Color(1f, 0.92f, 0.76f, 0.34f * alpha));
            if (down)
            {
                UI.Circle(r.center, r.width * 0.25f, new Color(1f, 0.85f, 0.6f, 0.30f * alpha));
                UI.Circle(r.center, r.width * 0.20f, UI.Alpha(c, alpha));
                UI.Circle(r.center, r.width * 0.08f, new Color(1f, 0.85f, 0.6f, 0.45f * alpha));
                return;
            }
            float side = r.width - 8f;
            if (pictures[(int)what] != null) UI.Image(new Rect(r.x + 4f, r.y + 6f, side, side), pictures[(int)what], alpha);
            UI.Text(new Rect(r.x, r.yMax - r.height * 0.21f, r.width, r.height * 0.19f), names[(int)what], Mathf.RoundToInt(r.width * 0.155f), UI.Alpha(Color.white, alpha), TextAnchor.MiddleCenter, true, 2);
        }

        /// <summary>The mouth of a tunnel, as a sign.</summary>
        static void Arch(Vector2 at, float size, Color c)
        {
            UI.Circle(at - new Vector2(0f, size * 0.12f), size * 0.5f, c);
            UI.Fill(new Rect(at.x - size * 0.5f, at.y - size * 0.12f, size, size * 0.5f), c);
            var hole = new Color(0.10f, 0.05f, 0.05f, c.a);
            UI.Circle(at - new Vector2(0f, size * 0.04f), size * 0.30f, hole);
            UI.Fill(new Rect(at.x - size * 0.30f, at.y - size * 0.04f, size * 0.60f, size * 0.42f), hole);
        }

        static string Key(int player, Move m)
        {
            bool pad = Controls.OnPad(player), first = Controls.SoloMachine || player == 0;
            switch (m)
            {
                case Move.Shoot: return pad ? "A" : Controls.Say(first ? "SPACE" : "ENTER");
                case Move.Duck: return pad ? "DOWN" : Controls.Say(first ? "S" : "DOWN");
                case Move.Kick: return pad ? "UP" : Controls.Say(first ? "W" : "UP");
                default: return pad ? "LEFT" : Controls.Say(first ? "A / D" : "LEFT");
            }
        }

        void Plan(TrainState s, Rect v, int p)
        {
            if (s.Outcome != 0) return;
            const float wide = 126f, tall = 158f, gap = 18f;
            float y = UI.H - 116f - tall, x0 = v.center.x - wide * 1.5f - gap, last = Mathf.Max(0f, s.PlanTime - s.Since);
            int mine = s.Picked[p], theirs = s.Picked[1 - p];
            bool open = !Shared;
            float shake = refused[p] > 0.6f ? Mathf.Sin(refused[p] * 70f) * 9f : 0f;

            // How long they still have.
            var bar = new Rect(x0, y - 34f, wide * 3f + gap * 2f, 10f);
            UI.Panel(new Rect(bar.x - 3f, bar.y - 3f, bar.width + 6f, bar.height + 6f), Night);
            float part = last / s.PlanTime, hurry = last < 3f ? 1f : 0f;
            UI.Fill(new Rect(bar.center.x - bar.width * part * 0.5f, bar.y, bar.width * part, bar.height), Color.Lerp(Gold, Red, hurry * (0.6f + 0.4f * UI.Pulse(12f))));
            if (mine < Rules.Beats && last < 5f) UI.Text(new Rect(bar.xMax + 14f, bar.y - 26f, 70f, 60f), Mathf.CeilToInt(last).ToString(), 44, Color.Lerp(Gold, Red, hurry), TextAnchor.MiddleLeft, true, 3);

            for (int k = 0; k < Rules.Beats; k++)
            {
                float big = k == mine - 1 ? fresh[p] * 10f : 0f;
                var r = new Rect(x0 + k * (wide + gap) + shake - big, y - big, wide + big * 2f, tall + big * 2f);
                bool next = k == mine;
                if (k < mine) Card(r, open ? s.Plans[p][k] : Move.None, !open, 1f);
                else
                {
                    if (next) UI.Panel(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), UI.Alpha(Gold, 0.55f + 0.35f * UI.Pulse(5f)));
                    UI.Panel(r, new Color(0.13f, 0.08f, 0.08f, next ? 0.92f : 0.66f));
                    UI.Text(r, (k + 1).ToString(), 56, UI.Alpha(Pale, next ? 0.9f : 0.35f), TextAnchor.MiddleCenter, true, 0);
                }
                if (k != s.Tunnel) continue;
                var sign = new Rect(r.center.x - 62f, y - 82f, 124f, 38f);
                UI.Panel(sign, UI.Alpha(Lamp, 0.80f + 0.20f * UI.Pulse(6f)));
                Arch(new Vector2(sign.x + 22f, sign.center.y - 1f), 24f, new Color(0.25f, 0.12f, 0.06f));
                UI.Text(new Rect(sign.x + 36f, sign.y, 86f, sign.height), "TUNNEL", 19, UI.Ink, TextAnchor.MiddleCenter, true, 0);
            }

            // What the other one is up to: no more than how far they are.
            float beside = Mathf.Max(v.x + 56f, bar.x - 124f); // still on screen in a narrow half
            UI.Text(new Rect(beside - 90f, y + 26f, 180f, 30f), Bot.Active ? "BOT" : "RIVAL", 20, UI.Alpha(Pale, 0.75f), TextAnchor.MiddleCenter, true, 1);
            for (int k = 0; k < Rules.Beats; k++)
            {
                var at = new Vector2(beside + (k - 1) * 30f, y + 74f);
                UI.Circle(at, 11f, new Color(0f, 0f, 0f, 0.5f));
                UI.Circle(at, 8f, k < theirs ? Make.PlayerColors[1 - p] : new Color(1f, 1f, 1f, 0.18f));
            }

            string line = refused[p] > 0f ? refusal[p] : mine == Rules.Beats ? theirs == Rules.Beats ? "HERE WE GO" : "WAITING FOR " + (Bot.Active ? "THE BOT" : "YOUR RIVAL") : s.Turn == 0 ? "PICK THREE MOVES. THEY ALL PLAY OUT AT ONCE" : s.Tunnel >= 0 && mine <= s.Tunnel ? "IN THE TUNNEL: DUCK OR KICK" : "";
            if (line != "") UI.Text(new Rect(v.x, y - 132f, v.width, 40f), line, 26, refused[p] > 0f ? Red : Pale, TextAnchor.MiddleCenter, true, 2);
            Keys(s, v, p, open, mine);
        }

        /// <summary>Which key does what, along the bottom. What can't be picked is dim, but only where the other one can't see that.</summary>
        static void Keys(TrainState s, Rect v, int p, bool open, int mine)
        {
            const float each = 214f, tall = 58f;
            float wide = Mathf.Min(each, (v.width - 40f) / order.Length), x = v.center.x - wide * order.Length * 0.5f;
            for (int i = 0; i < order.Length; i++)
            {
                bool can = mine < Rules.Beats && (!open || s.CanPick(p, order[i]));
                float a = can ? 1f : 0.32f;
                var r = new Rect(x + i * wide + 5f, UI.H - 84f, wide - 10f, tall);
                UI.Panel(r, new Color(0.10f, 0.06f, 0.07f, 0.80f * (can ? 1f : 0.7f)));
                UI.Fill(new Rect(r.x + 10f, r.yMax - 7f, r.width - 20f, 3f), UI.Alpha(faces[(int)order[i]], a));
                string key = Key(p, order[i]), name = names[(int)order[i]];
                int small = 19, large = 22;
                while (small > 11 && Mathf.Max(38f, UI.Measure(key, small, true) + 18f) + UI.Measure(name, large, true) + 25f > r.width) { small--; large--; } // half a 4:3 screen
                float size = Mathf.Max(38f, UI.Measure(key, small, true) + 18f);
                var cap = new Rect(r.x + 9f, r.y + 10f, size, 36f);
                UI.Panel(cap, UI.Alpha(Color.white, a));
                UI.Text(cap, key, small, UI.Alpha(UI.Ink, a), TextAnchor.MiddleCenter, true, 0);
                UI.Text(new Rect(cap.xMax + 4f, r.y, r.xMax - cap.xMax - 10f, r.height - 4f), name, large, UI.Alpha(Pale, a), TextAnchor.MiddleCenter, true, 1);
            }
        }

        // ---------------------------------------------------------------- while it plays out

        void Film(TrainState s)
        {
            // Bars above and below, as in the pictures.
            float bar = 54f * TrainLine.Smooth(s.Stage == Stage.Show ? s.Since / 0.3f : 1f);
            UI.Fill(new Rect(0f, UI.H - bar, UI.W, bar), new Color(0.03f, 0.02f, 0.02f, 1f));
            if (s.Outcome != 0) { Ending(s); return; }
            if (s.Stage != Stage.Show) return;
            int k = s.Beat(out float t);
            var b = s.Beats[k];
            const float wide = 150f, tall = 188f;
            for (int who = 0; who < 2; who++)
            {
                var hurt = b.Hurt(who);
                bool out_ = hurt != Hurt.None && t > Beat.When(hurt);
                float turn = Mathf.Clamp01((t + 0.22f) / 0.18f), go = TrainLine.Smooth((t - 1.28f) / 0.2f); // it's turned over a moment before, and gone when the next one comes
                if (k == s.BeatCount - 1) go = 0f;
                float squeeze = Mathf.Abs(Mathf.Cos(turn * Mathf.PI)), rise = (1f - TrainLine.Smooth((s.Since - 0.1f) / 0.35f)) * 260f + go * 260f;
                var r = new Rect(who == 0 ? 40f : UI.W - 40f - wide, UI.H - 78f - tall + rise, wide, tall);
                r = new Rect(r.center.x - wide * squeeze * 0.5f, r.y, wide * squeeze, tall);
                if (r.width < 16f) continue; // on its edge
                Card(r, turn < 0.5f ? Move.None : b.Move(who), turn < 0.5f, out_ ? 0.55f : 1f);
                if (out_ && squeeze > 0.9f) for (int n = -9; n <= 9; n++) { UI.Circle(new Vector2(r.center.x + n * 6f, r.center.y - 14f + n * 6f), 6f, Red); UI.Circle(new Vector2(r.center.x + n * 6f, r.center.y - 14f - n * 6f), 6f, Red); }
            }
            // Which of the three it is, and where the tunnel comes.
            for (int i = 0; i < Rules.Beats; i++)
            {
                var at = new Vector2(UI.W * 0.5f + (i - 1) * 74f, UI.H - 27f);
                bool now = i == k && t > -0.2f, was = i < k;
                if (i == s.Tunnel) Arch(at, now ? 34f : 26f, now ? Lamp : UI.Alpha(Lamp, was ? 0.35f : 0.75f));
                else { UI.Circle(at, now ? 13f : 9f, now ? Gold : UI.Alpha(Pale, was ? 0.6f : 0.22f)); }
            }
        }

        static void Ending(TrainState s)
        {
            float a = Mathf.Clamp01((s.Over - 0.35f) / 0.25f); // low, for the match writes over the middle
            if (a <= 0f) return;
            int won = s.Outcome - 1;
            int me = GameManager.LocalPlayer;
            string big = me < 0 ? Make.PlayerName(won).ToUpperInvariant() + " STAYS ON BOARD" : me == won ? "YOU STAY ON BOARD" : "END OF THE LINE";
            string because = s.HeartsNow(1 - won) > 0 ? "Time is up, and more hearts win" : s.NextHit ? "The next hit decided it" : (me == won || me < 0 ? "Three hits, and off they go" : "Three hits, and off you go");
            UI.Text(new Rect(0f, 760f, UI.W, 100f), big, 76, UI.Alpha(me >= 0 && me != won ? Red : Gold, a), TextAnchor.MiddleCenter, true, 4);
            UI.Text(new Rect(0f, 852f, UI.W, 44f), because, 30, UI.Alpha(Color.white, a), TextAnchor.MiddleCenter, true, 2);
        }
    }
}
