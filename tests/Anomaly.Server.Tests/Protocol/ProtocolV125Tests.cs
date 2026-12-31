using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 125 (docs/ai/specs/protocol.md section 129): the Language action and KeyedText.</summary>
public class ProtocolV125Tests
{
    private static ActionMessage Language(bool localized) => new(7, ActionKind.Language, 0, ClickButton.None, ClickModifiers.None, null) { Localized = localized };

    [Fact]
    public void TheLanguageActionHasItsBytesAndRoundTrips()
    {
        Assert.True(ProtocolVersion.Current >= 125);
        Assert.Equal(35, (int)ActionKind.Language);
        Assert.True(ActionKinds.Last >= ActionKind.Language);
        Assert.Equal(new byte[] { 10, 7, 35, 1 }, Codec.Encode(Language(true))); // id 10, seq 7, kind 35, another language
        Assert.Equal(new byte[] { 10, 7, 35, 0 }, Codec.Encode(Language(false)));
        Assert.True(Codec.TryDecode(Codec.Encode(Language(true)), out ActionMessage back, out ProtocolError error), error.ToString());
        Assert.Equal((ActionKind.Language, true), (back.Kind, back.Localized));
        Assert.False(Codec.TryDecode(new byte[] { 10, 7, 35, 2 }, out ActionMessage _, out _));
        Assert.Throws<ProtocolException>(() => Codec.Encode(new ActionMessage(7, ActionKind.Emote, 0, ClickButton.None, ClickModifiers.None, "wave") { Localized = true }));
    }

    [Fact]
    public void AHelloCarriesTheLanguageFlag()
    {
        var hello = new Hello(ProtocolVersion.Current, "Alice", new SessionToken(5, 6), "token", WaitsForLoad: true, Localized: true);
        Assert.True(Codec.TryDecode(Codec.Encode(hello), out Hello back, out ProtocolError error), error.ToString());
        Assert.Equal(hello, back);
        Assert.True(Codec.TryDecode(Codec.Encode(hello with { Localized = false }), out back, out error), error.ToString());
        Assert.Equal((true, false), (back.WaitsForLoad, back.Localized));
    }

    [Fact]
    public void AKeyedTextRoundTripsWithItsRecords()
    {
        var inner = new TextRecord(Anomaly.Core.DmShim.TextKey.HashOf("test/broken"), new[] { new TextArg(TextArgKind.Name, "airlock", Gender: "neuter") });
        var record = new TextRecord(Anomaly.Core.DmShim.TextKey.HashOf("test/hits"), new[]
        {
            new TextArg(TextArgKind.Name, "Alice", Gender: "female"),
            new TextArg(TextArgKind.Nested, "broken airlock", Gender: "neuter", Nested: inner),
            new TextArg(TextArgKind.Name, "screwdriver", Gender: "neuter", Key: 0xFEDCBA9876543210UL),
            new TextArg(TextArgKind.Number, "3", 3f),
            new TextArg(TextArgKind.Raw, "what a player wrote"),
        });
        var message = new KeyedText("combat", "<span class='danger'>Alice hits ...</span>", new[] { new TextRun(2, record) });
        Assert.True(Codec.TryDecode(Codec.Encode(message), out KeyedText back, out ProtocolError error), error.ToString());
        Assert.Equal((message.Type, message.Html), (back.Type, back.Html));
        TextRun run = Assert.Single(back.Runs);
        Assert.Equal(2, run.Part);
        Assert.Equal(record.Key, run.Record.Key);
        Assert.Equal(record.Args.Select(a => (a.Kind, a.Text, a.Number, a.Gender, a.Key)), run.Record.Args.Select(a => (a.Kind, a.Text, a.Number, a.Gender, a.Key)));
        Assert.Equal(inner.Key, run.Record.Args[1].Nested.Key);
        Assert.Equal("neuter", Assert.Single(run.Record.Args[1].Nested.Args).Gender);
    }

