using System;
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
}
