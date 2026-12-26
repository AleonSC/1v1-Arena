using System;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>How a card lies on the table, or stands in somebody's rack.</summary>
    public struct Lie
    {
        public const int Everybody = -1;

        /// <summary>The middle of it.</summary>
        public Vector3 At;
        /// <summary>The side that has it the right way up, how far it's turned from that, and how far it leans towards them, in degrees.</summary>
        public int Side;
        public float Yaw, Lean;
        /// <summary>Face up, and whose eyes that's for: a side's, or everybody's.</summary>
        public bool Up;
        public int For;
        /// <summary>How large it is next to a card on the table: in a rack they're closer to your eyes.</summary>
        public float Size;
        /// <summary>It doesn't count: a shade darker.</summary>
        public bool Dim;
    }

    /// <summary>
    /// A game with a whole deck. A card is rank * 4 + suit: the ace is rank 0, the king 12; hearts, spades, diamonds, clubs. How the deck
    /// is shuffled follows from the seed, so all that has to be known is how many have been drawn, and whose they are. Where each card lies
    /// is worked out here too, from the state of the game and how long ago the last move was: a card that flies about gets there by itself,
    /// see DenCards.
    /// </summary>
    public abstract class CardGame : TableGame
    {
        public const int Cards = 52, Suits = 4, Ranks = 13;

        public static int Rank(int card) => card / Suits;
        public static int Suit(int card) => card % Suits;
        public static bool Black(int card) => (card & 1) != 0;
        /// <summary>From 2 to 14: the ace is the highest.</summary>
        public static int High(int card) => card < Suits ? 14 : card / Suits + 1;

        /// <summary>The deck from the top, and where in it each card is.</summary>
        protected readonly byte[] Order = new byte[Cards], Place = new byte[Cards];
        protected int Seed;

        /// <summary>hand: for games that shuffle again every time.</summary>
        protected void Shuffle(int seed, int hand = 0)
        {
            Seed = seed & 0xFFFF;
            uint r = (uint)(Seed + hand * 65536) * 2654435761u + 12345u;
            if (r == 0) r = 1;
            for (int i = 0; i < Cards; i++) Order[i] = (byte)i;
            for (int warm = 0; warm < 4; warm++) Next(ref r);
            for (int i = Cards - 1; i > 0; i--)
            {
                int k = (int)(Next(ref r) % (uint)(i + 1));
                byte was = Order[i]; Order[i] = Order[k]; Order[k] = was;
            }
            for (int i = 0; i < Cards; i++) Place[Order[i]] = (byte)i;
        }

        static uint Next(ref uint r) { r ^= r << 13; r ^= r >> 17; r ^= r << 5; return r; }

        // ------------------------------------------------------------------ what a player can do

        /// <summary>Each has cards that the other mustn't see. Then two at one screen have to take turns to look.</summary>
        public virtual bool Secret => false;
        /// <summary>Whoever's turn it is has to see their own cards for it.</summary>
        public virtual bool Blind => Secret && !Over;

        /// <summary>How many buttons there are to choose from while somebody points there, and the move that each stands for. Without any they point at cards.</summary>
        public virtual int Offers(int hover) => 0;
        public virtual int Offer(int hover, int i) => -1;
        /// <summary>Which of the buttons that is, and what to point at for another one.</summary>
        public virtual int Offered(int hover) => hover;
        public virtual int Offering(int hover, int i) => i;

        /// <summary>What's next to what they point at, as they see it: x to the right, y up.</summary>
        public virtual int Beside(int side, int hover, int x, int y)
        {
            int n = Offers(hover), way = x - y, i = Offered(hover);
            if (n == 0 || way == 0) return hover;
            for (int k = i + way; k >= 0 && k < n; k += way) if (Fits(Offer(hover, k))) return Offering(hover, k);
            return hover;
        }

        /// <summary>What they point at has to be there. anew: it has just become their turn.</summary>
        public virtual int Settle(int side, int hover, bool anew)
        {
            int n = Offers(hover);
            if (n == 0) return hover;
            int i = anew ? 0 : Mathf.Clamp(Offered(hover), 0, n - 1);
            for (int k = 0; k < n; k++)
            {
                if (i + k < n && Fits(Offer(hover, i + k))) return Offering(hover, i + k);
                if (i - k >= 0 && Fits(Offer(hover, i - k))) return Offering(hover, i - k);
            }
            return hover;
        }

        /// <summary>What to point at to have this card, or -1 if there's nothing to be done with it.</summary>
        public virtual int Touch(int side, int card) => -1;
        /// <summary>What they point at is this card, in their own rack.</summary>
        public virtual bool Touched(int hover, int card) => false;
        /// <summary>What they point at lies on the table. False if it doesn't, or if it's nothing in particular.</summary>
        public virtual bool Marked(int hover, out Vector3 at) { at = default; return false; }

        public override int Aim(int hover)
        {
            int n = Offers(hover), i = Offered(hover);
            int move = n == 0 ? hover : i >= 0 && i < n ? Offer(hover, i) : -1;
            return Fits(move) ? move : -1;
        }

        public override int Hint(int move, float left, System.Random dice)
        {
            for (int i = 0; i < Offers(0); i++) if (Offer(0, i) == move) return Offering(0, i);
            return 0;
        }

        public override int Start(int side) => 0;

        // ------------------------------------------------------------------ where everything lies

        /// <summary>How large a card in a rack is, how far it leans, how long the rack is, and how much of it there is room for cards on.</summary>
        public const float InRack = 1.25f, Lean = 50f, RackLong = 0.43f, RackRoom = 0.41f;
        /// <summary>How far from the middle of the table the rack stands, how high what's in it does, and how thick a card is in a pile.</summary>
        public const float RackAt = 0.175f, RackUp = 0.008f, Thin = 0.0006f;

        /// <summary>There are racks on the table.</summary>
        public virtual bool Racks => Secret;
        /// <summary>And they're this long.</summary>
        public virtual float RackWide => RackLong;

        /// <summary>A spot on the table as a side sees it: how far from the middle, away from them and to their right.</summary>
        public static Vector3 Spot(int side, float ahead, float right, float up = 0f) =>
            new Vector3(Floor.NookX, Floor.TableTop + 0.001f + up, Floor.NookZ) + Floor.Ahead(side) * ahead + Floor.Right(side) * right;

        /// <summary>Where every card is, so many seconds after the last move.</summary>
        public abstract void Arrange(float clock, Lie[] all);

        /// <summary>Where a side's hand goes for what they point at. With a rack it keeps out of the way, next to it.</summary>
        public virtual Vector3 Reach(int side, int hover) => Spot(side, -0.19f, 0.235f, 0.045f);

        protected static Lie Flat(Vector3 at, int side, bool up, float yaw = 0f) => new Lie { At = at, Side = side, Up = up, For = Lie.Everybody, Size = 1f, Yaw = yaw };

        /// <summary>In a pile, face down. level: how many lie below it.</summary>
        protected static Lie Piled(Vector3 at, int level, int side = 0) => Flat(at + Vector3.up * (Thin * level), side, false);

        /// <summary>In a row in somebody's rack. along: how far along it, from -0.5 to 0.5. n: how many are to its left; it lies over those.</summary>
        static Lie Held(int side, float along, int n)
        {
            float a = Lean * Mathf.Deg2Rad, half = Floor.CardLong * InRack * 0.5f, over = 0.0007f * n;
            return new Lie
            {
                At = Spot(side, -RackAt + Mathf.Cos(a) * half - Mathf.Sin(a) * over, along, RackUp + Mathf.Sin(a) * half + Mathf.Cos(a) * over),
                Side = side, Lean = Lean, Up = true, For = side, Size = InRack,
            };
        }

        readonly int[] row = new int[Cards];

        /// <summary>Puts a side's cards into its rack, in the order of sort. close: how much of a step it is to the next card of the same rank.</summary>
        protected void Rack(int side, Func<int, bool> has, Func<int, int> sort, float close, Lie[] all)
        {
            int n = 0;
            for (int c = 0; c < Cards; c++) if (has(c)) row[n++] = c;
            Array.Sort(row, 0, n, System.Collections.Generic.Comparer<int>.Create((a, b) => sort(a).CompareTo(sort(b))));
            float steps = 0f, wide = Floor.CardWide * InRack;
            for (int i = 1; i < n; i++) steps += Rank(row[i]) == Rank(row[i - 1]) ? close : 1f;
            float step = Mathf.Min(wide + 0.002f, (RackRoom - wide) / Mathf.Max(1f, steps)), at = -steps * step * 0.5f;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) at += step * (Rank(row[i]) == Rank(row[i - 1]) ? close : 1f);
                all[row[i]] = Held(side, at, i);
            }
        }

        // ------------------------------------------------------------------ chips

        /// <summary>How many chips there may be on the table at once, and how much one of them is worth.</summary>
        public const int Chips = 96;
        public virtual int Worth => 1;
        /// <summary>How many heaps of them there are, from side 0's to side 1's, and what's in each.</summary>
        public virtual int Heaps => 0;
        public virtual int Heap(int i, float clock, out Vector3 at) { at = default; return 0; }

        // ------------------------------------------------------------------ for the other machines

        /// <summary>So many bits, one after the other.</summary>
        protected static void Put(byte[] to, int at, ulong bits, int bytes) { for (int i = 0; i < bytes; i++) to[at + i] = (byte)(bits >> i * 8); }
        protected static ulong Get(byte[] from, int at, int bytes) { ulong v = 0; for (int i = 0; i < bytes; i++) v |= (ulong)from[at + i] << i * 8; return v; }
        protected static int Many(ulong bits) { int n = 0; for (; bits != 0; bits &= bits - 1) n++; return n; }
    }
}
