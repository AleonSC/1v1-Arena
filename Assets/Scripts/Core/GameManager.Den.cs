using System;
using System.Collections.Generic;
using System.IO;
using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The living room, which is the menu and the lobby in one. Everyone walks in by the front door, looks round, sits down with a
/// controller and links up to the TV, which then shows the menu for the match (GameManager.DenTv.cs). What's drawn over the
/// room is in GameManager.DenHud.cs, the rules of the room in Den/Sim, and what it looks like in Den.
///
/// Every machine steps the guests whose players sit at it. Online each tells the other where its own guest is and which games
/// they've picked: the host inside its snapshots, the joiner instead of a scenario's data.
/// </summary>
public partial class GameManager
{
    enum Rival { None, Friend, Bot, Online }
    Rival rival, invited; // who's in the other seat, and who's to come once they've gone home

    static readonly Party party = new Party();
    static readonly Ballot ballot = new Ballot();
    static readonly Profile[] profiles = new Profile[2];
    readonly Outfit[] worn = new Outfit[2];
    DenRoom den;
    DenTune music;

    readonly Dimmer dimmer = new Dimmer();
    float dimWas = -1f, dimShown; // seconds left to show how bright the lamps are

    /// <summary>How often each player has pressed the boombox's button. Together they say what's on.</summary>
    readonly int[] tapes = new int[2];
    int Tape => (tapes[0] + tapes[1]) % (DenTune.Count + 1);

    bool InDen => phase <= Phase.Connecting;
    bool homeward;          // player 2 is on their way out
    bool firstSeen;         // player 1 has used their own keys, so the others are player 2's
    bool visiting;          // joiner: we've come in by the host's door
    DenRoom.Shot shot;
    Vector2 clickTo;        // where player 1 clicked on the floor
    float clickFor;         // seconds left to get there
    Use pointed; int pointedSeat; // what the mouse is on
    int startAsks, startsSeen;    // joiner: how often START was pressed. Host: how many of those are dealt with

    // The other machine's guest, as last heard of.
    Vector2 farAt;
    float farTurn, farSteps;

    /// <summary>The players whose devices are on this machine.</summary>
    bool Mine(int p) => IsClient ? visiting ? p == 1 : p == 0 : p == 0 || rival == Rival.Friend;
    /// <summary>Whose profile that is: online you're always this machine's first player.</summary>
    static int Slot(int p) => NetSession.Mode == NetSession.Role.Client ? 0 : p;
    /// <summary>Which devices steer them, as in Controls.LocalHeld.</summary>
    int Devices(int p) => rival == Rival.Friend ? p : rival == Rival.None && firstSeen && !IsClient && shot != DenRoom.Shot.Tv ? 0 : -1;
    /// <summary>The player with the mouse, and with whatever has just one owner.</summary>
    int Me => IsClient && visiting ? 1 : 0;

    // ------------------------------------------------------------------ settings

    /// <summary>The games each player left out are what's saved, so a new game starts in everybody's picks.</summary>
    static void LoadProfiles()
    {
        ballot.Games = ScenarioTypes.Length;
        for (int slot = 0; slot < 2; slot++)
        {
            var left = PlayerPrefs.GetString(PicksKey(slot), "").Split(',');
            ulong picks = 0;
            for (int i = 0; i < ScenarioTypes.Length; i++) if (Array.IndexOf(left, ScenarioTypes[i].Name) < 0) picks |= 1ul << i;
            profiles[slot] = Profile.Load(slot, picks);
            ballot.Set(slot, picks);
        }
    }

    static string PicksKey(int slot) => slot == 0 ? "gamesLeftOut" : "gamesLeftOut2";

    void SavePicks(int player)
    {
        var profile = profiles[Slot(player)];
        profile.Picks = ballot.Picks[player];
        var left = new List<string>();
        for (int i = 0; i < ScenarioTypes.Length; i++) if ((profile.Picks >> i & 1ul) == 0) left.Add(ScenarioTypes[i].Name);
        PlayerPrefs.SetString(PicksKey(Slot(player)), string.Join(",", left));
    }

