using Anomaly.Core.Kernel;

namespace Anomaly.Core.DmShim;

/// <summary>
/// Player-visible text (docs/ai/translation-rules.md 5.3, [C0]): every player-visible DM text, literal or
/// interpolated, is <c>I18n.T(key, args...)</c>, the key naming an English text of <c>locale/en</c> written as a
/// <c>Dm.text</c> template (<see cref="TextKey"/>). It returns the same English string as <c>Dm.text</c>, so core
/// logic keeps comparing and storing plain English; the key and the arguments are what a client needs to show the
/// text in another language (D17, D75, D478).
/// <para>
/// While a world records (<see cref="SetRecording"/>), each text made in it is remembered with its key and arguments
/// (docs/ai/specs/localization.md 3.4), so the host can send them beside the English text to a client that asked.
/// A text is found again by its value (<see cref="Find"/>): the code that wraps it in tags or passes it on needs
/// no change.
/// </para>
/// <para>
/// A text that something keeps (an atom's name, its description) is shown long after that. It is known by the string itself, not by
/// its value: a key's own text always, a text with arguments when it was made by <see cref="Kept"/>. So a player's text that
/// reads the same is never taken for it.
/// </para>
/// </summary>
public static class I18n
{
    /// <summary>What an argument of a recorded text is, which decides how a client may translate it.</summary>
    public enum ArgKind : byte
    {
        /// <summary>Text with no record: what a player wrote, or anything of unknown origin.</summary>
        Raw = 0,
        /// <summary>The name of an atom, with the atom's gender: a language may put it in a grammatical form.</summary>
        Name = 1,
        /// <summary>A number: a language chooses number forms by it.</summary>
        Number = 2,
        /// <summary>A text that has its own record: a text of the game made by its own key.</summary>
        Nested = 3,
        /// <summary>What a player wrote, tags included: never looked up, not even where a translation asks for a word (<see cref="Verbatim"/>).</summary>
        Verbatim = 4,
    }

    /// <summary>One argument of a recorded text, as it was when the text was made.</summary>
    public readonly struct Arg
    {
        public readonly ArgKind Kind;
        /// <summary>The argument as English shows it; for a name, the bare name without an article.</summary>
        public readonly string Text;
        public readonly double Number;
        /// <summary>The atom's gender (tg's <c>male</c>, <c>female</c>, <c>neuter</c>, <c>plural</c>), for a name.</summary>
        public readonly string Gender;
        public readonly Record Nested;
        /// <summary>The key of the name, when it is still the one the atom's type gives it; else null.</summary>
        public readonly TextKey Key;

        public Arg(ArgKind kind, string text, double number = 0, string gender = null, Record nested = null, TextKey key = null)
        {
            Kind = kind; Text = text; Number = number; Gender = gender; Nested = nested; Key = key;
        }
    }

    /// <summary>The key and arguments behind one English text.</summary>
    public sealed class Record
    {
        public readonly TextKey Key;
        public readonly Arg[] Args;

        public Record(TextKey key, Arg[] args) { Key = key; Args = args; }
    }

    // What one world remembers: nothing here is shared between worlds.
    private sealed class Store
    {
        public bool Recording;
        // The texts made lately, by value, and the order they came in: the oldest leaves when the table is full. A
        // message is sent within the tick that made it, so a few thousand is far more than is ever needed.
        public readonly Dictionary<string, Record> Recent = new(StringComparer.Ordinal);
        public readonly Queue<string> Order = new();
        // The texts without arguments seen so far, kept for good: such a text is often made long before it is shown
        // (a description set when the thing is made). At most as many as the code has such keys.
        public readonly Dictionary<string, Record> Plain = new(StringComparer.Ordinal);
        // The records of the texts inside a longer one that is no text of the game itself (a window's JSON), by that very string.
        public readonly System.Runtime.CompilerServices.ConditionalWeakTable<string, IReadOnlyDictionary<string, Record>> InShown = new();
    }

    private const int RecentLimit = 8192;

    // The records of kept strings, by the string itself: the texts of keys without arguments, one string for each key, for good;
    // and the texts of Kept, each for as long as something holds it. Both are facts about a string, the same in every world.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Record> OfKey = new(ReferenceEqualityComparer.Instance);
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<string, Record> OfKept = new();

