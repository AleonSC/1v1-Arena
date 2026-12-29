using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using NUnit.Framework;

/// <summary>The line between two machines, over real sockets on this one.</summary>
public class OnlineTests
{
    [OneTimeSetUp]
    public void OurVersion() => Link.Version = 42;

    static (TcpClient, TcpClient) Pair()
    {
        var door = new TcpListener(IPAddress.Loopback, 0);
        door.Start();
        var one = new TcpClient(AddressFamily.InterNetwork);
        one.Connect(IPAddress.Loopback, ((IPEndPoint)door.LocalEndpoint).Port);
        var two = door.AcceptTcpClient();
        door.Stop();
        return (one, two);
    }

    static bool Soon(Func<bool> done, int within = 3000)
    {
        for (var clock = Stopwatch.StartNew(); clock.ElapsedMilliseconds < within; Thread.Sleep(2)) if (done()) return true;
        return done();
    }

    /// <summary>What a machine says first: how long the rest is, a hello from nobody about nothing, its version.</summary>
    static byte[] Hello(ulong version)
    {
        var all = new byte[15];
        all[0] = 11; all[4] = (byte)Mail.Hello;
        BitConverter.GetBytes(version).CopyTo(all, 7);
        return all;
    }

    [Test]
    public void ALetterArrivesAndHangingUpIsHeard()
    {
        var (a, b) = Pair();
        Link one = new Link(a), two = new Link(b);
        one.Send(new Letter { Kind = Mail.Room, From = 1, Match = 2, Body = new byte[] { 3, 4 } });
        Letter got = default;
        Assert.IsTrue(Soon(() => two.TryTake(Mail.Room, out got)));
        Assert.AreEqual((1, 2, 4), ((int)got.From, (int)got.Match, (int)got.Body[1]));
        one.Close();
        Assert.IsTrue(Soon(() => !two.IsOpen));
        Assert.IsFalse(two.Strange);
    }

    [Test]
    public void AQuickClickIsNotLostAmongTheButtons()
    {
        // Down and up again before the host has looked: the newest alone would say that nothing was pressed.
        var (a, b) = Pair();
        Link one = new Link(a), two = new Link(b);
        var got = new List<Letter>();
        Assert.IsFalse(two.TakeAll(got));
        foreach (byte held in new byte[] { 0, 1, 0 })
        {
            one.Send(new Letter { Kind = Mail.Input, Match = held, Body = new[] { held } });
            Thread.Sleep(30);
        }
        var all = new List<byte>();
        Assert.IsTrue(Soon(() => { two.TakeAll(got); foreach (var l in got) all.Add(l.Body[0]); return all.Count >= 3; }));
        Assert.AreEqual(new byte[] { 0, 1, 0 }, all.ToArray());

        // Nobody waits forever for a host that is busy: the last few will do.
        for (int i = 0; i < Link.InputsKept + 20; i++) { one.Send(new Letter { Kind = Mail.Input, Body = new[] { (byte)i } }); Thread.Sleep(5); }
        Thread.Sleep(100);
        Assert.IsTrue(two.TakeAll(got));
        Assert.LessOrEqual(got.Count, Link.InputsKept);
        Assert.AreEqual(Link.InputsKept + 19, got[got.Count - 1].Body[0]);
        for (int i = 1; i < got.Count; i++) Assert.Greater(got[i].Body[0], got[i - 1].Body[0]);
        Assert.IsFalse(two.TakeAll(got));
        one.Close(); two.Close();
    }

    [Test]
    public void AnotherVersionIsTurnedAway()
    {
        var (a, b) = Pair();
        var link = new Link(a);
        b.GetStream().Write(Hello(43), 0, 15);
        Assert.IsTrue(Soon(() => link.Strange && !link.IsOpen));
        b.Close();
    }

    [Test]
    public void AVersionFromBeforeHellosIsTurnedAway()
    {
        var (a, b) = Pair();
        var link = new Link(a);
        b.GetStream().Write(new byte[] { 4, 0, 0, 0, 1, 0, 0, 9 }, 0, 8);
        Assert.IsTrue(Soon(() => link.Strange && !link.IsOpen));
        b.Close();
    }

    [Test]
    public void AFullRoomSaysSo()
    {
        var (a, b) = Pair();
        var link = new Link(a);
        Link.TurnAway(b, new Letter { Kind = Mail.Room, From = 255, Body = new byte[0] });
        Letter got = default;
        Assert.IsTrue(Soon(() => link.TryTake(Mail.Room, out got)));
        Assert.AreEqual(255, got.From);
        Assert.IsFalse(link.Strange);
        link.Close();
    }

    [Test]
    public void SilenceIsNoticedAndThenGivenUpOn()
    {
        var (a, b) = Pair();
        var link = new Link(a);
        b.GetStream().Write(Hello(42), 0, 15); // and then nothing, like a computer that went to sleep
        Assert.IsTrue(Soon(() => link.Quiet > 2.5f, 4000));
        Assert.IsTrue(link.IsOpen, "too soon to give up");
        Assert.IsTrue(Soon(() => !link.IsOpen, 8000));
        Assert.IsFalse(link.Strange);
        b.Close();
    }

