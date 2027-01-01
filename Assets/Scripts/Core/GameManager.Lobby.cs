using System.Collections.Generic;
using System.IO;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The living room online: up to four people, each at a machine of their own. Every machine steps its own guest and tells the
/// owner's about them; the owner's tells everybody about everybody, and hands out the controllers. That goes on during matches,
/// so whoever is in the room sees the others play, and can sit down with them to watch.
///
/// A match belongs to the machine of its first player (see NetSession). There's no invitation: that machine says that it runs a
/// match, against whom and at which TV, and everybody else works out from that where they should be. See Party.Calls.
/// </summary>
public partial class GameManager
{
    const float TellInterval = 1f / 30f;
    /// <summary>A match stands still when nothing has been heard from the other player for this many seconds. The line gets longer than that to recover: see Link.</summary>
    const float SilentAfter = 2.5f;

    readonly Vector2[] farAt = new Vector2[Party.Most];  // where the others were last heard of
    readonly float[] farTurn = new float[Party.Most], farSteps = new float[Party.Most];
    readonly bool[] farWaits = new bool[Party.Most]; // at the foot of the stairs to the attic, or at the top, until they can go
    readonly Vector2[] farAim = new Vector2[Party.Most]; // which way they point the instant camera
    readonly float[] farLow = new float[Party.Most], farShown = new float[Party.Most]; // how far they crouch, and how much there is to see of their emote
    readonly bool[] wasHere = new bool[Party.Most];
    /// <summary>What everyone has set their matches to: the first player's counts.</summary>
    readonly int[] firstTo = new int[Party.Most];
    readonly bool[] wildcardsOf = new bool[Party.Most];
    readonly List<float> told = new List<float>();
    float tellTimer;
    int matchNumber;         // of the last match this machine has run
    int left = -1, leftMatch; // the one we've walked out of
    int entered;             // the one we're in, if somebody else runs it
    bool rivalIn;            // our match: the other player has joined it
    bool stranded;           // the match stands still because the other player's line has gone. Spectators hear it from the host

    static bool Online => NetSession.Line != NetSession.Role.Offline;
    /// <summary>It's our room, and the line is open.</summary>
    static bool Hosting => NetSession.Line == NetSession.Role.Host;
    /// <summary>The line to them is open, but nothing comes through. If it's not our room, theirs goes through its owner's machine, and so does ours.</summary>
    static bool Silent(int p) => NetSession.Instance != null && NetSession.Instance.Quiet(Hosting ? p : 0) > SilentAfter;
    static bool OnTheLine(int p) => NetSession.Instance != null && NetSession.Instance.Open(p);

    // ------------------------------------------------------------------ hearing and telling

    /// <summary>Takes in what the others say. False if that was the end of it.</summary>
    bool HearRoom()
    {
        var net = NetSession.Instance;
        if (Hosting)
        {
            for (int p = 1; p < Party.Most; p++)
            {
                if (net.HearRoom(p, out var body, out _) && body.Length >= PersonSize * 4 && body.Length <= PersonSize * 4 + PoolSize + VectorSector.Most && Unpack(new BinaryReader(new MemoryStream(body))) is float[] d)
                {
                    Hear(p, d);
                    HearArcade(body, HearPool(body, PersonSize * 4, p), p);
                }
                if (!net.Open(p) && party.Guests[p].Here && !homeward[p]) SeeOff(p);
            }
            return true;
        }
        if (net.HearRoom(0, out var all, out int me)) HearEverybody(all, me);
        if (net.ConnectFailed) { ReturnToMenu(net.Status); return false; }
        if (net.Lost) { ReturnToMenu(visiting ? "Your friend has hung up." : "Nobody answered."); return false; }
        return true;
    }

    /// <summary>Their line has gone: from here on we walk them out.</summary>
    void SeeOff(int p)
    {
        homeward[p] = true;
        var g = party.Guests[p];
        g.Match = 0; g.Against = g.View = -1;
    }

    /// <summary>Somebody has left the room. What they've changed in it stays that way.</summary>
    void Gone(int p)
    {
        foreach (var d in dimmers) d.Leave(p);
        party.Yard.Leave(p); party.Cellar.Leave(p);
        party.Ladder.Leave(p);
        tapes[0] += tapes[p];
        tapes[p] = 0;
        readyFor[p] = 0;
        racing[p] = -1;
    }

