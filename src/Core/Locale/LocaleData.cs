using System.IO;

namespace Anomaly.Core.Locale;

/// <summary>
/// One language's translation, loaded from its folder (docs/ai/specs/localization.md 4.2). The English text is the
/// key everywhere, and a missing translation is a null answer, which callers show as English. A language is only
/// data: <c>language.toml</c> (its name, plural rule and genders), any number of <c>.po</c> files and
/// <c>names.toml</c>. Adding a language is adding a folder.
/// </summary>
public sealed class LocaleData
{
    /// <summary>The language's code, which is its folder's name (<c>ru</c>).</summary>
    public string Code = "";
    /// <summary>The language's own name, as the language list shows it (<c>Русский</c>).</summary>
    public string Name = "";
    public PluralRule Plural = new(PluralRule.OneOther);
    /// <summary>The language's genders in the order a template's gender choice lists its words.</summary>
    public string[] Genders = Array.Empty<string>();

    readonly Dictionary<string, string> _text = new(StringComparer.Ordinal);
    readonly Dictionary<(string Context, string Id), string> _withContext = new();
    Dictionary<string, NameForms> _names = new(StringComparer.Ordinal);
    Dictionary<string, NameForms> _namesLower;

    /// <summary>Every translated text without a context, as (English, translation).</summary>
    public IEnumerable<KeyValuePair<string, string>> Texts => _text;

    string _layout = "", _layoutLatin = "";

    /// <summary>
    /// The Latin key in the place of <paramref name="letter"/> on this language's keyboard layout (<c>layout</c> and
    /// <c>layout_latin</c> of <c>language.toml</c>); the letter itself when the layout does not list it.
    /// </summary>
    public char LatinKey(char letter)
    {
        int at = _layout.IndexOf(char.ToLowerInvariant(letter));
        return at >= 0 && at < _layoutLatin.Length ? _layoutLatin[at] : letter;
    }

    /// <summary>How many translated texts and names the language holds.</summary>
    public int Count => _text.Count + _withContext.Count + _names.Count;

    /// <summary>The languages under <paramref name="root"/>: each folder that has a <c>language.toml</c>, as (code, own name).</summary>
    public static List<(string Code, string Name)> List(string root)
    {
        var list = new List<(string, string)>();
        if (!Directory.Exists(root)) return list;
        foreach (string dir in Directory.GetDirectories(root))
        {
            string meta = Path.Combine(dir, "language.toml");
            if (!File.Exists(meta)) continue;
            var data = new LocaleData { Code = Path.GetFileName(dir) };
            data.ReadLanguage(File.ReadAllText(meta));
            list.Add((data.Code, data.Name));
        }
        list.Sort((a, b) => string.CompareOrdinal(a.Item1, b.Item1));
        return list;
    }

    /// <summary>Loads the language in <paramref name="folder"/>: its <c>language.toml</c>, every <c>.po</c> file and <c>names.toml</c>.</summary>
    public static LocaleData Load(string folder)
    {
        var data = new LocaleData { Code = Path.GetFileName(folder.TrimEnd('/', '\\')) };
        string meta = Path.Combine(folder, "language.toml");
        if (File.Exists(meta)) data.ReadLanguage(File.ReadAllText(meta));
        string[] files = Directory.GetFiles(folder, "*.po");
        Array.Sort(files, StringComparer.Ordinal);
        foreach (string po in files) data.Add(PoFile.Load(po));
        string names = Path.Combine(folder, "names.toml");
        if (File.Exists(names)) data.AddNames(NamesFile.Load(names));
        return data;
    }

    /// <summary>Reads <c>language.toml</c>: <c>name</c>, <c>plural</c> (gettext's Plural-Forms) and <c>genders</c> (words separated by spaces).</summary>
    public void ReadLanguage(string toml)
    {
        foreach (var (_, key, value) in NamesFile.TomlLines(toml))
            switch (key)
            {
                case "name": Name = value; break;
                case "plural": Plural = new PluralRule(value); break;
                case "genders": Genders = value.Split(' ', StringSplitOptions.RemoveEmptyEntries); break;
                case "layout": _layout = value; break;
                case "layout_latin": _layoutLatin = value; break;
            }
        if (Name.Length == 0) Name = Code;
        if (_layout.Length != _layoutLatin.Length) throw new FormatException("language.toml: layout and layout_latin differ in length");
    }

    /// <summary>Adds a PO file's translated entries. An entry already present is kept: the first file wins.</summary>
    public void Add(PoFile file)
    {
        foreach (PoEntry e in file.Entries)
        {
            if (e.Str.Length == 0) continue;
            if (e.Context != null) _withContext.TryAdd((e.Context, e.Id), e.Str);
            else _text.TryAdd(e.Id, e.Str);
        }
    }

    public void Add(string english, string translated) => _text[english] = translated;

    public void AddNames(Dictionary<string, NameForms> names)
    {
        if (_names.Count == 0) _names = names;
        else foreach (var pair in names) _names.TryAdd(pair.Key, pair.Value);
        _namesLower = null;
    }

    /// <summary>
    /// The translation of <paramref name="english"/>, or null when there is none. A text that starts with a capital
    /// and has no entry of its own uses the entry of the same text without it, capitalized: tg capitalizes names
    /// and sentence starts in code.
    /// </summary>
    public string Text(string english, string context = null)
    {
        if (string.IsNullOrEmpty(english)) return null;
        if (context != null && _withContext.TryGetValue((context, english), out string found)) return found;
        if (_text.TryGetValue(english, out found)) return found;
        NameForms name = NameExact(english);
        if (name != null) return name.Plain;
        if (!char.IsUpper(english[0])) return null;
        string lower = char.ToLowerInvariant(english[0]) + english.Substring(1);
        if (_text.TryGetValue(lower, out found)) return Capitalize(found);
        name = NameExact(lower);
        return name != null ? Capitalize(name.Plain) : null;
    }

    NameForms NameExact(string english) => _names.TryGetValue(english, out NameForms forms) && forms.Plain != null ? forms : null;

    /// <summary>The forms of the name <paramref name="english"/>, found exactly or ignoring case; null when the language has none.</summary>
    public NameForms NameOf(string english)
    {
        if (string.IsNullOrEmpty(english)) return null;
        NameForms forms = NameExact(english);
        if (forms != null) return forms;
        if (_namesLower == null)
        {
            var lower = new Dictionary<string, NameForms>(StringComparer.Ordinal);
            foreach (var pair in _names) if (pair.Value.Plain != null) lower.TryAdd(pair.Key.ToLowerInvariant(), pair.Value);
            _namesLower = lower;
        }
        return _namesLower.TryGetValue(english.ToLowerInvariant(), out forms) ? forms : null;
    }

    public static string Capitalize(string s) =>
        string.IsNullOrEmpty(s) || char.IsUpper(s[0]) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
}