    // The last texts of Kept, by value: one made again with the same record is the same string. The collector visits each entry of
    // OfKept in every collection, and a station has thousands of pipes with a few hundred names.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> SharedKept = new(StringComparer.Ordinal);
    private const int SharedKeptLimit = 4096;

    // What OfKept holds for a player's own text.
    private static readonly Record Own = new(null, Array.Empty<Arg>());

    /// <summary>Tells that <paramref name="text"/> is the string every use of <paramref name="key"/> without arguments gets.</summary>
    internal static void NoteKeyText(TextKey key, string text)
    {
        if (text.Length > 0) OfKey.TryAdd(text, new Record(key, Array.Empty<Arg>())); // "" is one string for all
    }

    /// <summary>The record of <paramref name="text"/> as this very string; null for a string of any other origin.</summary>
    public static Record OfString(string text)
        => string.IsNullOrEmpty(text) ? null : OfKey.TryGetValue(text, out Record record) || (OfKept.TryGetValue(text, out record) && record != Own) ? record : null;

    private static Store Of(World world) => world.GetExtension(static _ => new Store());

    /// <summary>
    /// Turns the remembering of texts on or off for <paramref name="world"/>. A host turns it on while a client
    /// shows another language; while it is off a text costs one check.
    /// </summary>
    public static void SetRecording(World world, bool on) => Of(world).Recording = on;

    /// <summary>Whether <paramref name="world"/> remembers its texts.</summary>
    public static bool IsRecording(World world) => world != null && Of(world).Recording;

    /// <summary>The English text of <paramref name="key"/> with <paramref name="args"/>: exactly <c>Dm.text</c> of its template.</summary>
    public static string T(TextKey key, params object[] args)
    {
        string text = key.Render(args);
        // outside a world (the client's own interface text) there is nothing to remember
        World world = World.CurrentOrNull;
        if (world != null)
        {
            Store store = Of(world);
            if (store.Recording) Remember(store, key, args, text);
        }
        return text;
    }

    /// <summary>
    /// <see cref="T(TextKey, object[])"/> for a text that something keeps, such as an atom's name or description: its record lasts
    /// as long as the string does, and is made whether the world records or not, since the text may be made long before a client needs it.
    /// </summary>
    public static string Kept(TextKey key, params object[] args)
    {
        string text = T(key, args);
        if (args is not { Length: > 0 } || text.Length == 0) return text;
        World world = World.CurrentOrNull;
        var record = new Record(key, CaptureAll(world == null ? null : Of(world), args));
        if (SharedKept.TryGetValue(text, out string same) && OfKept.TryGetValue(same, out Record known) && Same(known, record)) return same;
        OfKept.AddOrUpdate(text, record);
        if (SharedKept.Count >= SharedKeptLimit) SharedKept.Clear();
        SharedKept[text] = text;
        return text;
    }

    private static bool Same(Record a, Record b)
    {
        if (a == null || b == null) return a == b;
        if (a.Key != b.Key || a.Args.Length != b.Args.Length) return false;
        for (int i = 0; i < a.Args.Length; i++)
        {
            Arg x = a.Args[i], y = b.Args[i];
            if (x.Kind != y.Kind || x.Text != y.Text || !x.Number.Equals(y.Number) || x.Gender != y.Gender || x.Key != y.Key || !Same(x.Nested, y.Nested)) return false;
        }
        return true;
    }

    /// <summary>
    /// <paramref name="text"/> as a string known to be what a player wrote: a message that takes it shows it as it is in every
    /// language, also when it reads the same as a text of the game. The mark is on the string, so a copy made by string work loses it.
    /// </summary>
    public static string Verbatim(string text)
    {
        if (string.IsNullOrEmpty(text) || !IsRecording(World.CurrentOrNull)) return text;
        text = new string(text.AsSpan());
        OfKept.Add(text, Own);
        return text;
    }

    /// <summary>Whether <paramref name="text"/> is a string that <see cref="Verbatim"/> gave.</summary>
    public static bool IsVerbatim(string text) => !string.IsNullOrEmpty(text) && OfKept.TryGetValue(text, out Record record) && record == Own;

