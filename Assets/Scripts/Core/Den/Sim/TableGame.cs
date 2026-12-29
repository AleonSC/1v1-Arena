using UnityEngine;

namespace Den.Sim
{
    /// <summary>What's on the shelf in the nook, from left to right, box by box: see ToyBox. The fast ones are chess and checkers without turns.</summary>
    public enum Toy : byte { Four, Flip, Chess, FastChess, Draughts, FastDraughts, Pairs, Blackjack, Poker, War, Fish, Eights, Tower }

    public static class ToyBox
    {
        /// <summary>How many games there are, and how many boxes they're in.</summary>
        public const int Count = (int)Toy.Tower + 1, Boxes = 5;
        /// <summary>The box with chess and checkers in it, and the one with the cards. They ask which game it's going to be.</summary>
        public const int Men = 2, Deck = 3, Blocks = 4;

        /// <summary>The first game of each box. The others in it come right after.</summary>
        static readonly Toy[] first = { Toy.Four, Toy.Flip, Toy.Chess, Toy.Pairs, Toy.Tower };
        public static Toy First(int box) => first[box];
        /// <summary>How many games are played with what's in a box.</summary>
        public static int Games(int box) => (box + 1 < Boxes ? (int)first[box + 1] : Count) - (int)first[box];
        /// <summary>The box on the shelf that a game is in.</summary>
        public static int Of(Toy kind)
        {
            int box = Boxes - 1;
            while (kind < first[box]) box--;
            return box;
        }
        public static bool Carded(Toy kind) => kind >= Toy.Pairs && kind <= Toy.Eights;
    }

    /// <summary>
    /// A game for two on the table in the nook. A move is a number, and what somebody points at is one too (Guest.Hover): for most games
    /// that's the same. Every machine has its own copy, so there's nothing in here that isn't in the few bytes of Save, but for what a
    /// bot remembers.
    /// </summary>
    public abstract class TableGame
    {
        /// <summary>How many different moves a game may have at most, and how many bytes it may take.</summary>
        public const int Choices = 4096, Size = 52;
        /// <summary>How many this one has: they're numbered from 0.</summary>
        public virtual int Range => 128;

        /// <summary>How many moves there have been.</summary>
        public int Count { get; protected set; }
        /// <summary>The side that began.</summary>
        public int First { get; protected set; }
        /// <summary>The side that has won, or -1.</summary>
        public int Winner { get; protected set; } = -1;
        /// <summary>Whose turn it is. In some games it can be the same side again.</summary>
        public abstract int Turn { get; }
        public abstract bool Over { get; }

        /// <summary>A new game. seed: how it's shuffled, 0 to 65535.</summary>
        public abstract void Clear(int first, int seed);
        /// <summary>Whether whoever's turn it is may do that.</summary>
        public abstract bool Fits(int move);
        /// <summary>False if they can't.</summary>
        public abstract bool Play(int move);

        // Most games go by turns. In those that don't, both sides move whenever they like.

        /// <summary>There are no turns: Turn says nothing then, and time counts (Tick).</summary>
        public virtual bool Turnless => false;
        /// <summary>This side doesn't have to wait for the other one.</summary>
        public virtual bool Active(int side) => !Over && Turn == side;
        /// <summary>How many moves the next one of this side comes after: those of both, or only its own if there are no turns.</summary>
        public virtual int Moved(int side) => Count;
        public virtual bool Fits(int side, int move) => Active(side) && Fits(move);
        public virtual bool Play(int side, int move) => Active(side) && Play(move);
        /// <summary>Only without turns: this side's next move came too late to be made.</summary>
        public virtual void Refuse(int side) { }
        /// <summary>One frame. ours: it's our table, so what happens here is what has happened.</summary>
        public virtual void Tick(float dt, bool ours) { }
        /// <summary>The same while the two aren't both there, and nothing goes on.</summary>
        public virtual void Idle(float dt) { }
        /// <summary>What a side points at that may do something, before every Tick: for what can be seen of a move before it's made.</summary>
        public virtual void Heed(int side, int hover) { }

