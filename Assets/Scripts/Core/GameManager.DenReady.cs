using Den.Sim;
using UnityEngine;

/// <summary>
/// The ready check on the TV: a match starts by itself once both of its players have said they're ready. Against the bot that's one press.
///
/// They say it to the match as it is at that moment: the games, how many wins, the Handoff, and who plays. That's what is kept and sent, not
/// just a yes. So if any of it changes, nobody is ready any more, also if the other machine hasn't heard of the change yet.
/// </summary>
public partial class GameManager
{
    /// <summary>What everyone has said they're ready for, or 0. The first player's machine counts: it starts the match.</summary>
    readonly int[] readyFor = new int[Party.Most];
    int readyWas; // who was ready the last time, a bit each

    int Terms => ballot.Terms(FirstTo(ballot.Red), Wildcards(ballot.Red));
    bool Ready(int p) => (p == ballot.Red || p == ballot.Blue) && readyFor[p] == Terms;

    /// <summary>The button on the TV. The same again takes it back.</summary>
    void ReadyUp(int p)
    {
        if (WhyNot() != null || !ballot.Agreed) { Sfx.PlayLocal(Sound.Bump, 0.6f); return; }
        readyFor[p] = Ready(p) ? 0 : Terms;
    }

    /// <summary>Every frame, once it's clear who plays at our TV.</summary>
    void StepReady()
    {
        bool could = InDen && WhyNot() == null && ballot.Agreed;
        int now = 0;
        for (int p = 0; p < Party.Most; p++)
        {
            if (Mine(p) && !(could && party.Guests[p].Linked && Ready(p))) readyFor[p] = 0; // also if it changes back later
            if (could && Ready(p)) now |= 1 << p;
        }
        if (ballot.Two && (now & ~readyWas) != 0) Sfx.PlayLocal(Sound.Pickup, 0.6f);
        readyWas = now;
        if (!could || !Mine(ballot.Red) || !Ready(ballot.Red) || ballot.Two && !Ready(ballot.Blue)) return;
        System.Array.Clear(readyFor, 0, readyFor.Length); // for this match only: offline nobody comes by here until they're back from it
        readyWas = 0;
        Begin();
    }

    /// <summary>What it says next to the button while two players agree on the games.</summary>
    string WhoIsReady()
    {
        bool one = Ready(ballot.Red), two = Ready(ballot.Blue);
        if (one == two) return one ? "Here we go!" : "You both agree!";
        int late = one ? ballot.Blue : ballot.Red;
        return rival == Rival.Online && late == Me ? $"Player {ballot.Other(late) + 1} is ready. You?" : $"Waiting for player {late + 1}";
    }

    /// <summary>START against the bot. With two players it's READY, and shows who is.</summary>
    void TvReady(Rect r, bool works)
    {
        int hit = TvHit(r, Everyone, out int on);
        if (on != 0) tvFrames.Add((r, on));
        for (int p = 0; p < Party.Most; p++) if ((hit >> p & 1) != 0) ReadyUp(p);

        bool done = works && ballot.Two; // everybody at this machine has pressed it
        for (int p = 0; p < Party.Most; p++) done &= !Mine(p) || Ready(p);
        UI.Fill(r, !works ? Pixel.Plum : done ? Pixel.Green : Pixel.Tick(1f) ? Pixel.Gold : Color.Lerp(Pixel.Gold, Color.white, 0.45f));
        Pixel.Edge(r);
        var ink = !works ? Pixel.Mist : done ? Color.white : Pixel.Ink;
        if (!ballot.Two) { UI.Blocks(r, "START", 42, ink); return; }
        UI.Blocks(new Rect(r.x, r.y + 12f, r.width, 56f), done ? "READY!" : "READY?", 38, ink);
        const float side = 40f, gap = 26f;
        for (int k = 0; k < 2; k++)
        {
            int p = k == 0 ? ballot.Red : ballot.Blue;
            var at = new Rect(r.center.x + (k == 0 ? -side - gap / 2f : gap / 2f), r.y + 76f, side, side);
            bool yes = works && Ready(p);
            Pixel.Ring(at, 0f, 4f, yes ? Color.white : Pixel.Ink);
            Pixel.Badge(at, yes ? "" : (p + 1).ToString(), yes ? Pixel.Team[p] : Pixel.Night, 22);
            if (yes) Pixel.Check(at.center, 28f, Color.white);
        }
    }
}
