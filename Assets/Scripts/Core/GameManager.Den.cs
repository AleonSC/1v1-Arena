using System;
using System.Collections.Generic;
using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The living room, which is the menu and the lobby in one. Everyone walks in by the front door, looks round, sits down with a
/// controller and links up to the TV, which then shows the menu for the match (GameManager.DenTv.cs). What's drawn over the
/// room is in GameManager.DenHud.cs, the rules of the room in Den/Sim, and what it looks like in Den.
///
/// There are two TVs, each with a console for two. Offline you play against the bot. Online there can be four people in the room,
/// with one match at each TV and the rest looking on, or in the nook with the board games: see GameManager.Lobby.cs and
/// GameManager.DenTable.cs. The arcade cabinet, which they can buy for the bedroom, is in GameManager.DenArcade.cs, the way out to the yard in Den/DenYard.cs, the kitchen in GameManager.DenKitchen.cs, the attic in GameManager.DenAttic.cs, the table in the garage in GameManager.DenPool.cs, GameManager.DenFlip.cs and GameManager.DenFoosball.cs, the instant camera in GameManager.DenPolaroid.cs, the lamps and the bar that dims them in GameManager.DenDim.cs, and crouching and the emotes in GameManager.DenEmote.cs.
/// </summary>
public partial class GameManager
{
    enum Rival { None, Bot, Online }
    Rival rival, invited; // who you play against, and who's to come once they've gone home. Online: whoever is there

    static readonly Party party = new Party();
    static readonly Ballot ballot = new Ballot();
    static Profile profile;
    static readonly Outfit[] worn = new Outfit[Party.Most];
    DenRoom den;
    DenTune music;

    readonly Dimmer[] dimmers = System.Array.ConvertAll((Lamp[])System.Enum.GetValues(typeof(Lamp)), l => new Dimmer(Dimmer.TopOf(l))); // one for each Lamp
    readonly float[] dimWas = { -1f, -1f, -1f, -1f, -1f, -1f, -1f, -1f, -1f }, dimShown = new float[DenLook.Lamps], lampLight = new float[DenLook.Lamps]; // dimShown: seconds left to show how bright it is

    /// <summary>The lamps the way they were left. They used to have one switch together: that's where one starts that nobody has touched since.</summary>
    void LoadLamps() { for (int i = 0; i < dimmers.Length; i++) dimmers[i].Load(PlayerPrefs.GetFloat("denLamp" + (Lamp)i, PlayerPrefs.GetFloat("denLamps", Dimmer.Cosy))); }

    /// <summary>How often each player has pressed the boombox's button. Together they say what's on.</summary>
    readonly int[] tapes = new int[Party.Most];
    int TapeOn { get { int sum = 0; foreach (int n in tapes) sum += n; return sum % (DenTune.Count + 1); } }

    bool InDen => phase <= Phase.Connecting;
    readonly bool[] homeward = new bool[Party.Most]; // they're on their way out
    bool visiting;          // we're in somebody else's room
    DenRoom.Shot shot;
    Vector2 clickTo;        // where the mouse clicked on the floor
    float clickFor;         // seconds left to get there
    Use pointed; int pointedSeat; // what the mouse is on. Through their own eyes: what's within reach
    bool ownEyes;                 // the room is seen through your own eyes, not from outside
    int tvAt;                     // the TV that our own guest sits at, or did last

    /// <summary>The guest who is played at this machine.</summary>
    bool Mine(int p) => p == Me;
    /// <summary>Our own number in the room.</summary>
    int Me => visiting && NetSession.Instance != null ? NetSession.Instance.Me : 0;
    /// <summary>What a guest of ours has on. Whoever has never changed looks like everybody else who hasn't: not when they meet.</summary>
    Outfit Wears(int p)
    {
        var o = profile.Outfit;
        if (p == 0) return o;
        var bare = o;
        bare[Wear.Entrance] = 0;
        if (!bare.Same(Locker.First(0))) return o;
        bare = Locker.First(p);
        bare[Wear.Entrance] = o[Wear.Entrance];
        return bare;
    }

    // ------------------------------------------------------------------ settings

    /// <summary>The games they left out are what's saved, so a new game starts in everybody's picks.</summary>
    static void LoadProfile()
    {
        ballot.Games = ScenarioTypes.Length;
        var left = PlayerPrefs.GetString(PicksKey, "").Split(',');
        GameSet picks = default;
        for (int i = 0; i < ScenarioTypes.Length; i++) if (Array.IndexOf(left, ScenarioTypes[i].Name) < 0) picks |= GameSet.Only(i);
        profile = Profile.Load(picks);
        ballot.Set(0, picks);
        profile.Nest.Open();
    }

    const string PicksKey = "gamesLeftOut";

    void SavePicks(int player)
    {
        profile.Picks = ballot.Picks[player];
        var left = new List<string>();
        for (int i = 0; i < ScenarioTypes.Length; i++) if (!profile.Picks.Has(i)) left.Add(ScenarioTypes[i].Name);
        PlayerPrefs.SetString(PicksKey, string.Join(",", left));
    }

    // ------------------------------------------------------------------ coming and going

    void OpenDen()
    {
        if (den == null)
        {
            den = new DenRoom();
            music = new DenTune(gameObject);
            tapes[0] = OwnTape();
            LoadLamps();
            ownEyes = PlayerPrefs.GetInt("denEyes", 0) != 0;
            NewArcade();
            NewPool();
            LoadAlbum();
            LoadLobby(Online);
            Furnish();
        }
        den.Shown = true;
        SwitchTvsOn();
        over = Over.None;
        clickFor = 0f;
        if (Online) return; // they've been there all along
        for (int p = 0; p < 2; p++)
        {
            var g = party.Guests[p];
            if (g.Now == Doing.Entering) continue; // the game has only just begun
            if (!g.Here || g.Now == Doing.Leaving) g.Vanish();
            else if (g.Seat >= 0 && g.Down) g.Resume(g.Seat);
            else g.Resume(Mathf.Max(0, party.Pick(g)));
        }
    }

    void CloseDen()
    {
        if (den != null) den.Shown = false;
        if (music != null) music.Play(-1, 0f, 10f);
        UI.StopTyping();
        over = Over.None;
        dimming = -1;
        fresh = opened = hanging = null;
    }

    /// <summary>Someone else in the other seat. Whoever is there goes home first.</summary>
    void Invite(Rival who)
    {
        if (who == rival && !homeward[1]) return;
        invited = who;
        if (party.Guests[1].Here) homeward[1] = true;
        else Welcome();
    }

