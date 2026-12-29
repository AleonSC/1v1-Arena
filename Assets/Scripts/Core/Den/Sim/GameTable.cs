using System.IO;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// The table in the nook, for two who wait for a TV, with one of the games from the shelf on it. Whoever's room it is decides who
    /// plays, when a game begins, when it's tidied up and which one is next. The moves come from the guests: each says which one they've
    /// made (Guest.Put), and every machine makes it on its own table as soon as it hears of it, so that nobody waits for their own.
    /// </summary>
    public sealed class GameTable
    {
        /// <summary>How long you can look at a finished game, and how long it takes to tidy up.</summary>
        public const float Rest = 4.5f, Tidy = 1.5f;

        readonly TableGame[] all = { new Four(), new Flip(), new Chess(), new Fast(true), new Draughts(), new Fast(false), new Pairs(), new Blackjack(), new Poker(), new War(), new Fish(), new Eights(), new Tower() };
        readonly System.Random dice;
        readonly byte[] bytes = new byte[TableGame.Size];

        /// <summary>What's on the table.</summary>
        public Toy Kind { get; private set; }
        public TableGame Board => all[(int)Kind];
        /// <summary>Which game it is: 0 to 255 and round again.</summary>
        public int Number;
        /// <summary>Whom this game is between, by their sides, and how many each has won since they sat down together.</summary>
        public readonly int[] Who = { -1, -1 }, Wins = new int[2];
        /// <summary>It's being tidied up. The rack is open at the bottom.</summary>
        public bool Pouring;
        /// <summary>Seconds since the last move, or since they began to tidy up.</summary>
        public float Clock;
        /// <summary>One of the two is a bot, who doesn't mind when you've had enough of a game.</summary>
        public bool Patient;
        /// <summary>Who begins the next game, once this one is being tidied up.</summary>
        public int Next { get; private set; }
        int seen;
        readonly int[] told = { -1, -1 }; // how many moves of each side the room's owner has made, or -1 if that's us

        /// <summary>seed: for a test that wants the same games every time. Without one they're shuffled differently each time.</summary>
        public GameTable(int? seed = null)
        {
            dice = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
            foreach (var r in all) r.Clear(0, 0);
        }

        /// <summary>The rules of one of the games, whether it's on the table or not.</summary>
        public TableGame Of(Toy kind) => all[(int)kind];

        /// <summary>Whoever sits at this side, or -1.</summary>
        public static int Sitting(Party party, int side)
        {
            for (int p = 0; p < Party.Most; p++) if (party.Guests[p].Side == side && party.Guests[p].Now == Doing.Seated) return p;
            return -1;
        }

        /// <summary>Both are there and a game is on, or has just ended.</summary>
        public bool On(Party party) => Who[0] >= 0 && Sitting(party, 0) == Who[0] && Sitting(party, 1) == Who[1];

        /// <summary>It's this guest's turn, if there are any, and the last move is out of the way. Somewhere else than at the owner's machine it has to have got there first.</summary>
        public bool May(Party party, Guest g) => g.Side >= 0 && On(party) && !Pouring && Board.Active(g.Side) && (Board.Turnless || Clock > Board.Pause) && (told[g.Side] < 0 || told[g.Side] == (Board.Moved(g.Side) & 255));

        /// <summary>A guest makes a move. False if they can't.</summary>
        public bool Play(Party party, Guest g, int move)
        {
            if (!May(party, g) || !Board.Fits(g.Side, move)) return false;
            g.Put = Token(g.Side, move);
            Hear(party);
            Clock = 0f;
            return true;
        }

        /// <summary>Which game, how far it is and which move, in one number that doesn't come again for a long time. A float holds it exactly.</summary>
        int Token(int side, int move) => ((Number & 63) * 64 + (Board.Moved(side) & 63)) * TableGame.Choices + move + 1;
        public const int Tokens = 64 * 64 * TableGame.Choices;

        /// <summary>Makes whatever moves the two say they've made.</summary>
        void Hear(Party party, bool ours = false)
        {
            if (!On(party) || Pouring) return;
            int first = Board.Turn;
            for (int i = 0; i < 2; i++)
            {
                int side = first ^ i;
                if (!Board.Active(side)) continue;
                int move = party.Guests[Who[side]].Put - Token(side, 0);
                if (move >= 0 && move < TableGame.Choices && !Board.Play(side, move) && ours) Board.Refuse(side);
            }
        }

        // ------------------------------------------------------------------ another game

        /// <summary>Whether this guest may take another game off the shelf: nobody is in the middle of one, but for them.</summary>
        public bool MaySwap(Party party, Guest g) => !On(party) || g.Side >= 0 && (Patient || Pouring || Board.Over || Board.Count == 0);

        /// <summary>A guest takes a game off the shelf. False if they can't. It's on the table once the owner's machine has heard of it.</summary>
        public bool Ask(Party party, Guest g, Toy kind)
        {
            if (kind == Kind || !MaySwap(party, g)) return false;
            g.Pick = Number * Slots + (int)kind + 1;
            g.PickFor = 1.5f;
            return true;
        }
        const int Slots = 16; // more than there are games
        public const int Picks = 256 * Slots;
        /// <summary>The biggest thing anybody can point at, whichever game it is: see Pieces.Far.</summary>
        public const int Far = 64 * 65 - 1;

        /// <summary>One frame, on every machine. ours: it's our room, so what we say goes.</summary>
        public void Step(Party party, bool ours, float dt)
        {
            Hear(party, ours);
            if (On(party) && !Pouring)
            {
                for (int side = 0; side < 2; side++) if (Board.Active(side)) Board.Heed(side, party.Guests[Who[side]].Hover);
                Board.Tick(dt, ours);
            }
            else if (!Pouring) Board.Idle(dt);
            int now = (Number * 256 + (Board.Count & 255)) * 2 + (Pouring ? 1 : 0);
            Clock = now == seen ? Clock + dt : 0f;
            if (!ours) { seen = now; return; }
            told[0] = told[1] = -1;
            if (now != seen && Board.Winner >= 0 && !Pouring) Wins[Board.Winner]++;
            seen = now;

            foreach (var g in party.Guests)
            {
                int kind = g.Here ? g.Pick - Number * Slots - 1 : -1;
                if (kind < 0 || kind >= ToyBox.Count || kind == (int)Kind || !MaySwap(party, g)) continue;
                Kind = (Toy)kind;
                Begin(g.Side >= 0 ? 1 - g.Side : 1 - Board.First); // you pick, they begin
                return;
            }

            if (Pouring) { if (Clock > Tidy) Begin(Next); return; }
            if (Board.Over && Clock > Mathf.Max(Rest, Board.Suspense + 3f)) { Empty(Board.Winner >= 0 ? 1 - Board.Winner : 1 - Board.First); return; } // whoever lost begins
            int one = Sitting(party, 0), two = Sitting(party, 1);
            // Whoever has gone home doesn't come back to their game.
            for (int side = 0; side < 2; side++) if (Who[side] >= 0 && !party.Guests[Who[side]].Here) { Forget(0); return; }
            if (one < 0 || two < 0 || one == Who[0] && two == Who[1]) return; // they can get up and come back to it
            Forget(party.Guests[one].Clock >= party.Guests[two].Clock ? 0 : 1); // new here: whoever has waited begins
            Who[0] = one; Who[1] = two;
        }

        void Forget(int first)
        {
            Who[0] = Who[1] = -1;
            Wins[0] = Wins[1] = 0;
            if (Board.Count > 0) Empty(first); else Begin(first);
        }

        void Empty(int first) { Next = first; Pouring = true; Clock = 0f; }

        void Begin(int first)
        {
            Pouring = false;
            Clock = 0f;
            Number = Number + 1 & 255;
            Board.Clear(first, dice.Next(1 << 16));
        }

        /// <summary>Nobody has ever sat here: for when we get into another room.</summary>
        public void Reset()
        {
            Who[0] = Who[1] = -1;
            Wins[0] = Wins[1] = 0;
            Number = 0;
            told[0] = told[1] = -1;
            Kind = Toy.Four;
            Begin(0);
        }

        // ------------------------------------------------------------------ for the other machines

        public const int Size = 6 + TableGame.Size;

        public void Write(BinaryWriter w)
        {
            w.Write((byte)Number); w.Write((sbyte)Who[0]); w.Write((sbyte)Who[1]);
            w.Write((byte)Mathf.Min(Wins[0], 255)); w.Write((byte)Mathf.Min(Wins[1], 255));
            w.Write((byte)((Pouring ? 1 : 0) | (int)Kind << 1 | Next << 6));
            System.Array.Clear(bytes, 0, bytes.Length);
            Board.Save(bytes);
            w.Write(bytes);
        }

        /// <summary>What the owner's machine says. Our own move since then goes in again at the next step.</summary>
        public void Read(BinaryReader r)
        {
            Number = r.ReadByte();
            for (int side = 0; side < 2; side++) Who[side] = Mathf.Clamp(r.ReadSByte(), -1, Party.Most - 1);
            if (Who[0] < 0 || Who[1] < 0 || Who[0] == Who[1]) Who[0] = Who[1] = -1;
            Wins[0] = r.ReadByte(); Wins[1] = r.ReadByte();
            int how = r.ReadByte();
            Pouring = (how & 1) != 0;
            Kind = (Toy)Mathf.Min(how >> 1 & 31, ToyBox.Count - 1);
            Next = how >> 6 & 1;
            r.Read(bytes, 0, bytes.Length);
            Board.Load(bytes);
            for (int side = 0; side < 2; side++) told[side] = Board.Moved(side) & 255;
        }
    }

    /// <summary>What a computer-controlled guest does at the table: thinks for a moment, with their hand here and there, and makes a move.</summary>
    public sealed class TableBot
    {
        readonly System.Random dice;
        int plan = -1, at = -1;
        float wait, look, idle;
        Flight noticed;

        public TableBot(int seed) => dice = new System.Random(seed);

        /// <summary>skill: 0 to 2.</summary>
        public void Step(GameTable table, Party party, Guest g, int skill, float dt)
        {
            var board = table.Board;
            if (board is Fast fast) { Hurry(table, fast, party, g, Mathf.Clamp(skill, 0, 2), dt); return; }
            if (board is Tower tower) { Build(table, tower, party, g, Mathf.Clamp(skill, 0, 2), dt); return; }
            if (!table.May(party, g)) { plan = -1; return; }
            int now = table.Number * 256 + (board.Count & 255);
            if (plan < 0 || now != at)
            {
                bool again = at == now - 1; // it was theirs just before
                at = now;
                plan = board.Think(Mathf.Clamp(skill, 0, 2), dice);
                wait = table.Kind == Toy.War ? 0.35f : (again ? 0.5f : 0.8f) + (float)dice.NextDouble() * (again ? 0.4f : 1.1f) + board.Linger; // in War there's nothing to think about
                look = 0.35f;
            }
            wait -= dt; look -= dt;
            if (look <= 0f || wait < 0.65f)
            {
                look = 0.35f + (float)dice.NextDouble() * 0.3f;
                g.Hover = wait < 0.65f && wait >= 0.35f && !(board is Pieces) ? g.Hover : board.Hint(plan, wait, dice);
            }
            if (wait <= 0f) table.Play(party, g, plan);
        }

        float Chance(float from, float to) => from + (to - from) * (float)dice.NextDouble();

        float feels, eye, mean;
        bool holds;

        /// <summary>The tower: they look for a block that comes easily, pull for as long as it seems to hold, and let go when it doesn't. How soon they notice is what makes a good one.</summary>
        void Build(GameTable table, Tower tower, Party party, Guest g, int skill, float dt)
        {
            if (!table.May(party, g)) { plan = -1; holds = false; return; }
            int now = table.Number * 256 + (tower.Count & 255);
            if (plan < 0 || now != at)
            {
                at = now; holds = false; eye = feels = idle = 0f;
                plan = tower.Think(skill, dice);
                wait = tower.Held ? Chance(0.5f, 1.1f) : Chance(0.8f, 2.0f);
                look = 0.3f;
                mean = 0f;
                for (int i = 0; i < 3; i++) mean += Chance(-1f, 1f) / 3f;
                mean = Mathf.Clamp(mean * (skill == 0 ? 1.3f : skill == 1 ? 0.6f : 0.25f), -0.58f, 0.58f); // how far off its place it's going to be
            }
            wait -= dt; look -= dt; idle += dt;
            bool begins = false;
            float was = tower.Swing;
            if (tower.Held)
            {
                g.Hover = Tower.Point(plan >= Tower.Lay ? (plan - Tower.Lay) / Tower.Fine : 1, 0.5f);
                begins = wait <= 0f && (feels - mean) * (was - mean) <= 0f && Mathf.Abs(was - feels) < 0.5f;
                feels = was;
            }
            else
            {
                if (wait > 0f) { if (look <= 0f) { look = Chance(0.35f, 0.65f); g.Hover = tower.Hint(plan, wait, dice); } }
                else g.Hover = Tower.Point(plan, 0f);
                eye -= dt;
                if (eye <= 0f)
                {
                    // Every now and then they see how it's doing.
                    eye = skill == 0 ? 0.30f : skill == 1 ? 0.14f : 0.08f;
                    feels = tower.Danger();
                    bool pulls = wait <= 0f && feels < (holds ? skill == 0 ? 0.70f : skill == 1 ? 0.53f : 0.46f : 0.30f) + 0.05f * Mathf.Max(0f, idle - 6f); // at some point it won't get any calmer
                    begins = pulls && !holds;
                    holds = pulls;
                }
            }
            int move = tower.Handle(g.Side, ref g.Hover, holds, begins);
            if (move >= 0) table.Play(party, g, move);
        }

        /// <summary>Without turns: they look out for what's coming at them, and are never quicker than a hand could be.</summary>
        void Hurry(GameTable table, Fast board, Party party, Guest g, int skill, float dt)
        {
            float sharp = skill * 0.5f;
            if (!table.May(party, g)) { plan = -1; idle = 0f; wait = 1f; return; }
            // Whoever sits across from them may begin, if they don't take for ever.
            if (board.Count == 0 && (idle += dt) < 5f) { plan = -1; wait = Chance(0.3f, 0.9f); return; }
            wait -= dt;
            var coming = board.Flying(1 - g.Side);
            if (coming != noticed)
            {
                noticed = coming;
                look = coming != null && coming.Move.Capture ? Chance(0.8f, 1.2f) * Mathf.Lerp(0.6f, 0.14f, sharp) : -1f;
            }
            if (look > 0f && (look -= dt) <= 0f) { plan = -1; wait = 0f; }
            if (board.Flying(g.Side) != null) return;
            if (plan >= 0 && !board.Fits(g.Side, plan)) { plan = -1; wait = Mathf.Max(wait, 0.1f); }
            float pace = Mathf.Lerp(0.4f, 0.12f, sharp); // for each of the two ways of their hand
            if (plan < 0)
            {
                if (wait > 0f) return;
                plan = board.Think(g.Side, skill, dice);
                wait = plan < 0 ? 0.3f : pace * 2f;
                if (plan < 0) return;
            }
            g.Hover = board.Hint(plan, wait > pace ? 1f : wait > pace * 0.5f ? 0.1f : 0f, dice);
            if (wait > 0f) return;
            table.Play(party, g, plan);
            g.Hover = Pieces.Point(Pieces.Pointed(g.Hover), -1);
            plan = -1;
            wait = Chance(0.7f, 1.3f) * Mathf.Lerp(1.5f, 0.3f, sharp);
        }
    }
}
