using System.IO;
using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The arcade cabinet in the living room: walk up to it and play a wave of Vector Sector. The game is Den/Sim/VectorSector.cs, what's
/// on the glass Den/DenArcade.cs. This is how it's played, what you hear of it and what's written over it. You play it through your own
/// eyes; if somebody else at this machine is up and about, the room stays on the screen with the game in its corner.
///
/// Online the machine of whoever plays runs it, and the room's owner passes on what it says: see GameManager.Lobby.cs.
/// </summary>
public partial class GameManager
{
    const string HiKey = "arcadeHi";

    bool arcadeMouse;          // they aim with the mouse
    float mouseRest;           // seconds since it was last moved
    Vector2 arcadeMouseWas;
    VectorSector.Stage arcadeWas;
    int arcadeFired, arcadeKilled, arcadeHurt, arcadePopped, arcadeBest; // what's been heard, and what's been saved
    bool arcadeDumped;
    float arcadeQuiet;         // seconds until the gun may be heard again

    /// <summary>The one of our own guests who plays at the cabinet, or -1.</summary>
    int ArcadePlayer { get { int p = party.Player; return p >= 0 && Mine(p) && !homeward[p] ? p : -1; } }

    /// <summary>Whether that's what the screen should show: nobody else who plays here has to see where they're walking.</summary>
    bool LocalAtArcade
    {
        get
        {
            int player = ArcadePlayer;
            if (player < 0) return false;
            for (int p = 0; p < Party.Most; p++)
            {
                var g = party.Guests[p];
                if (p != player && Mine(p) && (homeward[p] || g.Here && !(g.Down && !InGame(g)))) return false;
            }
            return true;
        }
    }

    /// <summary>In another room, with another cabinet. Its best score is whatever that room's owner says.</summary>
    void NewArcade()
    {
        party.Arcade.Reset(visiting ? VectorSector.FirstHi : PlayerPrefs.GetInt(HiKey, VectorSector.FirstHi));
        arcadeBest = PlayerPrefs.GetInt(HiKey, VectorSector.FirstHi);
        HushArcade();
    }

    void HushArcade()
    {
        var game = party.Arcade;
        arcadeWas = game.Now; arcadeFired = game.Fired; arcadeKilled = game.Killed; arcadeHurt = game.Hurt; arcadePopped = game.Popped;
        arcadeDumped = game.DumpLeft > 0f;
    }

    /// <summary>Goes on online even while the room's owner is in a match, for the others.</summary>
    void StepArcade(float dt)
    {
        var game = party.Arcade;
        int player = party.Player;
        // Two got there at the same moment: the lower number has it.
        for (int p = 0; p < Party.Most; p++) if (p != player && Mine(p) && party.Guests[p].Now == Doing.Arcade) party.Guests[p].Set(Doing.Free);

        Vector2? cross = null;
        if (player >= 0 && !Mine(player))
        {
            if (game.Told) game.Follow(dt);
            else game.Step(dt, default, false); // nothing heard yet
        }
        else if (player >= 0)
        {
            // It waits for whoever can't see it right now.
            bool seen = InDen && over == Over.None && !homeward[player] && phase != Phase.Connecting && (shot == DenRoom.Shot.Arcade || shot == DenRoom.Shot.Room);
            game.Step(seen ? dt : 0f, seen ? ArcadeKeys(player, dt, out cross) : default, true);
        }
        else if (InDen) game.Step(dt, default, false);
        if (den != null) den.Arcade.Cross = cross;

        if (InDen) ArcadeHeard(player, dt); else HushArcade();
        // The best score stays: ours wherever we got it, and on our own cabinet anybody's.
        int best = !visiting ? game.Hi : ArcadePlayer >= 0 && game.Now >= VectorSector.Stage.Cleared ? game.Score : 0;
        if (best > arcadeBest) { arcadeBest = best; PlayerPrefs.SetInt(HiKey, best); }
    }

    /// <summary>What their player does. cross: where the mouse points, in the game's picture.</summary>
    VectorSector.Keys ArcadeKeys(int p, float dt, out Vector2? cross)
    {
        cross = null;
        var input = Controls.LocalBlaster(Devices(p));
        var game = party.Arcade;
        var keys = new VectorSector.Keys { Move = input.Move, Aim = input.Aim, Fire = input.Fire, Dump = input.Dump, Start = input.Start };
        mouseRest += dt;
        if (shot != DenRoom.Shot.Arcade || !input.HasMouse) { arcadeMouse = false; return keys; } // in a corner of the room there's nothing to point at

        var pixel = new Vector2(input.Mouse.x * Screen.height + Screen.width * 0.5f, (input.Mouse.y + 0.5f) * Screen.height);
        bool button = AwayButton.Contains(new Vector2(pixel.x, Screen.height - pixel.y) / UI.Scale);
        if ((input.Mouse - arcadeMouseWas).sqrMagnitude > 1e-5f || input.Hold && !button) { arcadeMouse = true; mouseRest = 0f; arcadeMouseWas = input.Mouse; }
        if (input.Aim != Vector2.zero || input.Fire && mouseRest > 0.8f) arcadeMouse = false; // without a hand on the mouse the gun finds its own way
        if (!button) { keys.Fire |= input.Hold; keys.Start |= input.Click; }
        if (arcadeMouse && den.OnArcade(pixel, out var at))
        {
            cross = at;
            keys.Aim = game.Eye + at - game.At;
            if (keys.Aim.sqrMagnitude < 9f) keys.Aim = VectorSector.Way(game.Aim); // right on top of themselves
        }
        return keys;
    }