    [Fact]
    public void EntityNamesRoundTripAndTheReplicaKeepsThem()
    {
        // an ID card: the name, the job (a text with its own key) and the frame round it
        var card = new TextRecord(5, [new TextArg(TextArgKind.Raw, "Ann's ID Card"), new TextArg(TextArgKind.Nested, " (Assistant)", Nested: new TextRecord(6, [new TextArg(TextArgKind.Raw, "Assistant")]))]);
        byte[] bytes = Codec.Encode(new EntityNamesMessage([new EntityName(70000, card), new EntityName(3, null)]));
        Assert.Equal(67, bytes.Length); // id, count; 3 of the entity, the flag and 59 of the record; the entity and the flag
        Assert.InRange(TextRecords.SizeOf(card), 59, TextRecords.MaxNameRecordBytes);
        Assert.True(Codec.TryDecode(bytes, out EntityNamesMessage back, out ProtocolError error), error.ToString());
        Assert.Equal(new[] { (70000L, (ulong?)5), (3L, null) }, back.Names.Select(n => (n.Entity, n.Record?.Key)));

        var replica = new ReplicaWorld();
        replica.Apply(new EntityNamesMessage([new EntityName(3, card)]));
        Assert.True(replica.TryApply(bytes, out _, out error), error.ToString());
        Assert.Equal((5UL, null), (replica.NameRecordOf(70000).Key, replica.NameRecordOf(3)));

        Assert.False(Codec.TryDecode(new byte[] { 51, 1, 0, 0 }, out back, out _)); // no entity
        Assert.False(Codec.TryDecode(new byte[] { 51, 1, 3, 2 }, out back, out _)); // an unknown flag
        Assert.False(Codec.TryDecode(bytes.AsSpan(0, bytes.Length - 1), out back, out _));
        Assert.Throws<ProtocolException>(() => Codec.Encode(new EntityNamesMessage([new EntityName(0, card)])));
    }

    [Fact]
    public void AWindowsUpdateCarriesTheRecordsOfItsTexts()
    {
        var sold = new TextRecord(5, [new TextArg(TextArgKind.Number, "3", 3), new TextArg(TextArgKind.Nested, "crate", Nested: new TextRecord(6, []))]);
        UiWindowMessage With(IReadOnlyDictionary<string, TextRecord> texts) => new()
        {
            Kind = UiWindowKind.Update, Window = 4, Interface = "Cargo", Title = "", Status = 2, Data = UiValue.ObjectOf(("message", UiValue.Of("Received 3 crate"))), Texts = texts,
        };
        byte[] bytes = Codec.Encode(With(new Dictionary<string, TextRecord> { ["Received 3 crate"] = sold, ["other"] = new TextRecord(7, []) }));
        Assert.True(Codec.TryDecode(bytes, out UiWindowMessage back, out ProtocolError error), error.ToString());
        Assert.Equal(["Received 3 crate", "other"], back.Texts.Keys);
        Assert.Equal((5UL, 3f, 6UL), (back.Texts["Received 3 crate"].Key, back.Texts["Received 3 crate"].Args[0].Number, back.Texts["Received 3 crate"].Args[1].Nested.Key));
        Assert.Equal(bytes, Codec.Encode(back));
        Assert.InRange(bytes.Length - Codec.Encode(With(null)).Length, 1, 2 + "Received 3 crate".Length + "other".Length + 2 + TextRecords.SizeOf(sold) + 9);

        Assert.Throws<ProtocolException>(() => Codec.Encode(With(new Dictionary<string, TextRecord>())));
        Assert.Throws<ProtocolException>(() => Codec.Encode(With(Enumerable.Range(0, TextRecords.MaxWindowTexts + 1).ToDictionary(i => "t" + i, _ => sold))));
        Assert.Throws<ProtocolException>(() => Codec.Encode(new UiWindowMessage { Kind = UiWindowKind.Close, Window = 4, Texts = back.Texts }));
        // one text told twice: "other" made "Received 3 crate" again is refused
        byte[] twice = Codec.Encode(With(new Dictionary<string, TextRecord> { ["same"] = new TextRecord(7, []), ["sane"] = new TextRecord(7, []) }));
        twice[^(1 + 8 + 2)] = (byte)'m'; // the "n" of "sane", before its key and its count
        Assert.False(Codec.TryDecode(twice, out UiWindowMessage _, out _));
    }

