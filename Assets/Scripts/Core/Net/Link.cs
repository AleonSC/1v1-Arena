using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;

/// <summary>
/// What a message is about, by its first byte. Hello: which version of the game this is (see Link.Version). It's the first thing
/// either end says, and goes on being said while there is nothing else, as a sign of life.
/// </summary>
public enum Mail : byte { Hello = 0xF0, Room = 0xF1, Snapshot = 0xF2, Input = 0xF3 }
// Versions from before there was a Hello used 0xE9 and lower: they are told apart by that alone.

/// <summary>One message. From: whose it is, by their number in the room. Match: which of their matches it belongs to.</summary>
public struct Letter
{
    public Mail Kind;
    public byte From, Match;
    public byte[] Body;
}

/// <summary>
/// One TCP connection carrying length-prefixed messages, with a background reader and writer.
/// "Latest only" in both directions: every message we send is a full state (room, snapshot or input), so if the network falls
/// behind, older messages of that kind are simply skipped instead of queuing up lag.
///
/// A computer that goes to sleep or drops off the network doesn't hang up: its line just goes quiet. The writer says hello every
/// second on a thread of its own, however busy the game is, so a line that stays quiet has nobody at the other end.
/// </summary>
public class Link
{
    const int MaxMessage = 4 * 1024 * 1024, Head = 3, Kinds = 4;
    /// <summary>In milliseconds: how often there is a sign of life, and how long a line may be quiet before it counts as gone.</summary>
    const int HelloEvery = 1000, GoneAfter = 8000;

    /// <summary>What two machines have to agree on to play together. The other end's has to be the same. Set before the first line opens.</summary>
    public static ulong Version;
    static Letter Hello => new Letter { Kind = Mail.Hello, Body = BitConverter.GetBytes(Version) };

    readonly TcpClient tcp;
    readonly NetworkStream stream;
    readonly object gate = new object();
    readonly AutoResetEvent wake = new AutoResetEvent(false);
    readonly Letter[] outgoing = new Letter[Kinds], incoming = new Letter[Kinds];
    readonly Action<Letter> passOn;
    volatile bool open = true, strange;
    volatile int heardAt = Environment.TickCount;

    /// <summary>Somebody is there. To be asked often: that's what notices a line that has gone dead. (Unity's sockets don't always keep to a timeout of their own.)</summary>
    public bool IsOpen
    {
        get
        {
            if (open && Quiet * 1000f > GoneAfter) Close();
            return open;
        }
    }
    /// <summary>The other end speaks another version's language, or hung up on ours.</summary>
    public bool Strange => strange;
    /// <summary>For how many seconds nothing has come in.</summary>
    public float Quiet => unchecked(Environment.TickCount - heardAt) / 1000f;

    /// <summary>passOn: gets every message as it arrives, on the reader's thread, to send it on without waiting for a frame.</summary>
    public Link(TcpClient client, Action<Letter> passOn = null)
    {
        this.passOn = passOn;
        tcp = client;
        tcp.NoDelay = true;
        stream = tcp.GetStream();
        new Thread(ReadLoop) { IsBackground = true, Name = "Link Read" }.Start();
        new Thread(WriteLoop) { IsBackground = true, Name = "Link Write" }.Start();
    }

    static int Slot(Mail kind) => kind - Mail.Hello;

    /// <summary>Queue a message, replacing one of its kind that hasn't been sent yet.</summary>
    public void Send(Letter letter)
    {
        lock (gate) outgoing[Slot(letter.Kind)] = letter;
        wake.Set();
    }

    /// <summary>Take the newest received message of a kind, if one arrived since the last call.</summary>
    public bool TryTake(Mail kind, out Letter letter)
    {
        lock (gate) { letter = incoming[Slot(kind)]; incoming[Slot(kind)] = default; }
        return letter.Body != null;
    }

    public void Close()
    {
        open = false;
        try { tcp.Close(); } catch { }
        wake.Set();
    }

    /// <summary>The last thing a connection hears that isn't kept.</summary>
    public static void TurnAway(TcpClient client, Letter last)
    {
        new Thread(() =>
        {
            try
            {
                client.NoDelay = true;
                client.SendTimeout = 1000;
                var to = client.GetStream();
                Write(to, Hello);
                Write(to, last);
                client.Client.Shutdown(SocketShutdown.Send);
                // Until they hang up: closing with their hello still unread would take ours back.
                var rest = new byte[256];
                for (int i = 0; i < 16 && client.Client.Poll(1000000, SelectMode.SelectRead) && to.Read(rest, 0, rest.Length) > 0; i++) { }
            }
            catch { }
            client.Close();
        }) { IsBackground = true, Name = "Turn away" }.Start();
    }

    void ReadLoop()
    {
        bool met = false;
        try
        {
            var header = new byte[4 + Head];
            while (open)
            {
                ReadExact(header, header.Length);
                int length = BitConverter.ToInt32(header, 0) - Head;
                if (length < 0 || length > MaxMessage) throw new IOException("Bad message length");
                var letter = new Letter { Kind = (Mail)header[4], From = header[5], Match = header[6], Body = new byte[length] };
                bool hello = letter.Kind == Mail.Hello;
                if (Slot(letter.Kind) < 0 || Slot(letter.Kind) >= Kinds || !met && !hello) { strange = true; throw new IOException("Another version"); }
                ReadExact(letter.Body, length);
                if (hello)
                {
                    if (length != 8 || BitConverter.ToUInt64(letter.Body, 0) != Version) { strange = true; throw new IOException("Another version"); }
                    met = true;
                    continue;
                }
                lock (gate) incoming[Slot(letter.Kind)] = letter;
                passOn?.Invoke(letter);
            }
        }
        catch { }
        if (!met && open) strange = true; // they've hung up without a hello, as older versions do when they hear ours
        Close();
    }

    void ReadExact(byte[] buffer, int count)
    {
        int offset = 0;
        while (offset < count)
        {
            int read = stream.Read(buffer, offset, count - offset);
            if (read <= 0) throw new IOException("Connection closed");
            heardAt = Environment.TickCount;
            offset += read;
        }
    }

    static void Write(NetworkStream to, Letter letter)
    {
        // In one go, or the head would travel in a packet of its own.
        var all = new byte[4 + Head + letter.Body.Length];
        BitConverter.GetBytes(Head + letter.Body.Length).CopyTo(all, 0);
        all[4] = (byte)letter.Kind; all[5] = letter.From; all[6] = letter.Match;
        letter.Body.CopyTo(all, 4 + Head);
        to.Write(all, 0, all.Length);
    }

    void WriteLoop()
    {
        try
        {
            Write(stream, Hello);
            int said = Environment.TickCount;
            while (open)
            {
                wake.WaitOne(100);
                if (unchecked(Environment.TickCount - said) >= HelloEvery) { Write(stream, Hello); said = Environment.TickCount; }
                for (int i = 0; i < Kinds; i++)
                {
                    Letter letter;
                    lock (gate) { letter = outgoing[i]; outgoing[i] = default; }
                    if (letter.Body != null) Write(stream, letter);
                }
            }
        }
        catch { }
        try { tcp.Close(); } catch { } // the reader notices, and does the rest
    }
}
