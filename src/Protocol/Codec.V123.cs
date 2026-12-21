namespace Anomaly.Protocol;

// Version 123 (MessagesV123.cs, docs/ai/specs/protocol.md section 127):
//
//   InventoryFitsAsk (client to server, Control): [u8 id = 48] [varuint item >= 1]
//   InventoryFits (server to client, State): [u8 id = 49] [varuint item >= 1] [varuint slots, worn bits only] [u8 hands]
//     [count <= MaxStorageEntries] ([varuint storage >= 1])... [varuint strip window 0..MaxUiWindows]
//     [count <= MaxFitsStripKeys] ([str(1..MaxFitsStripKeyBytes) key])...; no keys without a window
//
// Every rule of the earlier codecs holds: TryDecode never throws, and a message that decodes encodes back to the same bytes.

public static partial class Codec
{
    /// <summary>Version 123: encodes an <see cref="InventoryFitsAskMessage"/> for the Control channel.</summary>
    public static byte[] Encode(InventoryFitsAskMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (message.Item < 1)
            throw Bad("an InventoryFitsAsk without an item");
        return EncodeToArray(Limits.MaxInventoryFitsAskBytes, (Span<byte> buffer) =>
        {
            var w = new WireWriter(buffer);
            w.WriteMessageId(MessageId.InventoryFitsAsk);
            w.WriteVarUInt((ulong)message.Item);
            return Finish(ref w, Limits.MaxInventoryFitsAskBytes);
        });
    }

    /// <summary>Version 123: decodes an <see cref="InventoryFitsAskMessage"/>.</summary>
    public static bool TryDecode(ReadOnlySpan<byte> message, out InventoryFitsAskMessage value, out ProtocolError error)
    {
        value = null;
        if (!Begin(message, MessageId.InventoryFitsAsk, Limits.MaxInventoryFitsAskBytes, out error))
            return false;
        try
        {
            var r = new WireReader(message);
            r.ReadMessageId();
            long item = ReadNonNegativeLong(ref r, "an InventoryFitsAsk's item");
            r.ExpectEnd();
            if (item < 1)
                throw Bad("an InventoryFitsAsk without an item");
            value = new InventoryFitsAskMessage(item);
            return true;
        }
        catch (ProtocolException e)
        {
            error = e.Error;
            return false;
        }
    }

    /// <summary>Version 123: encodes an <see cref="InventoryFitsMessage"/> for the State channel.</summary>
    public static byte[] Encode(InventoryFitsMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        CheckFits(message.Item, message.Slots, message.Hands, message.Storages, message.StripWindow, message.StripKeys);
        return EncodeToArray(Limits.MaxInventoryFitsBytes, (Span<byte> buffer) =>
        {
            var w = new WireWriter(buffer);
            w.WriteMessageId(MessageId.InventoryFits);
            w.WriteVarUInt((ulong)message.Item);
            w.WriteVarUInt((ulong)message.Slots);
            w.WriteByte((byte)message.Hands);
            w.WriteVarUInt((ulong)message.Storages.Length);
            foreach (long storage in message.Storages)
                w.WriteVarUInt((ulong)storage);
            w.WriteVarUInt((ulong)message.StripWindow);
            w.WriteVarUInt((ulong)message.StripKeys.Length);
            foreach (string key in message.StripKeys)
                w.WriteString(key, Limits.MaxFitsStripKeyBytes);
            return Finish(ref w, Limits.MaxInventoryFitsBytes);
        });
    }

    /// <summary>Version 123: decodes an <see cref="InventoryFitsMessage"/>.</summary>
    public static bool TryDecode(ReadOnlySpan<byte> message, out InventoryFitsMessage value, out ProtocolError error)
    {
        value = null;
        if (!Begin(message, MessageId.InventoryFits, Limits.MaxInventoryFitsBytes, out error))
            return false;
        try
        {
            var r = new WireReader(message);
            r.ReadMessageId();
            long item = ReadNonNegativeLong(ref r, "an InventoryFits' item");
            long slots = ReadNonNegativeLong(ref r, "an InventoryFits' slots");
            int hands = r.ReadByte();
            var storages = new long[r.ReadCount(Limits.MaxStorageEntries, 1)];
            for (int i = 0; i < storages.Length; i++)
                storages[i] = ReadNonNegativeLong(ref r, "an InventoryFits' storage");
            long window = ReadNonNegativeLong(ref r, "an InventoryFits' strip window");
            var keys = new string[r.ReadCount(Limits.MaxFitsStripKeys, 2)];
            for (int i = 0; i < keys.Length; i++)
                keys[i] = r.ReadString(Limits.MaxFitsStripKeyBytes);
            r.ExpectEnd();
            if (slots > int.MaxValue || window > Limits.MaxUiWindows)
                throw Bad("an InventoryFits out of range");
            CheckFits(item, (int)slots, hands, storages, (int)window, keys);
            value = new InventoryFitsMessage { Item = item, Slots = (int)slots, Hands = hands, Storages = storages, StripWindow = (int)window, StripKeys = keys };
            return true;
        }
        catch (ProtocolException e)
        {
            error = e.Error;
            return false;
        }
    }

    private static void CheckFits(long item, int slots, int hands, long[] storages, int window, string[] keys)
    {
        if (item < 1)
            throw Bad("an InventoryFits without an item");
        if ((slots & ~InventorySlots.Worn) != 0)
            throw Bad("an InventoryFits with a slot that is not worn");
        if (hands is < 0 or > (1 << Limits.MaxStorageHands) - 1)
            throw Bad("an InventoryFits with a hand out of range");
        if (storages == null || storages.Length > Limits.MaxStorageEntries || Array.Exists(storages, s => s < 1))
            throw Bad("an InventoryFits with a storage out of range");
        if (window is < 0 or > Limits.MaxUiWindows || keys == null || keys.Length > Limits.MaxFitsStripKeys || window == 0 && keys.Length > 0
            || Array.Exists(keys, k => string.IsNullOrEmpty(k)))
            throw Bad("an InventoryFits with a strip slot out of range");
    }
}