    static float[] Unpack(BinaryReader r)
    {
        var d = new float[PersonSize];
        for (int i = 0; i < d.Length; i++)
        {
            d[i] = r.ReadSingle();
            if (float.IsNaN(d[i]) || float.IsInfinity(d[i])) return null;
        }
        return d;
    }

    /// <summary>A visitor's word to the owner: about themselves, the games on the table in the garage, and the arcade if they're at it.</summary>
    byte[] Myself()
    {
        var ms = new MemoryStream(4 * PersonSize + PoolSize + VectorSector.Most);
        var w = new BinaryWriter(ms);
        foreach (float v in Person(Me)) w.Write(v);
        TellPool(w);
        if (party.Player == Me) party.Arcade.Write(w);
        w.Flush();
        return ms.ToArray();
    }

    /// <summary>The owner's word to a visitor: who's on the way out, who has which controller, the game on the table, the arcade's best score, what everybody but them is up to, the bedroom, how far round the table in the garage is, the games on it, and what's on in the arcade.</summary>
    byte[] Everybody(int but)
    {
        var ms = new MemoryStream(4 * PersonSize * Party.Most + GameTable.Size + NestSize + Axle.Size + PoolSize + VectorSector.Most);
        var w = new BinaryWriter(ms);
        int going = 0;
        for (int p = 0; p < Party.Most; p++) if (homeward[p]) going |= 1 << p;
        w.Write((byte)going);
        foreach (int who in party.Ports) w.Write((sbyte)who);
        party.Table.Write(w);
        w.Write(party.Arcade.Hi);
        for (int p = 0; p < Party.Most; p++) if (p != but) foreach (float v in Person(p)) w.Write(v);
        TellNest(w);
        party.Axle.Write(w);
        TellPool(w);
        TellArcade(w, but);
        w.Flush();
        return ms.ToArray();
    }

    void HearEverybody(byte[] body, int me)
    {
        int least = 1 + party.Ports.Length + GameTable.Size + 4 + (Party.Most - 1) * PersonSize * 4 + NestSize + Axle.Size;
        if (me < 1 || me >= Party.Most || body.Length < least || body.Length > least + PoolSize + VectorSector.Most) return;
        if (!visiting) Visit(me);
        var r = new BinaryReader(new MemoryStream(body));
        int going = r.ReadByte();
        for (int i = 0; i < party.Ports.Length; i++) party.Ports[i] = Mathf.Clamp(r.ReadSByte(), -1, Party.Most - 1);
        party.Table.Read(r);
        int hi = r.ReadInt32();
        if (party.Player != me) party.Arcade.Hi = Mathf.Clamp(hi, 0, 999999);
        for (int p = 0; p < Party.Most; p++)
        {
            if (p == me) continue;
            homeward[p] = (going >> p & 1) != 0;
            var d = Unpack(r);
            if (d != null) Hear(p, d);
        }
        HearNest(r);
        party.Axle.Read(r);
        HearArcade(body, HearPool(body, least, -1), -1);
    }

    public const int PersonSize = 63 + GameSet.Floats + Outfit.Floats + RaceSize;

    /// <summary>Everything about a guest that the other machines have to know.</summary>
    float[] Person(int p)
    {
        var g = party.Guests[p];
        told.Clear();
        told.Add((float)g.Now); told.Add(g.Clock); told.Add(g.At.x); told.Add(g.At.y); told.Add(g.Turn); told.Add(g.Pace); told.Add(g.Steps);
        told.Add(g.Seat); told.Add((float)g.Goal); told.Add(g.Mood); told.Add(g.Spin); told.Add(g.Sold ? 1f : 0f);
        foreach (var lamp in dimmers) { lamp.Tell(p, out float touch, out float level); told.Add(touch); told.Add(level); }
        party.Yard.Tell(p, out float slid, out float open); told.Add(slid); told.Add(open);
        party.Cellar.Tell(p, out slid, out open); told.Add(slid); told.Add(open);
        party.Ladder.Tell(p, out float pulled, out float down); told.Add(pulled); told.Add(down);
        told.Add(tapes[p]);
        told.Add(FirstTo(p)); told.Add(Wildcards(p) ? 1f : 0f); told.Add(readyFor[p]);
        ballot.Picks[p].Write(told);
        told.Add(g.Match); told.Add(g.Against); told.Add(g.View); told.Add(g.Red); told.Add(g.Blue); told.Add(g.Game);
        told.Add(g.Hover); told.Add(g.Put); told.Add(g.Pick);
        told.Add((float)g.Snack); told.Add((float)g.Fed);
        told.Add(g.Parcels * 4 + (g.Worm ? 2 : 0) + (g.Letter ? 1 : 0));
        told.Add(g.Spread * (Catalogue.PerSpread + 1) + g.Finger);
        told.Add((float)g.Lens); told.Add(g.Yaw); told.Add(g.Pitch); told.Add(g.Shots);
        told.Add(g.Low); told.Add((float)g.Emote); told.Add(g.Act); told.Add(g.Shown); told.Add(g.Cue); told.Add(g.Flips * 2 + (g.Holds ? 1 : 0));
        (Mine(p) ? Wears(p) : worn[p]).Write(told);
        TellRace(p, told);
        return told.ToArray();
    }