    void Welcome()
    {
        homeward[1] = false;
        rival = invited;
        if (rival == Rival.Bot) { NewBot(); party.Guests[1].Arrive(); }
    }

    /// <summary>What a player of this match has on, for games that show them as they are in the living room.</summary>
    public static Outfit Dressed(int player) => worn[Make.Seats[player]];

    void NewBot()
    {
        worn[1] = Locker.Bot(difficulty, (int)(Time.unscaledTime * 10f) + 5);
        party.Guests[1].Sold = false;
        Handoff.Forget(); // it's somebody else, who doesn't know you yet
    }

    /// <summary>The first moment in somebody else's room, where we're number `me`.</summary>
    void Visit(int me)
    {
        foreach (var g in party.Guests) g.Vanish();
        NetSession.Instance.Me = me;
        visiting = true;
        rival = Rival.Online;
        for (int p = 0; p < Party.Most; p++) { homeward[p] = false; tapes[p] = 0; readyFor[p] = 0; foreach (var d in dimmers) d.Hear(p, 0f, Dimmer.Cosy); } // it's the host's light until we touch it
        party.Yard.Forget(); party.Cellar.Forget();
        party.Ladder.Forget();
        theirTrophies = null;
        ballot.Set(me, profile.Picks);
        left = -1;
        NewTable();
        NewArcade();
        NewPool();
        party.Guests[me].Arrive();
        over = Over.None;
        phase = Phase.Lobby;
    }

    /// <summary>Back in our own room, and nobody else in it.</summary>
    void GoHome()
    {
        bool away = visiting;
        visiting = false;
        rival = invited = Rival.None;
        for (int p = Party.Most - 1; p >= 0; p--)
        {
            homeward[p] = false;
            if (p > 0) { if (!away) Gone(p); else tapes[p] = 0; }
            if (p > 0 || away) party.Guests[p].Vanish();
        }
        if (away) { NewTable(); NewArcade(); NewPool(); theirs = null; theirTrophies = null; nestWas = null; Furnish(); }
        if (away) { party.Yard.Forget(); party.Cellar.Forget(); party.Ladder.Forget(); LoadLamps(); tapes[0] = OwnTape(); }
        var me = party.Guests[0];
        me.Match = 0; me.Against = me.View = -1;
        ballot.Set(0, profile.Picks);
        ballot.Set(1, default);
    }

    void StartHosting()
    {
        if (Hosting) return;
        if (rival != Rival.None) { party.Guests[1].Vanish(); homeward[1] = false; Gone(1); }
        var net = NetSession.StartHost();
        if (!net.Status.StartsWith("Hosting")) { ReturnToMenu(net.Status); over = Over.Phone; return; }
        hostAddresses = NetSession.LocalAddresses();
        rival = invited = Rival.Online;
        for (int p = 1; p < Party.Most; p++) ballot.Set(p, default);
        menuMessage = "";
        phase = Phase.Lobby;
    }

    /// <summary>An address they've typed, which is kept for next time.</summary>
    void Join(string address)
    {
        PlayerPrefs.SetString("joinAddress", address.Trim());
        SetOut();
        NetSession.StartClient(address);
    }

    /// <summary>A room we've found, on this network or a Steam friend's.</summary>
    void Join(OpenRoom room)
    {
        SetOut(room.Steam);
        if (room.Steam != 0) NetSession.StartClient(room.Steam, room.Name);
        else NetSession.StartClient(room.Address, room.Name);
    }

    void SetOut(ulong steam = 0)
    {
        steamHost = steam;
        menuMessage = "";
        UI.StopTyping();
        if (rival != Rival.None) GoHome();
        over = Over.None;
        phase = Phase.Connecting;
    }

    ulong steamHost; // whose room we've last gone to over Steam, or 0

    /// <summary>Steam, every frame. Whoever accepts an invitation is taken there at once, whatever they were doing.</summary>
    void StepSteam()
    {
        SteamLine.Step(InDen && (over == Over.Phone || over == Over.Invite));
        SteamLine.Say(Doings());
        if (!SteamLine.Asked(out var room)) return;
        if (NetSession.Line == NetSession.Role.Client && steamHost == room.Steam) return; // we're there already, or on our way
        ReturnToMenu("");
        Join(room);
    }

    /// <summary>What Steam friends get to read about us.</summary>
    string Doings()
    {
        if (InDen) return visiting ? "In a friend's living room" : Hosting ? $"In the living room, {party.Count} of {Party.Most} here" : "In the living room";
        if (phase == Phase.MatchOver || hudScenario == null) return "Between games";
        return (NetSession.Watching ? "Watching " : "Playing ") + hudScenario.Title;
    }

    RoomFinder finder;
    List<OpenRoom> nearby = new List<OpenRoom>(); // open rooms on this network, and those of Steam friends

    /// <summary>Whoever picks up the phone sees which rooms are open on their network, and which of their Steam friends'. Nobody looks for any the rest of the time.</summary>
    void LookAround()
    {
        bool looking = InDen && over == Over.Phone && !Online;
        if (looking && finder == null) finder = new RoomFinder(NetSession.Port);
        if (!looking && finder != null) { finder.Close(); finder = null; nearby.Clear(); }
        if (finder == null) return;
        nearby = finder.Rooms();
        foreach (var room in SteamLine.Rooms()) if (room.Id == 0 || !nearby.Exists(r => r.Id == room.Id)) nearby.Add(room); // the same room on our own network is the shorter way
    }

    void OnDestroy()
    {
        finder?.Close();
        if (Instance != this) return;
        Keeper.Save();
        NetSession.Stop();
        SteamLine.Stop();
    }

    // ------------------------------------------------------------------ every frame

