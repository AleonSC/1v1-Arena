using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The card games at the table in the nook: the buttons for what you can do, what's written next to the cards, and, for two at one screen,
/// whose cards are open. The rest of the table is in GameManager.DenTable.cs, the rules are in Den/Sim, and the cards themselves in
/// Den/DenCards.cs.
/// </summary>
public partial class GameManager
{
    readonly int[] asked = new int[Party.Most]; // how far the game was when they were last asked for a move

    // ------------------------------------------------------------------ two at one screen

    int peeker = -1, facing = -1; // of two who share a screen: whose cards are open, and through whose eyes the table is seen

    /// <summary>Both players look at this screen, and each has cards that the other mustn't see.</summary>
    bool Shares => rival == Rival.Friend && party.Table.Board is CardGame c && c.Secret && party.Table.On(party) && Mine(party.Table.Who[0]) && Mine(party.Table.Who[1]);

    /// <summary>It's somebody's turn who has to say first that the other one looks away.</summary>
    bool Curtain => Shares && !party.Table.Pouring && ((CardGame)party.Table.Board).Blind && peeker < 0;

    /// <summary>The side whose cards can be seen on this screen, or -1.</summary>
    int CardEyes
    {
        get
        {
            int p = Shares ? peeker : TableEyes;
            return p < 0 ? -1 : party.Guests[p].Side;
        }
    }

    /// <summary>Their cards are closed again as soon as it's the other one's turn, and they've seen what came of theirs.</summary>
    void StepCurtain()
    {
        if (!Shares) { peeker = facing = -1; return; }
        var table = party.Table;
        int turn = table.Who[table.Board.Turn];
        if (table.Pouring) { peeker = -1; return; }
        if (peeker >= 0 && (turn == peeker && ((CardGame)table.Board).Blind || table.Clock <= table.Board.Pause)) return;
        peeker = -1;
        facing = turn;
    }

    /// <summary>Whoever's turn it is wants to see their cards.</summary>
    void Peek(int p)
    {
        if (p != facing) { Sfx.PlayLocal(Sound.Bump, 0.35f, 1.3f); return; }
        peeker = p;
        asked[p] = -1;
        Sfx.PlayLocal(Sound.Pickup, 0.35f, 1.2f);
    }

    static Rect PeekButton => new Rect(UI.W / 2f - 260f, UI.H / 2f + 46f, 520f, 72f);

    void DrawCurtain(float w, float h)
    {
        var r = new Rect(w / 2f - 430f, h / 2f - 150f, 860f, 300f);
        Pixel.Window(r);
        Pixel.Title(new Rect(r.x, r.y + 24f, r.width, 60f), $"P{facing + 1}: YOUR TURN", 56, facing % Pixel.Team.Length);
        UI.Pixels(new Rect(r.x, r.y + 104f, r.width, 48f), $"P{party.Table.Who[1 - party.Guests[facing].Side] + 1}, look away!", 37, Color.white);
        bool hot = PeekButton.Contains(Event.current.mousePosition);
        Pixel.Plate(PeekButton, hot ? Pixel.Gold : Pixel.Night, hot);
        string key = Controls.WalksOnPad(Devices(facing)) ? "A" : Devices(facing) == 1 ? "Enter" : "Space";
        UI.Pixels(PeekButton, $"{key} to see your cards", 37, hot ? Pixel.Ink : Color.white);
    }

    // ------------------------------------------------------------------ what they can do

    /// <summary>A button for something they can do: what it says, what they point at with it, whether it can be done, and whether they point at it. suit: one that's drawn on it, or -1.</summary>
    struct Choice
    {
        public string Says;
        public int At, Suit;
        public bool Can, On;
    }

    readonly Choice[] choices = new Choice[8];

    /// <summary>Everything that somebody can choose from now, besides the cards themselves. Returns how many there are.</summary>
    int Choose(CardGame game, Guest g)
    {
        var table = party.Table;
        if (g.Side < 0 || game.Turn != g.Side || game.Over || table.Pouring || !table.On(party) || Curtain || table.Clock <= game.Pause) return 0;
        int n = game.Offers(g.Hover);
        for (int i = 0; i < n; i++)
        {
            int move = game.Offer(g.Hover, i);
            choices[i] = new Choice { At = game.Offering(g.Hover, i), On = game.Offered(g.Hover) == i, Can = move < 0 || game.Fits(move), Suit = -1, Says = "BACK" };
            if (game is Eights && i < CardGame.Suits) { choices[i].Suit = i; choices[i].Says = SuitNames[i].ToUpper(); }
            else if (!(game is Eights)) choices[i].Says = Says(game, g.Side, move);
        }
        if (n > 0) return n;
        if (game is Fish) { choices[0] = new Choice { Says = $"ANY {Many(g.Hover).ToUpper()}?", At = g.Hover, Can = game.Fits(g.Hover), On = true, Suit = -1 }; return 1; }
        if (game is Eights e)
        {
            bool pass = e.Fits(Eights.Pass);
            choices[0] = new Choice { Says = pass ? "PASS" : $"DRAW ({Eights.Most - e.Drew})", At = Eights.Draw, Can = pass || e.Fits(Eights.Draw), On = g.Hover == Eights.Draw, Suit = -1 };
            return 1;
        }
        return 0;
    }

