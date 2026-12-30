using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The foosball on the table in the garage: how it's played, what you hear of it and what's written over it. The game is Den/Sim/TableFoosball.cs, who's at
/// it and what goes over the line Den/Sim/FoosballTable.cs, and what you see of it Den/DenGarage.cs.
///
/// Online everybody's machine decides what their own men do to the ball.
/// </summary>
public partial class GameManager
{
    const float RodPushes = 3.2f; // how fast the keys and the stick slide the rods, from one end to the other and back in a second and a quarter

    bool rodByMouse;       // they last moved the mouse, not the keys
    bool rodPulls;         // they hold it back, and began that on the table rather than on a button
    bool rodWas;           // the button was down
    float rodAt;           // how far the keys have slid them, -1 to 1
    Vector2 rodMouse;
    float rapped = 9f;     // how long ago the ball was last heard

    void StepFoosball(float dt)
    {
        var table = party.Foosball;
        var me = party.Guests[Me];
        rapped += dt;
        bool mine = AtTheTable && FoosballTable.On(party) && PoolTable.At(party, me.Cue) == Me;
        if (mine) RodKeys(table, me.Cue, dt);
        else
        {
            if (rodPulls && PoolTable.At(party, me.Cue) == Me) table.Game.Hold(me.Cue, false, false);
            rodPulls = false; rodWas = true;
        }
        var bot = party.Guests[1];
        if (!Online && rival == Rival.Bot && over == Over.None && FoosballTable.On(party) && PoolTable.At(party, bot.Cue) == 1 && (table.Stand(bot, out _) - bot.At).magnitude < 0.8f)
            table.Game.Think(bot.Cue, dt, 0.05 + 0.3 * difficulty);
        table.Step(party, dt, Online ? Me : -1, !Online && over != Over.None);
    }

    /// <summary>Our own rods: a man goes to where the mouse is, or the keys and the stick slide them all.</summary>
    void RodKeys(FoosballTable table, int side, float dt)
    {
        var input = Controls.LocalRods();
        var game = table.Game;
        var pixel = new Vector2(input.Mouse.x * Screen.height + Screen.width * 0.5f, (input.Mouse.y + 0.5f) * Screen.height);
        var top = new Vector2(pixel.x, Screen.height - pixel.y) / UI.Scale;
        if (input.HasMouse && (input.Mouse - rodMouse).sqrMagnitude > 1e-7f) rodByMouse = true;
        rodMouse = input.Mouse;
        // Up on the screen is away from them, from above as well.
        float push = Mathf.Abs(input.Move.y) > 0.12f ? input.Move.y : 0f;
        if (push != 0f)
        {
            ref var hand = ref game.Teams[side].Rods[game.Teams[side].Hand];
            if (rodByMouse) rodAt = (float)(hand.Goal / TableFoosball.Slides[game.Teams[side].Hand]);
            rodByMouse = false;
            rodAt = Mathf.Clamp(rodAt - TableFoosball.Out(side) * push * RodPushes * dt, -1f, 1f);
        }
        if (!rodByMouse) game.Slide(side, rodAt);
        else if (input.HasMouse && den.OnTable(pixel, out var at, TableFoosball.Low + (float)TableFoosball.Ball)) game.Aim(side, at.y);

        // A click on one of the buttons is not a kick.
        bool button = input.HasMouse && (AwayButton.Contains(top) || PoolViewButton.Contains(top) || PoolBotButton.Contains(top) || FlipButton.Contains(top));
        bool down = input.Pull || input.Click;
        if (down && !rodWas) rodPulls = input.Pull || !button;
        if (!down) rodPulls = false;
        rodWas = down;
        game.Hold(side, rodPulls, input.Pin);
    }