    // ------------------------------------------------------------------ coming and going

    void OpenDen()
    {
        if (den == null)
        {
            den = new DenRoom();
            music = new DenTune(gameObject);
            tapes[0] = PlayerPrefs.GetInt("denTape", 0);
            dimmer.Load(PlayerPrefs.GetFloat("denLamps", Dimmer.Cosy));
        }
        den.Shown = true;
        over = Over.None;
        clickFor = 0f;
        bool back = false;
        foreach (var g in party.Guests)
        {
            if (!g.Here || g.Now == Doing.Leaving) { g.Vanish(); continue; }
            back = true;
            if (g.Seat >= 0 && g.Down) g.Resume(g.Seat);
            else g.Resume(Mathf.Max(0, party.Pick(g)));
        }
        if (!back && !IsClient) party.Guests[0].Arrive();
    }

    void CloseDen()
    {
        if (den != null) den.Shown = false;
        if (music != null) music.Play(-1, 0f, 10f);
        UI.StopTyping();
        over = Over.None;
    }

    /// <summary>Someone else in the other seat. Whoever is there goes home first.</summary>
    void Invite(Rival who)
    {
        if (who == rival && !homeward) return;
        invited = who;
        if (party.Guests[1].Here) homeward = true;
        else Welcome();
    }

    void Welcome()
    {
        homeward = false;
        rival = invited;
        ballot.Two = rival == Rival.Friend || rival == Rival.Online;
        if (rival == Rival.Friend) { ballot.Set(1, profiles[1].Picks); party.Guests[1].Arrive(); }
        else if (rival == Rival.Bot) { NewBot(); party.Guests[1].Arrive(); }
    }

    void NewBot() => worn[1] = Locker.Bot(difficulty, (int)(Time.unscaledTime * 10f) + 5);

    /// <summary>The joiner's first moment in the host's room.</summary>
    void Visit()
    {
        visiting = true;
        rival = Rival.Online;
        homeward = false;
        ballot.Two = true;
        ballot.Set(1, profiles[0].Picks);
        tapes[1] = 0;
        dimmer.Hear(1, 0f, Dimmer.Cosy); // it's the host's light until we touch it
        startAsks = 0;
        party.Guests[1].Arrive();
        over = Over.None;
    }

    /// <summary>Back in our own room, and nobody else in it.</summary>
    void GoHome()
    {
        bool away = visiting;
        visiting = false;
        homeward = false;
        rival = invited = Rival.None;
        ballot.Two = false;
        ballot.Set(0, profiles[0].Picks);
        ballot.Set(1, profiles[1].Picks);
        if (away) { dimmer.Load(PlayerPrefs.GetFloat("denLamps", Dimmer.Cosy)); tapes[0] = PlayerPrefs.GetInt("denTape", 0); party.Guests[0].Vanish(); }
        dimmer.Keep();
        tapes[1] = 0;
        startsSeen = 0;
        winScore = Mathf.Clamp(PlayerPrefs.GetInt("winScore", winScore), 1, MaxWinScore); // the host's count was theirs
        party.Guests[1].Vanish();
    }

    void StartHosting()
    {
        if (IsHost) return;
        if (rival != Rival.None) { party.Guests[1].Vanish(); homeward = false; }
        var net = NetSession.StartHost();
        if (!net.Status.StartsWith("Hosting")) { ReturnToMenu(net.Status); over = Over.Phone; return; }
        hostAddresses = NetSession.LocalAddresses();
        rival = invited = Rival.Online;
        ballot.Two = true;
        ballot.Set(1, 0ul);
        startsSeen = 0;
        menuMessage = "";
        phase = Phase.Lobby;
    }

    void Join(string address)
    {
        PlayerPrefs.SetString("joinAddress", address.Trim());
        menuMessage = "";
        UI.StopTyping();
        if (rival != Rival.None) GoHome();
        NetSession.StartClient(address);
        over = Over.None;
        phase = Phase.Connecting;
    }