    [Fact]
    public void AHoverAnswerCarriesItsNamesRecord()
    {
        var record = new TextRecord(5, [new TextArg(TextArgKind.Raw, "Ann"), new TextArg(TextArgKind.Nested, "in", Nested: new TextRecord(6, []))]);
        var hints = new ContextHintsMessage { TargetKind = TargetKind.Entity, Target = 3, Name = "Ann's ID Card", HeldUse = "Use", NameRecord = record };
        Assert.True(Codec.TryDecode(Codec.Encode(hints), out ContextHintsMessage back, out ProtocolError error), error.ToString());
        Assert.Equal((hints.Name, hints.HeldUse, 5UL), (back.Name, back.HeldUse, back.NameRecord.Key));
        Assert.Equal(record.Args.Select(a => (a.Kind, a.Text, a.Nested?.Key)), back.NameRecord.Args.Select(a => (a.Kind, a.Text, a.Nested?.Key)));

        // the size the sender goes by is never under the real one
        byte[] plain = Codec.Encode(new ContextHintsMessage { TargetKind = TargetKind.Entity, Target = 3, Name = "Ann's ID Card", HeldUse = "Use" });
        Assert.InRange(TextRecords.SizeOf(record), Codec.Encode(hints).Length - plain.Length, TextRecords.MaxNameRecordBytes);
    }

    [Fact]
    public void AHoverAnswerCarriesTheRecordsOfItsLabels()
    {
        ContextHintsMessage Hints() => new() { TargetKind = TargetKind.Entity, Target = 3, Name = "table", EmptyHand = "Flip", HeldUse = "Use", HeldAlt = "Flip",
            Hints = { new ContextHint(ClickButton.Left, ClickModifiers.None, "Insert crowbar"), new ContextHint(ClickButton.Right, ClickModifiers.None, "what a player wrote") } };
        ContextHintsMessage hints = Hints();
        var insert = new TextRecord(7, [new TextArg(TextArgKind.Name, "crowbar", Gender: "neuter")]);
        hints.LabelRecords = new() { ["Insert crowbar"] = insert, ["Flip"] = new TextRecord(8, []), ["a label that was taken out"] = new TextRecord(9, []) };
        byte[] bytes = Codec.Encode(hints);
        Assert.True(Codec.TryDecode(bytes, out ContextHintsMessage back, out ProtocolError error), error.ToString());
        Assert.Equal(hints.Hints, back.Hints);
        Assert.Equal(("Flip", "Use", "Flip"), (back.EmptyHand, back.HeldUse, back.HeldAlt));
        Assert.Equal(new[] { ("Insert crowbar", 7UL), ("Flip", 8UL) }, back.LabelRecords.Select(r => (r.Key, r.Value.Key)));
        Assert.Equal("crowbar", Assert.Single(back.RecordOf("Insert crowbar").Args).Text);
        Assert.Null(back.RecordOf("Use"));

        // the size the sender goes by is never under the real one
        Assert.InRange(1 + hints.LabelRecords.Values.Take(2).Sum(r => 1 + TextRecords.SizeOf(r)), bytes.Length - Codec.Encode(Hints()).Length, TextRecords.MaxLabelRecordsBytes);

        // a record of a label that is not there, or a second one for a label, is refused
        byte[] plain = Codec.Encode(Hints());
        int count = plain.Length; // the records follow the tail's labels
        foreach (byte place in new byte[] { 4, 5 }) // the held alt's label, which is the empty hand's again; past the last
        {
            byte[] bad = (byte[])bytes.Clone();
            bad[^10] = place;
            Assert.Equal(2, bad[count]);
            Assert.Equal(place == 4, Codec.TryDecode(bad, out ContextHintsMessage _, out _));
        }
    }