    static string Says(CardGame game, int side, int move)
    {
        switch (game)
        {
            case Blackjack b: return b.Betting ? $"BET {b.Much(side, move - Blackjack.Bet)}" : move == Blackjack.Hit ? "HIT" : move == Blackjack.Stand ? "STAND" : "DOUBLE";
            case Poker p:
                int call = p.ToCall(side);
                return move == Poker.Fold ? "FOLD" : move == Poker.Call ? call > 0 ? $"CALL {call}" : "CHECK" : move == Poker.Raise ? $"{(call > 0 ? "RAISE" : "BET")} {p.Raises(side) - call}" : move == Poker.AllIn ? $"ALL IN {p.Everything(side)}" : "DEAL";
            case War w: return w.Wars > 0 && w.Fits(0) ? "GO TO WAR" : "TURN OVER";
        }
        return "";
    }

    static Rect ChoiceRow(int i, int n) => new Rect(UI.W - 374f, UI.H - 88f - 74f * (n - i), 340f, 64f);

    void DrawChoices(int n)
    {
        for (int i = 0; i < n; i++)
        {
            var c = choices[i];
            var r = ChoiceRow(i, n);
            Pixel.Plate(r, !c.Can ? Pixel.Plum : c.On ? Pixel.Gold : Pixel.Night, c.On && c.Can);
            Color ink = !c.Can ? UI.Alpha(Pixel.Mist, 0.5f) : c.On ? Pixel.Ink : Color.white;
            if (c.Suit >= 0) Pixel.Suit(new Vector2(r.x + 44f, r.center.y), 36f, c.Suit, c.On ? Pixel.Ink : c.Suit % 2 == 0 ? Pixel.Rose : Color.white);
            UI.Pixels(c.Suit >= 0 ? new Rect(r.x + 50f, r.y, r.width - 50f, r.height) : r, c.Says, UI.MeasurePixels(c.Says, 37) > r.width - 24f ? 28 : 37, ink);
        }
    }

    /// <summary>An eight comes out of the rack first, and then they choose a suit for it, or put it back. False if that's not what they're doing.</summary>
    bool TakeEight(Guest g, Eights e)
    {
        int held = Eights.Picked(g.Hover);
        if (held >= 0 && e.Aim(g.Hover) < 0) { g.Hover = held; Sfx.PlayLocal(Sound.Click, 0.4f, 0.8f); return true; }
        if (held >= 0 || g.Hover >= CardGame.Cards || CardGame.Rank(g.Hover) != Eights.Eight || !e.Holds(g.Side, g.Hover)) return false;
        g.Hover = e.PickUp(g.Side, g.Hover);
        Sfx.PlayLocal(Sound.Click, 0.5f, 1.1f);
        return true;
    }

    // ------------------------------------------------------------------ keys and mouse

