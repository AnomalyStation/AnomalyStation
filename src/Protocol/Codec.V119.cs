namespace Anomaly.Protocol;

// Version 119 (MessagesV119.cs, docs/ai/specs/protocol.md section 123):
//
//   ServerFile (server to client, Media): [u8 id = 46] [u8 kind 0 sound, 1 save] [str(1..256) name] [varuint length 1..MaxServerFileBytes] [bytes]
//     the name and the bytes pass ServerFileMessage.Check for the kind
//
// Every rule of the earlier codecs holds: TryDecode never throws, and a message that decodes encodes back to the same bytes.

public static partial class Codec
{
    /// <summary>Encodes a <see cref="ServerFileMessage"/> for the Media channel.</summary>
    public static byte[] Encode(ServerFileMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        string refused = ServerFileMessage.Check(message.Kind, message.Name, message.Bytes);
        if (refused != null)
            throw Bad("a ServerFile with " + refused);
        return EncodeToArray(16 + Limits.MaxServerFileNameBytes + message.Bytes.Length, (Span<byte> buffer) =>
        {
            var w = new WireWriter(buffer);
            w.WriteMessageId(MessageId.ServerFile);
            w.WriteByte((byte)message.Kind);
            w.WriteString(message.Name, Limits.MaxServerFileNameBytes);
            w.WriteVarUInt((ulong)message.Bytes.Length);
            w.WriteBytes(message.Bytes);
            return Finish(ref w, Limits.MaxServerFileMessageBytes);
        });
    }

    /// <summary>Decodes a <see cref="ServerFileMessage"/>.</summary>
    public static bool TryDecode(ReadOnlySpan<byte> message, out ServerFileMessage value, out ProtocolError error)
    {
        value = null;
        if (!Begin(message, MessageId.ServerFile, Limits.MaxServerFileMessageBytes, out error))
            return false;
        try
        {
            var r = new WireReader(message);
            r.ReadMessageId();
            byte kind = r.ReadByte();
            string name = r.ReadString(Limits.MaxServerFileNameBytes);
            ulong length = r.ReadVarUInt();
            if (length < 1 || length > Limits.MaxServerFileBytes)
                throw Bad("a ServerFile of " + length + " bytes");
            byte[] bytes = r.ReadBytes((int)length).ToArray();
            r.ExpectEnd();
            string refused = ServerFileMessage.Check((ServerFileKind)kind, name, bytes);
            if (refused != null)
                throw Bad("a ServerFile with " + refused);
            value = new ServerFileMessage((ServerFileKind)kind, name, bytes);
            return true;
        }
        catch (ProtocolException e)
        {
            value = null;
            error = e.Error;
            return false;
        }
    }
}