    // ------------------------------------------------------------------ every frame

    void StepDen(float dt)
    {
        dt = Mathf.Min(dt, 0.1f);
        if (den == null || !den.Shown) OpenDen();
        if (IsClient && phase == Phase.Lobby && !visiting) Visit();
        if (Controls.FirstKeys()) firstSeen = true;
        DenKeys();

        for (int p = 0; p < 2; p++)
        {
            var g = party.Guests[p];
            bool far = rival == Rival.Online && p != Me && !(p == 1 && homeward);
            if (far) Follow(g, dt);
            else if (g.Here)
            {
                bool steered = Mine(p) && !(p == 1 && homeward) && over == Over.None && phase != Phase.Connecting;
                Vector2 stick = steered && g.Now != Doing.Dressing && shot != DenRoom.Shot.Tv ? Controls.LocalWalk(Devices(p)) : Vector2.zero;
                if (p == Me) stick = Strolling(g, stick, dt);
                if (p == 1 && homeward) Leave(g);
                else if (p == 1 && rival == Rival.Bot) party.Lead(g);
                g.Step(dt, stick, party);
            }
            if (Mine(p)) Dim(p, g, dt);
            Heard(p, g);
            if (Mine(p) && !(p == 1 && homeward)) worn[p] = g.Now == Doing.Dressing && p == dresser ? trying : profiles[Slot(p)].Outfit;
            den.Kids[p].Dress(worn[p]);
        }
        // Both went for the same seat at the same moment: it's the host's.
        Guest host = party.Guests[0], joiner = party.Guests[1];
        if (IsClient && visiting && joiner.Seat >= 0 && joiner.Seat == host.Seat && host.Here)
        {
            if (joiner.Now == Doing.Walking) joiner.Set(Doing.Free);
            else joiner.StandUp();
        }
        if (homeward && !joiner.Here) Welcome();
        else if (rival == Rival.Friend && !joiner.Here && !homeward) GoHome(); // left by the door
        if (IsHost && phase == Phase.Lobby) Hosted(joiner);
        if (IsClient && visiting && !joiner.Here) { ReturnToMenu(""); return; } // so did we
        if (rival == Rival.None && !IsClient && !party.Guests[0].Here) party.Guests[0].Arrive();

        party.StepDoor(dt);
        if (doorWas <= 0f && party.Door > 0f) Sfx.PlayLocal(Sound.Creak, 0.5f, 1.15f);
        if (doorWas > 0f && party.Door <= 0f) Sfx.PlayLocal(Sound.Mallet, 0.35f, 0.7f);
        doorWas = party.Door;

        Dimmed(dt);
        shot = Shoot();
        bool menuOn = LocalLinked;
        den.Trophies(profiles[0].Record);
        den.Step(party, shot, dresser, dimmer.Light, menuOn, dt);
        if (Controls.MusicPressed() && !UI.Typing) Sfx.MusicOff = !Sfx.MusicOff;
        music.Play(Tape < DenTune.Count ? Tape : -1, shot == DenRoom.Shot.Tv ? 0.55f : 1f, dt);
        TvStep(dt);
    }

    float doorWas;

    /// <summary>Everyone who plays at this machine has their controller plugged in.</summary>
    bool LocalLinked
    {
        get
        {
            for (int p = 0; p < 2; p++) if (Mine(p) && !party.Guests[p].Linked) return false;
            return true;
        }
    }

    static bool ComingIn(Guest g) => g.Now == Doing.Entering || g.Now == Doing.Greeting;

    DenRoom.Shot Shoot()
    {
        for (int p = 0; p < 2; p++) if (Mine(p) && party.Guests[p].Now == Doing.Dressing) return DenRoom.Shot.Wardrobe;
        return LocalLinked && phase != Phase.Connecting && !homeward && !ComingIn(party.Guests[0]) && !ComingIn(party.Guests[1]) ? DenRoom.Shot.Tv : DenRoom.Shot.Room;
    }