    void Hear(int p, float[] d)
    {
        var g = party.Guests[p];
        if (Hosting && homeward[p]) { homeward[p] = false; g.Vanish(); Gone(p); } // the next one, before the last was out of the door
        bool here = g.Here;
        int at = 0;
        float Next() => d[at++];
        int Whole(int least, int most) => (int)Mathf.Clamp(Next(), least, most);

        var now = (Doing)Whole(0, (int)Doing.Leaving);
        float clock = Next();
        farWaits[p] = clock <= 0f;
        if (now != g.Now || Mathf.Abs(clock - g.Clock) > 0.25f) { g.Set(now); g.Clock = clock; }
        farAt[p] = new Vector2(Mathf.Clamp(Next(), Floor.GarageLeft + Floor.AtticOff, Floor.YardRight), Mathf.Clamp(Next(), Floor.StairsNear - Floor.Under, Floor.YardFar + Treehouse.Over)); farTurn[p] = Next(); g.Pace = Mathf.Clamp(Next(), 0f, 5f); farSteps[p] = Next();
        g.Seat = Whole(-1, Floor.Seats.Length - 1);
        if (g.Seat < 0 && (g.Down || g.Now == Doing.Rising)) g.Seat = 0;
        g.Goal = (Use)Whole(0, (int)Use.Cellar); g.Mood = Next(); g.Spin = Next(); g.Sold = Next() != 0f;
        if (!here) { g.At = farAt[p]; g.Turn = farTurn[p]; g.Steps = farSteps[p]; }
        foreach (var lamp in dimmers) lamp.Hear(p, Next(), Next());
        party.Yard.Hear(p, Next(), Next());
        party.Cellar.Hear(p, Next(), Next());
        party.Ladder.Hear(p, Next(), Next());
        tapes[p] = Whole(0, 1 << 20);
        firstTo[p] = Whole(MinWinScore, MaxWinScore); wildcardsOf[p] = Next() != 0f; readyFor[p] = Whole(0, Ballot.MostTerms);
        ballot.Set(p, GameSet.Read(d, ref at));
        g.Match = Whole(0, 255); g.Against = Whole(-1, Party.Most - 1); g.View = Whole(-1, Party.Most - 1);
        g.Red = Whole(0, 99); g.Blue = Whole(0, 99); g.Game = Whole(-1, ScenarioTypes.Length - 1);
        g.Hover = Whole(0, GameTable.Far); g.Put = Whole(0, GameTable.Tokens); g.Pick = Whole(0, GameTable.Picks); // what they mean is up to the game: see GameTable
        g.Snack = (Food)Whole(0, Kitchen.Menu.Length); g.Fed = (Food)Whole(0, Kitchen.Menu.Length);
        int mail = Whole(0, 4 * Catalogue.Count + 3);
        g.Letter = (mail & 1) != 0; g.Worm = (mail & 2) != 0; g.Parcels = mail >> 2;
        int open = Whole(0, Catalogue.Spreads.Length * (Catalogue.PerSpread + 1) - 1);
        g.Point(open / (Catalogue.PerSpread + 1), open % (Catalogue.PerSpread + 1));
        if (!here) g.Turned = 99f; // that was before we saw them
        g.Lens = (Lens)Whole(0, (int)Lens.Selfie);
        if (g.Now != Doing.Free) g.Lens = Lens.None;
        farAim[p] = new Vector2(Next(), Mathf.Clamp(Next(), -Snap.Steepest, Snap.Steepest));
        int shots = Whole(0, 999);
        farLow[p] = Mathf.Clamp01(Next());
        var emote = (Emote)Whole(0, Emotes.Count);
        float act = Mathf.Max(0f, Next());
        farShown[p] = Mathf.Clamp01(Next());
        g.Cue = Whole(0, 1);
        int flips = Whole(0, MostFlips * 2 + 1);
        g.Flips = flips >> 1; g.Holds = (flips & 1) != 0;
        if (emote != Emote.None && (emote != g.Emote || Mathf.Abs(act - g.Act) > 0.25f)) { g.Emote = emote; g.Act = act; } // the last one stays until it has faded: see Follow
        if (!here || shots != g.Shots) { g.At = farAt[p]; g.Turn = farTurn[p]; g.Yaw = farAim[p].x; g.Pitch = farAim[p].y; g.Low = farLow[p]; g.Shown = farShown[p]; } // it's their picture that counts, not one from a moment ago
        g.Shots = shots;
        if (!here) shotsSeen[p] = shots;
        worn[p] = Outfit.Read(d, ref at);
        HearRace(p, d, ref at);
    }

