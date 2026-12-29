using Train.Sim;
using UnityEngine;
using static Train.TrainBills;

namespace Train
{
    /// <summary>
    /// Everything that's written is on paper (see TrainBills). Always: a poster of each of the two, with the hearts and the bullet
    /// they have. While they plan: each one's three cards, the keys and a fuse for the time that's left. While it plays out: both
    /// cards of the move, and in a word who got the better of it. Drawn from the state alone, so it's the same on both machines. What
    /// somebody has picked is only shown to them; two on one screen just see how many.
    /// </summary>
    public sealed class TrainHud
    {
        static readonly string[] names = { "NOTHING", "SHOOT", "DUCK", "KICK", "SWITCH" }, cards = { "Card1", "CardShoot", "CardDuck", "CardKick", "CardSwitch" }, places = { "Card1", "Card2", "Card3" };
        static readonly Move[] order = { Move.Shoot, Move.Duck, Move.Kick, Move.Switch };
        static readonly float[] crooked = { 1.6f, -1.2f, 0.7f };

        string news = "", why = "";
        Color tone;
        float left, full = 1f, lastTime;
        readonly float[] refused = new float[2], fresh = new float[2], jolt = new float[2];
        readonly int[] hearts = { Rules.Hearts, Rules.Hearts };
        readonly string[] refusal = { "", "" };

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
                case Happening.Uncouple: News("RUN!", "That carriage has been let go", Red, 2.2f); break;
                case Happening.NextHit: News("NEXT HIT WINS", "Both guns are loaded at the start of every turn", Red, 3.2f); break;
                case Happening.Shot: case Happening.Click: case Happening.Kick: case Happening.Hurt: case Happening.Met: case Happening.Clash: if (s.Showing) Judge(s, m); break;
            }
        }

        /// <summary>Who got the better of it, and by which rule.</summary>
        void Judge(TrainState s, Moment m)
        {
            var b = s.Beats[s.Beat(out _)];
            Move mine = b.Move(m.Who), theirs = b.Move(1 - m.Who);
            Color Of(int who) => Coat(who);
            switch (m.Kind)
            {
                case Happening.Met: News("BULLET MEETS BULLET", "You both shot", Ink); break;
                case Happening.Clash: News("BOOT MEETS BOOT", "You both kicked", Ink); break;
                case Happening.Click: News("CLICK!", "The gun was empty", Ink, 0.9f); break;
                case Happening.Shot:
                    if (b.Met) break;
                    if (theirs == Move.Duck) News("MISSED!", "Duck beats shoot", Of(1 - m.Who));
                    else if (theirs == Move.Switch) News("MISSED!", "They switched sides", Of(1 - m.Who));
                    break;
                case Happening.Kick:
                    if (theirs == Move.Switch && Mathf.Abs(b.Met1 - b.Met0) <= 2) News("DODGED!", "They switched sides", Of(1 - m.Who));
                    else if (Mathf.Abs(b.Met1 - b.Met0) > 2) News("CLOSER...", "Too far away to kick", Ink, 0.9f);
                    break;
                case Happening.Hurt:
                    if (b.Spared) { News("BOTH HANG ON", "Nobody wins together", Ink, 1.4f); break; }
                    switch ((Hurt)m.What)
                    {
                        case Hurt.Shot: News("SHOT!", mine == Move.Kick ? "Shoot beats kick" : mine == Move.Shoot ? "Their gun was empty" : "They just stood there", Of(1 - m.Who)); break;
                        case Hurt.Kicked: News("KICKED!", mine == Move.Duck ? "Kick beats duck" : mine == Move.Shoot ? "Their gun was empty" : "They just stood there", Of(1 - m.Who)); break;
                        case Hurt.Struck: News("TUNNEL!", b.Clash ? "You kicked each other back up" : b.Hurt(1 - m.Who) == Hurt.Struck ? "Neither of you was down" : "Only duck and kick get under it", Red); break;
                    }
                    break;
            }
        }

        public void Draw(TrainState s, bool filming)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            float now = Time.unscaledTime, dt = Mathf.Min(0.1f, now - lastTime);
            lastTime = now;
            left -= dt;
            for (int i = 0; i < 2; i++)
            {
                refused[i] = Mathf.MoveTowards(refused[i], 0f, dt * 0.9f); fresh[i] = Mathf.MoveTowards(fresh[i], 0f, dt * 5f); jolt[i] = Mathf.MoveTowards(jolt[i], 0f, dt * 1.6f);
                if (s.HeartsNow(i) < hearts[i]) jolt[i] = 1f;
                hearts[i] = s.HeartsNow(i);
            }
            if (filming) Film(s);
            else
                for (int p = 0; p < 2; p++)
                {
                    var part = GameManager.ViewportFor(p);
                    if (part.HasValue) Plan(s, new Rect(part.Value.x * UI.W, 0f, part.Value.width * UI.W, UI.H), p);
                }
            for (int i = 0; i < 2; i++) if (s.Outcome != 0 && s.Over > 0.35f) Poster(s, i); else Plate(s, i);
            if (s.Outcome != 0) { Ending(s); return; }
            Clock(s);
            if (left > 0f) Headline(new Vector2(UI.W * 0.5f, 244f), 600f, 140f, news, why, tone, 1f - left / full, Mathf.Clamp01(left / full * 5f), 1.2f);
        }

        static float Smooth(float t) => TrainLine.Smooth(t);

        /// <summary>It's slapped on: large at first. t: how far into its time it is.</summary>
        static void Headline(Vector2 at, float wide, float tall, string big, string small, Color c, float t, float alpha, float turned)
        {
            float pop = t < 0.10f ? 1.35f - 3.5f * t : 1f, k = tall / 140f;
            var was = Turn(at, -turned, pop, pop);
            var r = Bill("Headline", at, wide, tall, Paper, alpha);
            Words(new Rect(r.x + 26f * k, r.y + 21f * k, r.width - 52f * k, 68f * k), big, Wood.Head, UI.Alpha(c, alpha), 1.6f);
            Ruled(new Rect(r.x + 26f * k, r.y + 98f * k, r.width - 52f * k, 22f * k), small.ToUpperInvariant(), Wood.Block, UI.Alpha(Ink, alpha));
            Wear(new Rect(r.x + 12f, r.y + 12f, r.width - 24f, r.height - 24f), Paper, 0.9f * alpha);
            GUI.matrix = was;
        }

        /// <summary>Under the score, like the match's own clock in other games.</summary>
        static void Clock(TrainState s)
        {
            int secs = Mathf.Max(0, Mathf.CeilToInt(s.Clock));
            bool low = secs <= 10;
            var at = new Vector2(UI.W * 0.5f, 122f);
            float beat = low && !s.NextHit ? 1f + 0.06f * UI.Pulse(9f) : 1f;
            var was = Turn(at, 0f, beat, beat);
            var r = Bill("Small", at, s.NextHit ? 190f : 128f, 60f, Paper);
            Words(new Rect(r.x + 16f, r.y + 16f, r.width - 32f, 28f), s.NextHit ? "NEXT HIT" : $"{secs / 60}:{secs % 60:00}", Wood.Block, low || s.NextHit ? Red : Ink, 1f);
            GUI.matrix = was;
        }

        // ---------------------------------------------------------------- the two of them

        /// <summary>A row of hearts, and the bullet next to it. Whatever they lost was shot out of the paper.</summary>
        static void Left(TrainState s, int who, float middle, float y, float size, float jolt)
        {
            int n = s.HeartsNow(who);
            bool loaded = s.LoadedNow(who);
            float gap = size * 1.14f, x = middle - gap * 1.5f - size * 0.36f;
            for (int i = 0; i < Rules.Hearts; i++)
            {
                var at = new Vector2(x + (i + 0.5f) * gap, y + size * 0.5f);
                Print(i < n ? "Heart" : "HeartOut", at, size, size, i < n ? Coat(who) : Ink);
                if (i < n) continue;
                float hole = size * (i == n ? 1.8f + 1.2f * jolt : 1.8f);
                var was = Turn(at, i * 97f + who * 40f);
                Print("Hole", at, hole, hole, Color.white);
                GUI.matrix = was;
            }
            Print(loaded ? "Cartridge" : "CartridgeOut", new Vector2(x + 3.14f * gap + size * 0.31f, y + size * 0.5f), size * 0.62f, size * 1.30f, loaded ? Gold : Ink);
        }

        static string Name(int who) => Make.PlayerName(who).ToUpperInvariant();

        /// <summary>In the top corners, always: who has how many hearts left, and whether their gun is loaded.</summary>
        void Plate(TrainState s, int who)
        {
            var at = new Vector2(who == 0 ? 134f : UI.W - 134f, 158f);
            var was = Turn(at, (who == 0 ? -1.6f : 1.4f) + 7f * jolt[who] * Mathf.Sin(jolt[who] * 26f));
            var r = Bill(who == 0 ? "PlateRed" : "PlateBlue", at, 188f, 244f, Color.white);
            Words(new Rect(r.x + 18f, r.y + 174f, r.width - 36f, 15f), Name(who), Wood.Block, Coat(who));
            Left(s, who, at.x, r.y + 196f, 30f, jolt[who]);
            GUI.matrix = was;
        }

        /// <summary>The same when it's over, with what it has come to. It stays above the stripe on which the match says who has won.</summary>
        void Poster(TrainState s, int who)
        {
            bool won = s.Outcome == who + 1, off = s.HeartsNow(1 - (s.Outcome - 1)) <= 0; // or was it just the time that ran out?
            float grow = Smooth((s.Over - 0.35f) / 0.3f), size = Mathf.Lerp(0.64f, 1f, grow) * (1f + 0.05f * Mathf.Sin(grow * Mathf.PI));
            var at = new Vector2(Mathf.Lerp(134f, 176f, grow), Mathf.Lerp(158f, 220f, grow));
            if (who == 1) at.x = UI.W - at.x;
            var was = Turn(at, Mathf.Lerp(who == 0 ? -1.6f : 1.4f, won ? who == 0 ? -1.5f : 1.5f : who == 0 ? -3.5f : 3.5f, grow), size, size);
            var r = Bill("Poster", at, 292f, 388f, Paper);
            float x = r.x + 22f, wide = r.width - 44f;
            Ruled(new Rect(x, r.y + 27f, wide, 25f), won ? off ? "STILL" : "MOST" : off ? "NO LONGER" : "LESS", Wood.Block, Ink);
            Words(new Rect(x, r.y + 60f, wide, 50f), "WANTED", Wood.Head, won ? Red : Ink);
            Rule(new Rect(x, r.y + 117f, wide, 1.6f), Ink);
            Print(who == 0 ? "FaceRed" : "FaceBlue", new Vector2(at.x, r.y + 212f), who == 0 ? 193f : 178f, 178f, Color.white);
            Rule(new Rect(x, r.y + 305f, wide, 1.6f), Ink);
            Words(new Rect(x, r.y + 314f, wide, 21f), Name(who), Wood.Block, Ink);
            Left(s, who, at.x, r.y + 342f, 29f, 0f);
            Wear(new Rect(r.x + 16f, r.y + 22f, r.width - 32f, 92f), Paper, 0.9f);
            float stuck = Smooth((s.Over - 0.85f) / 0.12f);
            if (!won && off && stuck > 0f)
            {
                var spot = new Vector2(at.x, r.y + 250f);
                var before = Turn(spot, -9f, 1.6f - 0.6f * stuck, 1.6f - 0.6f * stuck);
                Bill("Strip", spot, 306f, 56f, Red, stuck);
                Words(new Rect(spot.x - 136f, spot.y - 14f, 272f, 28f), "OFF THE TRAIN", Wood.Block, UI.Alpha(Cream, stuck));
                GUI.matrix = before;
            }
            GUI.matrix = was;
        }

        // ---------------------------------------------------------------- while they plan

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
            float fit = Mathf.Min(1f, v.width / 960f); // half a screen that isn't wide
            var all = Turn(new Vector2(v.center.x, UI.H - 20f), 0f, fit, fit);
            const float y = 836f, apart = 172f;
            float x = v.center.x, last = Mathf.Max(0f, s.PlanTime - s.Since);
            int mine = s.Picked[p], theirs = s.Picked[1 - p];
            bool open = !Shared;
            float shake = refused[p] > 0.6f ? Mathf.Sin(refused[p] * 70f) * 9f : 0f;

            for (int k = 0; k < Rules.Beats; k++)
            {
                var at = new Vector2(x + (k - 1) * apart + shake, y);
                bool next = k == mine;
                float size = k == mine - 1 ? 1f + 0.16f * fresh[p] : next ? 1f + 0.025f * UI.Pulse(5f) : 1f;
                var was = Turn(at, k < mine ? crooked[k] : 0f, size, size);
                if (k < mine) Bill(open ? cards[(int)s.Plans[p][k]] : "CardBack", at, 148f, 196f, Color.white);
                else Bill(places[k], at, 148f, 196f, Color.white, next ? 1f : 0.86f);
                GUI.matrix = was;
                if (k != s.Tunnel) continue;
                var sign = new Vector2(at.x, y - 126f);
                size = next ? 1f + 0.07f * UI.Pulse(6f) : 1f;
                was = Turn(sign, 2f, size, size);
                Bill("Tunnel", sign, 156f, 52f, Color.white);
                GUI.matrix = was;
            }

            Fuse(new Vector2(x, 953f), last / s.PlanTime, last < 3f);
            if (mine < Rules.Beats && last < 5f)
            {
                var at = new Vector2(x + 372f, y);
                float beat = 1f + 0.14f * Smooth((last - Mathf.Floor(last)) * 3f - 2f);
                var was = Turn(at, -3f, beat, beat);
                var r = Bill("Small", at, 104f, 96f, Paper);
                Words(new Rect(r.x + 12f, r.y + 22f, r.width - 24f, 52f), Mathf.CeilToInt(last).ToString(), Wood.Head, last < 3f ? Red : Ink, 1f);
                GUI.matrix = was;
            }

            // What the other one is up to: no more than how far they are.
            {
                var at = new Vector2(x - 372f, y);
                var was = Turn(at, 2.5f);
                Bill("Small", at, 148f, 84f, Paper);
                Words(new Rect(at.x - 58f, at.y - 27f, 116f, 20f), Bot.Active ? "BOT" : "RIVAL", Wood.Block, Ink);
                for (int k = 0; k < Rules.Beats; k++)
                {
                    float size = k == theirs - 1 ? 28f * (1f + 0.5f * fresh[1 - p]) : 28f;
                    Print(k < theirs ? "Star" : "StarOut", new Vector2(at.x + (k - 1) * 34f, at.y + 15f), size, size, k < theirs ? Coat(1 - p) : Ink);
                }
                GUI.matrix = was;
            }

            string line = refused[p] > 0f ? refusal[p] : mine == Rules.Beats ? theirs == Rules.Beats ? "HERE WE GO" : "WAITING FOR " + (Bot.Active ? "THE BOT" : "YOUR RIVAL") : s.Turn == 0 ? "PICK THREE MOVES. THEY ALL PLAY OUT AT ONCE" : s.Tunnel >= 0 && mine <= s.Tunnel ? "IN THE TUNNEL: DUCK OR KICK" : "";
            if (line != "")
            {
                bool no = refused[p] > 0f;
                float wide = Mathf.Min(900f, Measure(line, Wood.Plain, 21f));
                var at = new Vector2(x + shake, s.Tunnel >= 0 ? 662f : 698f);
                var was = Turn(at, -0.5f);
                Bill("Strip", at, wide + 64f, 48f, no ? Red : Paper);
                Words(new Rect(at.x - wide * 0.5f, at.y - 10.5f, wide, 21f), line, Wood.Plain, no ? Cream : Ink, 1f);
                GUI.matrix = was;
            }
            Keys(s, x, p, open, mine);
            GUI.matrix = all;
        }

        /// <summary>The time that's left, and it burns.</summary>
        static void Fuse(Vector2 at, float part, bool hurry)
        {
            const float wide = 520f;
            Bill("Fuse", at, wide + 36f, 28f, Paper);
            float x0 = at.x - wide * 0.5f, spark = x0 + wide * part, size = (hurry ? 58f : 46f) * (0.9f + 0.2f * UI.Pulse(hurry ? 26f : 17f));
            Part("Rope", new Rect(x0, at.y - 5.6f, wide, 11.2f), part, hurry ? Red : Ink);
            Rule(new Rect(spark, at.y - 1f, x0 + wide - spark, 2f), Ink);
            var was = Turn(new Vector2(spark, at.y), Mathf.Floor(Time.unscaledTime * 12f) * 47f);
            Print("Spark", new Vector2(spark, at.y), size, size, Color.white);
            GUI.matrix = was;
        }

        /// <summary>Which key does what, along the bottom. What can't be picked is dim, but only where the other one can't see that.</summary>
        static void Keys(TrainState s, float x, int p, bool open, int mine)
        {
            for (int i = 0; i < order.Length; i++)
            {
                bool can = mine < Rules.Beats && (!open || s.CanPick(p, order[i]));
                float a = can ? 1f : 0.42f;
                var r = Bill("Key", new Vector2(x + (i - 1.5f) * 226f, 1013f), 212f, 58f, Papers[(int)order[i]], a);
                string key = Key(p, order[i]).ToUpperInvariant();
                float wide = Mathf.Clamp(Measure(key, Wood.Block, 16f) + 18f, 40f, 104f);
                var cap = new Rect(r.x + 12f, r.y + 11f, wide, 36f);
                Rule(cap, UI.Alpha(Ink, a));
                Words(new Rect(cap.x + 7f, cap.y + 10f, wide - 14f, 16f), key, Wood.Block, UI.Alpha(Paper, a), 1f);
                Words(new Rect(cap.xMax + 12f, r.y + 16.5f, r.xMax - cap.xMax - 26f, 25f), names[(int)order[i]], Wood.Head, UI.Alpha(Ink, a), 1.1f);
            }
        }

        // ---------------------------------------------------------------- while it plays out

        void Film(TrainState s)
        {
            if (s.Outcome != 0 || s.Stage != Stage.Show) return;
            int k = s.Beat(out float t);
            var b = s.Beats[k];
            for (int who = 0; who < 2; who++)
            {
                var hurt = b.Hurt(who);
                bool out_ = hurt != Hurt.None && t > Beat.When(hurt);
                float turn = Mathf.Clamp01((t + 0.22f) / 0.18f), go = Smooth((t - 1.28f) / 0.2f); // it's turned over a moment before, and gone when the next one comes
                if (k == s.BeatCount - 1) go = 0f;
                float squeeze = Mathf.Abs(Mathf.Cos(turn * Mathf.PI)), rise = (1f - Smooth((s.Since - 0.1f) / 0.35f)) * 300f + go * 300f;
                if (squeeze < 0.08f) continue; // on its edge
                var at = new Vector2(who == 0 ? 134f : UI.W - 134f, 918f + rise);
                var was = Turn(at, who == 0 ? -2f : 2f, squeeze, 1f);
                var move = b.Move(who);
                if (turn < 0.5f) Bill("CardBack", at, 172f, 226f, Color.white);
                else if (move != Move.None) Bill(cards[(int)move], at, 172f, 226f, Color.white);
                else // they ran out of time
                {
                    var r = Bill("Small", at, 172f, 226f, Paper);
                    Words(new Rect(r.x + 18f, r.center.y - 13f, r.width - 36f, 26f), names[0], Wood.Head, Ink);
                }
                if (out_ && squeeze > 0.9f)
                {
                    float hit = 1f + 0.8f * (1f - Smooth((t - Beat.When(hurt)) / 0.12f));
                    Print("Cross", at + new Vector2(0f, 6f), 150f * hit, 150f * hit, Color.white);
                }
                GUI.matrix = was;
            }
            // Which of the three it is, and where the tunnel comes.
            float up = (1f - Smooth((s.Since - 0.1f) / 0.35f)) * 90f;
            Bill("Key", new Vector2(UI.W * 0.5f, 1013f + up), 236f, 58f, Paper);
            for (int i = 0; i < Rules.Beats; i++)
            {
                var at = new Vector2(UI.W * 0.5f + (i - 1) * 70f, 1013f + up);
                bool now = i == k && t > -0.2f, was = i < k;
                float size = now ? 38f : 28f;
                var c = now ? Red : was ? UI.Alpha(Ink, 0.45f) : Ink;
                if (i == s.Tunnel) Print("Arch", at, size * 1.35f, size * 0.81f, c);
                else Print(was || now ? "Star" : "StarOut", at, size, size, c);
            }
        }

        static void Ending(TrainState s)
        {
            float t = (s.Over - 0.35f) / 3f, a = Mathf.Clamp01(t * 14f); // low, for the match writes over the middle
            if (a <= 0f) return;
            int won = s.Outcome - 1;
            int me = GameManager.LocalPlayer;
            string big = me < 0 ? Name(won) + " STAYS ON BOARD" : me == won ? "YOU STAY ON BOARD" : "END OF THE LINE";
            string because = s.HeartsNow(1 - won) > 0 ? "Time is up, and more hearts win" : s.NextHit ? "The next hit decided it" : (me == won || me < 0 ? "Three hits, and off they go" : "Three hits, and off you go");
            Headline(new Vector2(UI.W * 0.5f, 874f), Mathf.Min(1180f, UI.W - 120f), 184f, big, because, me >= 0 && me != won ? Ink : Red, t, a, 0.7f);
        }
    }
}