    /// <summary>On the way out: up, to the door, and gone.</summary>
    static void Leave(Guest g)
    {
        if (g.Now == Doing.Free || g.Now == Doing.Dressing || g.Now == Doing.Walking && g.Goal != Use.Door) g.Go(Use.Door);
        else if (g.Down) g.StandUp();
    }

    /// <summary>The host's end of the line: whoever hangs up walks out, and START counts once both have agreed.</summary>
    void Hosted(Guest joiner)
    {
        bool there = NetSession.Instance.PeerConnected;
        if (!there && joiner.Here && !homeward) { homeward = true; invited = Rival.Online; startsSeen = 0; }
        if (!there) ballot.Set(1, 0ul);
        else if (startAsks != startsSeen) { startsSeen = startAsks; TryStart(); }
    }

    // ------------------------------------------------------------------ keys and mouse in the room

    void DenKeys()
    {
        if (phase == Phase.Connecting) { if (Controls.EscapePressed()) ReturnToMenu(""); else FocusKeys(); return; }
        if (Controls.EscapePressed()) { EscapeInDen(); return; }
        if (over != Over.None) { if (!UI.Typing) FocusKeys(); return; }

        // Player 2 joins with their own button, once it's clear which keys aren't player 1's.
        if (rival == Rival.None && !homeward && shot == DenRoom.Shot.Room && Controls.LocalPressed(1, Controls.Action) && (firstSeen || !Controls.LocalPressed(-1, Controls.Action))) { firstSeen = true; Invite(Rival.Friend); return; }

        for (int p = 0; p < 2; p++)
        {
            var g = party.Guests[p];
            if (!Mine(p) || !g.Here || p == 1 && homeward) continue;
            if (g.Now == Doing.Dressing) { WardrobeKeys(p); continue; }
            if (shot == DenRoom.Shot.Tv) continue; // see TvStep
            if (!Controls.LocalPressed(Devices(p), Controls.Action)) continue;
            if (g.Now == Doing.Linked) g.StandUp();
            else if (g.Now == Doing.Greeting) g.Set(Doing.Free);
            else
            {
                var use = g.Near(party, out int seat);
                if (use != Use.None) Do(p, use, seat);
            }
        }
        Pointing();
    }

    void EscapeInDen()
    {
        if (UI.Typing) { UI.StopTyping(); return; }
        if (over != Over.None) { Show(over == Over.Settings && settingsFrom == Over.Menu ? Over.Menu : Over.None); return; }
        for (int p = 0; p < 2; p++) if (Mine(p) && party.Guests[p].Now == Doing.Dressing) { CloseWardrobe(p); return; }
        if (shot == DenRoom.Shot.Tv) { party.Guests[Me].StandUp(); return; }
        Show(Over.Menu);
    }

    /// <summary>What a guest does with something in the room. Seats, the wardrobe and the door are walked to first.</summary>
    void Do(int p, Use what, int seat)
    {
        var g = party.Guests[p];
        clickFor = p == Me ? 0f : clickFor;
        switch (what)
        {
            case Use.Seat: g.Go(what, seat); break;
            case Use.Wardrobe: if (party.Guests[1 - p].Now != Doing.Dressing) g.Go(what); break;
            case Use.Lights: dimmer.Press(p); break; // see Dim
            case Use.Boombox:
                tapes[p]++;
                if (!visiting) PlayerPrefs.SetInt("denTape", Tape);
                Sfx.PlayLocal(Sound.Bolt, 0.4f, 1.5f);
                Toast(DenTune.Names[Tape], Tape < DenTune.Count ? "On the boombox" : "The boombox", UI.Accent);
                break;
            case Use.Phone: Show(Over.Phone); break;
            case Use.Door:
                if (p == 1) g.Go(what);
                else Show(Over.Menu);
                break;
        }
    }