    [Test]
    public void HavingNothingToSayIsNotSilence()
    {
        var (a, b) = Pair();
        Link one = new Link(a), two = new Link(b);
        Assert.IsFalse(Soon(() => one.Quiet > 2.4f || two.Quiet > 2.4f || !one.IsOpen || !two.IsOpen, 9000));
        one.Close(); two.Close();
    }

    // ------------------------------------------------------------------ finding a room on the same network

    static int FreePort()
    {
        using (var any = new UdpClient(new IPEndPoint(IPAddress.Any, 0))) return ((IPEndPoint)any.Client.LocalEndPoint).Port;
    }

    [Test]
    public void AnOpenRoomIsFoundUntilItCloses()
    {
        int port = FreePort(), here = 1;
        var finder = new RoomFinder(port);
        Assert.IsFalse(Soon(() => finder.Rooms().Count > 0, 300), "nobody's there yet");
        var sign = new RoomSign(port, 42, "Sam's PC", 4, () => here);
        Assert.IsTrue(Soon(() => finder.Rooms().Count == 1));
        var room = finder.Rooms()[0];
        Assert.AreEqual(("Sam's PC", 42ul, 1, 4), (room.Name, room.Version, room.Here, room.Most));
        here = 3;
        Assert.IsTrue(Soon(() => finder.Rooms()[0].Here == 3), "it keeps up with who's there");
        Assert.AreEqual(1, finder.Rooms().Count, "one room, however many ways there are to it");
        sign.Close();
        Assert.IsTrue(Soon(() => finder.Rooms().Count == 0, 6000));
        finder.Close();
    }

    [Test]
    public void ARoomCanOpenAgainAtOnce()
    {
        int port = FreePort();
        for (int i = 0; i < 5; i++) new RoomSign(port, 42, "PC", 4, () => 1).Close();
    }

