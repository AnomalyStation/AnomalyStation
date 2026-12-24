namespace Anomaly.Protocol;

// Version 125 (docs/ai/specs/protocol.md section 129): game text in the client's language.
// - Hello.Localized (flags bit 3): the same as the action below, known before the player joins, so the texts of the join carry their keys.
// - ActionKind.Language (client to server, Control): whether the client shows a language other than English
//   (ActionMessage.Localized). The server then sends that client its chat lines and balloon alerts as KeyedText.
// - MessageId.KeyedText (server to client, Control): a ServerText with, for the parts of the line the server
//   knows the making of, the text's key and the arguments behind the English text (docs/ai/specs/localization.md 3.4).
//   The client renders its language's text of that key with them; a part it has no translation for stays English.
// - ContextHintsMessage.NameRecord: the same for the name of the thing at the crosshair.
// - ContextHintsMessage.LabelRecords: the same for the labels of its actions.
// - MessageId.EntityNames (server to client, State): the same for the names the client shows without asking: mobs' and items', and what the own
//   hands and storages hold.
// - DisconnectInfo.Record: the same for why a connection was refused or closed.
// - UiWindowMessage.Texts: the same for the texts of a window's data, a paper's and a page's among them.
// - RunechatMessage.Record: the same for a line above a head whose words are the game's (an emote, a machine's speech).

/// <summary>What an argument of a <see cref="TextRecord"/> is, which decides how a client may translate it.</summary>
public enum TextArgKind : byte
{
    /// <summary>
    /// Text with no record: what a player wrote, or anything of unknown origin. It is shown as it is; if it holds tags, the parts
    /// between them are looked at like the parts of a line.
    /// </summary>
    Raw = 0,
    /// <summary>The bare name of an atom, with its gender: a language may put it in a grammatical form.</summary>
    Name = 1,
    /// <summary>A number: <see cref="TextArg.Text"/> is how English shows it, <see cref="TextArg.Number"/> chooses number forms.</summary>
    Number = 2,
    /// <summary>A text of the game with its own record (<see cref="TextArg.Nested"/>); <see cref="TextArg.Text"/> is its English.</summary>
    Nested = 3,
    /// <summary>What a player wrote, tags included: shown as it is, and nothing in it is looked up.</summary>
    Verbatim = 4,
}

/// <summary>One argument of a <see cref="TextRecord"/>.</summary>
/// <param name="Gender">tg's gender of the atom named (<c>male</c>, <c>female</c>, <c>neuter</c>, <c>plural</c>), for a name; else null.</param>
/// <param name="Key">For a name that is still the one the atom's type gives it, the hash of that name's key; else 0.</param>
public readonly record struct TextArg(TextArgKind Kind, string Text, float Number = 0, string Gender = null, TextRecord Nested = null, ulong Key = 0);

/// <summary>
/// The key and the arguments behind one English text. The key is sent as the 64-bit hash of its id (the core's
/// <c>TextKey.Hash</c>), not as text: the client has every text of its language by the same id.
/// </summary>
public sealed record TextRecord(ulong Key, TextArg[] Args);

/// <summary>
/// A part of a line's HTML with the record behind it. <paramref name="Part"/> is the part's place in the walk over
/// the line (<c>LocaleHtml.Translate</c> with a lookup that answers nothing visits the parts in a fixed order, the
/// same on both sides), so the part's text is not sent again.
/// </summary>
public readonly record struct TextRun(int Part, TextRecord Record);

/// <summary>
/// A <see cref="ServerText"/> with the keys and parameters of its parts, for a client that shows another language. The
/// server translates nothing and knows no language: the HTML is the English line, and each run names the key and
/// the arguments that made a part of it, which the client renders in its own language.
/// </summary>
public readonly record struct KeyedText(string Type, string Html, TextRun[] Runs);

/// <summary>The record behind the name of one thing; null when the thing has no such name any more.</summary>
public readonly record struct EntityName(long Entity, TextRecord Record);

/// <summary>
/// The records of names that code made with values ("Ann's ID Card (Assistant)"), by the thing's world id: the name itself travels where it always
/// does, in English. A name is told once, and again when it changes.
/// </summary>
public sealed record EntityNamesMessage(EntityName[] Names);

/// <summary>The bounds of <see cref="KeyedText"/>.</summary>
public static class TextRecords
{
    public const int MaxRuns = 64;
    public const int MaxArgs = 32;
    /// <summary>How deep a record may hold records; a deeper one is sent as plain text.</summary>
    public const int MaxDepth = 8;
    /// <summary>How many parts a line's walk may have for a run to name one.</summary>
    public const int MaxParts = 4096;
    public const int MaxGenderBytes = 16;
    /// <summary>The largest <see cref="ContextHintsMessage.NameRecord"/>, <see cref="RunechatMessage.Record"/> and <see cref="EntityName.Record"/>; the sender leaves a larger one out.</summary>
    public const int MaxNameRecordBytes = 2048;
    /// <summary>The most bytes the <see cref="ContextHintsMessage.LabelRecords"/> of one message take together; the sender leaves out what does not fit.</summary>
    public const int MaxLabelRecordsBytes = 2048;

    /// <summary>The most names of one <see cref="EntityNamesMessage"/>; the sender sends more in several.</summary>
    public const int MaxEntityNames = 64;
    public const int MaxEntityNamesBytes = 1 + 1 + MaxEntityNames * (10 + 1 + MaxNameRecordBytes);

    /// <summary>The most <see cref="UiWindowMessage.Texts"/> of one message, and that a server remembers to have told of one window; the sender tells the rest with the next update.</summary>
    public const int MaxWindowTexts = 1024;
    /// <summary>The largest record of a window's text (a whole report on a paper); the sender leaves a larger one out.</summary>
    public const int MaxWindowRecordBytes = 64 * 1024;
    /// <summary>The most bytes the texts of one message take together; the sender tells the rest with the next update.</summary>
    public const int MaxWindowTextsBytes = 256 * 1024;

    /// <summary>At most how many bytes <paramref name="record"/> takes on the wire.</summary>
    public static int SizeOf(TextRecord record)
    {
        int size = 8 + 1;
        foreach (TextArg arg in record.Args)
            size += 1 + 5 + System.Text.Encoding.UTF8.GetByteCount(arg.Text ?? "") + 1 + MaxGenderBytes + 8 + (arg.Nested == null ? 0 : SizeOf(arg.Nested));
        return size;
    }
}