        /// <summary>Seconds until the last move is out of the way.</summary>
        public virtual float Pause => 0.3f;
        /// <summary>Seconds after the last move until everybody can see what came of it. Until then nobody cheers.</summary>
        public virtual float Suspense => 0f;
        /// <summary>How much longer a bot waits, because everybody is still looking at what came of the last move.</summary>
        public virtual float Linger => 0f;
        /// <summary>How well a side does, for games that count something.</summary>
        public virtual int Points(int side) => 0;
        /// <summary>The same, as far as anybody can tell so many seconds after the last move.</summary>
        public virtual int Tally(int side, float clock) => Points(side);

        // ------------------------------------------------------------------ pointing

        /// <summary>The biggest thing you can point at, and where a side's hand starts.</summary>
        public abstract int Far { get; }
        public abstract int Start(int side);
        /// <summary>The move that this points at, or -1.</summary>
        public virtual int Aim(int hover) => Fits(hover) ? hover : -1;
        /// <summary>The same for one of the sides.</summary>
        public virtual int Aim(int side, int hover) => Active(side) ? Aim(hover) : -1;
        /// <summary>Where a bot points that is about to do this in so many seconds.</summary>
        public abstract int Hint(int move, float left, System.Random dice);

        // ------------------------------------------------------------------ for the other machines

        public abstract void Save(byte[] to);
        /// <summary>Whatever comes off the line, this has to end up as a game that can go on.</summary>
        public abstract void Load(byte[] from);

        // ------------------------------------------------------------------ somebody to play against

        /// <summary>The move of a bot. skill: 0 to 2.</summary>
        public abstract int Think(int skill, System.Random dice);

        /// <summary>How good it looks for whoever's turn it is.</summary>
        protected virtual int Judge() => 0;
        protected virtual TableGame Twin() => null;
        protected virtual void Copy(TableGame from) { }
        /// <summary>Something is about to happen: no moment to judge it.</summary>
        protected virtual bool Restless => false;
        /// <summary>Which moves to look at first: the better, the sooner the rest can be skipped.</summary>
        protected virtual int Try(int i) => i;

        const int Deepest = 48;
        TableGame[] ahead;

        TableGame After(int move, int level)
        {
            ahead ??= new TableGame[Deepest];
            var next = ahead[level] ??= Twin();
            next.ahead = ahead;
            next.Copy(this);
            next.Play(move);
            return next;
        }

        int Search(int depth, int least, int most, int level)
        {
            if (Over) return Winner < 0 ? 0 : Winner == Turn ? 10000 - level : level - 10000;
            if (depth <= 0 && !Restless || level >= Deepest) return Judge();
            for (int i = 0; i < Range; i++)
            {
                int move = Try(i);
                if (!Fits(move)) continue;
                var next = After(move, level);
                int worth = next.Turn == Turn ? next.Search(depth - 1, least, most, level + 1) : -next.Search(depth - 1, -most, -least, level + 1);
                if (worth > least) least = worth;
                if (least >= most) break;
            }
            return least;
        }

        /// <summary>Looks so many moves ahead. wobble: how far off their judgement is.</summary>
        protected int Best(int depth, float wobble, System.Random dice)
        {
            int best = -1;
            float top = float.MinValue;
            for (int i = 0; i < Range; i++)
            {
                int move = Try(i);
                if (!Fits(move)) continue;
                int enough = best < 0 ? -20000 : (int)Mathf.Floor(top - wobble * 0.5f) - 1; // what's worse than this can't become the best
                var next = After(move, 0);
                float worth = next.Turn == Turn ? next.Search(depth - 1, enough, 20000, 1) : -next.Search(depth - 1, -20000, -enough, 1);
                worth += ((float)dice.NextDouble() - 0.5f) * wobble;
                if (worth > top) { top = worth; best = move; }
            }
            return best;
        }
    }
}