    /// <summary>The keys of a guest who plays cards.</summary>
    void CardKeys(int p, Guest g, CardGame game, float dt)
    {
        int who = Devices(p);
        bool act = Controls.LocalPressed(who, Controls.Action), closed = Shares && game.Blind && peeker != p;
        int x = (Controls.LocalHeld(who, Controls.Right) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Left) ? 1 : 0), y = (Controls.LocalHeld(who, Controls.Up) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Down) ? 1 : 0);
        bool pressed = Controls.LocalPressed(who, Controls.Right) || Controls.LocalPressed(who, Controls.Left) || Controls.LocalPressed(who, Controls.Up) || Controls.LocalPressed(who, Controls.Down);
        int was = g.Hover;
        if (closed) { if (act && Curtain) Peek(p); }
        else
        {
            if (pressed) { pointHold[p] = 0.32f; Point(g, game.Beside(g.Side, g.Hover, x, y)); }
            else if ((x != 0 || y != 0) && (pointHold[p] -= dt) <= 0f) { pointHold[p] = 0.13f; Point(g, game.Beside(g.Side, g.Hover, x, y)); }
            if (act) Act(g);
        }
        // Held down, once there's nothing further down.
        upHold[p] = y < 0 && g.Hover == was && (closed || game.Beside(g.Side, g.Hover, 0, -1) == g.Hover) ? upHold[p] + dt : 0f;
        if (upHold[p] > 0.6f) { upHold[p] = 0f; g.StandUp(); }
    }

    /// <summary>The mouse over the cards and the buttons. g: whose turn it is, if that's one of ours.</summary>
    void CardPointing(CardGame game, Guest g, Vector2 top, Vector2 pixel, Vector2 pos)
    {
        bool moved = (pos - mouseWas).sqrMagnitude > 1e-7f, down = false;
        mouseWas = pos;
        foreach (var e in clicks) down |= e.Down;
        if (Curtain) { if (down && PeekButton.Contains(top)) Peek(facing); return; }
        if (Shares && game.Blind && (peeker < 0 || party.Guests[peeker] != g)) return; // they still look at what they've done
        int n = Choose(game, g);
        for (int i = 0; i < n; i++)
        {
            if (!ChoiceRow(i, n).Contains(top)) continue;
            if (choices[i].Can && (moved && !(game is Eights && game.Offers(g.Hover) == 0) || down)) Point(g, choices[i].At);
            if (down) { if (choices[i].Can) Act(g); else Sfx.PlayLocal(Sound.Bump, 0.35f, 1.3f); }
            return;
        }
        int card = den.Cell(pixel, party.Table.Kind), at = card < 0 ? -1 : game.Touch(g.Side, card);
        if (at < 0) return;
        if (moved && game.Offers(g.Hover) == 0) Point(g, at); // with an eight in their hand they choose a suit
        if (down) { g.Hover = at; Act(g); }
    }

    // ------------------------------------------------------------------ in words

    static readonly string[] SuitNames = { "Hearts", "Spades", "Diamonds", "Clubs" };

    /// <summary>"kings", or "a king". rank: from 0, the ace.</summary>
    static string Many(int rank) => rank == 0 ? "aces" : rank == 10 ? "jacks" : rank == 11 ? "queens" : rank == 12 ? "kings" : rank + 1 + "s";
    static string One(int rank) => rank == 0 ? "an ace" : rank == 7 ? "an 8" : "a " + (rank == 10 ? "jack" : rank == 11 ? "queen" : rank == 12 ? "king" : (rank + 1).ToString());

    /// <summary>What a poker hand is called.</summary>
    static string HandName(int value)
    {
        int rank = Poker.Named(value) % 14 - 1; // from 0, the ace
        if (rank < 0) rank = 0;
        switch (Poker.Of(value))
        {
            case Poker.Kind.High: string one = One(rank); one = one.Substring(one.IndexOf(' ') + 1); return char.ToUpper(one[0]) + one.Substring(1) + " high";
            case Poker.Kind.Pair: return "A pair of " + Many(rank);
            case Poker.Kind.TwoPair: return "Two pair, " + Many(rank) + " up";
            case Poker.Kind.Three: return "Three " + Many(rank);
            case Poker.Kind.Straight: return "A straight";
            case Poker.Kind.Flush: return "A flush";
            case Poker.Kind.FullHouse: return "A full house";
            case Poker.Kind.Four: return "Four " + Many(rank);
            default: return rank == 0 ? "A royal flush" : "A straight flush";
        }
    }

    /// <summary>"You take", or "P2 takes".</summary>
    string Does(int side, string what, string you = "You")
    {
        int p = party.Table.Who[side];
        return rival != Rival.Friend && p == Me ? you + " " + what : $"{NameAt(p)} {what}s";
    }

    /// <summary>What's going on in a card game that isn't over yet.</summary>
    string SayCards(CardGame game)
    {
        var table = party.Table;
        float clock = table.Clock;
        int turn = table.Who[game.Turn];
        bool yours = rival != Rival.Friend && turn == Me;
        string name = NameAt(turn), next = yours ? "Your turn" : $"{name}'s turn{Dots()}";
        switch (game)
        {
            case Blackjack b:
                if (b.Shown && clock < b.Suspense) return "The bank plays" + Dots();
                if (b.Shown && (clock < b.Pause + 1f || b.Over)) return $"{NameAt(table.Who[0])} {Signed(b.Gain(0))}    {NameAt(table.Who[1])} {Signed(b.Gain(1))}";
                if (b.Betting) return $"Hand {b.Hand + 1} of {Blackjack.Hands}: {(yours ? "place your bet" : name + " bets" + Dots())}";
                return yours ? "Hit or stand?" : next;
            case Poker p:
                if (!p.Playing)
                {
                    if (clock < p.Suspense) return p.Last == Poker.AllIn || p.Stack(0) == 0 || p.Stack(1) == 0 ? "All in!" : "Show your cards!";
                    if (p.Won == Poker.Split) return "The same: they split the pot";
                    return p.Folded ? $"{Does(1 - p.Won, "fold")}: {Does(p.Won, "win", "you")} {p.Pot}" : $"{Does(p.Won, "win")} {p.Pot}: {HandName(p.Worthy(p.Won, 5)).ToLower()}";
                }
                string did = p.Last == Poker.Raise ? "raise" : p.Last == Poker.AllIn ? "go all in" : "";
                if (did != "" && p.ToCall(p.Turn) > 0) did = p.Last == Poker.AllIn ? $"{NameAt(table.Who[1 - p.Turn])} {(rival != Rival.Friend && table.Who[1 - p.Turn] == Me ? "are" : "is")} all in" : Does(1 - p.Turn, did); else did = "";
                return yours ? did != "" ? $"{did}: {p.ToCall(p.Turn)} to call" : p.ToCall(p.Turn) > 0 ? $"{p.ToCall(p.Turn)} to call" : "Check or bet?" : did != "" ? did + Dots() : next;
            case War w:
                if (w.Wars > 0) return w.Wars > 1 ? "WAR AGAIN!" : "WAR!";
                if (w.Ended && clock < w.Pause + 0.4f) return w.Took < 0 ? "Nobody takes them" : $"{Does(w.Took, "take")} {w.Taken} cards";
                return yours ? "Turn over a card" : next;
            case Fish f:
                if (f.Asked >= 0 && clock < f.Pause + 0.3f)
                {
                    if (clock < Fish.Answers * 0.6f) return $"{Does(f.Asker, "ask")} for {Many(f.Asked)}";
                    if (f.Got > 0) return $"{Does(f.Asker, "get")} {f.Got}";
                    if (!f.Fished) return "No, and the pond is empty";
                    return clock < Fish.Answers + Fish.Fishes ? "Go fish!" : f.Lucky ? $"Caught {One(f.Asked)}! Go again" : "No luck";
                }
                return yours ? "Ask for something you have" : next;
            case Eights e:
                if (!yours) return e.Drew > 0 ? Does(e.Turn, "draw") + Dots() : next;
                for (int c = 0; c < CardGame.Cards; c++)
                    if (e.Holds(e.Turn, c) && e.Follows(c)) return e.Called ? $"{SuitNames[e.Next]}, or an 8" : $"{SuitNames[e.Next]}, {One(CardGame.Rank(e.Top))} or an 8".Replace(", an 8 or an 8", " or an 8");
                return e.Fits(Eights.Draw) ? "Nothing goes: draw a card" : "Nothing goes: pass";
        }
        return next;
    }

    static string Signed(int gain) => gain > 0 ? "+" + gain : gain == 0 ? "+0" : gain.ToString();

    // ------------------------------------------------------------------ over the picture

    /// <summary>A few words at a spot on the table. They begin there, or with `mid` that's their middle.</summary>
    void Tag(Vector3 where, string text, Color ink, bool mid = false)
    {
        if (!den.Find(where, out var at)) return;
        at /= UI.Scale;
        float wide = UI.MeasurePixels(text, 28) + 30f;
        var r = new Rect(mid ? at.x - wide / 2f : at.x, at.y - 21f, wide, 42f);
        Pixel.Box(r);
        UI.Pixels(r, text, 28, ink);
    }

    /// <summary>What somebody says: over their head, or, if it's you, next to your cards.</summary>
    void Speak(int side, int eyes, string text)
    {
        if (side == eyes) { Tag(CardGame.Spot(eyes, -CardGame.RackAt, 0.228f), text, Pixel.Gold); return; }
        int p = party.Table.Who[side];
        if (p < 0 || !den.Find(den.Kids[p].Face, out var at)) return;
        at /= UI.Scale;
        float wide = UI.MeasurePixels(text, 37) + 44f;
        var r = new Rect(at.x + 90f, Mathf.Max(96f, at.y - 60f), wide, 58f);
        Pixel.Box(r);
        Pixel.Arrow(new Vector2(r.x - 10f, r.center.y), 24f, 3, Color.white);
        UI.Pixels(r, text, 37, Color.white);
    }

    /// <summary>What's written next to the cards, and the buttons. y: where there's room under the names.</summary>
    void DrawCards(CardGame game, float w, float h, float y)
    {
        var table = party.Table;
        int p = TableEyes;
        if (p < 0 || !table.On(party) || table.Pouring) return;
        int eyes = party.Guests[p].Side, open = CardEyes;
        float clock = table.Clock;
        switch (game)
        {
            case Blackjack b: BlackjackNotes(b, eyes, clock); break;
            case Poker k: PokerNotes(k, eyes, open, clock, y); break;
            case Fish f when f.Asked >= 0 && clock < f.Pause + 0.9f:
                if (clock > 0.05f) Speak(f.Asker, eyes, $"Got any {Many(f.Asked)}?");
                if (clock > Fish.Answers * 0.6f) Speak(1 - f.Asker, eyes, f.Got > 0 ? f.Got == 1 ? "Yes, one" : $"Yes, {f.Got}" : f.Fished ? "Go fish!" : "No!");
                break;
            case Eights e when e.Called:
                if (!den.Find(Eights.Pile, out var at)) break;
                at /= UI.Scale;
                Pixel.Box(new Rect(at.x - 32f, at.y - 32f, 64f, 64f), Color.white, Pixel.Ink);
                Pixel.Suit(at, 45f, e.Next, e.Next % 2 == 0 ? DenLook.Rgb(0xC8202C) : Pixel.Ink);
                break;
        }
        if (Curtain) { DrawCurtain(w, h); return; }
        int mover = table.Who[game.Turn];
        if (mover >= 0 && Mine(mover) && !(Shares && game.Blind && peeker != mover)) DrawChoices(Choose(game, party.Guests[mover]));
    }

    void BlackjackNotes(Blackjack b, int eyes, float clock)
    {
        bool told = b.Shown && clock >= b.Suspense;
        for (int side = 0; side < 2; side++)
            if (b.Stake(side) > 0 && !told) { b.Heap(side == 0 ? 1 : 2, clock, out var at); Tag(at + Floor.Right(eyes) * 0.026f, b.Stake(side).ToString(), Pixel.Gold); }
        if (b.Has(Blackjack.Bank) == 0 || !b.Shown && b.Has(0) == 2 && b.Has(1) == 2 && clock < b.Pause) return; // they're being dealt
        for (int who = 0; who <= Blackjack.Bank; who++)
        {
            bool bank = who == Blackjack.Bank;
            int sum = b.Total(who, bank ? b.Seen(clock) : b.Has(who), out bool soft), gain = told && !bank ? b.Gain(who) : 0;
            string text = sum > 21 ? $"{sum}: too many" : (!bank || told) && b.Natural(who) ? "Blackjack!" : soft && sum < 21 ? $"{sum - 10} or {sum}" : sum.ToString();
            if (told && !bank) text += "  " + Signed(gain);
            Tag(b.Sum(who, eyes), text, sum > 21 || gain < 0 ? Pixel.Rose : gain > 0 ? DenLook.Rgb(0x8CF08C) : Color.white);
        }
    }

    void PokerNotes(Poker k, int eyes, int open, float clock, float y)
    {
        string how = $"Hand {k.Hand + 1}  ·  {NameAt(party.Table.Who[k.Button])} dealt  ·  Blinds {Poker.Small(k.Hand)} and {Poker.Small(k.Hand) * 2}";
        var r = new Rect(34f, y, UI.MeasurePixels(how, 28) + 36f, 46f);
        Pixel.Box(r);
        UI.Pixels(r, how, 28, Color.white);
        Vector3 off = Floor.Right(eyes) * 0.026f;
        for (int side = 0; side < 2; side++) if (k.Stake(side) > 0) { k.Heap(side == 0 ? 1 : 3, clock, out var at); Tag(at + off, k.Stake(side).ToString(), Pixel.Gold); }
        int pot = k.Heap(2, clock, out var middle);
        if (pot > 0) Tag(middle + Floor.Ahead(eyes) * -0.045f, $"Pot {pot}", Pixel.Gold, true);
        if (!k.Playing && !k.Folded && clock > 0.9f)
        {
            int seen = k.Seen(clock);
            for (int side = 0; side < 2; side++)
                Tag(CardGame.Spot(eyes, side == eyes ? -0.088f : 0.088f, 0.064f), HandName(k.Worthy(side, seen)), clock >= k.Suspense && (k.Won == side || k.Won == Poker.Split) ? Pixel.Gold : Color.white);
        }
        else if (k.Playing && open >= 0 && (k.Last != Poker.Deal || clock > k.Pause)) Tag(CardGame.Spot(eyes, -CardGame.RackAt, 0.092f), HandName(k.Worthy(open, k.Seen(clock))), Color.white);
    }
}
