namespace Anomaly.Protocol;

// Version 138 (MessagesV138.cs, docs/ai/specs/protocol.md sections 142 and 146):
//
//   GunReady (server to client, State): [u8 id = 52] [varint ready], and unless ready is 0:
//     [u8 flags: 1 repeats, 2 waits, 4 flash, 8 sound, 16 vary] [u8 rounds 1..] [u8 burst 1..] [varint gap] [varint again] [f32 kick] [varint push]
//     with flash [u32 colour]; with sound [string path] [u8 volume] [u8 muffle] [u8 environment]; [light muzzle]
//   then always [varint throws], and unless that is 0 [varint throw push]
//
// Every rule of the earlier codecs holds: TryDecode never throws, and a message that decodes encodes back to the same bytes.

public static partial class Codec
{
    private const byte GunRepeats = 1, GunWaits = 2, GunFlash = 4, GunSound = 8, GunVary = 16;

    /// <summary>Encodes a <see cref="GunReadyMessage"/> for the State channel.</summary>
    public static byte[] Encode(GunReadyMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        CheckGunReady(message);
        var bytes = new byte[Limits.MaxGunReadyBytes];
        var w = new WireWriter(bytes);
        w.WriteMessageId(MessageId.GunReady);
        w.WriteVarUInt((ulong)message.Ready);
        if (message.Ready != 0)
        {
            w.WriteByte((byte)((message.Repeats ? GunRepeats : 0) | (message.Waits ? GunWaits : 0) | (message.Flash ? GunFlash : 0)
                | (message.Sound != null ? GunSound : 0) | (message.Vary ? GunVary : 0)));
            w.WriteByte(message.Rounds);
            w.WriteByte(message.Burst);
            w.WriteVarUInt((ulong)message.Gap);
            w.WriteVarUInt((ulong)message.Again);
            w.WriteSingle(message.Kick);
            w.WriteVarUInt((ulong)message.Push);
            if (message.Flash)
                w.WriteUInt32(message.FlashRgba);
            if (message.Sound != null)
            {
                w.WriteString(message.Sound, Limits.MaxSoundPathBytes);
                w.WriteByte(message.Volume);
                w.WriteByte(message.Muffle);
                w.WriteByte(message.Environment);
            }
            WriteLight(ref w, message.Muzzle);
        }
        w.WriteVarUInt((ulong)message.Throws);
        if (message.Throws != 0)
            w.WriteVarUInt((ulong)message.ThrowPush);
        return bytes.AsSpan(0, Finish(ref w, Limits.MaxGunReadyBytes)).ToArray();
    }

    /// <summary>Decodes a <see cref="GunReadyMessage"/>.</summary>
    public static bool TryDecode(ReadOnlySpan<byte> message, out GunReadyMessage value, out ProtocolError error)
    {
        value = null;
        if (!Begin(message, MessageId.GunReady, Limits.MaxGunReadyBytes, out error))
            return false;
        try
        {
            var r = new WireReader(message);
            r.ReadMessageId();
            var read = new GunReadyMessage { Ready = ReadTick(ref r) };
            if (read.Ready != 0)
            {
                byte flags = r.ReadByte();
                if ((flags & ~(GunRepeats | GunWaits | GunFlash | GunSound | GunVary)) != 0)
                    throw Bad("a GunReady flags byte sets bits that are not defined");
                read = read with
                {
                    Repeats = (flags & GunRepeats) != 0,
                    Waits = (flags & GunWaits) != 0,
                    Flash = (flags & GunFlash) != 0,
                    Vary = (flags & GunVary) != 0,
                    Rounds = r.ReadByte(),
                    Burst = r.ReadByte(),
                    Gap = ReadRanged(ref r, 0, Limits.MaxGunTicks, "a GunReady gap"),
                    Again = ReadRanged(ref r, 0, Limits.MaxGunTicks, "a GunReady delay"),
                    Kick = r.ReadSingle(),
                    Push = ReadRanged(ref r, 0, Limits.MaxGunPush, "a GunReady push"),
                };
                if (read.Flash)
                    read = read with { FlashRgba = r.ReadUInt32() };
                if ((flags & GunSound) != 0)
                    read = read with { Sound = r.ReadString(Limits.MaxSoundPathBytes) ?? string.Empty, Volume = r.ReadByte(), Muffle = r.ReadByte(), Environment = r.ReadByte() };
                read = read with { Muzzle = ReadLight(ref r) };
            }
            read = read with { Throws = ReadTick(ref r) };
            if (read.Throws != 0)
                read = read with { ThrowPush = ReadRanged(ref r, 1, Limits.MaxGunPush, "a GunReady throw's push") };
            r.ExpectEnd();
            CheckGunReady(read);
            value = read;
            return true;
        }
        catch (ProtocolException e)
        {
            error = e.Error;
            return false;
        }

        static long ReadTick(ref WireReader r) => r.ReadVarUInt() is <= long.MaxValue and ulong tick ? (long)tick : throw Bad("a GunReady tick outside its range");
    }

    private static void CheckGunReady(GunReadyMessage m)
    {
        if (m.Throws < 0 || (m.Throws == 0 ? m.ThrowPush != 0 : m.ThrowPush is < 1 or > Limits.MaxGunPush))
            throw Bad("a GunReady throw that does not push, or a push without a throw");
        if (m.Ready == 0)
        {
            if (m with { Throws = 0, ThrowPush = 0 } != GunReadyMessage.None)
                throw Bad("a GunReady that never fires and says how");
            return;
        }
        if (m.Ready < 0 || m.Rounds < 1 || m.Burst < 1 || m.Gap is < 0 or > Limits.MaxGunTicks || m.Again is < 0 or > Limits.MaxGunTicks || m.Push is < 0 or > Limits.MaxGunPush)
            throw Bad("a GunReady number outside its range");
        Within(m.Kick, 0f, Limits.MaxGunKick, "a GunReady kick");
        if (BitConverter.SingleToInt32Bits(m.Kick) < 0)
            throw Bad("a GunReady kick of -0"); // decodes and encodes back to the same bytes
        if (!m.Flash && m.FlashRgba != 0)
            throw Bad("a GunReady colour without a flash");
        if (m.Sound == null ? m.Vary || m.Volume != 0 || m.Muffle != 0 || m.Environment != 0
            : m.Sound.Length == 0 || m.Volume > Limits.MaxSoundVolume || m.Environment > Limits.MaxSoundEnvironment + 1)
            throw Bad("a GunReady sound without a path or outside its range");
    }
}