    /// <summary>Their hand on the light switch: a tap is on or off, holding it dims.</summary>
    void Dim(int p, Guest g, float dt)
    {
        bool there = g.Here && over == Over.None && g.Now == Doing.Free && g.Near(party, out _) == Use.Lights;
        bool down = there && (Controls.LocalHeld(Devices(p), Controls.Action) || p == Me && Controls.LocalPointerHeld());
        if (dimmer.Step(p, down, dt) && !visiting) PlayerPrefs.SetFloat("denLamps", dimmer.Level);
    }

    /// <summary>What you hear and see of the switch, whoever is at it.</summary>
    void Dimmed(float dt)
    {
        float now = dimmer.Light;
        dimShown = Mathf.Max(0f, dimShown - dt);
        if (dimWas >= 0f && now != dimWas)
        {
            dimShown = 1.3f;
            if (now == 0f || dimWas == 0f) Sfx.PlayLocal(Sound.Click, 0.9f, now == 0f ? 0.6f : 0.75f);
            else if ((int)(now * 10f) != (int)(dimWas * 10f)) Sfx.PlayLocal(Sound.Click, 0.25f, 1f + now * 0.5f);
        }
        dimWas = now;
    }

    /// <summary>The mouse, for player 1: click on something to go and use it, on the floor to go there, on the TV to play.</summary>
    void Pointing()
    {
        pointed = Use.None;
        if (shot != DenRoom.Shot.Room || !Controls.LocalPointer(out var pos, clicks)) return;
        var g = party.Guests[Me];
        var pixel = new Vector2(pos.x * Screen.height + Screen.width * 0.5f, (pos.y + 0.5f) * Screen.height);
        var top = new Vector2(pixel.x, Screen.height - pixel.y);
        if (MenuButton.Contains(top / UI.Scale)) return;
        float least = 62f * UI.Scale;
        for (int i = 0; i < Floor.Seats.Length; i++)
            if (!party.Taken(i, g) && den.Find(Handle(Use.Seat, i), out var at) && (at - top).magnitude < least) { least = (at - top).magnitude; pointed = Use.Seat; pointedSeat = i; }
        foreach (var s in Floor.Spots)
            if (den.Find(Handle(s.What, -1), out var at) && (at - top).magnitude < least) { least = (at - top).magnitude; pointed = s.What; pointedSeat = -1; }

        bool click = false;
        foreach (var e in clicks) click |= e.Down;
        if (!click || homeward && Me == 1) return;
        if (g.Now == Doing.Linked) { g.StandUp(); return; }
        if (g.Now != Doing.Free && g.Now != Doing.Walking && g.Now != Doing.Greeting) return;
        if (!den.Click(pixel, out var floor, out bool tv) && !tv && pointed == Use.None) return;
        if (tv && pointed == Use.None) { pointed = Use.Seat; pointedSeat = party.Pick(g); if (pointedSeat < 0) return; }
        if (pointed == Use.None) { g.Set(Doing.Free); g.Seat = -1; clickTo = Floor.Clear(floor); clickFor = 4f; return; }
        // Whatever isn't walked to by itself is reached on foot first.
        if (pointed == Use.Seat || pointed == Use.Wardrobe) { g.Set(Doing.Free); Do(Me, pointed, pointedSeat); return; }
        foreach (var s in Floor.Spots)
        {
            if (s.What != pointed) continue;
            g.Set(Doing.Free); g.Seat = -1; clickTo = s.From; clickFor = 4f; clickUse = pointed;
            return;
        }
    }

    readonly List<PointerEvent> clicks = new List<PointerEvent>();
    Use clickUse;

    /// <summary>Walks to where player 1 clicked, until they touch a key.</summary>
    Vector2 Strolling(Guest g, Vector2 stick, float dt)
    {
        if (clickFor <= 0f) { clickUse = Use.None; return stick; }
        clickFor -= dt;
        if (stick.sqrMagnitude > 0.05f || g.Now != Doing.Free) { clickFor = 0f; return stick; }
        Vector2 way = clickTo - g.At;
        if (way.magnitude < (clickUse == Use.None || clickUse == Use.Lights ? 0.10f : 0.35f)) // the switch may be held, so right up to it
        {
            clickFor = 0f;
            if (clickUse != Use.None) Do(Me, clickUse, -1);
            return Vector2.zero;
        }
        return way.normalized * Mathf.Clamp(way.magnitude * 3f, 0.35f, 1f);
    }

