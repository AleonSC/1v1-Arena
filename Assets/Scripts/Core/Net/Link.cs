using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;

/// <summary>
/// One TCP connection carrying length-prefixed messages, with a background reader and writer.
/// "Latest only" in both directions: every message we send is a full state (snapshot or input),
/// so if the network falls behind, older messages are simply skipped instead of queuing up lag.
/// </summary>
public class Link
{
    const int MaxMessage = 4 * 1024 * 1024;

    readonly TcpClient tcp;
    readonly NetworkStream stream;
    readonly object gate = new object();
    readonly AutoResetEvent wake = new AutoResetEvent(false);
    byte[] outgoing, incoming;
    volatile bool open = true;

    public bool IsOpen => open;

    public Link(TcpClient client)
    {
        tcp = client;
        tcp.NoDelay = true;
        stream = tcp.GetStream();
        new Thread(ReadLoop) { IsBackground = true, Name = "Link Read" }.Start();
        new Thread(WriteLoop) { IsBackground = true, Name = "Link Write" }.Start();
    }

    /// <summary>Queue a message, replacing any not yet sent.</summary>
    public void Send(byte[] message)
    {
        lock (gate) outgoing = message;
        wake.Set();
    }

    /// <summary>Take the newest received message, if one arrived since the last call.</summary>
    public bool TryTake(out byte[] message)
    {
        lock (gate) { message = incoming; incoming = null; }
        return message != null;
    }

    public void Close()
    {
        open = false;
        try { tcp.Close(); } catch { }
        wake.Set();
    }

    void ReadLoop()
    {
        try
        {
            var header = new byte[4];
            while (open)
            {
                ReadExact(header, 4);
                int length = BitConverter.ToInt32(header, 0);
                if (length < 0 || length > MaxMessage) throw new IOException("Bad message length");
                var body = new byte[length];
                ReadExact(body, length);
                lock (gate) incoming = body;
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

    void WriteLoop()
    {
        try
        {
            while (open)
            {
                wake.WaitOne(100);
                byte[] message;
                lock (gate) { message = outgoing; outgoing = null; }
                if (message == null) continue;
                stream.Write(BitConverter.GetBytes(message.Length), 0, 4);
                stream.Write(message, 0, message.Length);
            }
        }
        catch { }
        Close();
    }
}
