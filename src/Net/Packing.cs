using System.Buffers;
using System.Buffers.Binary;
using System.IO.Compression;
using Anomaly.Protocol;

namespace Anomaly.Net;

/// <summary>
/// Protocol version 120: a large server-to-client message travels compressed (a join's MapGrid and Snapshot are megabytes of
/// repeating records). The LiteNetLib server connection packs, the LiteNetLib client unpacks; the protocol's codecs never see
/// it. A packed message is <c>[u8 255] [u32 raw length, little endian] [Brotli bytes]</c>: 255 is no <see cref="MessageId"/>,
/// so the first byte tells it from a plain message. A server never unpacks, so a client cannot make it inflate anything.
/// </summary>
internal static class Packing
{
    /// <summary>The first byte of a packed message; never a <see cref="MessageId"/>.</summary>
    public const byte Marker = 255;

    /// <summary>Messages under this size go as they are: a tick's usual Delta is not worth the encoder's start.</summary>
    public const int MinBytes = 4096;

    /// <summary>The first byte of a part of a large message: <c>[u8 254] [u8 last 0|1] [bytes]</c>; never a <see cref="MessageId"/>.</summary>
    public const byte PartMarker = 254;

    /// <summary>The bytes of a part's header.</summary>
    public const int PartHeaderBytes = 2;

    /// <summary>The most bytes of a message in one part; a longer reliable server-to-client message (as sent: packed or not) leaves in parts.</summary>
    public const int PartBytes = 7000;

    /// <summary>The rate at which a connection's parts leave: about 300 packets a second, a MetaStation join in a little over a second.</summary>
    public const int PacedBytesPerSecond = 300 * 1024;

    /// <summary>The most a connection sends of its parts at once after a pause.</summary>
    public const int PacedBurstBytes = 16 * 1024;

    /// <summary>True when <paramref name="message"/> is a part of a large message.</summary>
    public static bool IsPart(ReadOnlySpan<byte> message) => message.Length > PartHeaderBytes && message[0] == PartMarker && message[1] <= 1;

    /// <summary>True for the last part of its message.</summary>
    public static bool IsLastPart(ReadOnlySpan<byte> message) => message[1] == 1;

    private const int HeaderBytes = 5;
    private const int Quality = 2; // fast: megabytes in a few milliseconds on the host thread
    private const int Window = 22;

    /// <summary>
    /// Packs <paramref name="message"/> into a rented buffer when that makes it smaller; the caller returns
    /// <paramref name="rented"/> to <see cref="ArrayPool{T}.Shared"/> after use.
    /// </summary>
    public static bool TryPack(ReadOnlySpan<byte> message, out byte[] rented, out int length)
    {
        rented = null;
        length = 0;
        if (message.Length < MinBytes)
            return false;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(HeaderBytes + BrotliEncoder.GetMaxCompressedLength(message.Length));
        if (BrotliEncoder.TryCompress(message, buffer.AsSpan(HeaderBytes), out int written, Quality, Window) && HeaderBytes + written < message.Length)
        {
            buffer[0] = Marker;
            BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(1), (uint)message.Length);
            rented = buffer;
            length = HeaderBytes + written;
            return true;
        }

        ArrayPool<byte>.Shared.Return(buffer);
        return false;
    }

    /// <summary>True when <paramref name="message"/> starts as a packed message does.</summary>
    public static bool IsPacked(ReadOnlySpan<byte> message) => message.Length > HeaderBytes && message[0] == Marker;

    /// <summary>
    /// Unpacks a packed message into a rented buffer (the caller returns it); false when the bytes are not what
    /// <see cref="TryPack"/> writes or claim more than <see cref="Limits.MaxOutboundMessageBytes"/>.
    /// </summary>
    public static bool TryUnpack(ReadOnlySpan<byte> message, out byte[] rented, out int length)
    {
        rented = null;
        length = 0;
        if (!IsPacked(message))
            return false;
        uint raw = BinaryPrimitives.ReadUInt32LittleEndian(message.Slice(1));
        if (raw < MinBytes || raw > Limits.MaxOutboundMessageBytes)
            return false;
        byte[] buffer = ArrayPool<byte>.Shared.Rent((int)raw);
        if (BrotliDecoder.TryDecompress(message.Slice(HeaderBytes), buffer.AsSpan(0, (int)raw), out int written) && written == (int)raw)
        {
            rented = buffer;
            length = written;
            return true;
        }

        ArrayPool<byte>.Shared.Return(buffer);
        return false;
    }
}