    /// <summary>Everybody in the room: offline while it's on the screen, online all the time.</summary>
    void StepPeople(float dt)
    {
        if (Online && !HearRoom()) return;
        if (!visiting) party.Share();
        StepStock();
        for (int p = 0; p < Party.Most; p++)
        {
            var g = party.Guests[p];
            bool ours = Mine(p) && !homeward[p];
            if (rival == Rival.Online && p != Me && (visiting || !homeward[p])) Follow(p, dt);
            else if (g.Here)
            {
                bool steered = ours && InDen && over == Over.None && phase != Phase.Connecting && !(p == Me && dimming >= 0);
                Vector2 stick = steered && g.Now != Doing.Dressing && g.Now != Doing.Reading && g.Now != Doing.Arcade && g.Now != Doing.Pool && shot != DenRoom.Shot.Tv ? WalkFor(p) : Vector2.zero;
                if (Mine(p)) stick = Gesturing(p, g, steered, stick);
                g.Sprints = steered && Controls.LocalSprint();
                if (p == Me && InDen) stick = Strolling(g, stick, dt);
                if (homeward[p]) Leave(g);
                else if (p == 1 && rival == Rival.Bot) party.Lead(g);
                if (Mine(p)) StepMail(p, g);
                float mood = g.Mood;
                g.Step(dt, stick, party, InDen && den != null ? den.Facing(p) : null);
                if (!InDen) g.Mood = mood; // the cheering can wait until they're back
            }
            if (ours) Digest(p, g);
            Heard(p, g);
            HeardCamera(p, g);
            HeardEmote(p, g);
            if (ours) worn[p] = g.Now == Doing.Dressing && p == dresser ? trying : Wears(p);
        }

        Guest me = party.Guests[Me];
        // Both went for the same seat at the same moment: the lower number has it.
        for (int p = 0; visiting && p < Me; p++)
        {
            if (me.Seat < 0 || me.Seat != party.Guests[p].Seat || !party.Guests[p].Here) continue;
            if (me.Now == Doing.Walking) me.Set(Doing.Free);
            else me.StandUp();
        }
        // And for the camera it's the same.
        if (me.Lens != Lens.None) for (int p = 0; p < Me; p++) if (party.Guests[p].Here && party.Guests[p].Lens != Lens.None) me.Lens = Lens.None;
        for (int p = 1; !visiting && p < Party.Most; p++)
        {
            bool here = party.Guests[p].Here;
            if (wasHere[p] && !here && rival == Rival.Online) Gone(p);
            wasHere[p] = here;
            if (here) continue;
            if (homeward[p] && rival != Rival.Online) Welcome();
            homeward[p] = false;
        }
        if (visiting && !me.Here) { ReturnToMenu(""); return; } // so did we
        if (!visiting && !me.Here) me.Arrive();

        StepTable(dt);
        StepArcade(dt);
        StepPool(dt);
        StepToys(dt);
        party.StepDoor(dt);
        if (me.Tv >= 0) tvAt = me.Tv;
        WhoPlays();
        if (Online) { Attend(); TellRoom(dt); }
    }

    /// <summary>Which way their player pushes them, however the room is turned.</summary>
    Vector2 WalkFor(int p) { var way = Controls.LocalWalk(); return den != null ? den.Across(p, way) : way; }

    /// <summary>Whose picks count at our TV: those of the two with its controllers. And whether they're ready.</summary>
    void WhoPlays()
    {
        ballot.Red = 0;
        ballot.Blue = -1;
        if (rival != Rival.Online) { StepReady(); return; }
        int one = party.Ports[tvAt * 2], two = party.Ports[tvAt * 2 + 1];
        ballot.Red = one >= 0 ? one : Me;
        ballot.Blue = one >= 0 ? two : -1;
        StepReady();
    }

    /// <summary>The room on the screen, and whoever plays here in it.</summary>
    void StepDen(float dt)
    {
        if (den == null || !den.Shown) OpenDen();
        DenKeys();
        if (!InDen) return;
        for (int p = 0; p < Party.Most; p++) if (party.Guests[p].Here) den.Kids[p].Dress(worn[p]);
        if (doorWas <= 0f && party.Door > 0f) Sfx.PlayLocal(Sound.Creak, 0.5f, 1.15f);
        if (doorWas > 0f && party.Door <= 0f) Sfx.PlayLocal(Sound.Mallet, 0.35f, 0.7f);
        doorWas = party.Door;
        if (yardWas != party.Yard.Opens) Sfx.PlayLocal(Sound.Shove, 0.28f, party.Yard.Opens ? 1.5f : 1.15f); // the sliding one
        yardWas = party.Yard.Opens;
        if (cellarWas != party.Cellar.Opens) Sfx.PlayLocal(party.Cellar.Opens ? Sound.Creak : Sound.Mallet, 0.35f, party.Cellar.Opens ? 1.05f : 0.75f); // the basement's: it only starts to shut when nobody's in its way
        cellarWas = party.Cellar.Opens;

        Dimmed(dt);
        Bell(dt);
        StepDev();
        shot = Shoot();
        if (dimming >= 0 && !MayDim) dimming = -1;
        int seer = Seer();
        bool free = over == Over.None && phase != Phase.Connecting;
        if (shot == DenRoom.Shot.Room && seer < 0 && ArcadePlayer < 0 && free && dimming < 0) den.Swing(Controls.LocalSwing(!Arranges(Me, party.Guests[Me]) && !Pictured(Me, party.Guests[Me]) && !Folds(Me, party.Guests[Me]) && (party.Ladder.Open || party.Ladder.Down <= 0f))); // nor while the stairs fold up: it's still down from that
        if (free && den.Seer == Me) den.Look(Me, Controls.LocalGlance(!wheel[Me]));
        den.Me = Me;
        den.PoolAbove = poolFromAbove;
        den.Garage.Aiming = PoolTurn;
        den.Garage.Above = poolFromAbove;
        ShowGames();
        ShowKitchen();
        den.Trophies(profile.Record);
        den.Shop.Savings(profile.Savings.Cents);
        TuneTvs(dt);
        ShowAttic(dt);
        Outline();
        for (int i = 0; i < lampLight.Length; i++) lampLight[i] = dimmers[i].Light;
        den.Stock = Kept;
        den.Step(party, shot, tvAt, shot == DenRoom.Shot.Table ? TableEyes : shot == DenRoom.Shot.Shelf ? chooser : shot == DenRoom.Shot.Fridge ? cook : shot == DenRoom.Shot.Arcade ? party.Player : shot == DenRoom.Shot.Pool ? Me : dresser, seer, lampLight, dt);
        HeardAttic();
        if (den.Egg.Slammed) Sfx.PlayLocal(Sound.Mallet, 0.5f, 0.75f); // the bathroom's door
        StepCamera(dt);
        StepRehearsal(dt);
        TableHeard();
        if (Controls.MusicPressed() && !UI.Typing) Sfx.MusicOff = !Sfx.MusicOff;
        music.Play(TapeOn < DenTune.Count ? TapeOn : -1, shot == DenRoom.Shot.Tv || shot == DenRoom.Shot.Arcade ? 0.55f : 1f, dt);
        TvStep(dt);
    }

    float doorWas;
    bool yardWas, cellarWas;

    /// <summary>Our own controller is plugged in.</summary>
    bool LocalLinked => party.Guests[Me].Linked && party.Guests[Me].Tv == tvAt;

    /// <summary>They sit at a TV whose controllers are both taken, or at the table.</summary>
    bool LooksOn(Guest g) => g.Now == Doing.Seated && g.Clock > Guest.SettleTime + 0.2f && party.Port(g) < 0;

