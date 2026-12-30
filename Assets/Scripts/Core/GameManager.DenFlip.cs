using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The table in the garage flips over, and there's another game on its other side: how it's flipped, and the air hockey. The foosball is in GameManager.DenFoosball.cs. What turns it is
/// Den/Sim/Axle.cs, the hockey Den/Sim/TableHockey.cs and HockeyTable.cs, and what you see of both Den/DenGarage.cs. The pool is in GameManager.DenPool.cs.
///
/// Online the room's owner turns the table, if everybody at it wants that. At air hockey everybody moves their own mallet, and the machine of
/// whoever's half it's on moves the puck.
/// </summary>
public partial class GameManager
{
    /// <summary>They count up to this, and start over: see Guest.Flips.</summary>
    const int MostFlips = 1023;
    const float Pushes = 1.9f; // how fast the keys and the stick move a mallet

    bool flipDown;          // the key is down
    float flipWaits = 9f;   // how long ago they wanted to flip it while balls rolled
    float knocked = 9f;     // how long ago the puck was last heard: one that's held against the rail doesn't buzz
    bool malletByMouse;
    Vector2 malletMouse;

    /// <summary>We're at the table and see it, and nothing is in front of it.</summary>
    bool AtTheTable => PoolPlayer >= 0 && shot == DenRoom.Shot.Pool && over == Over.None && phase != Phase.Connecting;

    /// <summary>In another room, with another table.</summary>
    void NewFlips() { party.Axle.Reset(); party.Hockey.Reset(); party.Foosball.Reset(); flipWaits = 9f; malletByMouse = rodByMouse = false; }

    static string GameName(Tabletop game) => game == Tabletop.Hockey ? "Air hockey" : game == Tabletop.Foosball ? "Foosball" : "Pool";

    // ------------------------------------------------------------------ over it goes

    void StepFlip(float dt)
    {
        var me = party.Guests[Me];
        flipWaits += dt; knocked += dt;
        bool down = AtTheTable && !drawing && !UI.Typing && Controls.LocalFlip();
        if (down && !flipDown) AskFlip();
        flipDown = down;
        me.Holds = down;
        party.Axle.Step(party, dt, !visiting, !Online && rival == Rival.Bot ? 1 : -1);
    }

    /// <summary>We want it flipped over.</summary>
    void AskFlip()
    {
        if (!party.Axle.Rests) return;
        if (party.Axle.Top == Tabletop.Pool && party.Pool.Game.Moving) { flipWaits = 0f; Sfx.PlayLocal(Sound.Click, 0.3f, 0.8f); return; }
        var me = party.Guests[Me];
        me.Flips = me.Flips >= MostFlips ? 0 : me.Flips + 1;
    }

    void FlipHeard()
    {
        float near = ByTable;
        foreach (var n in party.Axle.Noises)
            switch (n.What)
            {
                case Axle.Noise.Lift: Sfx.PlayLocal(Sound.Whirr, 0.30f * near, 0.75f); Sfx.PlayLocal(Sound.Creak, 0.22f * near, 1.3f); break;
                case Axle.Noise.Tick: Sfx.PlayLocal(Sound.Click, (0.14f + 0.22f * n.Hard) * near, 0.75f + 0.2f * n.Hard); break;
                case Axle.Noise.Rattle: Sfx.PlayLocal(Sound.Click, (0.05f + 0.16f * n.Hard) * near, 1.7f + 0.4f * n.Hard); break;
                case Axle.Noise.Stop: Sfx.PlayLocal(Sound.Bolt, 0.35f * near, 0.8f); break;
                case Axle.Noise.Clunk: Sfx.PlayLocal(Sound.Mallet, 0.65f * near, 0.55f); Sfx.PlayLocal(Sound.Bump, 0.45f * near, 0.7f); break;
            }
        FoosballHeard(near);
        foreach (var n in party.Hockey.Noises)
        {
            if (n.What != TableHockey.Noise.Goal) { if (knocked < 0.07f) continue; knocked = 0f; }
            float loud = Mathf.Clamp01(n.Hard / 5f);
            switch (n.What)
            {
                case TableHockey.Noise.Hit: Sfx.PlayLocal(Sound.Clack, (0.15f + 0.65f * loud) * near, 1.05f + 0.25f * loud); break;
                case TableHockey.Noise.Wall: Sfx.PlayLocal(Sound.Click, (0.08f + 0.45f * loud) * near, 0.95f + 0.2f * loud); break;
                case TableHockey.Noise.Goal: Sfx.PlayLocal(Sound.Empty, 0.75f * near, 0.8f); Sfx.PlayLocal(Sound.Ding, 0.45f * near, party.Hockey.Game.Winner >= 0 ? 1.5f : 1.1f); break;
            }
        }
    }

    // ------------------------------------------------------------------ air hockey

    void StepHockey(float dt)
    {
        var table = party.Hockey;
        bool both = PoolTable.At(party, 0) >= 0 && PoolTable.At(party, 1) >= 0;
        if (AtTheTable && party.Axle.Plays(Tabletop.Hockey) && PoolTable.At(party, party.Guests[Me].Cue) == Me) MalletKeys(table, party.Guests[Me].Cue, dt);
        var bot = party.Guests[1];
        if (!Online && rival == Rival.Bot && over == Over.None && HockeyTable.On(party) && PoolTable.At(party, bot.Cue) == 1 && (table.Stand(bot, out _) - bot.At).magnitude < 0.7f)
            table.Game.Think(bot.Cue, dt, 0.1 + 0.4 * difficulty);
        table.Step(party, dt, !Online || table.Runner(party) == Me, Online && both, !Online && over != Over.None);
    }