    /// <summary>
    /// <paramref name="text"/> known as the text of <paramref name="key"/> with <paramref name="args"/>, for a text of the types' data
    /// that code changes before it shows it (an emote's "their" becomes "her").
    /// </summary>
    public static string As(string text, TextKey key, params object[] args)
    {
        if (string.IsNullOrEmpty(text) || !IsRecording(World.CurrentOrNull)) return text;
        Store store = Of(World.Current);
        var record = new Record(key, CaptureAll(store, args));
        text = new string(text.AsSpan());
        OfKept.Add(text, record);
        Put(store, text, record);
        return text;
    }

    /// <summary>
    /// <paramref name="left"/>, what string work left of the kept text <paramref name="made"/> ("crowbar" of "frozen crowbar"), with
    /// the record it had as a value of that text; the whole of it, but for the marks <c>\proper</c> and <c>\improper</c>, white space around it and capitals, keeps its own. One that was no text of the game there (a player's own) stays without a record.
    /// </summary>
    public static string LeftOf(string made, string left)
    {
        if (string.IsNullOrEmpty(left) || OfString(made) is not { } record) return left;
        string shown = DmTextRender.StripMarkers(left);
        if (string.Equals(shown.Trim(), DmTextRender.StripMarkers(made).Trim(), StringComparison.OrdinalIgnoreCase))
        {
            left = new string(left.AsSpan());
            OfKept.Add(left, record);
            return left;
        }
        foreach (Arg part in record.Args)
        {
            if (part.Text != shown || (part.Nested ?? (part.Key == null ? null : new Record(part.Key, Array.Empty<Arg>()))) is not { } own) continue;
            left = new string(left.AsSpan());
            OfKept.Add(left, own);
            break;
        }
        return left;
    }

