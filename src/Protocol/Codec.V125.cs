namespace Anomaly.Protocol;

// Version 125: KeyedText and EntityNames (MessagesV125.cs).
public static partial class Codec
{
    /// <summary>Encodes a <see cref="KeyedText"/> for the Control channel.</summary>
    public static int Encode(in KeyedText message, Span<byte> destination)
    {
        var w = new WireWriter(destination);
        w.WriteMessageId(MessageId.KeyedText);
        w.WriteString(message.Type, Limits.MaxServerTextTypeBytes);
        w.WriteString(message.Html, Limits.MaxServerTextBytes);
        TextRun[] runs = message.Runs ?? Array.Empty<TextRun>();
        w.WriteCount(runs.Length, TextRecords.MaxRuns);
        foreach (TextRun run in runs)
        {
            if (run.Part < 0 || run.Part >= TextRecords.MaxParts)
                throw Bad("a text run's part out of range");
            w.WriteVarUInt((ulong)run.Part);
            WriteRecord(ref w, run.Record, 1);
        }
        return Finish(ref w, Limits.MaxOutboundMessageBytes);
    }

    /// <summary>The encoded <see cref="KeyedText"/>.</summary>
    public static byte[] Encode(in KeyedText message)
    {
        KeyedText copy = message;
        return EncodeToArray(Limits.MaxOutboundMessageBytes, (Span<byte> buffer) => Encode(copy, buffer));
    }

    /// <summary>Encodes an <see cref="EntityNamesMessage"/> for the State channel.</summary>
    public static byte[] Encode(EntityNamesMessage message) => EncodeToArray(TextRecords.MaxEntityNamesBytes, buffer =>
    {
        var w = new WireWriter(buffer);
        w.WriteMessageId(MessageId.EntityNames);
        w.WriteCount(message.Names.Length, TextRecords.MaxEntityNames);
        foreach (EntityName name in message.Names)
        {
            if (name.Entity < 1)
                throw Bad("a name of no entity");
            w.WriteVarUInt((ulong)name.Entity);
            w.WriteByte(name.Record == null ? (byte)0 : (byte)1);
            if (name.Record != null)
                WriteRecord(ref w, name.Record, 1);
        }
        return Finish(ref w, TextRecords.MaxEntityNamesBytes);
    });

    /// <summary>Decodes an <see cref="EntityNamesMessage"/>.</summary>
    public static bool TryDecode(ReadOnlySpan<byte> message, out EntityNamesMessage value, out ProtocolError error)
    {
        value = null;
        if (!Begin(message, MessageId.EntityNames, TextRecords.MaxEntityNamesBytes, out error))
            return false;
        try
        {
            var r = new WireReader(message);
            r.ReadMessageId();
            var names = new EntityName[r.ReadCount(TextRecords.MaxEntityNames, 2)];
            for (int i = 0; i < names.Length; i++)
            {
                long entity = ReadNonNegativeLong(ref r, "a named entity");
                byte made = r.ReadByte();
                if (entity == 0 || made > 1)
                    throw Bad("a name of no entity or with an unknown flag");
                names[i] = new EntityName(entity, made == 1 ? ReadRecord(ref r, 1) : null);
            }
            r.ExpectEnd();
            value = new EntityNamesMessage(names);
            return true;
        }
        catch (ProtocolException e)
        {
            error = e.Error;
            return false;
        }
    }

    private static void WriteRecord(ref WireWriter w, TextRecord record, int depth)
    {
        if (record == null)
            throw Bad("a text run without a record");
        if (depth > TextRecords.MaxDepth)
            throw Bad("a text record nested too deep");
        w.WriteUInt64(record.Key);
        TextArg[] args = record.Args ?? Array.Empty<TextArg>();
        w.WriteCount(args.Length, TextRecords.MaxArgs);
        foreach (TextArg arg in args)
        {
            if (arg.Kind > TextArgKind.Verbatim)
                throw Bad("a text argument of an unknown kind");
            w.WriteByte((byte)arg.Kind);
            w.WriteString(arg.Text, Limits.MaxServerTextBytes);
            if (arg.Kind == TextArgKind.Number)
                w.WriteSingle(arg.Number);
            if (arg.Kind is TextArgKind.Name or TextArgKind.Nested)
                w.WriteString(arg.Gender, TextRecords.MaxGenderBytes);
            if (arg.Kind == TextArgKind.Nested)
                WriteRecord(ref w, arg.Nested, depth + 1);
            if (arg.Kind == TextArgKind.Name)
                w.WriteUInt64(arg.Key);
        }
    }

    /// <summary>Decodes a <see cref="KeyedText"/>.</summary>
    public static bool TryDecode(ReadOnlySpan<byte> message, out KeyedText value, out ProtocolError error)
    {
        value = default;
        if (!Begin(message, MessageId.KeyedText, Limits.MaxOutboundMessageBytes, out error))
            return false;
        try
        {
            var r = new WireReader(message);
            r.ReadMessageId();
            string type = r.ReadString(Limits.MaxServerTextTypeBytes);
            string html = r.ReadString(Limits.MaxServerTextBytes);
            var runs = new TextRun[r.ReadCount(TextRecords.MaxRuns, 10)];
            for (int i = 0; i < runs.Length; i++)
            {
                ulong part = r.ReadVarUInt();
                if (part >= TextRecords.MaxParts)
                    throw Bad("a text run's part out of range");
                runs[i] = new TextRun((int)part, ReadRecord(ref r, 1));
            }
            r.ExpectEnd();
            value = new KeyedText(type, html, runs);
            return true;
        }
        catch (ProtocolException e)
        {
            value = default;
            error = e.Error;
            return false;
        }
    }

    private static TextRecord ReadRecord(ref WireReader r, int depth)
    {
        if (depth > TextRecords.MaxDepth)
            throw Bad("a text record nested too deep");
        ulong key = r.ReadUInt64();
        var args = new TextArg[r.ReadCount(TextRecords.MaxArgs, 2)];
        for (int i = 0; i < args.Length; i++)
        {
            var kind = (TextArgKind)r.ReadByte();
            if (kind > TextArgKind.Verbatim)
                throw Bad("a text argument of an unknown kind");
            string text = r.ReadString(Limits.MaxServerTextBytes);
            float number = kind == TextArgKind.Number ? r.ReadSingle() : 0;
            string gender = kind is TextArgKind.Name or TextArgKind.Nested ? r.ReadString(TextRecords.MaxGenderBytes) : null;
            TextRecord nested = kind == TextArgKind.Nested ? ReadRecord(ref r, depth + 1) : null;
            ulong nameKey = kind == TextArgKind.Name ? r.ReadUInt64() : 0;
            args[i] = new TextArg(kind, text, number, string.IsNullOrEmpty(gender) ? null : gender, nested, nameKey);
        }
        return new TextRecord(key, args);
    }
}