    static bool ComingIn(Guest g) => g.Now == Doing.Entering || g.Now == Doing.Greeting;

    DenRoom.Shot Shoot()
    {
        if (over == Over.Dev) return DenRoom.Shot.Room;
        if (party.Guests[Me].Now == Doing.Dressing) return DenRoom.Shot.Wardrobe;
        if (party.Guests[Me].Now == Doing.Unboxing) { dresser = Me; return DenRoom.Shot.Parcel; }
        if (party.Guests[Me].Now == Doing.Wormhole && party.Guests[Me].Clock > 0f && !ownEyes && Filming < 0) { dresser = Me; return DenRoom.Shot.Wormhole; } // through their own eyes it's best as it is
        if (over == Over.Shelf) return DenRoom.Shot.Shelf;
        if (over == Over.Fridge) return DenRoom.Shot.Fridge;
        if (over == Over.Door) return DenRoom.Shot.Door;
        if (over == Over.Arrange) return DenRoom.Shot.Arrange;
        if (over == Over.Track) return DenRoom.Shot.Track;
        if (TableEyes >= 0 && phase != Phase.Connecting) return DenRoom.Shot.Table;
        if (ArcadePlayer >= 0 && phase != Phase.Connecting) return DenRoom.Shot.Arcade;
        if (PoolPlayer >= 0 && phase != Phase.Connecting) return DenRoom.Shot.Pool;
        if (!LocalLinked || phase == Phase.Connecting || rival != Rival.Online && homeward[1]) return DenRoom.Shot.Room;
        foreach (var g in party.Guests) if (ComingIn(g)) return DenRoom.Shot.Room; // see who it is
        return DenRoom.Shot.Tv;
    }

    /// <summary>Whose own eyes the room is seen through, or -1: from outside. With the instant camera in their hand it's always like that.</summary>
    int Seer() => (ownEyes || Filming >= 0) && shot == DenRoom.Shot.Room && over != Over.Dev && !homeward[Me] && Gaze.Open(party.Guests[Me]) ? Me : -1;

    void SwapView()
    {
        ownEyes = !ownEyes;
        clickFor = 0f;
        PlayerPrefs.SetInt("denEyes", ownEyes ? 1 : 0);
        Sfx.PlayLocal(Sound.Click, 0.5f, ownEyes ? 1.2f : 1f);
    }

    /// <summary>The mouse turns our guest's head, so there's no cursor. But there is one for the bar at a lamp.</summary>
    bool LooksRound => InDen && over == Over.None && phase != Phase.Connecting && den != null && den.Seer == Me && dimming < 0;

    /// <summary>On the way out: up, to the door, and gone.</summary>
    static void Leave(Guest g)
    {
        if (g.Now == Doing.Reading) g.StandUp();
        else if (g.Now == Doing.Free || g.Now == Doing.Dressing || g.Now == Doing.Arcade || g.Now == Doing.Pool || g.Now == Doing.Walking && g.Goal != Use.Door) g.Go(Use.Door);
        else if (g.Down) g.StandUp();
    }

    // ------------------------------------------------------------------ keys and mouse in the room

    void DenKeys()
    {
        if (phase == Phase.Connecting) { if (Controls.EscapePressed()) ReturnToMenu(""); else FocusKeys(); return; }
        if (Controls.EscapePressed()) { EscapeInDen(); return; }
        if (over == Over.Shelf) { ShelfKeys(Time.unscaledDeltaTime); return; }
        if (over == Over.Fridge) { FridgeKeys(Time.unscaledDeltaTime); return; }
        if (over == Over.Catalogue) { CatalogueKeys(Time.unscaledDeltaTime); return; }
        if (over == Over.Album) { AlbumKeys(Time.unscaledDeltaTime); return; }
        if (over == Over.Tapes) { TapeKeys(Time.unscaledDeltaTime); return; }
        if (over == Over.Door) { DoorKeys(Time.unscaledDeltaTime); return; }
        if (over == Over.Arrange) { ArrangeKeys(Time.unscaledDeltaTime); return; }
        if (over == Over.Track) { TrackKeys(); return; }
        if (over == Over.Dev) { DevKeys(Time.unscaledDeltaTime); return; }
        if (over == Over.Pet && Controls.LocalAway()) { Show(Over.None); return; }
        if (over != Over.None) { if (!UI.Typing) FocusKeys(); return; }
        if (DevReady && Controls.DevPressed()) { OpenDev(); return; }
        if (shot == DenRoom.Shot.Room && Filming < 0 && Controls.ViewPressed()) SwapView(); // see CameraKeys
        if (DimKeys()) return;

        for (int p = 0; p < Party.Most; p++)
        {
            var g = party.Guests[p];
            if (!Mine(p) || !g.Here || homeward[p] || OnWheel(p)) continue;
            if (g.Now == Doing.Dressing) { WardrobeKeys(p); continue; }
            if (g.Lens != Lens.None) { CameraKeys(p, g); continue; }
            if (Pictured(p, g) && Controls.InfoPressed()) { OpenDoor(p); return; }
            if (Arranges(p, g) && Controls.InfoPressed()) { OpenArrange(p); return; }
            if (Folds(p, g) && Controls.InfoPressed()) { party.Ladder.Push(p, false); return; }
            if (g.Now == Doing.Reading) { if (g.Clock > 0.3f && Controls.LocalPressed(Controls.Action)) g.StandUp(); continue; } // not yet, or not any more
            if (g.Now == Doing.Arcade) { if (Controls.LocalAway()) g.Set(Doing.Free); continue; } // see StepArcade
            if (g.Now == Doing.Pool) { if (p == Me && shot == DenRoom.Shot.Pool) PoolKeys(g); continue; } // see StepPool
            if (shot == DenRoom.Shot.Tv) continue; // see TvStep
            if (g.Side >= 0 && g.Now == Doing.Seated && p == Me && Controls.SwapPressed()) { OpenShelf(p); return; }
            if (InGame(g)) { TableKeys(p, Time.unscaledDeltaTime); continue; }
            // Nobody there to play with: up on the stick or W calls one over.
            if (g.Side >= 0 && p == Me && MayCallBot && Controls.LocalPressed(Controls.Up)) { Invite(Rival.Bot); continue; }
            if (p == Me && Controls.DimPressed() && LampNear is var lamp && lamp >= 0) { OpenDim(lamp); return; }
            if (!Controls.LocalPressed(Controls.Action)) continue;
            if (g.Now == Doing.Linked || LooksOn(g)) g.StandUp();
            else if (g.Now == Doing.Greeting) g.Set(Doing.Free);
            else
            {
                var use = g.Near(party, out int seat);
                if (use != Use.None) Do(p, Really(use, p), seat);
                else if (ToyNear(p) is var toy && toy >= 0) { UseToy(p, toy); if (over != Over.None) return; }
            }
        }
        Pointing();
        TablePointing();
        TowerHands();
    }