    /// <summary>Where a thing's label goes, and where to click it.</summary>
    static Vector3 Handle(Use what, int seat)
    {
        switch (what)
        {
            case Use.Seat:
                var s = Floor.Seats[seat];
                return new Vector3(s.At.x, s.Kind == Rest.Couch ? 0.62f : s.Kind == Rest.Beanbag ? 0.5f : 0.12f, s.At.y);
            case Use.Wardrobe: return new Vector3(2.55f, 1.25f, 2.3f);
            case Use.Phone: return new Vector3(-2.72f, 0.72f, 0.66f);
            case Use.Boombox: return new Vector3(-1.02f, 1.75f, 2.3f);
            case Use.Lights: return new Vector3(-1.68f, 1.2f, 2.5f);
            default: return new Vector3(Floor.DoorX, 1.25f, 2.5f);
        }
    }

    // ------------------------------------------------------------------ what you hear

    readonly Doing[] lastDoing = new Doing[2];
    readonly float[] lastClock = new float[2], lastSteps = new float[2];

    void Heard(int p, Guest g)
    {
        var was = lastDoing[p];
        float clock = lastClock[p], steps = lastSteps[p];
        lastDoing[p] = g.Now; lastClock[p] = g.Clock; lastSteps[p] = g.Steps;
        if (!g.Here) return;
        bool Passed(Doing now, float at) => g.Now == now && g.Clock >= at && (was != now || clock < at);
        if (Passed(Doing.Dressing, 0f) && Mine(p)) OpenWardrobe(p);
        if (Passed(Doing.Entering, 0f)) Sfx.PlayLocal(Sound.Mallet, 0.5f, 1.5f); // knock, knock
        if (Passed(Doing.Entering, 0.22f)) Sfx.PlayLocal(Sound.Mallet, 0.5f, 1.55f);
        if (Passed(Doing.Greeting, 0f)) Greet(p);
        if (Passed(Doing.Sitting, 0.35f)) Sfx.PlayLocal(Sound.Land, 0.35f, Floor.Seats[g.Seat].Kind == Rest.Floor ? 1.2f : 0.7f);
        if (Passed(Doing.Unpacking, 0.5f)) Sfx.PlayLocal(Sound.Bolt, 0.3f, 1.3f);
        if (Passed(Doing.Unpacking, 1.75f)) Sfx.PlayLocal(Sound.Empty, 0.8f, 0.8f);
        if (Passed(Doing.Linked, 0f) && was == Doing.Unpacking) Sfx.PlayLocal(Sound.Ding, 0.45f, p == 0 ? 1f : 1.25f);
        if (Passed(Doing.Packing, 0f)) Sfx.PlayLocal(Sound.Empty, 0.6f, 1.1f);
        const float stride = 0.51f;
        if (g.Pace > 0.3f && (int)(g.Steps / stride) != (int)(steps / stride)) Sfx.PlayLocal(Sound.Land, 0.10f, 1.5f + 0.2f * ((int)(g.Steps / stride) % 2));
    }

    // ------------------------------------------------------------------ the match

    /// <summary>Why a match can't start yet, or null. Two players have to have picked the very same games.</summary>
    string WhyNot()
    {
        var g = party.Guests[1];
        switch (rival)
        {
            case Rival.None: return "Who are you playing against?";
            case Rival.Friend: if (homeward || !g.Linked || !party.Guests[0].Linked) return "Waiting for the other controller"; break;
            case Rival.Bot: if (homeward) return "One moment"; break;
            case Rival.Online:
                if (!(IsClient || NetSession.Instance != null && NetSession.Instance.PeerConnected)) return "Waiting for a friend to join";
                if (!party.Guests[1 - Me].Linked) return $"Player {2 - Me} has to sit down and plug in";
                break;
        }
        for (int p = 0; p < (ballot.Two ? 2 : 1); p++) if (Ballot.Count(ballot.Picks[p]) == 0) return ballot.Two ? $"Player {p + 1} hasn't picked a game" : "Pick at least one game";
        int apart = Ballot.Count(ballot.Apart);
        return apart > 0 ? $"{apart} game{(apart == 1 ? "" : "s")} apart: pick the same ones" : null;
    }

