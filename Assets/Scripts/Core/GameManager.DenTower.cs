using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The Wobbly Tower at the table in the nook: the keys and the mouse, which are held down here to pull, and what's written next to the
/// block. The rest of the table is in GameManager.DenTable.cs, the rules are in Den/Sim/Tower.cs, and the blocks in Den/DenTower.cs.
/// </summary>
public partial class GameManager
{
    readonly bool[] pulls = new bool[Party.Most], grips = new bool[Party.Most]; // in this frame: they hold on, and they've begun to
    bool mousePulls; // the mouse went down on a block, and hasn't come up again

    void TowerKeys(int p, Guest g, Tower tower, float dt)
    {
        int who = Devices(p), eyes = TableEyes, side = party.Guests[eyes >= 0 ? eyes : p].Side;
        bool may = party.Table.May(party, g);
        int x = (Controls.LocalHeld(who, Controls.Right) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Left) ? 1 : 0), y = (Controls.LocalHeld(who, Controls.Up) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Down) ? 1 : 0);
        bool pressed = Controls.LocalPressed(who, Controls.Right) || Controls.LocalPressed(who, Controls.Left) || Controls.LocalPressed(who, Controls.Up) || Controls.LocalPressed(who, Controls.Down);
        pulls[p] |= Controls.LocalHeld(who, Controls.Action);
        grips[p] |= Controls.LocalPressed(who, Controls.Action);
        int cell = tower.Held ? tower.Slot : Tower.Pointed(g.Hover);
        if (may && !pulls[p])
        {
            if (pressed) { pointHold[p] = 0.32f; Aim(g, tower, tower.Beside(side, cell, x, y)); }
            else if ((x != 0 || y != 0) && (pointHold[p] -= dt) <= 0f) { pointHold[p] = 0.13f; Aim(g, tower, tower.Beside(side, cell, x, y)); }
        }
        if (grips[p] && !may) Sfx.PlayLocal(Sound.Bump, 0.35f, 1.3f);
        // Held down, once there's nothing further down to point at.
        upHold[p] = Controls.LocalHeld(who, Controls.Down) && !pulls[p] && (!may || tower.Held || tower.Beside(side, cell, 0, -1) == cell) ? upHold[p] + dt : 0f;
        if (upHold[p] > 0.6f) { upHold[p] = 0f; g.StandUp(); }
    }

    /// <summary>Points at another block, or at another place on top.</summary>
    void Aim(Guest g, Tower tower, int cell)
    {
        if (cell == (tower.Held ? tower.Slot : Tower.Pointed(g.Hover)) || !tower.Held && tower.Pulled > Tower.Commit) return;
        g.Hover = Tower.Point(cell, 0f);
        Sfx.PlayLocal(Sound.Click, 0.3f, 1.4f);
    }

    /// <summary>The mouse goes down on a block and is held to pull it, or clicks to let go of the one over the top.</summary>
    void TowerPointing(Tower tower, Guest g, Vector2 pixel, Vector2 pos)
    {
        bool moved = (pos - mouseWas).sqrMagnitude > 1e-7f, down = false;
        mouseWas = pos;
        foreach (var e in clicks) down |= e.Down;
        int p = party.Number(g);
        if (!Controls.LocalPointerHeld()) mousePulls = false;
        if (!party.Table.May(party, g)) return;
        if (!mousePulls && (moved || down))
        {
            int cell = den.Cell(pixel, party.Table);
            if (cell >= 0) Aim(g, tower, cell);
            if (down && (cell >= 0 || tower.Held || tower.Pulled > Tower.Commit)) mousePulls = grips[p] = true;
        }
        pulls[p] |= mousePulls;
    }

    /// <summary>What comes of all that, for whoever of ours it's the turn of. Their hand is where the tower's own rules say.</summary>
    void TowerHands()
    {
        if (party.Table.Board is Tower tower)
            for (int p = 0; p < Party.Most; p++)
            {
                var g = party.Guests[p];
                if (!Mine(p) || !party.Table.May(party, g)) continue;
                if (grips[p] && !tower.Held && !tower.Loose(Tower.Pointed(g.Hover))) Sfx.PlayLocal(Sound.Bump, 0.35f, 1.3f);
                int move = tower.Handle(g.Side, ref g.Hover, pulls[p], grips[p]);
                if (move < 0 || !party.Table.Play(party, g, move)) continue;
                if (move < Tower.Lay) Sfx.PlayLocal(Sound.Pickup, 0.35f, 1.1f);
                mousePulls = false;
            }
        System.Array.Clear(pulls, 0, pulls.Length);
        System.Array.Clear(grips, 0, grips.Length);
    }

    /// <summary>What's to be heard of it: a creak as a block comes, a knock when one is put down, and then all of them.</summary>
    void TowerHeard(DenTower seen, float loud)
    {
        if (seen.Crashed) Sfx.PlayLocal(Sound.Collapse, 0.55f * loud, 1.5f);
        if (seen.Landed > 0) Sfx.PlayLocal(Sound.Mallet, (party.Table.Board.Over && !party.Table.Pouring ? 0.15f + 0.45f * seen.Loud : 0.4f) * loud, 1.25f + 0.09f * (Time.frameCount % 5));
        if (seen.Turned > 0) Sfx.PlayLocal(Sound.Creak, 0.22f * loud, 1.9f + 0.2f * (Time.frameCount % 3));
        if (seen.Poured) Sfx.PlayLocal(Sound.Bolt, 0.5f * loud, 1.2f);
    }

    string SayTower(Tower tower, int turn, int won)
    {
        bool you = rival != Rival.Friend, yours = you && turn == Me;
        if (tower.Over && party.Table.Clock < tower.Suspense) return "TIMBER!";
        if (won >= 0) return you && won == Me ? "It's down: you win!" : $"It's down: {NameAt(won)} wins!";
        if (tower.Over) return "As high as it gets: nobody lost!";
        if (turn < 0) return "";
        bool shaky = !tower.Held && tower.Danger() > 0.62f;
        if (yours) return tower.Held ? "Now put it on top" : shaky ? "Careful..." : "Your turn: pull one out";
        return shaky ? "Uh-oh..." : $"{NameAt(turn)}'s turn{Dots()}";
    }

    static string TowerSays(Tower tower, int cell)
    {
        if (!tower.Loose(cell)) return "Too high up";
        if (tower.Carries(cell)) return "It all hangs on this one!";
        float grip = tower.Grip(cell);
        return grip < 0.22f ? "Loose" : grip < 0.55f ? "Snug" : grip < 0.85f ? "Tight" : "Stuck fast";
    }

    /// <summary>How tight the block is that our own player points at, and how much more the tower can take.</summary>
    void DrawTower(Tower tower, float w, float h)
    {
        var table = party.Table;
        int turn = tower.Over || table.Pouring || !table.On(party) ? -1 : table.Who[tower.Turn];
        if (turn < 0) return;
        var g = party.Guests[turn];
        if (Mine(turn) && !tower.Held && table.Clock > tower.Pause && den.Find(tower.Reach(g.Side, g.Hover), out var at))
        {
            at /= UI.Scale;
            Note(at.x, at.y + 34f, TowerSays(tower, Tower.Pointed(g.Hover)));
        }
        // Green, yellow, red.
        const float wide = 360f;
        var r = new Rect(w / 2f - wide / 2f, h - 132f, wide, 46f);
        float near = Mathf.Clamp01(tower.Danger());
        Pixel.Box(r);
        var bar = new Rect(r.x + 124f, r.y + 14f, wide - 140f, 18f);
        UI.Pixels(new Rect(r.x + 14f, r.y, 110f, r.height), "WOBBLE", 28, Color.white, TextAnchor.MiddleLeft);
        UI.Fill(bar, Pixel.Night);
        UI.Fill(new Rect(bar.x, bar.y, bar.width * near, bar.height), near < 0.45f ? DenLook.Rgb(0x58C25A) : near < 0.75f ? Pixel.Gold : Pixel.Rose);
    }

    /// <summary>The tower in the corner: from the side, a row for each level, every other one seen from the end.</summary>
    void DrawSmallTower(Tower tower, float left, float all, float y)
    {
        const float wide = 48f, high = 13f, edge = 14f;
        var r = new Rect(left + (all - wide * 3f) / 2f - edge - 24f, y, wide * 3f + edge * 2f + 48f, high * Tower.Most + edge * 2f);
        Pixel.Box(r);
        var table = party.Table;
        int turn = table.On(party) && !tower.Over && !table.Pouring ? table.Who[tower.Turn] : -1, side = turn >= 0 ? party.Guests[turn].Side : 0;
        int hover = turn >= 0 && !tower.Held ? Tower.Pointed(party.Guests[turn].Hover) : -1;
        float lean = (tower.Lean.x + tower.Lean.y) * (side == 0 ? 1f : -1f);
        Rect At(int level, float column) => new Rect(r.center.x + (column - 1.5f) * wide + (tower.Over ? 0f : lean * level * high * 1.5f), r.yMax - edge - high * (level + 1), wide, high);
        if (tower.Fell >= 0 || table.Pouring) { UI.Pixels(new Rect(r.x, r.yMax - 60f, r.width, 40f), table.Pouring ? "Next game" : "Timber!", 28, Pixel.Gold); return; }
        for (int c = 0; c < tower.Levels * 3; c++)
        {
            if (!tower.Has(c)) continue;
            var s = At(c / 3, Tower.Column(side, c) % 3 + (c == hover ? (c / 3 % 2 == 0 ? -0.5f : 0.5f) * tower.Pulled : 0f));
            UI.Fill(Pixel.Grow(s, -1f), c == hover ? Pixel.Gold : c / 3 % 2 == 0 ? DenLook.Rgb(0xD8A56C) : DenLook.Rgb(0xB47C48));
        }
        if (tower.Held) UI.Fill(Pixel.Grow(At(tower.Top + 1, Tower.Column(side, tower.Top * 3 + tower.Slot) % 3 + 0.5f * tower.Swing), -1f), Pixel.Gold);
    }
}