    /// <summary>They stand at the fridge, and there's something on it.</summary>
    bool Pictured(int p, Guest g) => album.Door.Count > 0 && shot == DenRoom.Shot.Room && g.Now == Doing.Free && g.Near(party, out _) == Use.Fridge;

    /// <summary>They stand at the stairs to the attic, below or above, and could fold them up.</summary>
    bool Folds(int p, Guest g) => shot == DenRoom.Shot.Room && !homeward[p] && g.Folds(party);

    /// <summary>They're in our bedroom, and could move things about.</summary>
    bool Arranges(int p, Guest g) => OurBedroom && Mine(p) && shot == DenRoom.Shot.Room && g.Now == Doing.Free && Floor.InBedroom(g.At) && !homeward[p];

    /// <summary>Alone in our own room, with a seat for a bot.</summary>
    bool MayCallBot => rival == Rival.None && !Online && !homeward[1];

    void EscapeInDen()
    {
        if (UI.Typing) { UI.StopTyping(); return; }
        if (dimming >= 0) { dimming = -1; return; }
        if (tvSpeller >= 0) { tvSpeller = -1; return; }
        if (lugged >= 0 && over == Over.None) { lugged = -1; return; }
        if (over == Over.Shelf && dealing >= 0) { CloseList(); return; }
        if (over == Over.Catalogue) { if (sealedFor < 0f) CloseCatalogue(); return; }
        if (over == Over.Album) { if (opened != null) CloseUp(); else CloseAlbum(); return; }
        if (over == Over.Tapes) { CloseTapes(); return; }
        if (over == Over.Door) { LeaveDoor(); return; }
        if (over == Over.Arrange) { if (held != null) PutBack(); else CloseArrange(); return; }
        if (over == Over.Track) { CloseTrack(); return; }
        if (over == Over.Dev) { CloseDev(); return; }
        if (over != Over.None) { Show(over == Over.Settings && settingsFrom == Over.Menu ? Over.Menu : Over.None); return; }
        for (int p = 0; p < Party.Most; p++) if (Mine(p) && party.Guests[p].Now == Doing.Dressing) { CloseWardrobe(p); return; }
        if (ArcadePlayer >= 0) { party.Guests[ArcadePlayer].Set(Doing.Free); return; }
        if (PoolPlayer >= 0) { party.Guests[Me].Set(Doing.Free); return; }
        if (Filming >= 0) { party.Guests[Filming].Lens = Lens.None; return; }
        if (shot == DenRoom.Shot.Tv || shot == DenRoom.Shot.Table) { party.Guests[Me].StandUp(); return; }
        Show(Over.Menu);
    }

    /// <summary>What a guest does with something in the room. Seats, the wardrobe, the arcade, the catalogue and the door are walked to first.</summary>
    void Do(int p, Use what, int seat)
    {
        var g = party.Guests[p];
        clickFor = p == Me ? 0f : clickFor;
        switch (what)
        {
            case Use.Seat: g.Go(what, seat); break;
            case Use.Wardrobe: if (!party.Dressing(g)) g.Go(what); break;
            case Use.Arcade: if (!party.AtArcade(g)) g.Go(what); break;
            case Use.Pool: if (PoolTable.Free(party, g) >= 0) g.Go(what); break;
            case Use.Catalogue: if (!party.Reading(g)) g.Go(what); break;
            case Use.Mail: case Use.Parcel: case Use.Climb: g.Go(what); break;
            case Use.Shelf: OpenShelf(p); break;
            case Use.Fridge: OpenFridge(p); break;
            case Use.Camera: TakeCamera(p); break;
            case Use.Album: OpenAlbum(p); break;
            case Use.Lights: Flick(seat); break;
            case Use.Boombox: OpenTapes(p); break;
            case Use.Phone: Show(Over.Phone); break;
            case Use.Yard: party.Yard.Push(p, !party.Yard.Open); break;
            case Use.Cellar: party.Cellar.Push(p, !party.Cellar.Open); break;
            case Use.Attic: party.Ladder.Push(p, !party.Ladder.Open); break;
            case Use.Trophy: AtTrophy(seat); break;
            case Use.Door:
                if (p > 0) g.Go(what);
                else Show(Over.Menu);
                break;
        }
    }

    /// <summary>What you hear and see of the switches, whoever is at them.</summary>
    void Dimmed(float dt)
    {
        for (int i = 0; i < dimmers.Length; i++)
        {
            float now = dimmers[i].Light, was = dimWas[i];
            dimShown[i] = Mathf.Max(0f, dimShown[i] - dt);
            if (was >= 0f && now != was)
            {
                dimShown[i] = 1.3f;
                if (now == 0f || was == 0f) Sfx.PlayLocal(Sound.Click, 0.9f, now == 0f ? 0.6f : 0.75f);
                else Sfx.PlayLocal(Sound.Click, 0.25f, 1f + now * 0.5f);
            }
            dimWas[i] = now;
        }
    }

    /// <summary>What has a golden line round it: what Action does from where our guest stands, and what the mouse is on. Only we see ours.</summary>
    void Outline()
    {
        var g = party.Guests[Me];
        bool may = shot == DenRoom.Shot.Room && over == Over.None && phase != Phase.Connecting && !Films(Me), stands = may && g.Here && !homeward[Me] && !InGame(g) && !g.Linked && !LooksOn(g);
        int seat = -1;
        var near = stands ? Really(g.Near(party, out seat), Me) : Use.None;
        den.Outline(0, near, seat, stands && near == Use.None ? ToyNear(Me) : -1);
        den.Outline(1, may ? pointed : Use.None, pointedSeat, may && pointed == Use.None ? pointedToy : -1);
    }

