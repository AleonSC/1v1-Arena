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

        readonly TableGame[] all = { new Four(), new Flip(), new Draughts(), new Pairs(), new Blackjack(), new Poker(), new War(), new Fish(), new Eights() };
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
        int next, seen, told = -1;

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

        /// <summary>It's this guest's turn, and the last move is out of the way. Somewhere else than at the owner's machine it has to have got there first.</summary>
        public bool May(Party party, Guest g) => g.Side >= 0 && On(party) && !Pouring && !Board.Over && Board.Turn == g.Side && Clock > Board.Pause && (told < 0 || told == (Board.Count & 255));

        /// <summary>A guest makes a move. False if they can't.</summary>
        public bool Play(Party party, Guest g, int move)
        {
            if (!May(party, g) || !Board.Fits(move)) return false;
            g.Put = Token(move);
            Hear(party);
            Clock = 0f;
            return true;
        }

        /// <summary>Which game, how far it is and which move, in one number that never comes twice. A float holds it exactly.</summary>
        int Token(int move) => (Number * 256 + (Board.Count & 255)) * TableGame.Choices + move + 1;
        public const int Tokens = 256 * 256 * TableGame.Choices;

        /// <summary>Makes whatever moves the two say they've made.</summary>
        void Hear(Party party)
        {
            for (int more = 0; more < 2 && On(party) && !Pouring && !Board.Over; more++)
            {
                int move = party.Guests[Who[Board.Turn]].Put - Token(0);
                if (move < 0 || move >= TableGame.Choices || !Board.Play(move)) return;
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
        /// <summary>The biggest thing anybody can point at, whichever game it is: see Draughts.Far.</summary>
        public const int Far = 64 * 65 - 1;

        /// <summary>One frame, on every machine. ours: it's our room, so what we say goes.</summary>
        public void Step(Party party, bool ours, float dt)
        {
            Hear(party);
            int now = (Number * 256 + (Board.Count & 255)) * 2 + (Pouring ? 1 : 0);
            Clock = now == seen ? Clock + dt : 0f;
            if (!ours) { seen = now; return; }
            told = -1;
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

            if (Pouring) { if (Clock > Tidy) Begin(next); return; }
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

        void Empty(int first) { next = first; Pouring = true; Clock = 0f; }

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
            told = -1;
            Kind = Toy.Four;
            Begin(0);
        }

        // ------------------------------------------------------------------ for the other machines

        public const int Size = 6 + TableGame.Size;

        public void Write(BinaryWriter w)
        {
            w.Write((byte)Number); w.Write((sbyte)Who[0]); w.Write((sbyte)Who[1]);
            w.Write((byte)Mathf.Min(Wins[0], 255)); w.Write((byte)Mathf.Min(Wins[1], 255));
            w.Write((byte)((Pouring ? 1 : 0) | (int)Kind << 1));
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
            Kind = (Toy)Mathf.Min(how >> 1, ToyBox.Count - 1);
            r.Read(bytes, 0, bytes.Length);
            Board.Load(bytes);
            told = Board.Count & 255;
        }
    }

    /// <summary>What a computer-controlled guest does at the table: thinks for a moment, with their hand here and there, and makes a move.</summary>
    public sealed class TableBot
    {
        readonly System.Random dice;
        int plan = -1, at = -1;
        float wait, look;

        public TableBot(int seed) => dice = new System.Random(seed);

        /// <summary>skill: 0 to 2.</summary>
        public void Step(GameTable table, Party party, Guest g, int skill, float dt)
        {
            if (!table.May(party, g)) { plan = -1; return; }
            var board = table.Board;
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
                g.Hover = wait < 0.65f && wait >= 0.35f && table.Kind != Toy.Draughts ? g.Hover : board.Hint(plan, wait, dice);
            }
            if (wait <= 0f) table.Play(party, g, plan);
        }
    }
}
