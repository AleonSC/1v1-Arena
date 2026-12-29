using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The nook behind the living room's near wall: a shelf with games on it and a table to play them at, for two who wait while
/// others are at the TVs. Two of the boxes hold more than one game and ask which it's going to be: chess and checkers, each with turns or
/// without, and a deck of cards (see GameManager.DenCards.cs). For the tower of blocks see GameManager.DenTower.cs. The rules are in Den/Sim, the pieces in Den/DenGames.cs. This is how you pick a game and play it, what you
/// hear of it and what's written over it. Once two sit there you see it through your own eyes; if somebody else at this machine is
/// still walking about, the room stays on the screen with a small picture of the game.
/// </summary>
public partial class GameManager
{
    static readonly string[] ToyNames = { "Connect Four", "Reversi", "Chess", "Speed Chess", "Checkers", "Speed Checkers", "Pairs", "Blackjack", "Poker", "War", "Go Fish", "Crazy Eights", "Wobbly Tower" };
    static readonly string[] ToyRules =
    {
        "Take turns to drop a disc. Four in a row wins.",
        "Trap their discs between two of yours to turn them over. Most discs wins.",
        "Corner their king, so that it can't get away. White begins.",
        "No turns: move whenever you like, one piece at a time. Take their king to win.",
        "Jump over their men to take them. If you can jump, you have to.",
        "No turns: move whenever you like, one piece at a time. Take all their men to win.",
        "Turn over two cards. If they match, keep them and go again. Most pairs wins.",
        "Get closer to 21 than the bank, but not over it. Most chips after six hands wins.",
        "Texas hold'em: the best five cards out of seven. Win all of their chips.",
        "Both turn over a card, and the higher one takes them. Most cards wins.",
        "Ask for cards that match yours. Four of a kind make a book. Most books wins.",
        "Match the suit or the rank. Eights always go. Whoever has no cards left wins.",
        "Pull a block out and put it on top. Whoever brings the tower down loses.",
    };

    readonly float[] pointHold = new float[Party.Most], upHold = new float[Party.Most]; // until a key repeats, and how long they've pulled back from the table
    readonly int[] begun = new int[Party.Most]; // the game that their hand was last put in its place for
    readonly bool[] early = new bool[Party.Most];   // without turns: they've pressed while their last piece was still in the air
    TableBot tableBot;
    int tableSeen = -1, tableCheered = -1; // the last game whose end they've felt, and that you've heard
    Vector2 mouseWas;     // where the mouse was: it only points while it moves
    readonly bool[] tvBusy = new bool[Floor.Tvs.Length];

    /// <summary>They sit at the table and somebody sits across from them.</summary>
    bool InGame(Guest g) => g.Side >= 0 && party.Table.On(party);

    /// <summary>The one of our own guests whose side of the table we see, or -1 if none of them plays there.</summary>
    int TableEyes
    {
        get
        {
            if (Shares && facing >= 0) return facing;
            for (int p = 0; p < Party.Most; p++) if (Mine(p) && InGame(party.Guests[p])) return p;
            return -1;
        }
    }

    /// <summary>Everyone who plays at this machine is at the table, and a game is on.</summary>
    bool LocalAtTable
    {
        get
        {
            for (int p = 0; p < Party.Most; p++) if (Mine(p) && !InGame(party.Guests[p])) return false;
            return true;
        }
    }

    /// <summary>In another room, with another table.</summary>
    void NewTable()
    {
        party.Table.Reset();
        tableSeen = tableCheered = -1;
    }

    /// <summary>Goes on online even while the room's owner is in a match.</summary>
    void StepTable(float dt)
    {
        var table = party.Table;
        var bot = party.Guests[1];
        table.Patient = rival == Rival.Bot;
        if (rival == Rival.Bot && !homeward[1])
        {
            tableBot ??= new TableBot((int)(Time.unscaledTime * 1000f));
            tableBot.Step(table, party, bot, difficulty, dt);
        }
        table.Step(party, !visiting, dt);
        for (int p = 0; p < Party.Most; p++) if (Mine(p)) Ready(p, party.Guests[p]);
        StepCurtain();

        // Every machine for its own: up go their arms, or down goes their head.
        if (table.Board.Winner < 0 || table.Pouring || tableSeen == table.Number || table.Clock < table.Board.Suspense) return;
        tableSeen = table.Number;
        for (int side = 0; side < 2; side++)
        {
            int p = table.Who[side];
            if (p < 0 || party.Guests[p].Side != side || !(Mine(p) || rival == Rival.Bot && p == 1)) continue;
            party.Guests[p].Mood = side == table.Board.Winner ? 3f : -2.6f;
            if (side != table.Board.Winner || table.Kind != Toy.Chess && table.Kind != Toy.FastChess || !Mine(p) || !(profiles[Slot(p)] is Profile of)) continue;
            of.Record.Table(Record.Chess);
            Unlocked(p, of);
        }
    }

    /// <summary>Puts a player's hand where it has to be: at the start of a game, and when there's nothing left to do with what's in it.</summary>
    void Ready(int p, Guest g)
    {
        var table = party.Table;
        if (g.Side < 0) { begun[p] = -1; return; }
        int game = table.Number * 16 + (int)table.Kind;
        if (begun[p] != game) { begun[p] = game; asked[p] = -1; early[p] = false; g.Hover = table.Board.Start(g.Side); }
        if (table.Board is CardGame c)
        {
            bool now = c.Turn == g.Side && !c.Over;
            g.Hover = c.Settle(g.Side, g.Hover, now && asked[p] != c.Count);
            if (now) asked[p] = c.Count;
        }
        if (table.Board is Pieces men)
        {
            int picked = Pieces.Picked(g.Hover);
            if (picked >= 0 && !men.Moves(g.Side, picked)) g.Hover = Pieces.Point(Pieces.Pointed(g.Hover), -1);
            if (men.Held >= 0 && men.Turn == g.Side && picked != men.Held && table.May(party, g)) PickUp(g, men, men.Held); // it goes on jumping
            if (early[p] && !(men is Fast f && f.Flying(g.Side) != null)) { early[p] = false; Act(g); }
        }
    }