    /// <summary>A guest from another machine: on its way to where it was last heard of.</summary>
    void Follow(int p, float dt)
    {
        var g = party.Guests[p];
        if (!g.Here) return;
        if ((g.Climbs || g.Now == Doing.Wormhole) && farWaits[p]) g.Clock = 0f; else g.Clock += dt; // they're at the stairs, but those aren't down yet, or not at the mail slot yet
        g.Mood = Mathf.MoveTowards(g.Mood, 0f, dt);
        float k = 1f - Mathf.Exp(-dt * 16f);
        g.At = Vector2.Lerp(g.At, farAt[p], (farAt[p] - g.At).sqrMagnitude > 1f ? 1f : k);
        g.Turn = Mathf.LerpAngle(g.Turn, farTurn[p], k);
        g.Yaw = Mathf.LerpAngle(g.Yaw, farAim[p].x, k); g.Pitch = Mathf.Lerp(g.Pitch, farAim[p].y, k);
        g.Since += dt;
        g.Low = Mathf.MoveTowards(g.Low, farLow[p], dt / Guest.DuckTime);
        g.Act += dt;
        g.Shown = Mathf.MoveTowards(g.Shown, farShown[p], dt / Emotes.Fade);
        if (g.Shown <= 0f && farShown[p] <= 0f) g.Emote = Emote.None;
        g.Leaf(dt);
        g.Steps = Mathf.Lerp(g.Steps, farSteps[p], Mathf.Abs(farSteps[p] - g.Steps) > 1f ? 1f : k);
    }

    void TellRoom(float dt)
    {
        tellTimer -= dt;
        if (tellTimer > 0f) return;
        tellTimer = TellInterval;
        var net = NetSession.Instance;
        if (visiting) net.SendRoom(0, Myself());
        else if (Hosting)
            for (int p = 1; p < Party.Most; p++) if (net.Open(p)) net.SendRoom(p, Everybody(p));
    }

    // ------------------------------------------------------------------ who's in which match

    /// <summary>Every frame online, wherever we are: into a match, out of it, or on with it.</summary>
    void Attend()
    {
        var net = NetSession.Instance;
        var me = party.Guests[Me];
        if (left >= 0 && party.Guests[left].Match != leftMatch) left = -1;

        if (InDen)
        {
            int host = party.Calls(Me, left, leftMatch, out bool plays);
            if (host >= 0) Enter(host, plays);
        }
        else if (me.View == Me)
        {
            var rival = party.Guests[me.Against];
            bool there = rival.Here && !homeward[me.Against];
            if (!there) rivalIn = false;
            else if (rival.View == Me) rivalIn = true;
            else if (rivalIn)
            {
                Toast($"Player {me.Against + 1} has left the match", "Back in the living room", Tint(me.Against));
                BackToRoom();
                return;
            }
            net.PeerConnected = there && rivalIn && !Silent(me.Against);
            net.Watched = false;
            for (int p = 0; p < Party.Most; p++) net.Watched |= p != Me && p != me.Against && party.Guests[p].Here && party.Guests[p].View == Me;
            me.Red = Scores[0]; me.Blue = Scores[1];
            me.Game = current != null ? System.Array.IndexOf(ScenarioTypes, current.GetType()) : -1;
        }
        else if (me.View < 0 || !party.Guests[me.View].Here || homeward[me.View] || party.Guests[me.View].Match != entered) BackToRoom();

        if (!Hosting) return;
        // Whose messages go to whom, and who's waited for.
        int missing = 0;
        for (int p = 0; p < Party.Most; p++)
        {
            var g = party.Guests[p];
            net.Views[p] = g.Here ? g.View : -1;
            if (g.Here && g.Match != 0 && g.Against > 0 && !net.Open(g.Against)) missing = g.Against;
        }
        net.Missing = missing;
    }

