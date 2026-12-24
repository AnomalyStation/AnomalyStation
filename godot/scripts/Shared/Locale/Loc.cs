using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Locale;
using Tx = Anomaly.Client.Texts.client_Shared_Locale_Loc;

namespace Anomaly.Client.Shared;

/// <summary>
/// The interface language of this client (docs/ai/specs/localization.md). English text is the key everywhere: code
/// keeps building, comparing and storing English, and the text is translated only where it is drawn. With no
/// language set, or for a text the language lacks, the English text is shown.
/// </summary>
public static class Loc
{
    /// <summary>The language in use; null for English.</summary>
    public static LocaleData Current { get; private set; }

    /// <summary>The language's game messages, by key; null for English or a language that has none.</summary>
    public static FluentMessages Messages { get; private set; }

    /// <summary>The code of the language in use (<c>en</c> for English).</summary>
    public static string Code => Current?.Code ?? "en";

    /// <summary>Raised after the language changed, for views that keep drawn text.</summary>
    public static event Action Changed;

    /// <summary>
    /// When set, every text that was looked up and has no translation is collected here: the list of what a played
    /// session showed in English (<c>--locale-misses</c>).
    /// </summary>
    public static HashSet<string> Missed;

    public static void Set(LocaleData language, FluentMessages messages = null)
    {
        lock (Cache) Cache.Clear();
        Names.Clear();
        if (language != null && messages != null) ReadKeys();
        Messages = language == null ? null : messages;
        Current = language;
        Changed?.Invoke();
    }

    /// <summary>The translation of an English text, or the text itself.</summary>
    public static string T(string english) => Find(english) ?? english;