    /// <summary>What the room needs to know to show it.</summary>
    void ShowGames()
    {
        var table = party.Table;
        bool all = table.Board.Turnless, on = table.On(party);
        den.Games.Both = all && on && Mine(table.Who[0]) && Mine(table.Who[1]);
        int side = !on ? -1 : !all ? table.Board.Turn : Mine(table.Who[0]) ? 0 : 1;
        den.Games.Helps = side >= 0 && Mine(table.Who[side]) && !Curtain ? side : -1;
        for (int i = 0; i < 2 && on; i++) den.Games.Tints[i] = Tint(table.Who[i]);
        den.Games.Eyes = CardEyes;
        den.Games.Chosen = over == Over.Shelf ? choosing : -1;
    }

    /// <summary>What's to be heard of it, and when a TV is free again.</summary>
    void TableHeard()
    {
        bool close = TableEyes >= 0;
        var table = party.Table;
        var seen = den.Games.Board;
        float loud = close ? 1f : 0.3f;
        bool cards = ToyBox.Carded(table.Kind);
        if (seen is DenTower blocks) TowerHeard(blocks, loud);
        else
        {
            if (seen.Landed > 0) Sfx.PlayLocal(cards ? Sound.Click : Sound.Mallet, 0.45f * loud, (table.Kind == Toy.Four ? 1.75f : table.Kind == Toy.Flip ? 2.1f : table.Board is Pieces ? 1.55f : 0.8f) + 0.05f * (table.Board.Count % 4));
            if (seen.Turned > 0) Sfx.PlayLocal(Sound.Click, 0.45f * loud, cards ? 0.7f : 1.7f);
            if (seen.Paid > 0) Sfx.PlayLocal(Sound.Mallet, 0.30f * loud, 2.2f + 0.15f * (Time.frameCount % 3));
            if (seen.Poured) { Sfx.PlayLocal(Sound.Bolt, 0.5f * loud, 1.2f); if (!cards) Sfx.PlayLocal(Sound.Coins, 0.6f * loud, 0.8f); }
        }
        if (den.Games.Swapped) Sfx.PlayLocal(Sound.Land, 0.4f, 0.9f);
        if (tableCheered != table.Number && table.Board.Over && table.Clock > Mathf.Max(0.5f, table.Board.Suspense))
        {
            tableCheered = table.Number;
            int eyes = TableEyes;
            bool both = rival == Rival.Friend && LocalAtTable;
            if (table.Board.Winner < 0) Sfx.PlayLocal(Sound.Ding, close ? 0.5f : 0.15f, 0.7f);
            else if (!close) Sfx.PlayLocal(Sound.Ding, 0.18f, 1.2f);
            else Sfx.PlayLocal(both || party.Guests[eyes].Side == table.Board.Winner ? Sound.Win : Sound.Bump, 0.6f);
        }
        for (int tv = 0; tv < tvBusy.Length; tv++)
        {
            bool busy = party.Playing(tv) >= 0;
            if (tvBusy[tv] && !busy && close) Toast(tv == 0 ? "The big TV is free" : "The small TV is free", "Their match is over", Pixel.Gold);
            tvBusy[tv] = busy;
        }
    }

    // ------------------------------------------------------------------ the shelf

    int chooser, choosing;  // who stands there, and the box they're about to take
    int dealing = -1;       // which game they point at in the list, once they've opened a box with more than one,
    readonly int[] dealtLast = new int[ToyBox.Boxes]; // and before
    float shelfHold, refused = -9f;
    Rect nookButton;        // on the screen, or empty

    /// <summary>Off to the shelf, wherever they are.</summary>
    void ToShelf(Guest g)
    {
        clickFor = 0f;
        g.Set(Doing.Free);
        g.Go(Use.Shelf);
    }

    void OpenShelf(int p)
    {
        chooser = p;
        choosing = ToyBox.Of(party.Table.Kind);
        dealing = -1;
        dealtLast[choosing] = party.Table.Kind - ToyBox.First(choosing);
        refused = -9f;
        Show(Over.Shelf);
        Sfx.PlayLocal(Sound.Click, 0.5f, 1.1f);
    }

    void ShelfKeys(float dt)
    {
        if (!Mine(chooser) || !party.Guests[chooser].Here || homeward[chooser]) { Show(Over.None); return; } // they've gone home
        int who = Devices(chooser);
        bool list = dealing >= 0;
        int back = list ? Controls.Up : Controls.Left, on = list ? Controls.Down : Controls.Right;
        int way = (Controls.LocalHeld(who, on) ? 1 : 0) - (Controls.LocalHeld(who, back) ? 1 : 0);
        if (Controls.LocalPressed(who, on) || Controls.LocalPressed(who, back)) { shelfHold = 0.35f; Finger(way); }
        else if (way != 0 && (shelfHold -= dt) <= 0f) { shelfHold = 0.18f; Finger(way); }
        if (Controls.LocalPressed(who, Controls.Action)) { TakeGame(); return; }
        if (list && Controls.LocalPressed(who, Controls.Left)) { CloseList(); return; }
        if (!list && Controls.LocalPressed(who, Controls.Down) || Controls.SwapPressed()) { Show(Over.None); return; }

        if (!Controls.LocalPointer(out var pos, clicks)) return;
        var pixel = new Vector2(pos.x * Screen.height + Screen.width * 0.5f, (pos.y + 0.5f) * Screen.height);
        var top = new Vector2(pixel.x, Screen.height - pixel.y) / UI.Scale;
        if (MenuButton.Contains(top)) return;
        bool moved = (pos - mouseWas).sqrMagnitude > 1e-7f, down = false;
        mouseWas = pos;
        foreach (var e in clicks) down |= e.Down;
        if (list)
        {
            for (int i = 0; i < ToyBox.Games(choosing); i++)
            {
                if (!ListRow(i).Contains(top)) continue;
                if (moved || down) Finger(i - dealing);
                if (down) TakeGame();
                return;
            }
            if (down && !ListWindow.Contains(top)) CloseList();
            return;
        }
        int box = den.Box(pixel);
        if (box < 0) return;
        if (moved || down) Finger(box - choosing);
        if (down) TakeGame();
    }