    /// <summary>The other player's line has gone, rather than that they aren't quite in yet.</summary>
    bool Stranded { get { int rival = party.Guests[Me].Against; return rival >= 0 && (!party.Guests[rival].Here || homeward[rival] || Silent(rival)); } }

    /// <summary>Both are ready: this machine runs a match against someone who sits at another one.</summary>
    void RunMatch(int against)
    {
        var me = party.Guests[Me];
        matchNumber = matchNumber % 255 + 1;
        me.Match = matchNumber; me.Against = against; me.View = Me;
        me.Red = me.Blue = 0; me.Game = -1;
        rivalIn = false;
        NetSession.Instance.Run(against, (byte)matchNumber);
        Make.Seats[0] = Me; Make.Seats[1] = against;
    }

    /// <summary>Into a match that somebody else runs, to play in it or to watch.</summary>
    void Enter(int host, bool plays)
    {
        Guest me = party.Guests[Me], first = party.Guests[host];
        if (me.Now == Doing.Dressing) CloseWardrobe(Me);
        if (me.Now == Doing.Arcade || me.Now == Doing.Pool || me.Now >= Doing.Reading && me.Now <= Doing.Unboxing) me.Set(Doing.Free);
        if (plays && me.Tv != first.Tv)
        {
            int seat = party.Pick(me, Mathf.Max(0, first.Tv)); // they've come back for it, and have hardly got through the door
            if (seat >= 0) me.Resume(seat);
        }
        if (plays) Spend(Me); // the other machine has seen what we had
        me.View = host;
        entered = first.Match;
        Show(Over.None);
        NetSession.Instance.Follow(host, (byte)entered, !plays);
        Make.Seats[0] = host; Make.Seats[1] = first.Against;
        OpenFaceOff(); // until the first snapshot says more: it begins in the dark
        Scores[0] = Scores[1] = 0;
    }

    /// <summary>The match is over, for us at least: we're still sitting there.</summary>
    void BackToRoom()
    {
        EndMatch();
        var me = party.Guests[Me];
        me.Match = 0; me.Against = me.View = -1;
        if (Online) NetSession.Instance.Rest();
        phase = Online ? Phase.Lobby : Phase.Menu;
    }

    // ------------------------------------------------------------------ watching

    void WatchKeys()
    {
        if (Controls.PausePressed()) LeaveMatch();
        else if (Controls.LocalPressed(Controls.Action)) SwapEyes();
    }

    /// <summary>See it as the other player does. Our copy of the game is made anew for that.</summary>
    void SwapEyes()
    {
        NetSession.Instance.SwapEyes();
        hudTypeName = "";
        Sfx.PlayLocal(Sound.Click, 0.6f, 1.2f);
    }

    /// <summary>A line at the bottom for whoever only watches: through whose eyes, and how to get out.</summary>
    void DrawWatching(float h)
    {
        float x = 20f, y = h - 58f;
        string how = $"{(Controls.OnPad ? "A" : "SPACE")}: other view  ·  {PauseKey}: get up";
        const int size = 28;
        const float words = 114f, wide = 62f;
        Pixel.Box(new Rect(x, y, 16f + words + (wide + 6f) * 2f + 8f + UI.MeasurePixels(how, size) + 20f, 48f));
        UI.Pixels(new Rect(x + 18f, y, words, 48f), "WATCHING", size, Pixel.Gold, TextAnchor.MiddleLeft);
        x += 16f + words;
        for (int side = 0; side < 2; side++)
        {
            var r = new Rect(x, y + 9f, wide, 30f);
            bool on = NetSession.Eyes == side;
            UI.Fill(r, on ? Pixel.Team[side] : Pixel.Night);
            UI.Pixels(r, PlayerLabel(side), size, on ? Color.white : Pixel.Mist);
            if (UI.Hit(r, out _) && !on) SwapEyes();
            x += wide + 6f;
        }
        UI.Pixels(new Rect(x + 8f, y, 290f, 48f), how, size, Pixel.Mist, TextAnchor.MiddleLeft);
    }
}