    /// <summary>START on the TV, by either player.</summary>
    void TryStart()
    {
        if (WhyNot() != null || !ballot.Agreed) { Sfx.PlayLocal(Sound.Bump, 0.6f); return; }
        if (IsClient) { startAsks++; return; } // the host's machine starts it
        rotation.Clear();
        for (int i = 0; i < ScenarioTypes.Length; i++) if ((ballot.Both >> i & 1ul) != 0) rotation.Add(ScenarioTypes[i]);
        deck.Clear();
        Bot.Active = rival == Rival.Bot;
        Bot.Skill = difficulty / 2f;
        Bot.Clear();
        StartMatch();
    }

    /// <summary>Back to the room from a match: friends stay friends, only a joiner hangs up by leaving.</summary>
    void LeaveMatch()
    {
        if (IsClient) { ReturnToMenu(""); return; }
        EndMatch();
        phase = IsHost ? Phase.Lobby : Phase.Menu;
    }

    Phase tallied;

    /// <summary>Notes who won, for the wardrobe. On every machine for whoever plays at it.</summary>
    void Tally()
    {
        if (phase == tallied) return;
        var was = tallied;
        tallied = phase;
        bool online = NetSession.Mode != NetSession.Role.Offline;
        bool Plays(int p) => IsClient ? p == 1 : p == 0 || !online && !Bot.Active;
        if (phase == Phase.Result && lastResult >= 0 && hudScenario != null)
        {
            string game = hudScenario.GetType().Name;
            for (int p = 0; p < 2; p++) if (Plays(p)) profiles[Slot(p)].Record.Round(game, p == lastResult);
        }
        else if (phase == Phase.MatchOver && was < Phase.MatchOver && was > Phase.Connecting)
        {
            int champ = Scores[0] > Scores[1] ? 0 : 1;
            for (int p = 0; p < 2; p++)
            {
                party.Guests[p].Mood = p == champ ? 3.5f : -2.5f;
                if (Plays(p)) profiles[Slot(p)].Record.Match(p == champ, Bot.Active && difficulty == 2, online);
            }
        }
        else if (!InDen) return;
        for (int p = 0; p < 2; p++) if (Plays(p) && profiles[Slot(p)] is Profile of) Unlocked(p, of);
    }

    /// <summary>Saves a record, and says what's new in the wardrobe.</summary>
    void Unlocked(int p, Profile of)
    {
        if (of.Record.Save() == of.Before.Save()) return;
        if (phase == Phase.MatchOver || InDen)
        {
            foreach (var (wear, i) in Locker.New(of.Before, of.Record)) Toast(Locker.All(wear)[i].Name, "New in the wardrobe: " + Locker.Titles[(int)wear].ToLower(), Tint(p));
            foreach (var cup in Locker.Cups) if (of.Record.Has(cup) && !of.Before.Has(cup)) Toast(cup.Name, "A cup for the shelf", UI.Accent);
            of.Before = Record.Load(of.Record.Save());
        }
        of.SaveRecord();
    }

    // ------------------------------------------------------------------ online

    const float DenMark = -7777.25f; // no scenario sends this first
    readonly List<float> told = new List<float>();

