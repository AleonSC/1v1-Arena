using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Siege.Sim;
using UnityEngine;

/// <summary>
/// Online play over Steam (see SteamLine), or over the local network, Tailscale or any other VPN: there it's direct TCP to whoever's living room it is. Up to four people, each at a machine
/// of their own; the room's owner has a line to every one of them, and passes on what isn't meant for them alone.
///
/// Besides the hello (see Link), three kinds of message travel (see Mail): what everybody is up to in the room (GameManager.Lobby.cs), and for every match its
/// snapshots and its second player's buttons. Two matches can run at once, one per console. Each is run by the machine of its
/// first player, whoever that is: it plays the real game (Player 1 = its own keyboard, Player 2 = remote input) and streams
/// snapshots of the screen's contents at 30 Hz. Player 2's machine sends only its buttons and renders what it gets (see
/// Mirror). So does the machine of anybody who watches, except that it has no buttons to send.
///
/// Without Steam it needs no accounts, relays or packages: friends on the same network find the room by themselves (see Nearby), others
/// connect to the owner's Tailscale IP or MagicDNS name on port 7777.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class NetSession : MonoBehaviour
{
    public enum Role { Offline, Host, Client }
    public const int Port = 7777, Most = Den.Sim.Party.Most, Nobody = 255;
    const float SnapshotInterval = 1f / 30f, InputHeartbeat = 0.1f;

    public static NetSession Instance { get; private set; }

    /// <summary>Who runs the game: Host if it's us, Client if we play or watch on somebody else's machine. In the living room, whose room it is.</summary>
    public static Role Mode => Instance != null ? Instance.mode : Role.Offline;
    /// <summary>Whose living room it is: Host if it's ours, Client if we're visiting.</summary>
    public static Role Line => Instance != null ? Instance.line : Role.Offline;
    /// <summary>We're looking on: Mode is Client, but neither player is us.</summary>
    public static bool Watching => Instance != null && Instance.watching;
    /// <summary>Whose eyes this machine sees through: a client's own player, or the one a spectator has chosen.</summary>
    public static int Eyes => Instance != null ? Instance.eyes : 0;

    Role line, mode;
    bool watching;
    int eyes;
    TcpListener listener;
    RoomSign sign;
    PacketStream calling; // Client: Steam is still putting us through
    /// <summary>Host: a line to each visitor, by their number in the room. Client: links[0] is the one to the host.</summary>
    readonly Link[] links = new Link[Most];
    readonly object linkGate = new object();
    volatile bool over; // we've hung up. The threads may still be busy with a line: whatever they get after this is hung up on as well
    Link To(int who) { lock (linkGate) return links[who]; }

    /// <summary>Our own number in the room: 0 for its owner, and until the owner has told us.</summary>
    public int Me;
    /// <summary>Host: whose match each of us is in or watches, by number, or -1. It decides where their messages go.</summary>
    public readonly int[] Views = { -1, -1, -1, -1 };
    int other = -1; // Host of a match: who plays against us. Client: whose machine runs it
    byte match;     // the number of that match, so that nothing left over from the last one gets in

    public string Status { get; private set; } = "";
    volatile string threadStatus;
    volatile bool clientFailed;

    /// <summary>Whether someone is on the line. Client: 0 is the host.</summary>
    public bool Open(int who) { var l = To(who); return l != null && l.IsOpen; }
    /// <summary>For how many seconds nothing has come down an open line. Whoever is there says something every second at least.</summary>
    public float Quiet(int who) { var l = To(who); return l != null && l.IsOpen ? l.Quiet : 0f; }
    /// <summary>Host: friends on the same network see our room without having to type anything.</summary>
    public bool Findable => sign != null;
    /// <summary>Client: the connection attempt failed, or we weren't let in.</summary>
    public bool ConnectFailed => clientFailed;
    /// <summary>Client: we got through, but the line has gone since.</summary>
    public bool Lost { get { var l = line == Role.Client ? To(0) : null; return l != null && !l.IsOpen; } }
    /// <summary>Host: the number of a player whose match is waiting for them. The next one through the door gets it. 0: nobody's.</summary>
    public volatile int Missing;
    /// <summary>Host of a match: Player 2 is there. Without them it stands still.</summary>
    public bool PeerConnected;
    /// <summary>Client: a snapshot of this match has arrived.</summary>
    public bool ReceivedSnapshot { get; private set; }

    // ------------------------------------------------------------- lifecycle

    public static NetSession StartHost()
    {
        var s = Create(Role.Host);
        s.BeginHost();
        return s;
    }

    /// <summary>name: what to call them on the screen, if it's not by their address.</summary>
    public static NetSession StartClient(string address, string name = null)
    {
        var s = Create(Role.Client);
        s.BeginClient(address.Trim(), name ?? address.Trim());
        return s;
    }

    /// <summary>To a friend's room over Steam.</summary>
    public static NetSession StartClient(ulong friend, string name)
    {
        var s = Create(Role.Client);
        s.BeginClient(friend, name);
        return s;
    }

    public static void Stop()
    {
        if (Instance == null) return;
        var s = Instance;
        Instance = null;
        s.Shutdown();
        Destroy(s.gameObject);
    }

    static NetSession Create(Role r)
    {
        Stop();
        Link.Version = Version;
        var go = new GameObject("NetSession");
        var s = go.AddComponent<NetSession>();
        s.line = s.mode = r;
        Instance = s;
        return s;
    }

    /// <summary>
    /// Add one whenever two machines would take the same message differently: a new field, another order, a game that packs its
    /// HudData in a new way, or other rules in a fight that both play out (Square Up). What can be counted needs no help: the lists of games and tapes and the sizes of the messages are in Fingerprint.
    /// </summary>
    const int Format = 66;

    /// <summary>Tells versions of the game apart. Two that differ in this don't connect.</summary>
    public static ulong Version => version != 0 ? version : version = Fingerprint();
    static ulong version;

    static ulong Fingerprint()
    {
        string all = Format + "/" + InputSize + "/" + GameManager.PersonSize + "/" + GameManager.Games + "/" + Den.DenTune.Count;
        ulong hash = 14695981039346656037; // FNV-1a
        foreach (char c in all) hash = unchecked((hash ^ c) * 1099511628211);
        return hash;
    }

    void Shutdown()
    {
        try { listener?.Stop(); } catch { }
        listener = null;
        sign?.Close();
        sign = null;
        calling?.Close();
        calling = null;
        if (line == Role.Host) SteamLine.CloseRoom();
        lock (linkGate)
        {
            over = true;
            for (int i = 0; i < Most; i++) { links[i]?.Close(); links[i] = null; }
        }
    }

    void OnDestroy()
    {
        Shutdown();
        if (Instance == this) Instance = null;
    }

    void OnApplicationQuit() => Shutdown();

    // ------------------------------------------------------------- host

    void BeginHost()
    {
        try
        {
            try { listener = TcpListener.Create(Port); } // dual-stack: accepts IPv4 and IPv6 (Tailscale gives both)
            catch (SocketException e) when (e.SocketErrorCode == SocketError.AddressFamilyNotSupported) { listener = new TcpListener(IPAddress.Any, Port); } // IPv6 is switched off here
            listener.Start();
            Status = "Hosting on port " + Port;
        }
        catch (Exception e)
        {
            Status = "Could not open port " + Port + ": " + e.Message;
            return;
        }
        new Thread(AcceptLoop) { IsBackground = true, Name = "Accept" }.Start();
        try { sign = new RoomSign(Port, Version, SystemInfo.deviceName, Most, Here); }
        catch { } // something else has that port: they can still type our address
    }

    /// <summary>How many are in our room, us included.</summary>
    int Here()
    {
        int n = 1;
        lock (linkGate) for (int i = 1; i < Most; i++) if (links[i] != null && links[i].IsOpen) n++;
        return n;
    }

    void AcceptLoop()
    {
        while (true)
        {
            TcpClient client;
            try { client = listener.AcceptTcpClient(); }
            catch { return; } // listener stopped
            try
            {
                if (LetIn(passOn => new Link(client, passOn))) continue;
                if (over) client.Close();
                else Link.TurnAway(client, Full);
            }
            catch { client.Close(); } // gone again already
        }
    }

    static Letter Full => new Letter { Kind = Mail.Room, From = Nobody, Body = new byte[0] };

    /// <summary>Host: a line for whoever is at the door. False if the room is full, or closed.</summary>
    bool LetIn(Func<Action<Letter>, Link> answer)
    {
        lock (linkGate)
        {
            if (over) return false;
            int free = 0, first = Missing;
            if (first > 0 && (links[first] == null || !links[first].IsOpen)) free = first;
            for (int i = 1; i < Most && free == 0; i++) if (links[i] == null || !links[i].IsOpen) free = i;
            if (free != 0) links[free] = answer(letter => PassOn(free, letter));
            return free != 0;
        }
    }

    /// <summary>Host: a Steam friend is at the door.</summary>
    void LetIn(PacketStream wire)
    {
        if (!LetIn(passOn => new Link(wire, passOn))) Link.TurnAway(wire, Full);
    }

    float steamTimer;

    /// <summary>Host: keeps the room open to Steam friends, also if Steam is only started later on.</summary>
    void OpenToSteam()
    {
        steamTimer -= Time.unscaledDeltaTime;
        if (steamTimer > 0f) return;
        steamTimer = 0.5f;
        SteamLine.OpenRoom(new OpenRoom { Id = sign != null ? sign.Id : 0, Version = Version, Here = Here(), Most = Most }, LetIn);
    }

    /// <summary>Host, on a reader's thread: a match between two visitors, or one they watch, goes through us.</summary>
    void PassOn(int from, Letter letter)
    {
        if (letter.Kind == Mail.Room || letter.From != from) return;
        for (int to = 1; to < Most; to++)
        {
            // Snapshots go to whoever is in the sender's match, buttons to whose match the sender is in.
            if (to == from || (letter.Kind == Mail.Snapshot ? Views[to] != from : Views[from] != to)) continue;
            var l = To(to);
            if (l != null && l.IsOpen) l.Send(letter);
        }
    }

    // ------------------------------------------------------------- the room

    /// <summary>Tells someone how things stand. The host tells each visitor, a visitor only the host (0).</summary>
    public void SendRoom(int to, byte[] body)
    {
        var l = To(to);
        if (l != null && l.IsOpen) l.Send(new Letter { Kind = Mail.Room, From = (byte)Me, Match = (byte)to, Body = body });
    }

    /// <summary>What someone last said about the room, if it's new. Client: only 0 says anything, and to: who they think we are.</summary>
    public bool HearRoom(int from, out byte[] body, out int to)
    {
        body = null;
        to = 0;
        var l = To(from);
        if (l == null) return false;
        if (l.Strange) { Fail("The other machine is running a different version of the game."); return false; }
        if (!l.TryTake(Mail.Room, out var letter)) return false;
        if (letter.From == Nobody) { Fail($"That room is full: {Most} is the most it takes."); return false; }
        body = letter.Body;
        to = letter.Match;
        return true;
    }

    void Fail(string why)
    {
        if (line != Role.Client) return; // a host doesn't mind strangers
        Status = why;
        clientFailed = true;
    }

    // ------------------------------------------------------------- a match

    /// <summary>We run a match against someone.</summary>
    public void Run(int against, byte number)
    {
        mode = Role.Host;
        other = against;
        match = number;
        watching = false;
        eyes = 0;
        snapshotTimer = 0f;
        ResetRemote();
        Sfx.Forget();
    }

    /// <summary>We play in a match on someone's machine, or watch it.</summary>
    public void Follow(int host, byte number, bool watch)
    {
        mode = Role.Client;
        other = host;
        match = number;
        watching = watch;
        eyes = 1;
        haveAck = ReceivedSnapshot = false;
        lastPacket = null;
        inputDirty = true;
        orderCount = 0; // the host counts from there
        mirror?.Clear();
        if (mirror == null) mirror = new Mirror(transform);
    }

    /// <summary>Back in the living room.</summary>
    public void Rest()
    {
        mode = line;
        other = -1;
        watching = PeerConnected = Watched = false;
        eyes = line == Role.Client ? 1 : 0;
        mirror?.Clear();
        ResetRemote();
    }

    /// <summary>Spectators: through the other player's eyes. The picture is made anew with the next snapshot.</summary>
    public void SwapEyes()
    {
        if (!watching) return;
        eyes = 1 - eyes;
        haveAck = false;
        mirror?.Clear();
    }

    // ------------------------------------------------------------- the other player's buttons

    // Remote (Player 2) input, as seen by the host.
    byte remoteMask;
    // What was held at any time since the last frame: buttons, first-person flags, driving. The newest packet alone doesn't know
    // of a quick click if it came in together with the one before.
    int heldMask, heldFlags, heldDrive;
    readonly byte[] lastCounters = new byte[Controls.ButtonCount];
    readonly bool[] remotePressed = new bool[Controls.ButtonCount];
    bool haveCounters;

    public static bool RemoteHeld(int button) => Instance != null && (Instance.heldMask & (1 << button)) != 0;
    public static bool RemotePressed(int button) => Instance != null && Instance.remotePressed[button];

    // Remote first-person input. Look arrives as running yaw/pitch totals so a dropped packet loses nothing.
    Vector2 remoteMove, remoteLook;
    float remoteYaw, remotePitch;
    float toldYaw, toldPitch; // as much of those as is in the numbers that the scenario sends
    bool remoteJump, haveLook;
    byte remoteJumpCount, remoteFlags;

    static bool Flag(int bit) => (Instance.heldFlags & bit) != 0;

    public static FpsInput RemoteFps() => Instance == null ? default(FpsInput) : new FpsInput
    {
        Move = Instance.remoteMove, Look = Instance.remoteLook, Fire = Flag(1), Jump = Instance.remoteJump,
        JumpHeld = Flag(2), Reload = Flag(4), Aim = Flag(8), Crouch = Flag(16), Sprint = Flag(64), Extra = Flag(128), // 32 is PausedFlag
        Spells = Instance.remoteSpells, Cast = Instance.remoteCast,
    };

    // The joiner's pause menu is open.
    const int FlagsAt = 1 + Controls.ButtonCount + 16, PausedFlag = 32;
    bool remotePaused;
    public static bool RemotePaused => Instance != null && Instance.remotePaused;

    // Remote mouse. The last few clicks are repeated in every packet, so a skipped packet loses none.
    const int PointerAt = 1 + Controls.ButtonCount + 18, ClicksKept = 8;
    readonly List<PointerEvent> remoteClicks = new List<PointerEvent>();
    Vector2 remotePointer;
    byte remoteClickCount;
    bool havePointer;

    public static bool RemotePointer(out Vector2 pos, List<PointerEvent> events)
    {
        pos = Vector2.zero;
        if (Instance == null || !Instance.havePointer) return false;
        pos = Instance.remotePointer;
        events.AddRange(Instance.remoteClicks);
        return true;
    }

    // Remote driving: steering and pedals as a byte each, then the buttons.
    DriveInput remoteDrive;
    byte remotePedals;
    public static DriveInput RemoteDrive()
    {
        if (Instance == null) return default;
        var drive = Instance.remoteDrive;
        int held = Instance.heldDrive;
        drive.Drift = (held & 1) != 0; drive.Boost = (held & 2) != 0; drive.Item = (held & 4) != 0; drive.Phase = (held & 8) != 0;
        drive.Scroll = (held & 16) != 0 ? 1 : (held & 32) != 0 ? -1 : 0;
        return drive;
    }

    static void WriteDrive(byte[] d, DriveInput drive)
    {
        d[DriveAt] = (byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(drive.Steer, -1f, 1f) * 127f);
        d[DriveAt + 1] = (byte)Mathf.RoundToInt(Mathf.Clamp01(drive.Gas) * 255f);
        d[DriveAt + 2] = (byte)Mathf.RoundToInt(Mathf.Clamp01(drive.Brake) * 255f);
        d[DriveAt + 3] = (byte)((drive.Drift ? 1 : 0) | (drive.Boost ? 2 : 0) | (drive.Item ? 4 : 0) | (drive.Phase ? 8 : 0) | (drive.Scroll > 0 ? 16 : 0) | (drive.Scroll < 0 ? 32 : 0));
    }

    static DriveInput ReadDrive(byte[] d) => new DriveInput
    {
        Steer = Mathf.Max(-1f, (sbyte)d[DriveAt] / 127f), Gas = d[DriveAt + 1] / 255f, Brake = d[DriveAt + 2] / 255f, // its buttons: see RemoteDrive
    };

    // Remote fighting buttons. The last few changes are repeated in every packet, like the clicks: their order matters.
    const int FightAt = PointerAt + 9 + ClicksKept * 9, FightKept = 16, DriveAt = FightAt + 1 + FightKept * 2, SpellsAt = DriveAt + 4, SpellCount = 8, OrdersAt = SpellsAt + 1 + SpellCount;
    readonly List<int> remoteFight = new List<int>();
    int remoteFightMask;
    byte remoteFightCount;
    bool haveFight;

    /// <summary>Every mask since the last frame, ending with the current one (see Controls.Fight).</summary>
    public static void RemoteFight(List<int> masks)
    {
        if (Instance != null) masks.AddRange(Instance.remoteFight);
        masks.Add(Instance != null ? Instance.remoteFightMask : 0);
    }

    void ReadFight(byte[] d)
    {
        byte count = d[FightAt];
        for (int back = haveFight ? Mathf.Min((byte)(count - remoteFightCount), FightKept) : Mathf.Min(count, 1); back > 0; back--)
        {
            remoteFightMask = BitConverter.ToUInt16(d, FightAt + 1 + (byte)(count - back) % FightKept * 2);
            remoteFight.Add(remoteFightMask);
        }
        remoteFightCount = count;
        haveFight = true;
    }

    // Remote spells: those held, then how often each was pressed, like the buttons.
    int remoteSpells, remoteCast;
    readonly byte[] lastCasts = new byte[SpellCount];
    bool haveCasts;

    void ReadSpells(byte[] d)
    {
        remoteSpells = d[SpellsAt];
        for (int s = 0; s < SpellCount; s++)
        {
            byte c = d[SpellsAt + 1 + s];
            if (haveCasts && c != lastCasts[s]) remoteCast |= 1 << s;
            lastCasts[s] = c;
        }
        haveCasts = true;
    }

    // Remote orders, for games where the joiner's own machine works out what a click means. Repeated like the clicks.
    const int OrdersKept = 16 /* goes into 256, where the count starts over */, OrderSize = 1 + 5 * 4, InputSize = OrdersAt + 1 + OrdersKept * OrderSize;
    readonly List<Order> remoteOrders = new List<Order>();
    byte remoteOrderCount;

    /// <summary>Host: what the joiner has ordered since the last frame.</summary>
    public static List<Order> RemoteOrders => Instance != null ? Instance.remoteOrders : none;
    static readonly List<Order> none = new List<Order>();

    void ReadOrders(byte[] d)
    {
        byte count = d[OrdersAt];
        for (int back = Mathf.Min((byte)(count - remoteOrderCount), OrdersKept); back > 0; back--)
        {
            int at = OrdersAt + 1 + (byte)(count - back) % OrdersKept * OrderSize;
            remoteOrders.Add(new Order
            {
                What = (Command)d[at], A = BitConverter.ToSingle(d, at + 1), B = BitConverter.ToSingle(d, at + 5), C = BitConverter.ToSingle(d, at + 9),
                D = BitConverter.ToSingle(d, at + 13), E = BitConverter.ToSingle(d, at + 17),
            });
        }
        remoteOrderCount = count;
    }

    static Vector2 ReadPoint(byte[] d, int at) => new Vector2(BitConverter.ToSingle(d, at), BitConverter.ToSingle(d, at + 4));

    static void WritePoint(byte[] d, int at, Vector2 v)
    {
        Array.Copy(BitConverter.GetBytes(v.x), 0, d, at, 4);
        Array.Copy(BitConverter.GetBytes(v.y), 0, d, at + 4, 4);
    }

    void ReadPointer(byte[] d)
    {
        remotePointer = ReadPoint(d, PointerAt);
        byte count = d[PointerAt + 8];
        for (int back = havePointer ? Mathf.Min((byte)(count - remoteClickCount), ClicksKept) : 0; back > 0; back--)
        {
            int at = PointerAt + 9 + (byte)(count - back) % ClicksKept * 9;
            remoteClicks.Add(new PointerEvent { Pos = ReadPoint(d, at), Down = d[at + 8] != 0 });
        }
        remoteClickCount = count;
        havePointer = true;
    }

    void ResetRemote()
    {
        haveCounters = false; haveLook = false; havePointer = false; haveFight = false; haveCasts = false;
        remoteMask = remoteFlags = remotePedals = 0; heldMask = heldFlags = heldDrive = 0;
        remoteFightMask = 0; remoteSpells = 0; remoteMove = Vector2.zero;
        remoteDrive = default;
        remotePaused = false;
        remoteOrderCount = 0;
    }

    readonly List<Letter> inputs = new List<Letter>();

    /// <summary>Everything Player 2 has done since the last frame.</summary>
    void ReadInputs(Link l)
    {
        l.TakeAll(inputs);
        for (int i = inputs.Count - 1; i >= 0; i--) if (inputs[i].From != other || inputs[i].Match != match) inputs.RemoveAt(i);
        // Once there's nothing new, whatever was held last still is. The first we hear is only to count from.
        heldMask = heldFlags = heldDrive = 0;
        for (int i = haveCounters ? 0 : Mathf.Max(0, inputs.Count - 1); i < inputs.Count; i++) ReadInput(inputs[i].Body, i == inputs.Count - 1);
        if (inputs.Count > 0) return;
        heldMask = remoteMask; heldFlags = remoteFlags; heldDrive = remotePedals;
    }

    /// <summary>newest: the last one there is for now.</summary>
    void ReadInput(byte[] d, bool newest)
    {
        if (d.Length < 1 + Controls.ButtonCount) return;
        remoteMask = d[0];
        heldMask |= remoteMask;
        for (int b = 0; b < Controls.ButtonCount; b++)
        {
            byte c = d[1 + b];
            if (haveCounters && c != lastCounters[b]) remotePressed[b] = true;
            lastCounters[b] = c;
        }
        haveCounters = true;

        const int f = 1 + Controls.ButtonCount;
        if (d.Length < f + 18) return;
        remoteMove = Vector2.ClampMagnitude(new Vector2(BitConverter.ToSingle(d, f), BitConverter.ToSingle(d, f + 4)), 1f);
        float yaw = BitConverter.ToSingle(d, f + 8), pitch = BitConverter.ToSingle(d, f + 12);
        remoteFlags = d[FlagsAt];
        heldFlags |= remoteFlags;
        remotePaused = (remoteFlags & PausedFlag) != 0;
        byte jumps = d[f + 17];
        if (haveLook)
        {
            remoteLook += new Vector2(Mathf.DeltaAngle(remoteYaw, yaw), Mathf.DeltaAngle(remotePitch, pitch));
            if (jumps != remoteJumpCount) remoteJump = true;
        }
        else { toldYaw = yaw; toldPitch = pitch; }
        remoteYaw = yaw; remotePitch = pitch; remoteJumpCount = jumps;
        haveLook = true;
        if (d.Length < InputSize) return;
        ReadPointer(d);
        ReadFight(d);
        remoteDrive = ReadDrive(d);
        remotePedals = d[DriveAt + 3];
        heldDrive |= remotePedals;
        ReadSpells(d);
        ReadOrders(d);
        if (!newest || d.Length < InputSize + 4) return;
        var more = new float[(d.Length - InputSize) / 4]; // what the scenario itself sends: see Scenario.JoinerData
        Buffer.BlockCopy(d, InputSize, more, 0, more.Length * 4);
        GameManager.Instance.JoinerSent(more);
    }

    float snapshotTimer;

    /// <summary>Host of a match: somebody watches it who may look through our own eyes.</summary>
    public bool Watched;

    /// <summary>To whoever is in our match. A visitor's goes to the host, who passes it on.</summary>
    void SendSnapshot(byte[] body)
    {
        var letter = new Letter { Kind = Mail.Snapshot, From = (byte)Me, Match = match, Body = body };
        if (line == Role.Client) { To(0)?.Send(letter); return; }
        for (int i = 1; i < Most; i++) if (Views[i] == Me) To(i)?.Send(letter);
    }

    byte[] BuildSnapshot()
    {
        var ms = new MemoryStream(65536);
        var w = new BinaryWriter(ms);
        GameManager.Instance.WriteState(w);
        Mirror.Write(w, GameManager.Instance.ScenarioRoot, Watched);
        Sfx.WriteEvents(w);
        // Tells the joiner how much of its mouse movement is in here. The Mirror has just looked, but a scenario's own numbers are from
        // before this frame's: counted too soon, the view would jump back and forth with every snapshot.
        bool numbers = GameManager.Instance.SendsNumbers;
        w.Write(numbers ? toldYaw : remoteYaw);
        w.Write(numbers ? toldPitch : remotePitch);
        w.Flush();

        // Most of a snapshot is repetitive (static props, unit scales), so it packs down several times over.
        var packed = new MemoryStream(16384);
        using (var zip = new DeflateStream(packed, System.IO.Compression.CompressionLevel.Fastest, true)) zip.Write(ms.GetBuffer(), 0, (int)ms.Length);
        return packed.ToArray();
    }

    // ------------------------------------------------------------- client

    Mirror mirror;
    readonly byte[] localCounters = new byte[Controls.ButtonCount];
    readonly byte[] castCounters = new byte[SpellCount];
    byte lastSentMask, lastSentFlags, lastSentSpells, jumpCount;
    bool inputDirty, haveAck;
    float inputTimer, localYaw, localPitch, ackYaw, ackPitch;
    Vector2 lastSentMove, lastSentPointer;
    DriveInput lastSentDrive;
    readonly PointerEvent[] clickLog = new PointerEvent[ClicksKept];
    readonly List<PointerEvent> localClicks = new List<PointerEvent>();
    byte clickCount;
    readonly ushort[] fightLog = new ushort[FightKept];
    readonly List<int> localFight = new List<int>();
    int lastFight;
    byte fightCount;
    readonly Order[] orderLog = new Order[OrdersKept];
    byte orderCount;
    byte[] lastPacket;

    /// <summary>Joiner: tells the host what to do for Player 2.</summary>
    public static void Send(Order order)
    {
        if (Instance == null || Instance.watching) return;
        Instance.orderLog[Instance.orderCount++ % OrdersKept] = order;
        Instance.inputDirty = true;
    }

    /// <summary>
    /// Joiner: mouse/stick look not yet reflected in the host's snapshots, applied locally so aiming feels instant.
    /// Spectators have no mouse in it: theirs smooths out the steps in which they hear where Player 2 looks.
    /// </summary>
    public Vector2 LookOffset => haveAck && eyes == 1 ? new Vector2(Mathf.DeltaAngle(ackYaw, localYaw), Mathf.DeltaAngle(ackPitch, localPitch)) : Vector2.zero;

    /// <summary>Joiner: tell the host that a button was pressed (Controls.Action and so on), for the ones on the screen clicked with the mouse.</summary>
    public static void Press(int button)
    {
        if (Instance == null) return;
        Instance.localCounters[button]++;
        Instance.inputDirty = true;
    }

    void BeginClient(string address, string name)
    {
        Status = "Connecting to " + name + "...";
        new Thread(() =>
        {
            try
            {
                var addresses = Dns.GetHostAddresses(address);
                if (addresses.Length == 0) throw new Exception("address not found");
                var ip = Array.Find(addresses, a => a.AddressFamily == AddressFamily.InterNetwork) ?? addresses[0];
                var client = new TcpClient(ip.AddressFamily);
                if (!client.ConnectAsync(ip, Port).Wait(5000)) { client.Close(); throw new TimeoutException("timed out"); }
                lock (linkGate)
                {
                    if (over) { client.Close(); return; } // they didn't wait for it. Left open, it would keep their place in the room
                    links[0] = new Link(client);
                }
                threadStatus = "Connected to " + name;
            }
            catch (Exception e)
            {
                var inner = e is AggregateException ? e.InnerException ?? e : e;
                threadStatus = "Couldn't connect to " + name + ": " + inner.Message;
                clientFailed = true;
            }
        }) { IsBackground = true, Name = "Connect" }.Start();
    }

    void BeginClient(ulong friend, string name)
    {
        Status = "Connecting to " + name + "...";
        calling = SteamLine.Call(friend, wire =>
        {
            calling = null;
            lock (linkGate) links[0] = new Link(wire);
            Status = "Connected to " + name;
        }, why =>
        {
            calling = null;
            Fail("Couldn't connect to " + name + ": " + why);
        });
    }

    /// <summary>During a pause our buttons stand still. All the host needs to know is whether our menu is still open.</summary>
    void SendPaused(Link l)
    {
        inputTimer -= Time.unscaledDeltaTime;
        if (l == null || !l.IsOpen || lastPacket == null) return;
        byte flags = (byte)(lastPacket[FlagsAt] & ~PausedFlag | (GameManager.MenuOpen ? PausedFlag : 0));
        if (flags == lastPacket[FlagsAt] && inputTimer > 0f) return;
        inputTimer = InputHeartbeat;
        lastPacket = (byte[])lastPacket.Clone(); // the old one may still be on its way out
        lastPacket[FlagsAt] = flags;
        l.Send(Buttons(lastPacket));
    }

    void SendInput(Link l)
    {
        if (GameManager.Paused) { SendPaused(l); return; }

        byte mask = 0;
        for (int b = 0; b < Controls.ButtonCount; b++)
        {
            if (Controls.LocalHeld(b)) mask |= (byte)(1 << b);
            if (Controls.LocalPressed(b)) { localCounters[b]++; inputDirty = true; }
        }
        if (mask != lastSentMask) inputDirty = true;

        var fps = Controls.LocalFps();
        if (fps.Look != Vector2.zero && GameManager.Instance.Live) // before that the host doesn't turn us, and the view would spring back
        {
            localYaw = Mathf.Repeat(localYaw + fps.Look.x, 360f);
            localPitch = Mathf.Repeat(localPitch + fps.Look.y, 360f);
            inputDirty = true;
        }
        if (fps.Jump) { jumpCount++; inputDirty = true; }
        for (int s = 0; s < SpellCount; s++) if ((fps.Cast & 1 << s) != 0) { castCounters[s]++; inputDirty = true; }
        if (fps.Spells != lastSentSpells) inputDirty = true;
        byte flags = (byte)((fps.Fire ? 1 : 0) | (fps.JumpHeld ? 2 : 0) | (fps.Reload ? 4 : 0) | (fps.Aim ? 8 : 0) | (fps.Crouch ? 16 : 0) | (fps.Sprint ? 64 : 0) | (fps.Extra ? 128 : 0));
        if (fps.Move != lastSentMove || flags != lastSentFlags) inputDirty = true;
        Controls.LocalPointer(out var pointer, localClicks);
        foreach (var click in localClicks) { clickLog[clickCount % ClicksKept] = click; clickCount++; }
        if (localClicks.Count > 0 || pointer != lastSentPointer) inputDirty = true;
        var drive = Controls.LocalDrive();
        if (!drive.Equals(lastSentDrive)) inputDirty = true;
        Controls.LocalFight(localFight);
        foreach (int buttons in localFight)
        {
            if (buttons == lastFight) continue;
            lastFight = buttons;
            fightLog[fightCount % FightKept] = (ushort)buttons;
            fightCount++;
            inputDirty = true;
        }
        var more = GameManager.Instance.JoinerData; // different every frame, so those are all sent
        inputTimer -= Time.unscaledDeltaTime;
        if (l == null || !l.IsOpen || (!inputDirty && more == null && inputTimer > 0f)) return;

        inputTimer = InputHeartbeat;
        inputDirty = false;
        lastSentMask = mask;
        lastSentMove = fps.Move;
        lastSentFlags = flags;
        lastSentSpells = (byte)fps.Spells;
        lastSentPointer = pointer;
        lastSentDrive = drive;
        const int f = 1 + Controls.ButtonCount;
        var packet = new byte[InputSize + (more != null ? more.Length * 4 : 0)];
        if (more != null) Buffer.BlockCopy(more, 0, packet, InputSize, more.Length * 4);
        packet[0] = mask;
        Array.Copy(localCounters, 0, packet, 1, Controls.ButtonCount);
        Array.Copy(BitConverter.GetBytes(fps.Move.x), 0, packet, f, 4);
        Array.Copy(BitConverter.GetBytes(fps.Move.y), 0, packet, f + 4, 4);
        Array.Copy(BitConverter.GetBytes(localYaw), 0, packet, f + 8, 4);
        Array.Copy(BitConverter.GetBytes(localPitch), 0, packet, f + 12, 4);
        packet[f + 16] = flags;
        packet[f + 17] = jumpCount;
        WritePoint(packet, PointerAt, pointer);
        packet[PointerAt + 8] = clickCount;
        for (int i = 0; i < ClicksKept; i++)
        {
            WritePoint(packet, PointerAt + 9 + i * 9, clickLog[i].Pos);
            packet[PointerAt + 9 + i * 9 + 8] = (byte)(clickLog[i].Down ? 1 : 0);
        }
        WriteDrive(packet, drive);
        packet[SpellsAt] = (byte)fps.Spells;
        castCounters.CopyTo(packet, SpellsAt + 1);
        packet[FightAt] = fightCount;
        Buffer.BlockCopy(fightLog, 0, packet, FightAt + 1, FightKept * 2);
        packet[OrdersAt] = orderCount;
        for (int i = 0; i < OrdersKept; i++)
        {
            int at = OrdersAt + 1 + i * OrderSize;
            var o = orderLog[i];
            packet[at] = (byte)o.What;
            Buffer.BlockCopy(new[] { o.A, o.B, o.C, o.D, o.E }, 0, packet, at + 1, 5 * 4);
        }
        lastPacket = packet;
        l.Send(Buttons(packet));
    }

    Letter Buttons(byte[] body) => new Letter { Kind = Mail.Input, From = (byte)Me, Match = match, Body = body };

    void ApplySnapshot(byte[] d)
    {
        var raw = new MemoryStream(65536);
        using (var zip = new DeflateStream(new MemoryStream(d), CompressionMode.Decompress)) zip.CopyTo(raw);
        raw.Position = 0;
        var r = new BinaryReader(raw);
        GameManager.Instance.ReadState(r);
        mirror.Read(r);
        Sfx.ReadEvents(r);
        ackYaw = r.ReadSingle();
        ackPitch = r.ReadSingle();
        if (watching && !haveAck) { localYaw = ackYaw; localPitch = ackPitch; }
        haveAck = true;
        ReceivedSnapshot = true;
    }

    // ------------------------------------------------------------- per frame

    void Update()
    {
        var ts = threadStatus;
        if (ts != null) { Status = ts; threadStatus = null; }
        if (line == Role.Host && listener != null) OpenToSteam();
        // Player 2's buttons come from their own line, or through the room's owner. In the room nobody's do anything.
        var l = other < 0 ? null : To(line == Role.Client ? 0 : other);

        if (mode == Role.Host)
        {
            // What the scenario has done with their mouse up to now. Its numbers for this frame's snapshot are taken before it does any more.
            var left = GameManager.Instance != null ? GameManager.Instance.Unturned : Vector2.zero;
            toldYaw = remoteYaw - left.x;
            toldPitch = remotePitch - left.y;
            Array.Clear(remotePressed, 0, remotePressed.Length);
            remoteLook = Vector2.zero;
            remoteJump = false;
            remoteCast = 0;
            remoteClicks.Clear();
            remoteFight.Clear();
            remoteOrders.Clear();
            if (l == null) return;
            if (!PeerConnected) ResetRemote();
            else ReadInputs(l);
        }
        else if (mode == Role.Client && l != null)
        {
            if (l.TryTake(Mail.Snapshot, out var snapshot) && snapshot.From == other && snapshot.Match == match) ApplySnapshot(snapshot.Body);
            if (watching)
            {
                float k = 1f - Mathf.Exp(-25f * Time.unscaledDeltaTime);
                localYaw = Mathf.LerpAngle(localYaw, ackYaw, k);
                localPitch = Mathf.LerpAngle(localPitch, ackPitch, k);
            }
            mirror.Smooth(Time.unscaledDeltaTime, LookOffset);
            if (!watching) SendInput(l);
        }
    }

    void LateUpdate()
    {
        if (mode != Role.Host || other < 0 || GameManager.Instance == null) return;
        snapshotTimer -= Time.unscaledDeltaTime;
        if (snapshotTimer > 0f) return;
        snapshotTimer = SnapshotInterval;
        SendSnapshot(BuildSnapshot());
    }

    // ------------------------------------------------------------- helpers

    /// <summary>This machine's IPv4 addresses, Tailscale (100.64.0.0/10) first, and those that a virtual machine has made up last.</summary>
    public static List<string> LocalAddresses()
    {
        List<string> tailscale = new List<string>(), lan = new List<string>(), rest = new List<string>();
        foreach (var (address, _, routed) in Nearby.Addresses())
        {
            var b = address.GetAddressBytes();
            if (b[0] == 100 && b[1] >= 64 && b[1] < 128) tailscale.Add(address + "  (Tailscale)");
            else (routed ? lan : rest).Add(address + "  (LAN)");
        }
        tailscale.AddRange(lan);
        tailscale.AddRange(rest);
        return tailscale;
    }
}
