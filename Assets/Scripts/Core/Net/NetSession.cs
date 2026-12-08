using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

/// <summary>
/// Online play over Tailscale (or any LAN/VPN): direct TCP between two machines.
///
/// Host-authoritative: the host runs the real game (Player 1 = host keyboard, Player 2 = remote input)
/// and streams snapshots of the screen's contents at 30 Hz. The client sends only its buttons
/// and renders what the host sends (see Mirror). No accounts, relays or packages required —
/// the client just connects to the host's Tailscale IP or MagicDNS name on port 7777.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class NetSession : MonoBehaviour
{
    public enum Role { Offline, Host, Client }
    public const int Port = 7777;
    const byte SnapshotMagic = 0xA1, InputMagic = 0xB1;
    const float SnapshotInterval = 1f / 30f, InputHeartbeat = 0.1f;

    public static NetSession Instance { get; private set; }
    public static Role Mode => Instance != null ? Instance.role : Role.Offline;

    Role role;
    TcpListener listener;
    Link link;
    readonly object linkGate = new object();
    Link CurrentLink { get { lock (linkGate) return link; } }

    public string Status { get; private set; } = "";
    volatile string threadStatus;
    volatile bool clientFailed;

    /// <summary>Host: a client is connected. Client: connected to the host.</summary>
    public bool PeerConnected { get { var l = CurrentLink; return l != null && l.IsOpen; } }
    /// <summary>Client: the connection attempt failed.</summary>
    public bool ConnectFailed => clientFailed;
    /// <summary>Client: at least one snapshot has arrived.</summary>
    public bool ReceivedSnapshot { get; private set; }

    // ------------------------------------------------------------- lifecycle

    public static NetSession StartHost()
    {
        var s = Create(Role.Host);
        s.BeginHost();
        return s;
    }

    public static NetSession StartClient(string address)
    {
        var s = Create(Role.Client);
        s.BeginClient(address.Trim());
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
        var go = new GameObject("NetSession");
        var s = go.AddComponent<NetSession>();
        s.role = r;
        Instance = s;
        return s;
    }

    void Shutdown()
    {
        try { listener?.Stop(); } catch { }
        listener = null;
        lock (linkGate) { link?.Close(); link = null; }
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
            listener = TcpListener.Create(Port); // dual-stack: accepts IPv4 and IPv6 (Tailscale gives both)
            listener.Start();
            Status = "Hosting on port " + Port;
        }
        catch (Exception e)
        {
            Status = "Could not open port " + Port + ": " + e.Message;
            return;
        }
        new Thread(AcceptLoop) { IsBackground = true, Name = "Accept" }.Start();
    }

    void AcceptLoop()
    {
        while (true)
        {
            TcpClient client;
            try { client = listener.AcceptTcpClient(); }
            catch { return; } // listener stopped
            lock (linkGate)
            {
                if (link != null && link.IsOpen) { client.Close(); continue; } // already have a Player 2
                link = new Link(client);
            }
        }
    }

    // Remote (Player 2) input, as seen by the host.
    byte remoteMask;
    readonly byte[] lastCounters = new byte[Controls.ButtonCount];
    readonly bool[] remotePressed = new bool[Controls.ButtonCount];
    Link inputLink;
    bool haveCounters;

    public static bool RemoteHeld(int button) => Instance != null && (Instance.remoteMask & (1 << button)) != 0;
    public static bool RemotePressed(int button) => Instance != null && Instance.remotePressed[button];

    void ReadInput(byte[] d)
    {
        if (d.Length < 2 + Controls.ButtonCount || d[0] != InputMagic) return;
        remoteMask = d[1];
        for (int b = 0; b < Controls.ButtonCount; b++)
        {
            byte c = d[2 + b];
            if (haveCounters && c != lastCounters[b]) remotePressed[b] = true;
            lastCounters[b] = c;
        }
        haveCounters = true;
    }

    float snapshotTimer;

    byte[] BuildSnapshot()
    {
        var ms = new MemoryStream(8192);
        var w = new BinaryWriter(ms);
        w.Write(SnapshotMagic);
        GameManager.Instance.WriteState(w);
        Mirror.Write(w, GameManager.Instance.ScenarioRoot);
        Sfx.WriteEvents(w);
        w.Flush();
        return ms.ToArray();
    }

    // ------------------------------------------------------------- client

    Mirror mirror;
    readonly byte[] localCounters = new byte[Controls.ButtonCount];
    byte lastSentMask;
    bool inputDirty;
    float inputTimer;

    void BeginClient(string address)
    {
        Status = "Connecting to " + address + "...";
        mirror = new Mirror(transform);
        new Thread(() =>
        {
            try
            {
                var addresses = Dns.GetHostAddresses(address);
                if (addresses.Length == 0) throw new Exception("address not found");
                var ip = Array.Find(addresses, a => a.AddressFamily == AddressFamily.InterNetwork) ?? addresses[0];
                var client = new TcpClient(ip.AddressFamily);
                if (!client.ConnectAsync(ip, Port).Wait(5000)) { client.Close(); throw new TimeoutException("timed out"); }
                lock (linkGate) link = new Link(client);
                threadStatus = "Connected to " + address;
            }
            catch (Exception e)
            {
                var inner = e is AggregateException ? e.InnerException ?? e : e;
                threadStatus = "Couldn't connect to " + address + ": " + inner.Message;
                clientFailed = true;
            }
        }) { IsBackground = true, Name = "Connect" }.Start();
    }

    void SendInput(Link l)
    {
        byte mask = 0;
        for (int b = 0; b < Controls.ButtonCount; b++)
        {
            if (Controls.KeyHeld(0, b) || Controls.KeyHeld(1, b)) mask |= (byte)(1 << b);
            if (Controls.KeyPressed(0, b) || Controls.KeyPressed(1, b)) { localCounters[b]++; inputDirty = true; }
        }
        if (mask != lastSentMask) inputDirty = true;
        inputTimer -= Time.unscaledDeltaTime;
        if (l == null || !l.IsOpen || (!inputDirty && inputTimer > 0f)) return;

        inputTimer = InputHeartbeat;
        inputDirty = false;
        lastSentMask = mask;
        var packet = new byte[2 + Controls.ButtonCount];
        packet[0] = InputMagic;
        packet[1] = mask;
        Array.Copy(localCounters, 0, packet, 2, Controls.ButtonCount);
        l.Send(packet);
    }

    void ApplySnapshot(byte[] d)
    {
        var r = new BinaryReader(new MemoryStream(d));
        if (r.ReadByte() != SnapshotMagic) return;
        GameManager.Instance.ReadState(r);
        mirror.Read(r);
        Sfx.ReadEvents(r);
        ReceivedSnapshot = true;
    }

    // ------------------------------------------------------------- per frame

    void Update()
    {
        var ts = threadStatus;
        if (ts != null) { Status = ts; threadStatus = null; }
        var l = CurrentLink;

        if (role == Role.Host)
        {
            Array.Clear(remotePressed, 0, remotePressed.Length);
            if (l != inputLink) { inputLink = l; haveCounters = false; remoteMask = 0; }
            if (l == null || !l.IsOpen) remoteMask = 0;
            else if (l.TryTake(out var input)) ReadInput(input);
        }
        else if (role == Role.Client)
        {
            if (l != null && l.TryTake(out var snapshot)) ApplySnapshot(snapshot);
            mirror.Smooth(Time.unscaledDeltaTime);
            SendInput(l);
        }
    }

    void LateUpdate()
    {
        if (role != Role.Host || GameManager.Instance == null) return;
        var l = CurrentLink;
        if (l == null || !l.IsOpen) return;
        snapshotTimer -= Time.unscaledDeltaTime;
        if (snapshotTimer > 0f) return;
        snapshotTimer = SnapshotInterval;
        l.Send(BuildSnapshot());
    }

    // ------------------------------------------------------------- helpers

    /// <summary>This machine's IPv4 addresses, Tailscale (100.64.0.0/10) first.</summary>
    public static List<string> LocalAddresses()
    {
        var tailscale = new List<string>();
        var other = new List<string>();
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                {
                    var a = ua.Address;
                    if (a.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(a)) continue;
                    var b = a.GetAddressBytes();
                    if (b[0] == 100 && b[1] >= 64 && b[1] < 128) tailscale.Add(a + "  (Tailscale)");
                    else other.Add(a + "  (LAN)");
                }
            }
        }
        catch { }
        tailscale.AddRange(other);
        return tailscale;
    }
}
