using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The games of the nook (Art/Den/games.py): the four boxes on its shelf (all the card games come out of the last one), the one that's on the table, and the right hands of whoever
    /// sits there. The box of what's being played lies under the table for as long.
    /// </summary>
    public sealed class DenGames
    {
        const float Fetch = 0.55f; // from the shelf onto the table

        /// <summary>The right hands of whoever sits there.</summary>
        public readonly TableHand[] Hands = { new TableHand(), new TableHand() };
        /// <summary>The box that somebody at the shelf is about to take, or -1.</summary>
        public int Chosen = -1;
        /// <summary>The side of the table that our own player sees it from, or -1. They're shown what they can do.</summary>
        public int Helps = -1;
        /// <summary>The shelf can be seen. If not, neither can what stands on it.</summary>
        public bool Shelved = true;
        /// <summary>The side whose cards our own player may see, or -1: see CardGame.Secret.</summary>
        public int Eyes = -1;
        /// <summary>Another game has just been put on the table.</summary>
        public bool Swapped { get; private set; }
        public DenBoard Board => boards[On(kind)];
        /// <summary>The one with the whole deck.</summary>
        public readonly DenCards Cards;

        readonly DenBoard[] boards;
        readonly Transform[] boxes = new Transform[ToyBox.Boxes];
        readonly float[] away = new float[ToyBox.Boxes], pulled = new float[ToyBox.Boxes]; // under the table; forward on the shelf
        readonly DenMark mark;
        Toy kind;
        float since;
        bool begun;

        public DenGames(Transform room)
        {
            var games = DenLook.Add("Games", room);
            string[] names = { "BoxFour", "BoxFlip", "BoxDraughts", "BoxCards" };
            for (int i = 0; i < boxes.Length; i++) boxes[i] = games.Joint(names[i], Vector3.zero);
            var pairs = new DenPairs(room, games);
            Cards = new DenCards(room, games, pairs.Card);
            boards = new DenBoard[] { new DenFour(room), new DenFlip(room, games), new DenDraughts(room, games), pairs, Cards };
            mark = new DenMark(room);
        }

        /// <summary>Which of the boards that's played on.</summary>
        static int On(Toy kind) => Mathf.Min((int)kind, (int)Toy.Pairs + 1);

        /// <summary>One frame: the hands first, since what's in them goes where they go.</summary>
        public void Step(Party party, float t, float dt)
        {
            var table = party.Table;
            Swapped = begun && table.Kind != kind;
            since = !begun ? 9f : On(table.Kind) != On(kind) ? 0f : since + dt; // from one card game to the next the cards stay on the table
            kind = table.Kind;
            Cards.Eyes = Eyes;
            for (int side = 0; side < 2; side++) Hands[side].Step(table, party, side, dt);
            for (int i = 0; i < boards.Length; i++)
            {
                bool on = i == On(kind);
                boards[i].Show(on, since);
                boards[i].Helps = Helps;
                if (on) boards[i].Step(party, Hands, t, dt);
            }
            for (int i = 0; i < boxes.Length; i++)
            {
                float out_of = i == ToyBox.Of(kind) ? 1f : 0f;
                away[i] = !begun ? out_of : Mathf.MoveTowards(away[i], out_of, dt / Fetch);
                pulled[i] = Mathf.MoveTowards(pulled[i], i == Chosen && away[i] == 0f ? 1f : 0f, dt * 6f);
                float k = Q.Ease(away[i]), out_ = Q.Ease(pulled[i]);
                bool flat = i != (int)Toy.Pairs; // the cards stay in their tray
                Vector3 shelf = Floor.Box(i) + new Vector3(0f, 0.016f, 0.085f) * out_, under = flat ? new Vector3(Floor.NookX, 0.040f, Floor.NookZ + Floor.BoxTall * 0.5f) : new Vector3(Floor.NookX, 0.012f, Floor.NookZ);
                Vector3 at = Vector3.Lerp(shelf, under, k);
                at.y += Mathf.Sin(k * Mathf.PI) * 0.06f;
                bool seen = Shelved || away[i] > 0f;
                if (boxes[i].gameObject.activeSelf != seen) boxes[i].gameObject.SetActive(seen);
                boxes[i].localPosition = at;
                boxes[i].localRotation = Quaternion.Euler(flat ? -90f * k : 0f, 2.5f * Mathf.Sin(t * 2.4f) * out_, 0f);
            }
            begun = true;
            Mark(party, table, t);
        }

        /// <summary>What our own player points at, while it's their turn.</summary>
        void Mark(Party party, GameTable table, float t)
        {
            var board = table.Board;
            if (Helps < 0 || kind == Toy.Four || !table.On(party) || table.Pouring || board.Over || board.Turn != Helps || table.Clock < board.Pause) { mark.Hide(); return; }
            int hover = party.Guests[table.Who[Helps]].Hover;
            if (board is CardGame cards)
            {
                if (cards.Marked(hover, out var at)) mark.Show(at + Vector3.up * 0.002f, new Vector2(Floor.CardLong + 0.009f, Floor.CardWide + 0.009f), board.Aim(hover) >= 0 ? DenLook.Rgb(0xFFD34A) : DenLook.Rgb(0x9A9AA8), t);
                else mark.Hide();
                return;
            }
            int cell = kind == Toy.Draughts ? Draughts.Pointed(hover) : hover;
            bool fits = kind == Toy.Draughts ? board.Aim(hover) >= 0 || Draughts.Picked(hover) < 0 && ((Draughts)board).Moves(Draughts.Square(cell)) : board.Fits(cell);
            Vector2 size = kind == Toy.Pairs ? new Vector2(Floor.CardLong + 0.007f, Floor.CardWide + 0.007f) : Vector2.one * (kind == Toy.Flip ? Floor.FlipStep : Floor.ManStep);
            mark.Show(Floor.Place(kind, cell) + Vector3.up * 0.002f, size, fits ? DenLook.Rgb(0xFFD34A) : DenLook.Rgb(0x9A9AA8), t);
        }
    }
}