    /// <summary>So many boxes further along the shelf, or games further down the list.</summary>
    void Finger(int by)
    {
        int was = dealing >= 0 ? dealing : choosing, now = Mathf.Clamp(was + by, 0, (dealing >= 0 ? ToyBox.Games(choosing) : ToyBox.Boxes) - 1);
        if (now == was) return;
        if (dealing >= 0) dealing = dealtLast[choosing] = now; else choosing = now;
        refused = -9f;
        Sfx.PlayLocal(Sound.Click, 0.35f, 1.3f);
    }

    /// <summary>The game they point at. A box with more than one stands for the one that was played last.</summary>
    Toy Pointed => (Toy)((int)ToyBox.First(choosing) + (dealing >= 0 ? dealing : dealtLast[choosing]));

    /// <summary>There's more than one game in this box, and it isn't clear yet which.</summary>
    bool Asks => dealing < 0 && ToyBox.Games(choosing) > 1;

    void CloseList()
    {
        dealing = -1;
        refused = -9f;
        Sfx.PlayLocal(Sound.Click, 0.4f, 0.8f);
    }

    /// <summary>Puts it on the table, and sits down there if there's a stool left. A box with more than one asks first which game it's going to be.</summary>
    void TakeGame()
    {
        var g = party.Guests[chooser];
        if (Asks) { dealing = dealtLast[choosing]; refused = -9f; Sfx.PlayLocal(Sound.Click, 0.5f, 1.1f); return; }
        if (Pointed != party.Table.Kind && !party.Table.Ask(party, g, Pointed)) { refused = Time.unscaledTime; Sfx.PlayLocal(Sound.Bump, 0.5f); return; }
        Sfx.PlayLocal(Sound.Pickup, 0.35f, 0.9f);
        Show(Over.None);
        if (g.Side >= 0) return;
        int stool = -1;
        for (int i = 0; i < Floor.Seats.Length; i++)
            if (Floor.Seats[i].Kind == Rest.Stool && !party.Taken(i, g) && (stool < 0 || (Floor.Seats[i].From - g.At).magnitude < (Floor.Seats[stool].From - g.At).magnitude)) stool = i;
        if (stool >= 0) { g.Set(Doing.Free); g.Go(Use.Seat, stool); }
    }

    Rect ListWindow => new Rect(UI.W / 2f - 330f, UI.H / 2f - 168f - 34f * ToyBox.Games(choosing), 660f, 88f + 68f * ToyBox.Games(choosing));
    Rect ListRow(int i) => new Rect(ListWindow.x + 26f, ListWindow.y + 70f + 68f * i, ListWindow.width - 52f, 60f);

    /// <summary>The games that can be played with what's in the box.</summary>
    void DrawList()
    {
        bool cards = choosing == ToyBox.Deck;
        Pixel.Window(ListWindow);
        Pixel.Title(new Rect(ListWindow.x, ListWindow.y + 12f, ListWindow.width, 50f), cards ? "CARD GAMES" : "CHESS & CHECKERS", 40);
        for (int i = 0; i < ToyBox.Games(choosing); i++)
        {
            var r = ListRow(i);
            var kind = (Toy)((int)ToyBox.First(choosing) + i);
            bool on = i == dealing;
            Pixel.Plate(r, on ? Pixel.Gold : Pixel.Night, on);
            var at = new Vector2(r.x + 40f, r.center.y);
            if (cards) Pixel.Suit(at, 27f, i % 4, on ? Pixel.Ink : i % 2 == 0 ? Pixel.Rose : Color.white);
            else { Pixel.Disc(at - new Vector2(6f, 0f), 12f, kind < Toy.Draughts ? Cream : DenLook.Rgb(0xE23B32)); Pixel.Disc(at + new Vector2(6f, 0f), 12f, kind < Toy.Draughts ? on ? Pixel.Ink : Pixel.Mist : Cream); }
            UI.Pixels(new Rect(r.x + 76f, r.y, r.width - 90f, r.height), ToyNames[(int)kind], 37, on ? Pixel.Ink : Color.white, TextAnchor.MiddleLeft);
            if (kind == party.Table.Kind) UI.Pixels(new Rect(r.x, r.y, r.width - 20f, r.height), "On the table", 28, on ? Pixel.Ink : Pixel.Mist, TextAnchor.MiddleRight);
        }
    }

