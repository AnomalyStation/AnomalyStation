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

public static partial class Codec
{
    /// <summary>Version 119: encodes a <see cref="KeyLayoutMessage"/> for the Control channel: [u8 id = 47] [count] ([string name] [count] ([string key])...)...</summary>
    public static byte[] Encode(KeyLayoutMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return EncodeToArray(Limits.MaxKeyLayoutMessageBytes, (Span<byte> buffer) =>
        {
            if (message.Entries.Length > Limits.MaxKeyLayoutEntries)
                throw Bad("a KeyLayout with too many keybindings");
            var w = new WireWriter(buffer);
            w.WriteMessageId(MessageId.KeyLayout);
            w.WriteVarUInt((uint)message.Entries.Length);
            foreach (KeyLayoutEntry entry in message.Entries)
            {
                if (!KeybindingNames.IsValid(entry.Name) || entry.Keys == null || entry.Keys.Length > Limits.MaxKeyLayoutKeys)
                    throw Bad("a KeyLayout entry outside its ranges");
                w.WriteString(entry.Name, Limits.MaxKeybindingNameBytes);
                w.WriteVarUInt((uint)entry.Keys.Length);
                foreach (string key in entry.Keys)
                {
                    if (!KeybindingNames.IsValidKeyCombo(key))
                        throw Bad("a KeyLayout key that is no key");
                    w.WriteString(key, Limits.MaxKeyComboBytes);
                }
            }
            return Finish(ref w, Limits.MaxKeyLayoutMessageBytes);
        });
    }

    /// <summary>Version 119: decodes a <see cref="KeyLayoutMessage"/>: bounded counts, valid names and keys.</summary>
    public static bool TryDecode(ReadOnlySpan<byte> message, out KeyLayoutMessage value, out ProtocolError error)
    {
        value = null;
        if (!Begin(message, MessageId.KeyLayout, Limits.MaxKeyLayoutMessageBytes, out error))
            return false;
        try
        {
            var r = new WireReader(message);
            r.ReadMessageId();
            var entries = new KeyLayoutEntry[r.ReadCount(Limits.MaxKeyLayoutEntries, 2)];
            for (int i = 0; i < entries.Length; i++)
            {
                string name = r.ReadString(Limits.MaxKeybindingNameBytes);
                if (!KeybindingNames.IsValid(name))
                    throw Bad("a KeyLayout name that is no keybinding name");
                var keys = new string[r.ReadCount(Limits.MaxKeyLayoutKeys, 1)];
                for (int k = 0; k < keys.Length; k++)
                {
                    keys[k] = r.ReadString(Limits.MaxKeyComboBytes);
                    if (!KeybindingNames.IsValidKeyCombo(keys[k]))
                        throw Bad("a KeyLayout key that is no key");
                }
                entries[i] = new KeyLayoutEntry(name, keys);
            }
            r.ExpectEnd();
            value = new KeyLayoutMessage(entries);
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