    void FoosballHeard(float near)
    {
        foreach (var n in party.Foosball.Noises)
        {
            if (n.What != TableFoosball.Noise.Goal) { if (rapped < 0.05f) continue; rapped = 0f; }
            float loud = Mathf.Clamp01(n.Hard / 4.5f);
            switch (n.What)
            {
                case TableFoosball.Noise.Kick: Sfx.PlayLocal(Sound.Clack, (0.20f + 0.65f * loud) * near, 0.85f + 0.25f * loud); break;
                case TableFoosball.Noise.Block: Sfx.PlayLocal(Sound.Click, (0.10f + 0.60f * loud) * near, 1.25f + 0.25f * loud); break;
                case TableFoosball.Noise.Wall: Sfx.PlayLocal(Sound.Mallet, (0.06f + 0.40f * loud) * near, 1.5f + 0.3f * loud); break;
                case TableFoosball.Noise.Trap: Sfx.PlayLocal(Sound.Click, 0.22f * near, 0.8f); break;
                case TableFoosball.Noise.Goal: Sfx.PlayLocal(Sound.Empty, 0.8f * near, 0.7f); Sfx.PlayLocal(Sound.Ding, 0.45f * near, party.Foosball.Game.Winner >= 0 ? 1.5f : 1.1f); break;
            }
        }
    }

    // ------------------------------------------------------------------ over the picture

    /// <summary>Their men's shirts: the same as in Art/Den/pooltable.py.</summary>
    static readonly uint[] Shirts = { 0x2f6fd6, 0xd03a30 };

    void DrawFoosball(float w, float h, bool pad)
    {
        var table = party.Foosball;
        var game = table.Game;
        for (int side = 0; side < 2; side++)
        {
            int p = PoolTable.At(party, side);
            if (p < 0) continue;
            float top = table.Alone ? 34f : 34f + side * 66f;
            var r = new Rect(34f, top, 300f, 56f);
            Pixel.Box(r, Pixel.Night, !table.Alone && game.Score[side] > game.Score[1 - side] ? Pixel.Gold : Pixel.Mist);
            Pixel.Disc(new Vector2(r.x + 30f, r.center.y), 12f, Pixel.Hue(Shirts[side]), 3f);
            UI.Pixels(new Rect(r.x + 56f, r.y, 160f, r.height), table.Alone ? "Practice" : PoolName(p), 34, Color.white, TextAnchor.MiddleLeft);
            UI.Pixels(new Rect(r.xMax - 76f, r.y, 60f, r.height), game.Score[side].ToString(), 45, Color.white, TextAnchor.MiddleRight);
        }
        int mine = party.Guests[Me].Cue;
        var team = game.Teams[mine];
        if (team.Pull && table.Since > 0f && !table.Idle)
        {
            var r = new Rect(34f, h - 122f, 300f, 88f);
            Pixel.Box(r);
            UI.Pixels(new Rect(r.x + 16f, r.y + 8f, 160f, 36f), "KICK", 28, Pixel.Mist, TextAnchor.MiddleLeft);
            Pixel.Bar(new Rect(r.x + 16f, r.y + 48f, r.width - 32f, 24f), (float)team.Charge, team.Charge > 0.8 ? Pixel.Rose : Pixel.Gold);
        }
        string flip = FlipWords();
        TableWords(w, flip ?? FoosballWords(table), flip != null || game.Winner >= 0 ? Pixel.Gold : Color.white);
        float y = h - 76f;
        TableMoves(w, ref y, pad);
        MoveRow(w, ref y, pad ? "RS" : "V", poolFromAbove ? "From your side" : "From above");
        MoveRow(w, ref y, pad ? "LT" : "RIGHT CLICK", "Hold: keep the ball under a foot");
        MoveRow(w, ref y, pad ? "HOLD A" : "HOLD CLICK", "Draw back, let go to kick");
        MoveRow(w, ref y, pad ? "LS" : "MOUSE", "Slide your men");
    }

    string FoosballWords(FoosballTable table)
    {
        var game = table.Game;
        if (table.Idle) return null;
        int scorer = PoolTable.At(party, game.By);
        if (game.Winner >= 0) { int won = PoolTable.At(party, game.Winner); return won == Me ? "You won" : $"{PoolName(won)} won"; }
        if (game.Score[0] + game.Score[1] == 0) return table.Since >= 3.2f ? null : table.Alone ? "Your goal is on the left" : $"First to {TableFoosball.To}. Your goal is on the left";
        return game.Gone && game.Counted && table.Since < 1.3f ? scorer == Me ? "Goal!" : scorer < 0 ? "Own goal" : $"Goal for {PoolName(scorer)}" : null;
    }
}