    /// <summary>The mouse: click on something to go and use it, on a lamp or its switch to turn it on or off from where you are, on the floor to go there, on the TV to play. Through their own eyes it's only ever what's within reach, the same as for Action, wherever they look.</summary>
    void Pointing()
    {
        pointed = Use.None; pointedToy = -1;
        if (shot != DenRoom.Shot.Room || OnWheel(Me) || !Controls.LocalPointer(out var pos, clicks)) return;
        var g = party.Guests[Me];
        if (g.Lens != Lens.None) return; // see CameraKeys
        bool own = den.Seer == Me;
        if (own && (g.Down || g.Now == Doing.Arcade || g.Now == Doing.Pool)) return; // they're looking round, and Action gets them up, or the arcade has all their attention
        var pixel = new Vector2(pos.x * Screen.height + Screen.width * 0.5f, (pos.y + 0.5f) * Screen.height);
        var top = new Vector2(pixel.x, Screen.height - pixel.y);
        if (!own && (MenuButton.Contains(top / UI.Scale) || ViewButton.Contains(top / UI.Scale) || nookButton.Contains(top / UI.Scale) || kitchenButton.Contains(top / UI.Scale) || garageButton.Contains(top / UI.Scale) || cellarButton.Contains(top / UI.Scale) || closetButton.Contains(top / UI.Scale) || arrangeButton.Contains(top / UI.Scale) || DevReady && DevButton.Contains(top / UI.Scale))) return;
        if (own) { if (!homeward[Me]) { pointed = Really(g.Near(party, out pointedSeat), Me); pointedToy = ToyNear(Me); } }
        else PointAt(g, pixel, top);

        bool click = false;
        foreach (var e in clicks) click |= e.Down;
        if (InGame(g)) return;
        if (LampUnder is var lamp && lamp >= 0)
        {
            if (Controls.DimClicked()) { if (lamp != dimmed) OpenDim(lamp); return; }
            if (click) { Flick(lamp); return; }
        }
        if (!click) return;
        if (g.Now == Doing.Linked || LooksOn(g)) { g.StandUp(); return; }
        if (g.Now != Doing.Free && g.Now != Doing.Walking && g.Now != Doing.Greeting) return;
        clickToy = -1;
        if (pointedToy >= 0)
        {
            g.Set(Doing.Free); g.Seat = -1;
            clickToy = pointedToy; clickUse = Use.None; clickFor = 9f;
            clickTo = Floor.Clear(Bedroom.All[Bedroom.Where(clickToy)].At);
            return;
        }
        if (own && pointed == Use.None) return;
        if (!den.Click(pixel, out var floor, out int tv) && pointed == Use.None) return;
        if (tv >= 0 && pointed == Use.None) { pointed = Use.Seat; pointedSeat = party.Pick(g, tv); if (pointedSeat < 0) return; }
        if (pointed == Use.None) { g.Set(Doing.Free); g.Seat = -1; clickTo = Floor.Clear(floor); clickFor = 9f; return; }
        // Whatever isn't walked to by itself is reached on foot first.
        if (pointed == Use.Seat || pointed == Use.Wardrobe || pointed == Use.Arcade || pointed == Use.Pool || pointed == Use.Catalogue || pointed == Use.Climb) { g.Set(Doing.Free); Do(Me, pointed, pointedSeat); return; }
        if (pointed == Use.Shelf) { ToShelf(g); return; }
        if (pointed == Use.Fridge) { ToFridge(g); return; }
        foreach (var s in Floor.Spots)
        {
            if (Really(s.What, Me) != pointed || pointed == Use.Yard && Floor.InYard(s.From) != Floor.InYard(g.At) || pointed == Use.Cellar && Floor.Below(s.From) != Floor.Below(g.At) || Elsewhere(s, g) || pointed == Use.Trophy && s.Nth != pointedSeat) continue; // a door from the side they're on
            g.Set(Doing.Free); g.Seat = -1; clickTo = s.From; clickFor = 9f; clickUse = pointed; clickSeat = pointedSeat;
            return;
        }
    }

    /// <summary>From outside: finds what the mouse is on.</summary>
    void PointAt(Guest g, Vector2 pixel, Vector2 top)
    {
        float least = 62f * UI.Scale;
        bool Nearer(Use what, int seat)
        {
            Vector3 handle = Handle(what, seat);
            if (!den.Find(handle, out var at) || (at - top).magnitude >= least || !(what == Use.Lights ? den.Sees((Lamp)seat, handle) : den.Sees(handle))) return false;
            least = (at - top).magnitude;
            return true;
        }
        for (int i = 0; i < Floor.Seats.Length; i++) if (!party.Taken(i, g) && Nearer(Use.Seat, i)) { pointed = Use.Seat; pointedSeat = i; }
        foreach (var s in Floor.Spots) if (!(s.What == Use.Arcade && (!Floor.HasArcade || party.AtArcade(g)) || s.What == Use.Pool && PoolTable.Free(party, g) < 0 || s.What == Use.Fridge && party.AtFridge(g) || s.What == Use.Catalogue && party.Reading(g) || s.What == Use.Camera && party.Snapping(g) || Elsewhere(s, g)) && (s.What == Use.Lights ? (int)s.Lamp : s.What == Use.Trophy ? s.Nth : -1) is var which && Nearer(s.What, which)) { pointed = Really(s.What, Me); pointedSeat = which; }
        // The sliding door is a large one: anywhere on the half that moves will do. From the other rooms there's a wall in between.
        if (pointed == Use.None && !(Floor.InNook(g.At) || Floor.InKitchen(g.At) || Floor.InHall(g.At) || Floor.InBedroom(g.At) || Floor.InGarage(g.At) || Floor.InAttic(g.At) || Floor.Below(g.At)) && DenYard.Under(den.Through(pixel), party, out var glass) && den.Sees(glass)) { pointed = Use.Yard; pointedSeat = -1; }
        if (pointed == Use.None && den.AtBedroom) pointedToy = den.Nest.Under(den.Through(pixel), Usable);
    }

    /// <summary>The attic and the garage under it each have their own things, and the hatch is either to be opened, or to be shut or climbed.</summary>
    static bool Elsewhere(in Spot s, Guest g) => Floor.InAttic(s.From) != Floor.InAttic(g.At) || s.What == Use.Attic && s.Nth != (party.Ladder.Open ? 1 : 0) || s.What == Use.Climb && !party.Ladder.Open && !Floor.InAttic(g.At);

    readonly List<PointerEvent> clicks = new List<PointerEvent>();
    Use clickUse; int clickSeat;
    int pointedToy = -1, clickToy = -1; // pieces in the bedroom
    Rect arrangeButton;