    /// <summary>Everything about our own guest that the other machine has to know.</summary>
    float[] TellDen(int p)
    {
        var g = party.Guests[p];
        told.Clear();
        told.Add(DenMark);
        told.Add((float)g.Now); told.Add(g.Clock); told.Add(g.At.x); told.Add(g.At.y); told.Add(g.Turn); told.Add(g.Pace); told.Add(g.Steps);
        told.Add(g.Seat); told.Add((float)g.Goal); told.Add(g.Mood); told.Add(g.Spin);
        dimmer.Tell(p, out float touch, out float level);
        told.Add(touch); told.Add(level); told.Add(tapes[p]);
        told.Add(p == 0 ? winScore : startAsks);
        for (int i = 0; i < Ballot.Parts; i++) told.Add(Ballot.Part(ballot.Picks[p], i));
        profiles[Slot(p)].Outfit.Write(told);
        return told.ToArray();
    }

    const int DenSize = 19 + Outfit.Floats;

    void HearDen(int p, float[] d)
    {
        if (d.Length < DenSize) return;
        foreach (float v in d) if (float.IsNaN(v) || float.IsInfinity(v)) return;
        var g = party.Guests[p];
        var now = (Doing)Mathf.Clamp((int)d[1], 0, (int)Doing.Leaving);
        bool here = g.Here;
        if (now != g.Now || Mathf.Abs(d[2] - g.Clock) > 0.25f) { g.Now = now; g.Clock = d[2]; }
        farAt = new Vector2(Mathf.Clamp(d[3], -4f, 4f), Mathf.Clamp(d[4], -4f, 4f)); farTurn = d[5]; g.Pace = Mathf.Clamp(d[6], 0f, 5f); farSteps = d[7];
        g.Seat = Mathf.Clamp((int)d[8], -1, Floor.Seats.Length - 1);
        if (g.Seat < 0 && (g.Down)) g.Seat = 0;
        g.Goal = (Use)Mathf.Clamp((int)d[9], 0, (int)Use.Door); g.Mood = d[10]; g.Spin = d[11];
        if (!here) { g.At = farAt; g.Turn = farTurn; g.Steps = farSteps; }
        dimmer.Hear(p, d[12], d[13]); tapes[p] = Mathf.Max(0, (int)d[14]);
        if (p == 0) winScore = Mathf.Clamp((int)d[15], 1, MaxWinScore); else startAsks = (int)d[15];
        ballot.Set(p, Ballot.Join(d[16], d[17], d[18]));
        int at = 19;
        worn[p] = Outfit.Read(d, ref at);
    }

    /// <summary>The guest from the other machine: on its way to where it was last heard of.</summary>
    void Follow(Guest g, float dt)
    {
        if (!g.Here) return;
        g.Clock += dt;
        g.Mood = Mathf.MoveTowards(g.Mood, 0f, dt);
        float k = 1f - Mathf.Exp(-dt * 16f);
        g.At = Vector2.Lerp(g.At, farAt, (farAt - g.At).sqrMagnitude > 1f ? 1f : k);
        g.Turn = Mathf.LerpAngle(g.Turn, farTurn, k);
        g.Steps = Mathf.Lerp(g.Steps, farSteps, Mathf.Abs(farSteps - g.Steps) > 1f ? 1f : k);
    }

    /// <summary>Host: a joiner's guest who has only just got through.</summary>
    void JoinerInDen(float[] data)
    {
        if (phase != Phase.Lobby) return;
        if (homeward) { homeward = false; party.Guests[1].Vanish(); }
        if (!party.Guests[1].Here) { startsSeen = (int)data[Mathf.Min(15, data.Length - 1)]; dimmer.Keep(); }
        HearDen(1, data);
    }

    void WriteDen(BinaryWriter w)
    {
        var d = phase == Phase.Lobby ? TellDen(0) : null;
        w.Write((byte)(d != null ? d.Length : 0));
        if (d != null) foreach (float v in d) w.Write(v);
    }

    void ReadDen(BinaryReader r)
    {
        int n = r.ReadByte();
        if (n == 0) return;
        var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = r.ReadSingle();
        if (!visiting) { party.Guests[0].Vanish(); party.Guests[1].Vanish(); }
        HearDen(0, d);
    }
}
