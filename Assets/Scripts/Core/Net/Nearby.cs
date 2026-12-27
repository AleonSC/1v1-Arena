using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;

/// <summary>Somebody's living room, on this network or a Steam friend's, open to friends.</summary>
public struct OpenRoom
{
    /// <summary>Id: a different one each time a room opens. Version: of their game, see Link.Version.</summary>
    public ulong Id, Version;
    public string Name, Address;
    public int Here, Most;
    /// <summary>Whose it is on Steam. 0: it's on this network, at Address.</summary>
    public ulong Steam;
}

/// <summary>
/// How machines on the same network (LAN) find each other's rooms, so that nobody has to type an address. Whoever looks for a room
/// (RoomFinder) calls out to the whole network once a second, and every open room (RoomSign) answers them alone. Joining goes over TCP
/// after that, like any other visit. It's this way round because only the host's firewall has to let anything in, as it has to anyway.
///
/// A call doesn't leave the local network, so over Tailscale friends still need the address.
/// Other versions of the game have to be able to read this, to say that they are another version: only ever add to the end of an answer.
/// </summary>
public static class Nearby
{
    static readonly byte[] question = Encoding.ASCII.GetBytes("1v1?"), answer = Encoding.ASCII.GetBytes("1v1!");
    const int LongestName = 20;

    public static byte[] Question => (byte[])question.Clone();
    public static bool IsQuestion(byte[] d) => Starts(d, question);

    static bool Starts(byte[] d, byte[] with)
    {
        if (d.Length < with.Length) return false;
        for (int i = 0; i < with.Length; i++) if (d[i] != with[i]) return false;
        return true;
    }

    public static byte[] Answer(OpenRoom room)
    {
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms);
        w.Write(answer);
        w.Write(room.Version);
        w.Write(room.Id);
        w.Write((byte)room.Here);
        w.Write((byte)room.Most);
        w.Write(Clean(room.Name));
        w.Flush();
        return ms.ToArray();
    }

    /// <summary>False if it's something else: anybody can send us anything.</summary>
    public static bool Read(byte[] d, IPAddress from, out OpenRoom room)
    {
        room = default;
        if (!Starts(d, answer)) return false;
        try
        {
            var r = new BinaryReader(new MemoryStream(d, answer.Length, d.Length - answer.Length));
            room = new OpenRoom { Version = r.ReadUInt64(), Id = r.ReadUInt64(), Here = r.ReadByte(), Most = r.ReadByte(), Name = Clean(r.ReadString()), Address = from.ToString() };
            return true;
        }
        catch { return false; }
    }

    /// <summary>A computer's name, fit for one line on the screen. No brackets: they'd count as markup.</summary>
    public static string Clean(string name)
    {
        var s = new StringBuilder();
        foreach (char c in name ?? "") if (s.Length < LongestName && c != '<' && c != '>' && !char.IsControl(c) && !char.IsSurrogate(c)) s.Append(c);
        string clean = s.ToString().Trim();
        return clean.Length > 0 ? clean : "A friend's PC";
    }

    /// <summary>This machine's IPv4 addresses. Routed: that network leads somewhere, so it's not one that a virtual machine has made up.</summary>
    public static List<(IPAddress Address, IPAddress Mask, bool Routed)> Addresses()
    {
        var all = new List<(IPAddress, IPAddress, bool)>();
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus == OperationalStatus.Down || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue; // some that work are Unknown
                var ip = ni.GetIPProperties();
                bool routed = false;
                try { foreach (var g in ip.GatewayAddresses) routed |= g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any); }
                catch { } // not every system tells
                foreach (var ua in ip.UnicastAddresses)
                {
                    if (ua.Address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(ua.Address)) continue;
                    IPAddress mask = null;
                    try { mask = ua.IPv4Mask; } catch { }
                    all.Add((ua.Address, mask, routed));
                }
            }
        }
        catch { }
        return all;
    }

    /// <summary>The address that reaches everybody on a network, or null if there's nobody else on it.</summary>
    public static IPAddress Everybody(IPAddress address, IPAddress mask)
    {
        if (mask == null) return null;
        byte[] a = address.GetAddressBytes(), m = mask.GetAddressBytes();
        if (m[0] == 0 || m[3] >= 254) return null; // unknown, or a line between two (a VPN)
        for (int i = 0; i < 4; i++) a[i] |= (byte)~m[i];
        return new IPAddress(a);
    }
}