    /// <summary>Walks to where player 1 clicked, until they touch a key.</summary>
    Vector2 Strolling(Guest g, Vector2 stick, float dt)
    {
        if (clickFor <= 0f) { clickUse = Use.None; clickToy = -1; return stick; }
        clickFor -= dt;
        if (stick.sqrMagnitude > 0.05f || g.Now != Doing.Free) { clickFor = 0f; return stick; }
        Vector2 way = Floor.From(g.At, clickTo) - g.At;
        if (clickToy >= 0 && Bedroom.Where(clickToy) is var there && (there < 0 || Bedroom.All[there].Placed.Off(g.At) < 0.45f || way.magnitude < 0.10f))
        {
            int toy = clickToy;
            clickFor = 0f; clickToy = -1;
            UseToy(Me, toy);
            return Vector2.zero;
        }
        if (way.magnitude < (clickUse == Use.None ? 0.10f : 0.35f))
        {
            clickFor = 0f;
            if (clickUse != Use.None) Do(Me, clickUse, clickUse == Use.Trophy ? clickSeat : -1);
            return Vector2.zero;
        }
        party.Yard.For(Me, g.At, clickTo); party.Cellar.For(Me, g.At, clickTo);
        Vector2 next = Floor.Way(g.At, clickTo, party.Ladder.Blocks); // round what's in between
        return next == clickTo ? way.normalized * Mathf.Clamp(way.magnitude * 3f, 0.35f, 1f) : (Floor.From(g.At, next) - g.At).normalized;
    }

    /// <summary>Where a thing's label goes, and where to click it.</summary>
    Vector3 Handle(Use what, int seat)
    {
        switch (what)
        {
            case Use.Seat:
                var s = Floor.Seats[seat];
                return new Vector3(s.At.x, Floor.Step(s.At.x, s.At.y) + (s.Kind == Rest.Couch ? 0.68f : s.Kind == Rest.Beanbag ? 0.5f : s.Kind == Rest.Stool ? 0.42f : s.Kind == Rest.Bar ? Floor.BarHeight + 0.06f : 0.12f), s.At.y);
            case Use.Wardrobe: return Floor.ClosetKnob;
            case Use.Phone: { var table = Floor.Thing("SofaTable"); return On("SofaTable", new Vector3(table.At.x, 0.90f, table.At.y)); }
            case Use.Boombox: return On("Shelf", new Vector3(4.32f, 1.00f, -1.92f));
            case Use.Shelf: return new Vector3(Floor.ShelfX, Floor.NookUp + 1.22f, Floor.BoxOut);
            case Use.Fridge: return Floor.ByCounter(new Vector3(Floor.FridgeX, 1.20f, Floor.FridgeFront));
            case Use.Lights: return seat <= (int)Lamp.Table ? On(seat == (int)Lamp.Floor ? "FloorLamp" : "SofaTable", Floor.Switches[seat]) : Floor.Switches[seat];
            case Use.Camera: return Floor.LedgeCam + new Vector3(0f, 0.10f, 0f);
            case Use.Album: return Floor.LedgeBook + new Vector3(0f, 0.10f, 0f);
            case Use.Arcade: return Floor.ArcadeGlass;
            case Use.Pool: return Pool.On(0f, 0f, 0.05f);
            case Use.Catalogue: return new Vector3(Floor.Thing("Catalogue").At.x, Floor.KitchenTop + 0.06f, Floor.Thing("Catalogue").At.y);
            case Use.Mail: return Floor.MailSlot;
            case Use.Yard: return new Vector3(Floor.YardWall, 1.03f, Floor.YardZ - Floor.YardWide / 2f + 0.05f + party.Yard.Off); // its grip
            case Use.Cellar:
                // Its knob, and once it's open the way through, on whichever side we are.
                float side = Floor.Below(party.Guests[Me].At) ? -0.12f : 0.12f;
                return new Vector3(Mathf.Lerp(CellarDoor.Hinge.x - CellarDoor.Leaf + 0.05f, Floor.CellarDoor, party.Cellar.Slid), 0.95f, Floor.CellarLine + side);
            case Use.Attic: return den.Attic.Cord.localPosition + Vector3.down * 0.60f;
            case Use.Climb: return Floor.InAttic(party.Guests[Me].At) ? new Vector3((Floor.LoftLeft + Floor.LoftRight) / 2f, Floor.AtticUp + 0.15f, Floor.LoftZ) : Ladder.Rung(3);
            case Use.Trophy: return Floor.StandAt(seat) + Vector3.up * (seat == Floor.Stands - 1 ? 0.80f : 0.18f);
            default: return new Vector3(Floor.DoorX, 1.25f, 2.5f);
        }
    }

    // ------------------------------------------------------------------ what you hear

    readonly Doing[] lastDoing = new Doing[Party.Most];
    readonly float[] lastClock = new float[Party.Most], lastSteps = new float[Party.Most];

    void Heard(int p, Guest g)
    {
        var was = lastDoing[p];
        float clock = lastClock[p], steps = lastSteps[p];
        lastDoing[p] = g.Now; lastClock[p] = g.Clock; lastSteps[p] = g.Steps;
        if (!g.Here || !InDen) return;
        bool Passed(Doing now, float at) => g.Now == now && g.Clock >= at && (was != now || clock < at);
        if (Passed(Doing.Dressing, 0f) && Mine(p)) OpenWardrobe(p);
        if (Passed(Doing.Dressing, 0f)) Sfx.PlayLocal(Sound.Creak, 0.3f, 1.5f); // the closet's door
        if (was == Doing.Dressing && g.Now != Doing.Dressing) Sfx.PlayLocal(Sound.Shove, 0.3f, 1.5f);
        if (Passed(Doing.Free, 0f) && was == Doing.Walking && g.Goal == Use.Shelf && Mine(p) && over == Over.None && g.Near(party, out _) == Use.Shelf) OpenShelf(p); // that's what they went there for
        if (Passed(Doing.Free, 0f) && was == Doing.Walking && g.Goal == Use.Fridge && Mine(p) && over == Over.None && g.Near(party, out _) == Use.Fridge) OpenFridge(p);
        HeardEating(p, g, Passed);
        if (Passed(Doing.Entering, 0f)) Sfx.PlayLocal(Sound.Mallet, 0.5f, 1.5f); // knock, knock
        if (Passed(Doing.Entering, 0.22f)) Sfx.PlayLocal(Sound.Mallet, 0.5f, 1.55f);
        if (Passed(Doing.Greeting, 0f)) Greet(p);
        if (Passed(Doing.Sitting, 0f) && Mine(p)) den?.Straighten(); // from here on it's about the game in front of them
        if (Passed(Doing.Sitting, 0.35f)) Sfx.PlayLocal(Sound.Land, 0.35f, Floor.Seats[g.Seat].Kind == Rest.Floor ? 1.2f : 0.7f);
        if (Passed(Doing.Unpacking, Guest.Draws)) Sfx.PlayLocal(Sound.Bolt, 0.3f, 1.3f);
        if (Passed(Doing.Unpacking, Guest.Lands)) Sfx.PlayLocal(Sound.Empty, 0.8f, 0.8f);
        if (Passed(Doing.Linked, 0f) && was == Doing.Unpacking) Sfx.PlayLocal(Sound.Ding, 0.45f, 1f + 0.25f * Mathf.Max(0, party.Port(g)));
        if (Passed(Doing.Packing, 0f)) Sfx.PlayLocal(Sound.Empty, 0.6f, 1.1f);
        MailHeard(p, Passed);
        if (g.Climbs && g.Now == was && StairAt(g.Clock) != StairAt(clock)) Sfx.PlayLocal(Sound.Land, 0.22f * ByHatch, 1.15f + 0.1f * (StairAt(g.Clock) % 2));
        const float stride = 0.51f;
        if (g.Pace > 0.3f && (int)(g.Steps / stride) != (int)(steps / stride)) Sfx.PlayLocal(Sound.Land, Treehouse.In(g.At) ? 0.16f : 0.10f, (Treehouse.In(g.At) ? 1.1f : 1.5f) + 0.2f * ((int)(g.Steps / stride) % 2)); // hollow, on its boards
    }

