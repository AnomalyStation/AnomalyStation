using Anomaly.Core.Locale;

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
        _plain = null;
        Messages = language == null ? null : messages;
        Current = language;
        Changed?.Invoke();
    }

    /// <summary>The translation of an English text, or the text itself.</summary>
    public static string T(string english) => Find(english) ?? english;

    // What Find answered for each text asked (null: no translation). Labels are asked for again on every redraw
    // and layout, so the answer is remembered; texts that change all the time (counters) only fill it, so it is
    // emptied when it grows large.
    private static readonly Dictionary<string, string> Cache = new(StringComparer.Ordinal);
    private const int CacheLimit = 20000;

    /// <summary>
    /// The translation of an English text, or null when the language has none (or English is in use). A text that
    /// is no key as a whole is tried in parts, as interface code builds labels: <c>Name: value</c> by its name and
    /// its value, and a text with marks or numbers around it (<c>▸ Display</c>, <c>folder #12</c>) by its words.
    /// </summary>
    public static string Find(string english)
    {
        LocaleData lang = Current;
        if (lang == null || string.IsNullOrEmpty(english)) return null;
        lock (Cache)
        {
            if (Cache.TryGetValue(english, out string known)) return known;
            string found = lang.Text(english) ?? Plain(english) ?? Parts(lang, english);
            if (Cache.Count >= CacheLimit) Cache.Clear();
            Cache[english] = found;
            return found;
        }
    }

    private static string Parts(LocaleData lang, string text)
    {
        int colon = text.IndexOf(": ", StringComparison.Ordinal);
        if (colon > 0)
        {
            string head = text.Substring(0, colon), tail = text.Substring(colon + 2);
            string headFound = lang.Text(head) ?? lang.Text(head + ":")?.TrimEnd(':') ?? Words(lang, head, record: false);
            string tailFound = lang.Text(tail) ?? Words(lang, tail, record: false);
            if (headFound != null || tailFound != null)
            {
                if (headFound == null) Miss(head);
                return (headFound ?? head) + ": " + (tailFound ?? tail);
            }
        }
        return Words(lang, text, record: true);
    }

    // the text between the first and the last letter, translated, with what is around it kept
    private static string Words(LocaleData lang, string text, bool record)
    {
        int start = 0, end = text.Length;
        while (start < end && !char.IsLetter(text[start])) start++;
        while (end > start && !char.IsLetter(text[end - 1])) end--;
        if (start == end) return null;
        string core = text.Substring(start, end - start);
        string found = start == 0 && end == text.Length ? null : lang.Text(core);
        if (found == null)
        {
            if (record) Miss(core);
            return null;
        }
        return text.Substring(0, start) + found + text.Substring(end);
    }

    /// <summary>
    /// A translated template with its arguments in place: <c>Loc.F("[] of [] players", 3, 12)</c>. The English
    /// template is the key; a number argument chooses number forms, and a text argument is translated when it is a key.
    /// </summary>
    public static string F(string template, params object[] args)
    {
        var list = new LocaleArg[args.Length];
        for (int i = 0; i < args.Length; i++)
            list[i] = args[i] switch
            {
                int n => new LocaleArg(n.ToString(System.Globalization.CultureInfo.InvariantCulture), n),
                long n => new LocaleArg(n.ToString(System.Globalization.CultureInfo.InvariantCulture), n),
                float n => new LocaleArg(n.ToString(System.Globalization.CultureInfo.InvariantCulture), n),
                double n => new LocaleArg(n.ToString(System.Globalization.CultureInfo.InvariantCulture), n),
                _ => new LocaleArg(args[i]?.ToString() ?? ""),
            };
        LocaleData lang = Current;
        string translated = lang?.Text(template);
        if (lang != null && translated == null) Miss(template);
        return LocaleTemplate.Render(translated ?? template, list, lang ?? English);
    }

    static readonly LocaleData English = new() { Code = "en" };

    /// <summary>
    /// A say entry with its say-mode key as the server knows it: tg's keys are Latin letters after <c>:</c>, <c>.</c>
    /// or <c>#</c> (<c>:e</c> for the engineering channel), and a player typing in the language's keyboard layout
    /// presses the same key and gets another letter (<c>:у</c>).
    /// </summary>
    public static string SayKeys(string entry)
    {
        LocaleData lang = Current;
        if (lang == null || entry == null || entry.Length < 2 || (entry[0] != ':' && entry[0] != '.' && entry[0] != '#')) return entry;
        char key = lang.LatinKey(entry[1]);
        return key == entry[1] ? entry : entry.Substring(0, 1) + key + entry.Substring(2);
    }

    // The game's keys by the hash the server names them with, read when a keyed line first arrives.
    private static Dictionary<ulong, Anomaly.Core.DmShim.TextKey> _keys;

    private static Dictionary<ulong, Anomaly.Core.DmShim.TextKey> Keys
        => _keys ??= Anomaly.Core.DmShim.TextKey.All(typeof(Anomaly.Core.Tg.TgState).Assembly);

    // The language's messages that take no argument, by their English text: how a text that arrives with no key
    // (a label in window data, a line whose record the server no longer had) is still found. Built when first
    // needed; it reads every file of the language once.
    private static Dictionary<string, string> _plain;

    private static string Plain(string english)
    {
        FluentMessages messages = Messages;
        if (messages == null) return null;
        Dictionary<string, string> plain = _plain;
        if (plain == null)
        {
            plain = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (Anomaly.Core.DmShim.TextKey key in Keys.Values)
            {
                if (key.Template.IndexOf('[') >= 0 || key.Template.IndexOf('\\') >= 0 || plain.ContainsKey(key.Template)) continue;
                int slash = key.Id.LastIndexOf('/');
                if (messages.Render(key.Id.Substring(0, slash), key.Id.Substring(slash + 1), null) is string text) plain[key.Template] = text;
            }
            _plain = plain;
        }
        return plain.TryGetValue(english, out string found) ? found : null;
    }

    /// <summary>
    /// A line of the game's HTML with the text inside it translated. A part of the line that the server sent a
    /// record for (<paramref name="runs"/>) is rendered from the language's message of that key with the record's arguments,
    /// so names take their grammatical forms; any other part is translated when it is a key as a whole.
    /// </summary>
    public static string Html(string html, Anomaly.Protocol.TextRun[] runs = null)
    {
        LocaleData lang = Current;
        if (lang == null) return html;
        Action<string> missed = Missed == null ? null : text => Miss(text);
        if (runs == null || runs.Length == 0) return LocaleHtml.Translate(html, part => Whole(lang, part), missed);

        // A run names its part by the part's place in the walk over the line: the same walk the server did, with a
        // lookup that answers nothing, gives the parts in that order.
        var parts = new List<string>();
        LocaleHtml.Translate(html, part => { parts.Add(part); return null; });
        var recorded = new Dictionary<string, Anomaly.Protocol.TextRecord>(StringComparer.Ordinal);
        foreach (Anomaly.Protocol.TextRun run in runs)
            if (run.Part < parts.Count) recorded.TryAdd(parts[run.Part], run.Record);
        return LocaleHtml.Translate(html, part =>
            recorded.TryGetValue(part, out Anomaly.Protocol.TextRecord record) ? Render(lang, record) ?? Whole(lang, part) : Whole(lang, part), missed);
    }

    // a part of a line that came with no record, found as a whole text
    private static string Whole(LocaleData lang, string part) => lang.Text(part) ?? Plain(part);

    // A record in the language: null when the language has no message for its key.
    private static string Render(LocaleData lang, Anomaly.Protocol.TextRecord record)
    {
        FluentMessages messages = Messages;
        if (messages == null) return null;
        if (!Keys.TryGetValue(record.Key, out Anomaly.Core.DmShim.TextKey key)) return null;
        var args = new LocaleArg[record.Args.Length];
        for (int i = 0; i < args.Length; i++)
        {
            Anomaly.Protocol.TextArg a = record.Args[i];
            switch (a.Kind)
            {
                case Anomaly.Protocol.TextArgKind.Raw: args[i] = new LocaleArg(a.Text) { Raw = true }; break;
                case Anomaly.Protocol.TextArgKind.Number: args[i] = new LocaleArg(a.Text, a.Number); break;
                case Anomaly.Protocol.TextArgKind.Name: args[i] = new LocaleArg(a.Text, gender: a.Gender); break;
                case Anomaly.Protocol.TextArgKind.Nested:
                    // a text with its own record: rendered and then shown as it is; untranslated, it is still a name
                    string nested = Render(lang, a.Nested);
                    args[i] = nested != null ? new LocaleArg(nested, gender: a.Gender) { Raw = true } : new LocaleArg(a.Text, gender: a.Gender);
                    break;
                default: args[i] = new LocaleArg(a.Text); break;
            }
        }
        // a key's id is its group, a slash and its name
        int slash = key.Id.LastIndexOf('/');
        return messages.Render(key.Id.Substring(0, slash), key.Id.Substring(slash + 1), args);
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