/// <summary>Host: answers whoever looks for a room on this network.</summary>
public sealed class RoomSign
{
    readonly UdpClient socket;
    readonly Func<int> here;
    OpenRoom room;
    volatile bool open = true;

    /// <summary>What this room goes by, see OpenRoom.</summary>
    public ulong Id => room.Id;

    /// <summary>here: how many are in the room, asked on another thread. Throws if something else has the port.</summary>
    public RoomSign(int port, ulong version, string name, int most, Func<int> here)
    {
        this.here = here;
        room = new OpenRoom { Id = BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0), Version = version, Name = name, Most = most };
        socket = new UdpClient(new IPEndPoint(IPAddress.Any, port));
        new Thread(Loop) { IsBackground = true, Name = "Room sign" }.Start();
    }

    void Loop()
    {
        while (open)
        {
            try
            {
                var from = new IPEndPoint(IPAddress.Any, 0);
                if (!Nearby.IsQuestion(socket.Receive(ref from))) continue;
                room.Here = here();
                var d = Nearby.Answer(room);
                socket.Send(d, d.Length, from);
            }
            catch (ObjectDisposedException) { return; }
            catch { if (open) Thread.Sleep(50); } // on Windows, that's how we hear that the last one we answered has gone
        }
    }

    public void Close()
    {
        open = false;
        try { socket.Close(); } catch { }
    }
}

/// <summary>Looks for open rooms on this network, until it's closed.</summary>
public sealed class RoomFinder
{
    /// <summary>In milliseconds: how often we call, and how long a room may stay quiet before it's off the list.</summary>
    const int CallEvery = 1000, GoneAfter = 3500;
    const int MostRooms = 16;

    readonly int port;
    readonly List<(OpenRoom Room, int At)> found = new List<(OpenRoom, int)>();
    volatile bool open = true;

    public RoomFinder(int port)
    {
        this.port = port;
        new Thread(Loop) { IsBackground = true, Name = "Room finder" }.Start();
    }

    /// <summary>Those that are open now, the first one we found first.</summary>
    public List<OpenRoom> Rooms()
    {
        lock (found)
        {
            int now = Environment.TickCount;
            found.RemoveAll(f => unchecked(now - f.At) > GoneAfter);
            return found.ConvertAll(f => f.Room);
        }
    }

    public void Close() => open = false; // the thread puts its things away

    void Loop()
    {
        while (open)
        {
            try
            {
                using (var socket = new UdpClient(0, AddressFamily.InterNetwork) { EnableBroadcast = true })
                {
                    int called = Environment.TickCount - CallEvery;
                    while (open)
                    {
                        if (unchecked(Environment.TickCount - called) >= CallEvery) { called = Environment.TickCount; Call(socket); }
                        if (!socket.Client.Poll(50000, SelectMode.SelectRead)) continue;
                        var from = new IPEndPoint(IPAddress.Any, 0);
                        byte[] d;
                        try { d = socket.Receive(ref from); }
                        catch (SocketException) { Thread.Sleep(10); continue; } // Windows says so when nobody was in at an address we called. The next one may be an answer
                        if (Nearby.Read(d, from.Address, out var room)) Hear(room);
                    }
                }
            }
            catch { if (open) Thread.Sleep(CallEvery); } // no network, perhaps: try again
        }
    }

    void Call(UdpClient socket)
    {
        // The general address only goes out by one of our networks, so every one of them gets a call of its own. And this machine, for a second copy of the game.
        var to = new HashSet<IPAddress> { IPAddress.Broadcast, IPAddress.Loopback };
        foreach (var a in Nearby.Addresses()) if (Nearby.Everybody(a.Address, a.Mask) is IPAddress all) to.Add(all);
        var d = Nearby.Question;
        foreach (var ip in to)
        {
            try { socket.Send(d, d.Length, new IPEndPoint(ip, port)); }
            catch (SocketException) { } // that network is down
        }
    }

    void Hear(OpenRoom room)
    {
        lock (found)
        {
            int i = found.FindIndex(f => f.Room.Id == room.Id);
            if (i < 0 && found.Count < MostRooms) found.Add((room, Environment.TickCount));
            // A room that is on two of our networks answers from both: we stay with the first, for as long as that one works.
            else if (i >= 0 && found[i].Room.Address == room.Address) found[i] = (room, Environment.TickCount);
        }
    }
}