    [Test]
    public void NonsenseIsNotAnswered()
    {
        int port = FreePort();
        var sign = new RoomSign(port, 42, "PC", 4, () => 1);
        using (var stranger = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
        {
            var to = new IPEndPoint(IPAddress.Loopback, port);
            foreach (var d in new[] { new byte[0], new byte[] { 1 }, new byte[900] }) stranger.Send(d, d.Length, to);
            Assert.IsFalse(stranger.Client.Poll(300000, SelectMode.SelectRead));
            stranger.Send(Nearby.Question, 4, to);
            Assert.IsTrue(stranger.Client.Poll(3000000, SelectMode.SelectRead), "and it still works after that");
        }
        sign.Close();
    }

    [Test]
    public void NonsenseIsNotARoom()
    {
        var good = Nearby.Answer(new OpenRoom { Id = 7, Version = 42, Name = "PC", Here = 1, Most = 4 });
        Assert.IsTrue(Nearby.Read(good, IPAddress.Loopback, out _));
        for (int n = 0; n < good.Length; n++) Assert.IsFalse(Nearby.Read(good[..n], IPAddress.Loopback, out _), $"only {n} bytes of it");
        Assert.IsFalse(Nearby.Read(Nearby.Question, IPAddress.Loopback, out _));
    }

    [Test]
    public void OtherVersionsCanReadAnAnswer()
    {
        // As the first version with this sent it. If this fails, older versions no longer see our rooms, or we theirs.
        var first = new byte[] { (byte)'1', (byte)'v', (byte)'1', (byte)'!', 42, 0, 0, 0, 0, 0, 0, 0, 7, 0, 0, 0, 0, 0, 0, 0, 2, 4, 2, (byte)'P', (byte)'C' };
        Assert.IsTrue(Nearby.Read(first, IPAddress.Parse("192.168.1.5"), out var room));
        Assert.AreEqual((42ul, 7ul, 2, 4, "PC", "192.168.1.5"), (room.Version, room.Id, room.Here, room.Most, room.Name, room.Address));
        var now = Nearby.Answer(room);
        Assert.AreEqual(first, now[..first.Length]);
    }

    [Test]
    public void NamesFitOnTheScreen()
    {
        string Shown(string name) => Nearby.Read(Nearby.Answer(new OpenRoom { Name = name }), IPAddress.Loopback, out var room) ? room.Name : null;
        Assert.AreEqual("size=99Big", Shown("<size=99>Big\n"));
        Assert.AreEqual(20, Shown(new string('x', 500)).Length);
        Assert.AreEqual("A friend's PC", Shown(" <> "));
        Assert.AreEqual("A friend's PC", Shown(null));
    }

    [TestCase("192.168.1.23", "255.255.255.0", "192.168.1.255")]
    [TestCase("10.20.30.40", "255.0.0.0", "10.255.255.255")]
    [TestCase("172.16.5.4", "255.255.252.0", "172.16.7.255")]
    [TestCase("100.101.102.103", "255.255.255.255", null)] // Tailscale
    [TestCase("192.168.1.23", "0.0.0.0", null)]
    [TestCase("192.168.1.23", null, null)]
    public void EverybodyOnANetwork(string address, string mask, string all) =>
        Assert.AreEqual(all, Nearby.Everybody(IPAddress.Parse(address), mask != null ? IPAddress.Parse(mask) : null)?.ToString());

    // ------------------------------------------------------------------ the line over Steam, with a pretend Steam in between

    /// <summary>One end of a line that delivers at once, or not at all while it's Stuck.</summary>
    class FakeWire : PacketStream
    {
        public FakeWire Other;
        public volatile bool Stuck;
        public int Longest_;
        readonly System.Collections.Generic.Queue<byte[]> inbox = new(), held = new();
        int under;
        volatile bool ended;
        public int Held => Volatile.Read(ref under);

        public static (FakeWire, FakeWire) Pair()
        {
            FakeWire a = new FakeWire(), b = new FakeWire();
            a.Other = b; b.Other = a;
            return (a, b);
        }

        public void Free()
        {
            lock (held)
            {
                Stuck = false;
                while (held.Count > 0) { var d = held.Dequeue(); lock (Other.inbox) Other.inbox.Enqueue(d); }
                Volatile.Write(ref under, 0);
            }
        }

        protected override bool Put(byte[] data, int count)
        {
            Longest_ = Math.Max(Longest_, count);
            var d = data.AsSpan(0, count).ToArray();
            lock (held)
            {
                if (Stuck) { held.Enqueue(d); under += count; }
                else lock (Other.inbox) Other.inbox.Enqueue(d);
            }
            return true;
        }
        protected override byte[] Take() { lock (inbox) return inbox.Count > 0 ? inbox.Dequeue() : null; }
        protected override int UnderWay => Held;
        protected override bool Gone => ended;
        protected override void HangUp() => Other.ended = true;
    }

    [Test]
    public void OverSteamLettersArriveWhateverTheirSize()
    {
        var (a, b) = FakeWire.Pair();
        Link one = new Link(a), two = new Link(b);
        foreach (int size in new[] { 0, 1, PacketStream.Longest, 300000 })
        {
            var body = new byte[size];
            new Random(size).NextBytes(body);
            one.Send(new Letter { Kind = Mail.Snapshot, From = 1, Match = 2, Body = body });
            Letter got = default;
            Assert.IsTrue(Soon(() => two.TryTake(Mail.Snapshot, out got)), size + " bytes");
            Assert.AreEqual(body, got.Body);
        }
        Assert.LessOrEqual(a.Longest_, PacketStream.Longest);
        one.Close();
        Assert.IsTrue(Soon(() => !two.IsOpen));
        Assert.IsFalse(two.Strange);
    }

    [Test]
    public void OverSteamASlowLineSkipsOldPictures()
    {
        var (a, b) = FakeWire.Pair();
        Link one = new Link(a), two = new Link(b);
        Assert.IsTrue(Soon(() => one.Quiet < 1f && two.Quiet < 1f));
        a.Stuck = true;
        for (int i = 1; i <= 60; i++)
        {
            one.Send(new Letter { Kind = Mail.Snapshot, Match = (byte)i, Body = new byte[20000] });
            Thread.Sleep(5);
        }
        Assert.LessOrEqual(a.Held, PacketStream.MostUnderWay);
        Assert.Greater(a.Held, 0);
        a.Free();
        int last = 0;
        Assert.IsTrue(Soon(() => { if (two.TryTake(Mail.Snapshot, out var got)) last = got.Match; return last == 60; }), "the newest one gets there");
        one.Close(); two.Close();
    }

    [Test]
    public void OverSteamAFullRoomSaysSo()
    {
        var (a, b) = FakeWire.Pair();
        var link = new Link(a);
        Link.TurnAway(b, new Letter { Kind = Mail.Room, From = 255, Body = new byte[0] });
        Letter got = default;
        Assert.IsTrue(Soon(() => link.TryTake(Mail.Room, out got)));
        Assert.AreEqual(255, got.From);
        Assert.IsTrue(Soon(() => !link.IsOpen));
        Assert.IsFalse(link.Strange);
    }

    [Test]
    public void ARoomInWords()
    {
        Assert.IsTrue(RoomWords.Read("ffffffffffffffff 2a 2 4", out var room));
        Assert.AreEqual((ulong.MaxValue, 42ul, 2, 4), (room.Version, room.Id, room.Here, room.Most));
        Assert.AreEqual("ffffffffffffffff 2a 2 4", RoomWords.Write(room));
        Assert.IsTrue(RoomWords.Read("1 2 3 4 whatever comes later", out _));
        foreach (var other in new[] { null, "", "hello", "1 2 3", "x y 1 4", "1 2 -1 4", "1 2 3 999" }) Assert.IsFalse(RoomWords.Read(other, out _), other);
    }
}
