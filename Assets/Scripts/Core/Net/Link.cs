using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;

/// <summary>What a message is about. The first byte of each: change them all whenever the format does, and other versions of the game are told apart.</summary>
public enum Mail : byte { Room = 0xEA, Snapshot = 0xEB, Input = 0xEC }
// 0xD0 and 0xE0 were the last ones that weren't sorted like this.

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
/// </summary>
public class Link
{
    const int MaxMessage = 4 * 1024 * 1024, Head = 3, Kinds = 3;

    readonly TcpClient tcp;
    readonly NetworkStream stream;
    readonly object gate = new object();
    readonly AutoResetEvent wake = new AutoResetEvent(false);
    readonly Letter[] outgoing = new Letter[Kinds], incoming = new Letter[Kinds];
    readonly Action<Letter> passOn;
    volatile bool open = true, strange;

    public bool IsOpen => open;
    /// <summary>The other end speaks another version's language.</summary>
    public bool Strange => strange;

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

    static int Slot(Mail kind) => kind - Mail.Room;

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
        try
        {
            client.NoDelay = true;
            client.SendTimeout = 1000;
            Write(client.GetStream(), last);
            client.Client.Shutdown(SocketShutdown.Send);
        }
        catch { }
        client.Close();
    }

    void ReadLoop()
    {
        try
        {
            var header = new byte[4 + Head];
            while (open)
            {
                ReadExact(header, header.Length);
                int length = BitConverter.ToInt32(header, 0) - Head;
                if (length < 0 || length > MaxMessage) throw new IOException("Bad message length");
                var letter = new Letter { Kind = (Mail)header[4], From = header[5], Match = header[6], Body = new byte[length] };
                if (Slot(letter.Kind) < 0 || Slot(letter.Kind) >= Kinds) { strange = true; throw new IOException("Another version"); }
                ReadExact(letter.Body, length);
                lock (gate) incoming[Slot(letter.Kind)] = letter;
                passOn?.Invoke(letter);
            }
        }
        catch { }
        Close();
    }

    void ReadExact(byte[] buffer, int count)
    {
        int offset = 0;
        while (offset < count)
        {
            int read = stream.Read(buffer, offset, count - offset);
            if (read <= 0) throw new IOException("Connection closed");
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
            while (open)
            {
                wake.WaitOne(100);
                for (int i = 0; i < Kinds; i++)
                {
                    Letter letter;
                    lock (gate) { letter = outgoing[i]; outgoing[i] = default; }
                    if (letter.Body != null) Write(stream, letter);
                }
            }
        }
        catch { }
        Close();
    }
}