    /// <summary>What they're about to take, under the shelf.</summary>
    void DrawShelf(float w, float h)
    {
        bool box = Asks, cards = choosing == ToyBox.Deck;
        Pixel.Title(new Rect(34, 28, 700, 50), "PICK A GAME", 45, TextAnchor.MiddleLeft);
        if (Pixel.Button(MenuButton, "BACK")) { if (dealing >= 0) CloseList(); else Show(Over.None); return; }
        Pixel.Edge(MenuButton);
        bool here = choosing == ToyBox.Of(party.Table.Kind), no = Time.unscaledTime - refused < 3f;
        var r = new Rect(w / 2f - 520f, h - 250f, 1040f, 142f);
        Pixel.Window(r);
        Pixel.Title(new Rect(r.x, r.y + 14f, r.width, 54f), box ? cards ? "DECK OF CARDS" : "CHESS & CHECKERS" : ToyNames[(int)Pointed].ToUpper(), 49);
        string say = no ? party.Guests[chooser].Side >= 0 ? "Finish this game first" : "They're in the middle of a game" : box ? cards ? $"{ToyBox.Games(choosing)} games: Pairs, Blackjack, Poker and more" : "Take turns, or play at full speed" : ToyRules[(int)Pointed];
        UI.Pixels(new Rect(r.x + 20f, r.y + 80f, r.width - 40f, 44f), say, UI.MeasurePixels(say, 34) > r.width - 40f ? 28 : 34, no ? Pixel.Rose : Color.white);
        if (den.Find(Floor.Box(choosing) + new Vector3(0f, Floor.BoxSize(choosing).y + 0.05f, 0f), out var top))
        {
            top /= UI.Scale;
            if (here) Note(top.x, top.y - 40f, "On the table");
            else Pixel.Arrow(top - new Vector2(0f, Pixel.Tick(0.6f) ? 12f : 18f), 26f, 2, Pixel.Gold);
        }
        if (dealing >= 0) DrawList();
        bool padded = Controls.WalksOnPad(Devices(chooser)), second = Devices(chooser) == 1;
        string how = dealing >= 0 ? padded ? "Stick to choose, A to take it, left to go back" : second ? "Up and down to choose, Enter to take it, left to go back" : "W and S to choose, Space to take it, or click  ·  Esc to go back"
            : padded ? "Stick to choose, A to take it, down to leave" : second ? "Left and right to choose, Enter to take it, down to leave" : "A and D to choose, Space to take it, or click  ·  Esc to leave";
        Pixel.Say(new Rect(34, h - 60, w - 68, 40), how, 34, Color.white, TextAnchor.MiddleLeft);
    }

    /// <summary>The nook and the hallway are behind whoever looks into the room, and the kitchen is easily missed: this says where they are, and takes you there.</summary>
    void DrawWayToNook(float w, float h)
    {
        var g = party.Guests[Me];
        nookButton = kitchenButton = closetButton = default;
        if (den.AtNook || Mathf.Abs(den.Yaw) > 50f || g.At.y < -Floor.Deep || Floor.InKitchen(g.At) || g.Now != Doing.Free && g.Now != Doing.Greeting && g.Now != Doing.Walking || g.Now == Doing.Walking && (g.Goal == Use.Shelf || g.Goal == Use.Fridge || g.Goal == Use.Wardrobe)) return;
        bool Way(ref Rect button, Vector3 to, string what, float up)
        {
            if (!den.Find(to, out var at)) return false;
            // The kitchen's button is over the doorway, the others at the bottom of the picture.
            button = new Rect(Mathf.Clamp(at.x / UI.Scale - 130f, 34f, w - 294f), up > 0f ? Mathf.Clamp(at.y / UI.Scale - up, 110f, h - 210f) : h - 136f, 260f, 52f);
            bool go = Pixel.Button(button, what, 34);
            Pixel.Edge(button);
            Pixel.Arrow(new Vector2(button.center.x, button.yMax + (Pixel.Tick(0.9f) ? 13f : 17f)), 18f, 2, Pixel.Gold);
            return go;
        }
        if (Way(ref nookButton, new Vector3(Floor.NookX, 0.4f, -Floor.Deep + 0.6f), "GAME NOOK", 0f)) ToShelf(g);
        if (Way(ref closetButton, new Vector3((Floor.HallLeft + Floor.HallRight) / 2f, 0.4f, -Floor.Deep + 0.6f), "MY ROOM", 0f)) ToCloset(g);
        if (Way(ref kitchenButton, new Vector3(-Floor.Wide, Floor.HatchTall, (Floor.WayNear + Floor.WayFar) / 2f), "KITCHEN", 84f)) ToFridge(g);
    }

    // ------------------------------------------------------------------ keys and mouse at the table

    /// <summary>Which way a step to the right on the screen goes along the columns: the first one is by the shelf. And a step up, along the rows.</summary>
    static int Rightwards(int side) => side == 0 ? -1 : 1;
    static int Upwards(int side) => side == 0 ? 1 : -1;

