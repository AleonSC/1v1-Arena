using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The games of the nook (Art/Den/games.py): the five boxes on its shelf (chess and checkers share one, and all the card games come out of another), the one that's on the table, and the right hands of whoever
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
        /// <summary>Two of ours sit there, and neither waits for the other. Then the frames round what they point at have their colours.</summary>
        public bool Both;
        public readonly Color[] Tints = new Color[2];
        /// <summary>The shelf can be seen. If not, neither can what stands on it.</summary>
        public bool Shelved = true;
        /// <summary>The side whose cards our own player may see, or -1: see CardGame.Secret.</summary>
        public int Eyes = -1;
        /// <summary>Another game has just been put on the table.</summary>
        public bool Swapped { get; private set; }
        public DenBoard Board => boards[On(kind)];
        /// <summary>The one with the whole deck.</summary>
        public readonly DenCards Cards;
        public readonly DenTower Blocks;

        readonly DenBoard[] boards;
        readonly Transform[] boxes = new Transform[ToyBox.Boxes];
        readonly float[] away = new float[ToyBox.Boxes], pulled = new float[ToyBox.Boxes]; // under the table; forward on the shelf
        readonly DenMark[] marks;
        Toy kind;
        float since;
        bool begun;

        public DenGames(Transform room)
        {
            var games = DenLook.Add("Games", room);
            string[] names = { "BoxFour", "BoxFlip", "BoxMen", "BoxCards", "BoxTower" };
            for (int i = 0; i < boxes.Length; i++) boxes[i] = games.Joint(names[i], Vector3.zero);
            var pairs = new DenPairs(room, games);
            Cards = new DenCards(room, games, pairs.Card);
            var checkers = new DenPieces(room, games);
            Blocks = new DenTower(room, games);
            boards = new DenBoard[] { new DenFour(room), new DenFlip(room, games), new DenPieces(room, games, checkers), checkers, pairs, Cards, Blocks };
            marks = new[] { new DenMark(room), new DenMark(room) };
        }

        /// <summary>Which of the boards that's played on.</summary>
        static int On(Toy kind) => kind <= Toy.Flip ? (int)kind : kind <= Toy.FastChess ? 2 : kind <= Toy.FastDraughts ? 3 : kind == Toy.Pairs ? 4 : ToyBox.Carded(kind) ? 5 : 6;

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
                boards[i].Both = Both;
                if (on) boards[i].Step(party, Hands, t, dt);
            }
            for (int i = 0; i < boxes.Length; i++)
            {
                float out_of = i == ToyBox.Of(kind) ? 1f : 0f;
                away[i] = !begun ? out_of : Mathf.MoveTowards(away[i], out_of, dt / Fetch);
                pulled[i] = Mathf.MoveTowards(pulled[i], i == Chosen && away[i] == 0f ? 1f : 0f, dt * 6f);
                float k = Q.Ease(away[i]), out_ = Q.Ease(pulled[i]);
                bool flat = i != ToyBox.Deck; // the cards stay in their tray
                Vector3 size = Floor.BoxSize(i), shelf = Floor.Box(i) + new Vector3(0f, 0.016f, 0.085f) * out_, under = flat ? new Vector3(Floor.NookX, 0.0125f + size.z * 0.5f, Floor.NookZ + size.y * 0.5f) : new Vector3(Floor.NookX, 0.012f, Floor.NookZ);
                Vector3 at = Vector3.Lerp(shelf, under, k);
                at.y += Mathf.Sin(k * Mathf.PI) * 0.06f;
                bool seen = Shelved || away[i] > 0f;
                if (boxes[i].gameObject.activeSelf != seen) boxes[i].gameObject.SetActive(seen);
                boxes[i].localPosition = at;
                boxes[i].localRotation = Quaternion.Euler(flat ? -90f * k : 0f, 2.5f * Mathf.Sin(t * 2.4f) * out_, 0f);
            }
            begun = true;
            for (int side = 0; side < 2; side++) Mark(party, table, side, marks[side], t);
        }

        /// <summary>What our own player points at, while they can do something.</summary>
        void Mark(Party party, GameTable table, int side, DenMark mark, float t)
        {
            var board = table.Board;
            if (Helps != side && !Both || kind == Toy.Four || !table.On(party) || table.Pouring || !board.Active(side) || table.Clock < board.Pause) { mark.Hide(); return; }
            int hover = party.Guests[table.Who[side]].Hover;
            Color can = Both ? Tints[side] : DenLook.Rgb(0xFFD34A), cannot = Both ? Color.Lerp(can, DenLook.Rgb(0x55555F), 0.55f) : DenLook.Rgb(0x9A9AA8);
            if (board is CardGame cards)
            {
                if (cards.Marked(hover, out var at)) mark.Show(at + Vector3.up * 0.002f, new Vector2(Floor.CardLong + 0.009f, Floor.CardWide + 0.009f), board.Aim(hover) >= 0 ? can : cannot, t);
                else mark.Hide();
                return;
            }
            if (board is Tower tower)
            {
                // The blocks light up by themselves (DenTower.cs): this is the place on top for the one in their hand.
                if (!tower.Held) { mark.Hide(); return; }
                tower.Atop(tower.Slot, 0f, out var on, out var turn);
                mark.Show(on + turn * Vector3.down * (Tower.High * 0.5f - 0.0012f), new Vector2(Tower.Long, Tower.Wide), can, t, turn);
                return;
            }
            var men = board as Pieces;
            int cell = men != null ? Pieces.Pointed(hover) : hover;
            bool fits = men != null ? board.Aim(side, hover) >= 0 || Pieces.Picked(hover) < 0 && men.Moves(side, cell) : board.Fits(cell);
            Vector2 size = kind == Toy.Pairs ? new Vector2(Floor.CardLong + 0.007f, Floor.CardWide + 0.007f) : Vector2.one * (kind == Toy.Flip ? Floor.FlipStep : Floor.ManStep);
            mark.Show(Floor.Place(kind, cell) + Vector3.up * (side == 0 ? 0.002f : 0.0024f), size, fits ? can : cannot, t);
        }
    }
}
