using System;
using System.IO;
using System.Threading;

/// <summary>
/// A connection that carries whole packets, reliably and in order, dressed up as the plain stream that a Link reads and writes.
/// What the packets travel over is up to whoever fills in the rest: Steam, see SteamLine.
///
/// A socket makes whoever writes wait until there's room. Such a connection would take everything at once and queue it, and
/// the picture would fall further and further behind. So Write waits here, until most of what we've sent has arrived.
/// </summary>
public abstract class PacketStream : Stream
{
    /// <summary>In bytes: the longest packet, and how much may be on its way.</summary>
    public const int Longest = 32 * 1024, MostUnderWay = 64 * 1024;

    byte[] packet;
    int at;
    volatile bool closed;

    /// <summary>Sends the first `count` bytes. False if there's no room for them now.</summary>
    protected abstract bool Put(byte[] data, int count);
    /// <summary>The next packet, or null if none has come in.</summary>
    protected abstract byte[] Take();
    /// <summary>How many bytes haven't arrived yet, as far as we know.</summary>
    protected abstract int UnderWay { get; }
    /// <summary>The other end has hung up, or can't be reached any more. What came in before that can still be taken.</summary>
    protected abstract bool Gone { get; }
    /// <summary>Called once.</summary>
    protected abstract void HangUp();

    /// <summary>Waits for something to come in. 0: that was all.</summary>
    public override int Read(byte[] buffer, int offset, int count)
    {
        while (packet == null || at == packet.Length)
        {
            if (closed) return 0;
            bool gone = Gone; // before we look: the last packet may come in between the two
            packet = Take();
            at = 0;
            if (packet != null) continue;
            if (gone) return 0;
            Thread.Sleep(1);
        }
        int n = Math.Min(count, packet.Length - at);
        Buffer.BlockCopy(packet, at, buffer, offset, n);
        at += n;
        return n;
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        while (count > 0)
        {
            int n = Math.Min(count, Longest);
            var piece = new byte[n];
            Buffer.BlockCopy(buffer, offset, piece, 0, n);
            while (true)
            {
                if (closed || Gone) throw new IOException("Connection closed");
                if (UnderWay + n <= MostUnderWay && Put(piece, n)) break;
                Thread.Sleep(1);
            }
            offset += n;
            count -= n;
        }
    }

    protected override void Dispose(bool disposing)
    {
        lock (this)
        {
            if (closed) return;
            closed = true;
        }
        HangUp();
    }

    public override void Flush() { }
    public override bool CanRead => true;
    public override bool CanWrite => true;
    public override bool CanSeek => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
}