    /// <summary>The keys of a guest in a game at the table.</summary>
    void TableKeys(int p, float dt)
    {
        var g = party.Guests[p];
        if (party.Table.Board is CardGame cards) { CardKeys(p, g, cards, dt); return; }
        if (party.Table.Board is Tower tower) { TowerKeys(p, g, tower, dt); return; }
        int who = Devices(p), eyes = TableEyes, side = party.Guests[eyes >= 0 ? eyes : p].Side;
        int x = (Controls.LocalHeld(who, Controls.Right) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Left) ? 1 : 0), y = (Controls.LocalHeld(who, Controls.Up) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Down) ? 1 : 0);
        bool four = party.Table.Kind == Toy.Four, pressed = Controls.LocalPressed(who, Controls.Right) || Controls.LocalPressed(who, Controls.Left) || !four && (Controls.LocalPressed(who, Controls.Up) || Controls.LocalPressed(who, Controls.Down));
        int was = g.Hover;
        if (four) y = 0;
        if (pressed) { pointHold[p] = 0.32f; Point(g, Shifted(g.Hover, x * Rightwards(side), y * Upwards(side))); }
        else if ((x != 0 || y != 0) && (pointHold[p] -= dt) <= 0f) { pointHold[p] = 0.13f; Point(g, Shifted(g.Hover, x * Rightwards(side), y * Upwards(side))); }
        if (Controls.LocalPressed(who, Controls.Action)) Act(g);
        // Held down, once there's nothing further down to point at.
        upHold[p] = Controls.LocalHeld(who, Controls.Down) && g.Hover == was && (four || Shifted(g.Hover, 0, -Upwards(side)) == g.Hover) ? upHold[p] + dt : 0f;
        if (upHold[p] > 0.6f) { upHold[p] = 0f; g.StandUp(); }
    }

    /// <summary>What's next to what they point at, so many columns and rows further.</summary>
    int Shifted(int hover, int columns, int rows)
    {
        switch (party.Table.Kind)
        {
            case Toy.Four: return Mathf.Clamp(hover + columns, 0, Four.Wide - 1);
            case Toy.Flip: return Mathf.Clamp(hover / Flip.Side + rows, 0, Flip.Side - 1) * Flip.Side + Mathf.Clamp(hover % Flip.Side + columns, 0, Flip.Side - 1);
            case Toy.Pairs: return Mathf.Clamp(hover / Pairs.Columns + rows, 0, Pairs.Rows - 1) * Pairs.Columns + Mathf.Clamp(hover % Pairs.Columns + columns, 0, Pairs.Columns - 1);
        }
        var men = (Pieces)party.Table.Board;
        int cell = Pieces.Pointed(hover), picked = Pieces.Picked(hover), row = cell / Pieces.Side, column = cell % Pieces.Side;
        if (!men.Dark) return Pieces.Point(Mathf.Clamp(row + rows, 0, Pieces.Side - 1) * Pieces.Side + Mathf.Clamp(column + columns, 0, Pieces.Side - 1), picked);
        if (picked < 0)
        {
            // From one dark square to the next: up and down goes in a zigzag.
            row = Mathf.Clamp(row + rows, 0, Pieces.Side - 1);
            return Pieces.Point(row * Pieces.Side + Mathf.Clamp(column / 2 + columns, 0, Pieces.Side / 2 - 1) * 2 + (row & 1), -1);
        }
        // With a man in their hand: to a square where it can go, or back to its own.
        int best = -1, least = 0, side = men.Whose(picked);
        for (int way = 0; way < 8; way++)
        {
            int to = Slant(picked, way);
            if (to < 0 || men.Between(side, picked, to) < 0) continue;
            int dx = to % Pieces.Side - picked % Pieces.Side, dy = to / Pieces.Side - picked / Pieces.Side;
            int along = System.Math.Sign(dx) * columns + System.Math.Sign(dy) * rows, same = (dx > 0 == column > picked % Pieces.Side ? 1 : 0) * (rows != 0 ? 1 : 0) + (dy > 0 == row > picked / Pieces.Side ? 1 : 0) * (columns != 0 ? 1 : 0);
            if (along > 0 && along * 4 + same > least) { least = along * 4 + same; best = to; }
        }
        return Pieces.Point(best >= 0 ? best : picked, picked);
    }

    /// <summary>The eight squares that a checker could ever get to in one go: the next ones on the slant, and those behind them. -1: off the board.</summary>
    static int Slant(int from, int way)
    {
        int far = way < 4 ? 1 : 2, column = from % Pieces.Side + ((way & 1) == 0 ? -far : far), row = from / Pieces.Side + ((way & 2) == 0 ? far : -far);
        return column < 0 || column >= Pieces.Side || row < 0 || row >= Pieces.Side ? -1 : row * Pieces.Side + column;
    }

    void Point(Guest g, int at)
    {
        at = Mathf.Clamp(at, 0, party.Table.Board.Far);
        if (at == g.Hover) return;
        g.Hover = at;
        Sfx.PlayLocal(Sound.Click, 0.3f, 1.4f);
    }

    /// <summary>Takes a man off the board. A checker has few ways to go, so there's an eye on the first of them.</summary>
    void PickUp(Guest g, Pieces men, int cell)
    {
        int to = -1;
        for (int way = 0; way < 8 && to < 0 && men.Dark; way++) { to = Slant(cell, way); if (to >= 0 && men.Between(g.Side, cell, to) < 0) to = -1; }
        g.Hover = Pieces.Point(to >= 0 ? to : cell, cell);
    }

    /// <summary>Does what can be done where they point: drops a disc, turns a card over, picks up a man or puts it down.</summary>
    void Act(Guest g)
    {
        var table = party.Table;
        if (table.Pouring || table.Board.Over) return;
        if (table.Board is Eights e && table.May(party, g) && TakeEight(g, e)) return;
        if (table.Board is Pieces men && (men.Turnless || table.May(party, g)) && men.Aim(g.Side, g.Hover) < 0)
        {
            int cell = Pieces.Pointed(g.Hover), picked = Pieces.Picked(g.Hover);
            var flying = (men as Fast)?.Flying(g.Side);
            if (cell == picked && men.Held < 0) { g.Hover = Pieces.Point(cell, -1); Sfx.PlayLocal(Sound.Click, 0.4f, 0.8f); return; }
            if (men.Moves(g.Side, cell)) { PickUp(g, men, cell); Sfx.PlayLocal(Sound.Click, 0.5f, 1.1f); return; }
            if (flying != null && (picked >= 0 || flying.Move.To == cell)) { early[party.Number(g)] = true; return; } // as soon as it has landed
            Sfx.PlayLocal(Sound.Bump, 0.35f, 1.3f);
            return;
        }
        int was = g.Hover;
        if (!table.Play(party, g, table.Board.Aim(g.Side, g.Hover))) { Sfx.PlayLocal(Sound.Bump, 0.35f, 1.3f); return; }
        Sfx.PlayLocal(Sound.Click, 0.5f, 0.9f);
        if (table.Board is Pieces) g.Hover = Pieces.Point(Pieces.Pointed(was), -1);
    }

    static Rect SwapButton => new Rect(UI.W - 446f, 26f, 236f, 50f);

    /// <summary>The mouse over the game. If both players are here, it's for whoever's turn it is, or without turns for the first one.</summary>
    void TablePointing()
    {
        int eyes = TableEyes;
        if (shot != DenRoom.Shot.Table || over != Over.None || eyes < 0 || !Controls.LocalPointer(out var pos, clicks)) return; // they may just have got up
        var pixel = new Vector2(pos.x * Screen.height + Screen.width * 0.5f, (pos.y + 0.5f) * Screen.height);
        var top = new Vector2(pixel.x, Screen.height - pixel.y) / UI.Scale;
        if (MenuButton.Contains(top) || SwapButton.Contains(top)) return;
        var table = party.Table;
        int turn = table.Board.Turnless ? eyes : table.Who[table.Board.Turn];
        var g = party.Guests[turn >= 0 && Mine(turn) ? turn : eyes];
        if (table.Board is CardGame cards) { CardPointing(cards, g, top, pixel, pos); return; }
        if (table.Board is Tower tower) { TowerPointing(tower, g, pixel, pos); return; }
        int cell = den.Cell(pixel, table), at = table.Board is Pieces ? Pieces.Point(Mathf.Max(0, cell), Pieces.Picked(g.Hover)) : cell;
        bool moved = (pos - mouseWas).sqrMagnitude > 1e-7f;
        mouseWas = pos;
        if (cell < 0) return;
        if (moved) Point(g, at);
        foreach (var e in clicks) if (e.Down) { g.Hover = at; Act(g); break; }
    }

    // ------------------------------------------------------------------ over the picture

    static readonly Color Dark = DenLook.Rgb(0x1D1E26), Cream = DenLook.Rgb(0xF3E9D2);

    /// <summary>The colour of a side's pieces.</summary>
    Color Piece(int side)
    {
        switch (party.Table.Kind)
        {
            case Toy.Four: return side == 0 ? DenLook.Rgb(0xE23B32) : DenLook.Rgb(0xF4BD2A);
            case Toy.Flip: return side == 0 ? Dark : Cream;
            case Toy.Chess: case Toy.FastChess: return side == party.Table.Board.First ? Cream : Dark;
            case Toy.Draughts: case Toy.FastDraughts: return side == 0 ? DenLook.Rgb(0xE23B32) : Cream;
            default: return party.Table.Who[side] >= 0 ? Pixel.Team[party.Table.Who[side]] : Pixel.Mist;
        }
    }

    string NameAt(int p) => rival == Rival.Bot && p == 1 ? "BOT" : rival == Rival.Friend || p != Me ? "P" + (p + 1) : "YOU";

    /// <summary>Whose turn it is and what they have to do, or how it ended.</summary>
    string SayTable()
    {
        var table = party.Table;
        var board = table.Board;
        int turn = table.Who[board.Turn], won = board.Winner >= 0 ? table.Who[board.Winner] : -1;
        bool you = rival != Rival.Friend, yours = you && turn == Me;
        if (table.Pouring) return "Next game";
        if (board is CardGame cards && (!board.Over || table.Clock < board.Suspense)) return turn < 0 ? "" : SayCards(cards);
        if (board is Tower tower) return SayTower(tower, turn, won);
        if (won >= 0)
        {
            string what = board is Poker ? "All the chips: " : board is Eights && board.Points(board.Winner) == 0 ? "No cards left: " : table.Kind == Toy.Four ? "Four in a row: " : board is Chess ? "Checkmate: " : board is Fast quick ? quick.Timed ? "Time's up: " : quick.Chess ? "Got the king: " : "" : board is Draughts ? "" : $"{board.Points(board.Winner)} to {board.Points(1 - board.Winner)}: ";
            return you && won == Me ? what + (what == "" ? "You win!" : "you win!") : $"{what}{NameAt(won)} wins!";
        }
        if (board.Over) return table.Kind == Toy.Four ? "Full: nobody wins" : board is Chess c0 && c0.Stale ? "Stalemate: a draw" : board is Fast ? "Time's up: a draw" : "A draw";
        if (board is Fast fast)
        {
            int left = Mathf.CeilToInt(fast.Left);
            string clock = $"{left / 60}:{left % 60:00}";
            if (fast.Count == 0) return "No turns: go!";
            for (int side = 0; side < 2; side++)
                if (fast.Danger(side) && !(you && table.Who[side] != Me)) return $"{clock}  {(you ? "Save your king!" : NameAt(table.Who[side]) + ": save your king!")}";
            return clock;
        }
        if (turn < 0) return "";
        string next = yours ? "Your turn" : $"{NameAt(turn)}'s turn";
        switch (board)
        {
            case Flip f when f.Last >= 0 && f.At(f.Last) == board.Turn: return $"{NameAt(table.Who[1 - board.Turn])} can't go: {(yours ? "your turn" : next)} again";
            case Chess k when k.Check: return yours ? "Check! Save your king" : $"Check: {next}{Dots()}";
            case Draughts d when d.Chain >= 0: return yours ? "Go on: jump again" : $"{NameAt(turn)} jumps again";
            case Draughts d when d.Must: return yours ? "You have to jump" : $"{NameAt(turn)} has to jump";
            case Pairs c when c.Two >= 0 && table.Clock < Pairs.Look: return "Not a pair";
            case Pairs c when c.One >= 0 && c.Two < 0: return yours ? "Now find the other one" : next + Dots();
            case Pairs c when c.Count > 0 && table.Clock < Pairs.Joy: return yours ? "A pair! Go again" : "A pair!";
        }
        return yours ? next : next + Dots();
    }

    /// <summary>Who plays, with their pieces, their points and how often each has won, in a box. Returns where it ends.</summary>
    float DrawSides(float x, float y)
    {
        var table = party.Table;
        const float wide = 470f, high = 126f;
        var r = new Rect(x, y, wide, high);
        Pixel.Box(r);
        bool told = table.Clock >= table.Board.Suspense; // or it would give away how it ends
        int Won(int side) => table.Wins[side] - (!told && !table.Pouring && table.Board.Winner == side ? 1 : 0);
        for (int side = 0; side < 2; side++)
        {
            int p = table.Who[side];
            if (p < 0) continue;
            bool on = !table.Pouring && (table.Board.Winner >= 0 ? table.Board.Winner == side && told : !table.Board.Over && !table.Board.Turnless && table.Board.Turn == side), left = side == 0;
            var at = new Vector2(left ? r.x + 38f : r.xMax - 38f, r.y + 38f);
            Color c = Piece(side);
            if (on && Pixel.Tick(0.9f)) Pixel.Disc(at, 26f, Color.white);
            else if (c == Dark) Pixel.Disc(at, 23f, Pixel.Mist); // or you wouldn't see it
            Pixel.Disc(at, 21f, c);
            if (table.Kind != Toy.Four) UI.Pixels(new Rect(at.x - 24f, at.y - 20f, 48f, 40f), table.Board.Tally(side, table.Pouring ? 99f : table.Clock).ToString(), 28, c == Cream ? Pixel.Ink : Color.white);
            UI.Pixels(new Rect(left ? r.x + 72f : r.xMax - 172f, r.y + 16f, 100f, 44f), NameAt(p), 37, Tint(p), left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
        }
        UI.Pixels(new Rect(r.x, r.y + 14f, r.width, 48f), $"{Won(0)} : {Won(1)}", 45, Color.white);
        string say = SayTable();
        UI.Pixels(new Rect(r.x, r.y + 72f, r.width, 40f), say, UI.MeasurePixels(say, 34) > r.width - 24f ? 28 : 34, Pixel.Gold);
        return r.yMax;
    }

    /// <summary>The keys, in one line.</summary>
    string HowTo(bool padded)
    {
        switch (party.Table.Kind)
        {
            case Toy.Blackjack: case Toy.Poker: return padded ? "Stick to choose, A to do it" : "W and S to choose, Space to do it";
            case Toy.War: return padded ? "A to turn a card over" : "Space to turn a card over";
            case Toy.Fish: return padded ? "Stick to choose, A to ask for it" : "A and D to choose, Space to ask for it";
            case Toy.Eights: return padded ? "Stick to choose, up for the deck, A to play it" : "A and D to choose, W for the deck, Space to play it";
            case Toy.Tower when party.Table.Board is Tower { Held: true }: return padded ? "Stick to choose a place, A to let go" : "A and D to choose a place, Space to let go";
            case Toy.Tower: return padded ? "Stick to choose, hold A to pull, let go when it wobbles" : "WASD to choose, hold Space to pull, let go when it wobbles";
            case Toy.Four: return padded ? "Stick to choose, A to drop" : "A and D to choose, Space to drop";
            case Toy.Flip: return padded ? "Stick to choose, A to put a disc there" : "WASD to choose, Space to put a disc there";
            case Toy.Chess: case Toy.FastChess: case Toy.Draughts: case Toy.FastDraughts: return padded ? "Stick to choose, A to pick up and put down" : "WASD to choose, Space to pick up and put down";
            default: return padded ? "Stick to choose, A to turn a card over" : "WASD to choose, Space to turn a card over";
        }
    }

    /// <summary>What they're waiting for: how the matches at the TVs stand, down from y. Returns where there's room again.</summary>
    float DrawMatches(float y)
    {
        for (int tv = 0; tv < Floor.Tvs.Length; tv++)
        {
            int host = party.Playing(tv);
            if (host < 0 || party.Guests[host].Against < 0) continue;
            var g = party.Guests[host];
            string line = $"{(tv == 0 ? "Big TV" : "Small TV")}  {UI.Colored("P" + (host + 1), Tint(host))} {g.Red} : {g.Blue} {UI.Colored("P" + (g.Against + 1), Tint(g.Against))}{(g.Game >= 0 ? "  ·  " + GameName(ScenarioTypes[g.Game]) : "")}";
            string plain = $"{(tv == 0 ? "Big TV" : "Small TV")}  P1 {g.Red} : {g.Blue} P2{(g.Game >= 0 ? "  ·  " + GameName(ScenarioTypes[g.Game]) : "")}";
            var r = new Rect(34f, y, UI.MeasurePixels(plain, 28) + 36f, 46f);
            Pixel.Box(r);
            UI.Pixels(r, line, 28, Color.white);
            y = r.yMax + 10f;
        }
        return y;
    }

    /// <summary>The game seen through your own eyes.</summary>
    void DrawTable(float w, float h)
    {
        float y = DrawMatches(DrawSides(34f, 28f) + 14f);

        if (over != Over.None) return;
        if (party.Table.Board is CardGame cards) DrawCards(cards, w, h, y);
        if (party.Table.Board is Tower tower) DrawTower(tower, w, h);
        int eyes = TableEyes >= 0 ? TableEyes : Me;
        if (Pixel.Button(MenuButton, "GET UP")) party.Guests[eyes].StandUp();
        Pixel.Edge(MenuButton);
        if (Pixel.Button(SwapButton, "OTHER GAME")) OpenShelf(eyes);
        Pixel.Edge(SwapButton);
        bool padded = Controls.WalksOnPad(Devices(Me)), both = rival == Rival.Friend;
        string how = both ? $"{UI.Colored(party.Table.Kind == Toy.Four ? "A D + Space" : "WASD + Space", Tint(0))}   {UI.Colored("Arrows + Enter", Tint(1))}" : HowTo(padded) + (padded ? "" : party.Table.Board is Tower { Held: false } ? ", or use the mouse" : ", or click");
        Pixel.Say(new Rect(34, h - 60, w - 68, 40), $"{how}  ·  {(padded ? "Y" : "Q")} for another game  ·  {(padded || both ? "Hold down to get up" : "Esc to get up")}", 34, Color.white, TextAnchor.MiddleLeft);
    }

    /// <summary>The game in a corner, for one who plays while somebody else at this machine is up and about.</summary>
    void DrawSmallTable(float w)
    {
        int eyes = TableEyes;
        if (eyes < 0) return;
        const float edge = 14f, all = 470f;
        var table = party.Table;
        int side = party.Guests[eyes].Side;
        float left = w - 34f - all, y = DrawSides(left, 100f) + 10f;
        if (table.Board is Tower tower) { DrawSmallTower(tower, left, all, y); return; }
        if (table.Kind > Toy.Pairs) return; // cards that small can't be read
        int columns = table.Kind == Toy.Four ? Four.Wide : table.Kind == Toy.Pairs ? Pairs.Columns : 8, rows = table.Kind == Toy.Four ? Four.Tall : table.Kind == Toy.Pairs ? Pairs.Rows : 8, spare = table.Kind == Toy.Four ? 1 : 0;
        float wide = table.Kind == Toy.Four ? 46f : table.Kind == Toy.Pairs ? 54f : 42f, high = table.Kind == Toy.Pairs ? 74f : wide;
        var r = new Rect(left + (all - wide * columns) / 2f - edge, y, wide * columns + edge * 2f, high * (rows + spare) + edge * 2f);
        Pixel.Box(r);
        // As it's seen from their side: their own row is the lowest one.
        Rect At(int row, int column) => new Rect(r.x + edge + wide * (side == 0 ? columns - 1 - column : column), r.yMax - edge - high * ((table.Kind == Toy.Four || side == 0 ? row : rows - 1 - row) + 1), wide, high);
        int turn = table.Board.Turnless ? eyes : table.Who[table.Board.Turn], hover = turn >= 0 && !table.Board.Over && !table.Pouring ? party.Guests[turn].Hover : -1;
        switch (table.Board)
        {
            case Four f:
                UI.Fill(new Rect(r.x + edge, r.y + edge + high, wide * columns, high * rows), Pixel.Blue);
                for (int c = 0; c < columns; c++)
                    for (int row = 0; row < rows; row++)
                    {
                        int who = table.Pouring ? -1 : f.At(c, row);
                        Pixel.Disc(At(row, c).center, 19f, who < 0 ? Pixel.Night : f.Lined(c, row) && Pixel.Tick(0.5f) ? Color.white : Piece(who));
                    }
                if (hover >= 0 && hover < columns) Pixel.Disc(At(rows, hover).center, 19f, Piece(f.Turn));
                break;
            case Flip f:
                for (int c = 0; c < Flip.Cells; c++)
                {
                    var s = At(c / 8, c % 8);
                    UI.Fill(Pixel.Grow(s, -1.5f), DenLook.Rgb(0x1D7A4C));
                    if (f.At(c) >= 0) Pixel.Disc(s.center, 17f, Piece(f.At(c)));
                    else if (hover >= 0 && Mine(turn) && f.Fits(c)) Pixel.Disc(s.center, 5f, UI.Alpha(Color.white, 0.5f));
                    if (c == hover) Pixel.Ring(s, -4f, 4f, Pixel.Gold);
                }
                break;
            case Pieces men:
                int picked = hover < 0 ? -1 : Pieces.Picked(hover);
                bool chess = table.Kind == Toy.Chess || table.Kind == Toy.FastChess;
                for (int c = 0; c < Pieces.Cells; c++)
                {
                    var s = At(c / 8, c % 8);
                    UI.Fill(s, (c / 8 + c % 8 & 1) == 0 == chess ? DenLook.Rgb(0xD8B483) : DenLook.Rgb(0x4A2F22));
                    if (men.Whose(c) >= 0) DrawMan(s.center, men.Whose(c), men.Kind(c), c == picked && Pixel.Tick(0.5f));
                    if (hover >= 0 && c == Pieces.Pointed(hover)) Pixel.Ring(s, -4f, 4f, Pixel.Gold);
                }
                for (int i = 0; i < 2; i++)
                    if ((men as Fast)?.Flying(i) is Flight f)
                    {
                        DrawMan(Vector2.Lerp(At(f.From / 8, f.From % 8).center, At(f.Move.To / 8, f.Move.To % 8).center, f.Along), i, f.Piece.Kind, false);
                        if (f.Rook != null) DrawMan(At(f.Move.RookTo / 8, f.Move.RookTo % 8).center, i, PieceKind.Rook, false);
                    }
                break;
            case Pairs c:
                bool shut = c.Two >= 0 && table.Clock > Pairs.Look - 0.2f;
                for (int i = 0; i < Pairs.Cards; i++)
                {
                    if (c.Whose(i) >= 0) continue;
                    var s = At(i / columns, i % columns);
                    bool open = (i == c.One || i == c.Two) && !shut;
                    UI.Fill(Pixel.Grow(s, -4f), open ? Cream : Pixel.Blue);
                    if (open) UI.Pixels(s, CardName(c.Rank(i)), 37, c.Black(i) ? Pixel.Ink : DenLook.Rgb(0xC8202C));
                    if (i == hover) Pixel.Ring(s, -4f, 4f, Pixel.Gold);
                }
                break;
        }
    }

    /// <summary>A piece on the small board: a disc, and in chess the letter that players write it down with.</summary>
    void DrawMan(Vector2 at, int side, PieceKind kind, bool bright)
    {
        Color c = Piece(side);
        if (c == Dark) Pixel.Disc(at, 18f, Pixel.Mist);
        Pixel.Disc(at, 17f, bright ? Color.white : c);
        if (kind == PieceKind.Crowned) Pixel.Disc(at, 7f, Pixel.Gold);
        else if (kind < PieceKind.Man) UI.Pixels(new Rect(at.x - 20f, at.y - 18f, 40f, 36f), "PNBRQK"[(int)kind].ToString(), 28, c == Cream || bright ? Pixel.Ink : Color.white);
    }

    static string CardName(int rank) => rank == 0 ? "A" : rank == 10 ? "J" : rank == 11 ? "Q" : rank == 12 ? "K" : (rank + 1).ToString();
}
