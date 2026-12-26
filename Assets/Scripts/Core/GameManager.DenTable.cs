using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// Connect Four on the table by the wall, for two who wait while others are at the TVs. Its rules are in Den/Sim/Four.cs, the rack
/// and the discs in Den/DenFour.cs. This is how you play it, what you hear of it and what's written over it. Once two sit there you
/// see it through your own eyes; if somebody else at this machine is still walking about, the room stays on the screen with a small
/// picture of the rack.
/// </summary>
public partial class GameManager
{
    readonly float[] fourHold = new float[Party.Most], fourUp = new float[Party.Most]; // until a key repeats, and how long they've pulled back from the table
    FourBot fourBot;
    int fourSeen = -1, fourCheered = -1; // the last game whose end they've felt, and that you've heard
    Vector2 fourMouse;    // where the mouse was: it only points while it moves
    readonly bool[] tvBusy = new bool[Floor.Tvs.Length];

    /// <summary>They sit at the table and somebody sits across from them.</summary>
    bool Plays4(Guest g) => g.Side >= 0 && party.Table.On(party);

    /// <summary>The one of our own guests whose side of the table we see, or -1 if none of them plays there.</summary>
    int FourEyes
    {
        get
        {
            for (int p = 0; p < Party.Most; p++) if (Mine(p) && Plays4(party.Guests[p])) return p;
            return -1;
        }
    }

    /// <summary>Everyone who plays at this machine is at the table, and a game is on.</summary>
    bool LocalAtTable
    {
        get
        {
            for (int p = 0; p < Party.Most; p++) if (Mine(p) && !Plays4(party.Guests[p])) return false;
            return true;
        }
    }

    /// <summary>In another room, with another table.</summary>
    void NewTable()
    {
        party.Table.Reset();
        fourSeen = fourCheered = -1;
    }

    /// <summary>Goes on online even while the room's owner is in a match.</summary>
    void StepTable(float dt)
    {
        var table = party.Table;
        var bot = party.Guests[1];
        if (rival == Rival.Bot && !homeward[1])
        {
            fourBot ??= new FourBot((int)(Time.unscaledTime * 1000f));
            fourBot.Step(table, party, bot, difficulty, dt);
        }
        table.Step(party, !visiting, dt);

        // Every machine for its own: up go their arms, or down goes their head.
        if (table.Board.Winner < 0 || table.Pouring || fourSeen == table.Number) return;
        fourSeen = table.Number;
        for (int side = 0; side < 2; side++)
        {
            int p = table.Who[side];
            if (p < 0 || party.Guests[p].Side != side || !(Mine(p) || rival == Rival.Bot && p == 1)) continue;
            party.Guests[p].Mood = side == table.Board.Winner ? 3f : -2.6f;
        }
    }