    [Fact]
    public void AKeysHashIsTheSameEverywhere()
    {
        // FNV-1a, 64 bits, over the id's UTF-16 units as two bytes each: pinned, since the server and the client must agree
        Assert.Equal(14695981039346656037UL, Anomaly.Core.DmShim.TextKey.HashOf(""));
        Assert.Equal(0x089BE207B544F1E4UL, Anomaly.Core.DmShim.TextKey.HashOf("a"));
        Assert.NotEqual(Anomaly.Core.DmShim.TextKey.HashOf("game/a/kicks"), Anomaly.Core.DmShim.TextKey.HashOf("game/a/kicks-2"));
    }

    [Fact]
    public void TheReasonOfARefusalMayHaveARecordAfterItsText()
    {
        var plain = new DisconnectInfo(DisconnectReason.Kicked, "Kicked by Ann: spam");
        byte[] bytes = Codec.Encode(plain);
        Assert.True(Codec.TryDecode(bytes, out DisconnectInfo back, out ProtocolError error), error.ToString());
        Assert.Equal(plain, back); // as every older version writes it
        var record = new TextRecord(0x0123456789ABCDEFUL, new[] { new TextArg(TextArgKind.Raw, "Ann"), new TextArg(TextArgKind.Verbatim, "spam") });
        byte[] keyed = Codec.Encode(plain with { Record = record });
        Assert.Equal(bytes[1] | 0x80, keyed[1]);
        Assert.Equal(bytes[2..], keyed[2..bytes.Length]);
        Assert.InRange(keyed.Length - bytes.Length, 1, TextRecords.SizeOf(record));
        Assert.True(Codec.TryDecode(keyed, out back, out error), error.ToString());
        Assert.Equal((plain.Reason, plain.Text, record.Key), (back.Reason, back.Text, back.Record.Key));
        Assert.Equal(record.Args, back.Record.Args);
        Assert.False(Codec.TryDecode(keyed[..bytes.Length], out DisconnectInfo _, out _)); // the record that is announced is not there
        Assert.False(Codec.TryDecode(keyed[..^1], out DisconnectInfo _, out _)); // cut short
        Assert.False(Codec.TryDecode([.. keyed, 0], out DisconnectInfo _, out _)); // something after the record
    }

    [Fact]
    public void AKeyedTextKeepsWithinItsBounds()
    {
        TextRecord Deep(int depth) => new(1, new[] { depth <= 1 ? new TextArg(TextArgKind.Raw, "x") : new TextArg(TextArgKind.Nested, "x", Nested: Deep(depth - 1)) });
        KeyedText With(TextRecord record, int part = 0) => new(null, "x", new[] { new TextRun(part, record) });
        Codec.Encode(With(Deep(TextRecords.MaxDepth)));
        Assert.Throws<ProtocolException>(() => Codec.Encode(With(Deep(TextRecords.MaxDepth + 1))));
        Assert.Throws<ProtocolException>(() => Codec.Encode(With(null)));
        Assert.Throws<ProtocolException>(() => Codec.Encode(With(new TextRecord(1, new TextArg[TextRecords.MaxArgs + 1]))));
        Assert.Throws<ProtocolException>(() => Codec.Encode(With(Deep(1), TextRecords.MaxParts)));
        Assert.Throws<ProtocolException>(() => Codec.Encode(With(Deep(1), -1)));
        Assert.Throws<ProtocolException>(() => Codec.Encode(new KeyedText(null, "x", new TextRun[TextRecords.MaxRuns + 1])));
        // a line with no records is still a valid message
        Assert.True(Codec.TryDecode(Codec.Encode(new KeyedText("t", "x", null)), out KeyedText empty, out _));
        Assert.Empty(empty.Runs);
    }
}
