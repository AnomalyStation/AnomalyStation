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
    }

    private const int RecentLimit = 8192;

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
    /// A text that has no key: exactly <c>Dm.text(template, args)</c>, and never recorded. Only for text held in data
    /// and passed on, and for code that has not been given keys yet (the locale tool's <c>assign-keys</c> gives them).
    /// </summary>
    public static string T(string template, params object[] args)
        => args != null && args.Length == 0 && template != null && template.IndexOf('[') < 0 && template.IndexOf('\\') < 0
            ? template
            : Dm.text(template, args);

    /// <summary>The record of an English text the current world made, or null.</summary>
    public static Record Find(string english)
    {
        World world = World.CurrentOrNull;
        if (world == null || string.IsNullOrEmpty(english)) return null;
        Store store = Of(world);
        if (!store.Recording) return null;
        return store.Recent.TryGetValue(english, out Record record) || store.Plain.TryGetValue(english, out record) ? record : null;
    }

    /// <summary>
    /// Remembers the name of <paramref name="atom"/> by its type's key, while it still has that name: for code that passes the bare
    /// name on as text, where a name given to one atom (a player's) must stay as it is.
    /// </summary>
    public static void NoteName(IDmAtom atom)
    {
        World world = World.CurrentOrNull;
        if (world == null || Of(world) is not { Recording: true } store) return;
        string name = DmTextRender.StripMarkers(atom.name ?? "");
        if (name.Length > 0 && DmTypeConstants.Instance.NameKeyOf(atom, name) is { } own) store.Plain.TryAdd(name, new Record(own, Array.Empty<Arg>()));
    }

    private static void Remember(Store store, TextKey key, object[] args, string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (args == null || args.Length == 0)
        {
            store.Plain.TryAdd(text, new Record(key, Array.Empty<Arg>()));
            return;
        }
        var parts = new Arg[args.Length];
        for (int i = 0; i < args.Length; i++) parts[i] = Capture(args[i]);
        Put(store, text, new Record(key, parts));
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

    private static Arg Capture(object arg)
    {
        switch (arg)
        {
            case null:
                return new Arg(ArgKind.Raw, "");
            case IDmAtom atom:
            {
                string name = DmTextRender.StripMarkers(atom.name ?? "");
                if (DmTypeConstants.Instance.NameKeyOf(atom, name) is { } own) return new Arg(ArgKind.Name, name, gender: atom.gender, key: own);
                // a name given at run time by a recorded text ("broken airlock") carries that text's record
                Record made = Find(name);
                return made != null ? new Arg(ArgKind.Nested, name, gender: atom.gender, nested: made) : new Arg(ArgKind.Name, name, gender: atom.gender);
            }
            case string s:
            {
                Record made = Find(s);
                return made != null ? new Arg(ArgKind.Nested, s, nested: made) : new Arg(ArgKind.Raw, s);
            }
            case double or float or int or long or short or byte:
                return new Arg(ArgKind.Number, Dm.text("[]", arg), Convert.ToDouble(arg, System.Globalization.CultureInfo.InvariantCulture));
            default:
                return new Arg(ArgKind.Raw, Dm.text("[]", arg));
        }
    }
}