    /// <summary>What's to be heard of it, and when a TV is free again.</summary>
    void TableHeard()
    {
        bool close = FourEyes >= 0;
        var table = party.Table;
        if (den.Four.Landed > 0) Sfx.PlayLocal(Sound.Mallet, close ? 0.45f : 0.14f, 1.75f + 0.05f * (table.Board.Count % 4));
        if (den.Four.Poured) { Sfx.PlayLocal(Sound.Bolt, close ? 0.5f : 0.15f, 1.2f); Sfx.PlayLocal(Sound.Coins, close ? 0.6f : 0.18f, 0.8f); }
        if (fourCheered != table.Number && table.Board.Over && table.Clock > 0.5f)
        {
            fourCheered = table.Number;
            int eyes = FourEyes;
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

    // ------------------------------------------------------------------ keys and mouse

    /// <summary>Which way a step to the right on the screen goes along the columns: the first one is by the wall.</summary>
    static int Rightwards(int side) => side == 0 ? -1 : 1;

    /// <summary>The keys of a guest in a game at the table.</summary>
    void TableKeys(int p, float dt)
    {
        var g = party.Guests[p];
        int who = Devices(p), eyes = FourEyes, side = party.Guests[eyes >= 0 ? eyes : p].Side;
        int way = (Controls.LocalHeld(who, Controls.Right) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Left) ? 1 : 0);
        if (Controls.LocalPressed(who, Controls.Right) || Controls.LocalPressed(who, Controls.Left)) { fourHold[p] = 0.32f; Choose(g, g.Hover + way * Rightwards(side)); }
        else if (way != 0 && (fourHold[p] -= dt) <= 0f) { fourHold[p] = 0.11f; Choose(g, g.Hover + way * Rightwards(side)); }
        if (Controls.LocalPressed(who, Controls.Action)) Drop4(g, g.Hover);
        fourUp[p] = Controls.LocalHeld(who, Controls.Down) ? fourUp[p] + dt : 0f;
        if (fourUp[p] > 0.5f) { fourUp[p] = 0f; g.StandUp(); }
    }

    void Choose(Guest g, int column)
    {
        column = Mathf.Clamp(column, 0, Four.Wide - 1);
        if (column == g.Hover) return;
        g.Hover = column;
        Sfx.PlayLocal(Sound.Click, 0.3f, 1.4f);
    }

    void Drop4(Guest g, int column)
    {
        g.Hover = Mathf.Clamp(column, 0, Four.Wide - 1);
        if (party.Table.Drop(party, g, g.Hover)) Sfx.PlayLocal(Sound.Click, 0.5f, 0.9f);
        else if (!party.Table.Pouring && !party.Table.Board.Over) Sfx.PlayLocal(Sound.Bump, 0.35f, 1.3f);
    }

    /// <summary>The mouse over the rack. If both players are here, it's for whoever's turn it is.</summary>
    void TablePointing()
    {
        int eyes = FourEyes;
        if (shot != DenRoom.Shot.Table || eyes < 0 || !Controls.LocalPointer(out var pos, clicks)) return; // they may just have got up
        var pixel = new Vector2(pos.x * Screen.height + Screen.width * 0.5f, (pos.y + 0.5f) * Screen.height);
        if (MenuButton.Contains(new Vector2(pixel.x, Screen.height - pixel.y) / UI.Scale)) return;
        int turn = party.Table.Who[party.Table.Board.Turn];
        var g = party.Guests[turn >= 0 && Mine(turn) ? turn : eyes];
        int column = den.Column(pixel);
        if (column >= 0 && (pos - fourMouse).sqrMagnitude > 1e-7f) Choose(g, column);
        fourMouse = pos;
        foreach (var e in clicks) if (e.Down && column >= 0) { Drop4(g, column); break; }
    }

    // ------------------------------------------------------------------ over the picture

    static readonly Color[] Disc4 = { DenLook.Rgb(0xE23B32), DenLook.Rgb(0xF4BD2A) };

    string Name4(int p) => rival == Rival.Bot && p == 1 ? "BOT" : rival == Rival.Friend || p != Me ? "P" + (p + 1) : "YOU";

    /// <summary>Whose turn it is, or how it ended.</summary>
    string Say4()
    {
        var table = party.Table;
        int turn = table.Who[table.Board.Turn], won = table.Board.Winner >= 0 ? table.Who[table.Board.Winner] : -1;
        bool you = rival != Rival.Friend;
        if (table.Pouring) return "Next game";
        if (won >= 0) return you && won == Me ? "Four in a row: you win!" : $"Four in a row: {Name4(won)} wins!";
        if (table.Board.Over) return "Full: nobody wins";
        return turn < 0 ? "" : you && turn == Me ? "Your turn" : $"{Name4(turn)}'s turn{Dots()}";
    }

    /// <summary>Who plays, with their discs and how often each has won, in a box. Returns where it ends.</summary>
    float DrawPlayers4(float x, float y)
    {
        var table = party.Table;
        const float wide = 430f, high = 126f;
        var r = new Rect(x, y, wide, high);
        Pixel.Box(r);
        for (int side = 0; side < 2; side++)
        {
            int p = table.Who[side];
            if (p < 0) continue;
            bool on = !table.Pouring && (table.Board.Winner >= 0 ? table.Board.Winner == side : !table.Board.Over && table.Board.Turn == side), left = side == 0;
            float edge = left ? r.x + 38f : r.xMax - 38f;
            if (on && Pixel.Tick(0.9f)) Pixel.Disc(new Vector2(edge, r.y + 38f), 26f, Color.white);
            Pixel.Disc(new Vector2(edge, r.y + 38f), 21f, Disc4[side]);
            UI.Pixels(new Rect(left ? r.x + 72f : r.xMax - 172f, r.y + 16f, 100f, 44f), Name4(p), 37, Tint(p), left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
        }
        UI.Pixels(new Rect(r.x, r.y + 14f, r.width, 48f), $"{table.Wins[0]} : {table.Wins[1]}", 45, Color.white);
        UI.Pixels(new Rect(r.x, r.y + 72f, r.width, 40f), Say4(), 34, Pixel.Gold);
        return r.yMax;
    }

    /// <summary>The game seen through your own eyes.</summary>
    void DrawTable(float w, float h)
    {
        float y = DrawPlayers4(34f, 28f) + 14f;
        // What they're waiting for.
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

        if (over != Over.None) return;
        if (Pixel.Button(MenuButton, "GET UP")) party.Guests[FourEyes >= 0 ? FourEyes : Me].StandUp();
        Pixel.Edge(MenuButton);
        bool padded = Controls.WalksOnPad(Devices(Me)), both = rival == Rival.Friend;
        string how = both ? $"{UI.Colored("A D + Space", Tint(0))}   {UI.Colored("Arrows + Enter", Tint(1))}" : padded ? "Stick to choose, A to drop" : "A and D to choose, Space to drop, or click";
        Pixel.Say(new Rect(34, h - 60, w - 68, 40), $"{how}  ·  {(padded || both ? "Hold down to get up" : "Esc to get up")}", 34, Color.white, TextAnchor.MiddleLeft);
    }

    /// <summary>The rack in a corner, for one who plays while somebody else at this machine is up and about.</summary>
    void DrawSmall4(float w)
    {
        int eyes = FourEyes;
        if (eyes < 0) return;
        const float step = 46f, edge = 14f;
        int side = party.Guests[eyes].Side;
        var board = party.Table.Board;
        float x = w - 34f - 430f, y = DrawPlayers4(x, 100f) + 10f;
        var r = new Rect(x + (430f - step * Four.Wide) / 2f - edge, y, step * Four.Wide + edge * 2f, step * (Four.Tall + 1) + edge * 2f);
        Pixel.Box(r);
        UI.Fill(new Rect(r.x + edge, r.y + edge + step, step * Four.Wide, step * Four.Tall), Pixel.Blue);
        Vector2 Middle(int c, int row) => new Vector2(r.x + edge + step * ((side == 0 ? Four.Wide - 1 - c : c) + 0.5f), r.yMax - edge - step * (row + 0.5f));
        for (int c = 0; c < Four.Wide; c++)
            for (int row = 0; row < Four.Tall; row++)
            {
                int who = party.Table.Pouring ? -1 : board.At(c, row);
                Pixel.Disc(Middle(c, row), 19f, who < 0 ? Pixel.Night : board.Lined(c, row) && Pixel.Tick(0.5f) ? Color.white : Disc4[who]);
            }
        int turn = party.Table.Who[board.Turn];
        if (turn >= 0 && !board.Over && !party.Table.Pouring) Pixel.Disc(Middle(party.Guests[turn].Hover, Four.Tall), 19f, Disc4[board.Turn]);
    }
}