    /// <summary>What's to be heard of it: all of it for whoever plays, and a little for the rest of the room. By itself it's quiet.</summary>
    void ArcadeHeard(int player, float dt)
    {
        var game = party.Arcade;
        var was = arcadeWas;
        int fired = game.Fired - arcadeFired, killed = game.Killed - arcadeKilled, hurt = game.Hurt - arcadeHurt, popped = game.Popped - arcadePopped;
        bool dumped = game.DumpLeft > 0f && !arcadeDumped;
        HushArcade();
        arcadeQuiet -= dt;
        if (player < 0) return;
        float loud = ArcadePlayer >= 0 ? 1f : 0.22f;
        if (game.Now != was)
            switch (game.Now)
            {
                case VectorSector.Stage.Coin: Sfx.PlayLocal(Sound.Ding, 0.5f * loud, 1.5f); break;
                case VectorSector.Stage.Ready: Sfx.PlayLocal(Sound.Beep, 0.4f * loud, 1.2f); break;
                case VectorSector.Stage.Wave: Sfx.PlayLocal(Sound.Go, 0.45f * loud, 1.2f); break;
                case VectorSector.Stage.Cleared: Sfx.PlayLocal(Sound.Win, 0.55f * loud, 1.1f); break;
                case VectorSector.Stage.Over: Sfx.PlayLocal(Sound.PlayerDie, 0.5f * loud, 1.1f); break;
            }
        if (!game.Busy) return;
        if (fired > 0 && arcadeQuiet <= 0f) { arcadeQuiet = 0.08f; Sfx.PlayLocal(Sound.Shoot, 0.13f * loud, 1.7f + 0.25f * game.Spin); }
        if (killed > 0) Sfx.PlayLocal(Sound.ZombieDie, 0.22f * loud, 1.7f);
        if (hurt > 0) Sfx.PlayLocal(Sound.Hurt, 0.4f * loud, 1.25f);
        if (popped > 0) Sfx.PlayLocal(Sound.Empty, 0.35f * loud, 0.8f);
        if (dumped) Sfx.PlayLocal(Sound.Power, 0.4f * loud, 1.4f);
    }

    // ------------------------------------------------------------------ on the line

    /// <summary>What's on in it, after everything else a message says about the room. `to` plays it: they know better.</summary>
    void TellArcade(BinaryWriter w, int to)
    {
        int player = party.Player;
        if (player >= 0 && player != to && (Mine(player) || party.Arcade.Told)) party.Arcade.Write(w);
    }

    /// <summary>The same, from `from` on. by: who may have said so, or -1 for anybody but us.</summary>
    void HearArcade(byte[] body, int from, int by)
    {
        int player = party.Player;
        if (body.Length > from && player >= 0 && !Mine(player) && (by < 0 || by == player)) party.Arcade.Read(body, from);
    }

    // ------------------------------------------------------------------ over the picture

    static Rect AwayButton => new Rect(UI.W - 266f, 26f, 230f, 50f);

    void DrawArcade(float w, float h)
    {
        DrawMatches(28f);
        if (over != Over.None) return;
        int player = ArcadePlayer;
        if (player < 0) return;
        if (Pixel.Button(AwayButton, "STEP AWAY")) party.Guests[player].Set(Doing.Free);
        Pixel.Edge(AwayButton);
        Pixel.Say(new Rect(34, h - 60, w - 68, 40), HowToShoot(player), 34, Color.white, TextAnchor.MiddleLeft);
    }

    string HowToShoot(int p)
    {
        int who = Devices(p);
        string away = "to step away";
        if (Controls.WalksOnPad(who)) return $"Sticks move and aim  ·  RT fires, or hold A to aim by itself  ·  LT for the Mag Dump  ·  B {away}";
        if (who == 1) return $"Arrows move  ·  Hold Enter to fire  ·  Right Shift for the Mag Dump  ·  Esc {away}";
        return shot == DenRoom.Shot.Arcade ? $"WASD move  ·  Mouse aims and fires, or hold Space  ·  Right click for the Mag Dump  ·  Esc {away}" : $"WASD move  ·  Hold Space to fire  ·  E for the Mag Dump  ·  Esc {away}";
    }

    /// <summary>The game in a corner, for one who plays while somebody else at this machine is up and about. Through their own eyes they have it in front of them.</summary>
    void DrawSmallArcade(float w)
    {
        if (ArcadePlayer < 0 || den.ViewOf(ArcadePlayer) >= 0) return;
        const float wide = 640f, high = wide * VectorSector.ViewTall / VectorSector.ViewWide, edge = 10f;
        var r = new Rect(w - 34f - wide - edge * 2f, 100f, wide + edge * 2f, high + edge * 2f);
        Pixel.Box(r);
        GUI.DrawTexture(new Rect(r.x + edge, r.y + edge, wide, high), den.Arcade.Picture);
    }
}
