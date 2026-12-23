using System.IO;
using System.Text;

namespace Anomaly.Core.Locale;

/// <summary>
/// What a language is and its translation of the interface, loaded from its folder: <c>language.toml</c> (its name,
/// genders and keyboard layout) and any number of <c>.po</c> files. There the English text is the key, and a missing
/// translation is a null answer, which callers show as English. The game's own texts are <see cref="FluentMessages"/>.
/// </summary>
public sealed class LocaleData
{
    /// <summary>The language's code, which is its folder's name (<c>ru</c>).</summary>
    public string Code = "";
    /// <summary>The language's own name, as the language list shows it (<c>Русский</c>).</summary>
    public string Name = "";
    /// <summary>The language's genders: what the <c>.gender</c> of a name may be.</summary>
    public string[] Genders = Array.Empty<string>();

    readonly Dictionary<string, string> _text = new(StringComparer.Ordinal);
    readonly Dictionary<(string Context, string Id), string> _withContext = new();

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

    /// <summary>How many translated texts the <c>.po</c> files hold.</summary>
    public int Count => _text.Count + _withContext.Count;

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

    /// <summary>Loads the language in <paramref name="folder"/>: its <c>language.toml</c> and every <c>.po</c> file.</summary>
    public static LocaleData Load(string folder)
    {
        var data = new LocaleData { Code = Path.GetFileName(folder.TrimEnd('/', '\\')) };
        string meta = Path.Combine(folder, "language.toml");
        if (File.Exists(meta)) data.ReadLanguage(File.ReadAllText(meta));
        string[] files = Directory.GetFiles(folder, "*.po");
        Array.Sort(files, StringComparer.Ordinal);
        foreach (string po in files) data.Add(PoFile.Load(po));
        return data;
    }

    /// <summary>Reads <c>language.toml</c>: <c>name</c>, <c>genders</c> (words separated by spaces), <c>layout</c> and <c>layout_latin</c>.</summary>
    public void ReadLanguage(string toml)
    {
        foreach (var (_, key, value) in TomlLines(toml))
            switch (key)
            {
                case "name": Name = value; break;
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

    /// <summary>
    /// The translation of <paramref name="english"/>, or null when there is none. A text that starts with a capital
    /// and has no entry of its own uses the entry of the same text without it, capitalized.
    /// </summary>
    public string Text(string english, string context = null)
    {
        if (string.IsNullOrEmpty(english)) return null;
        if (context != null && _withContext.TryGetValue((context, english), out string found)) return found;
        if (_text.TryGetValue(english, out found)) return found;
        if (!char.IsUpper(english[0])) return null;
        string lower = char.ToLowerInvariant(english[0]) + english.Substring(1);
        return _text.TryGetValue(lower, out found) ? Capitalize(found) : null;
    }

    /// <summary>
    /// The lines of a simple TOML text (table headers and string values) as (table, key, value): a table header gives
    /// a line with a null key, and a key before any header has a null table.
    /// </summary>
    public static IEnumerable<(string Table, string Key, string Value)> TomlLines(string text)
    {
        string table = null;
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            if (line[0] == '[')
            {
                int close = line.LastIndexOf(']');
                if (close < 0) continue;
                table = Unquote(line.Substring(1, close - 1).Trim());
                yield return (table, null, null);
                continue;
            }
            int eq = line.IndexOf('=');
            if (eq <= 0) continue;
            yield return (table, Unquote(line.Substring(0, eq).Trim()), Unquote(line.Substring(eq + 1).Trim()));
        }
    }

    static string Unquote(string s)
    {
        if (s.Length >= 2 && s[0] == '\'' && s[^1] == '\'') return s.Substring(1, s.Length - 2);
        if (s.Length < 2 || s[0] != '"') return s;
        var sb = new StringBuilder(s.Length);
        for (int i = 1; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '"') break;
            if (c != '\\' || i + 1 >= s.Length) { sb.Append(c); continue; }
            c = s[++i];
            if (c == 'u' && i + 4 < s.Length && int.TryParse(s.AsSpan(i + 1, 4), System.Globalization.NumberStyles.HexNumber, null, out int code))
            {
                sb.Append((char)code);
                i += 4;
            }
            else sb.Append(c switch { 'n' => '\n', 't' => '\t', 'r' => '\r', _ => c });
        }
        return sb.ToString();
    }

    public static string Capitalize(string s) =>
        string.IsNullOrEmpty(s) || char.IsUpper(s[0]) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
}