    /// <summary>
    /// <paramref name="text"/> with <paramref name="value"/> in place of each <paramref name="mark"/>, as <c>replacetext</c> gives it. A text of
    /// the game stays known by its key, with the mark replaced in the values it was made with; one whose own words hold the mark is no text of the game any more.
    /// </summary>
    public static string Replaced(string text, string mark, string value)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains(mark, StringComparison.OrdinalIgnoreCase)) return text;
        string replaced = Dm.replacetext(text, mark, value);
        if (replaced.Length > 0 && OfString(text) is { } record && In(record) is { } kept) OfKept.AddOrUpdate(replaced, kept);
        return replaced;

        Record In(Record of) => of.Key.Template.Contains(mark, StringComparison.OrdinalIgnoreCase) ? null : new(of.Key, Array.ConvertAll(of.Args, Value));

        Arg Value(Arg arg)
        {
            if (arg.Text == null || !arg.Text.Contains(mark, StringComparison.OrdinalIgnoreCase)) return arg;
            Record nested = arg.Nested == null ? null : In(arg.Nested);
            return new Arg(nested == null ? ArgKind.Raw : arg.Kind, Dm.replacetext(arg.Text, mark, value), arg.Number, arg.Gender, nested);
        }
    }

    /// <summary>
    /// A text that has no key: exactly <c>Dm.text(template, args)</c>, and never recorded. Only for text held in data
    /// and passed on, and for code that has not been given keys yet (the locale tool's <c>assign-keys</c> gives them).
    /// </summary>
    public static string T(string template, params object[] args)
        => args != null && args.Length == 0 && template != null && template.IndexOf('[') < 0 && template.IndexOf('\\') < 0
            ? template
            : Dm.text(template, args);

    /// <summary><paramref name="shown"/>, what a window is sent, with the records of the texts in it; <see cref="MadeIn"/> gives them back.</summary>
    public static string WithMade(string shown, IReadOnlyDictionary<string, Record> made)
    {
        if (made.Count > 0) Of(World.Current).InShown.AddOrUpdate(shown, made);
        return shown;
    }

    /// <summary>The records of the texts made with values that <paramref name="shown"/>, a string made in <paramref name="world"/>, holds, by the text; null when it holds none.</summary>
    public static IReadOnlyDictionary<string, Record> MadeIn(World world, string shown) => shown != null && Of(world).InShown.TryGetValue(shown, out var made) ? made : null;

    /// <summary>The record of an English text the current world made, or null.</summary>
    public static Record Find(string english)
    {
        World world = World.CurrentOrNull;
        if (world == null || string.IsNullOrEmpty(english)) return null;
        Store store = Of(world);
        if (!store.Recording || IsVerbatim(english)) return null;
        return OfString(english) ?? ByValue(store, english);
    }

    private static Record ByValue(Store store, string english)
        => store is { Recording: true } && english.Length > 0 && (store.Recent.TryGetValue(english, out Record record) || store.Plain.TryGetValue(english, out record)) ? record : null;

    private static void Remember(Store store, TextKey key, object[] args, string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (args == null || args.Length == 0)
        {
            var plain = new Record(key, Array.Empty<Arg>());
            store.Plain.TryAdd(text, plain);
            if (Bare(text) is { } word) store.Plain.TryAdd(word, plain);
            return;
        }
        var record = new Record(key, CaptureAll(store, args));
        Put(store, text, record);
        if (Bare(text) is { } bare) Put(store, bare, record);
    }

    // A text with white space around it (a line feed at its end), without it: a line's parts are looked up so (LocaleHtml).
    // Null when there is none.
    private static string Bare(string text)
        => (char.IsWhiteSpace(text[0]) || char.IsWhiteSpace(text[^1])) && text.Trim() is { Length: > 0 } bare ? bare : null;

    private static Arg[] CaptureAll(Store store, object[] args)
    {
        var parts = new Arg[args.Length];
        for (int i = 0; i < args.Length; i++) parts[i] = Capture(store, args[i]);
        return parts;
    }

    private static void Put(Store store, string text, Record record)
    {
        if (!store.Recent.ContainsKey(text))
        {
            if (store.Order.Count >= RecentLimit) store.Recent.Remove(store.Order.Dequeue());
            store.Order.Enqueue(text);
        }
        store.Recent[text] = record;
    }

    // The record of a kept text that is put into another one. The line may show it inside tags, as a part of its own, so
    // it is remembered by its value too, as a text made now is.
    private static Record Shown(Store store, string text, string shown)
    {
        Record kept = OfString(text);
        if (store is { Recording: true }) PutAll(store, shown, kept);
        return kept;
    }

    // A record and those of its values: a description of several lines is shown, and looked up, line by line.
    private static void PutAll(Store store, string text, Record record)
    {
        if (record is not { Args.Length: > 0 } || string.IsNullOrEmpty(text)) return;
        Put(store, text, record);
        foreach (Arg arg in record.Args) PutAll(store, arg.Text, arg.Nested);
    }

    // store: what the current world remembers, or null outside a world
    private static Arg Capture(Store store, object arg)
    {
        switch (arg)
        {
            case null:
                return new Arg(ArgKind.Raw, "");
            case IDmAtom atom:
            {
                string name = DmTextRender.StripMarkers(atom.name ?? "");
                if (DmTypeConstants.Instance.NameKeyOf(atom, name) is { } own) return new Arg(ArgKind.Name, name, gender: atom.gender, key: own);
                // a name set by code ("broken airlock") carries its text's record; one a player gave has none, whatever it reads
                Record made = Shown(store, atom.name, name);
                return made != null ? new Arg(ArgKind.Nested, name, gender: atom.gender, nested: made) : new Arg(ArgKind.Name, name, gender: atom.gender);
            }
            case string s when IsVerbatim(s):
                return new Arg(ArgKind.Verbatim, s);
            case string s:
            {
                string shown = DmTextRender.StripMarkers(s);
                Record made = Shown(store, s, shown);
                // Found by its value, it may be the text that only adds a space to this one ("[] " with an icon in it): that text's value
                // is what is given here, else each use would wrap it once more.
                if (made == null && (made = ByValue(store, s)) is { Args: [var only] } && only.Text == s && made.Key.Render([s]) != s) return only;
                return made != null ? new Arg(ArgKind.Nested, shown, nested: made) : new Arg(ArgKind.Raw, s);
            }
            case double or float or int or long or short or byte:
                return new Arg(ArgKind.Number, Dm.text("[]", arg), Convert.ToDouble(arg, System.Globalization.CultureInfo.InvariantCulture));
            default:
                return new Arg(ArgKind.Raw, Dm.text("[]", arg));
        }
    }
}