    /// <summary>Our own mallet: it's where the mouse is, or goes the way the keys or the stick push it.</summary>
    void MalletKeys(HockeyTable table, int side, float dt)
    {
        var input = Controls.LocalMallet();
        table.Game.Hands[side].Most = TableHockey.Hand;
        if (input.HasMouse && (input.Mouse - malletMouse).sqrMagnitude > 1e-7f) malletByMouse = true;
        malletMouse = input.Mouse;
        if (input.Move != Vector2.zero)
        {
            malletByMouse = false;
            // From above, up on the screen is up on the table, as at pool. From their own end it's away from them.
            int s = TableHockey.Out(side);
            Vector2 step = (poolFromAbove ? -input.Move : new Vector2(-s * input.Move.y, s * input.Move.x)) * (Pushes * dt);
            table.Game.Aim(side, table.Game.Hands[side].Tx + step.x, table.Game.Hands[side].Ty + step.y);
        }
        else if (malletByMouse && input.HasMouse && den.OnTable(new Vector2(input.Mouse.x * Screen.height + Screen.width * 0.5f, (input.Mouse.y + 0.5f) * Screen.height), out var at)) table.Game.Aim(side, at.x, at.y);
    }

    // ------------------------------------------------------------------ over the picture

    /// <summary>Everything that isn't pool: while it turns, the name of the game that's on its way up. False: it's pool.</summary>
    bool DrawFlip(float w, float h, bool pad)
    {
        if (!party.Axle.Rests)
        {
            string name = GameName(party.Axle.Coming).ToUpperInvariant();
            float wide = UI.MeasurePixels(name, 68) + 90f, y = h - 76f;
            var r = new Rect(w / 2f - wide / 2f, 112f, wide, 96f);
            Pixel.Box(r);
            UI.Pixels(r, name, 68, Pixel.Gold);
            MoveRow(w, ref y, pad ? "X" : "F", "Let go on the one you want");
            return true;
        }
        if (party.Axle.Top == Tabletop.Foosball) { DrawFoosball(w, h, pad); return true; }
        if (party.Axle.Top != Tabletop.Hockey) return false;
        DrawHockey(w, h, pad);
        return true;
    }

    /// <summary>What there's to say about flipping it, if anything.</summary>
    string FlipWords()
    {
        if (flipWaits < 1.6f) return "Wait for the balls";
        int other = PoolTable.At(party, 1 - party.Guests[Me].Cue);
        if (other < 0 || other == Me) return null;
        if (party.Axle.Wants(other)) return $"{PoolName(other)} wants to flip the table: {(Controls.OnPad ? "X" : "F")} to agree";
        return party.Axle.Wants(Me) ? $"Waiting for {PoolName(other)} to agree" : null;
    }

    void DrawHockey(float w, float h, bool pad)
    {
        var table = party.Hockey;
        var game = table.Game;
        for (int side = 0; side < 2; side++)
        {
            int p = PoolTable.At(party, side);
            if (p < 0) continue;
            float top = table.Alone ? 34f : 34f + side * 66f;
            var r = new Rect(34f, top, 300f, 56f);
            Pixel.Box(r, Pixel.Night, !table.Alone && game.Score[side] > game.Score[1 - side] ? Pixel.Gold : Pixel.Mist);
            Pixel.Disc(new Vector2(r.x + 30f, r.center.y), 12f, Pixel.Hue(side == 0 ? 0x2f6fd6u : 0xf0b429u), 3f); // their mallet
            UI.Pixels(new Rect(r.x + 56f, r.y, 160f, r.height), table.Alone ? "Practice" : PoolName(p), 34, table.Alone ? Color.white : Pixel.TeamInk[p], TextAnchor.MiddleLeft);
            UI.Pixels(new Rect(r.xMax - 76f, r.y, 60f, r.height), game.Score[side].ToString(), 45, Color.white, TextAnchor.MiddleRight);
        }
        string flip = FlipWords();
        TableWords(w, flip ?? HockeyWords(table), flip != null || game.Winner >= 0 ? Pixel.Gold : Color.white);
        float y = h - 76f;
        TableMoves(w, ref y, pad);
        MoveRow(w, ref y, pad ? "RS" : "V", poolFromAbove ? "From your end" : "From above");
        MoveRow(w, ref y, pad ? "LS" : "MOUSE", "Move your mallet");
    }

    string HockeyWords(HockeyTable table)
    {
        var game = table.Game;
        if (table.Idle) return null;
        bool mine = PoolTable.At(party, game.By) == Me;
        string who = PoolName(PoolTable.At(party, game.By));
        if (game.Winner >= 0) return mine ? "You won" : $"{who} won";
        if (game.Score[0] + game.Score[1] == 0) return !table.Alone && table.Since < 2.6f ? $"First to {TableHockey.To}" : null;
        return table.Since < 1.3f ? mine ? "Goal!" : $"Goal for {who}" : null;
    }
}