    /// <summary>
    /// The text of <paramref name="key"/> with its values, in the language in use; in English the text with each value
    /// put in as <c>+</c> would. A number stays a number, so the language chooses its plural form by it; a value that is
    /// a text is translated too. A language that lacks the message shows English.
    /// </summary>
    public static string T(TextKey key, params object[] args)
    {
        args ??= [null];
        var shown = new object[args.Length];
        for (int i = 0; i < args.Length; i++) shown[i] = args[i]?.ToString() ?? "";
        var (group, name) = Entry(key);
        if (Messages is not { } messages) return I18n.T(key, shown);
        if (!messages.Has(group, name))
        {
            // the English frame around values that are still shown in the language ("▸ " + a page's title)
            for (int i = 0; i < shown.Length; i++) shown[i] = T((string)shown[i]);
            return I18n.T(key, shown);
        }
        var values = new LocaleArg[args.Length];
        for (int i = 0; i < args.Length; i++)
        {
            var text = (string)shown[i];
            // windows pass many numbers already written out; one that reads back the same is still a number
            values[i] = Messages is { } language && RecordOf(text) is { } record
                    ? ArgsOf(language, new Anomaly.Protocol.TextRecord(0, [new(Anomaly.Protocol.TextArgKind.Nested, text, Nested: record)]), Walk)[0]
                : double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double number)
                    && number.ToString(System.Globalization.CultureInfo.InvariantCulture) == text ? new LocaleArg(text, number)
                // a name keeps its entry, for its grammatical forms
                : EntryOf(text) != null ? new LocaleArg(text)
                : new LocaleArg(T(text)) { Raw = true, English = text };
        }
        return messages.Render(group, name, values) ?? I18n.T(key, shown);
    }

    // What Find answered for each text asked (null: no translation). Labels are asked for again on every redraw
    // and layout, so the answer is remembered; texts that change all the time (counters) only fill it, so it is
    // emptied when it grows large.
    private static readonly Dictionary<string, string> Cache = new(StringComparer.Ordinal);
    private const int CacheLimit = 20000;

    /// <summary>
    /// The translation of an English text, or null when the language has none (or English is in use). A text that
    /// is no key as a whole is tried in parts, as interface code builds labels: <c>Name: value</c>, <c>Name (Job)</c> and the like
    /// by the texts on both sides, a list of names or a name with its count (<c>2x crowbar</c>) by the names, and a text with marks
    /// or numbers around it (<c>▸ Display</c>, <c>folder #12</c>) by its words.
    /// </summary>
    public static string Find(string english)
    {
        if (Messages == null || string.IsNullOrEmpty(english)) return null;
        lock (Cache)
        {
            if (Cache.TryGetValue(english, out string known)) return known;
            string found = Label(english) ?? Parts(english, record: true);
            if (Cache.Count >= CacheLimit) Cache.Clear();
            Cache[english] = found;
            return found;
        }
    }

    /// <summary>
    /// True when a search box's words are in the texts of window data, in their English or as the player sees them. Ignores case.
    /// </summary>
    public static bool Matches(string search, params string[] english)
        => string.Join(" ", english).Contains(search, StringComparison.OrdinalIgnoreCase)
            || english.Any(text => Find(text)?.Contains(search, StringComparison.OrdinalIgnoreCase) == true);

    /// <summary>
    /// How a list of the game's texts is sorted: as the player sees them, in English by their characters as tgui sorts.
    /// </summary>
    public static IComparer<string> Order => OrderOr(StringComparer.Ordinal);

    /// <summary><see cref="Order"/> for a list that sorts its English in another way.</summary>
    public static IComparer<string> OrderOr(IComparer<string> english)
        => Messages == null ? english : Comparer<string>.Create((a, b) => string.Compare(T(a), T(b), StringComparison.OrdinalIgnoreCase));

    // A whole text of the interface: a job's title stands alone in many windows, so there it is more than a word of a sentence; so do a plant and a piece of a stack.
    private static string Label(string text, bool jobs = true) => (Made(text) is { } made ? Settled(made) : null) ?? Whole(text) ?? (jobs ? JobTitle(text) : null);

    // The records of the texts that windows' data holds and the game made with values, by their English, the oldest first.
    private static readonly Dictionary<string, Anomaly.Protocol.TextRecord> MadeTexts = new(StringComparer.Ordinal);
    private static readonly Queue<string> MadeOrder = new();
    // shortcut: a window that stays open while this many other texts arrive shows its oldest ones in English, raise it if that is ever seen
    private const int MadeLimit = 20000;

    /// <summary>
    /// Remembers the records that came with a window's data (<see cref="Anomaly.Protocol.UiWindowMessage.Texts"/>): from now on their English is
    /// shown in the language wherever a window draws it, alone or as a part of a label.
    /// </summary>
    public static void Learn(IReadOnlyDictionary<string, Anomaly.Protocol.TextRecord> texts)
    {
        if (texts == null) return;
        lock (Cache)
        {
            foreach ((string english, Anomaly.Protocol.TextRecord record) in texts)
            {
                if (!MadeTexts.ContainsKey(english)) MadeOrder.Enqueue(english);
                MadeTexts[english] = record;
            }
            while (MadeTexts.Count > MadeLimit) MadeTexts.Remove(MadeOrder.Dequeue());
            // what was looked up before its record came; a settled text answers itself and stays
            foreach ((string english, string found) in Cache)
                if (!ReferenceEquals(english, found)) Cache.Remove(english);
        }
    }

    private static Anomaly.Protocol.TextRecord RecordOf(string text)
    {
        lock (Cache) return MadeTexts.GetValueOrDefault(text);
    }

    private static string Made(string text) => RecordOf(text) is { } record ? Render(Framed(record), Walk) : null;

    // the texts of the game in a piece of its HTML
    private static string Walk(string html) => LocaleHtml.Translate(html, part => Whole(part));

    private static string JobTitle(string text)
    {
        foreach (TextKey key in _words[text])
            if ((key.Id.StartsWith("misc/jobs/", StringComparison.Ordinal) || key.Id.StartsWith("misc/things/", StringComparison.Ordinal)) && Entry(key) is var (group, name) && Messages.Has(group, name))
                return Messages.Render(group, name, null);
        return null;
    }

    private static readonly string[] Joints = [": ", " | ", " - "];

    // a name with its amount before or after it, as windows write it: "2x crowbar", "water 10u", "iron sheet 5x" (the space may be one that breaks no line)
    private static readonly System.Text.RegularExpressions.Regex Counted =
        new(@"^(\d[\d.]*x )(.+)$|^(.+)([ \u00A0]\d[\d.]*[xu])$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    // an amount with its unit, as windows write it: "10u", "293.15 K", "90.00 kW", "~3 s"
    private static readonly System.Text.RegularExpressions.Regex Amount =
        new(@"^(~?-?\d[\d.,\u2009]*(?:e[-+]?\d+)?) ?([A-Za-z]+)$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, TextKey> Units = new(StringComparer.Ordinal)
    {
        ["u"] = Tx.unit_u, ["s"] = Tx.unit_s, ["K"] = Tx.unit_k, ["L"] = Tx.unit_l, ["cr"] = Tx.unit_cr, ["mol"] = Tx.unit_mol, ["kPa"] = Tx.unit_kpa,
        ["W"] = Tx.unit_w, ["kW"] = Tx.unit_kw, ["MW"] = Tx.unit_mw, ["GW"] = Tx.unit_gw, ["J"] = Tx.unit_j, ["kJ"] = Tx.unit_kj, ["MJ"] = Tx.unit_mj, ["GJ"] = Tx.unit_gj,
        ["sheet"] = Tx.unit_sheets, ["sheets"] = Tx.unit_sheets,
    };

    private static string InUnits(string text)
        => Amount.Match(text) is { Success: true } amount && Units.TryGetValue(amount.Groups[2].Value, out TextKey unit) && Entry(unit) is var (group, name) && Messages.Has(group, name)
            ? T(unit, amount.Groups[1].Value) : null;

    private static string Parts(string text, bool record)
    {
        static string Part(string part) => Label(part) ?? Parts(part, record: false);

        if (InUnits(text) is { } measured) return measured;

        // a list of names: only when every one of them is known, for a sentence has commas too
        if (text.Contains(", "))
        {
            string[] names = text.Split(", ");
            int known = 0;
            while (known < names.Length && Part(names[known]) is { } name) names[known++] = name;
            if (known == names.Length) return string.Join(", ", names);
        }
        foreach (string joint in Joints)
        {
            int at = text.IndexOf(joint, StringComparison.Ordinal);
            if (at <= 0) continue;
            // a label may hold the joint itself ("Free look: face the aim: 0.5 s")
            for (int next = text.IndexOf(joint, at + joint.Length, StringComparison.Ordinal); next > 0; next = text.IndexOf(joint, next + joint.Length, StringComparison.Ordinal))
                if (Label(text.Substring(0, next)) != null) at = next;
            string head = text.Substring(0, at), tail = text.Substring(at + joint.Length);
            string headFound = Label(head) ?? (joint == ": " ? Whole(head + ":")?.TrimEnd(':') : null) ?? Words(head, record: false);
            string tailFound = Part(tail);
            if (headFound == null && tailFound == null) continue;
            if (headFound == null && record && joint == ": ") Miss(head);
            return (headFound ?? head) + joint + (tailFound ?? tail);
        }
        int open = text.EndsWith(')') ? text.LastIndexOf(" (", StringComparison.Ordinal) : -1;
        if (open > 0)
        {
            string head = text.Substring(0, open), inner = text.Substring(open + 2, text.Length - open - 3);
            string headFound = Part(head), innerFound = Part(inner);
            if (headFound != null || innerFound != null) return (headFound ?? head) + " (" + (innerFound ?? inner) + ")";
        }
        if (Counted.Match(text) is { Success: true } counted && Label(counted.Groups[2].Value + counted.Groups[3].Value) is { } thing)
            return counted.Groups[1].Value + thing + (counted.Groups[4].Value is { Length: > 1 } after && InUnits(after.Substring(1)) is { } volume ? after[0] + volume : counted.Groups[4].Value);
        return Words(text, record);
    }

    // the text between the first and the last letter, translated, with what is around it kept
    private static string Words(string text, bool record, bool jobs = true)
    {
        int start = 0, end = text.Length;
        while (start < end && !char.IsLetter(text[start])) start++;
        while (end > start && !char.IsLetter(text[end - 1])) end--;
        if (start == end) return null;
        string core = text.Substring(start, end - start);
        string found = start == 0 && end == text.Length ? null : Label(core, jobs);
        if (found == null)
        {
            if (record) Miss(core);
            return null;
        }
        return text.Substring(0, start) + found + text.Substring(end);
    }

    /// <summary>
    /// A say entry with its say-mode key as the server knows it: tg's keys are Latin letters after <c>:</c> or <c>.</c>
    /// (<c>:e</c> for the engineering channel), and a player typing in the language's keyboard layout presses the same
    /// key and gets another letter (<c>:у</c>). A <c>#</c> before it whispers and is no key: what follows it is the
    /// player's words, or a key and then the words.
    /// </summary>
    public static string SayKeys(string entry)
    {
        LocaleData lang = Current;
        int at = entry != null && entry.StartsWith('#') ? 1 : 0;
        if (lang == null || entry == null || entry.Length < at + 2 || (entry[at] != ':' && entry[at] != '.')) return entry;
        char key = lang.LatinKey(entry[at + 1]);
        return key == entry[at + 1] ? entry : entry.Substring(0, at + 1) + key + entry.Substring(at + 2);
    }

    // The game's keys by the hash the server names them with, read once, when a language other than English is set.
    private static Dictionary<ulong, TextKey> _keys;

    // The keys whose text takes no argument, by that text (ignoring case): how a name inside a message, and a text
    // that arrives with no key (a label in window data, a name tag, a line whose record the server no longer had),
    // is found. The interface's own texts come first, then its labels that the code holds with no key (misc/labels),
    // the emotes, the names of types, their descriptions, the other names, and the messages.
    private static ILookup<string, TextKey> _byText;

    // The words code passes into sentences (FluentMessages.IsWords), by their exact English. They are not in _byText: a whole
    // text that happens to be "he" is no pronoun.
    private static ILookup<string, TextKey> _words;

    private static void ReadKeys()
    {
        if (_keys != null) return;
        System.Type[] classes = [.. Anomaly.Client.Texts.TextKeyClasses.All, .. Anomaly.Core.Tg.Texts.TextKeyClasses.All];
        // each class reads its file when it is first used: on every core at once, four times faster than one by one
        // (here and not in the core, which starts no threads)
        System.Threading.Tasks.Parallel.ForEach(classes, type => System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(type.TypeHandle));
        Dictionary<ulong, TextKey> keys = TextKey.All(classes);
        ILookup<bool, TextKey> plain = keys.Values.Where(key => key.Shown != null).ToLookup(key => FluentMessages.IsWords(Entry(key).Group));
        // a plant's name ("Apple Tree") and a job are in small letters inside a sentence; a word that has them itself comes first
        TextKey[] words = [.. plain[true].OrderBy(key => key.Id, StringComparer.Ordinal)];
        _words = words.Select(key => (key.Shown, key))
            .Concat(words.Where(key => Entry(key).Group is "misc/things" or "misc/jobs" && key.Shown.ToLowerInvariant() != key.Shown).Select(key => (key.Shown.ToLowerInvariant(), key)))
            .ToLookup(word => word.Item1, word => word.key, StringComparer.Ordinal);
        _byText = plain[false].OrderBy(Rank).ToLookup(key => key.Shown, StringComparer.OrdinalIgnoreCase);
        _keys = keys;
    }

    private static int Rank(TextKey key)
        => key.Id.StartsWith("client/", StringComparison.Ordinal) ? -3
            : key.Id.StartsWith("misc/labels/", StringComparison.Ordinal) ? -2
            : key.Id.StartsWith("misc/emotes/", StringComparison.Ordinal) ? -1
            : key.Id.StartsWith("types/", StringComparison.Ordinal) ? (key.Id.EndsWith("--desc", StringComparison.Ordinal) ? 1 : 0)
            : key.Id.StartsWith("misc/names/", StringComparison.Ordinal) ? 2 : 3;

    private static bool IsName(TextKey key) => Rank(key) is 0 or 2;
    private static bool IsInterface(TextKey key) => Rank(key) < 0;

    // a key's id is its group, a slash and its name
    private static (string Group, string Name) Entry(TextKey key)
    {
        int slash = key.Id.LastIndexOf('/');
        return (key.Id.Substring(0, slash), key.Id.Substring(slash + 1));
    }

    // The key the language has a text for whose English is this one: the same text, else the same but for the case
    // of its first letter, else ignoring case. Only a name is matched ignoring case; any other text must be the same,
    // or the same with a capital that the entry's English lacks. With <c>of</c>, only the keys it accepts
    // are looked at. Null when there is none.
    private static TextKey KeyOf(FluentMessages messages, string english, Func<TextKey, bool> of = null)
    {
        if (messages == null || _byText == null || string.IsNullOrEmpty(english)) return null;
        TextKey found = null;
        int best = 0;
        foreach (TextKey key in _byText[english])
        {
            if (of?.Invoke(key) == false) continue;
            bool isName = IsName(key);
            string shown = key.Shown;
            int fit = shown == english ? 3 : string.CompareOrdinal(shown, 1, english, 1, english.Length) == 0 ? 2 : 1;
            if (!isName && (fit == 1 || (fit == 2 && !char.IsUpper(english[0])))) continue;
            var (group, name) = Entry(key);
            if (fit <= best || !messages.Has(group, name)) continue;
            found = key;
            best = fit;
        }
        return found;
    }

    /// <summary>
    /// The name's entry of the language in use whose English text is <paramref name="english"/>, or null: what a
    /// language's messages find the forms of a name by. Never a description or a message: a player may be called "Will".
    /// </summary>
    public static (string Group, string Name)? EntryOf(string english)
        => KeyOf(Messages, english, IsName) is { } key ? Entry(key) : null;

    /// <summary>
    /// The entry, in the language in use, of a word that code passes into sentences; null when there is none. A word that is a verb and
    /// a noun in English ("cut": to cut, a cut) has an entry for each: <paramref name="noun"/> says which one the sentence asks for.
    /// </summary>
    public static (string Group, string Name)? WordOf(string english, bool noun = false)
    {
        if (Messages is not { } messages || _words == null) return null;
        (string Group, string Name)? other = null;
        foreach (TextKey key in _words[english])
        {
            var entry = Entry(key);
            if (!messages.Has(entry.Group, entry.Name)) continue;
            if (entry.Group is "misc/verbs" or "misc/says" != noun) return entry;
            other ??= entry;
        }
        return other;
    }

    /// <summary>A word that code passes into sentences (a radio channel's name), in the language in use; the word itself when there is none.</summary>
    public static string Word(string english) => WordOf(english) is var (group, name) ? Messages?.Render(group, name, null) ?? english : english;

    /// <summary>
    /// A text the game shows in capitals, among the keys whose id begins with <paramref name="ids"/> (<c>misc/jobs/</c>, <c>types/area</c>),
    /// in the language in use and in capitals; the text itself when there is none.
    /// </summary>
    public static string Capitals(string english, string ids)
    {
        if (Messages is not { } messages || _words == null) return english;
        foreach (TextKey key in _byText[english].Concat(_words.Where(word => string.Equals(word.Key, english, StringComparison.OrdinalIgnoreCase)).SelectMany(word => word)))
            if (key.Id.StartsWith(ids, StringComparison.Ordinal) && Entry(key) is var (group, name) && messages.Has(group, name))
                return messages.Render(group, name, null)?.ToUpperInvariant() ?? english;
        return english;
    }

    /// <summary>The translation of a whole text of the game (a paper found in a ruin), never of a part of it: a player's own text stays as written.</summary>
    public static string TextOf(string english) => english == null ? null : Made(english) ?? Whole(english.Trim()) ?? english;

    /// <summary>A page of the game's HTML that a window shows, with the texts in it translated part by part.</summary>
    public static string Page(string html) => Messages == null ? html : LocaleHtml.Translate(html, part => Made(part) ?? Whole(part));

    // A text found with no key, by its English. tg capitalizes names and the starts of sentences in code, so a text
    // with a capital that the entry's own English lacks is shown with a capital.
    private static string Whole(string english, Func<TextKey, bool> of = null)
    {
        FluentMessages messages = Messages;
        if (KeyOf(messages, english, of) is not { } key) return null;
        var (group, name) = Entry(key);
        string text = messages.Render(group, name, null);
        return text != null && char.IsUpper(english[0]) && !char.IsUpper(key.Shown[0]) ? LocaleData.Capitalize(text) : text;
    }

    /// <summary>
    /// A line of the game's HTML with the text inside it translated. A part of the line that the server sent a
    /// record for (<paramref name="runs"/>) is rendered from the language's message of that key with the record's arguments,
    /// so names take their grammatical forms; any other part is translated when it is a key as a whole.
    /// </summary>
    public static string Html(string html, Anomaly.Protocol.TextRun[] runs = null)
    {
        if (Messages == null) return html;
        Action<string> missed = Missed == null ? null : text => Miss(text);
        if (runs == null || runs.Length == 0) return LocaleHtml.Translate(html, part => Whole(part), missed);

        // A run names its part by the part's place in the walk over the line: the same walk the server did, with a
        // lookup that answers nothing, gives the parts in that order.
        var parts = new List<string>();
        LocaleHtml.Translate(html, part => { parts.Add(part); return null; });
        var recorded = new Dictionary<string, Anomaly.Protocol.TextRecord>(StringComparer.Ordinal);
        foreach (Anomaly.Protocol.TextRun run in runs)
            if (run.Part < parts.Count) recorded.TryAdd(parts[run.Part], run.Record);
        // An argument that holds tags (a list of tags with tooltips) was put together from parts that have their own runs in this
        // line: they are rendered inside it too. The depth bounds a record whose argument is its own text.
        string Part(string part, int depth)
            => (recorded.TryGetValue(part, out Anomaly.Protocol.TextRecord record)
                ? Render(Framed(record), raw => depth < Anomaly.Protocol.TextRecords.MaxDepth ? LocaleHtml.Translate(raw, inner => Part(inner, depth + 1)) : raw) : null) ?? Whole(part);
        return LocaleHtml.Translate(html, part => Part(part, 1), missed);
    }

    // A text that is only its one value inside marks, and that value has no record: a description picked from a list of the types' data ("<i>[]</i>" in an
    // examine box). It is found by its English, as a text with no record is; never as a name.
    private static Anomaly.Protocol.TextRecord Framed(Anomaly.Protocol.TextRecord record)
        => record.Args is [{ Kind: Anomaly.Protocol.TextArgKind.Raw } value] && _keys.TryGetValue(record.Key, out TextKey key) && IsFrame(key) && Whole(value.Text, of => !IsName(of)) is { } found
            ? record with { Args = [value with { Text = found }] } : record;

    /// <summary>
    /// The name of a thing that the server sent with its record: rendered from it, else found by its English text as any other.
    /// Drawing code looks a name up again; the answer is itself.
    /// </summary>
    public static string Name(string english, Anomaly.Protocol.TextRecord record)
    {
        if (record == null || Rendered(record) is not { } name) return T(english);
        return name;
    }

    /// <summary>
    /// The name of a thing of the replica as drawing code looks it up with <see cref="T(string)"/>: rendered already when code made the name and
    /// the server sent its record, else the English text.
    /// </summary>
    public static string NameOf(Anomaly.Protocol.ReplicaWorld world, long entity, string english)
    {
        if (string.IsNullOrEmpty(english)) return english;
        if (world?.NameRecordOf(entity) is { } record) return Rendered(record) ?? english;
        // The name with no record is found by its English when drawn. What is found is settled here: the whole name, or the name
        // inside marks and numbers ("monkey (517)"). A thing's name is no label of a window, and taking it apart as one ("Name (Job)")
        // would translate half of what a player typed.
        if (Messages != null)
            lock (Cache)
                if (!Cache.ContainsKey(english)) Cache[english] = Whole(english) ?? Words(english, record: true, jobs: false);
        return english;
    }

    // The names rendered from their records in the language in use: a name tag asks every frame.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Anomaly.Protocol.TextRecord, string> Names = new();

    private static string Rendered(Anomaly.Protocol.TextRecord record)
    {
        if (!Names.TryGetValue(record, out string name))
        {
            name = Render(record, raw => raw);
            if (name == null) return null;
            Names.AddOrUpdate(record, name);
        }
        return Settled(name);
    }

    /// <summary>A text that is in the language already, for code that looks it up again (a label, a longer text): the answer is the text itself, so the words of a player in it are not taken for the game's.</summary>
    public static string Settled(string text)
    {
        lock (Cache) Cache[text] = text;
        return text;
    }

    private static readonly TextKey Joined = Anomaly.Core.Tg.Texts.__HELPERS__string_lists.joined;

    // A record in the language: null when the language has no message for its key. <tagged> translates an argument that holds tags.
    private static string Render(Anomaly.Protocol.TextRecord record, Func<string, string> tagged)
    {
        FluentMessages messages = Messages;
        return messages != null && _keys.TryGetValue(record.Key, out TextKey key) ? Render(messages, key, ArgsOf(messages, record, tagged)) : null;
    }

    private static LocaleArg[] ArgsOf(FluentMessages messages, Anomaly.Protocol.TextRecord record, Func<string, string> tagged)
    {
        // a text of the game put together from pieces: a piece that has no record is a text of its own too
        if (record.Key == Joined.Hash) tagged = Walk;
        var args = new LocaleArg[record.Args.Length];
        for (int i = 0; i < args.Length; i++)
        {
            Anomaly.Protocol.TextArg a = record.Args[i];
            switch (a.Kind)
            {
                case Anomaly.Protocol.TextArgKind.Raw: args[i] = new LocaleArg(a.Text.Contains('<') || record.Key == Joined.Hash ? tagged(a.Text) : a.Text) { Raw = true }; break;
                case Anomaly.Protocol.TextArgKind.Verbatim: args[i] = new LocaleArg(a.Text) { Raw = true, Verbatim = true }; break;
                case Anomaly.Protocol.TextArgKind.Number: args[i] = new LocaleArg(a.Text, a.Number); break;
                case Anomaly.Protocol.TextArgKind.Name: args[i] = Name(messages, a); break;
                case Anomaly.Protocol.TextArgKind.Nested:
                    // a text with its own record: rendered and then shown as it is; untranslated, it is still a name
                    LocaleArg[] inner = _keys.TryGetValue(a.Nested.Key, out TextKey own) ? ArgsOf(messages, a.Nested, tagged) : null;
                    // a text that is its one value and nothing else but an English article (a name passed on as what an attack is called)
                    // is that value, with its forms
                    if (inner is { Length: 1 } && own.Template is "[]" or "\\the []" or "\\The []" or "\\a []")
                    {
                        args[i] = inner[0];
                        break;
                    }
                    string nested = inner == null ? null : Render(messages, own, inner);
                    if (nested == null && a.Text.Contains('<')) nested = tagged(a.Text);
                    args[i] = nested != null ? new LocaleArg(nested, gender: a.Gender) { Raw = true } : Name(messages, a);
                    args[i].English = a.Text;
                    // a text may have forms in its entry: a name made by code ("frozen beaker") has them with its values in them
                    if (nested != null && Entry(own) is var entry && messages.Has(entry.Group, entry.Name)) (args[i].Entry, args[i].EntryArgs) = (entry, inner);
                    break;
                default: args[i] = new LocaleArg(a.Text); break;
            }
        }
        return args;
    }

    private static string Render(FluentMessages messages, TextKey key, LocaleArg[] args)
    {
        var (group, name) = Entry(key);
        if (key != Joined && messages.Has(group, name) || !IsFrame(key)) return messages.Render(group, name, args);
        return I18n.T(key, [.. args.Select(arg => !arg.Raw && arg.Number == null && (arg.Entry ?? EntryOf(arg.Text)) is { } entry ? messages.Render(entry.Group, entry.Name, null) ?? arg.Text : arg.Text)]);
    }

    // A text of the game that is only marks around its arguments ("[].", "<em>[]</em>") reads the same in a language that has no
    // entry for it.
    private static bool IsFrame(TextKey key)
        => key.Template.Contains("[]") && !key.Template.Contains('\\') && !System.Text.RegularExpressions.Regex.Replace(key.Template, "<[^>]*>|&[a-z]+;", "").Any(char.IsLetter);

    // A name inside a message: by its type's key, else by its English text, else the interface's translation of that
    // text, which has no forms.
    private static LocaleArg Name(FluentMessages messages, Anomaly.Protocol.TextArg a)
    {
        var arg = new LocaleArg(a.Text, gender: a.Gender);
        if (_keys.TryGetValue(a.Key, out TextKey key) && Entry(key) is var (group, name) && messages.Has(group, name)) arg.Entry = (group, name);
        else if (EntryOf(a.Text) == null && Whole(a.Text, IsInterface) is { } plain) return new LocaleArg(plain, gender: a.Gender) { Raw = true };
        return arg;
    }

    static string Miss(string english)
    {
        HashSet<string> missed = Missed;
        if (missed == null) return english;
        foreach (char c in english)
            if (char.IsLetter(c))
            {
                lock (missed) missed.Add(english);
                break;
            }
        return english;
    }
}