    /// <summary>Which of the stairs to the attic they're on by then.</summary>
    static int StairAt(float clock) => Mathf.FloorToInt(Mathf.Clamp01((clock - Ladder.StepsOn) / (Ladder.StepsOff - Ladder.StepsOn)) * Ladder.Rungs);

    // ------------------------------------------------------------------ the match

    /// <summary>Why a match can't start yet, or null. Two players have to have picked the very same games.</summary>
    string WhyNot()
    {
        Guest one = party.Guests[0], two = party.Guests[1];
        switch (rival)
        {
            case Rival.None: return "Who are you playing against?";
            case Rival.Bot: if (homeward[1]) return "One moment"; break;
            case Rival.Online:
                if (party.Count < 2) return "Waiting for a friend to join";
                if (ballot.Blue < 0) return "There's a controller free for a friend";
                int other = ballot.Other(Me);
                if (!party.Guests[other].Linked) return $"Player {other + 1} is plugging in";
                break;
        }
        if (ballot.Two && ballot.Picks[ballot.Blue].Empty) return $"Player {ballot.Blue + 1} hasn't picked a game";
        if (ballot.Picks[ballot.Red].Empty) return ballot.Two ? $"Player {ballot.Red + 1} hasn't picked a game" : "Pick at least one game";
        int apart = ballot.Apart.Count;
        return apart > 0 ? $"{apart} game{(apart == 1 ? "" : "s")} apart: pick the same ones" : null;
    }

    /// <summary>What a match at our TV goes to: that's up to whoever has the first controller.</summary>
    int FirstTo(int p) => Mine(p) ? winScore : firstTo[p];
    /// <summary>Whether the Handoff may turn up in it: that's up to them too.</summary>
    bool Wildcards(int p) => Mine(p) ? wildcards : wildcardsOf[p];

    /// <summary>Everybody is ready, and this is the first player's machine: see StepReady.</summary>
    void Begin()
    {
        rotation.Clear();
        for (int i = 0; i < ScenarioTypes.Length; i++) if (ballot.Both.Has(i)) rotation.Add(ScenarioTypes[i]);
        deck.Clear();
        Bot.Active = rival == Rival.Bot;
        Bot.Skill = difficulty / 2f;
        Bot.Clear();
        if (Online) RunMatch(ballot.Blue);
        StartMatch();
    }

    /// <summary>Walks out of a match, back into the room. Nobody hangs up, and whoever only watched gets up too.</summary>
    void LeaveMatch()
    {
        var me = party.Guests[Me];
        if (IsClient) { left = me.View; leftMatch = entered; }
        if (NetSession.Watching) me.StandUp();
        BackToRoom();
    }

    Phase tallied;

    /// <summary>Notes who won, for the wardrobe, and pays them. On every machine for whoever plays at it.</summary>
    void Tally()
    {
        if (phase == tallied) return;
        var was = tallied;
        tallied = phase;
        // Red and blue, by their numbers in the room. Whoever only watches has nothing to win.
        bool Plays(int side) => !Online ? side == 0 : !NetSession.Watching && Make.Seats[side] == Me;
        if (phase == Phase.FaceOff) made[0] = made[1] = 0;
        for (int side = 0; side < 2 && phase == Phase.Result; side++) if (Plays(side)) Paid(side, profile);
        if (phase == Phase.Result && hudScenario is Handoff handoff)
        {
            var deal = handoff.Deal;
            for (int side = 0; side < 2; side++)
            {
                if (!deal.Trusted) party.Guests[Make.Seats[side]].Sold = !deal.Sides[side].Full;
                else if (Plays(side)) profile.Record.Trusts++;
            }
        }
        else if (phase == Phase.Result && lastResult >= 0 && hudScenario != null)
        {
            string game = hudScenario.GetType().Name;
            for (int side = 0; side < 2; side++) if (Plays(side)) profile.Record.Round(game, side == lastResult);
        }
        else if (phase == Phase.MatchOver && was < Phase.MatchOver && was > Phase.Connecting)
        {
            int champ = Scores[0] > Scores[1] ? 0 : 1;
            for (int side = 0; side < 2; side++)
            {
                party.Guests[Make.Seats[side]].Mood = side == champ ? 3.5f : -2.5f;
                if (!Plays(side)) continue;
                profile.Record.Match(side == champ, Bot.Active && difficulty == 2, Online && !Bot.Active);
                PaidOut(side, side == champ, profile);
            }
        }
        else if (!InDen) return;
        Unlocked(Me, profile);
    }

    /// <summary>Saves a record, and says what's new in the wardrobe, on the shelf and for the boombox.</summary>
    void Unlocked(int p, Profile of)
    {
        if (of.Record.Save() == of.Before.Save()) return;
        if (phase == Phase.MatchOver || InDen || Wild)
        {
            foreach (var (wear, i) in Locker.New(of.Before, of.Record)) Toast(Locker.All(wear)[i].Name, "New in the wardrobe: " + Locker.Titles[(int)wear].ToLower(), Tint(p));
            foreach (var cup in Locker.Cups) if (of.Record.Has(cup) && !of.Before.Has(cup)) Toast(cup.Name, "A cup for the shelf", Pixel.Gold);
            foreach (int wins in Trophies.Wins) if (of.Record.Online >= wins && of.Before.Online < wins) Toast("Something new in the attic", WinsOnline(wins) + ": it's over the garage", Pixel.Gold);
            NewTapes(of);
            of.Before = Record.Load(of.Record.Save());
        }
        of.SaveRecord();
    }
}
