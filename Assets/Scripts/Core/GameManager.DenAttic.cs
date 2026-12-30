using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The attic over the garage: the cord of its hatch, the stairs, and the trophies up there for matches won online (Den/Sim/Trophies.cs). A new one waits under its sheet until its owner
/// comes up to see it. They can carry them from place to place; whoever visits only looks.
/// </summary>
public partial class GameManager
{
    Trophies theirTrophies; // of the room we're visiting
    int lugged = -1;       // the place whose trophy we've picked up, or -1
    float unveils;          // seconds until the next sheet comes off
    float hatchWas;

    /// <summary>What stands in this attic, or null while we haven't heard yet.</summary>
    Trophies TrophiesIn => visiting ? theirTrophies : profile.Trophies;

    /// <summary>How loud something at the hatch is from where we are.</summary>
    float ByHatch { get { var at = party.Guests[Me].At; return Floor.InGarage(at) || Floor.InAttic(at) ? 1f : Floor.InKitchen(at) ? 0.4f : 0.12f; } }

    /// <summary>One frame, before the room is drawn.</summary>
    void ShowAttic(float dt)
    {
        var me = party.Guests[Me];
        var mine = profile.Trophies;
        mine.Won = profile.Record.Online;
        bool up = me.Here && Floor.InAttic(me.At) && !homeward[Me];
        if (lugged >= 0 && (visiting || !up || me.Now != Doing.Free || !mine.Shows(mine.Place[lugged]))) lugged = -1; // it goes back by itself
        if (visiting || !up || me.Now != Doing.Free && me.Now != Doing.Walking || mine.Waiting < 0) unveils = 0.6f;
        else if ((unveils -= dt) <= 0f)
        {
            mine.Unveil(mine.Waiting);
            profile.SaveTrophies();
            unveils = 1.3f;
        }
        den.Attic.Hold(TrophiesIn, !visiting, party.Guests[0].Here ? worn[0] : visiting ? Locker.First(0) : profile.Outfit);
        den.Attic.Carried = lugged;

        var hatch = party.Ladder;
        if (hatchWas <= 0f && hatch.Down > 0f) { Sfx.PlayLocal(Sound.Bolt, 0.4f * ByHatch, 0.8f); Sfx.PlayLocal(Sound.Creak, 0.5f * ByHatch, 1.3f); }
        if (hatchWas < 1f && hatch.Down >= 1f) Sfx.PlayLocal(Sound.Land, 0.7f * ByHatch, 0.7f); // the stairs stand on the floor
        if (hatchWas >= 1f && hatch.Down < 1f) Sfx.PlayLocal(Sound.Creak, 0.4f * ByHatch, 1.5f);
        if (hatchWas > 0f && hatch.Down <= 0f) Sfx.PlayLocal(Sound.Mallet, 0.45f * ByHatch, 0.75f);
        hatchWas = hatch.Down;
    }

    /// <summary>And after it: a sheet has come off.</summary>
    void HeardAttic()
    {
        int fresh = den.Attic.Fresh;
        if (fresh < 0 || !Floor.InAttic(party.Guests[Me].At)) return;
        Sfx.PlayLocal(Sound.Shove, 0.45f, 1.7f);
        Sfx.PlayLocal(Sound.Win, 0.5f, 1.1f);
        Toast(Trophies.Names[fresh], WinsOnline(Trophies.Wins[fresh]), Pixel.Gold);
    }

    static string WinsOnline(int n) => n == 1 ? "1 win online" : $"{n} wins online";

    /// <summary>Action at one of the places does something: they pick up what's there, or put down what they've got.</summary>
    bool Moves(int place) => !visiting && (lugged >= 0 || profile.Trophies.Shows(profile.Trophies.Place[place]));

    void AtTrophy(int place)
    {
        if (place < 0 || !Moves(place)) return;
        if (lugged < 0) { lugged = place; Sfx.PlayLocal(Sound.Pickup, 0.4f, 1f); return; }
        if (profile.Trophies.Move(lugged, place)) profile.SaveTrophies();
        lugged = -1;
        Sfx.PlayLocal(Sound.Land, 0.4f, 1.3f);
    }

    /// <summary>What's written at one of the places.</summary>
    string TrophySays(int place)
    {
        var all = TrophiesIn;
        if (all == null || place < 0) return "";
        if (lugged >= 0) return place == lugged ? "Put it back" : "Put it here";
        int n = all.Place[place];
        if (all.Shows(n)) return $"{(visiting ? "" : "Move ")}{Trophies.Names[n]}: {WinsOnline(Trophies.Wins[n])}";
        return visiting ? "Not won yet" : all.Has(n) ? "Something new!" : $"{WinsOnline(Trophies.Wins[n])}: {all.Left(n)} to go";
    }

    /// <summary>In the line at the bottom.</summary>
    string TrophyNews()
    {
        if (visiting) return "These are for matches won online";
        if (lugged >= 0) return "Put it wherever you like";
        int next = profile.Trophies.Next;
        return next < 0 ? "That's every trophy there is" : $"The next trophy: {profile.Trophies.Left(next)} more {(profile.Trophies.Left(next) == 1 ? "win" : "wins")} online";
    }
}
